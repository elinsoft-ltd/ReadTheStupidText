using System.Globalization;

namespace DinoReader.Core;

/// <summary>The sorting choices of an author's page (Slice 776 part B).</summary>
public enum AuthorSort
{
    Popular,
    Newest,
    AToZ,
}

/// <summary>
/// Slice 776 part B (board Author): what an author's page lists and in what order, from the saved list alone (it works offline).
/// Original writers only (Decision 179): "Traditional" and a retelling credit beside it have no page, and a book with two writers is on both pages.
/// </summary>
public static class StoreAuthors
{
    /// <summary>An author's page: the name as shown (the story language's, else the original), the original beside it when it differs, and every readable book of the writer in list order.</summary>
    public sealed record Page(string Writer, string Name, string? Original, IReadOnlyList<StoreItem> Books);

    /// <summary>The page of <paramref name="writer"/> (letter case ignored), or null when no readable book has them as a writer (so "Traditional" and a retelling credit never get one).</summary>
    public static Page? PageOf(IEnumerable<StoreItem> items, string writer, string language)
    {
        StoreItem[] books = [.. items.Where(item => item.IsReadable && BookPageRows.Writers(item).Contains(writer.Trim(), StringComparer.OrdinalIgnoreCase))];
        if (books.Length == 0)
        {
            return null;
        }

        string own = BookPageRows.Writers(books[0]).First(name => string.Equals(name, writer.Trim(), StringComparison.OrdinalIgnoreCase));
        string shown = StoreSearch.NameIn(books, own, language);
        return new Page(own, shown, string.Equals(shown, own, StringComparison.Ordinal) ? null : own, books);
    }

    /// <summary>
    /// The books in the chosen order. Popular: the list's own popular tag first, then newest. Newest: by the date the list carries (<see cref="StoreItem.AddedAt"/>, the same one the home's rows use), a book with none last.
    /// A to Z: by the title as shown in <paramref name="language"/>, in that language's own sorting order (not by code point). Ties end on the book's id, so the order is the same every time.
    /// </summary>
    public static IReadOnlyList<StoreItem> Sorted(IEnumerable<StoreItem> books, AuthorSort sort, string language)
    {
        CompareInfo compare = CompareOf(language);
        Comparison<StoreItem> byTitle = (a, b) => compare.Compare(TitleShown(a, language), TitleShown(b, language), CompareOptions.IgnoreCase);
        Comparison<StoreItem> newestFirst = (a, b) => (b.AddedAt ?? DateTimeOffset.MinValue).CompareTo(a.AddedAt ?? DateTimeOffset.MinValue);
        Comparison<StoreItem> order = sort switch
        {
            AuthorSort.Popular => (a, b) => IsPopular(b).CompareTo(IsPopular(a)),
            AuthorSort.Newest => newestFirst,
            _ => byTitle,
        };

        List<StoreItem> list = [.. books];
        list.Sort((a, b) => FirstNonZero(order(a, b), sort == AuthorSort.AToZ ? 0 : newestFirst(a, b), byTitle(a, b), string.CompareOrdinal(a.Id, b.Id)));
        return list;
    }

    /// <summary>The title an author's page shows for a book: the story language's, else the listing's own.</summary>
    public static string TitleShown(StoreItem item, string language) => item.TitleIn(language) ?? item.Title;

    private static bool IsPopular(StoreItem item) => item.TagList.Contains(StoreTag.Popular);

    private static int FirstNonZero(params int[] steps) => steps.FirstOrDefault(step => step != 0);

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
}
