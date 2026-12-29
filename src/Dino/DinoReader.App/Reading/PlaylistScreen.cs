using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// Slice 598 item 10 (mocks Playing and Locked): the reading screen while a playlist plays. Locked, it shows only the line, the title, the text card and the lock; Back, the view switch, the transport, swipes and taps on the text do nothing,
/// and so do the Android back button, Esc and the iOS edge swipe. A grown-up unlocks it through the gate (the lock's own 30 seconds), and then everything works as on any reading screen until the time runs out or the lock is tapped.
/// A book opened from the shelf has none of this.
/// </summary>
public partial class ReadingPage
{
	private const string BrandPurple = "#5B57E8";
	private const string DayLineInk = "#5a5470";
	private const double ClosedLockSize = 28;
	private const double OpenLockSize = 22;
	private const double LockTapHeight = 44;
	private const double LockTextSize = 12;

	private static ReadingPage? s_swipeHeldBy; // the playlist page that switched the iOS edge swipe off; a page leaving only gives it back when it is the one holding it

	private GrownUpMode? _grownUp;
	private LockGlyph? _lockGlyph;
	private Label? _lockLabel;

	// A playlist page whose screen is locked (a shelf book is never locked).
	private bool PlaylistLocked => PlaylistScreenRules.LeaveHeld(PlaylistMode is not null, _grownUp?.IsGrownUp ?? false);

	// Set up once per page, from Load: the line, the story words on the skip buttons, "Back to playlists" and the lock button.
	private void ApplyPlaylistScreen()
	{
		if (PlaylistMode is not { } playlist)
		{
			return;
		}

		_grownUp = _services.GetRequiredService<GrownUpMode>();
		PlaylistLine.Text = AppResources.Format(AppResources.Playlists_StoryOf, playlist.Playlist.Name, playlist.Position, playlist.Count);
		SemanticProperties.SetDescription(BackButton, AppResources.Playlists_BackToPlaylists);
		Transport.SetSkipWords(AppResources.Playlists_PreviousStory, AppResources.Playlists_NextStory);
		// The header is only laid out again when the layout kind changes, and an upright phone never changes from its start: the line (hidden in the XAML) is shown here, not left to that pass.
		ApplyHeaderLayout();
		BuildPlaylistLock();
		PlaylistLockHost.IsVisible = true;
		SubscribeLock();
		RefreshPlaylistLock();
	}

	private void BuildPlaylistLock()
	{
		_lockGlyph = new LockGlyph(open: false, Color.FromArgb(BrandPurple), ClosedLockSize);
		_lockLabel = new Label { FontSize = LockTextSize, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap };
		var row = new HorizontalStackLayout { Spacing = 8, MinimumHeightRequest = LockTapHeight, HorizontalOptions = LayoutOptions.Center, Children = { _lockGlyph, _lockLabel } };
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => OnPlaylistLockTapped(); // no-tap-count: OnPlaylistLockTapped counts it (UiUsage.Tap, OpenCorner)
		row.GestureRecognizers.Add(tap);
		row.AutomationId = "ReadingPlaylistLock";
		PlaylistLockHost.Content = row;
	}

	// The lock row: locked is the closed lock and "Locked" in ink; unlocked is the open lock and the seconds left in brand purple (mock Playing, Locked).
	private void RefreshPlaylistLock()
	{
		if (PlaylistMode is null || _lockGlyph is null || _lockLabel is null || _grownUp is null)
		{
			return;
		}

		bool unlocked = _grownUp.IsGrownUp;
		Color ink = unlocked ? Color.FromArgb(BrandPurple) : _theme.Ink;
		_lockGlyph.Set(open: unlocked, ink, unlocked ? OpenLockSize : ClosedLockSize);
		_lockLabel.TextColor = ink;
		_lockLabel.FontAttributes = unlocked ? FontAttributes.Bold : FontAttributes.None;
		_lockLabel.Text = unlocked ? AppResources.Format(AppResources.Playlists_UnlockedCountdown, _grownUp.Clock.SecondsLeft) : AppResources.Lock_Locked;
		SemanticProperties.SetDescription(PlaylistLockHost, unlocked ? AppResources.Lock_UnlockedA11y : AppResources.Lock_LockedA11y);
		PlaylistLine.TextColor = _theme.IsBedtime ? _theme.Ink : Color.FromArgb(DayLineInk);
		ApplyPlaylistControls(!PlaylistLocked);
	}

