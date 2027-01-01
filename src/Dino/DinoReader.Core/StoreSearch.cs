using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// Slice 776 A3: the store's search over the saved list, in the user's own story languages and the writer's original name, at the start of a word (anywhere in Chinese and Japanese).
/// Pure data: the page composes the words. Nothing typed leaves the phone.
/// </summary>
public static class StoreSearch
{
    /// <summary>A writer found: the name as shown (the content language's, else the original), the original beside it when it differs, and the marks for the typed letters.</summary>
    public sealed record AuthorHit(string Writer, string Shown, string? Original, SearchText.Mark? ShownMark, SearchText.Mark? OriginalMark, int BookCount);

    /// <summary>A story found: the title as shown (in the language it matched) and the mark in it.</summary>
    public sealed record StoryHit(StoreItem Item, string Language, string Title, SearchText.Mark? Mark);

    public sealed record Result(IReadOnlyList<AuthorHit> Authors, IReadOnlyList<StoryHit> Stories)
    {
        public bool IsEmpty => Authors.Count == 0 && Stories.Count == 0;
    }

    /// <summary>The traditional marker is not a writer (Decision 179): never listed, never found.</summary>
    private const string Traditional = "traditional";

    public static Result Empty { get; } = new([], []);

    /// <summary>
    /// What the typed words find among <paramref name="items"/>. <paramref name="storyLanguages"/> are the user's own story languages (first = the one the shop shows); a title in another language is never searched.
    /// A title is shown in the first of those languages it matches in; a writer by any of their names in those languages or the original name.
    /// </summary>
    public static Result Run(IReadOnlyList<StoreItem> items, string? query, IReadOnlyList<string> storyLanguages)
    {
        if (string.IsNullOrWhiteSpace(query) || SearchText.Fold(query).Text.Trim().Length == 0)
        {
            return Empty;
        }

        IReadOnlyList<string> languages = [.. storyLanguages.Select(UiLanguage.Resolve).Distinct(StringComparer.Ordinal)];
        StoreItem[] readable = [.. items.Where(item => item.IsReadable)];
        return new Result(AuthorsFor(readable, query, languages), StoriesFor(readable, query, languages));
    }

    private static List<StoryHit> StoriesFor(IEnumerable<StoreItem> items, string query, IReadOnlyList<string> languages)
    {
        List<StoryHit> hits = [];
        foreach (StoreItem item in items)
        {
            StoryHit? hit = StoryHitOf(item, query, languages);
            if (hit is not null)
            {
                hits.Add(hit);
            }
        }

        return [.. hits.OrderBy(hit => hit.Mark?.Start == 0 ? 0 : 1)]; // a title that starts with the words first; the list's order otherwise
    }

    private static StoryHit? StoryHitOf(StoreItem item, string query, IReadOnlyList<string> languages)
    {
        foreach (string language in languages)
        {
            string? title = item.TitleIn(language) ?? (string.Equals(UiLanguage.Resolve(item.Language), language, StringComparison.Ordinal) ? item.Title : null);
            if (title is not null && SearchText.Find(title, query, SearchText.SearchesAnywhere(language)) is { } mark)
            {
                return new StoryHit(item, language, title, mark);
            }
        }

        return null;
    }

    private static List<AuthorHit> AuthorsFor(IReadOnlyList<StoreItem> items, string query, IReadOnlyList<string> languages)
    {
        List<AuthorHit> hits = [];
        foreach (string writer in WritersOf(items))
        {
            AuthorHit? hit = AuthorHitOf(writer, items, query, languages);
            if (hit is not null)
            {
                hits.Add(hit);
            }
        }

        return hits;
    }

    /// <summary>Every writer once (first spelling, letter case ignored), in the list's order; the traditional marker is nobody.</summary>
    public static IReadOnlyList<string> WritersOf(IEnumerable<StoreItem> items) =>
        [.. items.SelectMany(BookPageRows.Writers).Where(name => !string.Equals(name, Traditional, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static AuthorHit? AuthorHitOf(string writer, IReadOnlyList<StoreItem> items, string query, IReadOnlyList<string> languages)
    {
        StoreItem[] theirs = [.. items.Where(item => BookPageRows.Writers(item).Contains(writer, StringComparer.OrdinalIgnoreCase))];
        string shown = NameIn(theirs, writer, languages[0]);
        bool same = string.Equals(shown, writer, StringComparison.Ordinal);
        SearchText.Mark? inShown = FindName(theirs, writer, query, languages[0]);
        SearchText.Mark? inOriginal = same ? null : SearchText.Find(writer, query, anywhere: false);
        bool byOtherName = inShown is null && inOriginal is null && languages.Skip(1).Any(language => FindName(theirs, writer, query, language) is not null);
        if (inShown is null && inOriginal is null && !byOtherName)
        {
            return null;
        }

        return new AuthorHit(writer, shown, same ? null : writer, inShown, inOriginal, theirs.Length);
    }

    // Only a name that really is Chinese or Japanese is searched anywhere; the original name (also the fallback) matches at a word start.
    private static SearchText.Mark? FindName(IReadOnlyList<StoreItem> items, string writer, string query, string language)
    {
        string name = NameIn(items, writer, language);
        bool anywhere = SearchText.SearchesAnywhere(language) && !string.Equals(name, writer, StringComparison.Ordinal);
        return SearchText.Find(name, query, anywhere);
    }

    /// <summary>The writer's name in <paramref name="language"/>: the listing's, else the original name (an older Worker or a writer with no names lists none).</summary>
    public static string NameIn(IEnumerable<StoreItem> items, string writer, string language) =>
        items.Select(item => item.AuthorNameIn(writer, language)).FirstOrDefault(name => name is not null) ?? writer;

    /// <summary>
    /// "A", "A and B", "A, B and C": the names joined for a sentence in <paramref name="appLanguage"/>. <paramref name="andPattern"/> is that language's "{0} and {1}"; the comma is its own too.
    /// </summary>
    public static string ListOf(IReadOnlyList<string> names, string andPattern, string appLanguage)
    {
        if (names.Count < 2)
        {
            return string.Concat(names);
        }

        string comma = UiLanguage.Resolve(appLanguage) switch { "ar" or "fa" => "\u060C ", "ja" or "zh" => "\u3001", _ => ", " };
        return string.Format(CultureInfo.InvariantCulture, andPattern, string.Join(comma, names.Take(names.Count - 1)), names[^1]);
    }
}
