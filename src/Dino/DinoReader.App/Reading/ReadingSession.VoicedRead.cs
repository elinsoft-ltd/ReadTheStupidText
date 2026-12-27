using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

// Slice 552: how a read of ReadingSession starts when no parent's recording covers its first sentence: the voiced pieces, the animal sounds, the part takes, and the once-per-book voice count (Slice 267, Slice 297).
public sealed partial class ReadingSession
{
	private sealed record VoiceToCount(Story Story, IReadOnlyList<VoicedSegment> Segments, StoryVoicing.VoiceWhy Why);

	private readonly PendingVoiceCount<VoiceToCount> _voiceCount = new(); // Slice 297: the read's voice, counted when its first clip plays (not when the read starts), so a read that fails before any audio counts nothing; also the once-per-book key (one read_voice count per book and reading language in this session, not one per mid-book start)

	// A superseded or stopped read never alerts and never touches the current read's loading state.
	private async Task TryStartReadAsync(Story story, int fromPosition, int id, CancellationToken cancellation, bool openingSaid)
	{
		try
		{
			await StartVoicedReadAsync(story, fromPosition, id, cancellation, openingSaid);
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

	private async Task StartVoicedReadAsync(Story story, int fromPosition, int id, CancellationToken cancellation, bool openingSaid)
	{
		string reading = _reading; // this read keeps the language it started in, whatever the screen switches to meanwhile
		bool untranslated = false;
		StoryVoicing.VoiceWhy why = LinesOf(story, reading, fromPosition, openingSaid);
		IReadOnlyList<VoicedSegment> segments = await _voicing.VoiceAsync(story, reading, fromPosition, cancellation, () => untranslated = true, why);
		_startTrace?.Voiced(id, segments.Count, untranslated);
		if (id != _pendingReadId)
		{
			return;
		}

		segments = StopBeforeRecordedPage(story, segments, fromPosition, id);
		if (segments.Count == 0 && _continueRead is { } cut && cut.ReadId == id)
		{
			_continueRead = null;
			_ = ContinueAtAsync(cut.Sentence, cut.OpeningSaid);
			return;
		}

		await AnimalClipFiles.EnsureAsync(AnimalClipRuns.KindsIn(segments), reading);
		cancellation.ThrowIfCancellationRequested(); // a Stop, Back or another sentence during the copy: this read never plays a clip
		if (id != _pendingReadId)
		{
			return;
		}

		IReadOnlyList<PartTakeSpan> takes = await TakeSpansAsync(story, reading);
		cancellation.ThrowIfCancellationRequested();
		if (id != _pendingReadId)
		{
			return;
		}

		_takes = takes; // Slice 443 review: held only once this read is known to be the current one, so a stale read never writes takes back after UpdateStory cleared them
		_voiceCount.Begin(id, reading, new VoiceToCount(story, PartTakes.WithoutTakeWords(segments, takes), why)); // Slice 273: counted on the pieces this read really plays, after the recorded page cut off the rest; Slice 297: at the first clip, see CountVoiceOnFirstClip; Slice 443: the words a part take stands in for are not the book's voice
		bool shelfBook = UsageEvent.ShelfId(story.SourceId) is not null; // Slice 351: an own book never has a pack, so its silent pieces report nothing
		BeginSteps(segments, takes, id, cancellation, ClipMisses.SilentPieceReasonFor(shelfBook, why.Reason, why.Misses), story, reading, why.Misses);
	}

	// Slice 297: the first clip of a read has started playing, so its voice is counted now; a later clip, or a clip of another read, counts nothing (the pending count is taken once, and only by its own read).
	private void CountVoiceOnFirstClip(int readId)
	{
		if (_voiceCount.Take(readId) is not { } pending)
		{
			return;
		}

		RunOnMain(() => // StartStep can run off the main thread; the VoiceUsed handlers and the once-per-book key are used on it
		{
			try
			{
				CountVoiceOncePerBook(pending.Payload.Story, pending.Reading, pending.Payload.Segments, pending.Payload.Why);
			}
			catch (Exception ex)
			{
				// no-fallback: counting is best effort and must never fail a read whose first clip already plays
				AudioPackLog.Write($"the voice count of read {readId} failed ({ex.GetType().Name})");
			}
		});
	}

	// Slice 267: the voice a book is read with is counted once per book and reading language in this session, at the moment its first clip plays (Slice 297).
	private void CountVoiceOncePerBook(Story story, string reading, IReadOnlyList<VoicedSegment> segments, StoryVoicing.VoiceWhy why)
	{
		if (!StoryVoicing.SpeaksAnyPiece(segments))
		{
			return; // nothing is played, so nothing is counted and the once-per-book key stays free for a read that plays
		}

		if (_voiceCount.IsBookClaimed(story.Id, reading))
		{
			return;
		}

		ReadVoiceUse use = _voicing.ReportVoiceUsed(story, segments, why);
		if (!_voiceCount.ClaimBook(story.Id, reading)) // claimed only after the report succeeded, so a throw above leaves the book free for the next read
		{
			return;
		}

		AudioPackLog.Write($"first clip plays, the voice is counted (book {story.Id}, reading {reading})");
		try
		{
			VoiceUsed?.Invoke(story, use, reading);
		}
		catch (Exception ex)
		{
			// no-fallback: counting is best effort and never reports itself
			AudioPackLog.Write($"the voice-used count failed ({ex.GetType().Name})");
		}
	}
}
