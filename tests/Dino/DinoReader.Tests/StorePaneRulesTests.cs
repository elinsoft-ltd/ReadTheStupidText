using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 part F3 (D3, D4, D5, D9): what each pane shows for what is open, what Back does, and that a fold or unfold keeps what is open.
public class StorePaneRulesTests
{
    private const string First = "first";

    private static StoreOpen Open(bool all = false, bool plus = false, params string[] books) => new(all, books, plus);

    [Fact]
    public void The_home_carries_its_rows_in_both_panes_without_a_back_button_and_the_bar_under_the_left_pane()
    {
        StoreShown shown = StorePaneRules.Resolve(StoreOpen.Home, twoPane: true, First);

        Assert.Equal(StoreLeftPane.Home, shown.Left);
        Assert.Equal(StoreRightPane.HomeRows, shown.Right);
        Assert.Null(shown.BookId); // Slice 698 C: no first book at the right any more
        Assert.False(shown.RightBack);
        Assert.True(shown.BarShown);
    }

    [Fact]
    public void A_tapped_book_replaces_the_first_book_and_gets_a_back_button()
    {
        StoreShown shown = StorePaneRules.Resolve(Open(books: "b"), twoPane: true, First);

        Assert.Equal(StoreRightPane.Book, shown.Right);
        Assert.Equal("b", shown.BookId);
        Assert.True(shown.RightBack);
        Assert.False(shown.BarShown); // Slice 698 C3 (board D5): the book fills both panes, so the bar would cover its left pane's buttons
    }

    [Fact]
    public void All_books_shows_the_filters_at_the_right_and_no_bar()
    {
        StoreShown shown = StorePaneRules.Resolve(Open(all: true), twoPane: true, First);

        Assert.Equal(StoreLeftPane.AllBooks, shown.Left);
        Assert.Equal(StoreRightPane.BooksGrid, shown.Right);
        Assert.Null(shown.BookId);
        Assert.False(shown.RightBack);
        Assert.False(shown.BarShown);
    }

    [Fact]
    public void A_book_tapped_in_All_books_takes_the_place_of_the_filters_and_Back_brings_them_back()
    {
        StoreOpen open = StorePaneRules.OpenBook(Open(all: true), "b");
        StoreShown shown = StorePaneRules.Resolve(open, twoPane: true, First);

        Assert.Equal(StoreLeftPane.AllBooks, shown.Left);
        Assert.Equal(StoreRightPane.Book, shown.Right);
        Assert.True(shown.RightBack);

        StoreOpen back = StorePaneRules.AfterBack(open, twoPane: true);
        Assert.Equal(StoreRightPane.BooksGrid, StorePaneRules.Resolve(back, twoPane: true, First).Right);
        Assert.True(back.AllBooks);
    }

    [Fact]
    public void The_Plus_page_covers_both_panes_and_draws_no_bar()
    {
        StoreShown shown = StorePaneRules.Resolve(Open(plus: true, books: "b"), twoPane: true, First);

        Assert.Equal(StoreRightPane.Plus, shown.Right);
        Assert.True(shown.RightBack);
        Assert.False(shown.BarShown);
    }

    [Fact]
    public void Back_in_two_panes_returns_to_the_book_before_and_after_the_last_one_to_the_first_book()
    {
        StoreOpen open = StorePaneRules.OpenBook(StorePaneRules.OpenBook(StoreOpen.Home, "a"), "b");
        Assert.Equal(StoreBackStep.PopBook, StorePaneRules.NextBack(open, twoPane: true));

        open = StorePaneRules.AfterBack(open, twoPane: true);
        Assert.Equal("a", open.TopBook);

        open = StorePaneRules.AfterBack(open, twoPane: true);
        Assert.Null(open.TopBook);
        StoreShown shown = StorePaneRules.Resolve(open, twoPane: true, First);
        Assert.Equal(StoreRightPane.HomeRows, shown.Right);
        Assert.False(shown.RightBack);
        Assert.Equal(StoreBackStep.Nothing, StorePaneRules.NextBack(open, twoPane: true));
    }

    [Fact]
    public void Back_on_a_phone_closes_the_book_page_whatever_lay_under_it()
    {
        StoreOpen open = StorePaneRules.OpenBook(StorePaneRules.OpenBook(Open(all: true), "a"), "b");

        Assert.Equal(StoreBackStep.CloseBooks, StorePaneRules.NextBack(open, twoPane: false));
        StoreOpen back = StorePaneRules.AfterBack(open, twoPane: false);
        Assert.Empty(back.Books);
        Assert.True(back.AllBooks);
        Assert.Equal(StoreBackStep.CloseAllBooks, StorePaneRules.NextBack(back, twoPane: false));
    }

    [Fact]
    public void Back_closes_the_Plus_page_first_whichever_shape()
    {
        StoreOpen open = Open(plus: true, books: "a");

        Assert.Equal(StoreBackStep.ClosePlus, StorePaneRules.NextBack(open, twoPane: true));
        Assert.Equal(StoreBackStep.ClosePlus, StorePaneRules.NextBack(open, twoPane: false));
        Assert.Equal("a", StorePaneRules.AfterBack(open, twoPane: true).TopBook);
    }

