using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

// Slice 776 part C (boards Filters, AuthorPick): the Author row of the filter sheet and the searchable list of writers it opens. The list is Core's StoreFilter.AuthorPick (every writer once, A to Z by the name in the shop's story language, found by a name
// in any of the user's story languages or by the original name, "Traditional" never listed); this file only draws it. The list lies over the filter sheet, and Back, Esc and its back button close only the list, as the search and author pages do.
public partial class StorePage
{
	private const double AuthorRowHeight = 52;
	private const double AuthorRowRadius = 16;
	private const double PickIconCircle = 40;
	private const double PickSearchHeight = 48;
	private static readonly Color AuthorRowEdge = Color.FromArgb("#d9cfbb");

	private Grid? _authorPick;
	private BorderlessEntry? _authorPickEntry;
	private VerticalStackLayout? _authorPickList;
	private View? _authorPickClear;
	private Label? _authorRowLabel;
	private Button? _authorRowPress;
	private bool _authorPickOpen;

	/// <summary>The writer's name in the shop's story language (else the original), as every chip, line and list of the filters shows it.</summary>
	private string ShownWriter(string writer) =>
		StoreSearch.NameIn(_allRows.Select(row => row.Item).Where(item => StoreFilter.HasWriter(item, writer)), writer, StoryLanguages.ShopContentLanguage());

	private string AuthorRowText() => _selection.Writer is { } writer ? ShownWriter(writer) : AppResources.StoreHome_AnyAuthor;

	// The one Author row of the sheet and the panel (board Filters): 52 high, a person icon, "Any author" or the picked name, a chevron. The whole row is the button.
	private View NewAuthorRow(bool panel)
	{
		var icon = NewPickPath(PersonPath, Link, 20, 2.2);
		_authorRowLabel = new Label { Text = AuthorRowText(), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Ink, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
		var chevron = NewPickPath(ChevronPath, Quiet, 18, 2.2);
		var line = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 10, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		line.Add(icon, 0);
		line.Add(_authorRowLabel, 1);
		line.Add(chevron, 2);
		var row = new Border { HeightRequest = AuthorRowHeight, Padding = new Thickness(14, 0), BackgroundColor = Colors.White, Stroke = AuthorRowEdge, StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = AuthorRowRadius }, Content = line };
		var press = new Button { AutomationId = (panel ? "FilterPanel" : "FilterSheet") + "Author", Style = (Style)Resources["CardPressButton"], CornerRadius = (int)AuthorRowRadius };
		_authorRowPress = press; // only the sheet or the panel is filled at a time
		SemanticProperties.SetDescription(press, AuthorRowSpoken());
		press.Clicked += (_, _) => OpenAuthorPick(panel); // no-tap-count: OpenAuthorPick counts author_pick_shown, and the pick is counted as filter_applied (author) in ChangeSelection
		return new Grid { Children = { row, press } };
	}

	private static Microsoft.Maui.Controls.Shapes.Path NewPickPath(string data, Color color, double size, double stroke) => new()
	{
		Data = (Geometry?)new PathGeometryConverter().ConvertFromInvariantString(data),
		Stroke = color,
		StrokeThickness = stroke,
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		Aspect = Stretch.Uniform,
		WidthRequest = size,
		HeightRequest = size,
		VerticalOptions = LayoutOptions.Center,
		InputTransparent = true,
	};

	private string AuthorRowSpoken() => AppResources.StoreHome_GroupAuthor.ToLower(AppResources.Culture) + ", " + AuthorRowText();

	// The sheet's row shows the name picked, and a screen reader says it; both follow the selection in place.
	private void RefreshAuthorRow()
	{
		if (_authorRowLabel is not null)
		{
			_authorRowLabel.Text = AuthorRowText();
		}

		if (_authorRowPress is not null)
		{
			SemanticProperties.SetDescription(_authorRowPress, AuthorRowSpoken());
		}
	}

	private void OpenAuthorPick(bool panel)
	{
		if (_authorPickOpen)
		{
			return;
		}

		EnsureAuthorPick();
		_authorPickOpen = true;
		_authorPickEntry!.Text = string.Empty;
		_authorPickClear!.IsVisible = false;
		ShowPage(_authorPick!);
		SyncCoveredPages(); // the sheet, All books and the home under the list leave the screen readers' and the keyboard's reach
		RenderAuthorPick();
		_usage.RecordGeneral(UsageEventName.AuthorPickShown, UsageEvent.NoLanguage, panel ? UsageDetail.AuthorPickFromPanel : UsageDetail.AuthorPickFromSheet);
	}

