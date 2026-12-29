using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Android.Views;
using AndroidX.Core.View;
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

[Activity(WindowSoftInputMode = SoftInput.AdjustResize, Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
// Slice 438: Sonos opens dinoreader://sonos-link?code=... (from the link page's intent: URL) to link a home; SonosLinkRouter shows the Link screen.
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable], DataScheme = "dinoreader", DataHost = "sonos-link")]
// Slice 479 A2: the same link page as a verified Android App Link (assetlinks.json on each host), so Sonos's https appUrl opens the app directly; the page still serves a phone without the app.
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable], AutoVerify = true, DataScheme = "https", DataHosts = ["dino.elinsoft.co.uk", "dinoreader.sirous.uk"], DataPathPrefix = "/dino/sonos-link")]
public class MainActivity : MauiAppCompatActivity
{
	// MAUI sets the bar icons from the system night mode, but only the reading screen follows it.
	// SystemBarIcons picks them from the page background actually shown; a UI mode change makes the
	// framework reset the bars, so the last choice is applied again.
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		SystemBarIcons.Applier = ApplyDarkIcons;
		SupportFragmentManager?.RegisterFragmentLifecycleCallbacks(new ModalBarIcons(), false);
		AndroidReadAloud.Install(); // Slice 477: the media foreground service that keeps a book reading through a long lock
		// Slice 403 item 2: the fold's bounds feed FoldState. Item 3: ConfigurationChanges above already lists screen size, layout and orientation, so a fold or unfold keeps this activity (and the reading session in it).
		_fold = new Folding.AndroidFoldAdapter(this);
		_fold.Start();
		// Slice 470 review 1 #6: a tap can also re-create an activity Android had destroyed while the process lived (a saved bundle, no OnNewIntent), so the extras are read then too;
		// ReceiveTap drops a release time this process already handed over, so a re-created activity never replays the same tap.
		if (!LaunchedFromHistory)
		{
			ReceiveTap(Intent);
		}
	}

	// Slice 766: the link an activity was started with is handed over here, not in OnCreate. base.OnPostCreate raises Window.Created, where this activity's window attaches its
	// link handler; before that the handler still belongs to the window behind (Sonos starts a second activity while Dino runs).
	protected override void OnPostCreate(Bundle? savedInstanceState)
	{
		base.OnPostCreate(savedInstanceState);
		if (savedInstanceState is null && !LaunchedFromHistory)
		{
			SonosLinkRouter.Receive(Intent?.DataString); // a start by the link; a recreated activity (rotation) must not open the screen again
		}
	}

	// Opened from Recents, Android hands back the original intent: its link was used already.
	private bool LaunchedFromHistory => Intent?.Flags.HasFlag(ActivityFlags.LaunchedFromHistory) == true;

	private static string? _lastTapSince;

	private static void ReceiveTap(Intent? intent)
	{
		string? since = intent?.GetStringExtra(NewBooksPushRules.SinceKey);
		if (since is null || since == _lastTapSince)
		{
			return;
		}

		_lastTapSince = since; // Slice 470 P3: the notification's data arrives as intent extras (cold start, re-created activity, warm tap)
		NewBooksPushRouter.Receive(key => intent!.GetStringExtra(key));
	}

	// The activity is SingleTop, so a link arriving while the app runs comes here instead of creating a second activity.
	protected override void OnNewIntent(Intent? intent)
	{
		base.OnNewIntent(intent);
		SonosLinkRouter.Receive(intent?.DataString);
		ReceiveTap(intent); // Slice 470 P3: a warm tap on the notification
	}

	private Folding.AndroidFoldAdapter? _fold;

	protected override void OnDestroy()
	{
		_fold?.Stop();
		_fold = null;
		if (SystemBarIcons.Applier == ApplyDarkIcons)
		{
			SystemBarIcons.Applier = null; // only its own: the activity Sonos started ends while the launcher's one lives on (Slice 766 item 4)
		}

		base.OnDestroy();
	}

	// Slice 691: every touch of the activity's window, seen before any view handles it. It only looks (GrownUpTouch is cheap, throttled and silent while locked) and always passes the event on unchanged.
	// MAUI modal pages and alerts are dialogs with their own windows that never come through here: the grown-up ones (the drop-language sheet) count their presses through UiUsage, and an alert holds the clock.
	public override bool DispatchTouchEvent(MotionEvent? e)
	{
		if (e is not null)
		{
			AndroidCardScroll.Watch(e); // Slice 706: whether a finger is still on the caption card
			GrownUpTouch.Observe(PhaseOf(e.ActionMasked));
		}

		return base.DispatchTouchEvent(e);
	}

	private static LockTouchPhase PhaseOf(MotionEventActions action) => action switch
	{
		MotionEventActions.Down => LockTouchPhase.Down,
		MotionEventActions.Up or MotionEventActions.Cancel => LockTouchPhase.Up,
		_ => LockTouchPhase.Move, // move, a second finger down or up, scroll
	};

	// MAUI's window handler sets the bars when the window connects, which can land after the first
	// page appeared: apply the page's choice again once the window has focus.
	public override void OnWindowFocusChanged(bool hasFocus)
	{
		base.OnWindowFocusChanged(hasFocus);
		if (hasFocus)
		{
			SystemBarIcons.Reapply();
		}
	}

	// Play's immediate update must be shown again when the app returns while it is still running (Slice 132).
	protected override void OnResume()
	{
		base.OnResume();
		SystemBarIcons.Applier = ApplyDarkIcons; // the activity in front owns the bars, also after a second one took them (Slice 766 item 4)
		_ = StoreUpdater.ResumePlayUpdateAsync(this);
	}

	public override void OnConfigurationChanged(Configuration newConfig)
	{
		base.OnConfigurationChanged(newConfig);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Fold] configuration changed, activity kept width={newConfig.ScreenWidthDp}dp"); // item 3: a fold or unfold never recreates the activity