    [Fact]
    public void A_book_already_on_top_is_not_pushed_twice()
    {
        StoreOpen open = StorePaneRules.OpenBook(StoreOpen.Home, "a");

        Assert.Same(open, StorePaneRules.OpenBook(open, "a"));
    }

    // D9
    [Fact]
    public void Folding_with_only_the_first_book_shown_shows_the_home()
    {
        StoreShown two = StorePaneRules.Resolve(StoreOpen.Home, twoPane: true, First);
        StoreShown phone = StorePaneRules.AfterFold(StoreOpen.Home, nowTwoPane: false, First);

        Assert.Equal(StoreRightPane.HomeRows, two.Right);
        Assert.Equal(StoreRightPane.None, phone.Right); // nobody tapped it: no book page on the phone
        Assert.Equal(StoreLeftPane.Home, phone.Left);
        Assert.Null(phone.BookId);
    }

    [Fact]
    public void Folding_with_a_tapped_book_open_shows_that_books_page_and_unfolding_puts_it_back_at_the_right()
    {
        StoreOpen open = StorePaneRules.OpenBook(StoreOpen.Home, "b");

        StoreShown phone = StorePaneRules.AfterFold(open, nowTwoPane: false, First);
        Assert.Equal(StoreRightPane.Book, phone.Right);
        Assert.Equal("b", phone.BookId);

        StoreShown two = StorePaneRules.AfterFold(open, nowTwoPane: true, First);
        Assert.Equal(StoreLeftPane.Home, two.Left);
        Assert.Equal(StoreRightPane.Book, two.Right);
        Assert.Equal("b", two.BookId);
    }

    [Fact]
    public void Unfolding_from_a_book_opened_in_All_books_shows_All_books_at_the_left_and_the_book_at_the_right()
    {
        StoreOpen open = StorePaneRules.OpenBook(Open(all: true), "b");

        StoreShown two = StorePaneRules.AfterFold(open, nowTwoPane: true, First);

        Assert.Equal(StoreLeftPane.AllBooks, two.Left);
        Assert.Equal("b", two.BookId);
    }

    [Fact]
    public void Folding_while_All_books_is_open_keeps_All_books_and_its_state()
    {
        StoreOpen open = Open(all: true);

        StoreShown phone = StorePaneRules.AfterFold(open, nowTwoPane: false, First);
        StoreShown back = StorePaneRules.AfterFold(open, nowTwoPane: true, First);

        Assert.Equal(StoreLeftPane.AllBooks, phone.Left);
        Assert.Equal(StoreRightPane.None, phone.Right); // the phone's chips row and "Add filter"; the filters are the page's selection, which a fold does not touch
        Assert.Equal(StoreRightPane.BooksGrid, back.Right);
    }

    [Fact]
    public void A_fold_never_changes_what_is_open()
    {
        StoreOpen open = StorePaneRules.OpenPlus(StorePaneRules.OpenBook(StorePaneRules.OpenAllBooks(StoreOpen.Home), "b"));
        StoreOpen again = open;

        foreach (bool two in new[] { false, true, false, true })
        {
            StorePaneRules.AfterFold(again, two, First);
        }

        Assert.Equal(open, again); // the record is never rewritten by a fold: the shape only decides how it is drawn
        Assert.Equal(StoreRightPane.Plus, StorePaneRules.AfterFold(open, nowTwoPane: false, First).Right);
        Assert.Equal(StoreRightPane.Plus, StorePaneRules.AfterFold(open, nowTwoPane: true, First).Right);
    }

    [Fact]
    public void The_right_back_button_shows_only_for_a_tapped_book_or_the_Plus_page_in_two_panes()
    {
        Assert.False(StorePaneRules.RightBackShown(StoreOpen.Home, twoPane: true));
        Assert.False(StorePaneRules.RightBackShown(Open(all: true), twoPane: true));
        Assert.True(StorePaneRules.RightBackShown(Open(books: "a"), twoPane: true));
        Assert.True(StorePaneRules.RightBackShown(Open(plus: true), twoPane: true));
        Assert.False(StorePaneRules.RightBackShown(Open(books: "a"), twoPane: false));
    }

    [Fact]
    public void A_book_action_on_the_first_book_promotes_it_so_a_fold_keeps_it()
    {
        StoreOpen promoted = StorePaneRules.Promote(StoreOpen.Home, First);

        Assert.Equal(First, promoted.TopBook);
        Assert.Equal(StoreRightPane.Book, StorePaneRules.AfterFold(promoted, nowTwoPane: true, First).Right);
        Assert.Equal(StoreRightPane.Book, StorePaneRules.AfterFold(promoted, nowTwoPane: false, First).Right); // a peek would show the home here, and the preview's end choice would find no book
        Assert.Equal(StoreRightPane.None, StorePaneRules.AfterFold(StoreOpen.Home, nowTwoPane: false, First).Right);
        Assert.Same(promoted, StorePaneRules.Promote(promoted, First)); // never twice
    }

