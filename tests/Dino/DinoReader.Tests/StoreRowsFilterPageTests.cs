using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 776 part C: the page wiring of the top rows and the Author filter's list (the test project does not build the MAUI page, so the source is read), and the counts and rules behind them.
public class StoreRowsFilterPageTests
{
    private const string App = "src/Dino/DinoReader.App/";
    private static readonly string HomeSource = SourceText.Read(App + "Store/StorePage.Home.cs");
    private static readonly string RowsSource = SourceText.Read(App + "Store/StorePage.HomeTopRows.cs");
    private static readonly string PickSource = SourceText.Read(App + "Store/StorePage.AuthorPick.cs");
    private static readonly string PageSource = SourceText.Read(App + "StorePage.xaml.cs");
    private static readonly string TourSource = SourceText.Read(App + "Tour/StorePage.TourHome.cs");

    [Fact]
    public void A_row_that_appears_is_in_the_page_before_its_height_moves_the_scroll()
    {
        string add = SourceText.BodyOf(RowsSource, "AddTopRow");

        int inserted = add.IndexOf("Children.Insert(slot, view.Section)", StringComparison.Ordinal);
        Assert.True(inserted >= 0 && add.IndexOf("ShiftWhenLaidOut(", StringComparison.Ordinal) > inserted);
        Assert.DoesNotContain("Section.Measure(", RowsSource); // an unattached view measures zero
        Assert.Contains("StoreHome.ScrollAfterChanges(", SourceText.BodyOf(RowsSource, "ApplyShifts")); // two rows of one pass add up
    }

    [Fact]
    public void The_tours_grid_is_forgotten_when_the_tour_ends_and_when_the_home_is_cleared()
    {
        Assert.Contains("_tourGrid = null;", SourceText.BodyOf(HomeSource, "RenderHome"));
        string restore = SourceText.BodyOf(TourSource, "RestoreTourRows");
        Assert.Contains("_tourGrid = null;", restore);
        Assert.Contains("_homeKey = StaleHomeKey;", restore);
    }

    [Fact]
    public void Opening_and_closing_the_writers_list_syncs_the_covered_pages()
    {
        Assert.Contains("SyncCoveredPages();", SourceText.BodyOf(PickSource, "OpenAuthorPick"));
        Assert.Contains("SyncCoveredPages();", SourceText.BodyOf(PickSource, "CloseAuthorPick"));
        string sync = SourceText.BodyOf(PageSource, "SyncCoveredPages");
        Assert.Contains("authorPick: _authorPickOpen", sync);
        Assert.Contains("CoveredView.SetHidden(FilterSheetView, covered.FilterSheet);", sync);
    }

    [Theory]
    [InlineData(false, true, false)] // the sheet over the phone's grid
    [InlineData(true, false, false)] // the panel of All books
    public void The_writers_list_covers_the_home_the_grid_and_the_filter_sheet(bool sheet, bool allBooks, bool bookPage)
    {
        StoreCovered covered = StorePaneRules.Covered(allBooks, filterSheet: sheet, bookPage, plus: false, authorPick: true);

        Assert.True(covered.Home);
        Assert.True(covered.AllBooks);
        Assert.True(covered.FilterSheet);
        Assert.False(StorePaneRules.Covered(allBooks, filterSheet: sheet, bookPage, plus: false).FilterSheet);
    }

    // Unfocus alone left the keyboard up over the sheet's Show button (S21). Every way out of the list goes through CloseAuthorPick.
    [Fact]
    public void Closing_the_writers_list_puts_the_keyboard_down_before_the_list_is_hidden()
    {
        string close = SourceText.BodyOf(PickSource, "CloseAuthorPick");
        int keyboard = close.IndexOf("HideAuthorPickKeyboard();", StringComparison.Ordinal);
        Assert.True(keyboard >= 0 && close.IndexOf("_authorPick.IsVisible = false", StringComparison.Ordinal) > keyboard);
        string hide = SourceText.BodyOf(PickSource, "HideAuthorPickKeyboard");
        Assert.Contains("entry.HideSoftInputAsync(CancellationToken.None)", hide);
        Assert.Contains("entry.Unfocus();", hide);
        Assert.DoesNotContain("Unfocus", SourceText.BodyOf(PickSource, "PickAuthor"));
    }

