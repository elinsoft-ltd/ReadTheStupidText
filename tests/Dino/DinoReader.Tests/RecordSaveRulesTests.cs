using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 735: a take that did not save is never dropped without the person choosing it, and a good later take is the clip that is saved.</summary>
public sealed class RecordSaveRulesTests
{
    private sealed record FakeTake(string Path);

    [Fact]
    public void A_take_that_did_not_save_stays_unsaved_and_the_page_may_not_move_on()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake failed = new("failed.m4a");

        slot.HoldUnsaved(failed);

        Assert.Same(failed, slot.Take);
        Assert.True(slot.Unsaved);
        Assert.False(RecordSaveRules.MayMoveOn(slot.Unsaved));
        Assert.True(RecordSaveRules.LeaveAsks(slot.Unsaved));
        Assert.False(RecordSaveRules.EdgeSwipeAllowed(backShown: true, slot.Unsaved));
        Assert.False(RecordSaveRules.MayReplaceTake(slot.Unsaved));
    }

    [Fact]
    public void With_nothing_unsaved_the_page_moves_on_and_the_edge_swipe_follows_Back()
    {
        Assert.True(RecordSaveRules.MayMoveOn(unsaved: false));
        Assert.False(RecordSaveRules.LeaveAsks(unsaved: false));
        Assert.True(RecordSaveRules.EdgeSwipeAllowed(backShown: true, waiting: false));
        Assert.False(RecordSaveRules.EdgeSwipeAllowed(backShown: false, waiting: false));
        Assert.True(RecordSaveRules.MayReplaceTake(unsaved: false));
    }

    [Fact]
    public void A_good_later_take_is_the_clip_saved_and_the_failed_take_and_its_file_go()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake failed = new("failed.m4a");
        FakeTake good = new("good.m4a");
        slot.HoldUnsaved(failed);

        FakeTake? letGo = slot.Saved(good);

        Assert.Same(failed, letGo); // the page deletes this take's file
        Assert.Null(slot.Take);
        Assert.False(slot.Unsaved);
        Assert.Null(slot.TakeForSave()); // Next has nothing left to save over the good clip
    }

    [Fact]
    public void A_later_take_that_did_not_save_either_replaces_the_failed_one_and_the_earlier_file_goes()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake first = new("first.m4a");
        FakeTake second = new("second.m4a");
        slot.HoldUnsaved(first);

        Assert.Same(first, slot.HoldUnsaved(second));
        Assert.Same(second, slot.Take);
        Assert.True(slot.Unsaved);
    }

    [Fact]
    public void A_retry_takes_the_take_out_to_save_it_and_gives_it_back_when_the_save_fails_again()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake take = new("take.m4a");
        slot.HoldUnsaved(take);

        FakeTake? saving = slot.TakeForSave();
        Assert.Same(take, saving);
        Assert.Null(slot.Take);

        Assert.Null(slot.HoldUnsaved(saving!));
        Assert.Same(take, slot.Take);
        Assert.True(slot.Unsaved);
    }

    [Fact]
    public void Only_Leave_without_saving_drops_the_take_and_returns_it_for_its_file_to_go()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake take = new("take.m4a");
        slot.HoldUnsaved(take);

        Assert.Same(take, slot.Drop());
        Assert.Null(slot.Take);
        Assert.False(slot.Unsaved);
    }

    [Fact]
    public void A_waiting_take_over_a_kept_clip_is_not_unsaved()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake earlier = new("earlier.m4a");
        FakeTake later = new("later.m4a");
        slot.Hold(earlier);

        Assert.False(slot.Unsaved);
        Assert.Same(earlier, slot.Hold(later));
        Assert.True(RecordSaveRules.MayMoveOn(slot.Unsaved));
    }

    [Fact]
    public void The_count_detail_is_where_and_outcome_and_the_Worker_takes_exactly_those()
    {
        Assert.Equal("first:shown", RecordSaveRules.Detail(RecordSaveWhere.First, RecordSaveOutcome.Shown));
        Assert.Equal("next:retry_saved", RecordSaveRules.Detail(RecordSaveWhere.Next, RecordSaveOutcome.RetrySaved));
        Assert.Equal("back_swipe:retry_failed", RecordSaveRules.Detail(RecordSaveWhere.BackSwipe, RecordSaveOutcome.RetryFailed));
        Assert.Equal("leave:left_unsaved", RecordSaveRules.Detail(RecordSaveWhere.Leave, RecordSaveOutcome.LeftUnsaved));

        string source = WorkerEventsSource.Read(StarterBuilder.RepoRoot());
        Assert.Contains($"RECORD_SAVE_WHERE = {Listed(RecordSaveRules.WhereNames)}", source);
        Assert.Contains($"RECORD_SAVE_OUTCOMES = {Listed(RecordSaveRules.OutcomeNames)}", source);
        Assert.Contains("  record_save_failed: {", source);
    }

    private static string Listed(IEnumerable<string> values) => $"[{string.Join(", ", values.Select(v => $"\"{v}\""))}]";

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, true)] // a dismissed dialog answers false: never drops, tries again
    [InlineData(false, true, false, true)]
    [InlineData(false, false, false, false)] // Not now
    public void Only_the_pressed_Leave_without_saving_drops_the_take(bool leaving, bool answer, bool drops, bool triesAgain)
    {
        Assert.Equal(drops, RecordSaveRules.DropsTake(leaving, answer));
        Assert.Equal(triesAgain, RecordSaveRules.TriesAgain(leaving, answer));
    }

    [Fact]
    public void Keep_the_old_one_drops_an_unsaved_take_and_its_file()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake failed = new("failed.m4a");
        slot.HoldUnsaved(failed);

        Assert.Same(failed, slot.Drop());
        Assert.Null(slot.Take);
        Assert.False(slot.Unsaved);
        Assert.Equal("next:left_unsaved", RecordSaveRules.Detail(RecordSaveWhere.Next, RecordSaveOutcome.LeftUnsaved));
    }

    [Fact]
    public void Over_a_kept_clip_a_take_recorded_over_a_failed_one_is_held_not_saved_and_the_failed_one_goes()
    {
        Assert.False(RecordSaveRules.SavesAtOnce(pieceHasClip: true));
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake failed = new("failed.m4a");
        FakeTake later = new("later.m4a");
        slot.HoldUnsaved(failed);

        Assert.Same(failed, slot.Hold(later)); // the page deletes the failed take's file
        Assert.Same(later, slot.Take);
        Assert.True(slot.Waiting);
        Assert.False(slot.Unsaved);
    }

    [Fact]
    public void Only_a_piece_with_no_clip_saves_a_take_at_once()
    {
        Assert.True(RecordSaveRules.SavesAtOnce(pieceHasClip: false));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)] // a first take that did not save: no old one to keep
    [InlineData(false, false, false)]
    public void Old_take_and_Keep_the_old_one_exist_only_over_a_clip(bool hasClip, bool waiting, bool keepOld)
    {
        Assert.Equal(hasClip, RecordSaveRules.OldTakeButtonsShown(hasClip));
        Assert.Equal(keepOld, RecordSaveRules.KeepOldAllowed(hasClip, waiting));
    }

    [Fact]
    public void The_edge_swipe_is_off_while_any_take_waits_saved_or_not()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        Assert.True(RecordSaveRules.EdgeSwipeAllowed(backShown: true, slot.Waiting));

        slot.Hold(new FakeTake("held.m4a"));
        Assert.False(slot.Unsaved);
        Assert.False(RecordSaveRules.EdgeSwipeAllowed(backShown: true, slot.Waiting));

        slot.HoldUnsaved(new FakeTake("failed.m4a"));
        Assert.False(RecordSaveRules.EdgeSwipeAllowed(backShown: true, slot.Waiting));
    }

    [Fact]
    public void The_edge_swipe_stays_off_while_a_save_runs_though_the_slot_is_empty()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        slot.Hold(new FakeTake("held.m4a"));
        slot.TakeForSave(); // the slot is empty while the take is saved

        Assert.False(slot.Waiting);
        Assert.False(RecordSaveRules.EdgeSwipeAllowed(backShown: true, slot.Waiting, saving: true));
        Assert.True(RecordSaveRules.EdgeSwipeAllowed(backShown: true, slot.Waiting, saving: false));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Keep_the_old_one_hands_back_the_take_to_delete_and_says_whether_it_had_not_saved(bool unsaved, bool counted)
    {
        var slot = new RecordTakeSlot<FakeTake>();
        FakeTake take = new("new.m4a");
        _ = unsaved ? slot.HoldUnsaved(take) : slot.Hold(take);

        KeepOldResult<FakeTake>? result = RecordSaveRules.KeepOld(slot, pieceHasClip: true);

        Assert.Same(take, result?.Dropped); // the page deletes this file
        Assert.Equal(counted, result?.WasUnsaved); // the page counts left_unsaved only for a take that did not save
        Assert.False(slot.Waiting);
    }

    [Fact]
    public void Keep_the_old_one_does_nothing_without_an_old_clip_or_without_a_waiting_take()
    {
        var slot = new RecordTakeSlot<FakeTake>();
        Assert.Null(RecordSaveRules.KeepOld(slot, pieceHasClip: true)); // nothing waits

        FakeTake take = new("new.m4a");
        slot.HoldUnsaved(take);
        Assert.Null(RecordSaveRules.KeepOld(slot, pieceHasClip: false)); // no old clip: the take stays
        Assert.Same(take, slot.Take);
    }

    [Fact]
    public void The_edge_swipe_out_of_the_page_counts_one_back_and_a_failed_paused_recording_does_not_say_the_title_again()
    {
        string page = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "RecordPage.cs")).ReplaceLineEndings("\n");
        string disappearing = page[page.IndexOf("protected override void OnDisappearing()", StringComparison.Ordinal)..];
        disappearing = disappearing[..disappearing.IndexOf("private void KeepRunningRecording", StringComparison.Ordinal)];

        Assert.True(disappearing.IndexOf("_popped = true;", StringComparison.Ordinal) < disappearing.IndexOf("if (!_left)", StringComparison.Ordinal)); // after the early return for a page shown on top
        Assert.Contains("CountLine(UsageDetail.LineBack)", disappearing);

        string session = ReadingSources.Session();
        Assert.Contains("_titleSaidAt = clipFirst;", session);
        Assert.Contains("openingSaid = TakeOpeningSaid(sentence, openingSaid);", session);
    }
}
