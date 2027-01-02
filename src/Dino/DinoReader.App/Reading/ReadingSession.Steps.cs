using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

// Slice 552: the step engine of ReadingSession: the read as a list of steps, the step being taken, and what every end signal of a step does.
public sealed partial class ReadingSession
{
	// The read as a list of steps (a pre-made clip of one piece, an animal's recording, or one piece with no clip that is shown for a beat): one read id and the step being taken.
	private sealed class StepRead(int readId, List<PremadeAudioPlan.Step> steps, CancellationToken cancellation)
	{
		public int ReadId { get; } = readId;

		public List<PremadeAudioPlan.Step> Steps { get; } = steps;

		public CancellationToken Cancellation { get; } = cancellation;

		public int Index { get; set; }

		public HighlightMarks Marks { get; } = new(); // Slice 491: a regrouped line's quote lies in an earlier source sentence than its tag; the mark of one read never goes back

		public Dictionary<int, PartTakeSpan> Takes { get; init; } = []; // Slice 443: the steps (by index) that play a parent's part take instead of the book's own audio

		public HashSet<int> Reported { get; } = []; // the steps whose missing or unplayable clip was already reported, so a resumed step reports nothing twice

		public string? SilentReason { get; init; } = Sirous.Reading.Application.Usage.FallbackReason.ClipMissing; // Slice 313: what a piece shown for a beat reports (text_mismatch when the pack is out of line with the text); Slice 351: null for an own book, which never has a pack, so a silent piece is expected and reports nothing

		public Story? Story { get; init; } // Slice 351: the book and reading language this read started for, so a late callback reports for them, not for whatever the screen shows by then

		public string? Language { get; init; }

		public ClipMisses? Misses { get; init; } // Slice 622: which pack positions missed, so a piece's fallback names the first one; null for a title or an ending
	}

	private StepRead? _stepRead;
	private StepRead? _restartStepRead;

	private StepRead? _restartStep // a step paused by the user (a piece shown for a beat, or a clip that failed while paused): it starts again when they resume
	{
		get => _restartStepRead;
		set
		{
			_restartStepRead = value;
			UpdateAudible();
		}
	}

	// The read as steps (PlaybackSteps): a piece's clip, an animal's recording, or a piece with no clip shown for a beat. When the last step has ended the read is over.
	private void BeginSteps(IReadOnlyList<VoicedSegment> segments, IReadOnlyList<PartTakeSpan> takes, int id, CancellationToken cancellation, string? silentReason, Story story, string language, ClipMisses? misses = null)
	{
		cancellation.ThrowIfCancellationRequested();
		PartTakePlan plan = PartTakes.Plan(segments, takes); // Slice 443: a part take stands in for its own segments only; every other segment keeps the book's own step
		var read = new StepRead(id, plan.Steps, cancellation) { SilentReason = silentReason, Story = story, Language = language, Misses = misses, Takes = plan.Takes };
		_stepRead = read;
		_pendingAdvance = false;
		if (read.Steps.Count == 0)
		{
			_stepRead = null;
			ClearPending();
			EndRead(id);
			return;
		}

		StartStep(read);
	}

	// Every end signal of a step (the clip ended or failed, the beat is over, the clip file is missing) comes here with the read's id. A stale or cancelled read is dropped,
	// a paused one waits for Resume, and otherwise the next step starts; past the last step the read ends.
	private void AdvanceStep(int readId)
	{
		StepRead? read = _stepRead;
		bool stale = read is null || read.ReadId != readId || readId != _activeReadId;
		AnimalClipRuns.Advance decision = AnimalClipRuns.Decide(stale, read is null || read.Cancellation.IsCancellationRequested, IsPaused);
		if (decision == AnimalClipRuns.Advance.Ignore)
		{
			return;
		}

		if (decision == AnimalClipRuns.Advance.Defer)
		{
			_pendingAdvance = true;
			return;
		}

		_pendingAdvance = false;
		_recorded = RecordedPlay.None; // a clip that was playing is over
		read!.Index++;
		if (read.Index >= read.Steps.Count)
		{
			_stepRead = null;
			EndRead(readId);
			return;
		}

		RunStep(read);
	}

