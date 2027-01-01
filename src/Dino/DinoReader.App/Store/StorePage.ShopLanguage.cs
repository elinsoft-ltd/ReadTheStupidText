using DinoReader.Core;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 698 part B (boards 1, 2, 4 and 5): the story-language button at the right of the header on the shop home, All books, the book page and (Slice 776) the search and author pages. It lists every story language of the family (two or more), a pick goes through
// StoryLanguages.SetPick and its PickChanged event redraws every shop page and the shelf (RedrawForStoryLanguage). The rules are Core's (LanguagePick.ShopButtonShown, ShopStoryLanguage.PickToSave).
public partial class StorePage
{
	private const double ShopMenuGap = 6;
	private const double ShopButtonTop = 14;

	private StoryLanguageButton _homeLanguage = null!;
	private StoryLanguageButton _allBooksLanguage = null!;
	private StoryLanguageButton _bookLanguage = null!;
	private StoryLanguageButton _searchLanguage = null!;
	private StoryLanguageButton _authorLanguage = null!;
	private StoryLanguageButton? _authorPickLanguage; // made with the writers' list, on its first opening (StorePage.AuthorPick.cs)

	// Built once by the constructor: one button per page, each placed in its own header (the pages are separate overlays, so none can be shared).
	private void BuildShopLanguageButtons()
	{
		_homeLanguage = NewShopLanguageButton("StoreLanguageHome", UsageDetail.ShopWhereHome);
		Grid.SetColumn(_homeLanguage, 2);
		MemberBadgeRow.Children.Add(_homeLanguage);
		_allBooksLanguage = NewShopLanguageButton("StoreLanguageAllBooks", UsageDetail.ShopWhereAllBooks);
		Grid.SetColumn(_allBooksLanguage, 2);
		AllBooksHeader.Children.Add(_allBooksLanguage);
		_bookLanguage = NewShopLanguageButton("StoreLanguageBookPage", UsageDetail.ShopWhereBookPage);
		PlaceBookLanguage(TwoPanes); // here too: a phone keeps its first sizes, so ApplyPanes never runs there
		_bookLanguage.VerticalOptions = LayoutOptions.Start;
		BookPage.Children.Add(_bookLanguage);
		_searchLanguage = NewShopLanguageButton("StoreLanguageSearch", UsageDetail.ShopWhereSearch);
		Grid.SetColumn(_searchLanguage, 2);
		SearchHeader.Children.Add(_searchLanguage);
		_authorLanguage = NewShopLanguageButton("StoreLanguageAuthor", UsageDetail.ShopWhereAuthor);
		Grid.SetColumn(_authorLanguage, 2);
		AuthorHeader.Children.Add(_authorLanguage);
		MemberBadge.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(VisualElement.IsVisible))
			{
				ApplyShopLanguageButtons();
			}
		};
		ApplyShopLanguageButtons();
	}

	private StoryLanguageButton NewShopLanguageButton(string automationId, string where)
	{
		var button = new StoryLanguageButton(44, () => ChooseShopLanguageAsync(where)) { AutomationId = automationId, IsVisible = false };
		button.SetShop();
		return button;
	}

	// The buttons show with two or more story languages and name the one the shop is in; the home's first line shows when either the member badge or the button is there.
	private void ApplyShopLanguageButtons()
	{
		IReadOnlyList<string> all = StoryLanguages.Current().All;
		bool shown = LanguagePick.ShopButtonShown(all);
		string current = StoryLanguages.Pick();
		foreach (StoryLanguageButton button in new[] { _allBooksLanguage, _bookLanguage, _searchLanguage, _authorLanguage, _authorPickLanguage }.OfType<StoryLanguageButton>())
		{
			button.IsVisible = shown;
			button.SetLanguage(current);
		}

		_homeLanguage.SetLanguage(current);
		_homeLanguage.IsVisible = HeaderLanguage.StoreHomeOwnButton(TwoPanes, all); // the gallery header's one button is the home's wherever the header shows; this one is only for two panes
		MemberBadgeRow.IsVisible = _homeLanguage.IsVisible || MemberBadge.IsVisible;
	}

	private Task ChooseShopLanguageAsync(string where) => ChooseShopLanguageAsync(where, StoreRoot, ShopButtonOf(where));

	/// <summary>Slice 698 B1: the gallery header's button is the shop's on the Store home; its tap runs the shop's own pick (menu, count, save) over the gallery's root.</summary>
	public Task ChooseHeaderLanguageAsync(Grid host, StoryLanguageButton button) => ChooseShopLanguageAsync(UsageDetail.ShopWhereHome, host, button);

	private async Task ChooseShopLanguageAsync(string where, Grid host, StoryLanguageButton button)
	{
		UiUsage.Tap(UiControls.Language); // Slice 352: the story-language button, counted as a press
		await _busy.RunAsync(() => PickShopLanguageAsync(where, host, button));
	}

	private async Task PickShopLanguageAsync(string where, Grid host, StoryLanguageButton button)
	{
		string current = StoryLanguages.Pick();
		button.SetOpen(true);
		string? picked = await StoryLanguageMenu.PickAsync(host, button, StoryLanguages.Current().All, current, ShopMenuGap, shop: true);
		button.SetOpen(false);
		if (ShopStoryLanguage.PickToSave(current, picked) is not { } language)
		{
			if (picked is null)
			{
				RecordShopLanguagePick(where, UsageDetail.ShopCancelled, current); // the list was closed with no pick
			}

			return;
		}

		StoryLanguages.SetPick(language); // raises PickChanged: every open shop page and the shelf are drawn again
		RecordShopLanguagePick(where, UsageDetail.ShopSaved, language);
		_usage.RecordGeneral(UsageEventName.StoryLanguageSwitched, language);
	}

	private StoryLanguageButton ShopButtonOf(string where) => where switch
	{
		UsageDetail.ShopWhereAllBooks => _allBooksLanguage,
		UsageDetail.ShopWhereBookPage => _bookLanguage,
		UsageDetail.ShopWhereSearch => _searchLanguage,
		UsageDetail.ShopWhereAuthor => _authorLanguage,
		UsageDetail.ShopWhereAuthorPick => _authorPickLanguage!, // only its own tap asks for it
		_ => _homeLanguage,
	};

	private void RecordShopLanguagePick(string where, string outcome, string language) =>
		_usage.RecordGeneral(UsageEventName.ShopLanguagePick, language, UsageDetail.ShopLanguagePick(where, outcome));
}
