using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 477: the pure rules of the read-aloud service (the lock screen card, its Pause and Play, the stop reason and the locked-page count).
public sealed class ReadAloudServiceRulesTests
{
	[Theory]
	[InlineData(false, true, false, nameof(ReadAloudCard.Playing))]
	[InlineData(true, false, false, nameof(ReadAloudCard.Loading))]
	[InlineData(false, false, true, nameof(ReadAloudCard.Paused))]
	[InlineData(false, false, false, nameof(ReadAloudCard.Off))]
	public void The_card_follows_the_session(bool loading, bool playing, bool paused, string expected) =>
		Assert.Equal(expected, ReadAloudRules.CardFor(loading, playing, paused).ToString());

	[Fact]
	public void The_playing_and_loading_cards_hold_the_foreground_but_only_playing_offers_Pause()
	{
		Assert.True(ReadAloudRules.HoldsForeground(ReadAloudCard.Playing));
		Assert.True(ReadAloudRules.HoldsForeground(ReadAloudCard.Loading));
		Assert.False(ReadAloudRules.HoldsForeground(ReadAloudCard.Paused));
		Assert.False(ReadAloudRules.HoldsForeground(ReadAloudCard.Off));
		Assert.True(ReadAloudRules.OffersPause(ReadAloudCard.Playing));
		Assert.False(ReadAloudRules.OffersPause(ReadAloudCard.Loading));
		Assert.False(ReadAloudRules.OffersPause(ReadAloudCard.Paused));
	}

