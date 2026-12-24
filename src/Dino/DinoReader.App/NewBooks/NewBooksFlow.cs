using System.Diagnostics;
using DinoReader.Core;
#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;
#endif

namespace DinoReader;

/// <summary>
/// Slice 470 items 5 and 6: when the "new books" takeover shows and where its taps go. <see cref="ShowOnColdStartAsync"/> runs once per cold start after the config fetch: with new books and the 7-day wait over, the takeover goes over the
/// kids' shelf and saves when it was shown. <see cref="ShowSinceAsync"/> is the entry point for a notification tap (Slice 471): it ignores the wait and the saved times, and still saves the time it was shown. The main button, a cover and the "+N"
/// tile ask for the grown-up lock; a pass leaves the books for the Store's "Just arrived" group and opens the Store, a failed or cancelled gate leaves the takeover up. "Back to books" pops to the shelf with no lock.
/// </summary>
internal sealed class NewBooksFlow(StoreClient store, GrownUpGate gate, GrownUpMode mode)
{
	internal static PreferencesNewBooksTimes Times { get; } = new();

	// Static (Slice 470 push, review skip #1): the cold-start path and a notification tap each build their own flow, and only one takeover may be up at a time.
	private static bool _showing;

	/// <summary>True while a takeover is on screen (a notification tap then has nothing to add).</summary>
	internal static bool IsShowing => _showing;

	/// <summary>Slice 712: the counter the pop-up's count goes to; set once by the app, null before (a count with no counter is skipped).</summary>
	internal static UsageCounter? Usage { get; set; }

	/// <summary>First launch of this version: the visit time is now, so no book already in the Store shows as new (a new install and an update alike).</summary>
	public static void Migrate()
	{
		if (NewBooksRules.Migrate(Times, DateTimeOffset.UtcNow))
		{
			Log("migrated visit=now");
		}
	}

	/// <summary>The Store drew its list: every book in it counts as seen. It does not restart the 7 days. Never called for an offline or failed list.</summary>
	public static void RecordStoreVisit(IReadOnlyList<StoreItem> listed)
	{
#if DEBUG
		listed = DinoReader.Testing.NewBooksTestCatalogue.Apply(listed); // the same fake release times the takeover used
#endif
		NewBooksRules.RecordStoreVisit(Times, listed);
	}

	/// <summary>The cold-start check. Nothing shows without new books, inside the wait, on a forced-update screen, off the shelf, or when the catalogue cannot be fetched.</summary>
	public async Task ShowOnColdStartAsync(NavigationPage? navigation, bool updateRequired)
	{
		DateTimeOffset now = DateTimeOffset.UtcNow;
		if (updateRequired || !OnShelf(navigation))
		{
			Log("skipped not-on-shelf");
			return;
		}

		if (NewBooksPushRouter.TapPending)
		{
			Log("skipped tap-pending"); // a notification tap is on its way to the takeover for the books it announced
			return;
		}

		if (!NewBooksRules.WaitOver(Times, now))
		{
			Log("skipped wait");
			return;
		}

		IReadOnlyList<StoreItem>? items = await ListAsync();
		if (items is null)
		{
			Log("skipped no-catalogue");
			return;
		}

		IReadOnlyList<StoreItem> books = NewBooksRules.DueOnColdStart(items, Times, now);
		await ShowAsync(navigation, books, UsageDetail.NewBooksFromStart);
	}

	/// <summary>The notification tap's entry point (Slice 471): the takeover for every book released after <paramref name="since"/>, whatever the saved times and the wait say; it saves the time it was shown (the 7 days restart).</summary>
	public async Task<bool> ShowSinceAsync(NavigationPage? navigation, DateTimeOffset since)
	{
		if (!OnShelf(navigation) || await ListAsync() is not { } items)
		{
			Log("skipped since not-ready");
			return false;
		}

		return await ShowAsync(navigation, NewBooksRules.Since(items, since), UsageDetail.NewBooksFromNotification);
	}

