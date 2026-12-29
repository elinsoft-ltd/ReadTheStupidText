namespace DinoReader.Tests;

/// <summary>
/// Slice 606 part 2: the Store tab's list reaches the platform as few changes as it can (the iOS simulator laid the Store out for 738 ms after a lapse and 771 ms after a return from the background, in no span of ours).
/// Source guards (StorePage is a MAUI type this project does not build): a filter pass swaps the list once, a same value is never set again.
/// </summary>
public sealed class StoreListChangeGuardTests
{
    private static string Source(string file) => File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

    private static string Between(string source, string start, string end)
    {
        int at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, start);
        return source[at..source.IndexOf(end, at, StringComparison.Ordinal)];
    }

    [Fact]
    public void A_filter_pass_swaps_the_grid_once_and_never_adds_row_by_row()
    {
        string render = Between(Source(Path.Combine("Store", "StorePage.AllBooks.cs")), "private void RenderAllBooks()", "// The chips are built again");

        Assert.Contains("AllBooksList.ItemsSource = _gridRows", render);
        Assert.Contains("!shown.SequenceEqual(_gridRows)", render); // the source changes only when the books shown changed, so a price read never moves the scroll
        Assert.DoesNotContain("_gridRows.Add(", render);
        Assert.DoesNotContain("_gridRows.Clear(", render);
    }

    [Fact]
    public void The_home_rows_are_rebuilt_only_when_what_they_hold_changed()
    {
        string render = Between(Source(Path.Combine("Store", "StorePage.Home.cs")), "private void RenderHome()", "private string HomeKeyOf");

        Assert.Contains("key == _homeKey", render);
        Assert.Contains("LanguageChoice.Current()", Between(Source(Path.Combine("Store", "StorePage.Home.cs")), "private string HomeKeyOf", "private VerticalStackLayout NewHighlights")); // Title reads the language with no change notice: a language switch must rebuild the cards
    }

    [Fact]
    public void A_same_edge_flag_raises_nothing()
    {
        Assert.Contains("_justArrived == value", Between(Source("StorePage.xaml.cs"), "public bool IsJustArrived", "Raise(nameof(EdgeBrush)"));
    }

    // Review s648d 1: the plans-shown count runs where the Plus page is drawn (on opening and when a price arrives), only for a plan whose price the page shows, and nowhere else.
    [Fact]
    public void The_plans_shown_count_follows_the_plus_page_being_drawn()
    {
        string refresh = Between(Source(Path.Combine("Store", "StorePage.DinoPlus.cs")), "private void RefreshPlusPage()", "StartPlusLoadingTimer(loading);");

        Assert.Contains("RecordPlansShown(page.Monthly == DinoPlusPrice.Ready", refresh);
        Assert.Contains("page.Yearly == DinoPlusPrice.Ready", refresh);
        Assert.DoesNotContain("RecordPlansShown(", Between(Source("StorePage.xaml.cs"), "private void ApplySubscriptionCard()", "// Slice 455: the plans were shown"));
    }

    // Review s648d 2: no ScrollTo on a CollectionView whose header holds Back, the chips and the count line.
    [Fact]
    public void Opening_all_books_does_not_scroll_the_header_away()
    {
        string open = Between(Source(Path.Combine("Store", "StorePage.AllBooks.cs")), "private void OpenAllBooks(", "private void CloseAllBooks()");

        Assert.DoesNotContain("ScrollTo(", open);
    }

    // Review s648d 3: every overlay that opens or closes re-syncs which pages are out of the accessibility tree, and the sync excludes the home with its children.
    [Theory]
    [InlineData("StorePage.AllBooks.cs", "ShowPage(AllBooksPage);")]
    [InlineData("StorePage.AllBooks.cs", "AllBooksPage.IsVisible = false;")]
    [InlineData("StorePage.BookPage.cs", "ShowPage(BookPage);")]
    [InlineData("StorePage.BookPage.cs", "BookPage.IsVisible = false;")]
    [InlineData("StorePage.DinoPlus.cs", "ShowPage(PlusPage);")]
    [InlineData("StorePage.DinoPlus.cs", "PlusPage.IsVisible = false;")]
    [InlineData("StorePage.DinoPlus.cs", "ShowPage(MemberSheetView);")]
    [InlineData("StorePage.DinoPlus.cs", "MemberSheetView.IsVisible = false;")]
    [InlineData("StorePage.Filter.cs", "ShowPage(FilterSheetView);")]
    [InlineData("StorePage.Filter.cs", "FilterSheetView.IsVisible = false;")]
    public void An_overlay_opening_or_closing_syncs_the_pages_it_covers(string file, string line)
    {
        string source = Source(Path.Combine("Store", file));

        Assert.Contains(line + "\n\t\tSyncCoveredPages();", source.Replace("\r\n", "\n"));
        string sync = Between(Source("StorePage.xaml.cs"), "private void SyncCoveredPages()", "private void PlacePurchaseFooter(");
        Assert.Contains("SetExcludedWithChildren(ListPanel,", sync); // out of the tree, not hidden: the home keeps its scroll position
        Assert.DoesNotContain("ListPanel.IsVisible", sync);
    }

    // Slice 698 C3: the two-pane book page covers the whole window, so what the sync excludes never depends on the shape.
    [Fact]
    public void The_covered_pages_come_from_the_pure_rule_whatever_the_shape()
    {
        string sync = Between(Source("StorePage.xaml.cs"), "private void SyncCoveredPages()", "private void PlacePurchaseFooter(");

        Assert.Contains("StorePaneRules.Covered(", sync);
        Assert.Contains("bookPage: BookPage.IsVisible,", sync);
        Assert.DoesNotContain("IsTwoPane", sync);
    }

    // Slice 672: a page opens only through ShowPage (it puts a deferred page into the tree first); a direct IsVisible = true would show a page that was never attached.
    [Theory]
    [InlineData("AllBooksPage")]
    [InlineData("BookPage")]
    [InlineData("PlusPage")]
    [InlineData("MemberSheetView")]
    [InlineData("FilterSheetView")]
    public void An_overlay_page_is_never_shown_by_setting_IsVisible_directly(string page)
    {
        string dir = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store");

        foreach (string file in Directory.GetFiles(dir, "StorePage*.cs"))
        {
            Assert.DoesNotContain(page + ".IsVisible = true;", File.ReadAllText(file));
        }
    }

    // Review s648d 5 and 9: a pill and a theme tile grow with their words; a fixed height cut a long translation.
    [Fact]
    public void A_pill_and_a_tile_grow_instead_of_cutting_their_words()
    {
        string card = Source(Path.Combine("Store", "StoreCardView.cs"));
        string pill = Between(card, "private static Border? NewPill(", "private static string PillId(");
        string tile = Between(Source(Path.Combine("Store", "StorePage.Home.cs")), "private View NewTile(", "tap.Tapped");

        Assert.Contains("MinimumHeightRequest = PillHeight", pill);
        Assert.DoesNotContain("HeightRequest = PillHeight", pill.Replace("MinimumHeightRequest", string.Empty));
        Assert.DoesNotContain("HorizontalStackLayout", pill); // a stack measures its label unbounded, so the word would not wrap
        Assert.DoesNotContain("TailTruncation", pill);
        Assert.Contains("MinimumHeightRequest = TileHeight", tile);
        Assert.DoesNotContain(" HeightRequest = TileHeight", tile);
    }

    // Slice 648 D2: a cover height written from SizeChanged laid All books out without end on Android (the grid hands a cell widths one pixel apart); the measure pass sets it.
    [Fact]
    public void A_card_sizes_its_cover_in_the_measure_pass()
    {
        string card = Source(Path.Combine("Store", "StoreCardView.cs"));

        Assert.Contains("new AspectRatioView { HeightPerWidth = CoverAspect, Content = _coverBox }", card);
        Assert.DoesNotContain("SizeChanged +=", card);
        Assert.DoesNotContain("_coverBox.HeightRequest", card);
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new InvalidOperationException("repo root not found");
    }
}
