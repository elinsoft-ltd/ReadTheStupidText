using System.Diagnostics;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

// Slice 552: the family-recording cluster of ReadingSession (a parent's clip of a page or a run of its sentences: which clip covers a sentence, playing it, and the fallback report when it cannot play).
public sealed partial class ReadingSession
{
	private readonly HashSet<StoryClipKey> _unplayable = []; // clips of a recording that failed to play this session: read from the book's own clips (Slice 279: a clip is a run of a page's sentences)

	private int _titleSaidAt = -1; // Slice 750 part I: the sentence whose recording failed while paused after the title was said; the next read from it starts with the page

	// Whether a read from this sentence starts with the page (the title is already said); the mark is used up by the next read, whichever sentence it starts at.
	private bool TakeOpeningSaid(int sentence, bool said)
	{
		bool already = said || _titleSaidAt == sentence;
		_titleSaidAt = -1;
		return already;
	}

	/// <summary>A parent's clip that plays: its key, the story's sentence numbers it covers (first and last) and its length in seconds.</summary>
	private readonly record struct ClipSpan(StoryClipKey Key, int First, int Last, int Seconds);
	private (int ReadId, int Sentence, bool OpeningSaid)? _continueRead; // a read cut short before a recorded page: where the read goes on once it ends (Slice 486: or the title said on its own before a recorded page 1)

	// Slice 351 B: a fallback that happens while a book is read carries that book and the reading language (shelf id or own), so a query can tie a silent read to a book; with no open book it is the old no-book count.
	// A step's fallback names the book and language its read started for (read); one with no read uses the open book and the screen's language.
	private void ReportFallback(string area, string reason, StepRead? read = null)
	{
		Story? story = read?.Story ?? _story;
		string language = read?.Language ?? _reading;
		if (_usage is null || story is null)
		{
			_fallbacks.Report(area, reason, language);
			return;
		}

		bool counted = false;
		try
		{
			_usage.RecordFallback(story, area, reason, language, () => counted = true, read?.Misses?.FirstPositionFor(reason)); // Slice 622: this report often comes before the read's own, so it names the missed position too
		}
		catch (Exception)
		{
			// no-fallback: this catch is the fallback's own report: the book-aware count failed, so the old per-language sink (Slice 351) still gets it, unless the tally already counted it
			if (!counted)
			{
				_fallbacks.Report(area, reason, language);
			}
		}
	}

	// A clip plays in the language it was recorded in (Slice 286): the reading language picks which clips are in play, and the screen shows that language's text, so no clip is left out for its page's text.
	private bool ClipStands(StoryClipKey key) => _screenTextMatches && !_unplayable.Contains(key);

	/// <summary>The first and last sentence of the clip that covers <paramref name="sentence"/> when it plays a parent's recording (so the screen marks
	/// the whole run softly: a page, or the lines recorded as one clip), else null.</summary>
	public (int First, int Last)? RecordedRangeOf(int sentence) =>
		_story is { } story && ClipAt(story, sentence) is { } clip ? (clip.First, clip.Last) : null;

	/// <summary>How long the clip covering <paramref name="sentence"/> runs, in seconds, when one plays; else null.</summary>
	public int? RecordedSecondsOf(int sentence) =>
		_story is { } story && ClipAt(story, sentence) is { } clip ? clip.Seconds : null;

	// The playing clip that covers the sentence, in the story's sentence numbers; clips are counted from 0 on their page, so a clip is placed by the first sentence of its page.
	private ClipSpan? ClipAt(Story story, int sentence)
	{
		if (sentence < 0 || sentence >= _sentences.Count)
		{
			return null;
		}

		int page = PageOf(sentence);
		(int pageFirst, int pageLast) = _pageSentences[page];
		return pageFirst < 0 ? null : StoryRecordings.PlayingClips(story, _reading)
			.Where(key => key.Page == page && ClipStands(key))
			.Select(key => SpanOf(story, key, pageFirst, pageLast))
			.FirstOrDefault(span => span is { } s && s.First <= sentence && sentence <= s.Last);
	}

	private static ClipSpan? SpanOf(Story story, StoryClipKey key, int pageFirst, int pageLast)
	{
		long first = (long)pageFirst + key.First;
		if (!key.FitsPage(pageLast - pageFirst + 1) || StoryRecordings.ClipOf(story, key) is not { } recording)
		{
			return null; // the page has fewer sentences than the clip names: it was recorded for other words, so it neither plays nor counts as recorded (it stays in the story)
		}

		int last = (int)Math.Min((long)pageFirst + key.Last, pageLast);
		return new ClipSpan(key, (int)first, last, recording.Seconds);
	}

	// Every playing clip that begins after the position, the earliest first.
	private ClipSpan? NextClipAfter(Story story, int position)
	{
		ClipSpan? next = null;
		foreach (StoryClipKey key in StoryRecordings.PlayingClips(story, _reading).Where(k => ClipStands(k) && k.Page < _pageSentences.Length))
		{
			(int pageFirst, int pageLast) = _pageSentences[key.Page];
			if (pageFirst >= 0 && SpanOf(story, key, pageFirst, pageLast) is { } span && _sentences[span.First].Start > position && (next is null || span.First < next.Value.First))
			{
				next = span;
			}
		}

		return next;
	}

	private int PageOf(int sentence) => StoryRecordings.PageOfPosition(_pageStarts, _sentences[sentence].Start);

