using Xunit;

namespace BrDocsReadmeTests;

/// <summary>
/// 2026-12 review follow-up: <c>.github/workflows/release.yml</c> used to push all seven packages
/// to NuGet.org on any <c>v*</c> tag push, with no gate. The rule it must follow now (and the one
/// the other repositories of the organisation follow) is: manual runs only; a <c>publish</c>
/// boolean input that defaults to false (a dry run that packs, validates and uploads artifacts);
/// the push step runs only when <c>publish</c> is true AND the run is on a <c>v*</c> tag. These
/// are plain-text checks of the workflow file, so they need no YAML library.
/// </summary>
public sealed class ReleaseWorkflowTests
{
    private static readonly string[] s_manualOnly = { "workflow_dispatch:" };

    private static string[] Lines()
        => File.ReadAllLines(Path.Combine(Path.GetDirectoryName(ReadmeFiles.Find("BrDocs.sln"))!, ".github", "workflows", "release.yml"));

    // The lines of a top-level ("on:") or nested block: every following line indented deeper.
    private static List<string> Block(string[] lines, int header)
    {
        int indent = lines[header].Length - lines[header].TrimStart().Length;
        List<string> block = new();
        for (int i = header + 1; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.Trim().Length == 0 || line.TrimStart().StartsWith('#'))
            {
                continue;
            }
            if (line.Length - line.TrimStart().Length <= indent)
            {
                break;
            }
            block.Add(line);
        }
        return block;
    }

    [Fact]
    public void Release_Runs_Only_On_Manual_Dispatch()
    {
        string[] lines = Lines();
        int on = Array.FindIndex(lines, line => line.TrimEnd() == "on:");
        Assert.True(on >= 0, "release.yml has no block-style 'on:' trigger");
        List<string> triggers = Block(lines, on)
            .Where(line => line.Length - line.TrimStart().Length == 2)
            .Select(line => line.Trim())
            .ToList();
        Assert.Equal(s_manualOnly, triggers);
    }

    [Fact]
    public void Publish_Input_Is_A_Boolean_That_Defaults_To_False()
    {
        string[] lines = Lines();
        int publish = Array.FindIndex(lines, line => line.Trim() == "publish:" && line.StartsWith("      ", StringComparison.Ordinal));
        Assert.True(publish >= 0, "workflow_dispatch has no 'publish' input");
        List<string> input = Block(lines, publish).Select(line => line.Trim()).ToList();
        Assert.Contains("type: boolean", input);
        Assert.Contains("default: false", input);
    }

    [Fact]
    public void Only_The_Gated_Step_Pushes_To_NuGet()
    {
        string[] lines = Lines();
        int[] pushes = Enumerable.Range(0, lines.Length)
            .Where(i => lines[i].Contains("nuget push", StringComparison.Ordinal) && !lines[i].TrimStart().StartsWith('#'))
            .ToArray();
        int push = Assert.Single(pushes);
        int step = Array.FindLastIndex(lines, push, line => line.TrimStart().StartsWith("- name:", StringComparison.Ordinal));
        Assert.True(step >= 0);
        string condition = Assert.Single(
            lines[step..push].Select(line => line.Trim()), line => line.StartsWith("if:", StringComparison.Ordinal));
        Assert.Contains("inputs.publish", condition, StringComparison.Ordinal);
        Assert.Contains("github.ref_type == 'tag'", condition, StringComparison.Ordinal);
        Assert.Contains("startsWith(github.ref_name, 'v')", condition, StringComparison.Ordinal);
        Assert.Contains("&&", condition, StringComparison.Ordinal);
        Assert.DoesNotContain("||", condition, StringComparison.Ordinal);
    }
}
