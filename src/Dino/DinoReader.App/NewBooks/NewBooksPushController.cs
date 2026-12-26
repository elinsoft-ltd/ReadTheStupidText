using DinoReader.Core;
using Sirous.Reading.Application;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

/// <summary>The saved values of the push part over the app's <c>Preferences</c> (Slice 470 P5, P6a, review 1 #4).</summary>
internal sealed class PreferencesNewBooksPushPrefs : INewBooksPushPrefs
{
	private const string ChoiceKey = "dino.newbooks.push.choice";
	private const string TopicKey = "dino.newbooks.push.topic";
	private const string CleanupKey = "dino.newbooks.push.cleanup";
	private const string InstallationSettledKey = "dino.newbooks.push.installationsettled";

	// Slice 692: the old play-time pop-up's mark (Slice 477). Read only; the Debug hook is the one writer.
	internal const string OldPlayAskedKey = "dino.readaloud.notification.asked";

	public bool OldPlayAsked
	{
		get => Preferences.Default.Get(OldPlayAskedKey, false);
		set
		{
			if (value)
			{
				Preferences.Default.Set(OldPlayAskedKey, true);
				return;
			}

			Preferences.Default.Remove(OldPlayAskedKey);
		}
	}

	public PushChoice Choice
	{
		get => (PushChoice)Preferences.Default.Get(ChoiceKey, (int)PushChoice.Unasked);
		set => Preferences.Default.Set(ChoiceKey, (int)value);
	}

	public string? Topic
	{
		get => Preferences.Default.Get(TopicKey, string.Empty) is { Length: > 0 } topic ? topic : null;
		set
		{
			if (value is null)
			{
				Preferences.Default.Remove(TopicKey);
				return;
			}

			Preferences.Default.Set(TopicKey, value);
		}
	}

	public bool CleanupPending
	{
		get => Preferences.Default.Get(CleanupKey, false);
		set => Preferences.Default.Set(CleanupKey, value);
	}

	public bool InstallationSettled
	{
		get => Preferences.Default.Get(InstallationSettledKey, false);
		set => Preferences.Default.Set(InstallationSettledKey, value);
	}
}

/// <summary>
/// Slice 470 P3-P6a: the one place that decides what the phone's push service is told. A yes (the ask page of Slice 629, or the Settings switch) asks the phone for permission and joins the topic
/// <c>dino-new-books-&lt;lang&gt;-&lt;offset&gt;</c>; every start turns the service on again (iOS registers at every launch), moves to the right topic when the app language or the phone's UTC offset changed, and retries a no's
/// clean-up; a no, or the switch turned off, leaves the topic and deletes the token, and a failed clean-up stays pending until it worked. The decisions are in <see cref="NewBooksPushSync"/> (tested).
/// Nothing here prompts unless a grown-up said yes in this very call.
/// </summary>
internal static class NewBooksPushController
{
	private static INewBooksPushPrefs _prefs = new PreferencesNewBooksPushPrefs();
	private static NewBooksPushSync? _sync;

	private static readonly object SyncLock = new();

	internal static INewBooksPushPrefs Prefs
	{
		get { lock (SyncLock) { return _prefs; } }
		set
		{
			lock (SyncLock)
			{
				_prefs = value;
				_sync = null;
			}
		}
	}

	// One instance for the app's life: its lock is what keeps a start-up subscribe, a yes and a no from interleaving (review 2 #2). Created once under a lock (review 3 #1): the start-up refresh runs on a pool thread, the yes and no on the UI thread.
	private static NewBooksPushSync Sync
	{
		get
		{
			lock (SyncLock)
			{
				return _sync ??= new(_prefs, new PlatformService(), text => Log(text));
			}
		}
	}

	/// <summary>False on a build with no Firebase config, on the Windows head, and on test installs (emulator or simulator, test robot, test harness, debug or desk build: the usage-count gate), so tests never join the live topic. TestFlight (NonStoreInstall) keeps push so it can be checked before release. The ask page, the onboarding step and the switch are then not shown at all. Debug builds only: the device flows' fake (<see cref="Testing.NewBooksPushFake"/>) counts as available.</summary>
	public static bool Available =>
		Testing.NewBooksPushFake.On
		|| ((Sirous.Reading.Mobile.Shared.Usage.UsageGate.Reason is Sirous.Reading.Application.Usage.UsageSkipReason.None or Sirous.Reading.Application.Usage.UsageSkipReason.NonStoreInstall)
			&& NewBooksPushPlatform.Available());

	/// <summary>Slice 629: whether the ask page is still to be shown (push works here and nothing has been answered).</summary>
	public static bool AskDue => NewBooksPushRules.OfferDue(Available, Prefs.Choice, Prefs.OldPlayAsked);

