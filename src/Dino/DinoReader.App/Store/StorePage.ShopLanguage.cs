using DinoReader.Core;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 698 part B (boards 1, 2, 4 and 5): the story-language button at the right of the header on the shop home, All books and the book page. It lists every story language of the family (two or more), a pick goes through
// StoryLanguages.SetPick and its PickChanged event redraws every shop page and the shelf (RedrawForStoryLanguage). The rules are Core's (LanguagePick.ShopButtonShown, ShopStoryLanguage.PickToSave).
public partial class StorePage
{
	private const double ShopMenuGap = 6;
	private const double ShopButtonTop = 14;
	private const double ShopButtonSide = 18;

	private StoryLanguageButton _homeLanguage = null!;
	private StoryLanguageButton _allBooksLanguage = null!;
	private StoryLanguageButton _bookLanguage = null!;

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
		_bookLanguage.Margin = new Thickness(0, ShopButtonTop, ShopButtonSide, 0);
		_bookLanguage.VerticalOptions = LayoutOptions.Start;
		BookPage.Children.Add(_bookLanguage);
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
		bool shown = LanguagePick.ShopButtonShown(StoryLanguages.Current().All);
		string current = StoryLanguages.Pick();
		foreach (StoryLanguageButton button in new[] { _homeLanguage, _allBooksLanguage, _bookLanguage })
		{
			button.IsVisible = shown;
			button.SetLanguage(current);
		}

		MemberBadgeRow.IsVisible = shown || MemberBadge.IsVisible;
	}

	private async Task ChooseShopLanguageAsync(string where)
	{
		UiUsage.Tap(UiControls.Language); // Slice 352: the story-language button, counted as a press
		await _busy.RunAsync(() => PickShopLanguageAsync(where));
	}

	private async Task PickShopLanguageAsync(string where)
	{
		StoryLanguageButton button = ShopButtonOf(where);
		string current = StoryLanguages.Pick();
		button.SetOpen(true);
		string? picked = await StoryLanguageMenu.PickAsync(StoreRoot, button, StoryLanguages.Current().All, current, ShopMenuGap);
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
		_ => _homeLanguage,
	};

	private void RecordShopLanguagePick(string where, string outcome, string language) =>
		_usage.RecordGeneral(UsageEventName.ShopLanguagePick, language, UsageDetail.ShopLanguagePick(where, outcome));
}
