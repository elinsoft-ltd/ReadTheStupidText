using DinoReader.Core;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using FallbackTally = Sirous.Reading.Application.Usage.FallbackTally;
using FallbackTotal = Sirous.Reading.Application.Usage.FallbackTotal;
using StoreCallFacts = Sirous.Reading.Application.Usage.StoreCallFacts;
using StoreCallNetwork = Sirous.Reading.Application.Usage.StoreCallNetwork;
using StoreFallbackRow = Sirous.Reading.Application.Usage.StoreFallbackRow;
using StoreFallbackTally = Sirous.Reading.Application.Usage.StoreFallbackTally;
using UsageBuckets = Sirous.Reading.Application.Usage.UsageBuckets;
using UsageWaitStage = Sirous.Reading.Application.Usage.UsageWaitStage;
using Sirous.Reading.Mobile.Shared.Waiting;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader;

/// <summary>
/// Dino's anonymous usage counts (Slice 133, Decisions 140-142). A count is a name plus context (<see cref="UsageEvent"/>): no id of the
/// install or the device, no typed text, no own-book title. Counts are queued in preferences and sent in batches of at most
/// <see cref="UsageBatch.MaxEvents"/> to <c>POST /api/events</c> when a reading session ends or the app next starts. Nothing is queued
/// or sent when the grown-up's switch is off, when the remote config has telemetry off (<see cref="AppConfigClient"/>), or when this launch
/// was not picked by the config's <c>sampleRate</c>; the Worker drops everything again when telemetry is off. The queue, batch and send
/// logic is the shared <see cref="UsageQueueSender{TEvent}"/> (Slice 137, also used by Read The Stupid Text); this class adds Dino's counts.
/// </summary>
public sealed class UsageCounter
{
	/// <summary>The grown-up's switch (settings, behind the gate). On by default (Decision 141).</summary>
	public const string EnabledKey = "dino.usage.enabled";

	private const string QueueKey = "dino.usage.queue";
	private const string LogName = "Dino Reader";

	private readonly UsageQueueSender<UsageEvent> _sender;
	private readonly FallbackTally _fallbacks = new(); // Slice 273: in memory, so a new launch starts at zero
	private readonly StoreFallbackTally _storeFallbacks = new(); // Slice 754 E1: the store's fallbacks on their own, with who was asked, for what and the latest store code (Slice 565)
	private readonly HeldCounts _held; // Slice 754 E3: the shop's and a purchase's counts from before the first settings arrive
	private readonly PaymentsBlockedOnce _paymentsBlocked; // Slice 754 E3: once per run
	private readonly Dictionary<(string Book, string Language), (Story Story, string? Language)> _fallbackStories = []; // the book and language behind each tally entry, for the flush's repeat rows
	private readonly UsageSession _session = new(); // Slice 250: one per process start, in memory only; a cold start is a new session
	private readonly UsageLaunch _launch = new(new PreferencesLaunchStore(), DateOnly.FromDateTime(DateTime.UtcNow), () => Environment.TickCount64); // Slice 351: counts this launch; buckets only, the stored day and count are never sent
	private readonly InstallCampaignRun _installCampaign = new(new PreferencesInstallCampaignStore(), PlatformInstallSource(), LogInstallCampaign); // Slice 756: which campaign this install came from
	private const int ListenTimerSlackMilliseconds = 50;
	private readonly object _listen = new(); // Slice 288: guards the tally, the story it is for and its timer
	private readonly ListenTally _tally = new(() => Environment.TickCount64);
	private readonly System.Threading.Timer _listenTimer; // fires when the current reading's played time reaches 30 s
	private (Story Story, string? Language)? _listenStory;

	// Slice 288: a book_listened decided under _listen, queued after the lock is released (so no lock is held across the send queue).
	private readonly record struct PendingListen(Story Story, string? Language);

	/// <summary>The id of this launch's session (Slice 250), for crash and problem reports; kept in memory, and on disk only inside counts still waiting in the send queue.</summary>
	public string SessionId => _session.Id;

	private readonly ConfigFallbackHold _configHold; // Slice 273 part C: the default config has telemetry off, so config and first-launch ui_language fallbacks wait for the first real one

	private readonly AppConfigClient _config;

	/// <summary>Slice 643: false while no real config is held, when the default has telemetry off and a count recorded now is dropped, so a one-time note must not be used up.</summary>
	public bool ConfigKnown => _config.HasCopy;

	private static readonly TimeSpan VersionsLimit = TimeSpan.FromSeconds(2); // Slice 622: the longest a send waits for a fallback row whose versions are still being read

	private readonly PremadeFallbackVersions _versions; // Slice 622: every premade_audio fallback row gets its text and pack version here