	/// <summary>Closes only the list; the filter sheet (or panel) stays as it was. <paramref name="left"/> says how it was left without a pick (<see cref="UsageDetail.AuthorPickLeft"/>), null after a pick.</summary>
	private void CloseAuthorPick(string? left)
	{
		if (!_authorPickOpen)
		{
			return;
		}

		_authorPickOpen = false;
		StoryLanguageMenu.DismissOpen(StoreRoot);
		HideAuthorPickKeyboard();
		if (_authorPick is not null)
		{
			_authorPick.IsVisible = false;
		}

		_authorPickList?.Children.Clear();
		SyncCoveredPages();
		if (left is not null)
		{
			_usage.RecordGeneral(UsageEventName.AuthorPickLeft, UsageEvent.NoLanguage, left);
		}
	}

	// The keyboard goes down with the list, or it stays over the filter sheet's Show button (Unfocus alone leaves it up on Android); asked before the list is hidden, while the entry still has its window.
	private void HideAuthorPickKeyboard()
	{
		if (_authorPickEntry is not { } entry)
		{
			return;
		}

		BackgroundWork.Run(FallbackArea.Store, () => entry.HideSoftInputAsync(CancellationToken.None), FallbackReason.StoreFailed);
		entry.Unfocus();
	}

	/// <summary>Back and Esc: the list closes first, the sheet under it stays. False when the list is not open.</summary>
	public bool HandleAuthorPickBack()
	{
		if (!_authorPickOpen)
		{
			return false;
		}

		if (!StoryLanguageMenu.DismissOpen(StoreRoot))
		{
			CloseAuthorPick(UsageDetail.AuthorPickLeftByBack);
		}

		return true;
	}

