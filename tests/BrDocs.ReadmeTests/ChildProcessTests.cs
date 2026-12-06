using System.Diagnostics;
using Xunit;

namespace BrDocsReadmeTests;

/// <summary>
/// 2026-12 review follow-up (local test hang): <see cref="PackagingTests"/> used to read the
/// output of <c>dotnet pack</c> with <c>ReadToEndAsync</c> and evaluate <c>.Result</c> in the
/// assert message. The MSBuild nodes that <c>dotnet pack</c> leaves behind for reuse inherit the
/// pipe, so the end of the stream never arrived and the suite hung for more than 23 minutes.
/// These tests reproduce that situation without MSBuild: the child exits at once, but a
/// grandchild it started in the background keeps the inherited stdout/stderr pipe open for about
/// 20 seconds. A runner that waits for the end of the stream needs those 20 seconds; the
/// expected behaviour (independent of the runner) is that it returns as soon as the child exits.
/// </summary>
public sealed class ChildProcessTests
{
    private static readonly string[] s_packArguments = { "pack", "x.csproj" };

    [Fact]
    public void Run_Returns_When_A_Grandchild_Keeps_The_Output_Pipe_Open()
    {
        // The parent writes a marker without a newline. A line reader would
        // withhold it until the background child's inherited pipe closes.
        (string fileName, string[] arguments) = OperatingSystem.IsWindows()
            ? ("cmd.exe", new[] { "/d", "/c", "start /b powershell.exe -NoProfile -NonInteractive -Command Start-Sleep -Seconds 20 & <nul set /p =started & exit /b 0" })
            : ("/bin/sh", new[] { "-c", "printf started; sleep 20 &" });

        Stopwatch elapsed = Stopwatch.StartNew();
        ChildProcess.Result result = ChildProcess.Run(fileName, arguments, TimeSpan.FromMinutes(2));
        elapsed.Stop();

        Assert.Equal(0, result.ExitCode);
        Assert.False(result.TimedOut);
        Assert.Contains("started", result.Output, StringComparison.Ordinal);
        if (PerformanceAssertionsEnabled())
        {
            Assert.True(
                elapsed.Elapsed < TimeSpan.FromSeconds(15),
                $"Run waited {elapsed.Elapsed.TotalSeconds:F1} s for a pipe held by a grandchild.");
        }
    }

    [Fact]
    public void Run_Kills_A_Child_That_Exceeds_The_Timeout()
    {
        (string fileName, string[] arguments) = OperatingSystem.IsWindows()
            ? ("powershell.exe", new[] { "-NoProfile", "-NonInteractive", "-Command", "Start-Sleep -Seconds 60" })
            : ("/bin/sh", new[] { "-c", "sleep 60" });

        Stopwatch elapsed = Stopwatch.StartNew();
        ChildProcess.Result result = ChildProcess.Run(fileName, arguments, TimeSpan.FromSeconds(2));
        elapsed.Stop();

        Assert.True(result.TimedOut);
        if (PerformanceAssertionsEnabled())
        {
            Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(30), $"Run took {elapsed.Elapsed.TotalSeconds:F1} s");
        }
    }

    [Fact]
    public void Run_Captures_Both_Streams_And_Bounds_Them()
    {
        // 3,000 lines of 40 characters is ~120 KB, well over the 32 KB the runner keeps; the stderr
        // line comes last, so it is in the kept tail.
        (string fileName, string[] arguments) = OperatingSystem.IsWindows()
            ? ("cmd.exe", new[] { "/d", "/c", "(for /l %i in (1,1,3000) do @echo 0123456789012345678901234567890123456789) & echo to-stderr 1>&2" })
            : ("/bin/sh", new[] { "-c", "i=0; while [ $i -lt 3000 ]; do echo 0123456789012345678901234567890123456789; i=$((i+1)); done; echo to-stderr 1>&2" });

        ChildProcess.Result result = ChildProcess.Run(fileName, arguments, TimeSpan.FromMinutes(1));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("to-stderr", result.Output, StringComparison.Ordinal);
        Assert.Contains("0123456789", result.Output, StringComparison.Ordinal);
        Assert.True(result.Output.Length <= ChildProcess.MaxCapturedChars, $"captured {result.Output.Length} characters");
    }

    [Fact]
    public void Dotnet_Children_Never_Leave_Build_Servers_Behind()
    {
        ProcessStartInfo start = ChildProcess.DotnetStartInfo(s_packArguments);

        Assert.Equal("1", start.Environment["MSBUILDDISABLENODEREUSE"]);
        Assert.Equal("0", start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"]);
        Assert.Contains("-nodeReuse:false", start.ArgumentList);
        Assert.Contains("--disable-build-servers", start.ArgumentList);
        Assert.Contains("-p:UseSharedCompilation=false", start.ArgumentList);
    }

    private static bool PerformanceAssertionsEnabled() => Environment.GetEnvironmentVariable("BRDOCS_PERF_ASSERTIONS") == "1";
}