	public UsageCounter(AppConfigClient config, IServiceProvider services)
	{
		_config = config;
		_versions = new PremadeFallbackVersions(StarterStories.RecordedVersion, (id, language) => services.GetRequiredService<AudioPackStore>().InstalledVersion(id, language), AudioPackLog.Write); // the store asks for this counter when it is built, so it is asked for at the first lookup only
		_listenTimer = new System.Threading.Timer(_ => OnListenTimer(), null, Timeout.Infinite, Timeout.Infinite);
		_configHold = new ConfigFallbackHold(() => config.HasCopy, (area, reason, language) => RecordGeneralFallback(area, reason, language));
		config.Fetched += (_, _) => _configHold.Release(); // every successful fetch, not only a changed config
		_sender = new UsageQueueSender<UsageEvent>(new UsageQueueOptions<UsageEvent>(
			StoreClient.BaseAddress, EnabledKey, QueueKey, LogName, UsageBatch.FlushAt, // Slice 352: batches of 40 (never past the Worker's 50), and a full batch is sent at once
			() => (config.Current.Telemetry.Enabled, config.Current.Telemetry.SampleRate),
			() => config.HasCopy,
			events => TesterFlag.BatchJson(events, DeviceProbe.Current), UsageBatch.ParseQueue, UsageBatch.QueueToJson,
			SendsBeta: true, // Slice 251: TestFlight batches go out posted to the Worker's separate beta route (dino_usage_beta)
			Roll: _session.Roll, // Slice 250: sampling is decided once per session
			IsNoise: IsUiRow, // Slice 352: a full queue drops taps, screens and setting changes before any other row
			ClientLabel: StoreClient.Label)); // Slice 786 F: test or release, read lazily at the first post
		_held = new HeldCounts(() => config.HasCopy);
		_paymentsBlocked = new PaymentsBlockedOnce(platform => RecordGeneral(UsageEventName.PaymentsBlocked, UsageEvent.NoLanguage, platform));
		config.Fetched += (_, _) => ReleaseHeld(); // after _sender exists: the held counts go to its queue
		if (_launch.StoreFailed)
		{
			RecordGeneralFallback(Sirous.Reading.Application.Usage.FallbackArea.Config, Sirous.Reading.Application.Usage.FallbackReason.PreferenceUnsaved); // Slice 351: the launch history could not be read or saved; the counts carry "none" buckets
		}

		WaitController.Finished -= RecordWait; // guarded: a second counter must not stay subscribed twice
		WaitController.Finished += RecordWait;
		config.Fetched += (_, _) => StartInstallCampaign(); // Slice 756: a first launch has no config yet, so its install_source is only taken once one arrives
		StartInstallCampaign();
	}

	// Slice 756: off the caller's thread, so asking the store never delays start-up. Nothing is read or sent while the grown-up's switch is off.
	private void StartInstallCampaign() => BackgroundWork.Run(FallbackArea.Config, () => Task.Run(() => _installCampaign.RunAsync(InstallCampaignRun.MayRead(Enabled, _config.HasCopy, _config.Current.Telemetry, _session.Roll), SendInstallSource)));

	// Slice 756: true when the one install_source of this install is settled: it was queued, or counts are on and this launch was not picked by the sample rate.
	private bool SendInstallSource(string campaign) =>
		RecordGeneral(UsageEventName.InstallSource, UsageEvent.NoLanguage, campaign) || InstallCampaignRun.NotPicked(Enabled && _config.HasCopy, _config.Current.Telemetry, _session.Roll);

	// Slice 756: Android asks Google Play, iPhone asks Apple (AdServices, through our own server); Windows has no source, so its counts carry no installCampaign.
	private static IInstallSource? PlatformInstallSource()
	{
#if ANDROID
		return new InstallReferrerSource();
#elif IOS
		return new AppleAdsSource();
#else
		return null;
#endif
	}

