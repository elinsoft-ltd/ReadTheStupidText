namespace DinoReader.Core;

/// <summary>The three highlight rows of the store home (boards Main, MemberMain), in the order they show.</summary>
public enum StoreHighlightRow
{
    JustArrived,
    KidsFavourites,
    Popular,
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
    public static StoreHomePlan<T> Plan<T>(IReadOnlyList<T> rows, Func<T, StoreItem> itemOf, IReadOnlyList<string> justArrivedIds)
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

        return new StoreHomePlan<T>(free, highlights, Tiles(rows.Select(itemOf).ToList()));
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
