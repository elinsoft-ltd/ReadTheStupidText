using System.Globalization;

namespace DinoReader.Core;

/// <summary>The groups of the store's filters (Slice 648 D3, board 1c; Slice 776 part C, board Filters), in the order the sheet and the panel show them: Highlights, Themes, Price (Free, On offer, Not on my shelf), Paperback, Age and Author.</summary>
public enum StoreFilterGroup
{
    Highlights,
    Themes,
    Price,
    Paperback,
    Age,
    Author,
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

/// <summary>The choices of the Price group: "Free" comes from the price, "On offer" from the running offer the card shows, "Not on my shelf" from the device (the book is not downloaded).</summary>
public enum StorePriceChoice
{
    Free,
    OnOffer,
    NotOnShelf,
}

/// <summary>
/// One filter the grown-up can switch on: its group and a key worked out from the choice (the tag name, the theme or price name, "1-5" or "6-9" for an age filter, "Paperback", or a writer's original name for the Author group).
/// </summary>
public readonly record struct StoreChoice(StoreFilterGroup Group, string Key)
{
    public static StoreChoice Highlight(StoreTag tag) => new(StoreFilterGroup.Highlights, tag.ToString());

    public static StoreChoice Theme(StoreThemeChoice theme) => new(StoreFilterGroup.Themes, theme.ToString());

    public static StoreChoice Age(int min, int max) => new(StoreFilterGroup.Age, $"{min}-{max}");

    public static StoreChoice Price(StorePriceChoice price) => new(StoreFilterGroup.Price, price.ToString());

    /// <summary>"Paperback available" (Slice 776 part C).</summary>
    public static StoreChoice Paperback { get; } = new(StoreFilterGroup.Paperback, "Paperback");

    /// <summary>The Author filter: one writer, by the original name the list carries (never a translated name).</summary>
    public static StoreChoice Author(string writer) => new(StoreFilterGroup.Author, writer.Trim());

    /// <summary>The tag of a Highlights choice, else null.</summary>
    public StoreTag? AsTag => Group == StoreFilterGroup.Highlights ? StoreTags.Parse(Key) : null;

    /// <summary>The theme of a Themes choice, else null.</summary>
    public StoreThemeChoice? AsTheme => Group == StoreFilterGroup.Themes && Enum.TryParse(Key, out StoreThemeChoice theme) ? theme : null;

    /// <summary>The price choice of a Price choice, else null.</summary>
    public StorePriceChoice? AsPrice => Group == StoreFilterGroup.Price && Enum.TryParse(Key, out StorePriceChoice price) ? price : null;

    /// <summary>The writer of an Author choice, else null.</summary>
    public string? AsAuthor => Group == StoreFilterGroup.Author ? Key : null;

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
/// What the filters need to know beyond a book's own listing (Slice 776 part C): the language the paperback link is chosen in (the shop's story language, the same rule as the book page's paperback card)
/// and the books whose card shows a running offer (the page works the ids out from its rows; on an iPhone only from the checked offers).
/// </summary>
public sealed record StoreFilterContext(string Language, IReadOnlySet<string> OfferIds)
{
    /// <summary>English and no offers: what a caller with no rows of its own gets.</summary>
    public static StoreFilterContext None { get; } = new("en", new HashSet<string>());

    public bool IsOnOffer(StoreItem item) => OfferIds.Contains(item.Id);
}

/// <summary>
/// Slice 648 D2, D3; Slice 776 part C: the store's filter rules over the fetched list, so they work on the cached list offline. Choices inside one group widen (New or Popular), groups narrow each other (New and Bedtime).
/// The ages are 1-5 and 6-9 and a book is in one when its own range overlaps it.
/// </summary>
public static class StoreFilter
{
    /// <summary>"Short reads" is every book of this many minutes or less; a book with no minutes is not one.</summary>
    public const int ShortReadMaxMinutes = 5;

    /// <summary>A theme (and "Short reads") is offered, and gets a home tile, only when at least this many books have it (owner decision 7).</summary>
    public const int MinBooksPerTheme = 3;

    /// <summary>The two age filters of the board, youngest first.</summary>
    public static IReadOnlyList<(int Min, int Max)> AgeBands { get; } = [(1, 5), (6, 9)];

    /// <summary>Authors are the same when they differ only in letter case.</summary>
    public static bool SameAuthor(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the book is a short read (5 minutes or less).</summary>
    public static bool IsShortRead(StoreItem item) => item.Minutes is { } minutes && minutes <= ShortReadMaxMinutes;

    /// <summary>The detail of <c>filter_applied</c> for a choice (Slice 776 part C): "author" for any writer (never the name), "paperback", "on_offer", "age_1_5" and "age_6_9", else the choice's own id (<see cref="StoreUsage.FilterIdOf"/>).</summary>
    public static string UsageIdOf(StoreChoice choice) => choice.Group == StoreFilterGroup.Author ? AuthorUsageId : StoreUsage.FilterIdOf(choice);

    /// <summary>The <c>filter_applied</c> detail of the Author filter.</summary>
    public const string AuthorUsageId = "author";

    /// <summary>Whether the book's own age range overlaps <paramref name="min"/> to <paramref name="max"/> (8-10 overlaps 6-9); a book with no range is in no age filter.</summary>
    public static bool AgeOverlaps(StoreItem item, int min, int max) => item.AgeMin is { } from && item.AgeMax is { } to && from <= max && to >= min;

    /// <summary>Whether the book shows a paperback link for <paramref name="language"/>: the book page's own rule (<see cref="PaperbackLink.Choose"/>, that language's link, else the English one).</summary>
    public static bool HasPaperback(StoreItem item, string language) => item.PaperbackFor(language) is not null;

    /// <summary>Whether the writer is one of the book's original writers (letter case ignored); a traditional tale has none.</summary>
    public static bool HasWriter(StoreItem item, string writer) => BookPageRows.Writers(item).Contains(writer, StringComparer.OrdinalIgnoreCase);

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
    public static bool Matches(StoreItem item, StoreChoice choice, bool onShelf, StoreFilterContext? context = null)
    {
        StoreFilterContext known = context ?? StoreFilterContext.None;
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
            return AgeOverlaps(item, age.Min, age.Max);
        }

        if (choice.AsAuthor is { } writer)
        {
            return HasWriter(item, writer);
        }

        return choice.Group == StoreFilterGroup.Paperback ? HasPaperback(item, known.Language) : MatchesPrice(item, choice.AsPrice, onShelf, known);
    }

    private static bool MatchesPrice(StoreItem item, StorePriceChoice? price, bool onShelf, StoreFilterContext context) => price switch
    {
        StorePriceChoice.Free => item.Sale == BookSale.Free,
        StorePriceChoice.OnOffer => context.IsOnOffer(item),
        StorePriceChoice.NotOnShelf => !onShelf,
        _ => false,
    };

    /// <summary>The rows that pass the selection, in list order: a group with no choice on filters nothing, a group with some passes a book that matches any of them, and a book must pass every such group.</summary>
    public static IReadOnlyList<T> Apply<T>(IEnumerable<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterSelection selection, StoreFilterContext? context = null) =>
        rows.Where(row => selection.Groups.All(group => selection.In(group).Any(choice => Matches(itemOf(row), choice, onShelfOf(row), context)))).ToList();

    /// <summary>The same over plain items, for a caller that has no row (every book counts as not on the shelf unless <paramref name="onShelf"/> says otherwise).</summary>
    public static IReadOnlyList<StoreItem> Apply(IEnumerable<StoreItem> items, StoreFilterSelection selection, Func<StoreItem, bool>? onShelf = null, StoreFilterContext? context = null) =>
        Apply(items, i => i, onShelf ?? (_ => false), selection, context);

    /// <summary>The live count of the "Show N books" button: how many rows pass the selection.</summary>
    public static int Count<T>(IEnumerable<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterSelection selection, StoreFilterContext? context = null) =>
        Apply(rows, itemOf, onShelfOf, selection, context).Count;

    /// <summary>
    /// The choices the sheet and the panel offer. A choice no book in the list carries is not offered (a theme needs at least <see cref="MinBooksPerTheme"/> books), except one that is already on, which stays shown until it is removed.
    /// The Author group offers every writer once (a traditional tale is nobody) for the picker; the sheet draws it as one row.
    /// </summary>
    public static StoreOffer Offered<T>(IReadOnlyCollection<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterSelection selection, StoreFilterContext? context = null)
    {
        var groups = new Dictionary<StoreFilterGroup, IReadOnlyList<StoreChoice>>();
        foreach (StoreFilterGroup group in Enum.GetValues<StoreFilterGroup>())
        {
            List<StoreChoice> shown = Candidates(group, rows.Select(itemOf).ToList())
                .Union(selection.In(group)) // a choice that is on stays shown so it can be turned off, even when no book carries it any more
                .Where(choice => selection.IsOn(choice) || Carried(choice, rows, itemOf, onShelfOf, context))
                .ToList();
            if (shown.Count > 0)
            {
                groups[group] = shown;
            }
        }

        return new StoreOffer(groups);
    }

    private static bool Carried<T>(StoreChoice choice, IEnumerable<T> rows, Func<T, StoreItem> itemOf, Func<T, bool> onShelfOf, StoreFilterContext? context)
    {
        int needed = choice.Group == StoreFilterGroup.Themes ? MinBooksPerTheme : 1;
        return rows.Count(row => Matches(itemOf(row), choice, onShelfOf(row), context)) >= needed;
    }

    /// <summary>
    /// The writers the Author picker lists (Slice 776 part C, board AuthorPick), A to Z by the name shown in the first of <paramref name="languages"/> (the shop's story language). With no typed words every writer is listed (a traditional tale is nobody);
    /// with some, the writers the search finds by a name in any of the user's story languages or by the original name (<see cref="StoreSearch.Run"/>), with the typed letters marked. A book with two writers counts on both.
    /// </summary>
    public static IReadOnlyList<StoreSearch.AuthorHit> AuthorPick(IReadOnlyList<StoreItem> items, string? typed, IReadOnlyList<string> languages)
    {
        string shownLanguage = languages.Count > 0 ? languages[0] : "en";
        IEnumerable<StoreSearch.AuthorHit> hits = string.IsNullOrWhiteSpace(typed)
            ? StoreSearch.WritersOf(items).Select(writer => PlainHit(items, writer, shownLanguage))
            : StoreSearch.Run(items, typed, languages.Count > 0 ? languages : [shownLanguage]).Authors;
        CompareInfo compare = CompareOf(shownLanguage);
        return [.. hits.OrderBy(hit => hit.Shown, Comparer<string>.Create((a, b) => compare.Compare(a, b, CompareOptions.IgnoreCase))).ThenBy(hit => hit.Writer, StringComparer.Ordinal)];
    }

    private static StoreSearch.AuthorHit PlainHit(IReadOnlyList<StoreItem> items, string writer, string language)
    {
        StoreItem[] theirs = [.. items.Where(item => HasWriter(item, writer))];
        string shown = StoreSearch.NameIn(theirs, writer, language);
        return new StoreSearch.AuthorHit(writer, shown, string.Equals(shown, writer, StringComparison.Ordinal) ? null : writer, null, null, theirs.Length);
    }

    // A language the runtime has no sorting order for sorts with the invariant one.
    private static CompareInfo CompareOf(string language)
    {
        try
        {
            return CultureInfo.GetCultureInfo(UiLanguage.Resolve(language)).CompareInfo;
        }
        catch (CultureNotFoundException)
        {
            // no-fallback: an unknown culture name only means the invariant sorting order
            return CultureInfo.InvariantCulture.CompareInfo;
        }
    }

    // Every choice that could be shown, in display order.
    private static IEnumerable<StoreChoice> Candidates(StoreFilterGroup group, IReadOnlyList<StoreItem> items) => group switch
    {
        StoreFilterGroup.Highlights => Enum.GetValues<StoreTag>().Select(StoreChoice.Highlight),
        StoreFilterGroup.Themes => Enum.GetValues<StoreThemeChoice>().Select(StoreChoice.Theme),
        StoreFilterGroup.Price => Enum.GetValues<StorePriceChoice>().Select(StoreChoice.Price),
        StoreFilterGroup.Paperback => [StoreChoice.Paperback],
        StoreFilterGroup.Age => AgeBands.Select(band => StoreChoice.Age(band.Min, band.Max)),
        _ => StoreSearch.WritersOf(items).Select(StoreChoice.Author),
    };
}
