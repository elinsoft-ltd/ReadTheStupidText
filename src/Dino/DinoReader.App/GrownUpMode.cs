using System.ComponentModel;
using DinoReader.Core;

namespace DinoReader;

/// <summary>Whether the shelf is unlocked (Slice 80, Slice 418): the grown-up's ••• menus and the Store and Settings tabs. Never persisted: a new
/// process, or leaving the app, starts locked. <see cref="DinoApp"/> owns the reset on leaving; <see cref="Clock"/> is the 30-second countdown that locks it again (<see cref="LockTimer"/> ticks it).</summary>
public sealed class GrownUpMode : INotifyPropertyChanged
{
	private bool _isGrownUp;
	private LockReason? _pendingMessage; // the reason of a lock the gallery has not told about yet (another page was on top when it happened)
	private LockArea _pendingArea = LockArea.GrownUp; // the area the grown-up was in when that lock closed (Slice 691): the Store's message says "2 minutes"
	private bool _previewOnTop; // a free preview's reading page is on top of the Store (Slice 691): the Store's time still applies

	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>The shelf locked itself or was locked by hand (not by leaving the app): the gallery shows the short message.</summary>
	public event Action<LockReason>? Locked;

	public bool IsGrownUp => _isGrownUp;

	/// <summary>The lock's clock (Slice 418): unlocked while it runs, locked at zero.</summary>
	public LockClock Clock { get; } = new();

	/// <summary>The open tab (Slice 325 part A). Never persisted; entering and leaving both put it back on Books.</summary>
	public CornerTab Tab { get; private set; } = CornerTab.Books;

	public void Enter()
	{
		ResetTab();
		_previewOnTop = false; // a preview page that left without telling must not keep the Store's time on every screen
		_pendingMessage = null;
		Clock.Unlock();
		Set(true);
		RaiseCountdown();
		RateReminderHost.OnUnlocked(); // Slice 503: the rate card, only right after a passed grown-up gate and only when due
	}

	/// <summary>Locks without a message: the app left the foreground, a new window opened, or the update page took over.</summary>
	public void Leave()
	{
		ResetTab();
		_previewOnTop = false;
		Clock.Lock(LockReason.ByHand);
		Set(false);
		RaiseCountdown();
	}

	/// <summary>Locks and says why (Slice 418): the lock was tapped, or the 30 seconds ran out. The reason stays pending until the gallery shows its message.</summary>
	public void Lock(LockReason reason)
	{
		bool wasUnlocked = _isGrownUp;
		LockArea area = Clock.Area; // before Leave puts the tab back on Books
		Leave();
		if (wasUnlocked)
		{
			_pendingMessage = reason;
			_pendingArea = area;
			Locked?.Invoke(reason);
		}
	}

	/// <summary>The seconds on the countdown chip changed (raised on the thread that changed them: the timer's, a tap's, a hold's end).</summary>
	public event Action? CountdownChanged;

	/// <summary>Counts <paramref name="elapsed"/> down; when the clock runs out, locks with <see cref="LockReason.Timer"/>.</summary>
	public void Tick(TimeSpan elapsed)
	{
		if (_isGrownUp && Clock.Tick(elapsed))
		{
			Lock(LockReason.Timer);
		}

		RaiseCountdown();
	}

	/// <summary>A grown-up tap (Slice 418 item 5): the time starts again. Called from <c>UiUsage.Tap</c>, so every control a grown-up presses is covered.</summary>
	public void GrownUpTap()
	{
		Clock.GrownUpTap();
		RaiseCountdown();
	}

	/// <summary>A touch of the screen in a grown-up place (Slice 691), from <see cref="GrownUpTouch"/>: the full time of the current area again.</summary>
	public void Touch(LockTouchPhase phase)
	{
		Clock.Touch(phase);
		RaiseCountdown();
	}

	/// <summary>The press after the last touch was a child's control (a cover, the highlight's Play, the reading-language button on Books): the touch that began it did not count.</summary>
	public void UndoTouch()
	{
		Clock.UndoTouch();
		RaiseCountdown();
	}

	/// <summary>The screen changed (<see cref="UiScreen.Show"/>) or a free preview opened or left (Slice 691): the clock moves to the area of the screen now shown.</summary>
	public void ScreenChanged()
	{
		Clock.SetArea(LockTapRules.AreaOf(UiScreen.ForLock, _previewOnTop));
		RaiseCountdown();
	}

	/// <summary>A free preview's reading page opened on top of the Store (<paramref name="onTop"/>) or went (Slice 691): page turns there count as grown-up actions and the Store's 2 minutes still apply.</summary>
	public void SetPreviewOnTop(bool onTop)
	{
		_previewOnTop = onTop;
		if (onTop || UiScreen.ForLock != UiScreens.Reading)
		{
			ScreenChanged(); // leaving: the preview's reading page is still the current screen, which is no place; the Store's own appearing sets the area, so the time never drops through None
		}
	}

	/// <summary>A Debug hook (<c>lock-seconds</c>): the seconds a grown-up has after the last grown-up tap, for the flows.</summary>
	public void SetTotalSeconds(int seconds)
	{
		Clock.SetTotalSeconds(seconds);
		RaiseCountdown();
	}

	/// <summary>A Debug hook (<c>seconds=real</c>): the real times again (30 seconds, 120 in the Store) after a flow shortened them.</summary>
	public void UseRealTimes()
	{
		Clock.ClearOverride();
		RaiseCountdown();
	}

	/// <summary>Raises <see cref="CountdownChanged"/> when the whole seconds differ from the last time it was raised.</summary>
	public void RaiseCountdown()
	{
		int seconds = Clock.SecondsLeft;
		if (Interlocked.Exchange(ref _lastSeconds, seconds) != seconds)
		{
			CountdownChanged?.Invoke();
		}
	}

	private int _lastSeconds = -1;

	/// <summary>Where the grown-up was when the lock the pending message is about closed (Slice 691); read before <see cref="TakePendingMessage"/>.</summary>
	public LockArea PendingArea => _pendingArea;

	/// <summary>The reason of a lock the gallery has not shown yet, once; null when there is none.</summary>
	public LockReason? TakePendingMessage()
	{
		LockReason? reason = _pendingMessage;
		_pendingMessage = null;
		return reason;
	}

	/// <summary>Shows <paramref name="tab"/>; raises <c>PropertyChanged("Tab")</c> when it changed.</summary>
	public void SelectTab(CornerTab tab)
	{
		if (Tab != tab)
		{
			Tab = tab;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Tab)));
		}
	}

	// Through SelectTab, so the views hear of a reset even when IsGrownUp itself does not change (the debug hook, a second window).
	private void ResetTab() => SelectTab(CornerTab.Books);

	private void Set(bool value)
	{
		if (_isGrownUp != value)
		{
			_isGrownUp = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsGrownUp)));
		}
	}
}
