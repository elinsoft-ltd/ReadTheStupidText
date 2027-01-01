using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 774 B4 and B5: the counts of the grown-ups' gate (<see cref="GateCounts"/>, <see cref="GateOrigins"/>), what the app sends for them, and that the Debug hook which answers the question is in no Release build.
/// The app project is MAUI code this test project does not build, so its source is read. The class name starts with <c>UiUsage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class UiUsageGateCountsTests
{
    private static (GateCounts Counts, List<string> Sent) Make(GateOrigin origin)
    {
        var sent = new List<string>();
        Action<GateOrigin> To(string name) => from => sent.Add($"{name}:{GateOrigins.NameOf(from)}");
        return (new GateCounts(origin, To(UsageEventName.GatePassed), To(UsageEventName.GateWrongAnswer), To(UsageEventName.GateLeft)), sent);
    }

    [Theory]
    [InlineData(GateOrigin.Lock, "lock")]
    [InlineData(GateOrigin.StoreTab, "store_tab")]
    [InlineData(GateOrigin.SettingsTab, "settings_tab")]
    [InlineData(GateOrigin.PlaylistsTab, "playlists_tab")]
    [InlineData(GateOrigin.PreviewEnd, "preview_end")]
    [InlineData(GateOrigin.Other, "other")]
    public void A_right_answer_counts_once_with_where_the_gate_was_opened_from(GateOrigin origin, string detail)
    {
        (GateCounts counts, List<string> sent) = Make(origin);

        counts.Passed();
        counts.Passed();
        counts.Left(); // closing after the answer is not giving up
        counts.WrongAnswer();

        Assert.Equal([$"gate_passed:{detail}"], sent);
    }

    [Fact]
    public void Leaving_counts_once_and_nothing_counts_after_it()
    {
        (GateCounts counts, List<string> sent) = Make(GateOrigin.StoreTab);

        counts.Left();
        counts.Left();
        counts.Passed();
        counts.WrongAnswer();

        Assert.Equal(["gate_left:store_tab"], sent);
    }

    [Fact]
    public void Each_wrong_answer_counts_and_the_end_still_counts_once()
    {
        (GateCounts counts, List<string> sent) = Make(GateOrigin.Lock);

        counts.WrongAnswer();
        counts.WrongAnswer();
        counts.Passed();

        Assert.Equal(["gate_wrong_answer:lock", "gate_wrong_answer:lock", "gate_passed:lock"], sent);
    }

    [Fact]
    public void Every_origin_has_one_distinct_name_and_the_Worker_lists_exactly_those_for_all_three_counts()
    {
        string[] names = Enum.GetValues<GateOrigin>().Select(GateOrigins.NameOf).Order(StringComparer.Ordinal).ToArray();
        string worker = SourceText.Read("worker/events/dino.ts");
        string list = Regex.Match(worker, @"const GATE_ORIGINS = \[(?<names>[^\]]*)\]").Groups["names"].Value;
        string[] listed = Regex.Matches(list, "\"([a-z_]+)\"").Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal).ToArray();

        Assert.Equal(names.Length, names.Distinct().Count());
        Assert.Equal(names, listed);
        foreach (string name in new[] { UsageEventName.GatePassed, UsageEventName.GateWrongAnswer, UsageEventName.GateLeft })
        {
            Assert.Contains($"  {name}: {{ sources: [NO_BOOK], detail: detailIn(GATE_ORIGINS) }},", worker);
        }
    }

    [Theory]
    [InlineData("GatePassed")]
    [InlineData("GateWrongAnswer")]
    [InlineData("GateLeft")]
    public void The_app_sends_only_the_origin_so_nothing_typed_can_reach_a_count(string count)
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/UiUsage.cs");

        Assert.Contains($"public static void {count}(GateOrigin origin) => Record(UsageEventName.{count}, GateOrigins.NameOf(origin));", source);
        Assert.Contains("GateCountsFor(GateOrigin origin) => new(origin, GatePassed, GateWrongAnswer, GateLeft);", source);
    }

    [Theory]
    [InlineData("src/Dino/DinoReader.App/Testing/GatePage.GateSolve.cs")]
    [InlineData("src/Dino/DinoReader.App/Testing/DinoTestCommands.GateSolve.cs")]
    public void The_hook_that_answers_the_question_is_in_no_Release_build(string file)
    {
        string debugOnly = "#" + "if DEBUG"; // built from two parts: the Windows-only guard scans test files for the literal marker
        string source = SourceText.Read(file).Replace("\r\n", "\n").Trim();

        Assert.StartsWith(debugOnly + "\n", source);
        Assert.EndsWith("\n#endif", source);
        Assert.Single(Regex.Matches(source, "^#", RegexOptions.Multiline), match => source[match.Index..].StartsWith("#endif", StringComparison.Ordinal)); // the first line's condition holds to the last line
        Assert.DoesNotContain("#else", source);

        string program = SourceText.Read("src/Dino/DinoReader.App/MauiProgram.cs");
        int call = program.IndexOf("ChainGateSolveHooks()", StringComparison.Ordinal);
        Assert.True(call > 0);
        Assert.True(program.LastIndexOf(debugOnly, call, StringComparison.Ordinal) > program.LastIndexOf("#endif", call, StringComparison.Ordinal), "the hook is chained outside the Debug block");
    }
}