	internal static bool OnShelf(NavigationPage? navigation) =>
		navigation is { CurrentPage: GalleryPage } && navigation.Navigation.ModalStack.Count == 0;

	// The catalogue of the Store, or null when it cannot be reached: a failed fetch shows nothing.
	private async Task<IReadOnlyList<StoreItem>?> ListAsync()
	{
		StoreListing listing = await store.ListAsync(CancellationToken.None);
		if (listing.Status != StoreLoadStatus.Ok)
		{
			return null;
		}

#if DEBUG
		return DinoReader.Testing.NewBooksTestCatalogue.Apply(listing.Items); // the Debug hook may stamp release times on the real books
#else
		return listing.Items;
#endif
	}

	private async Task<bool> ShowAsync(NavigationPage? navigation, IReadOnlyList<StoreItem> books, string from)
	{
		if (_showing || books.Count == 0 || !OnShelf(navigation))
		{
			Log($"skipped books={books.Count} showing={_showing}");
			return false;
		}

		_showing = true;
		NewBooksSlots slots = NewBooksRules.Slots(books);
		NewBooksPage? page = null;
		page = new NewBooksPage(slots, firstId => OpenStoreAsync(page!, books, firstId), () => BackAsync(page!), item => store.CoverPathAsync(item, CancellationToken.None));
		Application.Current!.ModalPopped += OnPopped;
		try
		{
			await navigation!.Navigation.PushModalAsync(page, animated: false);
		}
		catch (Exception ex)
		{
			// no-fallback: the takeover never appeared, so nothing counts as shown (no saved time, the 7 days do not restart) and the next cold start tries again (Slice 470 review #5)
			Application.Current!.ModalPopped -= OnPopped;
			_showing = false;
			Log($"push failed {ex.GetType().Name}");
			return false;
		}

		NewBooksRules.RecordShown(Times, books, DateTimeOffset.UtcNow); // saved only once the takeover is on screen
		Log($"shown covers={slots.Covers.Count} more={slots.MoreCount} total={slots.Total}");
		CountShown(from, slots.Total);
		return true;

		void OnPopped(object? sender, ModalPoppedEventArgs e)
		{
			if (!ReferenceEquals(e.Modal, page))
			{
				return;
			}

			Application.Current!.ModalPopped -= OnPopped;
			_showing = false;
		}
	}

	// Slice 712: one count per pop-up that really opened, with how many books it held; a failed count never stops the pop-up.
	private static void CountShown(string from, int total)
	{
		try
		{
			Usage?.RecordGeneral(UsageEventName.NewBooksShown, LanguageChoice.Current(), from, count: total);
			Log($"count new_books_shown from={from} count={total}");
		}
		catch (Exception ex)
		{
			// no-fallback: a failed usage count must never stop the pop-up that is already on screen (Slice 712)
			Log($"count failed {ex.GetType().Name}");
		}
	}

	private async Task OpenStoreAsync(NewBooksPage page, IReadOnlyList<StoreItem> books, string? firstId)
	{
		if (!await gate.RequestAsync(page.Navigation))
		{
			Log("gate stayed");
			return;
		}

		NewBooksHandOff.Set(books, firstId); // before the shelf is back, so the Store's first appearance finds it
		await page.Navigation.PopModalAsync(animated: false);
		mode.Enter();
		mode.SelectTab(CornerTab.Store);
		Log($"store opened first={firstId ?? "none"} books={books.Count}");
	}

	private static async Task BackAsync(NewBooksPage page)
	{
		await page.Navigation.PopModalAsync(animated: false);
		Log("back");
	}

	// Debug-only log marker (the device check reads which path ran); a release build compiles the call away.
	[Conditional("DEBUG")]
	internal static void Log(string text)
	{
#if DEBUG
		TestHookLog.Write($"[NewBooks] {text}");
#endif
	}
}
