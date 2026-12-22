using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 part F3 (D3, D4, D5, D9): what each pane shows for what is open, what Back does, and that a fold or unfold keeps what is open.
public class StorePaneRulesTests
{
    private const string First = "first";

    private static StoreOpen Open(bool all = false, bool plus = false, params string[] books) => new(all, books, plus);

    [Fact]
    public void The_home_shows_the_first_book_in_the_right_pane_without_a_back_button_and_the_bar_under_the_left_pane()
    {
        StoreShown shown = StorePaneRules.Resolve(StoreOpen.Home, twoPane: true, First);

        Assert.Equal(StoreLeftPane.Home, shown.Left);
        Assert.Equal(StoreRightPane.FirstBook, shown.Right);
        Assert.Equal(First, shown.BookId);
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
        Assert.True(shown.BarShown); // DuoMain: the book is beside the home and its bar
    }

    [Fact]
    public void All_books_shows_the_filters_at_the_right_and_no_bar()
    {
        StoreShown shown = StorePaneRules.Resolve(Open(all: true), twoPane: true, First);

        Assert.Equal(StoreLeftPane.AllBooks, shown.Left);
        Assert.Equal(StoreRightPane.Filters, shown.Right);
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
        Assert.Equal(StoreRightPane.Filters, StorePaneRules.Resolve(back, twoPane: true, First).Right);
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
        Assert.Equal(StoreRightPane.FirstBook, shown.Right);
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

        Assert.Equal(StoreRightPane.FirstBook, two.Right);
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
        Assert.Equal(StoreRightPane.Filters, back.Right);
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
        Assert.Equal(StoreRightPane.Filters, StorePaneRules.Resolve(all, twoPane: true, First).Right);
        StoreShown back = StorePaneRules.Resolve(StorePaneRules.AfterBack(all, twoPane: true), twoPane: true, First);
        Assert.Equal(StoreLeftPane.Home, back.Left);
        Assert.Equal(StoreRightPane.FirstBook, back.Right); // Back returns to the home with the first book
    }

    [Fact]
    public void With_no_home_book_the_right_pane_is_empty()
    {
        Assert.Equal(StoreRightPane.None, StorePaneRules.Resolve(StoreOpen.Home, twoPane: true, firstBookId: null).Right);
    }
}