    [Fact]
    public void All_books_opened_from_the_home_closes_the_right_pane_book_and_its_trail_and_shows_the_filters()
    {
        StoreOpen open = StorePaneRules.OpenBook(StorePaneRules.OpenBook(StoreOpen.Home, "a"), "b");

        StoreOpen all = StorePaneRules.OpenAllBooks(open);

        Assert.Empty(all.Books);
        Assert.Equal(StoreRightPane.BooksGrid, StorePaneRules.Resolve(all, twoPane: true, First).Right);
        StoreShown back = StorePaneRules.Resolve(StorePaneRules.AfterBack(all, twoPane: true), twoPane: true, First);
        Assert.Equal(StoreLeftPane.Home, back.Left);
        Assert.Equal(StoreRightPane.HomeRows, back.Right); // Back returns to the home with the first book
    }

    [Fact]
    public void The_right_pane_of_the_home_carries_its_rows_whether_or_not_a_first_book_exists()
    {
        Assert.Equal(StoreRightPane.HomeRows, StorePaneRules.Resolve(StoreOpen.Home, twoPane: true, firstBookId: null).Right);
        Assert.Null(StorePaneRules.Resolve(StoreOpen.Home, twoPane: true, First).BookId); // Slice 698 C: no first book is peeked at
    }

    // Slice 698 C (boards D1, D3): which pane a home row is in, how many covers stand across, the cover sizes.
    [Theory]
    [InlineData(DuoHomeRow.Free, DuoPane.Left)]
    [InlineData(DuoHomeRow.JustArrived, DuoPane.Left)]
    [InlineData(DuoHomeRow.KidsFavourites, DuoPane.Right)]
    [InlineData(DuoHomeRow.Popular, DuoPane.Right)]
    public void Free_books_and_Just_arrived_are_at_the_left_Kids_favourites_and_Popular_at_the_right(DuoHomeRow row, DuoPane pane) =>
        Assert.Equal(pane, DuoShopRules.HomePaneOf(row));

    [Fact]
    public void The_home_covers_are_92_by_123_three_across_at_the_left_and_88_by_117_four_across_at_the_right()
    {
        Assert.Equal((92d, 123d, 3), (DuoShopRules.HomeCoverOf(DuoPane.Left), DuoShopRules.HomeCoverHeightOf(DuoPane.Left), DuoShopRules.HomeAcrossOf(DuoPane.Left)));
        Assert.Equal((88d, 117d, 4), (DuoShopRules.HomeCoverOf(DuoPane.Right), DuoShopRules.HomeCoverHeightOf(DuoPane.Right), DuoShopRules.HomeAcrossOf(DuoPane.Right)));
    }

    [Theory]
    [InlineData(349, 3)] // the board's left screen (433 less the 84 rail)
    [InlineData(433, 3)]
    [InlineData(300, 2)] // 268 room: two covers fit, three do not
    public void The_left_pane_keeps_three_covers_across_while_they_fit(double pane, int expected) =>
        Assert.Equal(expected, DuoShopRules.CardsAcross(pane, StoreLayout.DuoSide, StoreLayout.DuoLeftCover, StoreLayout.DuoGap, StoreLayout.DuoLeftAcross));

    [Theory]
    [InlineData(433, 4)]
    [InlineData(400, 3)] // 368 room: 4 x 88 + 3 x 12 = 388 does not fit, so three
    [InlineData(380, 3)]
    [InlineData(266, 2)]
    public void The_right_pane_keeps_four_covers_across_while_they_fit(double pane, int expected) =>
        Assert.Equal(expected, DuoShopRules.CardsAcross(pane, StoreLayout.DuoSide, StoreLayout.DuoRightCover, StoreLayout.DuoGap, StoreLayout.DuoRightAcross));

    [Fact]
    public void The_boards_rows_fit_their_panes_and_nothing_crosses_the_hinge()
    {
        StorePanes panes = StoreLayout.PanesOf(867, 0, new FoldGutter(433.5, 0));

        Assert.True(DuoShopRules.Fits(panes.Left, 3, 92, 12));
        Assert.True(DuoShopRules.Fits(panes.Right, 4, 88, 12));
        Assert.False(DuoShopRules.Fits(panes.Left, 4, 92, 12));
        Assert.False(DuoShopRules.CrossesHinge(panes, 16, 300)); // the left row ends well before the line
        Assert.True(DuoShopRules.CrossesHinge(panes, panes.Left - 10, 20));
        Assert.True(DuoShopRules.CrossesHinge(panes, panes.Left + panes.Line - 1, 50));
        Assert.False(DuoShopRules.CrossesHinge(panes, panes.Left + panes.Line, 50)); // starting at the line's far side is clear
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(18)]
    public void All_books_has_at_most_one_row_of_three_at_the_left_and_the_rest_in_the_right_grid(int total)
    {
        (int left, int right) = DuoShopRules.AllBooksSplit(total);

        Assert.Equal(Math.Min(total, 3), left);
        Assert.Equal(total - left, right);
    }

    [Fact]
    public void The_language_button_is_in_the_right_pane_inside_its_side_padding_on_every_fold()
    {
        foreach (double fold in new[] { 300d, 433.5, 500 })
        {
            StorePanes panes = StoreLayout.PanesOf(867, 0, new FoldGutter(fold, 0));
            double left = DuoShopRules.LanguageButtonLeft(panes, 76);

            Assert.False(DuoShopRules.CrossesHinge(panes, left, 76));
            Assert.Equal(867 - 16, left + 76, 6);
            Assert.True(left >= panes.Left + panes.Line);
        }
    }