    // S21: BookPriceView's wrapping line inside a card's pill measured too narrow and cut "$1.99" to "$1.9". A card's offer is one label (board Main: the two prices, no tag), which measures its whole line.
    [Fact]
    public void A_cards_offer_pill_is_one_label_that_may_only_break_between_the_two_prices()
    {
        string card = SourceText.Read(App + "Store/StoreCardView.cs");

        Assert.DoesNotContain("new BookPriceView", card);
        Assert.Contains("NewOfferPrices(look, font, ink) : label;", SourceText.BodyOf(card, "NewPill"));
        string offer = SourceText.BodyOf(card, "NewOfferPrices");
        Assert.Contains("Unbroken(look.CrossedOut!), font, CrossedInk, drawnByBar ? TextDecorations.None : TextDecorations.Strikethrough", offer);
        Assert.Contains("Unbroken(look.Current), font, ink, TextDecorations.None", offer);
        Assert.Contains("new Label { FormattedText = text", offer);
        Assert.Contains("SemanticProperties.SetDescription(label, BookPriceView.SpokenText(look));", offer);
        Assert.Contains("price.Replace(' ', '\\u00A0')", card);
    }

    // s776c VM check: Windows draws a span's strike-through as the font's hairline, which nobody sees; a bar as wide as the crossed price lies over it instead.
    [Fact]
    public void On_Windows_the_crossed_out_price_has_a_bar_of_its_own_over_it()
    {
        string card = SourceText.Read(App + "Store/StoreCardView.cs");
        string offer = SourceText.BodyOf(card, "NewOfferPrices");
        Assert.Contains("bool drawnByBar = OperatingSystem.IsWindows();", offer);
        Assert.Contains("return drawnByBar ? WithStrikeBar(label, look.CrossedOut!, font) : label;", offer);
        string bar = SourceText.BodyOf(card, "WithStrikeBar");
        Assert.Contains("string words = Unbroken(crossedOut);", bar);
        Assert.Contains("Opacity = 0", bar);
        Assert.Contains("new ContentView { BackgroundColor = CrossedInk, HeightRequest = StrikeBarHeight", bar);
        Assert.Contains("AutomationProperties.SetExcludedWithChildren(layer, true);", bar);
        Assert.Contains("Children = { prices, layer }", bar);
    }

    [Fact]
    public void The_Author_rows_button_is_described_again_with_the_name_picked() =>
        Assert.Contains("SemanticProperties.SetDescription(_authorRowPress, AuthorRowSpoken());", SourceText.BodyOf(PickSource, "RefreshAuthorRow"));

    [Fact]
    public void The_writers_list_has_the_story_language_button_and_follows_a_new_language()
    {
        Assert.Contains("NewShopLanguageButton(\"StoreLanguageAuthorPick\", UsageDetail.ShopWhereAuthorPick)", SourceText.BodyOf(PickSource, "NewAuthorPickHeader"));
        Assert.Contains("_authorPickLanguage", SourceText.BodyOf(SourceText.Read(App + "Store/StorePage.ShopLanguage.cs"), "ApplyShopLanguageButtons"));
        Assert.Contains("RenderAuthorPick();", SourceText.BodyOf(PageSource, "RedrawForStoryLanguage"));
        Assert.Contains($"\"{UsageDetail.ShopWhereAuthorPick}\"", Regex.Match(WorkerEvents(), "SHOP_LANGUAGE_WHERE = \\[[^\\]]*\\]").Value);
    }