	// Hidden, not removed, so the text card keeps its size when the lock closes (a layout change would repaginate the page the child is reading).
	private void ApplyPlaylistControls(bool active)
	{
		foreach (View view in new View[] { BackButton, HeaderControls, Transport })
		{
			view.Opacity = active ? 1 : 0;
			view.InputTransparent = !active;
			AutomationProperties.SetExcludedWithChildren(view, !active); // Slice 769 B1: faded out and dead to touch, so a screen reader must not offer Back, the view switch or the transport either
		}

		Surface.InputTransparent = !active;
		BookWords.InputTransparent = !active;
		HoldSwipeBack(!active);
	}

	// iOS: the edge swipe pops the page, so it is off while locked. Only the page that switched it off gives it back.
	private void HoldSwipeBack(bool held)
	{
		if (held)
		{
			s_swipeHeldBy = this;
			RecordSwipeBack.Allow(false);
		}
		else if (s_swipeHeldBy == this)
		{
			s_swipeHeldBy = null;
			RecordSwipeBack.Allow(true);
		}
	}

	private void SubscribeLock()
	{
		if (_grownUp is null)
		{
			return;
		}

		UnsubscribeLock();
		_grownUp.CountdownChanged += OnLockChanged;
		_grownUp.PropertyChanged += OnGrownUpPropertyChanged;
	}

	private void UnsubscribeLock()
	{
		if (_grownUp is null)
		{
			return;
		}

		_grownUp.CountdownChanged -= OnLockChanged;
		_grownUp.PropertyChanged -= OnGrownUpPropertyChanged;
	}

	private void OnGrownUpPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => OnLockChanged();

	// Raised from the lock timer's thread: the screen changes on the main thread.
	private void OnLockChanged() => Dispatcher.Dispatch(RefreshPlaylistLock);

	// The page is going away: nothing is listened to and the swipe is given back.
	private void ReleasePlaylistScreen()
	{
		UnsubscribeLock();
		HoldSwipeBack(false);
	}

	private void OnPlaylistLockTapped()
	{
		UiUsage.Tap(UiControls.OpenCorner); // the closed list's one name for the lock (Slice 418)
		if (_grownUp is null)
		{
			return;
		}

		bool lockNow = PlaylistScreenRules.TapOnLock(_grownUp.IsGrownUp) == PlaylistLockTap.LockNow;
		PlaylistLog.Write($"lock tapped, {(lockNow ? "locking now" : "asking the gate")}");
		if (lockNow)
		{
			_grownUp.Lock(LockReason.ByHand);
			return;
		}

		BackgroundWork.Run(FallbackArea.Ui, UnlockThroughGateAsync, FallbackReason.TapFailed);
	}

	private async Task UnlockThroughGateAsync()
	{
		var gate = _services.GetRequiredService<GrownUpGate>();
		if (await gate.RequestAsync(Navigation))
		{
			_grownUp?.Enter();
		}
	}

	// A press on the playlist screen while unlocked starts the 30 seconds again (the reading screen is not a grown-up screen, so UiUsage does not do it).
	private void PlaylistTap()
	{
		if (PlaylistMode is not null)
		{
			_grownUp?.GrownUpTap();
		}
	}

	/// <summary>Windows Ctrl+L: the lock button's tap; false on a book opened from the shelf.</summary>
	internal bool TryToggleLockFromKeyboard()
	{
		if (TryPreviewLockFromKeyboard())
		{
			return true;
		}

		if (PlaylistMode is null || !_onStack || !_visible)
		{
			return false;
		}

		OnPlaylistLockTapped();
		return true;
	}
}
