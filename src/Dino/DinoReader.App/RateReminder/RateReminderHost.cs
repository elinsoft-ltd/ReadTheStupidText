using System.ComponentModel;
using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary><see cref="IRateReminderStore"/> over the app's <c>Preferences</c>.</summary>
internal sealed class PreferencesRateStore : IRateReminderStore
{
	public string? Get(string key) => Preferences.Default.Get(key, (string?)null);

	public void Set(string key, string value) => Preferences.Default.Set(key, value);
}

/// <summary>
/// Shows the rate card at the right moment (Slice 503). Only a parent who just passed the grown-up gate can see it: <see cref="GrownUpGate"/> calls <see cref="GatePassed"/>, then <see cref="GrownUpMode.Enter"/> calls
/// <see cref="OnUnlocked"/>, which shows the card over the unlocked page when the schedule says so. Never in child mode, never before the gate. While the store's own review sheet shows, the visit guard keeps the visit open (Slice 774).
/// </summary>
internal static class RateReminderHost
{
	private static readonly TimeSpan GateWindow = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan StoreWait = TimeSpan.FromSeconds(45); // the Windows Store dialog has no timeout of its own

	private static readonly object Gate = new();
	private static INavigation? _gateNavigation;
	private static DateTimeOffset _gatePassedAt;
	private static bool _showing;
	private static RatePopupPage? _current; // the card that is up, for the stale-card check
	private static DateTimeOffset? _stoppedAt;
#if DEBUG
	private static bool _forced;
#endif

	public static RateReminderSchedule Schedule { get; } = new(new PreferencesRateStore());

	/// <summary>One open: an app start. Called once per process.</summary>
	public static void CountStart() => Count("start");

	/// <summary>The window stopped (Home, another app, the screen locked): remembers when, so a return after <see cref="AwayTracker.DefaultThreshold"/> counts as an open.</summary>
	public static void WindowStopped() => _stoppedAt = DateTimeOffset.UtcNow;

	/// <summary>The window came back: one open when it was away long enough that grown-up mode re-locked, none for a quick look at another app.</summary>
	public static void WindowResumed()
	{
		if (_stoppedAt is { } stopped && DateTimeOffset.UtcNow - stopped > AwayTracker.DefaultThreshold)
		{
			Count("return");
		}

		_stoppedAt = null;
		RecoverStaleCard();
	}

	// A card that is on no modal stack any more (removed by something that never told it, such as the update page popping every modal) is closed now, so the awaiting show ends.
	/// <summary>Called right after the app pops every modal (the update page): the card is off the stack now, so its show ends and the visit guard is released at once.</summary>
	public static void RecoverStaleCard()
	{
		if (_current is { } page)
		{
			MainThread.BeginInvokeOnMainThread(async () => await RecoverObservedAsync(page));
		}
	}

