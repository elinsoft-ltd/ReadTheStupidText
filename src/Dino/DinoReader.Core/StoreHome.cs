namespace DinoReader.Core;

/// <summary>The three highlight rows of the store home (boards Main, MemberMain), in the order they show.</summary>
public enum StoreHighlightRow
{
    JustArrived,
    KidsFavourites,
    Popular,
}

/// <summary>The three rows on top of the store home (Slice 776 part C, board Main), in the order they show: Free books, On offer, Paperbacks. Each has "See all".</summary>
public enum StoreTopRow
{
    Free,
    OnOffer,
    Paperbacks,
}

/// <summary>The tiles of "Browse by theme", in the order of the board: the five theme choices, then Free. A tile opens All books with its filter on.</summary>
public enum StoreTile
{
    Bedtime,
    Animals,
    Funny,
    FairyTales,
    ShortReads,
    Free,
}

/// <summary>One highlight row of the home: which one and its books (never empty: a row with no books is not in the plan).</summary>
public sealed record StoreHomeRow<T>(StoreHighlightRow Kind, IReadOnlyList<T> Books);

/// <summary>What the store home shows, worked out from the list: the Free books row, the highlight rows that have books, and the theme tiles that qualify.</summary>
public sealed record StoreHomePlan<T>(IReadOnlyList<T> Free, IReadOnlyList<StoreHomeRow<T>> Highlights, IReadOnlyList<StoreTile> Tiles)
{
    /// <summary>The books whose card shows a running offer (Slice 776 part C); empty hides the On offer row.</summary>
    public IReadOnlyList<T> OnOffer { get; init; } = [];

    /// <summary>The books that show a paperback link; empty hides the Paperbacks row.</summary>
    public IReadOnlyList<T> Paperbacks { get; init; } = [];

    /// <summary>The top rows that have books, in order (Free books, On offer, Paperbacks).</summary>
    public IReadOnlyList<StoreTopRow> TopRows => [.. Enum.GetValues<StoreTopRow>().Where(row => BooksOf(row).Count > 0)];

    /// <summary>The books of a top row, empty when the row is hidden.</summary>
    public IReadOnlyList<T> BooksOf(StoreTopRow row) => row switch
    {
        StoreTopRow.Free => Free,
        StoreTopRow.OnOffer => OnOffer,
        _ => Paperbacks,
    };

    /// <summary>The Free books row shows whenever there is a free book (every free book, on every size).</summary>
    public bool ShowFree => Free.Count > 0;

    /// <summary>The books of a highlight row, empty when the row is hidden.</summary>
    public IReadOnlyList<T> BooksOf(StoreHighlightRow kind) => Highlights.FirstOrDefault(r => r.Kind == kind)?.Books ?? [];
}

/// <summary>
/// Slice 648 D1: the store home's rules, pure and over any rows that carry a <see cref="StoreItem"/> (the page passes its own rows, the tests plain items). A highlight row with no books is hidden; a theme tile
/// shows only when at least <see cref="StoreFilter.MinBooksPerTheme"/> books have the theme ("Short reads" included); the Free tile shows whenever there is a free book.
/// </summary>
public static class StoreHome
{
    /// <summary>The home plan. <paramref name="justArrivedIds"/> are the books a new-books notification opened the store for: they come first in the Just arrived row, then the other books tagged New, newest first.</summary>
    public static StoreHomePlan<T> Plan<T>(IReadOnlyList<T> rows, Func<T, StoreItem> itemOf, IReadOnlyList<string> justArrivedIds, Func<T, bool>? onOffer = null, Func<T, bool>? hasPaperback = null)
    {
        IReadOnlyList<T> free = rows.Where(r => itemOf(r).Sale == BookSale.Free).ToList();
        var highlights = new List<StoreHomeRow<T>>();
        foreach (StoreHighlightRow kind in Enum.GetValues<StoreHighlightRow>())
        {
            IReadOnlyList<T> books = BooksOf(kind, rows, itemOf, justArrivedIds);
            if (books.Count > 0)
            {
                highlights.Add(new StoreHomeRow<T>(kind, books));
            }
        }

        return new StoreHomePlan<T>(free, highlights, Tiles(rows.Select(itemOf).ToList()))
        {
            OnOffer = onOffer is null ? [] : rows.Where(onOffer).ToList(),
            Paperbacks = hasPaperback is null ? [] : rows.Where(hasPaperback).ToList(),
        };
    }

    /// <summary>The filter a tap on the tile opens All books with: a theme tile the Themes choice, the Free tile the Price choice Free.</summary>
    public static StoreChoice FilterOf(StoreTile tile) => tile switch
    {
        StoreTile.Bedtime => StoreChoice.Theme(StoreThemeChoice.Bedtime),
        StoreTile.Animals => StoreChoice.Theme(StoreThemeChoice.Animals),
        StoreTile.Funny => StoreChoice.Theme(StoreThemeChoice.Funny),
        StoreTile.FairyTales => StoreChoice.Theme(StoreThemeChoice.FairyTales),
        StoreTile.ShortReads => StoreChoice.Theme(StoreThemeChoice.ShortReads),
        _ => StoreChoice.Price(StorePriceChoice.Free),
    };

    /// <summary>The filter "See all" on a highlight row opens All books with.</summary>
    public static StoreChoice FilterOf(StoreHighlightRow row) => StoreChoice.Highlight(TagOf(row));

    /// <summary>The filter "See all" on the Free books row opens All books with.</summary>
    public static StoreChoice FreeFilter => StoreChoice.Price(StorePriceChoice.Free);