    [Fact]
    public void The_book_page_cover_and_buttons_are_the_boards()
    {
        Assert.Equal((132d, 176d), (StoreLayout.SizesOf(StoreShape.TwoPane, 867).BookCover, StoreLayout.DuoBookCoverHeight));
        Assert.Equal((52d, 26d, 16d), (StoreLayout.DuoButtonHeight, StoreLayout.DuoButtonRadius, StoreLayout.DuoButtonText));
    }

    // Board D8: the 84 rail, "My stories" 22, covers 147 x 196 with titles 14, two on each screen.
    [Fact]
    public void The_Duo_shelf_is_the_board_147_by_196_with_14_titles_and_two_covers_on_each_screen()
    {
        var hinge = new FoldGutter(433.5, 0);
        BookPages pages = FoldLayout.DuoPagesOf(new FoldScreen(FoldDevice.Duo, true), 867, 613, hinge)!.Value;
        TourShelfCovers covers = DuoShopRules.ShelfCoversOf(pages, 867, 84, 0);
        StorePanes window = StoreLayout.PanesOf(867, 0, hinge);

        Assert.Equal((147d, 14d, 14d, 22d), (covers.Cover, TourWideLayout.ShelfTitle, StoreLayout.DuoShelfGap, StoreLayout.DuoShelfHeading));
        Assert.Equal(196, covers.Cover * 4 / 3, 6);
        Assert.Equal((104d, 265d), (covers.First, covers.Second)); // the rail, 20, one cover and 14
        Assert.Equal(867 - covers.Fourth - covers.Cover, covers.Third - 433.5, 6); // the right pair stands in the middle of its screen
        Assert.All(new[] { covers.First, covers.Second, covers.Third, covers.Fourth }, x => Assert.False(DuoShopRules.CrossesHinge(window, x, covers.Cover)));
    }

    // The list's own numbers (paddings, gaps) give the same places, counted in the content column right of the rail.
    [Theory]
    [InlineData(867, 433.5, 0)]
    [InlineData(857, 428.5, 0)] // the Fold8 emulator with the Duo hook: covers 145
    [InlineData(867, 433.5, 24)] // a side inset at the right
    public void The_Duo_shelfs_geometry_puts_four_columns_off_the_hinge(double width, double fold, double rightInset)
    {
        BookPages pages = FoldLayout.DuoPagesOf(new FoldScreen(FoldDevice.Duo, true), width, 613, new FoldGutter(fold, 0))!.Value;
        TourShelfCovers covers = DuoShopRules.ShelfCoversOf(pages, width, 84, rightInset);
        WindowShapeSeam.ShelfGeometry shelf = DuoShopRules.ShelfOf(pages, width, 84, rightInset);

        Assert.Equal(4, shelf.Columns);
        Assert.Equal(covers.First, 84 + shelf.Left, 6);
        Assert.Equal(width - rightInset, covers.Fourth + covers.Cover + shelf.Right, 6);
        Assert.True(covers.Second + covers.Cover < fold);
        Assert.True(covers.Third > fold);
        Assert.InRange(covers.Cover, 130, 147);
    }

    // C5: the shelf's banners (locked books, no network, next book) stay on the left screen, from the covers' side to 20 before the hinge.
    [Theory]
    [InlineData(867, 433.5, 0)]
    [InlineData(857, 428.5, 0)]
    [InlineData(867, 433.5, 24)]
    public void The_Duo_shelfs_banners_stay_on_the_left_screen(double width, double fold, double rightInset)
    {
        var hinge = new FoldGutter(fold, 0);
        BookPages pages = FoldLayout.DuoPagesOf(new FoldScreen(FoldDevice.Duo, true), width, 613, hinge)!.Value;
        double start = 84 + DuoShopRules.ShelfOf(pages, width, 84, rightInset).Left;
        double end = width - rightInset - DuoShopRules.ShelfBannerRight(pages, width, rightInset);

        Assert.False(DuoShopRules.CrossesHinge(StoreLayout.PanesOf(width, 0, hinge), start, end - start));
        Assert.Equal(fold - StoreLayout.DuoShelfSide, end, 0);
        Assert.True(end - start >= 300);
    }

    [Fact]
    public void The_shelf_page_gives_the_Duo_banners_that_margin_and_counts_them_in_its_hinge_check()
    {
        string page = ShelfPageSource();

        Assert.Contains("new Thickness(geometry.Left, BannerTop, BannerRight(geometry), BannerBottom)", page);
        Assert.Contains("DuoShopRules.ShelfBannerRight(pages, _windowSize.Width, SideInsets.Of(this).Right) : geometry.Right", page);
        Assert.Contains("covers.Concat(banners).Any(Crosses)", page);
    }