	private static void LogInstallCampaign(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] {what}"); // a Debug-only line per branch (read, failed, unavailable), so a device check reads which one ran; never the store's text
#endif
	}

	/// <summary>Slice 623: true once a store test check said this install made a test buy; every batch then carries the tester flag and the Worker writes it to the beta dataset, queued counts included.</summary>
	public static TesterInstallFlag TesterFlag { get; } = new(() => Preferences.Default.Get(TesterInstall.PreferenceKey, false), () => Preferences.Default.Set(TesterInstall.PreferenceKey, true));

	private static bool IsUiRow(UsageEvent row) => row.Name is UsageEventName.Tap or UsageEventName.Screen or UsageEventName.SettingChanged;

	// Slice 148: every wait overlay that showed, and every Cancel on one, with its stage and a coarse duration. About no book.
	private void RecordWait(WaitFinish finish)
	{
		string detail = UsageDetail.Wait(UsageWaitStage.Of(finish.Stage), UsageBuckets.Duration(finish.Shown));
		RecordGeneral(UsageEventName.WaitShown, UsageEvent.NoLanguage, detail);
		if (finish.Cancelled)
		{
			RecordGeneral(UsageEventName.WaitCancelled, UsageEvent.NoLanguage, detail);
		}
	}

	/// <summary>Whether counts may be sent at all; turning it off also forgets what was waiting.</summary>
	public bool Enabled
	{
		get => _sender.Enabled;
		set
		{
			_sender.Enabled = value;
			if (!value)
			{
				_held.Clear();
			}
		}
	}

	// Slice 754 E3: every count about no book or a store book goes through here. One of the shop's made before the first settings waits in memory and counts as queued; the check after it covers settings that arrived in between.
	private bool Queue(string name, string detail, Func<double, DateTimeOffset, UsageEvent?> make)
	{
		if (!Enabled || !_held.TryHold(name, detail, () => make(HeldSampleRate, DateTimeOffset.UtcNow)))
		{
			return _sender.Enqueue(make);
		}

		if (ConfigKnown)
		{
			ReleaseHeld();
		}

		return true;
	}

	private const double HeldSampleRate = 1; // replaced by the settings' own rate when the count is released

	private void ReleaseHeld()
	{
		try
		{
			IReadOnlyList<UsageEvent> held = _held.Take();
			_sender.EnqueueMany((sampleRate, _) => [.. held.Select(count => count with { SampleRate = sampleRate })]); // the settings' switch and rate decide here; counts they do not want are dropped
		}
		catch (Exception)
		{
			// no-fallback: counting is best effort and never changes what the app does
		}
	}

	/// <summary>Slice 754 E3: queues one of the shop's own counts (<see cref="UsageEventName.StoreList"/>, <see cref="UsageEventName.StoreOffer"/>), about no book; the caller sends each once per visit (<see cref="ShopVisitCounts"/>).</summary>
	public void RecordShop(string name, string detail) => RecordGeneral(name, UsageEvent.NoLanguage, detail);

	/// <summary>Slice 754 E3: the text "this phone can't take payments" or "purchases are turned off" is on screen; counted once per run.</summary>
	public void RecordPaymentsBlocked() => _paymentsBlocked.Shown(AppConfigClient.ThisPlatform);

	/// <summary>
	/// Queues the count <paramref name="name"/> (a <see cref="UsageEventName"/>) about <paramref name="story"/>, unless counting is off for this launch.
	/// <paramref name="language"/> is the language it was read in (Slice 173); null counts the book's own language.
	/// </summary>
	public void Record(string name, Story story, string detail = "", string? language = null, int? count = null, int? deviceCount = null)
	{
		(PendingListen? listen, int? seconds) = TallyPlayback(name, story, detail, language);
		if (listen is { } reached)
		{
			RecordListen(reached); // before the pause or stop row it belongs ahead of, on this same thread
		}

		RecordLogged(name, story, detail, language, count, deviceCount, seconds);
	}

	// The one path every count takes to the queue.
	private void RecordLogged(string name, Story story, string detail, string? language, int? count, int? deviceCount, int? seconds)
	{
#if DEBUG
		// Slice 250: a Debug-only line per count asked for (before the sampling and switch checks), so a device flow can read the order of a session's counts and its one session id.
		// Slice 273: with the counts a read_voice or fallback carries. Slice 288: with the played seconds a read_paused or read_stopped carries (book_listened carries none).
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] {name}{(detail.Length == 0 ? "" : $" {detail}")} session={_session.Id}{(count is null ? "" : $" count={count}")}{(deviceCount is null ? "" : $" device={deviceCount}")}{(seconds is null ? "" : $" seconds={seconds}")}");
#endif
		RecordCore(name, story, detail, language, count, deviceCount, seconds);
	}

	private void RecordListen(PendingListen listen)
	{
		_launch.CountListen(); // Slice 500: the listen number counts every listen, sampled or not, so the row stamped next carries its own range
		if (_launch.StoreFailed)
		{
			RecordGeneralFallback(Sirous.Reading.Application.Usage.FallbackArea.Config, Sirous.Reading.Application.Usage.FallbackReason.PreferenceUnsaved); // the listen count could not be saved; reported once per session by the fallback tally
		}

		RecordListenRow(listen);
	}

	private void RecordListenRow(PendingListen listen) =>
		RecordLogged(UsageEventName.BookListened, listen.Story, string.Empty, listen.Language, null, null, null);

	/// <summary>
	/// Slice 288: the reading session says whether audio is really being heard (a clip or recording playing, or a silent piece shown): false while a piece loads, a menu holds the read, a person
	/// paused, or a silent piece is covered. This is the only thing that runs or stops the listen tally; the playback counts only read it. Safe to call from any thread.
	/// </summary>
	public void SetAudible(bool audible)
	{
		PendingListen? listen;
		lock (_listen)
		{
			_tally.SetAudible(audible); // the tally remembers it, so the next reading starts in step; a usage verb never sets it
			if (audible)
			{
				ScheduleListen();
				return;
			}

			_listenTimer.Change(Timeout.Infinite, Timeout.Infinite);
			listen = TakeListenIfReached(); // a listen that crossed 30 s just before the pause still counts, once
		}

		if (listen is { } reached)
		{
			RecordListen(reached);
		}
	}

	/// <summary>
	/// Slice 288: the page was left. A reading still open here (its read_stopped never came, e.g. after a language switch with no restart) gets its read_stopped (left_book) carrying the seconds heard,
	/// preceded by its listen if due; then audio is reported as not heard. Does nothing when no reading is open. Safe to call from any thread.
	/// </summary>
	public void EndReading()
	{
		PendingListen? listen = null;
		int? seconds = null;
		(Story Story, string? Language)? book;
		lock (_listen)
		{
			book = _listenStory;
			if (_tally.Active)
			{
				(listen, seconds) = ReportHeardSeconds(ended: true);
			}
		}

		if (listen is { } reached)
		{
			RecordListen(reached);
		}

		if (book is { } open && seconds is not null)
		{
			RecordLogged(UsageEventName.ReadStopped, open.Story, ReadPlaybackNames.LeftBook, open.Language, null, null, seconds);
		}

		SetAudible(false);
	}

	// Slice 288: a start opens a reading's tally (it never resets one for the same story; a different story's start ends the old one first); a pause or stop gives back the whole seconds heard since the last of them, 0 when none (the row always carries them).
	// Any listen that just reached 30 s is decided here too, and queued by the caller after the lock is released, ahead of the row.
	private (PendingListen? Listen, int? Seconds) TallyPlayback(string name, Story story, string detail, string? language)
	{
		lock (_listen)
		{
			switch (name)
			{
				case UsageEventName.ReadStarted:
					StartListening(story, language);
					return (null, null);
				case UsageEventName.ReadPaused:
					return ReportHeardSeconds(ended: false);
				case UsageEventName.ReadStopped:
					return ReportHeardSeconds(ended: detail != ReadPlaybackNames.LanguageChanged); // a language switch keeps the sitting: its start follows for the same story
				default:
					return (null, null);
			}
		}
	}

	private void StartListening(Story story, string? language)
	{
		// A different story than the open one ended that reading first (its unsent seconds are dropped). A second start of the open story (a language switch) keeps the tally and takes the current language.
		_tally.Start(story.Id);
		_listenStory = (story, language);

		ScheduleListen();
	}

	// A pause or stop: the listen that just reached 30 s comes first (the caller queues it before this row), then the seconds are read. A stop closes the reading; whether audio is heard is the session's word alone.
	private (PendingListen? Listen, int? Seconds) ReportHeardSeconds(bool ended)
	{
		PendingListen? listen = TakeListenIfReached();
		int seconds = _tally.TakeSeconds() ?? 0;
		if (ended)
		{
			_tally.Stop();
			_listenTimer.Change(Timeout.Infinite, Timeout.Infinite);
		}

		return (listen, seconds);
	}

	// Arms the timer for the moment played time reaches 30 s, or leaves it off when the reading is not playing or already counted.
	private void ScheduleListen()
	{
		long? left = _tally.MillisecondsUntilListen();
		_listenTimer.Change(left is { } due ? due + ListenTimerSlackMilliseconds : Timeout.Infinite, Timeout.Infinite);
	}

	// The timer fired: if the reading really has 30 s of played time, the one book_listened is queued for it (an app killed later still counts the listen).
	private void OnListenTimer()
	{
		PendingListen? listen;
		lock (_listen)
		{
			listen = TakeListenIfReached();
			if (listen is null)
			{
				ScheduleListen(); // woke a hair early: wait out the rest
			}
		}

		if (listen is { } reached)
		{
			RecordListen(reached);
		}
	}

	// Called with _listen held: decides whether the one book_listened is due (it carries no seconds: they are on the pause and stop rows only). The caller queues it after the lock is released.
	private PendingListen? TakeListenIfReached()
	{
		if (!_tally.TryMarkListened() || _listenStory is not { } book)
		{
			return null;
		}

		return new PendingListen(book.Story, book.Language);
	}

	/// <summary>
	/// Slice 273: counts that a feature fell back (<paramref name="area"/> and <paramref name="reason"/> are <see cref="FallbackArea"/> and <see cref="FallbackReason"/> values) while reading <paramref name="story"/> in <paramref name="language"/>.
	/// The first of each (area, reason, book, language) in this session is queued at once with count 1; if it happened again, <see cref="FlushAsync"/> queues one more row with the session total (<see cref="FallbackTally"/>).
	/// </summary>
	public void RecordFallback(Story story, string area, string reason, string? language = null, Action? counted = null, int? missedPosition = null)
	{
		string? detail = FallbackUsage.Detail(area, reason);
		if (detail is null)
		{
			return;
		}

		string readIn = NormalisedLanguage(language ?? story.Language);
		lock (_fallbackStories)
		{
			_fallbackStories[(story.Id, readIn)] = (story, language);
		}

		int times = _fallbacks.Note(area, reason, story.Id, readIn);
		counted?.Invoke(); // Slice 351 review: the caller learns the tally has it, so a later failure here is not reported to the sink a second time
		bool first = FallbackTally.IsFirst(times);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] fallback {detail} times={times} {(first ? "queued" : "counted, sent with the session flush")} book={story.Id} lang={readIn}");
