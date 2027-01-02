using System.ComponentModel;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;

namespace DinoReader;

/// <summary>
/// Slice 828: what the device knows for the one-time message (<see cref="ChangesMessage"/> holds the rules). It is the unlock queue's <see cref="UnlockQueueStep.Message"/>: <see cref="IsReady"/> answers at once, from what is
/// already in memory, and <see cref="BuildAsync"/> fetches the covers and the price once the unlock's place is taken.
/// </summary>
internal static class ChangesMessageHost
{
	private const string InstallKey = "dino.changes.install";
	private const string ShownKey = "dino.changes.shown";
	private static readonly TimeSpan CoverLimit = TimeSpan.FromSeconds(3); // a kept book that left the shelf fetches its cover; without an answer by then its flat colour shows

#if DINO_TEST_BOOKS
	/// <summary>Test builds only: the family has no books at all.</summary>
	internal static bool NoBooksForTest { get; set; }

	/// <summary>Test builds only: no price is known, also when an earlier run left saved ones.</summary>
	internal static bool NoPriceForTest { get; set; }

	/// <summary>Test builds only (the <c>changes-message</c> hook): writes the two marks straight.</summary>
	internal static void SeedForTest(bool hadTheApp, bool shown)
	{
		Preferences.Default.Set(InstallKey, ChangesMessage.InstallMark(stored: null, languageChosen: hadTheApp));
		Preferences.Default.Set(ShownKey, shown);
	}
#endif

	/// <summary>Called once at the app's start, before anything can store a language: writes the "had the app before" mark the first time and never again.</summary>
	public static void WriteInstallMark(bool languageChosen)
	{
		string? stored = Preferences.Default.Get(InstallKey, (string?)null);
		string mark = ChangesMessage.InstallMark(stored, languageChosen);
		if (mark != stored)
		{
			Preferences.Default.Set(InstallKey, mark);
			Log($"install mark={mark}");
		}
	}

	public static void MarkShown() => Preferences.Default.Set(ShownKey, true);

	/// <summary>True when the message may take this unlock; asked of the shelf that is on screen.</summary>
	public static bool IsReady() => PlanNow(ShelfOnScreen()) is not null;

	internal static ChangesMessageState StateNow() => ChangesMessage.StateOf(FactsNow(ShelfOnScreen()));

	private static ChangesMessagePlan? PlanNow(IReadOnlyList<Story> shelf)
	{
		ChangesMessageFacts facts = FactsNow(shelf);
		ChangesMessageState state = ChangesMessage.StateOf(facts);
		if (state is not (ChangesMessageState.Ready or ChangesMessageState.NewInstall or ChangesMessageState.AlreadyShown))
		{
			Log($"waits {state}");
		}

		return ChangesMessage.Plan(facts);
	}

	private static IReadOnlyList<Story> ShelfOnScreen() =>
		Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page is NavigationPage nav && nav.Navigation.NavigationStack.LastOrDefault() is GalleryPage gallery ? gallery.ShelfStories : [];

	private static ChangesMessageFacts FactsNow(IReadOnlyList<Story> shelf)
	{
		StoreClient store = Store();
		BookSales sales = store.Sales;
		bool live = ChangesMessage.FreeListLive(store.LiveListingRead, id => store.ListedItem(id) is { } item && BookAccess.IsSold(sales.SwitchKnownOn, item));
		return new ChangesMessageFacts(
			ChangesMessage.AgeOf(Preferences.Default.Get(InstallKey, (string?)null)),
			Preferences.Default.Get(ShownKey, false),
			TourSession.IsPending,
			live,
			sales.SubscriptionActive,
			HasNoBooks() ? [] : KeptBooks(store, shelf),
			HasNoBooks() ? [] : [.. shelf.Where(story => !KeptFreeBooks.IsListed(story.SourceId) && !sales.IsLocked(story)).Select(story => story.Id)]);
	}

	private static bool HasNoBooks()
	{
#if DINO_TEST_BOOKS
		return NoBooksForTest;
#else
		return false;
#endif
	}

	// The family's own old free books: first the ones on the shelf, then the ones taken off it that the phone still keeps as theirs.
	private static IReadOnlyList<string> KeptBooks(StoreClient store, IReadOnlyList<Story> shelf)
	{
		bool onShelf(string id) => ShelfBook(shelf, id) is not null;
		return [.. KeptFreeBooks.Ids.Where(id => store.Sales.IsKept(id, onShelf(id)) && (onShelf(id) || store.ListedItem(id) is not null)).OrderByDescending(onShelf)];
	}

	private static Story? ShelfBook(IReadOnlyList<Story> shelf, string storeId) =>
		shelf.FirstOrDefault(story => string.Equals(story.SourceId, storeId, StringComparison.OrdinalIgnoreCase));

	/// <summary>The covers and the price of the message that is due now; null when it is not due any more.</summary>
	public static async Task<ChangesMessageContent?> BuildAsync(IReadOnlyList<Story> shelf, IStoryLibrary library)
	{
		if (PlanNow(shelf) is not { } plan)
		{
			return null;
		}

		using var limit = new CancellationTokenSource(CoverLimit);
		ChangesMessageCover?[] covers = await Task.WhenAll(plan.Covers.Take(ChangesMessage.MaxCovers).Select(id => CoverOfAsync(id, shelf, library, limit.Token)));
		IReadOnlyList<StoreItem> listed = (await Store().SavedListAsync())?.Items ?? [];
		string? price = ChangesMessage.PriceFor(plan.Version, listed, KnownPrices());
		return new ChangesMessageContent(plan.Version, [.. covers.OfType<ChangesMessageCover>()], price, plan.HasBackup);
	}