    // The shop home reaches over both screens: its prices notice and Try again lay across the hinge (emulator run on 7d59345af).
    [Theory]
    [InlineData(867, 433.5, 84)]
    [InlineData(857, 428.5, 84)] // the Fold8 emulator with the Duo hook
    [InlineData(867, 433.5, 0)] // no rail
    public void A_shop_notice_over_both_screens_stays_on_the_left_one(double width, double fold, double rail)
    {
        StorePanes panes = StoreLayout.SizesOf(width, 613, windows: false, new FoldScreen(FoldDevice.Duo, true), new FoldGutter(fold, 0), leftInset: rail).Panes!.Value;
        double end = panes.Total - DuoShopRules.NoticeRight(panes);

        Assert.True(DuoShopRules.CrossesHinge(panes, StoreLayout.DuoSide, panes.Total - (2 * StoreLayout.DuoSide))); // the margins it had
        Assert.False(DuoShopRules.CrossesHinge(panes, StoreLayout.DuoSide, end - StoreLayout.DuoSide));
        Assert.Equal(panes.Left - StoreLayout.DuoShelfSide, end, 6);
        Assert.True(end - StoreLayout.DuoSide >= 280);
    }

    [Fact]
    public void The_shop_gives_every_notice_that_place_and_counts_them_in_its_hinge_check()
    {
        string shape = StoreSource("StorePage.Shape.cs");
        string panes = StoreSource("StorePage.Panes.cs");

        Assert.Contains("DuoShopRules.NoticeRight(panes), 0) : sides", shape);
        Assert.Contains("SetIfChanged(PricesFailedBlock, notice); SetIfChanged(PricesLoadingBlock, notice);", shape);
        Assert.Contains("SetPaddingIfChanged(HomeFooterSlot, notice);", shape);
        Assert.Contains("foreach (View state in new View[] { LoadingView, OfflineView, EmptyView }) { Grid.SetColumnSpan(state, two ? 1 : 3); }", panes);
        Assert.Contains("_waitOverlay.Padding = two ? new Thickness(StoreLayout.DuoSide, 0, DuoShopRules.NoticeRight(panes), 0) : default;", panes);
        foreach (string notice in new[] { "PricesFailedBlock, PricesLoadingBlock, PurchaseFooter", "AllBooksPricesFailed, AllBooksPricesLoading, AllBooksNoMatch", "BookPreviewFailed, BookStrips, BookPricesFailed", "Append(OfflineView).Append(EmptyView).Append(RestoreResultView)" })
        {
            Assert.Contains(notice, panes);
        }

        Assert.Contains("bool crossed = notices.Append(page.Left)", panes);
    }

    // The live store decides how many books a row has: 3 of 3 is whole on a screen that fits 4; 3 of 4, or none of 1, is not.
    [Theory]
    [InlineData(3, 3, 4, true)]
    [InlineData(4, 9, 4, true)]
    [InlineData(1, 1, 4, true)]
    [InlineData(3, 4, 4, false)]
    [InlineData(0, 1, 4, false)]
    public void A_screen_shows_whole_covers_when_all_that_fit_or_all_there_are_stand_on_it(int standing, int books, int fits, bool whole) =>
        Assert.Equal(whole, DuoShopRules.ShowsWholeCovers(standing, books, fits));

    [Theory]
    [InlineData(88, 11, 4)]
    [InlineData(92, 11, 4)]
    [InlineData(118, 12, 9)]
    [InlineData(0, 12, 9)] // a grid cell without a fixed width
    public void A_narrow_cards_pill_is_smaller_so_on_your_shelf_stays_on_one_line(double card, double font, double side)
    {
        Assert.Equal((font, side), DuoShopRules.PillOf(card));
        Assert.True(card == 0 || 78 * font / 12 <= card - (2 * side)); // the words are about 78 wide at 12
    }

    // All books lost its chips and count after fold and unfold: the list keeps the native view of a header set to null, so moving that header view into the left screen threw on Android ("already has a parent") and the rest of the pass was lost.
    // The header is a host that never leaves the list, views move only through ViewMoves.MoveInto, and a pass that failed is done again.
    [Fact]
    public void The_shops_views_move_between_the_screens_in_one_shared_way_and_never_out_of_a_list_header()
    {
        string[] files = ["StorePage.Shape.cs", "StorePage.Panes.cs", "StorePage.Home.cs", "StorePage.AllBooks.cs", "StorePage.BookPage.cs"];
        string all = string.Join(' ', files.Select(StoreSource)) + AppSource("StorePage.xaml.cs");

        Assert.Equal(["AllBooksHeaderHost", "null"], Regex.Matches(all, @"AllBooksList\.Header = (\w+)").Select(m => m.Groups[1].Value).Distinct().Order(StringComparer.Ordinal));
        Assert.Matches(@"<CollectionView\.Header> (<!--.*?--> )?<VerticalStackLayout x:Name=""AllBooksHeaderHost""", AppSource("StorePage.xaml"));
        Assert.DoesNotMatch(@"Parent as Layout\)\?\.|\(Layout\)\w+\.Parent\)|BookRightColumn\.Children\.Clear", all);
        Assert.Contains("AllBooksLeft.MoveInto(AllBooksListHeader, 0)", all);
        Assert.Contains("next != _sizes || _halfAppliedFrom is not null", all);
    }

