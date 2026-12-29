#if DEBUG
using System.Reflection;
using System.Runtime.CompilerServices;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Settings;
using Sirous.Reading.Domain.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;
using Sirous.Reading.Mobile.Shared.Testing;
using BackgroundWork = Sirous.Reading.Application.BackgroundWork;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Dino Reader's own Debug test command (Slice 175): <c>open-book id=&lt;starter&gt; [page=n] [play=1|page]</c> opens that book's reading screen on page n
/// (1-based, default 1), like a child tapping the tile, and with <c>play=1</c> reads from that page on to the end of the book on the app's own reader (the same session the Play
/// button uses); <c>play=page</c> stops once the page is read, so a timing run is finite. <c>id</c> is the book's package id, its story id or its title as a slug (<c>three-little-pigs</c>). It registers itself with the
/// dispatcher, so no app start-up code changes; Release has none of it. Outcome lines: <c>HOOK open-book opened ...</c> or <c>failed ...</c>;
/// with play, <c>HOOK read start</c> just before the read begins (the line the phone timing script counts from).
/// Slice 189: <c>enter-grown-up</c> puts the app in grown-up mode as a passed gate does (the gate's hold and sum are not scriptable), so a flow can
/// start from the grown-up page; the gate itself is tapped through by hand. Outcome: <c>HOOK enter-grown-up ok</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string Name = "open-book";
	private const string UnlockName = "unlock"; // Slice 418: the lock's hook; enter-grown-up (Slice 189) stays as its alias so older flows still run
	private const string EnterGrownUpName = "enter-grown-up";
	private const string LockSecondsName = "lock-seconds"; // Slice 418 item 8: shortens the 30-second auto-lock for a flow (lock.yaml uses 3)
	private const string LockCountdownName = "lock-countdown"; // Slice 504 item 7b
	private const string SecondsKey = "seconds";
	private const string RealSeconds = "real"; // Slice 691: seconds=real (on unlock or lock-seconds) puts the real times back, 30 seconds and 120 in the Store
	private const int FlowLockSeconds = 600; // an unlock from a flow keeps the shelf open for ten minutes unless seconds=<n> says otherwise, so a slow flow is not locked under its own taps
	private const string ShelfReorderMoveName = "shelf-reorder-move"; // Slice 264
	private const string ShelfOrderResetName = "shelf-order-reset"; // Slice 264
	private const string StoriesFolderName = "stories"; // same folder as MauiProgram.StoriesFolder
	private const string TabKey = "tab";
	private const string TabBooks = "books";
	private const string TabStore = "store";
	private const string TabPlaylists = "playlists";
	private const string ReorderFromKey = "from";
	private const string ReorderToKey = "to";
	private const string SetLanguageName = "set-language";
	private const string StageBookUpdateName = "stage-book-update";
	private const string InstallAudioPackName = "install-audio-pack";
	private const string FetchAudioPackName = "fetch-audio-pack";
	private const string RemoveAudioPackName = "remove-audio-pack";
	private const string ForceFallbackName = "force-fallback";
	private const string MissKey = "miss";
	private const string MissTextMismatch = "text_mismatch";
	private const int MismatchEvery = 3;
	private const string StartedOutcome = "started";
	private const string ForceKey = "force";
	private const string IdKey = TestHookDispatcher.IdKey;
	private const string PageKey = "page";
	private const string PlayKey = "play";
	private const string PlayOn = "1";
	private const string PlayPageOnly = "page";
	private const string PlayAuto = "auto"; // Slice 482: leave the start to the page's auto-play
	private const string SessionField = "_session";
	private const int RetryMilliseconds = 250;
	private const int StableChecks = 4;
	private const int StableCheckMilliseconds = 500;
	private const int StableLimitMilliseconds = 20000;
	private const int WaitMilliseconds = 30000;
	private const int ImportWaitMilliseconds = 20000;

	// A module initializer on purpose: the command registers itself, so the app's start-up code (outside this slice) stays untouched.
#pragma warning disable CA2255
	[ModuleInitializer]