#endif
		_fold?.OnConfigurationChanged(newConfig); // review 1 #5: the device class is read again from the new size, whichever of this and the WindowManager callback came first
		SystemBarIcons.Reapply();
		SystemTheme.Raise();
	}

	private void ApplyDarkIcons(bool dark)
	{
		ApplyDarkIcons(Window, dark);
		foreach (AndroidX.Fragment.App.Fragment fragment in SupportFragmentManager?.Fragments ?? [])
		{
			ApplyDarkIcons((fragment as AndroidX.Fragment.App.DialogFragment)?.Dialog?.Window, dark);
		}
	}

	private static void ApplyDarkIcons(Android.Views.Window? window, bool dark)
	{
		if (window is null || WindowCompat.GetInsetsController(window, window.DecorView) is not { } controller)
		{
			return;
		}

		controller.AppearanceLightStatusBars = dark;
		controller.AppearanceLightNavigationBars = dark;
	}

	// A modal page is a dialog with its own window, which MAUI gives light icons from the theme's colorPrimary. It can open after its page appeared, so the choice is applied again when it starts.
	private sealed class ModalBarIcons : AndroidX.Fragment.App.FragmentManager.FragmentLifecycleCallbacks
	{
		public override void OnFragmentStarted(AndroidX.Fragment.App.FragmentManager? fm, AndroidX.Fragment.App.Fragment? f)
		{
			base.OnFragmentStarted(fm, f);
			if (f is AndroidX.Fragment.App.DialogFragment)
			{
				SystemBarIcons.Reapply();
			}
		}
	}

	// Play's in-app update and the own-music picker (Slice 619) return through the legacy activity-result channel. (Slice 305: Dino links no ML Kit document scanner any more, so there is no scan to forward.)
#pragma warning disable CS0618
	protected override void OnActivityResult(int requestCode, Result resultCode, Android.Content.Intent? data)
	{
		base.OnActivityResult(requestCode, resultCode, data);
		StoreUpdater.HandleActivityResult(requestCode, resultCode);
		OwnMusicPicker.HandleActivityResult(requestCode, resultCode, data);
	}
#pragma warning restore CS0618
}
