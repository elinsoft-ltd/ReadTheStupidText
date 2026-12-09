using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 477: the pure rules of the read-aloud service (the lock screen card, its Pause and Play, the stop reason and the locked-page count).
public sealed class ReadAloudServiceRulesTests
{
	[Theory]
	[InlineData(true, false, nameof(ReadAloudCard.Playing))]
	[InlineData(true, true, nameof(ReadAloudCard.Playing))]
	[InlineData(false, true, nameof(ReadAloudCard.Paused))]
	[InlineData(false, false, nameof(ReadAloudCard.Off))]
	public void The_card_follows_the_session(bool loadingOrPlaying, bool paused, string expected) =>
		Assert.Equal(expected, ReadAloudRules.CardFor(loadingOrPlaying, paused).ToString());

	[Fact]
	public void Only_the_playing_card_holds_the_process_in_the_foreground()
	{
		Assert.True(ReadAloudRules.HoldsForeground(ReadAloudCard.Playing));
		Assert.False(ReadAloudRules.HoldsForeground(ReadAloudCard.Paused));
		Assert.False(ReadAloudRules.HoldsForeground(ReadAloudCard.Off));
	}

	[Fact]
	public void Lock_screen_Pause_applies_to_a_playing_read_and_Play_to_a_paused_one()
	{
		Assert.True(ReadAloudRules.PauseApplies(playing: true));
		Assert.False(ReadAloudRules.PauseApplies(playing: false));
		Assert.True(ReadAloudRules.PlayApplies(paused: true));
		Assert.False(ReadAloudRules.PlayApplies(paused: false));
	}

	[Fact]
	public void A_notification_control_acts_only_on_a_service_that_already_showed_a_card()
	{
		Assert.False(ReadAloudRules.ControlActionApplies(serviceShowedCard: false));
		Assert.True(ReadAloudRules.ControlActionApplies(serviceShowedCard: true));
	}

	[Fact]
	public async Task The_tally_is_consistent_when_a_lock_and_page_notes_race()
	{
		var tally = new LockedPageTally();
		tally.NotePage(0);
		var token = TestContext.Current.CancellationToken;
		await Task.WhenAll(Task.Run(() => tally.SetLocked(true), token), Task.Run(() => { for (int p = 1; p <= 500; p++) { tally.NotePage(p); } }, token));
		Assert.InRange(tally.Count, 0, 500);
	}

	[Fact]
	public void A_book_left_while_the_window_is_stopped_is_a_window_stop()
	{
		Assert.Equal(ReadStopReason.WindowStopped, ReadAloudRules.StopReasonFor(ReadStopReason.LeftBook, windowStopped: true));
		Assert.Equal(ReadStopReason.LeftBook, ReadAloudRules.StopReasonFor(ReadStopReason.LeftBook, windowStopped: false));
	}

	[Theory]
	[InlineData(ReadStopReason.Finished)]
	[InlineData(ReadStopReason.Cancelled)]
	[InlineData(ReadStopReason.Failed)]
	public void Every_other_stop_reason_is_kept_even_while_locked(ReadStopReason reason) =>
		Assert.Equal(reason, ReadAloudRules.StopReasonFor(reason, windowStopped: true));

	[Fact]
	public void Pages_are_counted_only_while_locked()
	{
		var tally = new LockedPageTally();
		tally.NotePage(0);
		tally.NotePage(1); // unlocked: not counted
		tally.SetLocked(true);
		tally.NotePage(2);
		tally.NotePage(3);
		tally.SetLocked(false);
		tally.NotePage(4);

		Assert.Equal(2, tally.Count);
	}

	[Fact]
	public void A_page_counts_once_however_many_sentences_it_has()
	{
		var tally = new LockedPageTally();
		tally.NotePage(0);
		tally.SetLocked(true);
		tally.NotePage(0);
		tally.NotePage(0);
		tally.NotePage(1);
		tally.NotePage(1);

		Assert.Equal(1, tally.Count);
	}

	[Theory]
	[InlineData(1, false)]
	[InlineData(10, false)]
	[InlineData(11, true)]
	public void A_start_that_never_answered_goes_stale_after_ten_seconds(int seconds, bool stale) =>
		Assert.Equal(stale, ReadAloudRules.StartIsStale(TimeSpan.FromSeconds(seconds)));

	[Fact]
	public void The_first_page_of_a_read_is_not_counted_and_Reset_starts_over()
	{
		var tally = new LockedPageTally();
		tally.SetLocked(true);
		tally.NotePage(5); // no earlier page: the read's own start
		Assert.Equal(0, tally.Count);

		tally.NotePage(6);
		Assert.Equal(1, tally.Count);

		tally.Reset();
		Assert.Equal(0, tally.Count);
		tally.NotePage(2); // first page of the new read
		Assert.Equal(0, tally.Count);
	}
}
