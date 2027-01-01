namespace DinoReader.Core;

/// <summary>What the store's left pane shows in two panes (and what lies under every page on a phone): the home or All books.</summary>
public enum StoreLeftPane
{
    Home,
    AllBooks,
}

/// <summary>
/// What the right pane holds in two panes. Slice 698 C: the home and All books fill both panes themselves (<see cref="HomeRows"/>: Kids' favourites and Popular; <see cref="BooksGrid"/>: the 4-across grid), and a book page is one page over both panes
/// (cover and buttons at the left, About and the rest at the right: <see cref="Book"/>). <see cref="FirstBook"/> and <see cref="Filters"/> are no longer answered; they stay so a stored name or an old test still parses.
/// </summary>
public enum StoreRightPane
{
    None,
    FirstBook,
    Book,
    Filters,
    Plus,
    HomeRows,
    BooksGrid,
}

/// <summary>What Back does next.</summary>
public enum StoreBackStep
{
    Nothing,
    ClosePlus,
    PopBook,
    CloseBooks,
    CloseAllBooks,
}

/// <summary>
/// What is open in the store, whatever its shape (Slice 648 F3, D9): All books, the books opened one over another (the last is on screen) and the Dino Plus page. This one record is what a fold or unfold keeps; the shape only decides how it is drawn
/// (<see cref="StorePaneRules.Resolve"/>), so folding and unfolding never lose the open book, the page the filters belong to or the Plus page. The chosen filters, the plan chosen, a purchase or download and the preview's page live in their own owners (the page's
/// selection, <c>StoreRow</c>, the reading page) and a fold touches none of them.
/// </summary>
public sealed record StoreOpen(bool AllBooks, IReadOnlyList<string> Books, bool Plus)
{
    public static readonly StoreOpen Home = new(false, [], false);

    public string? TopBook => Books.Count > 0 ? Books[^1] : null;
}

/// <summary>What the store draws for a <see cref="StoreOpen"/>: the left pane, the right pane (and which book), whether the right pane has a back button, and whether the bottom bar is drawn under the left pane.</summary>
public readonly record struct StoreShown(StoreLeftPane Left, StoreRightPane Right, string? BookId, bool RightBack, bool BarShown);

/// <summary>Which of the store's pages lie under another one, and so leave the accessibility tree.</summary>
public readonly record struct StoreCovered(bool Home, bool AllBooks, bool BookPage, bool Search = false, bool FilterSheet = false);

/// <summary>The rules of the store's panes (Slice 648 F3, D3, D4, D5, D8 and D9), pure.</summary>
public static class StorePaneRules
{
    /// <summary>
    /// What is covered, from the pages that are visible. It does not ask for the shape: the book page is one opaque page over the whole window on one pane and on two (Slice 698 C3), so it covers the home and All books in both.
    /// <paramref name="plus"/> is the Dino Plus page or the member sheet; <paramref name="search"/> the search page (Slice 776), which covers the home and All books; <paramref name="authorPick"/> the writers' list (Slice 776 part C), a page over the filter sheet, the filter panel and All books.
    /// </summary>
    public static StoreCovered Covered(bool allBooks, bool filterSheet, bool bookPage, bool plus, bool search = false, bool authorPick = false)
    {
        bool over = filterSheet || bookPage || plus || authorPick;
        return new StoreCovered(Home: allBooks || search || over, AllBooks: search || over, BookPage: plus || authorPick, Search: search && over, FilterSheet: authorPick);
    }