	private static Task<bool> PhoneAllowsAsync() =>
		Testing.NewBooksPushFake.On ? Task.FromResult(Testing.NewBooksPushFake.Allows) : NewBooksPushPlatform.PhoneAllowsAsync();

	private static Task<bool> RequestPermissionAsync() =>
		Testing.NewBooksPushFake.On ? Task.FromResult(Testing.NewBooksPushFake.Allows) : NewBooksPushPlatform.RequestPermissionAsync();

	/// <summary>The topic wanted right now: the app's language and this phone's UTC offset.</summary>
	public static string WantedTopic() => NewBooksPushRules.Topic(LanguageChoice.Current(), TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.UtcNow));

	/// <summary>Called at every app start: set-up that never prompts, then the service and topic follow the saved choice.</summary>
	public static async Task RefreshAtStartAsync()
	{
		NewBooksPushPlatform.Install();
		if (!Available)
		{
			Log("start unavailable");
			return;
		}

		await Sync.StartAsync(WantedTopic(), await PhoneAllowsAsync());
	}

	/// <summary>
	/// The ask page or the switch said yes: ask the phone, save the yes and return what the switch shows; a phone that says no keeps the yes (Slice 629 decision 11), so the topic is joined as soon as the phone allows it.
	/// Slice 709: only the phone's own pop-up is waited for. Turning the service on and joining the topic run behind the scenes; a join that fails is tried again at the next start.
	/// </summary>
	public static async Task<PushSwitchState> TurnOnAsync()
	{
		bool allowed = await RequestPermissionAsync();
		PushSwitchState state = NewBooksPushSwitch.TurnOn(allowed);
		Log($"turn-on allowed={allowed}");
		if (allowed)
		{
			string topic = WantedTopic();
			InBackground(() => Sync.TurnOnAsync(topic));
		}
		else
		{
			Sync.SaveBlockedYes();
		}

		return state;
	}

	/// <summary>"Not now" on the ask page, or the switch turned off: the choice is saved when this returns and final; after a yes, behind the scenes the topic is left and the token deleted, and a failed clean-up is retried at every start. With no yes before it, nothing is called (Slice 744).</summary>
	public static void TurnOff()
	{
		if (!Available)
		{
			Prefs.Choice = PushChoice.No;
			return;
		}

		InBackground(() => Sync.TurnOffAsync());
	}

	// The work runs on this thread up to its first await, and NewBooksPushSync saves the answer before that: it is saved when this returns.
	private static void InBackground(Func<Task> work) =>
		_ = BackgroundWork.Run(Sirous.Reading.Application.Usage.FallbackArea.Store, work, Sirous.Reading.Application.Usage.FallbackReason.StoreFailed);

	/// <summary>What the Settings switch shows now (read from the saved choice and the phone's own setting).</summary>
	public static async Task<PushSwitchState> ReadSwitchAsync()
	{
		bool allows = Available && await PhoneAllowsAsync();
		PushSwitchState state = NewBooksPushSwitch.Read(Prefs.Choice, allows); // Slice 709: the choice is read last, so an answer saved while the phone was asked is the one shown
		if (state == PushSwitchState.On && (Prefs.Topic is null || Prefs.CleanupPending))
		{
			Log("switch read joins the topic"); // a yes saved while the phone blocked it: allowed now
			InBackground(() => Sync.StartAsync(WantedTopic(), true));
		}

		return state;
	}

	private sealed class PlatformService : INewBooksPushService
	{
		public Task EnableAsync() => Testing.NewBooksPushFake.On ? Task.CompletedTask : NewBooksPushPlatform.EnableAsync();

		public void Disable()
		{
			if (!Testing.NewBooksPushFake.On)
			{
				NewBooksPushPlatform.Disable();
			}
		}

		public Task SubscribeAsync(string topic) => Testing.NewBooksPushFake.On ? Testing.NewBooksPushFake.SubscribeAsync() : NewBooksPushPlatform.SubscribeAsync(topic);

		public Task UnsubscribeAsync(string topic) => Testing.NewBooksPushFake.On ? Task.CompletedTask : NewBooksPushPlatform.UnsubscribeAsync(topic);

		public Task DeleteTokenAsync() => Testing.NewBooksPushFake.On ? Task.CompletedTask : NewBooksPushPlatform.DeleteTokenAsync();

		public Task DeleteLeftoverInstallationAsync() => Testing.NewBooksPushFake.On ? Task.CompletedTask : NewBooksPushPlatform.DeleteLeftoverInstallationAsync();
	}

	// Debug-only log marker (the device check reads which path ran); a release build compiles the call away.
	[System.Diagnostics.Conditional("DEBUG")]
	internal static void Log(string text)
	{
#if DEBUG
		TestHookLog.Write($"[NewBooksPush] {text}");
#endif
	}
}
