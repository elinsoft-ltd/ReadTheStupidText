using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

// Slice 552: the reading page's wait overlay, moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	private const double WaitCornerRadius = 18; // the picture box's corner (frame 64)
	private const double TransportWhileWaiting = 0.4; // the player row is dimmed while the wait overlay shows (frame 64)

	private readonly WaitOverlay _waitOverlay = DinoWait.OverPicture();
	private readonly WaitController _wait;
	private bool _loadingSeen;
	private readonly ReadWaitOwner _waitOwner = new();
	private bool _firstLoadDone; // the first Loading is the book opening; later ones are restarts the reader triggered
	private static readonly TimeSpan PackLookEvery = TimeSpan.FromMilliseconds(250);
	private readonly PackWaiter _packWaiter; // Slice 720 C1, built in the constructor
	private int _packWaitRequest; // the read request the pack wait stands for; a newer one that did not join it drops the waiting read
	private int _packWaitSessionStarts;
	private bool _packWaitShown; // the overlay's wait is the pack wait's
	private string? _packWaitLine;
	private bool _languageChoosing; // the story-language list is open or its pick is being applied

	// Slice 143: a read that is waiting for its first audio (the voice, or the translation it needs) shows the wait overlay after 500 ms
	// and hides it the moment audio plays, or the read stops or fails. Cancel stops the read and goes back to the shelf.
	private WaitController BuildWait()
	{
		SurfaceHost.Children.Add(_waitOverlay);
		_waitOverlay.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == VisualElement.IsVisibleProperty.PropertyName)
			{
				Transport.Opacity = _waitOverlay.IsVisible ? TransportWhileWaiting : 1;
				Transport.InputTransparent = _waitOverlay.IsVisible;
			}
		};
		_waitOverlay.SizeChanged += (_, _) =>
			_waitOverlay.Clip = new Microsoft.Maui.Controls.Shapes.RoundRectangleGeometry(WaitCornerRadius, new Rect(0, 0, _waitOverlay.Width, _waitOverlay.Height));
		var wait = new WaitController(_waitOverlay);
		wait.CancelRequested += OnWaitCancelled;
		wait.ShownChanged += shown => ReadStartTrace.Write(shown ? $"wait overlay shown ({wait.Stage})" : "wait overlay hidden"); // Slice 259 item 1: Debug trace, proves the 500 ms rule on a device
		return wait;
	}

	// Slice 720 C1: a read about to start while its book's sound pack is queued or downloading waits for the pack under the same overlay (what it waits for, the percent, Cancel). Returns the sentence to
	// read from now, or null when nothing is to be read here: another start is already waiting (it takes this one's sentence), the page was left, or another read took over.
	private async Task<int?> WaitForPackAsync(int sentence)
	{
		_packWaitRequest = _readRequests;
		if (_packWaiter.TryJoin(sentence))
		{
			return null;
		}

		if (_preview is not null || _story?.SourceId is null || _session.State != SessionState.Idle)
		{
			return sentence; // no pack to wait for, or a read already runs (one the reader chose to hear without its pack among them)
		}

		_packWaitSessionStarts = _session.StartRequests;
		Story waitingBook = _story;
		PackWaitResult result;
		try
		{
			result = await _packWaiter.RunAsync(sentence);
		}
		finally
		{
			EndPackWait();
		}

		LogPackWait($"ended={result.End}");
		if (result.Waited)
		{
			RecordPackWait(waitingBook, result.End, result.WaitedFor); // until the pack was settled: the time the read was then held back (screen locked, list open) is not the download's
		}

		if (result.End == PackWaitEnd.Left || PackWaitOvertaken)
		{
			return null;
		}

		RecordBookClosedEnd(waitingBook, ReadIn(waitingBook), result);
		if (result.Closed is not null)
		{
			return null; // Slice 801: a closed book is never read without its sound (no network, Cancel, a failed download, a sound only a newer app takes): the page stays as it was
		}

		if (result.MissesPack && _story is { } book)
		{
			ReportMissingOnPlay(book, ReadIn(book)); // the read goes on without the sound it should have had
		}

		return _packWaiter.Sentence;
	}

	// Slice 801: how a wait in a closed book ended: the sound arrived, or the book stays closed for the reason the look gave (the demo read is not counted, like every reading count).
	private void RecordBookClosedEnd(Story book, string language, PackWaitResult result)
	{
		BookDoorReason? reason = result.Closed ?? (result.BeganClosed && result.End is PackWaitEnd.Installed or PackWaitEnd.Left ? BookDoorReason.Coming : null);
		if (reason is { } why && DemoReadCounting.Counts(UsageEventName.BookClosed, _demoRead))
		{
			string stage = BookDoorUsage.StageOf(result.End);
			_usage.Record(UsageEventName.BookClosed, book, BookDoorUsage.Detail(why, stage), language, count: _services.GetRequiredService<ShelfAudioPacks>().PackLanguagesOnPhone(book));
		}
	}

	private bool PackWaitOvertaken => _readRequests != _packWaitRequest || _session.StartRequests != _packWaitSessionStarts;

	// The waiting read stays pending while this says no: it never starts under the language list, on a covered page or with the window stopped (lock, screen off, another app).
	private bool MayStartWaitingRead() => !_languageChoosing && _visible && !_session.WindowStopped;

	private void RecordPackWait(Story book, PackWaitEnd end, TimeSpan waited)
	{
		if (DemoReadCounting.Counts(UsageEventName.PackWait, _demoRead)) // the intro's demo read is not a real reading: its wait is left out like every other reading count
		{
			RecordPackWaitCount(book, end, waited);
		}
	}

	private void RecordPackWaitCount(Story book, PackWaitEnd end, TimeSpan waited) =>
		_usage.Record(UsageEventName.PackWait, book, AudioPackUsage.WaitEnd(end, PackWaitOvertaken), ReadIn(book), count: (int)waited.TotalSeconds);

	private PackWaitLook LookForPack() =>
		_story is { SourceId: { } id } book && _onStack
			? _services.GetRequiredService<ShelfAudioPacks>().WaitLook(book, id, ReadIn(book))
			: default;

	// Runs at every look while the wait lasts: begins the overlay's wait (it shows only after 500 ms) and keeps its percent and language up to date.
	private void ShowPackWait(PackWaitLook look)
	{
		if (PackWaitOvertaken)
		{
			_packWaiter.Leave(); // the reader moved the mark, or a read started past this wait: that one counts
			return;
		}

		if (_story is { } book && _languageWaiter is null) // Slice 801: a language change's wait has the overlay while it lasts
		{
			ShowSoundWait(ReadIn(book), look.Percent);
		}
	}

	private void ShowSoundWait(string language, int percent)
	{
		if (_wait.IsActive && !_packWaitShown)
		{
			return; // a save or an import shows its own wait
		}

		string line = AppResources.Format(AppResources.Reading_GettingBookSound, LanguageNames.NativeName(language), percent);
		if (!_packWaitShown || line != _packWaitLine)
		{
			LogPackWait($"waiting percent={percent}");
			_packWaitShown = true;
			_packWaitLine = line;
			_wait.Begin(WaitStage.GettingFile, line, canCancel: true); // while the wait runs this re-words it
			ApplyScreenAwake();
		}
	}

	private void EndPackWait()
	{
		if (_packWaitShown)
		{
			_packWaitShown = false;
			EndWait();
			ApplyScreenAwake();
		}
	}

	[Conditional("DEBUG")]
	private static void LogPackWait(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] pack-wait {what}"); // a flow reads that the read waited and why the wait ended