	// The sentences a page holds, by the sentence that starts on it; (-1, -1) for a page with none.
	private (int First, int Last)[] SentencesOfPages(int pageCount)
	{
		var pages = Enumerable.Repeat((First: -1, Last: -1), Math.Max(1, pageCount)).ToArray();
		for (int i = 0; i < _sentences.Count; i++)
		{
			int page = PageOf(i);
			pages[page] = (pages[page].First < 0 ? i : pages[page].First, i);
		}

		return pages;
	}

	private bool FileExists(string storyId, string name) => _library.TryResolveFile(storyId, name) is { } path && File.Exists(path);

	// A recorded clip plays its file (Slice 111, Slice 279: a page or a run of its sentences); a file that is gone reads those sentences from the book's own clips. It is playing as soon as the
	// player has the file, so there is no loading state.
	private bool TryPlayRecording(Story story, int sentence, int id)
	{
		ClipSpan? clip = ClipAt(story, sentence);
		string? path = clip is { } c ? _library.TryResolveFile(story.Id, StoryRecordings.FileOf(story, c.Key, name => FileExists(story.Id, name))) : null;
		if (clip is null || path is null || !File.Exists(path))
		{
			if (clip is not null)
			{
				ReportRecordingUnplayable(); // Slice 273 part B: the clip was to play a recording but its file is gone
				RecordedClipLog($"[RecordedClip] missing {clip.Value.Key}"); // the sentences are read from the book's own clips
			}

			return false;
		}

		int first = clip.Value.First;
		int last = clip.Value.Last;
		try
		{
			_player.Play(path, () => MainThread.BeginInvokeOnMainThread(() => ApplyRecordingEnded(id, first, last)),
				() => MainThread.BeginInvokeOnMainThread(() => ApplyRecordingFailed(id, first)));
		}
		catch (Exception)
		{
			_unplayable.Add(clip.Value.Key);
			ReportRecordingUnplayable();
			return false;
		}

		RecordedClipLog($"[RecordedClip] playing {clip.Value.Key} sentences={clip.Value.First}-{clip.Value.Last} reading={_reading}"); // Slice 286: the line a device check reads to tell which language's take played
		_recorded = RecordedPlay.Playing;
		_pauseState.Clear();
		RunOnMain(() => PieceAudio?.Invoke(true)); // sound plays: an earlier silent piece's status line goes
		ClearPending();
		return true;
	}

	// The page's recording played to its end: the read goes on with the sentence after the page (a recorded page or the book's clips), or the story is finished.
	private void ApplyRecordingEnded(int id, int clipFirst, int clipLast)
	{
		// Slice 270: Pause landed after the clip ended; the read holds here and Resume goes on. A stale id or no recording playing is ignored (Slice 271: ReadingPauseState, unit-tested).
		// The state keeps the clip's first and last sentence (Slice 279): the read goes on after the clip's own end, whatever the story plays by then.
		if (_pauseState.OnRecordingEnded(id, clipFirst, clipLast, activeReadId: _activeReadId, recordingActive: _recorded != RecordedPlay.None, paused: _recorded == RecordedPlay.Paused) != RecordingEndAction.Advance)
		{
			return;
		}

		_recorded = RecordedPlay.None;
		int next = clipLast + 1;
		if (next >= _sentences.Count)
		{
			if (TrySayEnding(id))
			{
				return; // Slice 486: the ending line is said, and its end finishes the read (EndRead)
			}

			_activeReadId = 0;
			_voiceCount.ClearIfRead(id);
			Finished = true;
			RaiseStopped(ReadStopReason.Finished);
			RaiseStateChanged();
			return;
		}

		_ = ContinueAtAsync(next);
	}

	// The recording cannot be played (a corrupt or empty file): its sentences are read from the book's own clips instead, and the read goes on from their start.
	private void ApplyRecordingFailed(int id, int clipFirst)
	{
		if (id != _activeReadId || _recorded == RecordedPlay.None)
		{
			return;
		}

		if (_story is { } story && ClipAt(story, clipFirst) is { } clip)
		{
			_unplayable.Add(clip.Key);
			RecordedClipLog($"[RecordedClip] unplayable {clip.Key}");
		}

		ReportRecordingUnplayable();
		if (_recorded == RecordedPlay.Paused)
		{
			_player.Stop();
			_recorded = RecordedPlay.None;
			_titleSaidAt = clipFirst; // the title was said before this recording: Play from here must not say it again
			RaiseStateChanged();
			return; // paused by the user: the page reads from the book's clips when they resume playing, not on its own
		}

		_ = ContinueAtAsync(clipFirst, openingSaid: true); // Slice 486: the title was said before the recording began
	}

	[Conditional("DEBUG")] // which clip played or was missing, so a device check can tell a recording from the book's own audio (Slice 279)
	private static void RecordedClipLog(string line)
	{
		Debug.WriteLine(line);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
#endif
	}

	// Slice 273 part B: a recording that cannot be played falls back to the book's own clips.
	private void ReportRecordingUnplayable() =>
		ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.Speech, Sirous.Reading.Application.Usage.FallbackReason.RecordingUnplayable);

	// A generated read ends where the next page with a parent's recording begins, and goes on there with the recording (Slice 111).
	private IReadOnlyList<VoicedSegment> StopBeforeRecordedPage(Story story, IReadOnlyList<VoicedSegment> segments, int fromPosition, int id)
	{
		if (NextClipAfter(story, fromPosition) is not { } next)
		{
			return segments;
		}

		int boundary = _sentences[next.First].Start;
		_continueRead = (id, next.First, OpeningSaid: true);
		return segments.Where(s => s.SourceEnd <= boundary).ToList(); // a segment running over the break is left to the recording, so its words are not heard twice
	}
}