    // Board D5 (Slice 698 C3): the right screen heads the blurb "About this book" and the flags "Languages", each gone with what it heads; only the two-pane move takes them.
    [Fact]
    public void The_Duo_book_page_heads_the_blurb_and_the_flags_and_a_heading_goes_with_what_it_heads()
    {
        string xaml = AppSource("StorePage.xaml");
        string page = StoreSource("StorePage.BookPage.cs");
        string shape = StoreSource("StorePage.Shape.cs");

        Assert.Matches(@"<VerticalStackLayout x:Name=""BookRightColumn""[^>]*> (<!--.*?--> )?<Label x:Name=""BookAboutTitle"" [^>]*BookPage_About\}[^>]*HeadingLevel=""Level2"" /> <Label x:Name=""BookLanguagesTitle"" [^>]*TourWide_LanguagesTitle\}[^>]*HeadingLevel=""Level2"" />", xaml);
        Assert.Contains("View[] right = [BookAboutTitle, BookBlurb, BookLanguagesTitle, BookLanguages, BookLikeSection, BookInsideSection, BookAuthorSection];", shape);
        Assert.Contains("BookRightColumn.MoveInto(right[at], at);", shape);
        Assert.Contains("BookAboutTitle.IsVisible = _sizes.BookHeadings && BookBlurb.IsVisible;", page);
        Assert.Contains("BookLanguagesTitle.IsVisible = _sizes.BookHeadings && BookLanguages.IsVisible;", page);
        Assert.Equal(3, page.Split("ShowBookHeadings()").Length - 1); // the method, and one call where the flags and where the blurb are filled
        Assert.Contains("ShowBookHeadings();", shape); // a fold or turn with the page open
    }

    // Slice 794 (775d review): a phone and Windows show the blurb and the flags with no heading, so the headings are off there, not only inside a hidden column.
    [Theory]
    [InlineData(StoreShape.Phone, false)]
    [InlineData(StoreShape.Tablet, true)]
    [InlineData(StoreShape.Windows, false)]
    [InlineData(StoreShape.TwoPane, true)]
    public void Only_a_tablet_and_two_panes_head_the_blurb_and_the_flags(StoreShape shape, bool headed) =>
        Assert.Equal(headed, StoreLayout.SizesOf(shape, 867).BookHeadings);

    // Slice 775d batch 3 (mock Book): a phone's sizes never differ from the start, so ApplySizes never runs there; the xaml itself has the one-pane order: the flags under the facts in the details beside the cover, no heading on them or
    // the blurb, then Preview, the blurb, "Keep the story going", the two cards.
    [Fact]
    public void The_one_pane_book_page_reads_facts_flags_preview_blurb_then_the_cards()
    {
        string xaml = AppSource("StorePage.xaml");
        string[] order = ["x:Name=\"BookInfo\"", "x:Name=\"BookLanguages\"", "x:Name=\"BookPreviewButton\"", "x:Name=\"BookGetButton\"", "x:Name=\"BookBlurb\"", "x:Name=\"BookKeepGoingTitle\"", "x:Name=\"BookBuyCard\"", "x:Name=\"BookPlusCard\""];
        int[] at = order.Select(mark => xaml.IndexOf(mark, StringComparison.Ordinal)).ToArray();

        Assert.DoesNotContain(-1, at);
        Assert.Equal(at.Order(), at);
        Assert.DoesNotContain("PlaceBookHeadings", string.Join(' ', StoreSource("StorePage.Shape.cs"), AppSource("StorePage.xaml.cs")));
        Assert.Contains("BookButtons.MoveInto(BookBlurb, BookButtons.Children.IndexOf(BookKeepGoingTitle));", StoreSource("StorePage.Shape.cs"));
        // review #1: only a buyer's page (or one with no main button) has the blurb at the cards; Get, Try again, the ring and the strips stay above it
        Assert.Contains("PlaceBlurbInButtons(plan.Main is BookMain.Buy or BookMain.None);", StoreSource("StorePage.BookPage.cs"));
        Assert.Contains("Insert(atTheCards ? BookButtons.Children.IndexOf(BookKeepGoingTitle) : BookButtons.Children.Count, BookBlurb);", StoreSource("StorePage.BookPage.cs"));
        // Slice 794: a redraw that finds the blurb in its place leaves it there
        Assert.Contains("int wanted = atTheCards ? BookButtons.Children.IndexOf(BookKeepGoingTitle) - 1 : BookButtons.Children.Count - 1; if (at == wanted) { return;", StoreSource("StorePage.BookPage.cs"));
    }

    // Slice 775 part D (slice line: the tablet is not designed, so its screen stays): only the tablet has the blurb, its two headings and the flags at full width under the header; every other shape keeps its own place.
    [Theory]
    [InlineData(StoreShape.Phone, false)]
    [InlineData(StoreShape.Tablet, true)]
    [InlineData(StoreShape.Windows, false)]
    [InlineData(StoreShape.TwoPane, false)]
    public void Only_a_tablet_has_the_blurb_under_the_header(StoreShape shape, bool under) =>
        Assert.Equal(under, StoreLayout.SizesOf(shape, 867).BlurbUnderHeader);

    [Fact]
    public void A_tablet_book_page_puts_the_headings_the_blurb_and_the_flags_before_Inside_and_takes_them_back()
    {
        string shape = StoreSource("StorePage.Shape.cs");

        Assert.Contains("if (s.BlurbUnderHeader) { PlaceBlurbUnderHeader(s); }", shape);
        Assert.Contains("foreach (View view in (View[])[BookAboutTitle, BookBlurb, BookLanguagesTitle, BookLanguages]) { BookColumn.MoveInto(view, BookColumn.Children.IndexOf(BookInsideSection)); }", shape);
        Assert.Contains("if (!s.BlurbUnderHeader) { TakeBackBookHeadings(); }", shape);
        Assert.Contains("BookDetails.MoveInto(BookLanguages); } BookRightColumn.MoveInto(BookAboutTitle, 0); BookRightColumn.MoveInto(BookLanguagesTitle, 1);", shape);
        // a shape change with the page open puts a phone's blurb back where the last draw had it
        Assert.Contains("PlaceBlurbInButtons(_blurbAtTheCards);", shape);
        Assert.Contains("_blurbAtTheCards = atTheCards;", StoreSource("StorePage.BookPage.cs"));
    }

