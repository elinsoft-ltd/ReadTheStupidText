using DinoReader.Core;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

// Slice 552: the reading page's screen-awake rule and its window stop and resume handling, moved out of ReadingPage.xaml.cs. The ScreenAwake rules in the app's CLAUDE.md are unchanged.
public partial class ReadingPage
{
	private Window? _watchedWindow;
	private readonly BeatCoverFacts _beatCover = new(); // Slice 383: the fact the silent beat's cover is made of (the page is shown); every page event ends in PublishBeatCover

	// One rule for the screen: on while the book plays and the page is still on the navigation stack (a gate or
	// sheet over it leaves the audio, and so the screen, running). Paused releases the screen on purpose: the
	// screen stays on only while the book is read aloud, or while a read visibly waits for its sound pack
	// (Slice 720: an auto-lock there would hold the read back). Also retries the window subscription, as
	// Window can still be null in OnAppearing.
	private void ApplyScreenAwake()
	{
		WatchWindow(_onStack);
		ScreenAwake.Set(this, _onStack && (ScreenAwake.Wants(_session.State) || _packWaitShown));
	}

	// While the window is stopped the screen is released (audio can keep running and change state in the
	// background); coming back to the front sets it again, since iOS and a recreated Android window drop it.
	private void OnWindowStoppedReleaseScreen(object? sender, EventArgs e)
	{
		ScreenAwake.Suspend(true);
		_session.SetWindowStopped(true); // Slice 383: a lock raises Window.Stopped, not OnDisappearing; the read and a silent beat go on, only the log line below and the one in the session tell
		AudioPackLog.Write("window stopped (lock, screen off, Home or another app)"); // a device check reads that the screen really slept
		_ = _usage.FlushAsync();
	}

	private void OnWindowActivatedClearStop(object? sender, EventArgs e) => _session.SetWindowStopped(false); // a recreated activity gets onResume (Activated) with no onRestart (Resumed)

	private void OnWindowResumedKeepScreen(object? sender, EventArgs e)
	{
		using var span = DinoReader.Testing.MainThreadSpans.Measure(nameof(OnWindowResumedKeepScreen)); // Slice 601: a foreground subscriber, Debug-only span
		ScreenAwake.Suspend(false);
		_session.SetWindowStopped(false);
	}

	// The silent beat's cover is the page itself (Slice 383): hidden unless the page is shown (a gate or sheet over it, the page leaving pause a beat). The window never covers it; BeatCoverFacts in Core is the tested rule.
	private void PublishBeatCover() => _session.SetBeatHidden(_beatCover.Hidden);

	private void WatchWindow(bool watch)
	{
		Window? target = watch ? Window : null;
		if (ReferenceEquals(_watchedWindow, target))
		{
			return;
		}

		if (_watchedWindow is { } old)
		{
			old.Stopped -= OnWindowStoppedReleaseScreen;
			old.Resumed -= OnWindowResumedKeepScreen;
			old.Activated -= OnWindowActivatedClearStop;
		}

		_watchedWindow = target;
		if (target is not null)
		{
			target.Stopped += OnWindowStoppedReleaseScreen;
			target.Resumed += OnWindowResumedKeepScreen;
			target.Activated += OnWindowActivatedClearStop;
		}
	}
}