	private bool IsPaused => _recorded == RecordedPlay.Paused || _restartStep is not null || (_silent.Active && _silent.HeldByPerson);

	// Resume after a step ended while paused: the pause is over and the step that was waiting starts.
	private void ResumePendingAdvance()
	{
		_pendingAdvance = false;
		if (_recorded != RecordedPlay.None)
		{
			_player.Stop(); // a paused clip must not stay loaded
		}

		_recorded = RecordedPlay.None;
		if (_stepRead is { } read)
		{
			AdvanceStep(read.ReadId);
		}
	}

	// A step that follows the first one: started from an end signal, so it owns its own failure handling.
	private void RunStep(StepRead read)
	{
		int id = read.ReadId;
		try
		{
			StartStep(read);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the read was superseded or stopped
			ClearPendingIfCurrent(id);
		}
		catch (Exception)
		{
			// no-fallback: the read fails and the person is told (FailRead); nothing else is tried
			FailRead(id);
		}
	}

	private void StartStep(StepRead read)
	{
		read.Cancellation.ThrowIfCancellationRequested();
		NoteLineOf(read); // Slice 814: the page turns to a cover before its line is heard
		if (read.Takes.TryGetValue(read.Index, out PartTakeSpan take) && !TryPlayTake(read, take))
		{
			ContinueWithOwnAudio(read); // the take's file is gone or will not open: its words are read from the book's own audio
			return;
		}

		if (read.Takes.ContainsKey(read.Index))
		{
			return; // the take plays
		}

		PremadeAudioPlan.Step step = read.Steps[read.Index];
		if (step.Animal is { } clip)
		{
			PlayClip(read, clip);
			return;
		}

		if (step.Premade is { } premade)
		{
			if (TryPlayPremade(read, premade))
			{
				return;
			}

			if (ReplaceWithNarrator(read))
			{
				StartStep(read); // Slice 486: the family's clip would not open: the narrator says the line (never replaced a second time)
				return;
			}

			if (SpokenTitleAndEnding.IsSpokenLine(premade))
			{
				AudioPackLog.Write("spoken title or ending clip could not play, skipped"); // Slice 485: a line that will not play is left out, never shown for a beat
				_lineBroke = true;
				SkipClip(read, read.Index);
				return;
			}

			step = read.Steps[read.Index] = PlaybackSteps.AsSilentPiece(step); // no usable clip: this piece is shown for a beat
		}

		BeginBeat(read, step);
	}

	private void MarkPiece(StepRead read, VoicedSegment segment)
	{
		MarkSentence(read, segment.SourceStart);
	}

	// A piece of a regrouped line that lies in an earlier source sentence than the line's tag keeps the line's sentence and the position where it already is (Slice 491 review).
	private void MarkSentence(StepRead read, int sourceStart)
	{
		int sentence = StorySentences.IndexAt(_sentences, sourceStart);
		if (read != _stepRead || sentence < 0 || sourceStart < 0 || sourceStart > _sentences[^1].End) // Slice 485: a position outside the text (the title's -1, the ending's int.MaxValue) marks nothing
		{
			return;
		}

		int marked = read.Marks.Next(sentence);
		MoveTo(marked, marked == sentence ? sourceStart : CurrentPosition);
	}

	private static void RunOnMain(Action action)
	{
		if (MainThread.IsMainThread)
		{
			action();
		}
		else
		{
			MainThread.BeginInvokeOnMainThread(action);
		}
	}

	private void SkipClip(StepRead read, int index)
	{
		ClearPending();
		MainThread.BeginInvokeOnMainThread(() => AdvanceIfCurrent(read, index));
	}

	private void AdvanceIfCurrent(StepRead read, int index)
	{
		if (read == _stepRead && read.Index == index)
		{
			AdvanceStep(read.ReadId);
		}
	}
}