#endif
		if (first && area == FallbackArea.PremadeAudio)
		{
			_versions.Then(story.SourceId, readIn, installed => // Slice 622: the versions ride on the first row only; Slice 572: so does the first missed position
				RecordCore(UsageEventName.Fallback, story, detail, language, times, textVersion: installed.Text, packVersion: installed.Pack, missedPosition: missedPosition));
		}
		else if (first)
		{
			RecordCore(UsageEventName.Fallback, story, detail, language, times);
		}
	}

	/// <summary>
	/// Slice 273 part B: counts a fallback that is about no book (a speech or translation fallback with no story at hand), in <paramref name="language"/> when known. Same once-per-session rule as
	/// <see cref="RecordFallback"/>, with the book left empty in the tally.
	/// </summary>
	public void RecordGeneralFallback(string area, string reason, string? language = null, int? storeCode = null)
	{
		string? detail = FallbackUsage.Detail(area, reason);
		if (detail is null || _configHold.TryHold(area, reason, language))
		{
			return; // Slice 273 part C: a config or first-launch ui_language fallback waits for a real config; the hold sends it back through here
		}

		string readIn = NormalisedLanguage(language);
		if (area == FallbackArea.Store)
		{
			NoteStoreFallback(reason, string.Empty, readIn, null, storeCode);
			return;
		}

		int times = _fallbacks.Note(area, reason, string.Empty, readIn);
		bool first = FallbackTally.IsFirst(times);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] fallback {detail} times={times} {(first ? "queued" : "counted, sent with the session flush")}");
