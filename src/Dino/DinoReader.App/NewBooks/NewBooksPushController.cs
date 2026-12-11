using DinoReader.Core;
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
}

/// <summary>
/// Slice 470 P3-P6a: the one place that decides what the phone's push service is told. A yes (the Store's one-time offer, or the Settings switch) asks the phone for permission and joins the topic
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

	/// <summary>False on a build with no Firebase config, on the Windows head, and on test installs (emulator or simulator, test robot, test harness, debug or desk build: the usage-count gate), so tests never join the live topic. TestFlight (NonStoreInstall) keeps push so it can be checked before release. The offer and the switch are then not shown at all.</summary>
	public static bool Available =>
		(Sirous.Reading.Mobile.Shared.Usage.UsageGate.Reason is Sirous.Reading.Application.Usage.UsageSkipReason.None or Sirous.Reading.Application.Usage.UsageSkipReason.NonStoreInstall)
		&& NewBooksPushPlatform.Available();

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

		await Sync.StartAsync(WantedTopic(), await NewBooksPushPlatform.PhoneAllowsAsync());
	}

	/// <summary>The Store's offer or the switch said yes: ask the phone, then join. Returns what the switch shows afterwards; a phone that says no leaves the choice "no".</summary>
	public static async Task<PushSwitchState> TurnOnAsync()
	{
		bool allowed = await NewBooksPushPlatform.RequestPermissionAsync();
		PushSwitchState state = NewBooksPushSwitch.TurnOn(allowed);
		Log($"turn-on allowed={allowed}");
		if (allowed)
		{
			await Sync.TurnOnAsync(WantedTopic());
		}
		else
		{
			await TurnOffAsync(); // review 2 #1: an earlier yes may have left a token and a topic; the phone's no still deletes and leaves them (a failure stays pending)
		}

		return state;
	}

	/// <summary>"No" in the offer, or the switch turned off: the choice is final; the topic is left and the token deleted, and a failed clean-up is retried at every start.</summary>
	public static async Task TurnOffAsync()
	{
		if (!Available)
		{
			Prefs.Choice = PushChoice.No;
			return;
		}

		await Sync.TurnOffAsync();
	}

	/// <summary>What the Settings switch shows now (read from the saved choice and the phone's own setting).</summary>
	public static async Task<PushSwitchState> ReadSwitchAsync() =>
		NewBooksPushSwitch.Read(Prefs.Choice, Available && await NewBooksPushPlatform.PhoneAllowsAsync());

	private sealed class PlatformService : INewBooksPushService
	{
		public Task EnableAsync() => NewBooksPushPlatform.EnableAsync();

		public void Disable() => NewBooksPushPlatform.Disable();

		public Task SubscribeAsync(string topic) => NewBooksPushPlatform.SubscribeAsync(topic);

		public Task UnsubscribeAsync(string topic) => NewBooksPushPlatform.UnsubscribeAsync(topic);

		public Task DeleteTokenAsync() => NewBooksPushPlatform.DeleteTokenAsync();
	}

	// Debug-only log marker (the device check reads which path ran); a release build compiles the call away.
	[System.Diagnostics.Conditional("DEBUG")]
	private static void Log(string text)
	{
#if DEBUG
		TestHookLog.Write($"[NewBooksPush] {text}");
#endif
	}
}