	// The recovery is awaited here so a throw is logged and counted, never left unobserved.
	private static async Task RecoverObservedAsync(RatePopupPage page)
	{
		try
		{
			await page.RecoverAsync();
		}
		catch (Exception ex)
		{
			Log($"recover failed {ex.GetType().Name}: {ex.Message}");
			DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.TapFailed);
		}
	}

	private static void Count(string kind)
	{
		Schedule.CountOpen(DateTimeOffset.UtcNow);
		Log($"open counted ({kind}) {Schedule.Describe()}");
	}

	/// <summary>The gate was answered right on <paramref name="navigation"/>; the next <see cref="GrownUpMode.Enter"/> (within seconds) may show the card.</summary>
	public static void GatePassed(INavigation navigation)
	{
		lock (Gate)
		{
			_gateNavigation = navigation;
			_gatePassedAt = DateTimeOffset.UtcNow;
		}
	}

	/// <summary>Called by <see cref="GrownUpMode.Enter"/>: shows the card when a gate was just passed and the schedule is due.</summary>
	public static void OnUnlocked()
	{
		INavigation? navigation;
		lock (Gate)
		{
			navigation = DateTimeOffset.UtcNow - _gatePassedAt <= GateWindow ? _gateNavigation : null;
			_gateNavigation = null;
		}

		if (navigation is null)
		{
			return;
		}

		MainThread.BeginInvokeOnMainThread(() => _ = ShowIfDueAsync(navigation));
	}

	private static async Task ShowIfDueAsync(INavigation navigation)
	{
		bool owned = false; // only the call that set _showing clears it: a skipped call must not free the card that is up
		try
		{
			if (_showing)
			{
				if (_current is { } stale)
				{
					await stale.RecoverAsync(); // a card that is on no stack any more ends its show now; the next unlock may show a new one
				}
			}

			if (_showing || !IsDue() || !UnlockQueueHost.TryTake(UnlockQueueStep.RateCard))
			{
				Log($"skipped {Schedule.Describe()}");
				return;
			}

			_showing = true;
			owned = true;
			await ShowAsync(navigation);
		}
		catch (Exception ex)
		{
			// no-fallback: logged only; a card that could not show is asked again at the next unlock
			Debug.WriteLine($"Dino Reader rate card failed: {ex}");
		}
		finally
		{
			if (owned)
			{
				_showing = false;
			}
		}
	}

	/// <summary>Slice 826 part C: the card's own wait and open count are met (its place in the unlock queue); says nothing about the grown-up state.</summary>
	public static bool IsScheduleDue()
	{
#if DEBUG
		if (_forced)
		{
			return true;
		}
#endif
		return Schedule.ShouldShow(DateTimeOffset.UtcNow);
	}

	private static bool IsDue()
	{
		if (IPlatformApplication.Current?.Services.GetService<GrownUpMode>() is not { IsGrownUp: true })
		{
			return false;
		}

#if DEBUG
		if (_forced)
		{
			return true;
		}
#endif
		return Schedule.ShouldShow(DateTimeOffset.UtcNow);
	}

	private static async Task ShowAsync(INavigation navigation)
	{
		var page = new RatePopupPage(StoreName());
		_current = page;
		Log("shown");
		GrownUpMode? mode = IPlatformApplication.Current?.Services.GetService<GrownUpMode>();
		void OnModeChanged(object? sender, PropertyChangedEventArgs e)
		{
			// Grown-up mode locked while the card is up (Home, the app leaving the foreground, hand-over): the card goes, so a child never reaches the store link.
			if (mode is { IsGrownUp: false })
			{
				MainThread.BeginInvokeOnMainThread(() => _ = page.DismissAsync());
			}
		}

		if (mode is not null)
		{
			mode.PropertyChanged += OnModeChanged;
		}

		try
		{
			await navigation.PushModalAsync(page, animated: false);
			await page.AfterPushAsync(); // a lock that came during the push removes the card now that it is on the stack
			RateChoice chosen = await page.Result;
			if (chosen == RateChoice.Rate && mode is not { IsGrownUp: true })
			{
				chosen = RateChoice.Dismissed; // locked between the tap and now: no store link for a child
			}

			Apply(chosen);
			// Only the store's own review sheet is inside the visit guard (Slice 774), never the card waiting for its tap: the guard ends when the sheet's call returns.
			await VisitGuard.WhileAsync("rate-reminder", async () =>
			{
				await OpenStoreAsync(page, chosen, () => mode is { IsGrownUp: true });
				return chosen;
			});
			// The lock is free now, but the show (and _showing) ends only once the old page is off every modal stack: no second card meanwhile (a stuck or covered card is removed by its own recovery).
			await page.OffStack;
		}
		finally
		{
			if (ReferenceEquals(_current, page))
			{
				_current = null;
			}

			if (mode is not null)
			{
				mode.PropertyChanged -= OnModeChanged;
			}
		}
	}

	private static async Task OpenStoreAsync(RatePopupPage page, RateChoice choice, Func<bool> stillAllowed)
	{
		try
		{
			if (choice == RateChoice.Rate)
			{
				_ = page.ShowBusyAsync(); // Windows only: a spinner on the card when the Store dialog takes over 500 ms; no-op elsewhere
				RateStoreWaitResult ended = await RateStoreWait.RunAsync(RateOpener.OpenAsync, stillAllowed, StoreWait, page.Gone);
				if (ended != RateStoreWaitResult.Finished)
				{
					Log($"store wait ended: {ended}"); // the card closes below; the abandoned dialog can no longer open the review page
				}
			}
		}
		finally
		{
			await page.FinishAsync(); // no-op when the card already closed itself
		}
	}

	private static void Apply(RateChoice choice)
	{
		Schedule.Apply(choice, DateTimeOffset.UtcNow);

#if DEBUG
		_forced = false; // one forced card per hook call
#endif
		Log($"choice {choice} {Schedule.Describe()}");
	}

	private static string StoreName() =>
#if ANDROID
		AppResources.RateReminder_StoreGooglePlay;
#elif IOS
		AppResources.RateReminder_StoreAppStore;
#else
		AppResources.RateReminder_StoreMicrosoft;
#endif

	/// <summary>Slice 827: the line under the "Rate Dino" row in Settings, "Opens Google Play" (the store of this device).</summary>
	public static string SettingsRowLine() => AppResources.Format(AppResources.RateReminder_SettingsLine, StoreName());

	/// <summary>
	/// Slice 827: the "Rate Dino" row in Settings. It stops the card for good at the tap (also when the store cannot open), then opens the same place as the card's button, inside the visit guard
	/// so leaving for the store does not count as leaving the lock. Settings is only reachable by a parent, and the opener asks the lock again right before any link opens.
	/// </summary>
	public static async Task OpenFromSettingsAsync(Sirous.Reading.Mobile.Shared.Waiting.WaitController wait)
	{
		UiUsage.Tap(UiControls.RateDino); // Slice 827: how many people go to rate from Settings
		Schedule.OnRate();
		Log($"settings row tapped {Schedule.Describe()}");
		GrownUpMode? mode = IPlatformApplication.Current?.Services.GetService<GrownUpMode>();
		try
		{
			await VisitGuard.WhileAsync("rate-settings", async () =>
			{
				// Windows: the Store dialog can take seconds; over 500 ms the shared wait overlay shows and its Cancel cancels the token (nothing opens late).
				RateStoreWaitResult ended = await wait.RunAsync(Sirous.Reading.Application.Reading.WaitStage.GettingFile, SettingsRowLine(), canCancel: true,
					token => RateStoreWait.RunAsync(RateOpener.OpenAsync, () => mode is { IsGrownUp: true }, StoreWait, token));
				Log($"settings store wait ended: {ended}");
				if (ended == RateStoreWaitResult.TimedOut)
				{
					DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.TapFailed);
				}

				return ended;
			});
		}
		catch (Exception ex)
		{
			Log($"settings store open failed {ex.GetType().Name}: {ex.Message}");
			DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.TapFailed);
		}
	}

#if DEBUG
	/// <summary>Debug hook: make the next unlock after a gate pass show the card whatever the schedule says (<paramref name="on"/>), or put the schedule back to nothing counted.</summary>
	public static void Force(bool on) => _forced = on;

	public static void ResetSchedule()
	{
		Schedule.Reset();
		_forced = false;
		Log($"reset {Schedule.Describe()}");
	}

	public static string Describe() => Schedule.Describe();
#endif

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[RateReminder] {line}"); // the device flows' expect-log markers (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader rate reminder {line}");
	}
}
