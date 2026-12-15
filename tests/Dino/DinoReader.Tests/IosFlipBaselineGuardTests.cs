namespace DinoReader.Tests;

/// <summary>
/// Slice 606 part 3: the iOS simulator's verdict judges each stall after a flip against a no-flip baseline measured in the same run. A source guard: the flow writes both baseline labels BEFORE its first flip,
/// the workflow's verdict step reads the same label prefix, and the layout notes go to layout-trace.log (the file the verdict reads) rather than only the hook log.
/// </summary>
public sealed class IosFlipBaselineGuardTests
{
    private const string BaselinePrefix = "baseline-";

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([RepoRoot(), .. parts]));

    [Fact]
    public void The_flow_measures_both_baselines_before_the_first_flip()
    {
        string flow = Read(".maestro", "dino", "ios-subscription-flip.yaml");
        int firstFlip = flow.IndexOf("dino-test://fake-subscription?state=expired", StringComparison.Ordinal);

        Assert.InRange(flow.IndexOf("main-stall?label=baseline-tab-switches", StringComparison.Ordinal), 0, firstFlip);
        Assert.InRange(flow.IndexOf("main-stall?label=baseline-background-return", StringComparison.Ordinal), 0, firstFlip);
    }

    [Fact]
    public void The_verdict_step_reads_the_baseline_and_fails_only_above_it()
    {
        string workflow = Read(".github", "workflows", "dinoreader-ios-sim.yml");

        Assert.Contains("since=" + BaselinePrefix, workflow);
        Assert.Contains("v - base >= 500", workflow);
        Assert.Contains("span >= 500", workflow);
        Assert.Contains("shelf rebuild ms=", workflow);
    }

    [Fact]
    public void The_layout_notes_reach_the_trace_file_the_verdict_reads()
    {
        string source = Read("src", "Dino", "DinoReader.App", "Testing", "MainThreadSpans.cs");

        Assert.Contains("LayoutPassTrace.Note($\"[Layout] after name=", source);
        Assert.Contains("LayoutPassTrace.Note($\"[Layout] uikit name=", source);
        Assert.DoesNotContain("TestHookLog.Write", source);
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !Directory.Exists(Path.Combine(dir, "src", "Dino", "DinoReader.App")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
