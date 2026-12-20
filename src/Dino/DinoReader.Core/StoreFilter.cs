namespace DinoReader.Core;

/// <summary>The groups of the store's filters (Slice 648 D3, board 1c): Highlights, Themes, Age (owner decision 6, not on the boards) and Price, in the order the sheet and the panel show them.</summary>
public enum StoreFilterGroup
{
    Highlights,
    Themes,
    Age,
    Price,
}

/// <summary>The theme choices of the Themes group: the four themes a book carries, plus "Short reads", which is worked out from the minutes (no tag).</summary>
public enum StoreThemeChoice
{
    Bedtime,
    Animals,
    Funny,
    FairyTales,
    ShortReads,
}

/// <summary>The choices of the Price group: "Free" comes from the price, "Not on my shelf" from the device (the book is not downloaded).</summary>
public enum StorePriceChoice
{
    Free,
    NotOnShelf,
}

/// <summary>One filter the grown-up can switch on: its group and a key worked out from the choice (the tag name, the theme or price name, or "3-5" for an age range).</summary>
public readonly record struct StoreChoice(StoreFilterGroup Group, string Key)
{
    public static StoreChoice Highlight(StoreTag tag) => new(StoreFilterGroup.Highlights, tag.ToString());

    public static StoreChoice Theme(StoreThemeChoice theme) => new(StoreFilterGroup.Themes, theme.ToString());

    public static StoreChoice Age(int min, int max) => new(StoreFilterGroup.Age, $"{min}-{max}");

    public static StoreChoice Price(StorePriceChoice price) => new(StoreFilterGroup.Price, price.ToString());

    /// <summary>The tag of a Highlights choice, else null.</summary>
    public StoreTag? AsTag => Group == StoreFilterGroup.Highlights ? StoreTags.Parse(Key) : null;

    /// <summary>The theme of a Themes choice, else null.</summary>
    public StoreThemeChoice? AsTheme => Group == StoreFilterGroup.Themes && Enum.TryParse(Key, out StoreThemeChoice theme) ? theme : null;

    /// <summary>The price choice of a Price choice, else null.</summary>
    public StorePriceChoice? AsPrice => Group == StoreFilterGroup.Price && Enum.TryParse(Key, out StorePriceChoice price) ? price : null;

    /// <summary>The age range of an Age choice, else null.</summary>
    public (int Min, int Max)? AsAge
    {
        get
        {
            string[] parts = Key.Split('-');
            return Group == StoreFilterGroup.Age && parts.Length == 2 && int.TryParse(parts[0], out int min) && int.TryParse(parts[1], out int max) ? (min, max) : null;
        }
    }
}

/// <summary>What <see cref="StoreFilter.Offered{T}"/> returns for the sheet and the panel: the choices of each group that are shown, in display order; a group with none is left out.</summary>
public sealed record StoreOffer(IReadOnlyDictionary<StoreFilterGroup, IReadOnlyList<StoreChoice>> Groups)
{
    /// <summary>The choices offered in <paramref name="group"/> (empty when the group is hidden).</summary>
    public IReadOnlyList<StoreChoice> In(StoreFilterGroup group) => Groups.TryGetValue(group, out IReadOnlyList<StoreChoice>? choices) ? choices : [];
}

/// <summary>
/// Slice 648 D2, D3: the store's filter rules over the fetched list, so they work on the cached list offline. Choices inside one group widen (New or Popular), groups narrow each other (New and Bedtime).
/// The old age bands and the author picker are gone (the age ranges the books carry are the Age group; the book page's "From the same author" replaces the picker).
/// </summary>
public static class StoreFilter
{
    /// <summary>"Short reads" is every book of this many minutes or less; a book with no minutes is not one.</summary>
    public const int ShortReadMaxMinutes = 5;

    /// <summary>A theme (and "Short reads") is offered, and gets a home tile, only when at least this many books have it (owner decision 7).</summary>
    public const int MinBooksPerTheme = 3;

