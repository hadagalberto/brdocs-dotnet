using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Xunit;

namespace BrDocsReadmeTests;

/// <summary>Tests that redirect <see cref="Console.Out"/> or spawn processes run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SerialTests
{
    /// <summary>The collection name.</summary>
    public const string Name = "Console";
}

/// <summary>Locates repository files from the test output directory.</summary>
internal static class ReadmeFiles
{
    public static string Find(string fileName)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
            directory = directory.Parent;
        }
        throw new FileNotFoundException($"Could not find '{fileName}' above the test output directory.", fileName);
    }

    /// <summary>Extracts the fenced blocks of one language, in document order.</summary>
    public static IReadOnlyList<string> Blocks(string markdown, string language)
    {
        List<string> blocks = new();
        string[] lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        StringBuilder? current = null;
        foreach (string line in lines)
        {
            if (current is null && line.Trim() == "```" + language)
            {
                current = new StringBuilder();
            }
            else if (current is not null && line.Trim() == "```")
            {
                blocks.Add(current.ToString());
                current = null;
            }
            else
            {
                current?.Append(line).Append('\n');
            }
        }
        return blocks;
    }
}

/// <summary>
/// 2026-12 review, P2-4: the README code is executed as written. Each <c>csharp</c> block of both
/// READMEs is extracted at test time and run, in order, as one Roslyn script session (later
/// blocks may use the types and variables of earlier ones, as the README text does). Every
/// <c>Console.WriteLine(...); // expected</c> comment is compared with the line the statement
/// printed under <see cref="CultureInfo.InvariantCulture"/>; a comment may append an explanation
/// in parentheses, e.g. <c>// 104 (Caixa Econômica Federal)</c>.
/// </summary>
[Collection(SerialTests.Name)]
public sealed class ExecutableReadmeTests
{
    private static readonly Regex s_writeLine = new(@"^\s*Console\.WriteLine\(.*\);\s*(?://\s*(?<expected>.*))?$", RegexOptions.CultureInvariant);

    public static TheoryData<string> Readmes => new() { "README.md", "README.pt-BR.md" };

    public static TheoryData<string> PackageReadmes
    {
        get
        {
            TheoryData<string> readmes = new()
            {
                "src/BrDocs.DataAnnotations/README.md",
                "src/BrDocs.EntityFrameworkCore/README.md",
                "src/BrDocs.FluentValidation/README.md",
                "src/BrDocs.Json/README.md",
                "src/BrDocs.QrCode/README.md",
            };
#if NET10_0_OR_GREATER
            readmes.Add("src/BrDocs.OpenApi/README.md");
#endif
            return readmes;
        }
    }

