using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

// Slice 552: the pre-made clip and animal-sound cluster of ReadingSession: playing a store book's clip of a piece (Slice 246) and an animal's recording, and what their end signals do.
public sealed partial class ReadingSession
{
	// Plays the animal's recording. A clip that is missing or will not play is skipped silently, never read as the sound word, and the read goes straight on (posted, so it
	// never runs inside the step that is starting).
	private void PlayClip(StepRead read, AnimalKind clip)
	{
		int index = read.Index;
		string? path = AnimalClipFiles.PathOf(clip);
		if (path is null)
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] animal clip {clip} has no file, slot skipped");
#endif
			SkipClip(read, index);
			return;
		}

		try
		{
			_player.Play(path, () => MainThread.BeginInvokeOnMainThread(() => ApplyClipEnded(read, index, clip, failed: false)),
				() => MainThread.BeginInvokeOnMainThread(() => ApplyClipEnded(read, index, clip, failed: true)));
		}
		catch (Exception ex)
		{
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] animal clip {clip} could not play ({ex.GetType().Name}), slot skipped");
#endif
			ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.Speech, Sirous.Reading.Application.Usage.FallbackReason.AnimalClipPlayFailed); // Slice 273 part D: the sound is skipped; Slice 351: the player threw (the copy to the cache has animal_clip_copy_failed)
			AnimalClipFiles.Discard(clip);
			SkipClip(read, index);
			return;
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] animal clip {clip} plays");
#endif
		_recorded = RecordedPlay.Playing;
		RunOnMain(() => PieceAudio?.Invoke(true)); // sound plays: an earlier silent piece's status line goes
		ClearPending();
	}

	// Slice 246 C2: plays the pre-made clip of a store book's piece at the reading speed, with the piece's sentence marked as it starts.
	// False (nothing started) when the file is gone or the player will not open it; the caller then shows the piece for a beat. The clip is "recorded" for the session's
	// state, Pause, Resume and Stop, exactly as an animal's recording is, and its end advances the read.
	private bool TryPlayPremade(StepRead read, VoicedSegment segment)
	{
		string? path = PremadeClipMarker.PathOf(segment);
		int index = read.Index;
		SpokenTitleAndEnding.LineTag? line = SpokenTitleAndEnding.TagOf(segment); // Slice 486: set for the title and the ending, whose clip may be the family's own
		if (path is null || !File.Exists(path))
		{
			AudioPackLog.Write("premade clip has no file, the piece is shown for a beat");
			return false;
		}

		try
		{
			double rate = line?.Family is null ? ReadingSpeedPreference.LoadForPlayback().Value : FamilyRate;
			// The clip counts as playing before Play, so an ended or failed callback that reaches the main thread at once finds it playing and is handled, not dropped.
			// Slice 288: but it is not audible until Play has returned, so loading time is never heard time (and a Play that throws raises no audible flip).
			_playStarting = true;
			_recorded = RecordedPlay.Playing;
			_player.Play(path, () => MainThread.BeginInvokeOnMainThread(() => ApplyPremadeEnded(read, index, failed: false)),
				() => MainThread.BeginInvokeOnMainThread(() => ApplyPremadeEnded(read, index, failed: true)), rate);
			_playStarting = false;
			UpdateAudible();
		}
		catch (Exception ex)
		{
			_playStarting = false;
			_recorded = RecordedPlay.None;
			AudioPackLog.Write($"premade clip could not play ({ex.GetType().Name}), the piece is shown for a beat");
			if (line?.Family is null && read.Reported.Add(index)) // Slice 486: a family clip reports itself (ReplaceWithNarrator)
			{
				ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.PremadeAudio, Sirous.Reading.Application.Usage.FallbackReason.ClipUnplayable, read); // Slice 273 part D
			}

			return false;
		}

		AudioPackLog.Write($"premade clip plays (sentence {StorySentences.IndexAt(_sentences, segment.SourceStart)}) clip {Path.GetFileName(path)}");
		NoteFirstSound("premade clip", read.ReadId);
		CountVoiceOnFirstClip(read.ReadId);
		if (line is null)
		{
			RunOnMain(() => MarkPiece(read, segment)); // Slice 485: the title is said over the cover page and the ending over the last page, so neither moves the highlight
		}
		else
		{
			NoteLineSpoken(read, line);
		}

		RunOnMain(() => PieceAudio?.Invoke(true));
		ClearPending();
		return true;
	}

	// A piece that is not played reports one fallback per occurrence, through the app's sink: once for a step, however often a pause makes it start again.
	private void ReportPieceFallback(StepRead read, int index, string? reason)
	{
		if (read.Reported.Add(index) && reason is not null)
		{
			ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.PremadeAudio, reason, read);
		}
	}

	// A clip that played to its end advances the read. One that failed while playing is shown for a beat instead: at once when playing, or when the user resumes when they had paused.
	private void ApplyPremadeEnded(StepRead read, int index, bool failed)
	{
		if (read != _stepRead || read.Index != index || _recorded == RecordedPlay.None)
		{
			return; // stopped or replaced meanwhile, or this step's end was already taken
		}

		if (!failed)
		{
			AudioPackLog.Write($"clip {index} ended, next"); // Slice 270: a crash report's log shows how far a book got
			AdvanceStep(read.ReadId);
			return;
		}

		if (read.Steps[index].Premade is { } spoken && SpokenTitleAndEnding.IsSpokenLine(spoken))
		{
			if (ReplaceWithNarrator(read))
			{
				RestartStep(read); // Slice 486: the family's clip broke off: the narrator says the line instead
				return;
			}

			SkipSpokenLine(read); // Slice 485: a title or ending that fails while playing is left out, never shown for a beat, never a story-piece fallback
			return;
		}

		AudioPackLog.Write("premade clip failed while playing, the piece is shown for a beat");
		ReportPieceFallback(read, index, Sirous.Reading.Application.Usage.FallbackReason.ClipUnplayable);
		read.Steps[index] = PlaybackSteps.AsSilentPiece(read.Steps[index]);
		RestartStep(read);
	}

	// The step's clip failed while it played and the step now holds something else: it starts at once, or when the user resumes when they had paused.
	private void RestartStep(StepRead read)
	{
		bool wasPaused = _recorded == RecordedPlay.Paused;
		_player.Stop();
		_recorded = RecordedPlay.None;
		if (wasPaused)
		{
			_restartStep = read;
			RaiseStateChanged();
			return;
		}

		RunStep(read);
	}

	// Slice 485: the title or ending clip failed mid-play: stop it and go on to the next step; paused, the next step is taken when the user resumes.
	private void SkipSpokenLine(StepRead read)
	{
		AudioPackLog.Write("spoken title or ending clip failed while playing, skipped");
		_lineBroke = true; // Slice 814: not heard to its end
		bool wasPaused = _recorded == RecordedPlay.Paused;
		_player.Stop();
		_recorded = RecordedPlay.None;
		if (wasPaused)
		{
			_pendingAdvance = true;
			RaiseStateChanged();
			return;
		}

		AdvanceStep(read.ReadId);
	}

	// A clip that fails to play is deleted from the cache, so the next read copies a fresh one; the slot is skipped silently like a clip that ends.
	private void ApplyClipEnded(StepRead read, int index, AnimalKind clip, bool failed)
	{
		if (read != _stepRead || read.Index != index || _recorded == RecordedPlay.None)
		{
			return; // stopped or replaced meanwhile, or this step's end was already taken
		}

		if (failed)
		{
			ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.Speech, Sirous.Reading.Application.Usage.FallbackReason.AnimalClipPlayFailed, read); // Slice 769 B1: the asynchronous failure is reported like the one Play threw (animal_clip_unplayable is the old name, Slice 351)
			AnimalClipFiles.Discard(clip);
		}

		AdvanceStep(read.ReadId);
	}
}
