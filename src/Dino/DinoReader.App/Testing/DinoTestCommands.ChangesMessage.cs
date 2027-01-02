#if DINO_TEST_BOOKS
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
#if WINDOWS
using Sirous.Reading.Application.Settings;
#endif
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader.Testing;

/// <summary>
/// Slice 828 (test builds only): <c>changes-message mode=&lt;case&gt;</c> puts the phone in one case of the one-time message, so the next unlock shows it (or does not). It turns the pretend store on with the old free books for sale at
/// <see cref="Price"/> and reads its list, so the app's own rules decide. Every mode clears the "already shown" mark. Cases:
/// <c>free</c> (kept old free books), <c>other</c> (none of them, other books on the shelf), <c>none</c> (no books at all), <c>plus</c> and <c>plus-other</c> (a member, with and without kept ones), <c>new</c> (a new install),
/// <c>not-live</c> (the list still gives the old free books away), <c>no-price</c> (<c>free</c> with no price known), and <c>state</c>, which changes nothing and says what the message would do now. Outcome:
/// <c>HOOK changes-message ok &lt;mode&gt; state=&lt;Ready|NewInstall|AlreadyShown|TourPending|ListNotLive|NoBooks&gt;</c> (the state counts the shelf only while the gallery is on screen) or <c>failed ...</c>. Reached by an Android launch argument or
/// broadcast, an iOS <c>dino-test://changes-message?mode=free</c>, and on Windows (also the Release test package) by writing the mode into <c>changes-message.request</c> in the app's data folder, which also takes <c>lang-fa</c>, <c>lang-en</c> and <c>unlock</c>.
/// </summary>
internal static class ChangesMessageHook
{
	private const string Name = "changes-message";
	private const string ModeFree = "free";
	private const string ModeOther = "other";
	private const string ModeNone = "none";
	private const string ModePlus = "plus";
	private const string ModePlusOther = "plus-other";
	private const string ModeNew = "new";
	private const string ModeNotLive = "not-live";
	private const string ModeNoPrice = "no-price";
	private const string ModeState = "state";
	private const string Price = "£1.99";
	private const string OldFreeStems = "gingerbread-man,three-little-pigs"; // the test store's two books that are on KeptFreeBooks
	private static readonly string[] Modes = [ModeFree, ModeOther, ModeNone, ModePlus, ModePlusOther, ModeNew, ModeNotLive, ModeNoPrice, ModeState];

	/// <summary>Called once from the app's start.</summary>
	internal static void Install()
	{
#if DEBUG
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands; // the mode= launch key is already one the app passes on
		TestHookDispatcher.AppCommands = command => command.Name == Name ? Begin(command.Get("mode", string.Empty)) : previous?.Invoke(command);
#endif
#if WINDOWS
		_ = BackgroundWork.Run(FallbackArea.Ui, () => Task.Run(WatchAsync)); // off the UI thread for as long as the app runs
#endif
	}

#if DEBUG
	private static string Begin(string mode)
	{
		_ = BackgroundWork.Run(FallbackArea.Ui, () => RunAsync(mode, text => TestHookLog.Write($"HOOK {text}"))); // RunAsync catches everything itself and logs it
		return "started";
	}
#endif

	private static async Task RunAsync(string mode, Action<string> log)
	{
		try
		{
			if (!Modes.Contains(mode))
			{
				log($"{Name} failed bad mode {mode}");
				return;
			}

			if (mode != ModeState)
			{
				await SeedAsync(mode);
			}

			ChangesMessageState state = await MainThread.InvokeOnMainThreadAsync(ChangesMessageHost.StateNow); // reads the page on screen
			log($"{Name} ok {mode} state={state}");
		}
		catch (Exception ex)
		{
			// no-fallback: test-only hook; the fault is its outcome
			log($"{Name} failed {ex.GetType().Name}: {ex.Message.ReplaceLineEndings(" ")}");
		}
	}

	private static async Task SeedAsync(string mode)
	{
		ChangesMessageHost.NoBooksForTest = mode == ModeNone;
		ChangesMessageHost.NoPriceForTest = mode == ModeNoPrice;
		ChangesMessageHost.SeedForTest(hadTheApp: mode != ModeNew, shown: false);
		SubscriptionStore records = IPlatformApplication.Current!.Services.GetRequiredService<BookSales>().Purchases.Subscription;
		foreach (string stem in OldFreeStems.Split(','))
		{
			StoreItem book = await TestStore.FindAsync(stem) ?? throw new InvalidOperationException($"no test book {stem}");
			records.ForgetUnlock(book.Id);
			records.RecordUnlock(book.Id, mode is ModeOther or ModePlusOther ? BookUnlock.FromBefore : BookUnlock.Free); // FromBefore: the book is not the family's own free one
		}

		string paid = mode == ModeNotLive ? string.Empty : OldFreeStems;
		string member = mode is ModePlus or ModePlusOther ? "active" : "none";
		string outcome = await StoreFakeHook.ApplyAsync($"paid={paid} state={member} price={Price}"); // turns the pretend store on and reads its list, as the store page does
		if (!outcome.StartsWith("ok", StringComparison.Ordinal))
		{
			throw new InvalidOperationException(outcome);
		}
	}

#if WINDOWS
	private const string ModeUnlock = "unlock";
	private const string LanguagePrefix = "lang-";
	private const string RequestFile = "changes-message.request";
	private const int PollMilliseconds = 500;

	// The Release test package has no hook dispatcher: the VM check writes the mode into the request file, as for the other request hooks (FullShelfRequest).
	private static async Task WatchAsync()
	{
		while (true)
		{
			await Task.Delay(PollMilliseconds);
			if (IPlatformApplication.Current?.Services is not null && TakeRequest() is { } mode)
			{
				await ServeAsync(mode);
			}
		}
	}

	private static async Task ServeAsync(string mode)
	{
		if (mode != ModeUnlock && !mode.StartsWith(LanguagePrefix, StringComparison.Ordinal))
		{
			await RunAsync(mode, text => WindowTrace.Write($"HOOK {text}"));
			return;
		}

		try
		{
			await MainThread.InvokeOnMainThreadAsync(() => UnlockOrSpeak(mode));
			WindowTrace.Write($"HOOK {Name} ok {mode}");
		}
		catch (Exception ex)
		{
			// no-fallback: test-only hook; the fault is its outcome
			WindowTrace.Write($"HOOK {Name} failed {mode} {ex.GetType().Name}");
		}
	}

	// The Persian part of the VM check: "lang-fa" puts the app in that language, "unlock" opens the shelf as a passed gate does (the check's gate helper reads English only).
	private static void UnlockOrSpeak(string mode)
	{
		IServiceProvider services = IPlatformApplication.Current!.Services;
		if (mode == ModeUnlock)
		{
			services.GetRequiredService<GrownUpMode>().Enter();
			return;
		}

		LanguageChoice.Apply(mode[LanguagePrefix.Length..], services.GetRequiredService<ISettingsStore>());
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).RebuildRoot();
	}

	private static string? TakeRequest()
	{
		try
		{
			string path = Path.Combine(FileSystem.AppDataDirectory, RequestFile);
			string text = File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
			if (text.Length == 0)
			{
				return null; // none, or created and not written yet
			}

			File.Delete(path);
			return text;
		}
		catch (IOException)
		{
			// no-fallback: test-only watcher; a locked request file is tried again on the next poll
			return null;
		}
	}
#endif
}
#endif
