using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

// Slice 552: how a read of ReadingSession ends: it plays everything, is cancelled, or fails; and the pending (loading) marker that goes with it.
public sealed partial class ReadingSession
{
	// The read has played everything: it goes on where a recorded page begins, or the story is finished.
	private void EndRead(int id)
	{
		SetLine(null, whole: true); // Slice 814: a title said on its own, or the ending, was said to its end
		_activeReadId = 0;
		_voiceCount.ClearIfRead(id);
		if (_continueRead is { } cut && cut.ReadId == id)
		{
			_continueRead = null;
			_ = ContinueAtAsync(cut.Sentence, cut.OpeningSaid);
			return;
		}

		Finished = true;
		AppTrace.Reading(TraceLines.ReadingEvent.Stopped, TraceLines.ReadingReason.Finished);
#if DEBUG
		int pagesWithText = _pageSentences.Count(p => p.First >= 0);
		string all = _pagesReached.Count == pagesWithText ? "all " : "";
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] book finished: read {all}{_pagesReached.Count} of {pagesWithText} pages"); // Slice 383: read-while-locked expects "read all"; a count short of the total is a failed read
#endif
		RaiseStopped(ReadStopReason.Finished);
		RaiseStateChanged(); // the page counts a finished book from this
	}

	private CancellationToken BeginReadCancellation()
	{
		CancelRead();
		_readCancellation = new CancellationTokenSource();
		return _readCancellation.Token;
	}

	private void CancelRead()
	{
		_readCancellation?.Cancel();
		_readCancellation?.Dispose();
		_readCancellation = null;
	}

	private void FailRead(int id)
	{
		bool wasCurrent = id == _pendingReadId;
		if (wasCurrent)
		{
			_activeReadId = 0;
			_voiceCount.ClearIfRead(id);
		}

		ClearPendingIfCurrent(id);
		if (wasCurrent)
		{
			SetLine(null);
			RaiseStopped(ReadStopReason.Failed);
			Failed?.Invoke(this, EventArgs.Empty);
		}
	}

	private void ClearPendingIfCurrent(int id)
	{
		if (id == _pendingReadId)
		{
			ClearPending();
		}
	}

	// The first sound of the read being traced (a premade clip or a silent piece); later sounds of the same read and other reads' sounds log nothing.
	// The trace is read through a local copy and cleared only if it is still that copy, so a trace a new read just started is never wiped; readId is the read that raised the sound.
	private void NoteFirstSound(string how, int readId)
	{
		ReadStartTrace? trace = Volatile.Read(ref _startTrace);
		if (trace?.FirstSound(readId, how) == true)
		{
			Interlocked.CompareExchange(ref _startTrace, null, trace);
		}
	}

	private void ClearPending()
	{
		_pendingReadId = 0;
		RaiseStateChanged();
	}
}
