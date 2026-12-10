using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

// Slice 552: the parent's part-take cluster of ReadingSession (Slice 443): which takes a read plans, playing one in place of the segments it covers, and what happens when one cannot play.
public sealed partial class ReadingSession
{
	// Slice 443: the book's parts are cut once per book (and off the main thread), and only when the book holds a part take this read could play.
	private async Task<IReadOnlyList<PartTakeSpan>> TakeSpansAsync(Story story, string reading)
	{
		if (!_screenTextMatches || !PartTakes.HasPlayableTakes(story, reading)) // Slice 443 review: a take plays only beside the words it was made for, as a sentence clip does (ClipStands)
		{
			return [];
		}

		PartListCache cache = _partList is { } held && ReferenceEquals(held.Pages, story.Pages) && ReferenceEquals(held.Cast, story.Cast)
			? held
			: await Task.Run(() => new PartListCache(story.Pages, story.Cast, RecordSplitBook.PartListOf(story)));
		_partList = cache;
		return PartTakes.SpansOf(story, reading, cache.Parts, ClipStands, (hidden, by) => RecordedClipLog($"[RecordedClip] part take {hidden} hidden by the earlier take {by}"));
	}

	private IReadOnlyList<PartTakeSpan> _takes = []; // the part takes of the latest read's plan: Next and Back leave a take as one unit (SkipRangeOf)

	/// <summary>The first and last sentence Next and Back treat as one unit around <paramref name="sentence"/>: the recorded page or run (<see cref="RecordedRangeOf"/>), else the part take that holds it (Slice 443 review),
	/// so Next after a take goes to the sentence after the take's range and never replays it. Null when neither holds it.</summary>
	public (int First, int Last)? SkipRangeOf(int sentence) =>
		RecordedRangeOf(sentence) ?? (_screenTextMatches && sentence >= 0 && sentence < _sentences.Count
			? PartTakes.SentenceRangeOf(_takes, sentence, position => StorySentences.IndexAt(_sentences, position))
			: null);

	private sealed record PartListCache(IReadOnlyList<StoryPage> Pages, IReadOnlyList<CastMember> Cast, IReadOnlyList<RecordPart> Parts);

	private PartListCache? _partList; // the story's part list, cut for the pages and cast it was cut from (a recording saved later changes neither, so it is not cut again)

	// Slice 443: plays a parent's part take in place of the segments it covers; the segments before and after it play the book's own audio as steps of their own.
	// False (nothing started) when the file is gone or the player will not open it; the caller then reads those segments from the book's own audio.
	private bool TryPlayTake(StepRead read, PartTakeSpan take)
	{
		string? path = TakeFileOf(read, take);
		if (path is null || !StartTakePlayer(read, take, path))
		{
			return false;
		}

		RecordedClipLog($"[RecordedClip] playing part take {take.Key} parts={take.Key.First}-{take.Key.Last} reading={_reading}"); // the line a device check reads to tell a parent's part take from the book's own audio
		NoteFirstSound("part take", read.ReadId);
		RunOnMain(() => MarkTake(read, take));
		RunOnMain(() => PieceAudio?.Invoke(true));
		ClearPending();
		return true;
	}

	// The take's file, or null (reported, and the take left out for the session) when it is gone.
	private string? TakeFileOf(StepRead read, PartTakeSpan take)
	{
		Story story = read.Story!;
		string? path = _library.TryResolveFile(story.Id, StoryRecordings.FileOf(story, take.Key, name => FileExists(story.Id, name)));
		if (path is not null && File.Exists(path))
		{
			return path;
		}

		NoteTakeUnplayable(take, "missing"); // the words are read from the book's own audio
		return null;
	}

	// A take that cannot play is reported once and never planned again this session (Slice 443 review: a corrupt file sent one report per page read), like a sentence clip in _unplayable.
	private void NoteTakeUnplayable(PartTakeSpan take, string how)
	{
		MarkTakeUnplayable(take, how);
		ReportRecordingUnplayable();
	}

	private void MarkTakeUnplayable(PartTakeSpan take, string how)
	{
		_unplayable.Add(take.Key);
		RecordedClipLog($"[RecordedClip] {how} part take {take.Key}");
	}

	private bool StartTakePlayer(StepRead read, PartTakeSpan take, string path)
	{
		int index = read.Index;
		try
		{
			_playStarting = true;
			_recorded = RecordedPlay.Playing;
			_player.Play(path, () => MainThread.BeginInvokeOnMainThread(() => ApplyTakeEnded(read, index, take, failed: false)),
				() => MainThread.BeginInvokeOnMainThread(() => ApplyTakeEnded(read, index, take, failed: true)));
			_playStarting = false;
			UpdateAudible();
			return true;
		}
		catch (Exception)
		{
			_playStarting = false;
			_recorded = RecordedPlay.None;
			MarkTakeUnplayable(take, "unplayable");
			ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.Speech, Sirous.Reading.Application.Usage.FallbackReason.RecordingUnplayable); // Slice 443: the take's words are read from the book's own audio
			return false;
		}
	}

	// The take plays from its own first words, so the mark goes to its first segment even when the read started inside it (Slice 443 review): what is heard and what is marked agree.
	private void MarkTake(StepRead read, PartTakeSpan take)
	{
		MarkSentence(read, take.SourceStart);
	}

	// A take that played to its end advances the read; one that failed while playing is replaced by the book's own audio for its words, at once when playing or when the user resumes when they had paused.
	private void ApplyTakeEnded(StepRead read, int index, PartTakeSpan take, bool failed)
	{
		if (read != _stepRead || read.Index != index || _recorded == RecordedPlay.None)
		{
			return; // stopped or replaced meanwhile, or this step's end was already taken
		}

		if (!failed)
		{
			AdvanceStep(read.ReadId);
			return;
		}

		NoteTakeUnplayable(take, "unplayable");
		ReplaceFailedTake(read);
	}

	private void ReplaceFailedTake(StepRead read)
	{
		bool wasPaused = _recorded == RecordedPlay.Paused;
		_player.Stop();
		_recorded = RecordedPlay.None;
		if (!wasPaused)
		{
			ContinueWithOwnAudio(read);
			return;
		}

		bool hasSteps = ReplaceTakeWithOwnAudio(read);
		_restartStep = hasSteps ? read : null;
		_pendingAdvance = !hasSteps;
		RaiseStateChanged();
	}

	// The take at the read's current step is replaced by the book's own steps for the same segments (Slice 443). False when they have none (nothing in them to say or show).
	private static bool ReplaceTakeWithOwnAudio(StepRead read)
	{
		int added = PartTakes.ExpandTake(read.Steps, read.Takes, read.Index);
		if (added == 0)
		{
			read.Index--; // the next step is now at the take's place: advancing from here starts it
		}

		return added > 0;
	}

	private void ContinueWithOwnAudio(StepRead read)
	{
		if (ReplaceTakeWithOwnAudio(read))
		{
			RunStep(read);
			return;
		}

		AdvanceStep(read.ReadId);
	}
}