    [Theory]
    [MemberData(nameof(Readmes))]
    [MemberData(nameof(PackageReadmes))]
    public async Task Readme_Comments_Match_Output(string readme)
    {
        IReadOnlyList<string> blocks = ReadmeFiles.Blocks(File.ReadAllText(ReadmeFiles.Find(readme)), "csharp");
        Assert.NotEmpty(blocks);

        ScriptOptions options = ScriptOptions.Default
            .AddReferences(
                typeof(BrDocs.Cpf).Assembly,
                typeof(BrDocs.DataAnnotations.CpfAttribute).Assembly,
                typeof(BrDocs.EntityFrameworkCore.CpfValueConverter).Assembly,
                typeof(BrDocs.FluentValidation.BrDocsRuleExtensions).Assembly,
                typeof(BrDocs.Json.BrDocsJsonOptions).Assembly,
                typeof(BrDocs.QrCode.QrCode).Assembly,
                typeof(FluentValidation.AbstractValidator<>).Assembly,
                typeof(Microsoft.EntityFrameworkCore.DbContext).Assembly,
                typeof(System.ComponentModel.DataAnnotations.Validator).Assembly,
                typeof(System.Text.Json.JsonSerializer).Assembly)
            .AddImports("System", "System.Collections.Generic", "System.Linq");

#if NET10_0_OR_GREATER
        if (readme.Contains("BrDocs.OpenApi", StringComparison.Ordinal))
        {
            options = options.AddReferences(
                typeof(BrDocs.OpenApi.BrDocsOpenApiOptionsExtensions).Assembly,
                typeof(Microsoft.AspNetCore.Builder.WebApplication).Assembly,
                typeof(Microsoft.AspNetCore.OpenApi.OpenApiOptions).Assembly,
                typeof(Microsoft.AspNetCore.Builder.IApplicationBuilder).Assembly,
                typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly,
                typeof(Microsoft.Extensions.Hosting.IHost).Assembly,
                typeof(Microsoft.AspNetCore.Routing.IEndpointRouteBuilder).Assembly);
            // Dispose the configured sample without binding to a real network socket.
            blocks = [.. blocks, "await app.DisposeAsync();"];
        }
#endif

        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo uiCulture = CultureInfo.CurrentUICulture;
        TextWriter original = Console.Out;
        List<string> failures = new();
        ScriptState<object>? state = null;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            for (int i = 0; i < blocks.Count; i++)
            {
                StringWriter captured = new() { NewLine = "\n" };
                Console.SetOut(captured);
                try
                {
                    state = state is null
                        ? await CSharpScript.RunAsync(blocks[i], options)
                        : await state.ContinueWithAsync(blocks[i], options);
                }
                catch (CompilationErrorException error)
                {
                    failures.Add($"{readme} block {i + 1} does not compile: {string.Join("; ", error.Diagnostics)}");
                    continue;
                }
                finally
                {
                    Console.SetOut(original);
                }
                Compare(readme, i + 1, blocks[i], captured.ToString(), failures);
            }
        }
        finally
        {
            Console.SetOut(original);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Theory]
    [MemberData(nameof(Readmes))]
    public void Readme_Shell_Commands_Are_Runnable(string readme)
    {
        string root = Path.GetDirectoryName(ReadmeFiles.Find("BrDocs.sln"))!;
        IEnumerable<string> commands = ReadmeFiles.Blocks(File.ReadAllText(ReadmeFiles.Find(readme)), "shell")
            .SelectMany(block => block.Split('\n'))
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("dotnet run", StringComparison.Ordinal));
        int checkedCommands = 0;
        foreach (string command in commands)
        {
            string[] words = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int project = Array.IndexOf(words, "--project");
            Assert.True(project > 0 && project + 1 < words.Length, $"'{command}' names no --project");
            string path = Path.Combine(root, words[project + 1]);
            string csproj = Directory.Exists(path) ? Directory.GetFiles(path, "*.csproj").Single() : path;
            Assert.True(File.Exists(csproj), $"'{command}': project {csproj} does not exist");
            XElement? frameworks = XDocument.Load(csproj).Descendants("TargetFrameworks").FirstOrDefault();
            int separator = Array.IndexOf(words, "--");
            string[] dotnetArgs = separator < 0 ? words : words[..separator];
            if (frameworks is not null && frameworks.Value.Contains(';', StringComparison.Ordinal))
            {
                int framework = Math.Max(Array.IndexOf(dotnetArgs, "-f"), Array.IndexOf(dotnetArgs, "--framework"));
                Assert.True(framework > 0 && framework + 1 < dotnetArgs.Length, $"'{command}' must pass -f: {csproj} targets {frameworks.Value}");
                Assert.Contains(dotnetArgs[framework + 1], frameworks.Value.Split(';'));
            }
            if (File.ReadAllText(csproj).Contains("BenchmarkDotNet", StringComparison.Ordinal))
            {
                // Without a filter BenchmarkSwitcher prompts interactively.
                Assert.True(separator > 0 && words.Skip(separator).Contains("--filter"), $"'{command}' must pass --filter after --");
            }
            checkedCommands++;
        }
        Assert.True(checkedCommands >= 2, $"{readme}: expected the sample and benchmark commands");
    }

    // 2026-12 review follow-up: `dotnet nuget add source` without --configfile writes the source
    // into the user-wide NuGet.Config (%AppData%\NuGet or ~/.nuget/NuGet), which changes every
    // other project of the reader. The README must create a folder-local nuget.config first and
    // add the feed to that file only. CI's package-consumption job runs these same commands and
    // checks that the user-level configuration did not change.
    [Theory]
    [MemberData(nameof(Readmes))]
    public void Readme_Adds_The_Local_Feed_To_A_Project_Nuget_Config(string readme)
    {
        string[] lines = ReadmeFiles.Blocks(File.ReadAllText(ReadmeFiles.Find(readme)), "shell")
            .SelectMany(block => block.Split('\n'))
            .Select(line => line.Trim())
            .ToArray();
        int create = Array.IndexOf(lines, "dotnet new nugetconfig");
        Assert.True(create >= 0, $"{readme} must create a project nuget.config with 'dotnet new nugetconfig'");
        int[] adds = Enumerable.Range(0, lines.Length)
            .Where(i => lines[i].StartsWith("dotnet nuget add source", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(adds);
        foreach (int add in adds)
        {
            Assert.True(add > create, $"{readme}: '{lines[add]}' runs before the nuget.config exists");
            Assert.EndsWith("--configfile nuget.config", lines[add], StringComparison.Ordinal);
        }
        // Prose outside the shell blocks must not show the user-wide form either.
        foreach (string line in File.ReadAllLines(ReadmeFiles.Find(readme)))
        {
            if (line.Contains("nuget add source", StringComparison.Ordinal))
            {
                Assert.Contains("--configfile", line, StringComparison.Ordinal);
            }
        }
    }

    private static void Compare(string readme, int block, string code, string output, List<string> failures)
    {
        List<string?> expectations = code.Split('\n')
            .Select(line => s_writeLine.Match(line))
            .Where(match => match.Success)
            .Select(match => match.Groups["expected"].Success ? match.Groups["expected"].Value.Trim() : null)
            .ToList();
        string[] printed = output.Length == 0 ? Array.Empty<string>() : output.TrimEnd('\n').Split('\n');
        if (printed.Length != expectations.Count)
        {
            failures.Add($"{readme} block {block}: {expectations.Count} Console.WriteLine statements but {printed.Length} lines printed");
            return;
        }
        for (int i = 0; i < printed.Length; i++)
        {
            string? expected = expectations[i];
            if (expected is null || expected.Length == 0)
            {
                continue;
            }
            string actual = printed[i];
            bool matches = expected == actual
                || expected.StartsWith(actual + " (", StringComparison.Ordinal);
            if (!matches)
            {
                failures.Add($"{readme} block {block}, WriteLine #{i + 1}: comment says '{expected}' but the code printed '{actual}'");
            }
        }
    }
}
