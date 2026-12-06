using System.Diagnostics;
using System.Text;

namespace BrDocsReadmeTests;

/// <summary>
/// Runs a child process for a test without ever blocking on the end of its output streams.
/// </summary>
/// <remarks>
/// Build tools start helpers that outlive them (MSBuild reuse nodes, the MSBuild server, the
/// Roslyn compiler server) and those helpers inherit the child's stdout/stderr pipe. Waiting for
/// the end of the stream (<c>ReadToEnd</c>, <c>ReadToEndAsync().Result</c> or the parameterless
/// <see cref="Process.WaitForExit()"/>) then blocks until the helper exits, which is how the local
/// suite once hung for more than 23 minutes. This runner reads fixed-size chunks, waits for the
/// child itself with a timeout, and gives each reader a short grace period.
/// </remarks>
internal static class ChildProcess
{
    /// <summary>The most characters of combined output kept (the tail is kept).</summary>
    internal const int MaxCapturedChars = 32 * 1024;

    private static readonly TimeSpan s_drainTimeout = TimeSpan.FromSeconds(5);

    internal sealed record Result(int ExitCode, bool TimedOut, string Output);

    /// <summary>
    /// A start description for <c>dotnet</c> that leaves no build server behind: node reuse, the
    /// MSBuild server and the shared compiler are all turned off, both through the CLI switch and
    /// through the environment, so a stray helper cannot hold the redirected pipes open.
    /// </summary>
    internal static ProcessStartInfo DotnetStartInfo(IEnumerable<string> arguments)
    {
        ProcessStartInfo start = new("dotnet");
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        start.ArgumentList.Add("--disable-build-servers");
        start.ArgumentList.Add("-nodeReuse:false");
        start.ArgumentList.Add("-p:UseSharedCompilation=false");
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        return start;
    }

    internal static Result Run(string fileName, IEnumerable<string> arguments, TimeSpan timeout)
    {
        ProcessStartInfo start = new(fileName);
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        return Run(start, timeout);
    }

    internal static Result Run(ProcessStartInfo start, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(start);
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        // Offline SDK commands must not start the background advertising-manifest download.
        start.Environment["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true";
        start.Environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";

        using Process process = new() { StartInfo = start };
        using CancellationTokenSource stopReading = new();
        process.Start();
        using StreamReader stdoutReader = process.StandardOutput;
        using StreamReader stderrReader = process.StandardError;
        StringBuilder stdout = new();
        StringBuilder stderr = new();
        Task output = DrainAsync(stdoutReader, stdout, stopReading.Token);
        Task errors = DrainAsync(stderrReader, stderr, stopReading.Token);

        // The overload with a timeout returns when the child exits; unlike the parameterless one
        // it does not also wait for the end of the redirected streams.
        bool exited = process.WaitForExit(timeout);
        if (!exited)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // It exited between the timeout and the kill.
            }
            process.WaitForExit(s_drainTimeout);
        }

        // Normally both streams close right after the child exits. If a grandchild still holds
        // them, stop waiting after a short grace period and keep what was read so far.
        if (!Task.WaitAll([output, errors], s_drainTimeout))
        {
            stopReading.Cancel();
        }

        lock (stdout)
        {
            lock (stderr)
            {
                return new Result(exited ? process.ExitCode : -1, !exited, stdout.ToString() + stderr);
            }
        }
    }

    private static async Task DrainAsync(StreamReader reader, StringBuilder capture, CancellationToken cancellation)
    {
        const int streamLimit = MaxCapturedChars / 2;
        char[] buffer = new char[2048];
        try
        {
            int read;
            while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellation).ConfigureAwait(false)) != 0)
            {
                lock (capture)
                {
                    int discard = capture.Length + read - streamLimit;
                    if (discard > 0)
                    {
                        capture.Remove(0, discard);
                    }
                    capture.Append(buffer, 0, read);
                }
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // A descendant kept the pipe open beyond the drain timeout.
        }
        catch (IOException) when (cancellation.IsCancellationRequested)
        {
            // Disposing a pending pipe read can surface as an I/O error.
        }
        catch (ObjectDisposedException) when (cancellation.IsCancellationRequested)
        {
            // The drain timed out and the stream was disposed.
        }
    }
}
