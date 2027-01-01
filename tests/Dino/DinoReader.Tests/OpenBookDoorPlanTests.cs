using DinoReader.BookBuilder;
using DinoReader.Core;
using DinoReader.Testing;

namespace DinoReader.Tests;

// Slice 801: the open-book test hook waits for a closed door that can still open, answers at once when it cannot (or when the flow staged a closed book), and names the reason.
public sealed class OpenBookDoorPlanTests
{
    private int _asks;
    private int _pauses;
    private readonly List<string> _log = [];

    private Task<string?> Wait(Func<int, BookDoorAnswer> doorAtPause, bool checkOnly = false) =>
        OpenBookDoorPlan.WaitAsync(() => doorAtPause(_pauses), () => _asks++, checkOnly, _ => { _pauses++; return Task.CompletedTask; }, _log.Add);

    private static BookDoorAnswer Closed(BookDoorReason reason) => BookDoorAnswer.Closed(reason);

    [Fact]
    public async Task An_open_door_is_never_waited_for_and_no_sound_is_asked_for()
    {
        Assert.Null(await Wait(_ => BookDoorAnswer.Open));
        Assert.Equal((0, 0), (_asks, _pauses));
        Assert.Empty(_log);
    }

    [Fact]
    public async Task A_sound_on_its_way_is_asked_for_once_and_the_book_opens_when_it_lands()
    {
        Assert.Null(await Wait(pause => pause < 12 ? Closed(BookDoorReason.Coming) : BookDoorAnswer.Open));
        Assert.Equal((1, 12), (_asks, _pauses));
        Assert.Equal(["[OpenBook] door closed reason=coming after 0 s", "[OpenBook] door opened after 3 s"], _log);
    }

    [Fact]
    public async Task A_list_that_comes_in_during_the_wait_makes_the_hook_ask_again()
    {
        Assert.Null(await Wait(pause => pause switch { < 4 => Closed(BookDoorReason.Offline), < 8 => Closed(BookDoorReason.Coming), _ => BookDoorAnswer.Open }));
        Assert.Equal(2, _asks);
    }

    [Theory]
    [InlineData(BookDoorReason.Coming, "coming")]
    [InlineData(BookDoorReason.Failed, "failed")]
    [InlineData(BookDoorReason.Offline, "offline")]
    public async Task At_the_limit_the_answer_names_the_reason(BookDoorReason reason, string word)
    {
        Assert.Equal($"failed closed reason={word} after 25 s", await Wait(_ => Closed(reason)));
        Assert.Equal(OpenBookDoorPlan.LimitMilliseconds / OpenBookDoorPlan.RetryMilliseconds, _pauses);
    }

    [Theory]
    [InlineData(BookDoorReason.NewerApp, "newer_app")]
    [InlineData(BookDoorReason.NotListed, "not_listed")]
    public async Task A_reason_that_cannot_clear_is_answered_at_once(BookDoorReason reason, string word)
    {
        Assert.Equal($"failed closed reason={word} after 0 s", await Wait(_ => Closed(reason)));
        Assert.Equal(0, _pauses);
    }

    [Fact]
    public async Task A_wait_ends_when_the_reason_turns_into_one_that_cannot_clear()
    {
        Assert.Equal("failed closed reason=not_listed after 1 s", await Wait(pause => Closed(pause < 4 ? BookDoorReason.Offline : BookDoorReason.NotListed)));
    }

    [Fact]
    public async Task A_flow_that_staged_a_closed_book_gets_the_answer_at_once_and_the_sound_is_still_asked_for()
    {
        Assert.Equal("failed closed reason=coming after 0 s", await Wait(_ => Closed(BookDoorReason.Coming), checkOnly: true));
        Assert.Equal((1, 0), (_asks, _pauses));
    }

    [Fact]
    public void The_limit_stays_under_the_wait_of_the_flows_and_the_phone_checks()
    {
        string device = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "tools", "phone", "checks", "_device.ps1"));
        Assert.Contains("$script:HookAnswerSeconds = 30", device);
        Assert.InRange(OpenBookDoorPlan.LimitMilliseconds, 1, 27000); // 30 s, less the time the page takes to show
    }

    // The app heads are not built here, so the wiring is pinned by the source: both hooks wait, then open through the one funnel that asks the door itself.
    [Theory]
    [InlineData("DinoTestCommands.cs")]
    [InlineData("OpenBookRequestHook.cs")]
    public void Both_hooks_wait_for_the_door_and_open_through_the_common_funnel(string file)
    {
        string source = Hook(file);
        Assert.Contains("WaitForDoorAsync(services, story", source);
        Assert.Contains("GetRequiredService<StoryActions>().ReadAsync(", source);
    }

    [Fact]
    public void The_door_argument_reaches_the_app_as_a_launch_argument() =>
        Assert.Contains("OpenBookDoorPlan.DoorKey,", Hook("DinoTestCommands.cs"));

    private static string Hook(string file) => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Testing", file));
}
