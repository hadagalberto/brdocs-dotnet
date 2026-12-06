#if NET10_0_OR_GREATER
using System.Diagnostics;
using System.Xml.Linq;
using Xunit;

namespace BrDocsReadmeTests;

[Collection(SerialTests.Name)]
public sealed class DocumentationCommandTests
{
    private static string Root => Path.GetDirectoryName(ReadmeFiles.Find("BrDocs.sln"))!;

    [Theory]
    [MemberData(nameof(ExecutableReadmeTests.Readmes), MemberType = typeof(ExecutableReadmeTests))]
    public void Local_feed_installation_commands_configure_the_project(string readme)
    {
        string[] lines = ShellLines(readme);
        string[] addSource = Arguments(lines.Single(line => line.StartsWith("dotnet nuget add source ", StringComparison.Ordinal)));
        string[] addPackage = Arguments(lines.Single(line => line.StartsWith("dotnet add package ", StringComparison.Ordinal)));
        string[] template = Arguments(lines.Single(line => line == "dotnet new nugetconfig"));

        // No package lookup or account is needed to check the project NuGet config
        // and PackageReference produced by the commands documented by Microsoft.
        string scratch = Directory.CreateTempSubdirectory("brdocs-docs-").FullName;
        try
        {
            addSource[3] = Directory.CreateDirectory(Path.Combine(scratch, "artifacts")).FullName;
            // A temporary directory can sit under the solution when TEMP is
            // redirected. Keep NuGet and MSBuild project discovery inside it.
            File.WriteAllText(Path.Combine(scratch, "Directory.Build.props"), "<Project />");
            File.WriteAllText(Path.Combine(scratch, "Directory.Build.targets"), "<Project />");
            File.WriteAllText(Path.Combine(scratch, "Directory.Packages.props"), "<Project />");
            File.WriteAllText(Path.Combine(scratch, "Sample.csproj"), """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""");
            Run(scratch, template);
            Run(scratch, addSource);
            Run(scratch, [.. addPackage, "--no-restore"]);

            XElement source = Assert.Single(XDocument.Load(Path.Combine(scratch, "nuget.config")).Descendants("add"),
                element => (string?)element.Attribute("key") == "brdocs-local");
            Assert.Equal(addSource[3], (string?)source.Attribute("value"));
            XElement package = Assert.Single(XDocument.Load(Path.Combine(scratch, "Sample.csproj")).Descendants("PackageReference"));
            Assert.Equal("BrDocs", (string?)package.Attribute("Include"));
            Assert.Equal("0.1.0", (string?)package.Attribute("Version") ?? (string?)package.Element("Version"));
        }
        finally
        {
            Directory.Delete(scratch, recursive: true);
        }
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("README.pt-BR.md")]
    [InlineData("CONTRIBUTING.md")]
    public void Benchmark_command_discovers_the_documented_benchmarks(string readme)
    {
        string command = ShellLines(readme).Single(line => line.Contains("--project benchmarks/", StringComparison.Ordinal));
        // BenchmarkDotNet --list uses the documented filter but only lists matching methods.
        string output = Run(Root, RunArguments(command, "--list", "flat"));
        Assert.Contains("BrDocs.Benchmarks.DocumentsBenchmarks.", output, StringComparison.Ordinal);
        Assert.Contains("BrDocs.Benchmarks.PixBenchmarks.", output, StringComparison.Ordinal);
        Assert.Contains("BrDocs.Benchmarks.ParseBenchmarks.", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Verification_example_reports_aggregate_results_from_a_synthetic_csv()
    {
        string command = ShellLines("docs/verification.md").Single(line => line.Contains("--file", StringComparison.Ordinal));
        string scratch = Directory.CreateTempSubdirectory("brdocs-titulo-").FullName;
        try
        {
            string csv = Path.Combine(scratch, "synthetic.csv");
            // TSE formula: 1..8 weighted by 2..9 gives 240 % 11 = 9.
            // For DF, 2*7 + 0*8 + 9*9 = 95, giving DV2 = 7. Alter that digit for the invalid row.
            File.WriteAllText(csv, "NR_TITULO_ELEITORAL_CANDIDATO\n123456782097\n123456782098\n#NULO#\n");
            string[] args = RunArguments(command);
            args[^1] = csv;
            string output = Run(Root, args);
            Assert.Contains("rows: 3; sentinel/non-numeric: 1", output, StringComparison.Ordinal);
            Assert.Contains("1 valid, 1 invalid (50.000% valid)", output, StringComparison.Ordinal);
            Assert.DoesNotContain("123456782097", output, StringComparison.Ordinal);
            Assert.DoesNotContain("123456782098", output, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(scratch, recursive: true);
        }
    }

    private static string[] ShellLines(string path) => ReadmeFiles.Blocks(File.ReadAllText(ReadmeFiles.Find(path)), "shell")
        .SelectMany(block => block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .ToArray();

    private static string[] Arguments(string line) => line.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Skip(1).Select(argument => argument.Trim('"')).ToArray();

    private static string[] RunArguments(string line, params string[] arguments)
    {
        string[] words = Arguments(line);
        int separator = Array.IndexOf(words, "--");
        int config = Array.IndexOf(words, "-c") + 1;
        words[config] = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        return [.. words[..separator], "--no-build", .. words[separator..], .. arguments];
    }

    private static string Run(string workingDirectory, string[] args)
    {
        ProcessStartInfo start = new("dotnet") { WorkingDirectory = workingDirectory };
        foreach (string arg in args)
        {
            start.ArgumentList.Add(arg);
        }
        ChildProcess.Result result = ChildProcess.Run(start, TimeSpan.FromSeconds(45));
        Assert.False(result.TimedOut, result.Output);
        Assert.True(result.ExitCode == 0, result.Output);
        return result.Output;
    }
}
#endif
