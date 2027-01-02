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
        Action<GateOrigin, LockDoor> To(string name) => (from, method) => sent.Add($"{name}:{GateCounts.Detail(from, method)}");
        return (new GateCounts(origin, To(UsageEventName.GatePassed), To(UsageEventName.GateWrongAnswer), from => sent.Add($"{UsageEventName.GateLeft}:{GateOrigins.NameOf(from)}")), sent);
    }

    private static (LockWayCounts Counts, List<string> Sent) MakeWays()
    {
        var sent = new List<string>();
        return (new LockWayCounts(next => sent.Add($"{UsageEventName.GateFaceFailed}:{next}"), end => sent.Add($"{UsageEventName.PasscodeForgot}:{end}")), sent);
    }

    [Theory]
    [InlineData(LockDoor.Face, "lock:face")]
    [InlineData(LockDoor.Passcode, "lock:passcode")]
    [InlineData(LockDoor.Sum, "lock:sum")]
    [InlineData(LockDoor.PhoneCode, "lock:phone_code")]
    public void The_way_that_opened_the_lock_is_counted(LockDoor method, string detail)
    {
        (GateCounts counts, List<string> sent) = Make(GateOrigin.Lock);

        counts.WrongAnswer(method);
        counts.Passed(method);

        Assert.Equal([$"gate_wrong_answer:{detail}", $"gate_passed:{detail}"], sent);
    }

    [Theory]
    [InlineData(LockDoor.Face, "retry")]
    [InlineData(LockDoor.Passcode, "passcode")]
    [InlineData(LockDoor.Sum, "sum")]
    [InlineData(LockDoor.PhoneCode, "phone_code")]
    public void A_failed_face_counts_once_with_what_was_done_next(LockDoor chosen, string next)
    {
        (LockWayCounts counts, List<string> sent) = MakeWays();

        counts.Chose(chosen); // nothing failed yet
        counts.FaceFailed();
        counts.Chose(chosen);
        counts.Chose(chosen);

        Assert.Equal([$"gate_face_failed:{next}"], sent);
    }

    [Fact]
    public void Leaving_after_a_failed_face_counts_as_left()
    {
        (LockWayCounts counts, List<string> sent) = MakeWays();

        counts.FaceFailed();
        counts.LeftTheLock();

        Assert.Equal(["gate_face_failed:left"], sent);
    }

    [Theory]
    [InlineData(LockDoor.PhoneCode, "phone_code")]
    [InlineData(LockDoor.Sum, "sum")]
    public void A_forgotten_passcode_counts_once_how_it_was_proven(LockDoor proof, string end)
    {
        (LockWayCounts counts, List<string> sent) = MakeWays();

        counts.ForgotPressed();
        counts.ForgotProven(proof);
        counts.LeftTheLock();

        Assert.Equal([$"passcode_forgot:{end}"], sent);
    }

    [Fact]
    public void A_forgotten_passcode_that_is_given_up_counts_as_cancelled()
    {
        (LockWayCounts counts, List<string> sent) = MakeWays();

        counts.ForgotPressed();
        counts.ForgotCancelled();
        counts.ForgotPressed();
        counts.Chose(LockDoor.Passcode);
        counts.ForgotPressed();
        counts.LeftTheLock();

        Assert.Equal(Enumerable.Repeat("passcode_forgot:cancelled", 3), sent);
    }

    [Fact]
    public void The_Worker_lists_exactly_the_words_the_lock_sends()
    {
        string worker = SourceText.Read("worker/events/dino.ts");

        Assert.Equal(LockDoors.Names, WorkerList(worker, "LOCK_METHODS"));
        Assert.Equal(LockWayCounts.FaceNexts, WorkerList(worker, "FACE_FAILED_NEXTS"));
        Assert.Equal(LockWayCounts.ForgotEnds, WorkerList(worker, "PASSCODE_FORGOT_ENDS"));
        Assert.Equal(PasscodeUsage.Wheres, WorkerList(worker, "PASSCODE_WHERES"));
        Assert.Contains("  gate_face_failed: { sources: [NO_BOOK], detail: detailIn(FACE_FAILED_NEXTS) },", worker);
        Assert.Contains("  passcode_forgot: { sources: [NO_BOOK], detail: detailIn(PASSCODE_FORGOT_ENDS) },", worker);
    }

    private static string[] WorkerList(string worker, string name) =>
        [.. Regex.Matches(Regex.Match(worker, $@"const {name} = \[(?<names>[^\]]*)\]").Groups["names"].Value, "\"([a-z_]+)\"").Select(match => match.Groups[1].Value)];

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

        counts.Passed(LockDoor.Sum);
        counts.Passed(LockDoor.Sum);
        counts.Left(); // closing after the answer is not giving up
        counts.WrongAnswer(LockDoor.Sum);

        Assert.Equal([$"gate_passed:{detail}:sum"], sent);
    }

    [Fact]
    public void Leaving_counts_once_and_nothing_counts_after_it()
    {
        (GateCounts counts, List<string> sent) = Make(GateOrigin.StoreTab);

        counts.Left();
        counts.Left();
        counts.Passed(LockDoor.Sum);
        counts.WrongAnswer(LockDoor.Sum);

        Assert.Equal(["gate_left:store_tab"], sent);
    }

    [Fact]
    public void Each_wrong_answer_counts_and_the_end_still_counts_once()
    {
        (GateCounts counts, List<string> sent) = Make(GateOrigin.Lock);

        counts.WrongAnswer(LockDoor.Sum);
        counts.WrongAnswer(LockDoor.Sum);
        counts.Passed(LockDoor.Sum);

        Assert.Equal(["gate_wrong_answer:lock:sum", "gate_wrong_answer:lock:sum", "gate_passed:lock:sum"], sent);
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
        foreach (string name in new[] { UsageEventName.GatePassed, UsageEventName.GateWrongAnswer })
        {
            Assert.Contains($"  {name}: {{ sources: [NO_BOOK], detail: gateDetail }},", worker); // Slice 826 D6: "<origin>:<method>", and the origin alone from released apps
        }

        Assert.Contains($"  {UsageEventName.GateLeft}: {{ sources: [NO_BOOK], detail: detailIn(GATE_ORIGINS) }},", worker);
    }

    [Theory]
    [InlineData("GatePassed")]
    [InlineData("GateWrongAnswer")]
    public void The_app_sends_only_the_origin_and_the_way_so_nothing_typed_can_reach_a_count(string count)
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/UiUsage.cs");

        Assert.Contains($"public static void {count}(GateOrigin origin, LockDoor method) => RecordLock(UsageEventName.{count}, GateCounts.Detail(origin, method));", source);
        Assert.Contains("public static void GateLeft(GateOrigin origin) => Record(UsageEventName.GateLeft, GateOrigins.NameOf(origin));", source);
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