#pragma warning restore CA2255
	internal static void Register()
	{
		TestHookDispatcher.AppCommands = Run;
		TestHookDispatcher.PastFirstRunSkip = () => (Microsoft.Maui.Controls.Application.Current as DinoApp)?.ClearPendingOnboarding() ?? true; // Slice 376 item 2
		TestHookDispatcher.AppLaunchKeys = [IdKey, PageKey, PlayKey, ForceKey, ModeKey, ReorderFromKey, ReorderToKey, ClipsKey, DirKey, ByKey, DurationKey, PaidKey, OwnedKey, KeptKey, PriceKey, BuyKey, OfflineKey, TabKey, SecondsKey, SchemaKey, CompatibleKey, PickKey, .. SoundPillHookPlan.LaunchKeys, .. PurchasesHookPlan.LaunchKeys];
	}

	private static string? Run(TestHookCommand command)
	{
		if (command.Name == SetLanguageName)
		{
			return SetLanguage(command);
		}

		if (RunPackNoAsk(command) is { } packNoAsk)
		{
			return packNoAsk;
		}

		if (command.Name == DinoWaitHookPlan.Name)
		{
			return DinoWaitHook(command);
		}

		if (command.Name == StageBookUpdateName)
		{
			_ = StageBookUpdateAsync(command.Get(IdKey, string.Empty), command.Flag(ForceKey));
			return StartedOutcome;
		}

		if (command.Name == SeedOldBookName)
		{
			_ = SeedOldBookAsync(command.Get(IdKey, string.Empty));
			return StartedOutcome;
		}

		if (command.Name == PackSchemaName)
		{
			return PackSchema(command.Get(IdKey, string.Empty), command.Get(TestHookDispatcher.LanguageKey, string.Empty), command.Get(SchemaKey, string.Empty), command.Get(CompatibleKey, string.Empty));
		}

		if (command.Name == InstallAudioPackName)
		{
			_ = InstallAudioPackAsync(command.Get(IdKey, string.Empty), command.Get(TestHookDispatcher.LanguageKey, string.Empty), command.Get(MissKey, string.Empty) == MissTextMismatch, int.TryParse(command.Get(VersionKey, string.Empty), out int version) && version > 0 ? version : DefaultFixtureVersion);
			return StartedOutcome;
		}

		if (command.Name == RemoveAudioPackName)
		{
			_ = RemoveAudioPackAsync(command.Get(IdKey, string.Empty), command.Get(TestHookDispatcher.LanguageKey, string.Empty));
			return StartedOutcome;
		}

		if (command.Name == ForceFallbackName)
		{
			return ForceFallback(command.Get(TestHookDispatcher.LanguageKey, string.Empty), command.Get(IdKey, string.Empty));
		}

		if (command.Name == FetchAudioPackName)
		{
			TrackPackFetch(FetchAudioPackAsync(command.Get(IdKey, string.Empty), command.Get(TestHookDispatcher.LanguageKey, string.Empty)));
			return StartedOutcome;
		}

		if (command.Name == ImportTestBookName)
		{
			_ = ImportTestBookAsync(command.Get(IdKey, string.Empty));
			return StartedOutcome;
		}

		if (command.Name == ShelfColumnsName)
		{
			_ = BackgroundWork.Run(FallbackArea.Ui, () => ShelfColumnsAsync(command), FallbackReason.TapFailed); // catches everything itself and logs it
			return StartedOutcome;
		}

		if (command.Name == ShelfRemoveName)
		{
			_ = BackgroundWork.Run(FallbackArea.Ui, () => ShelfRemoveAsync(command), FallbackReason.TapFailed);
			return StartedOutcome;
		}

		if (command.Name == ShelfSpacingName)
		{
			return SetShelfSpacing(command.Get(ModeKey, string.Empty));
		}

		if (command.Name == FullShelfName)
		{
			_ = FullShelfAsync(offline: false);
			return StartedOutcome;
		}

		if (command.Name == TestStoreName)
		{
			return SetTestStore(command.Get(ModeKey, string.Empty));
		}

		if (command.Name == ShelfAudioName)
		{
			return StartShelfAudio(command.Get(TestHookDispatcher.LanguageKey, string.Empty));
		}

		if (command.Name == ForcePackFailureName)
		{
			return ForcePackFailure(command.Get(ModeKey, string.Empty));
		}

		if (command.Name == PackRepairName)
		{
			return PackRepairHook(command.Get(ModeKey, string.Empty), command.Get(IdKey, string.Empty), command.Get(TestHookDispatcher.LanguageKey, string.Empty));
		}

		if (command.Name == FakePurchasesName)
		{
			_ = FakePurchasesAsync(command);
			return StartedOutcome;
		}

		if (command.Name == PressBuyName)
		{
			BackgroundWork.Run(FallbackArea.Store, () => PressBuyAsync(command), FallbackReason.StoreFailed);
			return StartedOutcome;
		}

		if (command.Name == FakeSubscriptionName)
		{
			_ = FakeSubscriptionAsync(command);
			return StartedOutcome;
		}

		if (command.Name == SonosHandBackName)
		{
			SonosHandBackHook();
			return StartedOutcome;
		}

		if (command.Name == RateReminderName)
		{
			RateReminderHook(command);
			return StartedOutcome;
		}

		if (command.Name == TourHook.Name)
		{
			Log($"{TourHook.Name} {TourHook.Apply(command.Get(ModeKey, string.Empty))}");
			return StartedOutcome;
		}

		if (command.Name == FakeOfflineName)
		{
			FakeOffline(command);
			return StartedOutcome;
		}

		if (command.Name == RecordStateName)
		{
			_ = RecordStateAsync(command.Get(IdKey, string.Empty), command.Get(ClipsKey, string.Empty));
			return StartedOutcome;
		}

		if (command.Name == BackupRecordingsName)
		{
			_ = BackupRecordingsAsync(command.Get(IdKey, string.Empty));
			return StartedOutcome;
		}

		if (command.Name == ShelfReorderMoveName)
		{
			_ = ShelfReorderMoveAsync(command);
			return StartedOutcome;
		}

		if (command.Name == OpenRecordPlan.Name)
		{
			_ = BackgroundWork.Run(FallbackArea.Ui, () => OpenRecordAsync(command.Get(IdKey, string.Empty)), FallbackReason.TapFailed); // OpenRecordAsync catches everything itself and logs it
			return StartedOutcome;
		}

		if (command.Name == ShelfOrderResetName)
		{
			ShelfOrderReset();
			return StartedOutcome;
		}

		if (command.Name == CorruptShelfOrderName)
		{
			_ = CorruptShelfOrderAsync();
			return StartedOutcome;
		}

		if (command.Name is UnlockName or EnterGrownUpName)
		{
			string secondsText = command.Get(SecondsKey, string.Empty);
			int? seconds = secondsText == RealSeconds ? null : int.TryParse(secondsText, out int parsed) ? parsed : FlowLockSeconds;
			// Slice 444 B2: mode=hide also holds the countdown words back, as lock-countdown does, for a run with one hook per launch.
			if (!CountdownHidePlan.TryApplyOptional(command.Get(ModeKey, string.Empty), out string modeError))
			{
				Log($"{command.Name} failed {modeError}");
				return $"failed {modeError}";
			}

			_ = EnterGrownUpAsync(command.Name, command.Get(TabKey, TabBooks), seconds);
			return TestHookDispatcher.Ok;
		}

		if (command.Name == LockSecondsName)
		{
			LockSeconds(command.Get(SecondsKey, string.Empty));
			return TestHookDispatcher.Ok;
		}

		if (command.Name is TurnPageName or ScrollShelfName)
		{
			return MotionHook(command);
		}

		if (command.Name == LockCountdownName)
		{
			return LockCountdown(command.Get(ModeKey, string.Empty));
		}

		if (command.Name == SoundPillName)
		{
			return SoundPillHook(command);
		}

		if (command.Name == OpenLinkName)
		{
			return OpenLinkHook(command);
		}

		if (command.Name == FoldStateName)
		{
			return FoldStateHook(command);
		}

		if (command.Name == TextCardName)
		{
			return TextCardHook(command);
		}

		if (command.Name != Name)
		{
			return null;
		}

		_ = OpenAsync(command);
		return TestHookDispatcher.Ok;
	}

	// Slice 273 part B: sends one speech fallback (neural_not_ready) through the app's registered IFallbackSink, the same object the shared readers and translators report to, so a flow sees the
	// `[Usage] fallback speech:neural_not_ready times=1 queued` line without depending on which voice packs the emulator holds. Logs "HOOK force-fallback ok <lang>".
	// Slice 273 part C: with id=<area>:<reason> it sends that fallback instead (a pack, OCR, store or config one), so a flow proves each area reaches the counter.
	private static string ForceFallback(string language, string kind)
	{
		var sink = IPlatformApplication.Current!.Services.GetRequiredService<Sirous.Reading.Application.Usage.IFallbackSink>();
		(string area, string reason) = Sirous.Reading.Application.Usage.FallbackKinds.Split(kind);
		sink.Report(area, reason, language.Length == 0 ? null : language);
		return $"{TestHookDispatcher.Ok} {language}";
	}

	// Slice 209: the Language page's pick path (LanguageChoice.Apply: screens' culture, stored UI language and the stored language), then the root rebuilt in the new language as leaving
	// that page does. A code that is not one of the fifteen fails loudly (UiLanguage.Resolve would fall back to English). Slice 278 part B: no voice pack is started, so there is no voice=
	// switch; a flow that still passes one (voice: "0") is ignored.
	private static string SetLanguage(TestHookCommand command)
	{
		string code = command.Get(TestHookDispatcher.LanguageKey, string.Empty);
		if (!UiLanguage.IsSupported(code))
		{
			return $"{TestHookDispatcher.Failed} {TestHookDispatcher.Unknown} {code}";
		}

		LanguageChoice.Apply(code, IPlatformApplication.Current!.Services.GetRequiredService<ISettingsStore>()); // the stored language is what the state hook reports
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).RebuildRoot();
		return $"{TestHookDispatcher.Ok} {UiLanguage.Resolve(code)}";
	}

	// Slice 209: stages the store's newer version of the book for the next cold start (BookUpdater.StageNowAsync, the staging the 7-day check uses). Logs
	// "HOOK stage-book-update ok <id> v<n>" or "failed <reason>"; the apply is then timed by the [BookUpdate] lines at the next start.
	private static async Task StageBookUpdateAsync(string id, bool force)
	{
		try
		{
			if (id.Trim().Length == 0)
			{
				Log($"{StageBookUpdateName} failed no book");
				return;
			}

			IServiceProvider services = IPlatformApplication.Current!.Services;
			var updater = new BookUpdater(services.GetRequiredService<StoreClient>(), services.GetRequiredService<StarterStories>(), services.GetRequiredService<StagedBookUpdates>());
			string storeId = await StoreIdOfAsync(services.GetRequiredService<IStoryLibrary>(), id.Trim());
			Log($"{StageBookUpdateName} {await Task.Run(() => updater.StageNowAsync(storeId, CancellationToken.None, force))}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{StageBookUpdateName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 246 C2 (Debug only): installs a small fixture audio pack for a book on the shelf, through the real pack store (size check, unzip, completeness check, rename), so a flow can read the
	// book with pre-made clips without the network. Every translated piece of the book's table for the language gets the same short bundled recording (the pig's), keyed by the piece text's hash,
	// so a piece the table lacks (a speaker tag the app adds) has no clip and is shown for a beat. Logs "HOOK install-audio-pack ok <book> <lang> v<version>" (version=N sets it, default 1) or "failed <reason>".
	// Slice 273: miss=text_mismatch stores a wrong hash for every third entry, so those pieces find no clip (ClipMiss.TextMismatch) and the read is partial; no miss option = a complete pack.
	private static async Task InstallAudioPackAsync(string id, string language, bool mismatch = false, int version = DefaultFixtureVersion)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			Story? story = await FindWhenImportedAsync(services.GetRequiredService<IStoryLibrary>(), id.Trim());
			IReadOnlyDictionary<string, string>? table = story is null ? null : BundledTranslations.TableFor(story, language);
			if (story?.SourceId is not { } bookId || table is null)
			{
				Log($"{InstallAudioPackName} failed no book or no table for {language}");
				return;
			}

			string key = BundledTranslations.Key(language);
			string zip = await WriteFixturePackAsync(bookId, key, await FixtureTextsAsync(services, story, key, table), mismatch);
			var pack = new AudioPackInfo(version, new FileInfo(zip).Length, "fixture") { Schema = ThisReader };
			AudioPackStore packs = services.GetRequiredService<AudioPackStore>();
			await packs.RemoveAsync(bookId, key); // always replace: a pack left by an earlier run must never make this install "already installed"
			PackInstall result = await packs.InstallAsync(bookId, key, pack, null, CancellationToken.None, new FixtureFetcher(zip));
			Log(result == PackInstall.Installed || result == PackInstall.AlreadyInstalled ? $"{InstallAudioPackName} ok {bookId} {key} v{version}" : $"{InstallAudioPackName} failed {result}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{InstallAudioPackName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 360 (Debug only): deletes the installed pack of a shelf book for a language, so a flow can open the book with its sound missing (the shelf audio run installs the main language's pack at launch
	// before any flow step runs). Logs "HOOK remove-audio-pack ok <book> <lang>" (the store itself also writes "[AudioPack] pack <book>/<lang>: removed") or "failed <reason>".
	private static async Task RemoveAudioPackAsync(string id, string language)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			Story? story = await FindWhenImportedAsync(services.GetRequiredService<IStoryLibrary>(), id.Trim());
			if (story?.SourceId is not { } bookId)
			{
				Log($"{RemoveAudioPackName} failed no book {id}");
				return;
			}

			string key = BundledTranslations.Key(language);
			await services.GetRequiredService<AudioPackStore>().RemoveAsync(bookId, key);
			Log($"{RemoveAudioPackName} ok {bookId} {key}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{RemoveAudioPackName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 258 (Debug only): installs the book's REAL pre-made pack for a language from the live store listing (the route a starter's pack travels, same as a store book's), through the pack
	// store. Logs "HOOK fetch-audio-pack ok <book> <lang> v<n>" or "failed <reason>" (no network, the listing has no pack for the book, an install error).
	private static async Task FetchAudioPackAsync(string id, string language)
	{
		try
		{
			IServiceProvider services = IPlatformApplication.Current!.Services;
			StoreClient store = services.GetRequiredService<StoreClient>();
			string storeId = await StoreIdOfAsync(services.GetRequiredService<IStoryLibrary>(), id.Trim());
			StoreListing listing = await store.ListAsync(CancellationToken.None);
			StoreItem? item = listing.Items.FirstOrDefault(i => string.Equals(i.Id, storeId, StringComparison.OrdinalIgnoreCase));
			string key = BundledTranslations.Key(language);
			AudioPackInfo? pack = item?.AudioIn(key);
			if (item is null || pack is null)
			{
				Log($"{FetchAudioPackName} failed " + (item is null ? $"book {storeId} not in the listing ({listing.Status}, {listing.Items.Count} items)" : $"no listed pack for {storeId} in language '{key}'"));
				return;
			}

			if (await EnsureOnShelfAsync(services.GetRequiredService<IStoryLibrary>(), store, item) is { } refusal)
			{
				Log($"{FetchAudioPackName} failed {refusal}");
				return;
			}

			bool ok = await store.InstallPacksAsync(item, [(key, pack)], null, CancellationToken.None);
			Log(ok ? $"{FetchAudioPackName} ok {storeId} {key} v{pack.Version}" : $"{FetchAudioPackName} failed install");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{FetchAudioPackName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}

	// A store book that is not on the Debug shelf (the shelf holds only the four test books) is downloaded from the live listing first, so a flow can read it. Null when it is on the shelf, else the reason.
	private static async Task<string?> EnsureOnShelfAsync(IStoryLibrary library, StoreClient store, StoreItem item)
	{
		if (BookMatch.Find(await library.ListAsync(), item.Id) is not null)
		{
			return null;
		}

		using var timeout = new CancellationTokenSource(ShelfDownloadTimeout);
		DownloadOutcome outcome = await store.DownloadAsync(item, new Progress<double>(), timeout.Token);
		return outcome == DownloadOutcome.Done ? null : $"book {item.Id} did not download: {outcome}";
	}

	private static readonly TimeSpan ShelfDownloadTimeout = TimeSpan.FromMinutes(2);

	// Slice 524: the default stays 1 for every flow. A flow that must keep the fixture (the pack repair, ShelfAudioPacks: installed < listed, otherwise replaces it with the real pack once the book opens;
	// S21 run, 2026-12-07: "pack ... v4: try starts" right after open-book, then every clip "file_missing") passes version=9999 and removes the pack again when it ends (remove-audio-pack).
	private const int DefaultFixtureVersion = 1;
	private const string VersionKey = "version";

	// One clip file for each spoken piece, numbered by its position, so a read's log names the clip of the exact piece it played (the speaker-first flow checks the tag's own).
	private static string FixtureClipOf(int index) => $"fixture-{index}.m4a";

	private static async Task<string> WriteFixturePackAsync(string bookId, string language, IEnumerable<string> texts, bool mismatch = false)
	{
		string path = Path.Combine(FileSystem.CacheDirectory, $"fixture-pack-{bookId}-{language}.zip");
		File.Delete(path);
		using (var archive = new System.IO.Compression.ZipArchive(File.Create(path), System.IO.Compression.ZipArchiveMode.Create))
		{
			var spoken = texts.Where(t => t.Any(char.IsLetterOrDigit)).ToList();
			var entries = spoken.Select((t, i) => new { index = i, hash = PremadeAudio.HashOf(mismatch && i % MismatchEvery == 0 ? t + "#" : t), clip = FixtureClipOf(i) });
			var manifest = new { version = PremadeAudio.ManifestVersion, book = bookId, language, entries };
			await using (Stream stream = archive.CreateEntry(PremadeAudio.ManifestFile).Open())
			{
				await System.Text.Json.JsonSerializer.SerializeAsync(stream, manifest);
			}

			for (int i = 0; i < spoken.Count; i++)
			{
				await using Stream clip = archive.CreateEntry(FixtureClipOf(i)).Open();
				await using Stream asset = await FileSystem.OpenAppPackageFileAsync(AnimalSoundClips.AssetNameOf(AnimalKind.Pig));
				await asset.CopyToAsync(clip);
			}
		}

		return path;
	}

	// The texts the fixture pack has a clip for, in the order the app plays them. A speaker-first language (Slice 280) is ordered by the app's own call, StoryTranslator.TranslateAsync (the join it makes
	// as it translates), over the book's pieces, so the clip numbers follow the joined order; any other language, or a table with a hole, keeps the table's order.
	private static async Task<IEnumerable<string>> FixtureTextsAsync(IServiceProvider services, Story story, string key, IReadOnlyDictionary<string, string> table)
	{
		if (!SpeakerFirst.Regroups(key, story.Language, translated: true))
		{
			return table.Values;
		}

		LanguageRules rules = LanguageRules.For(UiLanguage.Resolve(story.Language));
		IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(story.Text, rules, story.BreakMap());
		StoryTranslator.Outcome outcome = await services.GetRequiredService<StoryTranslator>().TranslateAsync(story, StoryPieces.Of(story), sentences, key, CancellationToken.None);
		return outcome.Translated ? outcome.Pieces.Select(p => p.Segment.Text) : table.Values;
	}

	private sealed class FixtureFetcher(string zip) : IAudioPackFetcher
	{
		public Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel)
		{
			File.Copy(zip, toPath, overwrite: true);
			return Task.CompletedTask;
		}
	}

	// A slug, title or story id as the other hooks take (BookMatch) becomes the book's catalogue id, which is the store's id; an id the shelf does not know is passed on as typed.
	private static async Task<string> StoreIdOfAsync(IStoryLibrary library, string id) =>
		BookMatch.Find(await library.ListAsync(), id)?.SourceId ?? id;

	// Waits for the gallery to be the window's root (a new window starts in kids' mode and would undo an earlier Enter), then enters grown-up mode on the UI thread.
	private static void EnterGrownUpMode() => IPlatformApplication.Current!.Services.GetRequiredService<GrownUpMode>().Enter();

	// The window's start-up stop/resume calls can still reset kids' mode: enter, then wait until grown-up mode has stayed on for several checks in a row (entering again when it was reset), within a bound.
	private static async Task<bool> EnterUntilStableAsync()
	{
		GrownUpMode mode = IPlatformApplication.Current!.Services.GetRequiredService<GrownUpMode>();
		DateTime deadline = DateTime.UtcNow.AddMilliseconds(StableLimitMilliseconds);
		int stable = 0;
		while (DateTime.UtcNow < deadline)
		{
			if (!await MainThread.InvokeOnMainThreadAsync(() => mode.IsGrownUp))
			{
				stable = 0;
				await MainThread.InvokeOnMainThreadAsync(EnterGrownUpMode);
			}
			else if (++stable >= StableChecks)
			{
				return true;
			}

			await Task.Delay(StableCheckMilliseconds);
		}

		return false;
	}

	// Slice 264: stands in for the drag, which a Maestro swipe cannot make (the system drag starts on a long press). Opens the reorder mode if it is closed, then drops the book at 1-based position
	// from before the one at to, through the same order code a drop uses. Logs "HOOK shelf-reorder-move moved <ids in the new order>" or "failed <reason>".
	private static async Task ShelfReorderMoveAsync(TestHookCommand command)
	{
		try
		{
			NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
			if (root?.RootPage is not GalleryPage gallery || !int.TryParse(command.Get(ReorderFromKey, string.Empty), out int from) || !int.TryParse(command.Get(ReorderToKey, string.Empty), out int to))
			{
				Log($"{ShelfReorderMoveName} failed no gallery or bad from/to");
				return;
			}

			string order = string.Empty;
			await MainThread.InvokeOnMainThreadAsync(() => order = gallery.DebugReorderMove(from, to));
			Log(order.Length == 0 ? $"{ShelfReorderMoveName} failed not in grown-up mode or position out of range" : $"{ShelfReorderMoveName} moved {order}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ShelfReorderMoveName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 264: deletes the stored shelf order, so a flow starts from the default order whatever an earlier run saved. The shelf already on screen is not reloaded: the flow restarts the app after this. Logs "HOOK shelf-order-reset ok".
	private static void ShelfOrderReset()
	{
		try
		{
			File.Delete(Path.Combine(FileSystem.AppDataDirectory, StoriesFolderName, ShelfOrder.FileName));
			Log($"{ShelfOrderResetName} ok");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ShelfOrderResetName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 325 A6, Slice 418: tab=books|store|settings (default books) unlocks the shelf and opens that tab; seconds=<n> sets how long it stays open without a grown-up tap (default 600 for a flow).
	// Logs "<name> entered" (name is unlock or its alias enter-grown-up).
	private static async Task EnterGrownUpAsync(string name, string tab, int? seconds)
	{
		try
		{
			NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
			if (root is null)
			{
				Log($"{name} failed no gallery");
				return;
			}

			GrownUpMode mode = IPlatformApplication.Current!.Services.GetRequiredService<GrownUpMode>();
			if (seconds is { } wanted)
			{
				mode.SetTotalSeconds(wanted);
			}
			else
			{
				mode.UseRealTimes();
			}

			if (!await EnterUntilStableAsync())
			{
				Log($"{name} failed mode kept resetting");
				return;
			}

			if (root.RootPage is GalleryPage gallery)
			{
				// Slice 635 item 17: Books too, because a corner that was already unlocked keeps whichever tab it showed.
				await MainThread.InvokeOnMainThreadAsync(() => gallery.DebugSelectTabAsync(tab == TabStore ? CornerTab.Store : tab == TabBooks ? CornerTab.Books : tab == TabPlaylists ? CornerTab.Playlists : CornerTab.Settings));
			}

			Log($"{name} entered");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{name} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Slice 504 item 7b: lock-countdown mode=hide|show hides the "Unlocked · NNNs" words on the chip (the icon and id LockChip stay) for a store shot; the next once-a-second update applies it. Logs "HOOK lock-countdown ok <mode>" or "failed <reason>".
	private static string LockCountdown(string mode)
	{
		if (!CountdownHidePlan.TryApply(mode, out string error))
		{
			Log($"{LockCountdownName} failed {error}");
			return $"failed {error}";
		}

		Log($"{LockCountdownName} ok {mode}");
		return TestHookDispatcher.Ok;
	}

	// Slice 418 item 8: lock-seconds seconds=<n> sets the seconds a grown-up has after the last grown-up tap (30 in the app), from the next unlock or tap on; logs "lock-seconds <n>".
	private static void LockSeconds(string text)
	{
		if (text == RealSeconds)
		{
			MainThread.BeginInvokeOnMainThread(() => IPlatformApplication.Current!.Services.GetRequiredService<GrownUpMode>().UseRealTimes());
			Log($"{LockSecondsName} {RealSeconds}");
			return;
		}

		if (!int.TryParse(text, out int seconds) || seconds < 1)
		{
			Log($"{LockSecondsName} failed bad seconds '{text}'");
			return;
		}

		MainThread.BeginInvokeOnMainThread(() => IPlatformApplication.Current!.Services.GetRequiredService<GrownUpMode>().SetTotalSeconds(seconds));
		Log($"{LockSecondsName} {seconds}");
	}

	// Slice 372 item 3: open-book never read `speed=`, so the S21's "speed=2" book ran at the saved speed (1x by default) and was still playing after 521 s. A given speed is held for this app run only
	// (ReadingSpeedPreference.TestOverride, 0.5-2x; never saved, so the grown-up's speed is untouched). Every clip reads the speed when it starts (ReadingSession.TryPlayPremade), so an already-open reader follows it too.
	// Nothing given clears an earlier override, so a later open-book plays at the saved speed again. The line says what was applied, so a run shows the speed it really had.
	private static void ApplySpeed(string speedText)
	{
		if (speedText.Length == 0)
		{
			ReadingSpeedPreference.TestOverride = null;
			return;
		}

		if (!double.TryParse(speedText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double speed))
		{
			Log($"{Name} speed ignored '{speedText}'");
			return;
		}

		PlaybackRate rate = new(speed);
		ReadingSpeedPreference.TestOverride = rate;
		Log($"{Name} speed {rate.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
	}

	private static async Task OpenAsync(TestHookCommand command)
	{
		try
		{
			string id = command.Get(IdKey, string.Empty);
			int page = int.TryParse(command.Get(PageKey, "1"), out int parsed) && parsed >= 1 ? parsed : 1;
			string play = command.Get(PlayKey, string.Empty);
			ApplySpeed(command.Get(TestHookDispatcher.SpeedKey, string.Empty));
			await OpenBookAsync(id, page, play);
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{Name} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	// A fetch-audio-pack download runs in the background; open-book waits for it (bounded) so the read finds the pack, instead of the flow guessing a delay. Never faults (the fetch catches its own errors).
	// Every unfinished fetch is kept (not just the latest); a finished or failed one removes itself.
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<Task, byte> s_fetchesInFlight = new();
	private static readonly TimeSpan PackFetchWait = TimeSpan.FromSeconds(120);

	private static void TrackPackFetch(Task fetch)
	{
		s_fetchesInFlight[fetch] = 0;
		_ = fetch.ContinueWith(done => s_fetchesInFlight.TryRemove(done, out _), TaskScheduler.Default);
	}

	private static async Task WaitForPackFetchAsync()
	{
		try
		{
			await Task.WhenAll(s_fetchesInFlight.Keys).WaitAsync(PackFetchWait);
		}
		catch (TimeoutException)
		{
			// no-fallback: Debug test hook, logs that the fetch is still running
			Log($"{FetchAudioPackName} still running after {PackFetchWait.TotalSeconds:0} s");
		}
	}

	private static async Task OpenBookAsync(string id, int page, string play)
	{
		if (id.Trim().Length == 0)
		{
			Log($"{Name} failed no book");
			return;
		}

		await WaitForPackFetchAsync();
		IServiceProvider services = IPlatformApplication.Current!.Services;
		NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
		if (root is null)
		{
			Log($"{Name} failed no gallery");
			return;
		}

		// Slice 635 item 17: no grown-up refusal, since Slice 418 decision 6 a tap on a book in grown-up mode still reads it.
		Story? story = await FindWhenImportedAsync(services.GetRequiredService<IStoryLibrary>(), id);
		if (story is null)
		{
			Log($"{Name} failed no book {id}");
			return;
		}

		// Slice 482: a hook open stays idle (flows tap Play themselves) unless play=auto asks for the real open path's own auto-start.
		ReadingPage? reading = await MainThread.InvokeOnMainThreadAsync(() => ReadingForAsync(services, root, story, play)); // Slice 593 (item 9): the flag goes to the one page this open makes, through ReadingForAsync

		if (reading is null)
		{
			Log($"{Name} failed no reading screen");
			return;
		}

		await MainThread.InvokeOnMainThreadAsync(() => GoToPageAsync(reading, story, page, play));
	}

	// The starter books are imported one after another on a cold start, so "no book" only counts once the import had its time (bounded).
	private static Task<Story?> FindWhenImportedAsync(IStoryLibrary library, string id)
	{
		return WaitForAsync(async () => BookMatch.Find(await library.ListAsync(), id), ImportWaitMilliseconds);
	}

	// On the UI thread, the same way a tile tap opens it (StoryActions.ReadAsync); the page it pushed is the top of the stack.
	private static async Task<ReadingPage?> OpenReadingAsync(IServiceProvider services, NavigationPage root, Story story, bool suppressAutoPlay)
	{
		await services.GetRequiredService<StoryActions>().ReadAsync(root.Navigation, story, beforeLoad: page => page.SuppressAutoPlay = suppressAutoPlay);
		return root.Navigation.NavigationStack.LastOrDefault() as ReadingPage;
	}

	// Slice 177: the reading screen on top of the stack is reused only when it is a ReadingPage loaded for this same book (a second read in the same
	// process, the warm timing run). Any other ReadingPage in the stack (under another page, or for another book) is closed first by going back to the
	// gallery, so a second reading screen is never pushed. On the UI thread, which owns the navigation stack.
	private static async Task<ReadingPage?> ReadingForAsync(IServiceProvider services, NavigationPage root, Story story, string play)
	{
		if (root.Navigation.NavigationStack.LastOrDefault() is ReadingPage top && top.LoadedStoryId == story.Id)
		{
			if (play == PlayAuto)
			{
				// Slice 482: a reused page never runs Load again, so its open-time auto-start is not exercised; say so instead of leaving a flow to time out.
				Log($"{Name} play=auto not exercised: the book's page was reused");
			}

			return top;
		}

		if (root.Navigation.NavigationStack.Any(p => p is ReadingPage))
		{
			await root.Navigation.PopToRootAsync();
		}

		return await OpenReadingAsync(services, root, story, play != PlayAuto);
	}

	// The gallery is the root of the window's navigation once first run is done; before that there is nothing to open a book from.
	private static NavigationPage? GalleryRoot() =>
		Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page is NavigationPage { RootPage: GalleryPage } nav ? nav : null;

	private static async Task<T?> WaitForAsync<T>(Func<Task<T?>> probe, int limitMilliseconds = WaitMilliseconds) where T : class
	{
		for (int waited = 0; waited < limitMilliseconds; waited += RetryMilliseconds)
		{
			if (await probe() is { } found)
			{
				return found;
			}

			await Task.Delay(RetryMilliseconds);
		}

		return null;
	}

	private static async Task GoToPageAsync(ReadingPage reading, Story story, int page, string play)
	{
		(int First, int Last)? range = BookMatch.SentencesOfPage(story, page - 1);
		FieldInfo? field = typeof(ReadingPage).GetField(SessionField, BindingFlags.Instance | BindingFlags.NonPublic);
		if (range is not { } sentences || field?.GetValue(reading) is not ReadingSession session)
		{
			Log($"{Name} failed page {page} of {story.Pages.Count}");
			return;
		}

		Log($"{Name} opened page={page} of={story.Pages.Count} sentence={sentences.First}");
		if (play == PlayAuto)
		{
			return; // the page's own auto-start reads from sentence 1
		}

		if (play != PlayOn && play != PlayPageOnly)
		{
			session.MoveTo(sentences.First);
			return;
		}

		if (play == PlayPageOnly)
		{
			StopAfter(session, sentences.Last);
		}

		TestHookLog.NoteReadRequested();
		Log("read start");
		await session.StartAtAsync(sentences.First);
	}

	// Stops the read as soon as it moves past the page's last sentence (once), so a one-page timing run ends by itself.
	private static void StopAfter(ReadingSession session, int lastSentence)
	{
		EventHandler<int>? handler = null;
		handler = (_, sentence) =>
		{
			if (sentence > lastSentence)
			{
				session.SentenceChanged -= handler;
				MainThread.BeginInvokeOnMainThread(() => session.Stop(ReadStopReason.Other));
			}
		};
		session.SentenceChanged += handler;
	}

	private static void Log(string text) => TestHookLog.Write($"{TestHookLog.HookPrefix} {text}");

	// ---- Slice 753: the shelf's covers sit in their columns after an add, a remove or a reorder ----
	// shelf-columns label=<step> tiles=any|up|down|same: waits (6 s at most) until the list holds one more / one fewer / as many tiles as at the last settled call (any: no count, the first call; a word, because a + in an iOS URL is a space)
	//   and the covers on screen stopped moving, then logs
	//   "[ShelfColumns] <step> items=.. covers=.. span=.. gap=.. frames=<left>,<top>,<width>,<height>;..." (dp, in the list's own coordinates) and one verdict line:
	//   "HOOK shelf-columns ok step=<step> rows=<r> covers=<n>" or "HOOK shelf-columns failed step=<step> <what>". Each step has its own label, so an ok line of an earlier step never stands in for a later one.
	// shelf-remove from=<slot>: removes the book on that 1-based slot with StoreClient.RemoveFromShelfAsync (the library delete, then the same LibraryChanged -> RefreshShelfAsync -> ApplyShelfEdit the book's own Remove ends in; the confirm alert is not driven).
	//   Logs "HOOK shelf-remove ok <book id>" or "failed ...". Adding is import-test-book id=thanks-book (a new book id: LibraryChanged -> the same refresh as a Store Get); a reorder is shelf-reorder-move from= to= and a tap on ReorderDone.
	// shelf-spacing mode=on|off: Android only, switches the spacing refresh (ShelfSpacingRefresh) off to show the fault without the fix; on iOS it changes nothing. Logs "HOOK shelf-spacing ok <mode>".
	private const string ShelfColumnsName = "shelf-columns";
	private const string ShelfRemoveName = "shelf-remove";
	private const string ShelfSpacingName = "shelf-spacing";
	private static int _shelfTilesSeen = -1; // the tile count of the last settled shelf-columns read; tiles=up|down|same are judged against it
	private const int ShelfSettleMilliseconds = 6000;
	private const int ShelfPollMilliseconds = 200;
	private const double ShelfColumnTolerance = 1; // dp
	private const double ShelfSteadyTolerance = 0.5; // dp: two reads this close are the same frames

	/// <summary>One cover's frame in dp, in the native list's own coordinates.</summary>
	internal readonly record struct CoverFrame(double Left, double Top, double Width, double Height);

	private static string SetShelfSpacing(string mode)
	{
		if (mode is not ("on" or "off"))
		{
			return $"{TestHookDispatcher.Failed} {TestHookDispatcher.Unknown} mode {mode}";
		}

#if ANDROID
		ShelfSpacingRefresh.Enabled = mode == "on";
#endif
		return $"{TestHookDispatcher.Ok} {mode}";
	}

	private static async Task ShelfRemoveAsync(TestHookCommand command)
	{
		try
		{
			NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
			if (root?.RootPage is not GalleryPage gallery || !int.TryParse(command.Get(ReorderFromKey, string.Empty), out int slot))
			{
				Log($"{ShelfRemoveName} failed no gallery or bad from");
				return;
			}

			var layout = await MainThread.InvokeOnMainThreadAsync(gallery.DebugShelfLayout);
			string? bookId = layout is { } shown && slot >= 1 && slot <= shown.SourceIds.Count ? shown.SourceIds[slot - 1] : null;
			if (bookId is null)
			{
				Log($"{ShelfRemoveName} failed no book on slot {slot}");
				return;
			}

			await IPlatformApplication.Current!.Services.GetRequiredService<StoreClient>().RemoveFromShelfAsync(bookId);
			Log($"{ShelfRemoveName} ok {bookId}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ShelfRemoveName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static async Task ShelfColumnsAsync(TestHookCommand command)
	{
		string step = command.Get(LabelKey, string.Empty);
		try
		{
			string change = command.Get(TilesKey, string.Empty);
			int? tiles = change switch
			{
				"any" => null,
				"up" => _shelfTilesSeen + 1,
				"down" => _shelfTilesSeen - 1,
				"same" => _shelfTilesSeen,
				_ => -1,
			};
			if (step.Length == 0 || tiles == -1 || (change != "any" && _shelfTilesSeen < 0))
			{
				Log($"{ShelfColumnsName} failed step={step} needs label= and tiles=any|up|down|same (any first)");
				return;
			}

			NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
			if (root?.RootPage is not GalleryPage gallery)
			{
				Log($"{ShelfColumnsName} failed step={step} no gallery");
				return;
			}

			string verdict = await SettledShelfVerdictAsync(gallery, step, tiles);
			Log(verdict);
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ShelfColumnsName} fault step={step} {TestHookLog.FaultSummary(ex)}");
		}
	}

	// Reads the covers every 200 ms until two reads in a row are the same, with the expected number of tiles bound; judges that read. A read that never settles is a failure.
	private static async Task<string> SettledShelfVerdictAsync(GalleryPage gallery, string step, int? tiles)
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		IReadOnlyList<CoverFrame>? previous = null;
		int items = -1;
		while (clock.ElapsedMilliseconds < ShelfSettleMilliseconds)
		{
			(int Items, int Span, double Gap, bool Rtl, IReadOnlyList<CoverFrame> Frames)? read = await MainThread.InvokeOnMainThreadAsync(() => ReadShelfFrames(gallery));
			if (read is { } now)
			{
				items = now.Items;
				bool steady = previous is not null && SameFrames(previous, now.Frames);
				if ((tiles is null || items == tiles) && steady && now.Frames.Count > 0)
				{
					_shelfTilesSeen = items;
					TestHookLog.Write(FormattableString.Invariant($"[ShelfColumns] {step} items={items} covers={now.Frames.Count} span={now.Span} gap={now.Gap:0.##} frames={string.Join(';', now.Frames.Select(f => $"{f.Left:0.#},{f.Top:0.#},{f.Width:0.#},{f.Height:0.#}"))}"));
					string? problem = JudgeShelfColumns(now.Frames, now.Gap, now.Span, now.Rtl);
					return problem is null ? FormattableString.Invariant($"{ShelfColumnsName} ok step={step} rows={RowsOf(now.Frames).Count} covers={now.Frames.Count}") : $"{ShelfColumnsName} failed step={step} {problem}";
				}

				previous = now.Frames;
			}

			await Task.Delay(ShelfPollMilliseconds);
		}

		return $"{ShelfColumnsName} failed step={step} not settled after {ShelfSettleMilliseconds} ms (items={items}, wanted {tiles})";
	}

	private static bool SameFrames(IReadOnlyList<CoverFrame> a, IReadOnlyList<CoverFrame> b) =>
		a.Count == b.Count && a.Zip(b).All(pair => Math.Abs(pair.First.Left - pair.Second.Left) <= ShelfSteadyTolerance && Math.Abs(pair.First.Top - pair.Second.Top) <= ShelfSteadyTolerance
			&& Math.Abs(pair.First.Width - pair.Second.Width) <= ShelfSteadyTolerance && Math.Abs(pair.First.Height - pair.Second.Height) <= ShelfSteadyTolerance);

	private static (int Items, int Span, double Gap, bool Rtl, IReadOnlyList<CoverFrame> Frames)? ReadShelfFrames(GalleryPage gallery)
	{
		if (gallery.DebugShelfLayout() is not { } layout || NativeCoverFrames(layout.List) is not { } frames)
		{
			return null;
		}

		return (layout.SourceIds.Count, layout.Span, layout.Gap, gallery.FlowDirection == FlowDirection.RightToLeft, frames);
	}

	// The cells the native list has attached now, as the list itself holds them (dp). Android: the RecyclerView's children (their bounds leave out the decoration's insets, so a gap is what the decoration left between two bounds);
	// iOS: the UICollectionView's visible cells (points). The Windows head has no native list and reports none. ShelfScroller reaches the same two lists.
#if ANDROID
	private static IReadOnlyList<CoverFrame>? NativeCoverFrames(CollectionView list)
	{
		if (list.Handler?.PlatformView is not AndroidX.RecyclerView.Widget.RecyclerView recycler)
		{
			return null;
		}

		double density = DeviceDisplay.Current.MainDisplayInfo.Density;
		List<CoverFrame> frames = [];
		for (int i = 0; i < recycler.ChildCount; i++)
		{
			Android.Views.View? child = recycler.GetChildAt(i);
			if (child is not null && recycler.GetChildAdapterPosition(child) >= 0)
			{
				frames.Add(new CoverFrame(child.Left / density, child.Top / density, child.Width / density, child.Height / density));
			}
		}

		return frames;
	}
#elif IOS
	private static IReadOnlyList<CoverFrame>? NativeCoverFrames(CollectionView list)
	{
		UIKit.UICollectionView? collection = FindCollectionView(list.Handler?.PlatformView as UIKit.UIView);
		return collection?.VisibleCells.Select(cell => new CoverFrame(cell.Frame.X, cell.Frame.Y, cell.Frame.Width, cell.Frame.Height)).ToList();
	}

	private static UIKit.UICollectionView? FindCollectionView(UIKit.UIView? view)
	{
		if (view is UIKit.UICollectionView found)
		{
			return found;
		}

		foreach (UIKit.UIView child in view?.Subviews ?? [])
		{
			if (FindCollectionView(child) is { } inner)
			{
				return inner;
			}
		}

		return null;
	}
#else
	private static IReadOnlyList<CoverFrame>? NativeCoverFrames(CollectionView list) => null;
#endif

	// Rows top to bottom: a cover starts a new row when its top is more than half a cover below the first top of the row.
	private static List<List<CoverFrame>> RowsOf(IReadOnlyList<CoverFrame> frames)
	{
		List<List<CoverFrame>> rows = [];
		foreach (CoverFrame frame in frames.OrderBy(f => f.Top).ThenBy(f => f.Left))
		{
			if (rows.Count > 0 && frame.Top - rows[^1][0].Top <= frame.Height / 2)
			{
				rows[^1].Add(frame);
			}
			else
			{
				rows.Add([frame]);
			}
		}

		return rows;
	}

	/// <summary>The rule of the shelf-columns verdict, pure: null when the covers are in line, else what is wrong. Needs two rows; every cover has the first cover's width; every cover of a column has the first one's left edge
	/// (a last row that is not full holds the first columns, or in a right-to-left shelf the last ones); every gap between neighbours in a row is <paramref name="gap"/>. All within 1 dp.</summary>
	internal static string? JudgeShelfColumns(IReadOnlyList<CoverFrame> frames, double gap, int span, bool rtl)
	{
		List<List<CoverFrame>> rows = RowsOf(frames);
		if (rows.Count < 2)
		{
			return $"fewer than two rows ({rows.Count}, {frames.Count} covers)";
		}

		double width = frames[0].Width;
		if (frames.FirstOrDefault(f => Math.Abs(f.Width - width) > ShelfColumnTolerance) is { Width: > 0 } odd)
		{
			return FormattableString.Invariant($"covers differ in width: {width:0.#} and {odd.Width:0.#}");
		}

		Dictionary<int, List<double>> lefts = [];
		for (int r = 0; r < rows.Count; r++)
		{
			List<CoverFrame> row = [.. rows[r].OrderBy(f => f.Left)];
			if (row.Count > span)
			{
				return $"row {r + 1} holds {row.Count} covers for {span} columns";
			}

			for (int i = 0; i < row.Count; i++)
			{
				int column = rtl ? span - row.Count + i : i;
				if (!lefts.TryGetValue(column, out List<double>? edges))
				{
					lefts[column] = edges = [];
				}

				edges.Add(row[i].Left);
				if (i > 0 && Math.Abs(row[i].Left - (row[i - 1].Left + row[i - 1].Width) - gap) > ShelfColumnTolerance)
				{
					return FormattableString.Invariant($"gap in row {r + 1} is {row[i].Left - (row[i - 1].Left + row[i - 1].Width):0.#}, wanted {gap:0.#}");
				}
			}
		}

		foreach ((int column, List<double> edges) in lefts.OrderBy(pair => pair.Key))
		{
			if (edges.Max() - edges.Min() > ShelfColumnTolerance)
			{
				return FormattableString.Invariant($"column {column + 1} left edges differ: {edges.Min():0.#} to {edges.Max():0.#}");
			}
		}

		return null;
	}
}
#endif