#endif
	}

	private void ApplyWait()
	{
		bool loading = _session.State == SessionState.Loading;
		if (loading)
		{
			_loadingSeen = true;
		}
		else
		{
			_firstLoadDone |= _loadingSeen; // only a Loading that has ended is the book opening; an Idle before it is not
		}

		// Slice 148: this page ends the one wait it began (loading or stalled) as soon as the read no longer needs it; a wait it did not begin (save, import) is left alone.
		ReadWaitAction action = _waitOwner.Next(loading, stalled: false, ForeignWaitActive()); // nothing stalls any more: no engine builds audio while the read waits
		if (action == ReadWaitAction.End)
		{
			EndWait();
		}
		else if (action == ReadWaitAction.Begin)
		{
			BeginReadWait();
		}
	}

	private bool ForeignWaitActive()
	{
		return _wait.IsActive && !_waitOwner.Owns;
	}

	private void BeginReadWait()
	{
		bool translating = IsTranslating();
		WaitStage stage = translating ? WaitStage.Translating : WaitStage.PreparingVoice;
		_wait.Begin(stage, translating ? AppResources.Wait_Translating : AppResources.Wait_GettingBook, canCancel: true); // while a wait runs this re-words it
	}

	// Cancel, or the page leaving: the overlay goes whichever wait showed, and the page owns none.
	private void EndOwnedWait()
	{
		_waitOwner.Cancelled();
		EndWait();
	}

	private void EndWait()
	{
		if (_wait.IsActive)
		{
			_wait.End();
		}
	}

	private bool IsTranslating()
	{
		return _story is { } story && _services.GetRequiredService<StoryTranslator>().Applies(story, _session.ReadingLanguage);
	}

	// Cancel always stops the read; only the wait of opening the book (the first load) also goes back to the shelf. A mid-book restart stays on the page.
	private async void OnWaitCancelled()
	{
		if (_previewSwitch.Downloading)
		{
			return; // Slice 693 B3: Cancel on a preview's language switch only stops the sound fetch (its own token); the read and the page stay
		}

		if (_languageWaiter is { } languageWait)
		{
			languageWait.Cancel(); // Slice 801: Cancel of a language change's wait keeps the book in the language it had, and a read that was going on goes on
			return;
		}

		if (_packWaiter.IsWaiting)
		{
			_packWaiter.Cancel(); // Cancel of the pack wait stays in the book: a closed book stays unread (Slice 801), an open one is read without the pack (Slice 720 C1)
			return;
		}

		bool opening = !_firstLoadDone;
		try
		{
			EndOwnedWait();
			_session.Stop(ReadStopReason.Cancelled);
			if (opening)
			{
				await _busy.RunAsync(() => Navigation.PopAsync());
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the page stays open
			Debug.WriteLine($"Dino Reader could not leave the page after Cancel: {ex}"); // async void: a throw here would crash the app
		}
	}
}