    [Fact]
    public void The_writers_list_counts_that_it_was_shown_and_left_without_a_pick()
    {
        Assert.Contains("UsageEventName.AuthorPickShown, UsageEvent.NoLanguage, panel ? UsageDetail.AuthorPickFromPanel : UsageDetail.AuthorPickFromSheet", SourceText.BodyOf(PickSource, "OpenAuthorPick"));
        string close = SourceText.BodyOf(PickSource, "CloseAuthorPick");
        Assert.Contains("if (left is not null)", close);
        Assert.Contains("UsageEventName.AuthorPickLeft, UsageEvent.NoLanguage, left", close);
        Assert.Contains("CloseAuthorPick(left: null);", SourceText.BodyOf(PickSource, "PickAuthor")); // a pick is filter_applied, not a leave
        Assert.Contains("CloseAuthorPick(UsageDetail.AuthorPickLeftByBack);", SourceText.BodyOf(PickSource, "HandleAuthorPickBack"));
        Assert.Contains("CloseAuthorPick(UsageDetail.AuthorPickLeftByButton)", SourceText.BodyOf(PickSource, "NewAuthorPickHeader"));
        Assert.Contains("CloseAuthorPick(UsageDetail.AuthorPickLeftByPage);", SourceText.BodyOf(SourceText.Read(App + "Store/StorePage.Filter.cs"), "CloseFilterSheet"));
    }

    [Theory]
    [InlineData(UsageEventName.AuthorPickShown, "AUTHOR_PICK_FROM")]
    [InlineData(UsageEventName.AuthorPickLeft, "AUTHOR_PICK_LEFT")]
    [InlineData(UsageEventName.StoreRowShown, "STORE_ROW_OPENED")]
    public void The_Worker_takes_the_new_count_with_exactly_the_values_the_app_sends(string name, string list)
    {
        IReadOnlyList<string> sent = name switch
        {
            UsageEventName.AuthorPickShown => UsageDetail.AuthorPickOpenedFrom,
            UsageEventName.AuthorPickLeft => UsageDetail.AuthorPickLeft,
            _ => StoreHome.RowOpenedDetails,
        };
        Match accepted = Regex.Match(WorkerEvents(), "export const " + list + " = \\[(?<names>[^\\]]*)\\]");

        Assert.Equal(sent.Order(), Regex.Matches(accepted.Groups["names"].Value, "\"([a-z_]+)\"").Select(m => m.Groups[1].Value).Order());
        Assert.Matches($@"\n  {name}: \{{ sources: \[NO_BOOK\], detail: detailIn\({list}\) \}}", WorkerEvents());
    }

    [Fact]
    public void A_row_on_screen_is_counted_once_a_visit_and_again_on_the_next()
    {
        List<(string Name, string Detail)> sent = [];
        var visit = new ShopVisitCounts((name, detail) => sent.Add((name, detail)), () => TimeSpan.Zero);

        visit.RowShown("free"); // no visit open: nothing is on screen
        visit.Begin();
        visit.RowShown("free");
        visit.RowShown("free"); // a redraw
        visit.RowShown("on_offer");
        visit.Begin(); // a page went away over the shop: the same visit
        visit.RowShown("free");
        visit.End();
        visit.Begin();
        visit.RowShown("free");

        Assert.Equal(["free", "on_offer", "free"], sent.Where(s => s.Name == UsageEventName.StoreRowShown).Select(s => s.Detail));
    }

    [Fact]
    public void The_rows_are_counted_after_the_home_is_drawn_and_when_it_is_uncovered()
    {
        Assert.Equal(2, Regex.Matches(SourceText.BodyOf(HomeSource, "RenderHome"), @"CountTopRowsShown\(\);").Count);
        Assert.Contains("CountTopRowsShown();", SourceText.BodyOf(PageSource, "SyncCoveredPages"));
        string count = SourceText.BodyOf(SourceText.Read(App + "Store/StorePage.VisitCounts.cs"), "CountTopRowsShown");
        Assert.Contains("!_onScreen || SubPageOpen || _authorOpen", count);
        Assert.Contains("_visitCounts.RowShown(StoreHome.RowOpenedDetail(row));", count);
    }

    private static string WorkerEvents() => WorkerEventsSource.Read(RepoRoot());

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