    /// <summary>The filter "See all" on a top row opens All books with: Free, On offer or Paperback available.</summary>
    public static StoreChoice FilterOf(StoreTopRow row) => row switch
    {
        StoreTopRow.Free => FreeFilter,
        StoreTopRow.OnOffer => StoreChoice.Price(StorePriceChoice.OnOffer),
        _ => StoreChoice.Paperback,
    };

    /// <summary>The detail of <c>store_row_opened</c> for "See all" on a top row: <c>free</c>, <c>on_offer</c> or <c>paperbacks</c>. Never a book, never a title.</summary>
    public static string RowOpenedDetail(StoreTopRow row) => row switch
    {
        StoreTopRow.Free => "free",
        StoreTopRow.OnOffer => "on_offer",
        _ => "paperbacks",
    };

    /// <summary>Every detail <c>store_row_opened</c> can carry (the Worker's list).</summary>
    public static IReadOnlyList<string> RowOpenedDetails { get; } = [.. Enum.GetValues<StoreTopRow>().Select(RowOpenedDetail)];

    /// <summary>The place of <paramref name="row"/> among the top rows of its own pane that are shown (0 = first): <paramref name="paneOf"/> gives a row's pane (one pane everywhere but the two-screen home).</summary>
    public static int SlotOf(StoreTopRow row, IEnumerable<StoreTopRow> shown, Func<StoreTopRow, int> paneOf) =>
        shown.Count(other => other < row && paneOf(other) == paneOf(row));

    /// <summary>What a late change does to the top rows that can change after the home was drawn (On offer, Paperbacks): add a row, take one away, or draw one again because its books changed. Free books are never part of it.</summary>
    public enum RowChange
    {
        None,
        Add,
        Remove,
        Replace,
    }

    /// <summary>The change for one row from the ids of the books it held (null = not drawn) to the ids it holds now (empty = hidden).</summary>
    public static RowChange ChangeOf(IReadOnlyList<string>? before, IReadOnlyList<string> now)
    {
        if (before is null)
        {
            return now.Count > 0 ? RowChange.Add : RowChange.None;
        }

        if (now.Count == 0)
        {
            return RowChange.Remove;
        }

        return before.SequenceEqual(now) ? RowChange.None : RowChange.Replace;
    }

    /// <summary>
    /// Where the page's vertical scroll must go when a row of <paramref name="height"/> appears at <paramref name="rowTop"/> (a negative height for a row taken away): a row that lies wholly above the top of the view moves what is on screen,
    /// so the scroll moves by its height and nothing on screen moves; a row at or below the top changes nothing.
    /// </summary>
    public static double ScrollAfterChange(double scrollY, double rowTop, double height)
    {
        double bottom = rowTop + Math.Abs(height);
        if (height >= 0)
        {
            return rowTop <= scrollY ? scrollY + height : scrollY;
        }

        if (bottom <= scrollY)
        {
            return scrollY + height; // the row was wholly above the view
        }

        return rowTop < scrollY ? rowTop : scrollY; // it reached into the view: the view starts where the row began
    }

    /// <summary>
    /// The same for the rows that changed in one pass. Every top is where the row lay before the pass, so each change counts on its own and those of one column add up. The two columns of two panes share one scroll, where they do not
    /// add up: the column that moves the view most decides.
    /// </summary>
    public static double ScrollAfterChanges(double scrollY, IEnumerable<(int Column, double Top, double Height)> changes)
    {
        double move = changes
            .GroupBy(change => change.Column)
            .OrderBy(column => column.Key)
            .Select(column => column.Sum(change => ScrollAfterChange(scrollY, change.Top, change.Height) - scrollY))
            .DefaultIfEmpty(0)
            .MaxBy(Math.Abs);
        return Math.Max(0, scrollY + move);
    }

    private static StoreTag TagOf(StoreHighlightRow row) => row switch
    {
        StoreHighlightRow.JustArrived => StoreTag.New,
        StoreHighlightRow.KidsFavourites => StoreTag.KidsFavourite,
        _ => StoreTag.Popular,
    };

    private static IReadOnlyList<T> BooksOf<T>(StoreHighlightRow kind, IReadOnlyList<T> rows, Func<T, StoreItem> itemOf, IReadOnlyList<string> justArrivedIds)
    {
        StoreTag tag = TagOf(kind);
        List<T> tagged = rows.Where(r => itemOf(r).TagList.Contains(tag)).ToList();
        if (kind != StoreHighlightRow.JustArrived)
        {
            return tagged;
        }

        List<T> arrived = justArrivedIds.Select(id => rows.FirstOrDefault(r => itemOf(r).Id == id)).Where(r => r is not null).Select(r => r!).Distinct().ToList();
        List<T> newest = tagged.Where(r => !arrived.Contains(r)).OrderByDescending(r => itemOf(r).AddedAt ?? DateTimeOffset.MinValue).ToList(); // stable: the list order breaks a tie
        return [.. arrived, .. newest];
    }

    private static IReadOnlyList<StoreTile> Tiles(IReadOnlyList<StoreItem> items)
    {
        var tiles = new List<StoreTile>();
        foreach (StoreThemeChoice theme in Enum.GetValues<StoreThemeChoice>())
        {
            if (items.Count(item => StoreFilter.HasTheme(item, theme)) >= StoreFilter.MinBooksPerTheme)
            {
                tiles.Add(Enum.Parse<StoreTile>(theme.ToString()));
            }
        }

        if (items.Any(item => item.Sale == BookSale.Free))
        {
            tiles.Add(StoreTile.Free);
        }

        return tiles;
    }
}