	// Built on the first opening and then kept (hidden): a header with Back and the title, the search field, the list.
	private void EnsureAuthorPick()
	{
		if (_authorPick is not null)
		{
			return;
		}

		_authorPick = new Grid { AutomationId = "StoreAuthorPickPage", RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)], BackgroundColor = Color.FromArgb("#FFF6E6"), IsVisible = false };
		Grid.SetRowSpan(_authorPick, 2);
		Grid.SetColumnSpan(_authorPick, 3);
		_authorPick.Add(NewAuthorPickHeader(), 0, 0);
		_authorPick.Add(NewAuthorPickField(), 0, 1);
		_authorPickList = new VerticalStackLayout { Padding = new Thickness(0, 8, 0, 28), Spacing = 0, MaximumWidthRequest = 560, HorizontalOptions = LayoutOptions.Center, AutomationId = "StoreAuthorPickList" };
		_authorPick.Add(new ScrollView { Margin = new Thickness(0, 4, 0, 0), Content = _authorPickList }, 0, 2);
		DeferAuthorPick(_authorPick);
	}

	// A page made in code is put among the others the way a deferred page is (ShowPage), after the last, so it lies over the filter sheet and All books.
	private void DeferAuthorPick(Grid page)
	{
		StoreRoot.Children.Add(page);
	}

	private Grid NewAuthorPickHeader()
	{
		var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 6, Padding = new Thickness(8, 14, 18, 0) };
		var back = new Grid { HeightRequest = TouchTarget, WidthRequest = TouchTarget, VerticalOptions = LayoutOptions.Center };
		back.Add(NewPickPath("M15 5l-7 7 7 7", Ink, 22, 2.6));
		var press = new Button { AutomationId = "StoreAuthorPickBack", Style = (Style)Resources["CardPressButton"], CornerRadius = 22 };
		SemanticProperties.SetDescription(press, AppResources.Common_Back);
		press.Clicked += (_, _) => CloseAuthorPick(UsageDetail.AuthorPickLeftByButton); // no-tap-count: CloseAuthorPick counts author_pick_left
		back.Add(press);
		header.Add(back, 0);
		var title = new Label { Text = AppResources.StoreHome_PickAuthor, FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Ink, VerticalOptions = LayoutOptions.Center, FlowDirection = UiFlow.ForText(AppResources.StoreHome_PickAuthor) };
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		header.Add(title, 1);
		_authorPickLanguage = NewShopLanguageButton("StoreLanguageAuthorPick", UsageDetail.ShopWhereAuthorPick); // board AuthorPick: the story-language button, as the search and author pages have it
		_authorPickLanguage.VerticalOptions = LayoutOptions.Center;
		header.Add(_authorPickLanguage, 2);
		ApplyShopLanguageButtons();
		return header;
	}

	private Border NewAuthorPickField()
	{
		var entry = new BorderlessEntry { AutomationId = "StoreAuthorPickEntry", FontSize = 16, TextColor = Ink, PlaceholderColor = Quiet, BackgroundColor = Colors.Transparent, Placeholder = AppResources.StoreHome_SearchAuthors, ReturnType = ReturnType.Search, VerticalOptions = LayoutOptions.Center };
		_authorPickEntry = entry;
		SemanticProperties.SetDescription(entry, AppResources.StoreHome_SearchAuthors);
		entry.TextChanged += (_, e) =>
		{
			_authorPickClear!.IsVisible = !string.IsNullOrEmpty(e.NewTextValue);
			entry.FontFamily = DinoFonts.ForText(string.IsNullOrEmpty(e.NewTextValue) ? entry.Placeholder : e.NewTextValue, DinoFonts.Ui);
			RenderAuthorPick();
		};
		var clear = new Grid { WidthRequest = TouchTarget, HeightRequest = TouchTarget, VerticalOptions = LayoutOptions.Center, IsVisible = false };
		clear.Add(NewPickPath("M6 6 L18 18 M18 6 L6 18", Quiet, 12, 2.6));
		var press = new Button { AutomationId = "StoreAuthorPickClear", Style = (Style)Resources["CardPressButton"], CornerRadius = 22 };
		SemanticProperties.SetDescription(press, AppResources.StoreSearch_Clear);
		press.Clicked += (_, _) => entry.Text = string.Empty; // no-tap-count: emptying the field is not a count of its own
		clear.Add(press);
		_authorPickClear = clear;
		var inside = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)], ColumnSpacing = 10 };
		inside.Add(NewPickPath("M11 4a7 7 0 1 0 0 14a7 7 0 1 0 0 -14 M20 20 L16 16", Quiet, 20, 2.4), 0);
		inside.Add(entry, 1);
		inside.Add(clear, 2);
		return new Border { Margin = new Thickness(18, 10, 18, 0), HeightRequest = PickSearchHeight, BackgroundColor = Colors.White, Stroke = SheetChipEdge, StrokeThickness = 2, Padding = new Thickness(14, 0, 0, 0), StrokeShape = new RoundRectangle { CornerRadius = PickSearchHeight / 2 }, Content = inside };
	}

	// The list from Core: with nothing typed every writer, A to Z; with words the writers they find. "Any author" leads while one is picked, so the pick can be undone here too.
	private void RenderAuthorPick()
	{
		if (_authorPickList is null || _authorPickEntry is null)
		{
			return;
		}

		_authorPickList.Children.Clear();
		IReadOnlyList<StoreSearch.AuthorHit> hits = StoreFilter.AuthorPick(SearchItems(), _authorPickEntry.Text, SearchLanguages());
		if (_selection.Writer is not null && string.IsNullOrWhiteSpace(_authorPickEntry.Text))
		{
			_authorPickList.Children.Add(AuthorPickRow(null, AppResources.StoreHome_AnyAuthor, null, null, null, 0));
		}

		if (hits.Count == 0)
		{
			_authorPickList.Children.Add(SearchNote(AppResources.StoreSearch_Nothing));
			return;
		}

		_authorPickList.Children.Add(SectionLabel(AppResources.BookPage_SortAZ));
		foreach (StoreSearch.AuthorHit hit in hits)
		{
			_authorPickList.Children.Add(AuthorPickRow(hit.Writer, hit.Shown, hit.Original, hit.ShownMark, hit.OriginalMark, hit.BookCount));
		}

		DinoFonts.ApplyBoldTree(_authorPickList);
	}

	// A row of the board: a 40 round person icon, the name (the original beside it when it differs) and the number of books; 56 high at least. writer null is "Any author".
	private Grid AuthorPickRow(string? writer, string shown, string? original, SearchText.Mark? shownMark, SearchText.Mark? originalMark, int books)
	{
		var circle = new Border { WidthRequest = PickIconCircle, HeightRequest = PickIconCircle, BackgroundColor = Color.FromArgb("#ECE7FF"), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = PickIconCircle / 2 }, InputTransparent = true, Content = NewPickPath(PersonPath, Link, 20, 2.2) };
		var words = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		words.Children.Add(MarkedLabel(shown, shownMark, 16, FontAttributes.Bold, Ink));
		if (original is not null)
		{
			words.Children.Add(MarkedLabel(original, originalMark, 13, FontAttributes.None, Quiet));
		}

		View count = writer is null ? new BoxView { WidthRequest = 1, HeightRequest = 1, Color = Colors.Transparent } : new Label { Text = StoreHomeText.Books(books), FontSize = 13, TextColor = Quiet, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
		string spoken = writer is null ? shown : shown + ", " + StoreHomeText.Books(books);
		return PressRow([circle, words, count], writer is null ? "StoreAuthorPickAny" : "StoreAuthorPickRow", spoken, () => PickAuthor(writer));
	}

	private void PickAuthor(string? writer)
	{
		CloseAuthorPick(left: null);
		ChangeSelection(_selection.WithAuthor(writer)); // counted as filter_applied "author" (never the name) when it switches the filter on
	}
}