    // Slice 775d batch 3: the price in "This book" is one label with no FlexLayout around it (a FlexLayout in an Auto column measured too narrow and cut "$0.99" to "$0.9"); only the offer look wraps, on a full width row.
    [Fact]
    public void A_plain_price_is_one_label_and_only_an_offer_is_a_wrapping_line()
    {
        string source = StoreSource("BookPriceView.cs");

        Assert.Contains("Content = look.IsOffer ? NewOfferLine(look, price, fontSize, crossedId, tagId) : price;", source);
        Assert.Equal(1, Regex.Matches(source, "new FlexLayout").Count);
        Assert.Matches(@"FlexLayout NewOfferLine\(", source);
        Assert.Contains("Grid.SetColumnSpan(BookPriceHost, offer ? 2 : 1);", StoreSource("StorePage.BookPage.cs"));
    }

    // Board D5: "See all" stands beside "If you like this one" on two panes only, opens All books with no filter (which closes the book page) and is counted.
    [Fact]
    public void The_Duo_book_page_has_See_all_beside_If_you_like_this_one()
    {
        string page = StoreSource("StorePage.BookPage.cs");

        Assert.Contains("like_see_all", UiControls.All);
        Assert.Contains("NewSeeAll(AppResources.BookPage_IfYouLike, BookLikeSeeAllId, OnBookLikeSeeAll)", page);
        Assert.Contains("OpenAllBooks(null); }", page);
        Assert.Contains("_bookLikeSeeAll.IsVisible = duo;", StoreSource("StorePage.Shape.cs"));
        Assert.Contains("AddBookLikeSeeAll();", AppSource("StorePage.xaml.cs"));
        Assert.Equal(StorePaneRules.OpenAllBooks(StoreOpen.Home), StorePaneRules.OpenAllBooks(StorePaneRules.OpenBook(StoreOpen.Home, First)));
    }

    // Two panes: the right screen scrolls on its own, so another book starts it at the top too; the same book opened again (a rebuilt first book) keeps it.
    [Fact]
    public void Another_book_starts_the_right_screen_at_the_top_and_the_same_book_keeps_it()
    {
        string page = StoreSource("StorePage.BookPage.cs");

        Assert.Contains("bool otherBook = _bookRow?.Item.Id != row.Item.Id; _bookRow = row;", page);
        Assert.Contains("ScrollBookPageToTop(otherBook);", page);
        Assert.Matches(@"void ScrollBookPageToTop\(bool otherBook\) \{ BackgroundWork\.Run\([^{}]*BookScroll\.ScrollToAsync\(0, 0, false\)[^{}]*; if \(otherBook\) \{ BackgroundWork\.Run\([^{}]*BookRightScroll\.ScrollToAsync\(0, 0, false\)", page);
    }

    // Board D8: the rail title "My stories" is 600. Android draws the variable Fredoka's Bold attribute as regular, so the title takes the SemiBold face after its words are set.
    [Fact]
    public void The_shelf_title_takes_the_semibold_face_after_its_words_are_set() =>
        Assert.Contains("ContentTitle.Text = title; DinoFonts.ApplyBold(ContentTitle);", ShelfPageSource());

    // Slice 824: the strip "Checking prices" and the failure message give the same [StoreDuo] text, so a message that newly appears forgets the last line (Debug only) or no line says the fold is clear.
    [Fact]
    public void A_price_message_that_newly_appears_forgets_the_last_duo_line_in_debug_only()
    {
        string page = AppSource("StorePage.xaml.cs");
        int start = page.IndexOf("private void ApplyPricesNotice()", StringComparison.Ordinal);
        string body = page[start..page.IndexOf("ScheduleDuoLog();", start, StringComparison.Ordinal)];

        Assert.Contains("#" + "if DEBUG if ((failed && !failedWasShown) || (loading && !loadingWasShown)) { _lastDuoLine = null;", body);
        Assert.Contains("} #endif", body);
        Assert.True(body.IndexOf("_lastDuoLine = null;", StringComparison.Ordinal) > body.IndexOf("PricesLoadingBlock.IsVisible = loading;", StringComparison.Ordinal));
    }

    private static string StoreSource(string file) => AppSource("Store", file);

