using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

// Slice 552: the beat timer of ReadingSession: a piece with no clip and no recording is shown for a short fixed beat (Slice 278 part B), and the page's cover or a person's pause stops it (Slice 383).
public sealed partial class ReadingSession
{
	private CancellationTokenSource? _beat; // the timer of the beat being shown; null when none runs (a covered page or a person's pause stops it)
	private bool _beatPausedByCover; // a running silent beat was stopped by the cover: the next lift is a resume, otherwise a start (log wording only)
	private readonly SilentBeat _silent = new(BeatCoverFacts.StartsHidden); // the one clock of a silent piece: active, covered, held by the person; the timer runs only while all allow it (Slice 278 part B, reviews/s278b-design.md)

	/// <summary>
	/// A piece shown for a beat has no sound, so while the page is covered (the grown-up gate, a sheet, the page leaving) its timer stops. Slice 383: a locked or dark screen, Home or another app do not cover it:
	/// the beat runs on and the read goes to the next page, so a parent can read with the screen dark. The page states the combined fact after every event (Slice 322); the same value twice does nothing. Only the cover flips: a person's pause is untouched. A clip plays on, as audio does.
	/// </summary>
	public void SetBeatHidden(bool hidden)
	{
		if (_silent.SetHidden(hidden))
		{
			if (hidden)
			{
				StopBeat();
				_beatPausedByCover = true;
				AudioPackLog.Write("silent piece paused, the page is not shown");
			}
			else
			{
				StartBeatTimer();
				AudioPackLog.Write(_beatPausedByCover ? "silent piece resumed, the page is shown" : "silent piece started, the page is shown");
				_beatPausedByCover = false;
			}
		}

		UpdateAudible();
	}

	// The person (or the app's own pause, uncounted) resumes a held beat: logged as a user resume only when counted, and the whole beat starts at once, or when the page is shown if it is covered.
	private void ResumeBeat(bool counted)
	{
		AppTrace.Reading(TraceLines.ReadingEvent.Resumed, counted ? TraceLines.ReadingReason.User : TraceLines.ReadingReason.Other);
		RaiseIf(counted, ReadingEventKind.Resumed);
		if (_silent.Resume())
		{
			StartBeatTimer();
		}
		else if (_silent.Hidden)
		{
			AudioPackLog.Write("silent piece resumed while the page is hidden, it is shown when the page is");
		}

		RaiseStateChanged();
	}

	private void StopBeat()
	{
		CancellationTokenSource? beat = Interlocked.Exchange(ref _beat, null);
		beat?.Cancel();
		beat?.Dispose();
	}

	// A piece with no clip and no recording is not spoken (Slice 278 part B): its sentence is marked, it stays for a short fixed beat, one fallback is reported for it, and the read
	// goes on with the next piece as if it had played. The piece is current at once, covered page or not; only the timer waits for SilentBeat (a cover or the person's pause stops it, and
	// whatever lets it run again starts a whole beat). Stop and a newer read cancel it too.
	private void BeginBeat(StepRead read, PremadeAudioPlan.Step step)
	{
		int index = read.Index;
		VoicedSegment piece = step.Run[0];
		ReportPieceFallback(read, index, read.SilentReason);
		AudioPackLog.Write($"silent piece shown (sentence {StorySentences.IndexAt(_sentences, piece.SourceStart)}) {read.SilentReason}");
#if DEBUG
		if (_windowStopped)
		{
			AudioPackLog.Write("silent piece shown while the window is stopped (the screen is locked or off)"); // Slice 383: only a beat that ran on while asleep writes this; the old pause-on-lock never could
		}
#endif

		NoteFirstSound("silent piece", read.ReadId);
		bool timerRuns = _silent.Begin(); // before ClearPending, so the state is Playing (never Loading) the moment the pending marker goes
		RunOnMain(() => MarkPiece(read, piece));
		if (piece.Text.Length > 0)
		{
			RunOnMain(() => PieceAudio?.Invoke(false)); // Slice 814: a page with no words misses no sound
		}

		ClearPending();
		if (timerRuns)
		{
			StartBeatTimer();
		}
	}

	// Starts the whole beat for the step now shown (the one place a timer is made).
	private void StartBeatTimer()
	{
		if (_stepRead is not { } read)
		{
			return;
		}

		StopBeat();
		CancellationTokenSource beat = CancellationTokenSource.CreateLinkedTokenSource(read.Cancellation);
		_beat = beat;
		_ = EndBeatAsync(read, read.Index, beat);
	}

	private async Task EndBeatAsync(StepRead read, int index, CancellationTokenSource beat)
	{
		try
		{
			await Task.Delay(PlaybackSteps.BeatMilliseconds, beat.Token);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the beat was cancelled by a pause, a stop or a newer read
			return;
		}

		MainThread.BeginInvokeOnMainThread(() => ApplyBeatEnded(read, index, beat));
	}

	private void ApplyBeatEnded(StepRead read, int index, CancellationTokenSource beat)
	{
		if (!ReferenceEquals(_beat, beat) || read != _stepRead || read.Index != index)
		{
			return; // paused, stopped or replaced meanwhile
		}

		Interlocked.CompareExchange(ref _beat, null, beat);
		beat.Dispose();
		_silent.End();
		UpdateAudible(); // the beat is over: no silent time counts while the next piece loads
		AdvanceStep(read.ReadId);
	}
}