#endif
		if (first)
		{
			RecordGeneral(UsageEventName.Fallback, readIn.Length == 0 ? UsageEvent.NoLanguage : readIn, detail, times);
		}
	}

	/// <summary>
	/// Slice 754 E1: counts a store fallback with the facts of the call that failed. Same once-per-session rule as <see cref="RecordGeneralFallback"/>, once per who was asked and for what (<see cref="StoreFallbackTally"/>).
	/// <paramref name="part"/> is what the detail ends with: the price groups of <c>prices_missing</c>, the book of <c>buy_ask_failed</c>.
	/// </summary>
	public void RecordStoreFallback(string reason, StoreCallFacts facts, int? storeCode = null, string? part = null) => NoteStoreFallback(reason, PartOf(reason, part) ?? string.Empty, string.Empty, facts, storeCode);

	// A store failure with no facts of its own still says who is asked for that reason (OfReason). Its network is read here: such a failure is reported from where it happened. One with facts brings the network of its failed call.
	private void NoteStoreFallback(string reason, string part, string readIn, StoreCallFacts? facts, int? storeCode)
	{
		if (StoreDetail(reason, part) is not { } detail)
		{
			return;
		}

		StoreCallFacts known = facts ?? StoreCallFacts.OfReason(reason, PlatformName);
		StoreFallbackRow row = _storeFallbacks.Note(reason, part, readIn, known with { Network = known.Network ?? NetworkKind() }, storeCode);
		bool first = FallbackTally.IsFirst(row.Count);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] fallback {detail} times={row.Count} {(first ? "queued" : "counted, sent with the session flush")}{(row.StoreCode is null ? "" : $" store_code={row.StoreCode}")} source={known.Source} site={known.Site}");