    private static string AppSource(params string[] path) =>
        Regex.Replace(File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])), @"\s+", " ");

    // The chip was recomputed only beside a rail or on the Duo: folding the Duo closed while unlocked left it hidden under the bar.
    [Fact]
    public void Every_chrome_apply_recomputes_the_unlock_chip_before_the_header_fits_its_title()
    {
        string page = ShelfPageSource();
        int apply = page.IndexOf("private void ApplyChromeCore(", StringComparison.Ordinal);
        string body = page[apply..page.IndexOf("_shelfHeader.Apply(chrome", apply, StringComparison.Ordinal)];

        Assert.Contains("MoveFlagAndChip(rail); ShowChip();", body);
    }

    private static string ShelfPageSource() =>
        Regex.Replace(File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "GalleryPage.xaml.cs")), @"\s+", " ");

    // C5, page by page beside the 84 rail (the panes' own space starts right of it): contents, columns, and the pane line on the fold.
    [Fact]
    public void Beside_the_rail_every_shop_page_fits_its_screens_and_the_line_stays_on_the_hinge()
    {
        StoreSizes sizes = StoreLayout.SizesOf(867, 613, windows: false, new FoldScreen(FoldDevice.Duo, true), new FoldGutter(433.5, 0), leftInset: 84);
        StorePanes panes = sizes.Panes!.Value;

        Assert.InRange(84 + panes.Left, 433, 433.5);
        Assert.Equal(867 - 84, panes.Total, 6);
        Assert.Equal(3, DuoShopRules.CardsAcross(panes.Left, StoreLayout.DuoSide, StoreLayout.DuoLeftCover, StoreLayout.DuoGap, StoreLayout.DuoLeftAcross)); // the home's left rows, All books' first row
        Assert.Equal(4, DuoShopRules.CardsAcross(panes.Right, StoreLayout.DuoSide, StoreLayout.DuoRightCover, StoreLayout.DuoGap, StoreLayout.DuoRightAcross)); // the home's right rows, the grid, "If you like this one"
        Assert.False(DuoShopRules.CrossesHinge(panes, StoreLayout.DuoSide, (3 * StoreLayout.DuoLeftCover) + (2 * StoreLayout.DuoGap)));
        Assert.False(DuoShopRules.CrossesHinge(panes, panes.Left + panes.Line + StoreLayout.DuoSide, (4 * StoreLayout.DuoRightCover) + (3 * StoreLayout.DuoGap)));
        Assert.False(DuoShopRules.CrossesHinge(panes, StoreLayout.DuoSide, sizes.BookCover)); // the book page's cover
        Assert.False(DuoShopRules.CrossesHinge(panes, DuoShopRules.LanguageButtonLeft(panes, 66), 66)); // the button of all three pages
    }

    [Fact]
    public void A_book_page_covers_both_screens_and_Back_returns_to_the_page_under_it()
    {
        StoreOpen home = StorePaneRules.OpenBook(StoreOpen.Home, First);
        StoreOpen all = StorePaneRules.OpenBook(StorePaneRules.OpenAllBooks(StoreOpen.Home), First);

        Assert.Equal((StoreRightPane.Book, First), (StorePaneRules.Resolve(home, twoPane: true, null).Right, StorePaneRules.Resolve(home, twoPane: true, null).BookId));
        Assert.Equal(StoreRightPane.HomeRows, StorePaneRules.Resolve(StorePaneRules.AfterBack(home, twoPane: true), twoPane: true, null).Right);
        Assert.Equal(StoreRightPane.BooksGrid, StorePaneRules.Resolve(StorePaneRules.AfterBack(all, twoPane: true), twoPane: true, null).Right);
    }

    [Theory]
    [InlineData(false, false, false, false, false, false, false)]
    [InlineData(true, false, false, false, true, false, false)]
    [InlineData(false, true, false, false, true, true, false)]
    [InlineData(false, false, true, false, true, true, false)]
    [InlineData(true, false, true, false, true, true, false)]
    [InlineData(false, false, false, true, true, true, true)]
    public void A_page_under_another_one_is_covered(bool allBooks, bool sheet, bool book, bool plus, bool home, bool grid, bool bookPage) =>
        Assert.Equal(new StoreCovered(home, grid, bookPage), StorePaneRules.Covered(allBooks, sheet, book, plus));

    // Slice 776: TalkBack and VoiceOver never reach the home or All books under the search page, and never the search page under a book or the Plus page.
    [Theory]
    [InlineData(false, false, false, true, true, false, false)]
    [InlineData(true, false, false, true, true, false, false)]
    [InlineData(false, true, false, true, true, false, true)]
    [InlineData(true, false, true, true, true, true, true)]
    public void The_search_page_covers_the_pages_under_it_and_is_covered_by_the_ones_over_it(bool allBooks, bool book, bool plus, bool home, bool grid, bool bookPage, bool search) =>
        Assert.Equal(new StoreCovered(home, grid, bookPage, search), StorePaneRules.Covered(allBooks, filterSheet: false, book, plus, search: true));

    [Fact]
    public void The_preview_controls_close_button_and_content_fit_their_panes()
    {
        StorePanes panes = StoreLayout.PanesOf(867, 0, new FoldGutter(433.5, 0));

        Assert.Equal(256, DuoShopRules.PreviewControlsWidth);
        Assert.True(DuoShopRules.PreviewControlsWidth <= DuoShopRules.PreviewContentWidth(panes));
        Assert.True(DuoShopRules.CloseButtonClearsHinge(panes));
        Assert.Equal(1.9, DuoShopRules.PreviewLineHeight(rightToLeft: true));
        Assert.Equal(1.55, DuoShopRules.PreviewLineHeight(rightToLeft: false));
    }
}
