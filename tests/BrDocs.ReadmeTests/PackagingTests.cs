using System.IO.Compression;
using System.Xml.Linq;
using Xunit;

namespace BrDocsReadmeTests;

/// <summary>
/// 2026-12 review, P1-3: every package carries its README and icon. The packages are read from
/// <c>BRDOCS_PACKAGES_DIR</c> (set by CI after its pack step); without it the test packs the seven
/// libraries into a temporary folder itself, so it never passes vacuously.
/// </summary>
[Collection(SerialTests.Name)]
public sealed class PackagingTests
{
    private static readonly string[] s_packages =
    {
        "BrDocs", "BrDocs.DataAnnotations", "BrDocs.FluentValidation", "BrDocs.Json", "BrDocs.QrCode",
        "BrDocs.EntityFrameworkCore", "BrDocs.OpenApi",
    };

    [Fact]
    public void Every_Package_Has_Readme_And_Icon()
    {
        string directory = Environment.GetEnvironmentVariable("BRDOCS_PACKAGES_DIR") is { Length: > 0 } configured
            ? configured
            : PackAll();
        foreach (string id in s_packages)
        {
            string[] candidates = Directory.GetFiles(directory, id + ".*.nupkg")
                .Where(path => IsPackageOf(Path.GetFileName(path), id))
                .ToArray();
            string nupkg = Assert.Single(candidates);
            using ZipArchive archive = ZipFile.OpenRead(nupkg);
            Assert.NotNull(archive.GetEntry("README.md"));
            Assert.NotNull(archive.GetEntry("icon.png"));
            ZipArchiveEntry nuspec = Assert.Single(archive.Entries, entry => entry.FullName == id + ".nuspec");
            using Stream stream = nuspec.Open();
            XElement metadata = XDocument.Load(stream).Root!.Elements().Single(e => e.Name.LocalName == "metadata");
            Assert.Equal("README.md", metadata.Elements().Single(e => e.Name.LocalName == "readme").Value);
            Assert.Equal("icon.png", metadata.Elements().Single(e => e.Name.LocalName == "icon").Value);
            using StreamReader readme = new(archive.GetEntry("README.md")!.Open());
            Assert.StartsWith("# " + id, readme.ReadLine(), StringComparison.Ordinal);
        }
    }

    // "BrDocs.0.1.0.nupkg" belongs to BrDocs, "BrDocs.Json.0.1.0.nupkg" does not.
    private static bool IsPackageOf(string fileName, string id)
        => fileName.Length > id.Length + 1 && char.IsAsciiDigit(fileName[id.Length + 1]);

    private static string PackAll()
    {
        // dotnet test runs the net8.0 and net10.0 builds of this test in parallel processes, and
        // packing the same project from both writes the same obj/*.nuspec ("being used by another
        // process"). A named mutex serializes the self-packing across those processes.
        using Mutex mutex = new(initiallyOwned: false, "BrDocsReadmeTests.PackAll");
        try
        {
            // Bounded: a stuck packer in the other process must fail this test, not hang it.
            Assert.True(mutex.WaitOne(TimeSpan.FromMinutes(20)), "timed out waiting for the other test process to finish packing");
        }
        catch (AbandonedMutexException)
        {
            // The other process died while packing; the mutex is now owned by this thread.
        }
        try
        {
            return PackAllCore();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private static string PackAllCore()
    {
        string root = Path.GetDirectoryName(ReadmeFiles.Find("BrDocs.sln"))!;
        string output = Path.Combine(Path.GetTempPath(), "brdocs-pack-" + Guid.NewGuid().ToString("N"));
        foreach (string id in s_packages)
        {
            // ChildProcess never waits for the end of the output streams and turns off MSBuild
            // node reuse, the MSBuild server and the compiler server, which used to keep the pipe
            // open and hang the suite (2026-12 review follow-up).
            ChildProcess.Result result = ChildProcess.Run(
                ChildProcess.DotnetStartInfo(new[] { "pack", Path.Combine(root, "src", id, id + ".csproj"), "-c", "Release", "-o", output, "--nologo", "--no-restore" }),
                TimeSpan.FromMinutes(5));
            if (result.TimedOut || result.ExitCode != 0)
            {
                Assert.Fail($"dotnet pack {id} {(result.TimedOut ? "timed out" : "failed with exit code " + result.ExitCode)}:{Environment.NewLine}{result.Output}");
            }
        }
        return output;
    }
}