#endif
		if (first)
		{
			QueueStoreFallback(row, detail);
		}
	}

	private void QueueStoreFallback(StoreFallbackRow row, string detail) =>
		Queue(UsageEventName.Fallback, detail, (sampleRate, now) => Stamp(UsageEvent.ForNoBook(
			UsageEventName.Fallback, row.Language.Length == 0 ? UsageEvent.NoLanguage : row.Language, detail, sampleRate, AppConfigClient.InstalledVersion, AppConfigClient.ThisPlatform, now).WithCall(row.Facts) with { Count = row.Count, DeviceCount = row.StoreCode }));

	private static readonly string PlatformName = AppConfigClient.ThisPlatform.ToString().ToLowerInvariant();

	private static string? StoreDetail(string reason, string part)
	{
		string? named = part.Length == 0 ? null : part;
		return PriceReport.NamesPart(reason) ? PriceReport.FallbackDetail(FallbackArea.Store, reason, named) : FallbackUsage.Detail(FallbackArea.Store, reason, named);
	}

	/// <summary>Slice 754 E1: the kind of network the phone is on now (<see cref="StoreCallNetwork"/>), read where a store call failed. Cheap, and never throws.</summary>
	public static string NetworkKind()
	{
		try
		{
			HashSet<ConnectionProfile> profiles = [.. Connectivity.Current.ConnectionProfiles];
			bool internet = Connectivity.Current.NetworkAccess is not (NetworkAccess.None or NetworkAccess.Local); // unknown is not "no network"
			return StoreCallNetwork.Of(internet, profiles.Contains(ConnectionProfile.WiFi), profiles.Contains(ConnectionProfile.Cellular), profiles.Contains(ConnectionProfile.Ethernet));
		}
		catch (Exception)
		{
			// no-fallback: a phone that does not say which network it is on counts as "other"
			return StoreCallNetwork.Other;
		}
	}

	/// <summary>
	/// Slice 425: counts a fallback about a store book without a <see cref="Story"/> at hand (an unreadable stored book, a backup entry that could not be applied): the detail ends with the catalogue id
	/// (<see cref="FallbackUsage.Detail(string, string, string?)"/>), the count is about no book, and the tally key holds the book so two books are two kinds. Same once-per-session rule as <see cref="RecordGeneralFallback"/>.
	/// </summary>
	public void RecordBookFallback(string area, string reason, string book, string? language = null)
	{
		string? storeBook = PartOf(reason, book);
		string readIn = NormalisedLanguage(language);
		if (area == FallbackArea.Store)
		{
			NoteStoreFallback(reason, storeBook ?? string.Empty, readIn, null, null);
			return;
		}

		if (FallbackUsage.Detail(area, reason, storeBook) is not { } detail)
		{
			return;
		}

		int times = _fallbacks.Note(area, reason, storeBook ?? string.Empty, readIn);
		bool first = FallbackTally.IsFirst(times);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] fallback {detail} times={times} {(first ? "queued" : "counted, sent with the session flush")}");