    /// <summary>Authors are the same when they differ only in letter case.</summary>
    public static bool SameAuthor(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the book is a short read (5 minutes or less).</summary>
    public static bool IsShortRead(StoreItem item) => item.Minutes is { } minutes && minutes <= ShortReadMaxMinutes;

    /// <summary>Whether the book has the theme; "Short reads" comes from the minutes.</summary>
    public static bool HasTheme(StoreItem item, StoreThemeChoice theme) => theme switch
    {
        StoreThemeChoice.ShortReads => IsShortRead(item),
        StoreThemeChoice.Bedtime => item.ThemeList.Contains(StoreTheme.Bedtime),
        StoreThemeChoice.Animals => item.ThemeList.Contains(StoreTheme.Animals),
        StoreThemeChoice.Funny => item.ThemeList.Contains(StoreTheme.Funny),
        StoreThemeChoice.FairyTales => item.ThemeList.Contains(StoreTheme.FairyTales),
        _ => false,
    };

    /// <summary>Whether one book passes one choice. <paramref name="onShelf"/> is whether the book is downloaded to this device.</summary>
    public static bool Matches(StoreItem item, StoreChoice choice, bool onShelf)
    {
        if (choice.AsTag is { } tag)
        {
            return item.TagList.Contains(tag);
        }

        if (choice.AsTheme is { } theme)
        {
            return HasTheme(item, theme);
        }

        if (choice.AsAge is { } age)
        {
            return item.AgeMin == age.Min && item.AgeMax == age.Max;
        }

        return choice.AsPrice switch
        {
            StorePriceChoice.Free => item.Sale == BookSale.Free,
            StorePriceChoice.NotOnShelf => !onShelf,
            _ => false,
        };
    }

    /// <summary>The rows that pass the selection, in list order: a group with no choice on filters nothing, a group with some passes a book that matches any of them, and a book must pass every such group.</summary>
    public static IReadOnlyList<T> Apply<T>(IEnumerable<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterSelection selection) =>
        rows.Where(row => selection.Groups.All(group => selection.In(group).Any(choice => Matches(itemOf(row), choice, onShelfOf(row))))).ToList();

    /// <summary>The same over plain items, for a caller that has no row (every book counts as not on the shelf unless <paramref name="onShelf"/> says otherwise).</summary>
    public static IReadOnlyList<StoreItem> Apply(IEnumerable<StoreItem> items, StoreFilterSelection selection, Func<StoreItem, bool>? onShelf = null) =>
        Apply(items, i => i, onShelf ?? (_ => false), selection);

    /// <summary>The live count of the "Show N books" button: how many rows pass the selection.</summary>
    public static int Count<T>(IEnumerable<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterSelection selection) =>
        Apply(rows, itemOf, onShelfOf, selection).Count;

    /// <summary>
    /// The choices the sheet and the panel offer. A choice no book in the list carries is not offered (a theme needs at least <see cref="MinBooksPerTheme"/> books), except one that is already on, which stays shown until it is removed.
    /// </summary>
    public static StoreOffer Offered<T>(IReadOnlyCollection<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterSelection selection)
    {
        var groups = new Dictionary<StoreFilterGroup, IReadOnlyList<StoreChoice>>();
        foreach (StoreFilterGroup group in Enum.GetValues<StoreFilterGroup>())
        {
            List<StoreChoice> shown = Candidates(group, rows.Select(itemOf))
                .Union(selection.In(group)) // a choice that is on stays shown so it can be turned off, even when no book carries it any more
                .Where(choice => selection.IsOn(choice) || Carried(choice, rows, itemOf, onShelfOf))
                .ToList();
            if (shown.Count > 0)
            {
                groups[group] = shown;
            }
        }

        return new StoreOffer(groups);
    }

    private static bool Carried<T>(StoreChoice choice, IEnumerable<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf)
    {
        int needed = choice.Group == StoreFilterGroup.Themes ? MinBooksPerTheme : 1;
        return rows.Count(row => Matches(itemOf(row), choice, onShelfOf(row))) >= needed;
    }

    // Every choice that could be shown, in display order; the age ranges are the ones the books carry, youngest first.
    private static IEnumerable<StoreChoice> Candidates(StoreFilterGroup group, IEnumerable<StoreItem> items) => group switch
    {
        StoreFilterGroup.Highlights => Enum.GetValues<StoreTag>().Select(StoreChoice.Highlight),
        StoreFilterGroup.Themes => Enum.GetValues<StoreThemeChoice>().Select(StoreChoice.Theme),
        StoreFilterGroup.Age => items.Where(i => i.AgeMin is not null && i.AgeMax is not null).Select(i => (Min: i.AgeMin!.Value, Max: i.AgeMax!.Value)).Distinct().Order().Select(a => StoreChoice.Age(a.Min, a.Max)),
        _ => Enum.GetValues<StorePriceChoice>().Select(StoreChoice.Price),
    };
}