	// The prices the Store page shows: the store's own, or the last good ones the phone kept.
	private static IReadOnlyDictionary<string, string> KnownPrices()
	{
#if DINO_TEST_BOOKS
		if (NoPriceForTest)
		{
			return new Dictionary<string, string>();
		}
#endif
		return Store().Sales.Purchases.Snapshot.Prices;
	}

	private static async Task<ChangesMessageCover?> CoverOfAsync(string id, IReadOnlyList<Story> shelf, IStoryLibrary library, CancellationToken limit)
	{
		if ((ShelfBook(shelf, id) ?? shelf.FirstOrDefault(story => story.Id == id)) is { } story)
		{
			return new ChangesMessageCover(story.Title, CoverPalette.ColourAt(story.CoverColourIndex), library.TryResolveFile(story.Id, story.CoverImageFile));
		}

		return Store().ListedItem(id) is { } item ? new ChangesMessageCover(item.Title, CoverPalette.ColourAt(0), await FetchedCoverAsync(item, limit)) : null;
	}

	private static async Task<string?> FetchedCoverAsync(StoreItem item, CancellationToken limit)
	{
		try
		{
			return await Store().CoverPathAsync(item, limit).WaitAsync(limit);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the cover took too long; the book's flat colour with its title shows instead
			Log($"cover of {item.Id} took too long");
			return null;
		}
	}

	private static StoreClient Store() => IPlatformApplication.Current!.Services.GetRequiredService<StoreClient>();

	[System.Diagnostics.Conditional("DEBUG")]
	internal static void Log(string text)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ChangesMessage] {text}");
#endif
	}
}

/// <summary>Slice 828: the gallery shows the message over the shelf after an unlock whose place it took (<see cref="AfterFirstUnlock"/>).</summary>
public partial class GalleryPage
{
	/// <summary>Every story on the shelf as last built, the locked ones too.</summary>
	internal IReadOnlyList<Story> ShelfStories => _lastShelfStories;

	private async Task RunChangesMessageAsync()
	{
		if (_notifyAskOpen)
		{
			return;
		}

		_notifyAskOpen = true;
		try
		{
			if (await ChangesMessageHost.BuildAsync(ShelfStories, _library) is not { } content || !await ShelfIsFreeAsync())
			{
				ChangesMessageHost.Log("not shown, comes back at a later unlock");
				return;
			}

			ChangesMessageEnd? end = await MainThread.InvokeOnMainThreadAsync(() => ShowChangesMessageAsync(content));
			if (end == ChangesMessageEnd.Backup)
			{
				await MainThread.InvokeOnMainThreadAsync(OpenBackupAsync);
			}
		}
		finally
		{
			_notifyAskOpen = false;
		}
	}

	// How it ended, or null when the shelf locked before it could show. Once it is on screen it never comes back, whatever closes it.
	private async Task<ChangesMessageEnd?> ShowChangesMessageAsync(ChangesMessageContent content)
	{
		if (!_mode.IsGrownUp)
		{
			return null;
		}

		var closed = new TaskCompletionSource<ChangesMessageEnd>();
		var page = new ChangesMessagePage(content, end => closed.TrySetResult(end));
		void CloseOnLock(object? sender, PropertyChangedEventArgs e)
		{
			if (!_mode.IsGrownUp)
			{
				ForgetUnlock(); // the gallery is covered and does not hear this lock
				closed.TrySetResult(ChangesMessageEnd.Left);
			}
		}

		void CloseWhenRemoved(object? sender, ModalPoppedEventArgs e)
		{
			if (ReferenceEquals(e.Modal, page))
			{
				closed.TrySetResult(ChangesMessageEnd.Left); // something else took the page away (the update page, a language change)
			}
		}

		_mode.PropertyChanged += CloseOnLock;
		Microsoft.Maui.Controls.Application.Current!.ModalPopped += CloseWhenRemoved;
		try
		{
			await Navigation.PushModalAsync(page);
			ChangesMessageHost.MarkShown();
			UiUsage.ChangesMessage(ChangesMessageEnd.Shown, content.Version, content.Covers.Count, content.Price is not null);
			ChangesMessageHost.Log($"shown version={ChangesMessage.Wire(content.Version)} covers={content.Covers.Count} price={content.Price ?? "none"} backup={content.HasBackup}");
			ChangesMessageEnd end = await closed.Task;
			UiUsage.ChangesMessage(end, content.Version, content.Covers.Count, content.Price is not null);
			ChangesMessageHost.Log($"closed end={ChangesMessage.Wire(end)}");
			if (Navigation.ModalStack.Contains(page))
			{
				await Navigation.PopModalAsync();
			}

			return end;
		}
		finally
		{
			_mode.PropertyChanged -= CloseOnLock;
			Microsoft.Maui.Controls.Application.Current!.ModalPopped -= CloseWhenRemoved;
		}
	}

	// "Make a backup": straight to the Backup page on the Settings tab, inside the same unlock.
	private Task OpenBackupAsync()
	{
		if (!_mode.IsGrownUp)
		{
			return Task.CompletedTask; // locked while the message closed
		}

		var settings = (SettingsTab)TabViewOf(CornerTab.Settings);
		_mode.SelectTab(CornerTab.Settings);
		return settings.OpenBackupAsync();
	}
}