#endif
		if (first)
		{
			RecordGeneral(UsageEventName.Fallback, readIn.Length == 0 ? UsageEvent.NoLanguage : readIn, detail, times);
		}
	}

	// Slice 647: the price groups without a price are the part of store:prices_missing (not a book id). Of a book only a store book's id is ever sent; an imported own package's id is not one.
	private static string? PartOf(string reason, string? part)
	{
		if (string.IsNullOrEmpty(part))
		{
			return null;
		}

		return reason == FallbackReason.PricesMissing ? (PriceReport.IsGroupsPart(part) ? part : null) : FallbackUsage.CatalogueBookOf(part, StarterStories.IsCatalogueId);
	}

	// The tally key and the event use one language code ("en-US" and "en" are one kind): the primary subtag, else the text as given.
	private static string NormalisedLanguage(string? language) =>
		Sirous.Reading.Application.Usage.UsageEvents.Language(language) ?? language ?? string.Empty;

	/// <summary>Slice 647 part D: queues the price read's own count (<see cref="UsageEventName.PricesShown"/> or <see cref="UsageEventName.PricesRecovered"/>), about no book, with its closed detail; the caller sends each once per session.</summary>
	public bool RecordPriceEvent(string name, string detail) => RecordGeneral(name, UsageEvent.NoLanguage, detail);

	// Slice 273: a fallback that happened again gets one more row with the session total, queued just before the flush.
	private void QueueFallbackRepeats()
	{
		foreach (StoreFallbackRow row in _storeFallbacks.TakeRepeats()) // Slice 754 E1: with the latest time's facts and code, and the same part as its first row (Slice 647)
		{
			if (StoreDetail(row.Reason, row.Part) is { } detail)
			{
				QueueStoreFallback(row, detail);
			}
		}

		foreach (FallbackTotal total in _fallbacks.TakeRepeats())
		{
			if (total.Book.Length == 0 || FallbackUsage.NamesStoreBook(total.Reason)) // Slice 425: a store-book reason names its book in the detail, so its repeat row is a count about no book too
			{
				if (FallbackUsage.Detail(total.Area, total.Reason, total.Book) is { } general)
				{
					RecordGeneral(UsageEventName.Fallback, total.Language.Length == 0 ? UsageEvent.NoLanguage : total.Language, general, total.Count);
				}

				continue;
			}

			(Story story, string? language) known;
			lock (_fallbackStories)
			{
				if (!_fallbackStories.TryGetValue((total.Book, total.Language), out known))
				{
					continue;
				}
			}

			if (FallbackUsage.Detail(total.Area, total.Reason) is { } ofStory)
			{
				Record(UsageEventName.Fallback, known.story, ofStory, known.language, total.Count);
			}
		}
	}

	private void RecordCore(string name, Story story, string detail, string? language, int? count = null, int? deviceCount = null, int? seconds = null, int? textVersion = null, int? packVersion = null, int? missedPosition = null) =>
		_sender.Enqueue((sampleRate, now) =>
		{
			bool fromCatalogue = UsageEvent.ShelfId(story.SourceId) is { } id && StarterStories.IsCatalogueId(id);
			return Stamp(UsageEvent.For(name, story, fromCatalogue, sampleRate, AppConfigClient.InstalledVersion, AppConfigClient.ThisPlatform, now, detail, language) with { Count = count, DeviceCount = deviceCount, Seconds = seconds, TextVersion = textVersion, PackVersion = packVersion, MissedPosition = missedPosition });
		});

	// Slice 351: the screen language, or "none" when the preference cannot be read; that failure is reported (the tally lets only the first one queue a row, so the report cannot loop back through Stamp).
	private readonly ReentryGuard _uiLangReport = new();

	private string UiLanguageOrNone()
	{
		try
		{
			return LanguageChoice.Current();
		}
		catch (Exception)
		{
			using IDisposable? scope = _uiLangReport.TryEnter(); // a report that stamps a count and fails here again is skipped, never nested (Slice 351 review)
			if (scope is not null)
			{
				RecordGeneralFallback(Sirous.Reading.Application.Usage.FallbackArea.Config, Sirous.Reading.Application.Usage.FallbackReason.PreferenceUnsaved);
			}

			return UsageSource.None;
		}
	}

	// Slice 250: every count carries its session id and its place in the session, so it keeps them while it waits in the queue for a later launch.
	private UsageEvent Stamp(UsageEvent count)
	{
		// Slice 351: and who and when, as closed values: the screen language, install-age and launch-count buckets (from a first-launch day kept on the device, never sent) and the seconds since this launch started.
		UsageEvent stamped = count with
		{
			Session = _session.Id,
			Seq = _session.NextSeq(),
			UiLang = UiLanguageOrNone(),
			InstallAge = _launch.InstallAge,
			LaunchNo = _launch.LaunchNo,
			SinceLaunch = _launch.SinceLaunch(),
			Screen = UiScreen.Current, // Slice 352: where in the app this happened (blob20)
			ListenNo = _launch.ListenNo, // Slice 500: the range of this phone's listen number, never the number (double7)
			PlanState = SubscriptionStore.Shared.PlanState, // Slice 500: trial, paid, expired or never, from the held record (double8)
			InstallCampaign = _installCampaign.Campaign, // Slice 756: which campaign the install came from; left out until it is known (Ninjalog only)
		};
#if DEBUG
		// Slice 320 item 7: a Debug-only line per count that reached the queue, with the seq it was given (the line in RecordLogged is written before sampling, so it has none), so a flow reads the sequence on a device. Nothing is sent from here.
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] seq={stamped.Seq} {stamped.Name} session={stamped.Session} uiLang={stamped.UiLang} installAge={stamped.InstallAge} launchNo={stamped.LaunchNo} listenNo={stamped.ListenNo} planState={stamped.PlanState} sinceLaunch={stamped.SinceLaunch} screen={stamped.Screen} detail={stamped.Detail}{(stamped.Count is null ? "" : $" count={stamped.Count}")}{(stamped.InstallCampaign is null ? "" : $" installCampaign={stamped.InstallCampaign}")}"); // Slice 376 item 5: count (an audio_pack_download's pack version) only for a count that reached the queue
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(stamped.MarkerLine()); // Slice 754: the shared marker (feature-analytics); one line per count that reached the queue or waits for the settings
#endif
		return stamped;
	}

	/// <summary>
	/// Queues the count <paramref name="name"/> for every book in <paramref name="counted"/> (its story and detail) in one queue write (Slice 191). Each is
	/// counted as the grown-up's own book (never a shelf book), so a restored book carries nothing of where it came from.
	/// </summary>
	public void RecordMany(string name, IReadOnlyList<(Story Story, string Detail)> counted) =>
		_sender.EnqueueMany((sampleRate, now) => counted
			.Select(c => Stamp(UsageEvent.For(name, c.Story, false, sampleRate, AppConfigClient.InstalledVersion, AppConfigClient.ThisPlatform, now, c.Detail)))
			.ToList());

	/// <summary>Queues a count about no book (a voice change, a launch, a language change); <paramref name="language"/> is the one the count is about.</summary>
	public bool RecordGeneral(string name, string language, string detail = "", int? count = null, bool? test = null, bool? unverified = null, int? deviceCount = null, string? id = null, int? seconds = null, bool? ownedUnread = null) =>
		Queue(name, detail, (sampleRate, now) =>
			Stamp(UsageEvent.ForNoBook(name, language, detail, sampleRate, AppConfigClient.InstalledVersion, AppConfigClient.ThisPlatform, now) with { Count = count, DeviceCount = deviceCount, Seconds = seconds, Test = test, Unverified = unverified, Id = id, OwnedUnread = ownedUnread }));

	/// <summary>Slice 267: queues a count about one store book by its package id (never its title), in <paramref name="language"/>, with a closed <paramref name="detail"/> (an audio pack download's outcome).</summary>
	public bool RecordShelfBook(string name, string bookId, string language, string detail, int? count = null, bool? test = null, bool? unverified = null, string? id = null, int? deviceCount = null, int? seconds = null, bool? ownedUnread = null)
	{
		return Queue(name, detail, (sampleRate, now) => UsageEvent.ForShelfBook(
			name, bookId, language, detail, sampleRate, AppConfigClient.InstalledVersion, AppConfigClient.ThisPlatform, now) is { } counted ? Stamp(counted with { Count = count, DeviceCount = deviceCount, Seconds = seconds, Test = test, Unverified = unverified, Id = id, OwnedUnread = ownedUnread }) : null);
	}

	/// <summary>Slice 523: replaces the still-queued purchase count with <paramref name="id"/> by the check's answer (test, or neither flag for a real sale), in place, in one queue save; false when it is no longer queued.</summary>
	public UsageReplace ReplacePurchaseMark(string id, bool? test, bool? unverified) =>
		_held.TryReplace(id, e => e with { Test = test, Unverified = unverified }) // Slice 754: a purchase counted before the first settings still waits there
			? UsageReplace.Replaced
			: _sender.Replace(e => e.Id == id, e => e with { Test = test, Unverified = unverified });

	/// <summary>Queues a count about a store story (by its id, never its title) with the store filters in use.</summary>
	public void RecordStoreDownload(StoreItem item, bool ageFilterSet, bool authorFilterSet) =>
		_sender.Enqueue((sampleRate, now) => UsageEvent.ForShelfBook(
			UsageEventName.StoreDownload, item.Id, item.Language, UsageDetail.StoreFilters(ageFilterSet, authorFilterSet),
			sampleRate, AppConfigClient.InstalledVersion, AppConfigClient.ThisPlatform, now) is { } count ? Stamp(count) : null);

	/// <summary>Slice 764 item 4: whole seconds from the process start to the first page's first layout (<see cref="StartTimeUsage"/>), about no book, language none, detail what the start picture did (<see cref="StartPictureDetail"/>). Called once per launch, Windows only.</summary>
	public void RecordStartTime(int seconds, string startPicture) =>
		RecordGeneral(UsageEventName.StartTime, UsageEvent.NoLanguage, startPicture, count: seconds);

	/// <summary>Slice 739 A5: a finished stage of a user's store download, detail <c>&lt;stage&gt;:&lt;duration bucket&gt;</c>, about no book, language none.</summary>
	public void RecordStoreDownloadTime(StoreDownloadStage stage, TimeSpan elapsed) =>
		RecordGeneral(UsageEventName.StoreDownloadTime, UsageEvent.NoLanguage, UsageDetail.StoreDownloadTime(StoreDownloadStages.NameOf(stage), UsageBuckets.Duration(elapsed)));

	/// <summary>Slice 739 B6: how a cut store download of a user's run ended, detail <c>&lt;file&gt;:&lt;outcome&gt;</c>, about no book, language none.</summary>
	public void RecordStoreDownloadResume(ResumeFile file, ResumeOutcome outcome) =>
		RecordGeneral(UsageEventName.StoreDownloadResume, UsageEvent.NoLanguage, UsageDetail.StoreDownloadResume(file, outcome));

	/// <summary>Slice 739 D4: the book page first showed Cancel in a download run, about the book and its language.</summary>
	public void RecordDownloadCancelShown(string bookId, string language) =>
		RecordShelfBook(UsageEventName.DownloadCancelShown, bookId, language, string.Empty);

	/// <summary>Slice 739 D4: Cancel was pressed at <paramref name="stage"/>.</summary>
	public void RecordDownloadCancelTapped(string bookId, string language, DownloadCancelStage stage) =>
		RecordShelfBook(UsageEventName.DownloadCancelTapped, bookId, language, UsageDetail.DownloadCancelTapped(stage));

	/// <summary>Slice 739 D4: how a run started on the store page ended.</summary>
	public void RecordStoreDownloadEnded(string bookId, string language, DownloadEndedOutcome outcome) =>
		RecordShelfBook(UsageEventName.StoreDownloadEnded, bookId, language, UsageDetail.StoreDownloadEnded(outcome));

	/// <summary>Sends what is queued, a batch at a time. Never throws; a batch that could not be delivered stays queued and is tried again after a growing pause. Calls overlap safely.</summary>
	public async Task FlushAsync()
	{
		await _versions.SettledAsync(VersionsLimit); // Slice 622: a first fallback row still reading its versions goes with this send; done at once when none is
		QueueFallbackRepeats();
		await _sender.FlushAsync();
	}
}