    /// <summary>
    /// What is drawn. On a phone (<paramref name="twoPane"/> false) there is one pane: the top book or the Plus page covers the home or All books. In two panes: the left pane is the home or All books; the right pane is the Plus page (it covers both), else the top
    /// book, else (on All books) the grid, else (on the home) the rows that did not fit the left pane (Slice 698 C). The bar is drawn on the home only, under the left pane (the boards draw none on All books or Dino Plus; a book page fills both panes, so the bar would cover its left pane's buttons).
    /// </summary>
    public static StoreShown Resolve(StoreOpen open, bool twoPane, string? firstBookId)
    {
        StoreLeftPane left = open.AllBooks ? StoreLeftPane.AllBooks : StoreLeftPane.Home;
        if (!twoPane)
        {
            StoreRightPane over = open.Plus ? StoreRightPane.Plus : open.TopBook is not null ? StoreRightPane.Book : StoreRightPane.None;
            return new StoreShown(left, over, open.Plus ? null : open.TopBook, RightBack: false, BarShown: true);
        }

        bool bar = !open.AllBooks && !open.Plus && open.TopBook is null;
        if (open.Plus)
        {
            return new StoreShown(left, StoreRightPane.Plus, null, RightBack: true, bar);
        }

        if (open.TopBook is { } book)
        {
            return new StoreShown(left, StoreRightPane.Book, book, RightBack: true, bar);
        }

        // Slice 698 C (boards D1, D4): nobody peeks at a first book any more and the filters are chips; the right pane carries the rest of the rows or the grid.
        return new StoreShown(left, open.AllBooks ? StoreRightPane.BooksGrid : StoreRightPane.HomeRows, null, RightBack: false, bar);
    }

    /// <summary>A book opened from the home, All books, the right pane or another book's rows; the book already on top is not pushed twice.</summary>
    public static StoreOpen OpenBook(StoreOpen open, string id) =>
        open.TopBook == id ? open : open with { Books = [.. open.Books, id] };

    /// <summary>All books opened from the home: the book open at the right (and the books behind it) close so the filters show (D5); Back from All books returns to the home with its first book. The Plus page is not touched here.</summary>
    public static StoreOpen OpenAllBooks(StoreOpen open) => open with { AllBooks = true, Books = [] };

    /// <summary>The grown-up acts on the book shown at the right before anybody tapped one (Free preview, Get, Buy): it becomes an opened book, so a fold keeps it (D9).</summary>
    public static StoreOpen Promote(StoreOpen open, string firstBookId) => OpenBook(open, firstBookId);

    public static StoreOpen OpenPlus(StoreOpen open) => open with { Plus = true };

    /// <summary>What Back does: the Plus page closes first, then the books (in two panes one at a time, back to the book before it; on a phone the page closes whatever lay under it), then All books.</summary>
    public static StoreBackStep NextBack(StoreOpen open, bool twoPane)
    {
        if (open.Plus)
        {
            return StoreBackStep.ClosePlus;
        }

        if (open.Books.Count > 0)
        {
            return twoPane ? StoreBackStep.PopBook : StoreBackStep.CloseBooks;
        }

        return open.AllBooks ? StoreBackStep.CloseAllBooks : StoreBackStep.Nothing;
    }

    /// <summary>The state after Back (the step <see cref="NextBack"/> names).</summary>
    public static StoreOpen AfterBack(StoreOpen open, bool twoPane) => NextBack(open, twoPane) switch
    {
        StoreBackStep.ClosePlus => open with { Plus = false },
        StoreBackStep.PopBook => open with { Books = [.. open.Books.Take(open.Books.Count - 1)] },
        StoreBackStep.CloseBooks => open with { Books = [] },
        StoreBackStep.CloseAllBooks => open with { AllBooks = false },
        _ => open,
    };

    /// <summary>
    /// A fold or an unfold keeps what is open (D9): the same <see cref="StoreOpen"/> is drawn in the other shape. Folding with only the first book shown (nobody tapped one) shows the home, folding with a book tapped shows that book's page; unfolding with a book
    /// page open shows the home (or All books, when the book was opened from there) at the left and that book at the right.
    /// </summary>
    public static StoreShown AfterFold(StoreOpen open, bool nowTwoPane, string? firstBookId) => Resolve(open, nowTwoPane, firstBookId);

    /// <summary>Whether the page's back button (the right pane's, drawn only while a book or the Plus page was opened by a tap) is shown.</summary>
    public static bool RightBackShown(StoreOpen open, bool twoPane) => twoPane && (open.Plus || open.Books.Count > 0);
}
