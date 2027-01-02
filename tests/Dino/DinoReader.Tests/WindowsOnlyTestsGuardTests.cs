using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>
/// Slice 726d: GitHub's Linux Release run of this project skips, or returns early from, the Windows-only, ffmpeg and Debug-only cases.
/// The `test-windows` job of dinoreader.yml runs them, so every test file with such a case must be named in that job.
/// </summary>
public class WindowsOnlyTestsGuardTests
{
    private static readonly string[] Markers = ["OperatingSystem.IsWindows()", "ffmpeg is not installed", "#if DEBUG"];

    // BookBuilderTests' one branch runs on Linux only, so the Linux job covers it; these other files only quote the markers.
    private static readonly string[] CoveredOnLinux = ["BookBuilderTests", nameof(StoreRowsFilterPageTests), nameof(UiUsageLayoutTraceWiringTests), nameof(WindowsOnlyTestsGuardTests), nameof(LockWaysUpdateTests)];

    [Fact]
    public void EveryTestFileWithAWindowsOnlyCase_IsNamedInTheWindowsJob()
    {
        var root = RepoRoot();
        var workflow = File.ReadAllText(Path.Combine(root, ".github", "workflows", "dinoreader.yml"));
        var project = Path.Combine(root, "tests", "Dino", "DinoReader.Tests");
        var missing = Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(Path.GetRelativePath(project, file)))
            .Where(file => HasMarker(File.ReadAllText(file)))
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !CoveredOnLinux.Contains(name))
            .Where(name => !Regex.IsMatch(workflow, $"\"DinoReader\\.Tests\\.{name}\""))
            .ToList();

        Assert.Empty(missing);
    }

    private static bool HasMarker(string text) => Markers.Any(marker => text.Contains(marker, StringComparison.Ordinal));

    private static bool IsBuildOutput(string relative) => relative.Split(Path.DirectorySeparatorChar)[0] is "bin" or "obj";

    private static string RepoRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "global.json")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("global.json not found above the test folder");
    }
}