	[Fact]
	public void A_loading_card_starts_the_service_and_the_playing_card_after_it_replaces_it()
	{
		var state = new ReadAloudLifecycle();
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Loading, Title, false, 0));
		Assert.Equal(ReadAloudStep.ShowPlaying, state.ForegroundEntered());
		state.Applied(ReadAloudCard.Loading, foregrounded: true);
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Loading, Title, false, 10));
		Assert.Equal(ReadAloudStep.ShowPlaying, state.Request(1, ReadAloudCard.Playing, Title, false, 20)); // the card changes: Pause appears
	}

	[Fact]
	public void Stopped_says_whether_a_card_was_shown_so_the_destroyed_service_cancels_its_notification()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Paused, Title, false, 5);
		state.Applied(ReadAloudCard.Paused, foregrounded: false);
		Assert.True(state.Stopped()); // a paused card was left behind
		Assert.False(state.Stopped()); // nothing shown any more
		Assert.False(new ReadAloudLifecycle().Stopped());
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

	// ---- ReadAloudLifecycle: the one state holder (Slice 477 redesign) ----

	private const string Title = "Pigs";

	private static ReadAloudLifecycle Running(long generation = 1)
	{
		var state = new ReadAloudLifecycle();
		Assert.Equal(ReadAloudStep.StartService, state.Request(generation, ReadAloudCard.Playing, Title, immediate: false, nowMs: 0));
		Assert.Equal(ReadAloudStep.ShowPlaying, state.ForegroundEntered());
		state.Applied(ReadAloudCard.Playing, foregrounded: true);
		return state;
	}

	[Fact]
	public void A_holder_reset_after_a_lost_service_starts_a_new_one_at_the_same_Playing()
	{
		ReadAloudLifecycle state = Running();
		state.Stopped(); // the platform found no service behind a ShowPlaying and reset the holder
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 1));
	}

	[Fact]
	public void Playing_with_nothing_running_asks_for_the_service_once()
	{
		var state = new ReadAloudLifecycle();
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 0));
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Playing, Title, false, 100)); // the start is in flight
		Assert.True(state.Requested);
	}

	[Theory]
	[InlineData(nameof(ReadAloudCard.Paused))]
	[InlineData(nameof(ReadAloudCard.Off))]
	public void A_paused_or_off_card_with_nothing_running_does_nothing(string card)
	{
		var state = new ReadAloudLifecycle();
		Assert.Equal(ReadAloudStep.None, state.Request(1, Enum.Parse<ReadAloudCard>(card), Title, true, 0));
		Assert.False(state.Requested);
	}

	[Fact]
	public void The_first_start_goes_foreground_then_shows_the_playing_card()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		Assert.Equal(ReadAloudStep.ShowPlaying, state.ForegroundEntered());
		Assert.True(state.Foregrounded);
		Assert.Equal(Title, state.Title);
	}

	[Fact]
	public void An_Off_before_the_service_is_in_the_foreground_waits_and_then_stops_after_StartForeground()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Off, Title, immediate: true, nowMs: 10)); // finding 1: never a stop before StartForeground
		Assert.Equal(ReadAloudStep.Stop, state.ForegroundEntered());
	}

	[Fact]
	public void A_Paused_card_asked_while_the_start_is_in_flight_is_shown_after_the_foreground()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		state.Request(1, ReadAloudCard.Paused, Title, false, 10);
		Assert.Equal(ReadAloudStep.ShowPaused, state.ForegroundEntered());
	}

	[Fact]
	public void A_repeated_card_is_a_no_op()
	{
		ReadAloudLifecycle state = Running();
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Playing, Title, false, 50));
		Assert.Equal(ReadAloudStep.ShowPaused, state.Request(1, ReadAloudCard.Paused, Title, false, 60));
		state.Applied(ReadAloudCard.Paused, foregrounded: false);
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Paused, Title, false, 70));
	}

	[Fact]
	public void Pause_then_Play_leaves_and_re_enters_the_foreground()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Paused, Title, false, 10);
		state.Applied(ReadAloudCard.Paused, foregrounded: false);
		Assert.Equal(ReadAloudStep.ShowPlaying, state.Request(1, ReadAloudCard.Playing, Title, false, 20));
	}

	[Fact]
	public void A_lock_screen_Play_re_enters_the_foreground_in_its_own_callback_and_the_page_resend_is_then_a_no_op()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Paused, Title, false, 10);
		state.Applied(ReadAloudCard.Paused, foregrounded: false);

		Assert.Equal(ReadAloudStep.ShowPlaying, state.PlayPressed());
		state.Applied(ReadAloudCard.Playing, foregrounded: true);
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Playing, Title, false, 20)); // finding 7: no second Apply
		Assert.Equal(ReadAloudStep.None, state.PlayPressed());
	}

	[Fact]
	public void A_refused_Play_keeps_the_paused_card_and_does_not_stop()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Paused, Title, false, 10);
		state.Applied(ReadAloudCard.Paused, foregrounded: false);

		Assert.Equal(ReadAloudStep.ShowPaused, state.PlayRefused()); // finding 5: the card stays while audio resumes
		Assert.Equal(ReadAloudCard.Paused, state.Shown);
		Assert.True(state.Requested);
	}

	[Fact]
	public void A_refused_first_card_has_nothing_to_keep_and_stops()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		state.ForegroundEntered();
		Assert.Equal(ReadAloudStep.Stop, state.PlayRefused());
	}

	[Fact]
	public void An_immediate_Off_stops_and_a_live_Off_waits_for_the_grace()
	{
		ReadAloudLifecycle state = Running();
		Assert.Equal(ReadAloudStep.StopAfterGrace, state.Request(1, ReadAloudCard.Off, Title, immediate: false, nowMs: 10));
		Assert.Equal(ReadAloudStep.Stop, state.Request(1, ReadAloudCard.Off, Title, immediate: true, nowMs: 20));
	}

	[Fact]
	public void A_repeated_live_Off_does_not_restart_the_pending_grace()
	{
		ReadAloudLifecycle state = Running();
		Assert.Equal(ReadAloudStep.StopAfterGrace, state.Request(1, ReadAloudCard.Off, Title, false, 10));
		long scheduled = state.Version;
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Off, Title, false, 1_000)); // the page re-sends Off before the grace ends
		Assert.Equal(scheduled, state.Version);
		Assert.Equal(ReadAloudStep.Stop, state.GraceElapsed(scheduled));
	}

	[Fact]
	public void A_transient_idle_followed_by_Playing_never_stops_the_service()
	{
		ReadAloudLifecycle state = Running();
		Assert.Equal(ReadAloudStep.StopAfterGrace, state.Request(1, ReadAloudCard.Off, Title, false, 10)); // finding 8
		long scheduled = state.Version;
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Playing, Title, false, 20)); // still foreground and showing Playing: nothing to do
		Assert.Equal(ReadAloudStep.None, state.GraceElapsed(scheduled)); // the grace finds a newer request
	}

	[Fact]
	public void An_idle_that_stays_idle_stops_when_the_grace_runs_out()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Off, Title, false, 10);
		Assert.Equal(ReadAloudStep.Stop, state.GraceElapsed(state.Version));
	}

	[Fact]
	public void The_grace_does_nothing_when_a_Playing_came_back_even_with_the_same_version_count_elapsed()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Off, Title, false, 10);
		long scheduled = state.Version;
		state.Request(1, ReadAloudCard.Playing, Title, false, 20);
		state.Request(1, ReadAloudCard.Off, Title, false, 30); // a second Off: the first grace is stale, the second one decides
		Assert.Equal(ReadAloudStep.None, state.GraceElapsed(scheduled));
		Assert.Equal(ReadAloudStep.Stop, state.GraceElapsed(state.Version));
	}

	[Fact]
	public void An_older_pages_Off_cannot_stop_a_newer_pages_service()
	{
		ReadAloudLifecycle state = Running(generation: 1);
		Assert.Equal(ReadAloudStep.None, state.Request(2, ReadAloudCard.Playing, "Other", false, 10)); // the newer page takes over the running service
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Off, Title, immediate: true, nowMs: 20)); // finding 2
		Assert.Equal(ReadAloudCard.Playing, state.Desired);
		Assert.Equal(2, state.Generation);
		Assert.True(state.Foregrounded);
	}

	[Fact]
	public void A_newer_page_with_nothing_to_play_stops_the_older_pages_service_after_the_grace()
	{
		ReadAloudLifecycle state = Running(generation: 1);
		Assert.Equal(ReadAloudStep.StopAfterGrace, state.Request(2, ReadAloudCard.Off, "Other", immediate: false, nowMs: 10));
	}

	[Theory]
	[InlineData(2, 1, true)]
	[InlineData(2, 2, false)]
	[InlineData(2, 3, false)]
	public void A_lower_generation_is_stale(long current, long generation, bool stale) =>
		Assert.Equal(stale, ReadAloudRules.IsStaleGeneration(current, generation));

	[Fact]
	public void The_title_keeps_the_last_non_empty_value()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Paused, string.Empty, false, 10);
		Assert.Equal(Title, state.Title); // finding 7: a blank title never replaces a real one
	}

	[Fact]
	public void A_refused_StartForeground_resets_everything_so_the_next_Playing_asks_again()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		state.ForegroundRefused();
		Assert.False(state.Requested);
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 100));
	}

	[Fact]
	public void A_refused_StartForegroundService_resets_so_the_next_Playing_asks_again()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		state.StartRefused();
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 5));
	}

	[Fact]
	public void A_start_that_never_answered_is_asked_again_after_ten_seconds()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Playing, Title, false, 10_000));
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 10_001));
	}

	[Fact]
	public void A_destroyed_service_forgets_the_card_so_a_stale_notification_action_no_longer_applies()
	{
		ReadAloudLifecycle state = Running();
		Assert.True(state.ControlApplies());
		state.Stopped(); // finding 4: Release and OnDestroy both reset
		Assert.False(state.ControlApplies());
		Assert.Equal(ReadAloudCard.Off, state.Shown);
		Assert.Equal(ReadAloudStep.None, state.PlayPressed());
	}

	[Fact]
	public void A_live_Off_before_the_foreground_waits_its_grace_once_the_foreground_is_entered()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		Assert.Equal(ReadAloudStep.None, state.Request(1, ReadAloudCard.Off, Title, immediate: false, nowMs: 10));
		Assert.Equal(ReadAloudStep.StopAfterGrace, state.ForegroundEntered()); // review: no instant stop, so the next Playing does not need a background start
		long version = state.Version;
		Assert.Equal(ReadAloudStep.ShowPlaying, state.Request(1, ReadAloudCard.Playing, Title, false, 500)); // Playing came back within the grace
		Assert.Equal(ReadAloudStep.None, state.GraceElapsed(version));
	}

	[Fact]
	public void A_live_Off_after_the_foreground_entered_that_stays_off_stops_when_the_grace_runs_out()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		state.ForegroundEntered();
		Assert.Equal(ReadAloudStep.StopAfterGrace, state.Request(1, ReadAloudCard.Off, Title, false, 20));
		Assert.Equal(ReadAloudStep.Stop, state.GraceElapsed(state.Version));
	}

	[Fact]
	public void Off_then_Playing_after_a_stop_starts_a_new_service()
	{
		ReadAloudLifecycle state = Running();
		Assert.Equal(ReadAloudStep.Stop, state.Request(1, ReadAloudCard.Off, Title, immediate: true, nowMs: 30));
		state.Stopped(); // the service released itself
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 40));
	}

	private static readonly string[] Events = ["Playing", "Loading", "Paused", "OffLive", "OffNow", "Entered", "Refused", "Grace", "Destroyed","OlderOff", "Late"];

	/// <summary>Every sequence of four events, executed the way the Android service executes the answers: the holder never says Show or Stop while the foreground promise is open, and never asks for a start while one is in flight (a start older than the limit is stale and may be asked again).</summary>
	[Fact]
	public void No_sequence_of_events_shows_or_stops_before_the_foreground_or_starts_twice()
	{
		int total = Events.Length * Events.Length * Events.Length * Events.Length;
		for (int sequence = 0; sequence < total; sequence++)
		{
			RunSequence(sequence);
		}
	}

	private static void RunSequence(int sequence)
	{
		var state = new ReadAloudLifecycle();
		long now = 0;
		long graceVersion = state.Version;
		for (int n = sequence, k = 0; k < 4; k++, n /= Events.Length)
		{
			now += 100;
			bool startInFlightBefore = state.Requested && !state.Entered;
			long startedAt = now;
			ReadAloudStep step = Apply(state, Events[n % Events.Length], ref now, ref graceVersion);
			bool stale = Events[n % Events.Length] == "Late";
			Assert.False(step == ReadAloudStep.StartService && startInFlightBefore && !stale, "a second start while one is in flight");
			bool promiseOpen = state.Requested && !state.Entered;
			Assert.False(promiseOpen && step is ReadAloudStep.ShowPlaying or ReadAloudStep.ShowPaused or ReadAloudStep.Stop or ReadAloudStep.StopAfterGrace, "a step before StartForeground");
			Execute(state, step);
			Assert.False(state.Shown != ReadAloudCard.Off && !state.Entered, "a card shown by a service that never went foreground");
			Assert.True(now >= startedAt);
		}
	}

	private static ReadAloudStep Apply(ReadAloudLifecycle state, string ev, ref long now, ref long graceVersion)
	{
		switch (ev)
		{
			case "Playing": return state.Request(2, ReadAloudCard.Playing, Title, false, now);
			case "Loading": return state.Request(2, ReadAloudCard.Loading, Title, false, now);
			case "Paused": return state.Request(2, ReadAloudCard.Paused, Title, false, now);
			case "OffLive": graceVersion = state.Version + 1; return state.Request(2, ReadAloudCard.Off, Title, false, now);
			case "OffNow": return state.Request(2, ReadAloudCard.Off, Title, true, now);
			case "Entered": return state.Requested && !state.Entered ? state.ForegroundEntered() : ReadAloudStep.None;
			case "Refused": if (state.Requested && !state.Entered) { state.ForegroundRefused(); } return ReadAloudStep.None;
			case "Grace": return state.GraceElapsed(graceVersion);
			case "Destroyed": state.Destroyed(); return ReadAloudStep.None;
			case "Late": now += 11_000; return state.Request(2, ReadAloudCard.Playing, Title, false, now);
			default: return state.Request(1, ReadAloudCard.Off, Title, true, now); // an older page
		}
	}

	private static void Execute(ReadAloudLifecycle state, ReadAloudStep step)
	{
		switch (step)
		{
			case ReadAloudStep.ShowPlaying: state.Applied(state.Desired == ReadAloudCard.Loading ? ReadAloudCard.Loading : ReadAloudCard.Playing, foregrounded: true); break;
			case ReadAloudStep.ShowPaused: state.Applied(ReadAloudCard.Paused, foregrounded: false); break;
			case ReadAloudStep.Stop: state.Stopped(); break;
		}
	}

	[Fact]
	public void A_destroyed_old_instance_keeps_a_newer_start_in_flight()
	{
		var state = new ReadAloudLifecycle();
		state.Request(1, ReadAloudCard.Playing, Title, false, 0);
		state.ForegroundEntered();
		state.Stopped(); // the old instance released itself
		Assert.Equal(ReadAloudStep.StartService, state.Request(1, ReadAloudCard.Playing, Title, false, 20)); // the next start is in flight
		Assert.False(state.Destroyed()); // the old instance's OnDestroy must not wipe it
		Assert.Equal(ReadAloudStep.ShowPlaying, state.ForegroundEntered());
	}

	[Fact]
	public void ForegroundEntered_on_a_showing_service_answers_ShowPlaying_and_ShowPaused_again()
	{
		ReadAloudLifecycle state = Running();
		state.Request(1, ReadAloudCard.Playing, Title, false, 11_000); // already shown: nothing to do
		state.Stopped();
		state.Request(1, ReadAloudCard.Playing, Title, false, 12_000);
		state.Applied(ReadAloudCard.Playing, foregrounded: true); // a first command's card shows
		Assert.Equal(ReadAloudStep.ShowPlaying, state.ForegroundEntered()); // the second command's minimal notification replaced it

		ReadAloudLifecycle pausedState = Running();
		pausedState.Applied(ReadAloudCard.Paused, foregrounded: false);
		pausedState.Request(1, ReadAloudCard.Paused, Title, false, 1);
		Assert.Equal(ReadAloudStep.ShowPaused, pausedState.ForegroundEntered());
	}

	[Fact]
	public void A_destroyed_instance_with_no_start_in_flight_resets_and_reports_the_card()
	{
		ReadAloudLifecycle state = Running(generation: 5);
		Assert.True(state.Destroyed());
		Assert.False(state.ControlApplies());
	}

	[Fact]
	public void A_fresh_service_has_no_card_for_a_notification_action()
	{
		Assert.False(new ReadAloudLifecycle().ControlApplies());
	}

	[Fact]
	public void A_stale_start_nobody_asked_for_keeps_the_foreground_promise_then_stops()
	{
		var state = new ReadAloudLifecycle();
		Assert.Equal(ReadAloudStep.Stop, state.ForegroundEntered());
	}

	[Fact]
	public void After_a_stop_an_older_page_still_cannot_start_it_again()
	{
		ReadAloudLifecycle state = Running(generation: 5);
		state.Stopped();
		Assert.Equal(ReadAloudStep.None, state.Request(4, ReadAloudCard.Playing, Title, false, 10));
		Assert.Equal(ReadAloudStep.StartService, state.Request(5, ReadAloudCard.Playing, Title, false, 20));
	}
}
