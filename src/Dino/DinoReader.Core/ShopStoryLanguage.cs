namespace DinoReader.Core;

/// <summary>
/// Slice 698 part A: the pure rules of the shop's story language (Decisions 1-5, 8-9 of the slice). The shop's book content (titles, credits, the "about this book" text) follows the one story language; every
/// other word of the shop stays in the app language. Nothing here reads preferences: the caller passes the pick and the app language.
/// </summary>
public static class ShopStoryLanguage
{
    /// <summary>The language the shop's book content is in: the story language when there is one, else the app language.</summary>
    public static string ContentLanguage(string? pick, string appLanguage) =>
        string.IsNullOrWhiteSpace(pick) ? appLanguage : pick;

    /// <summary>The language of the shop home's and All books' title caches: the story language, so a switch refreshes them and each language has its own key.</summary>
    public static string TitleCacheLanguage(string? pick, string appLanguage) => ContentLanguage(pick, appLanguage);

    /// <summary>The words of one book in the shop's content language: its title (the listing's own when it has none in that language), the credit line and the "about this book" text (null when the listing has none). Buttons and prices are not here: they are app text.</summary>
    public sealed record BookText(string Title, string? Credits, string? Blurb);

    /// <summary>
    /// The book's shop words in <see cref="ContentLanguage"/> of the pick and the app language: the one place the app reads them (a card, the book page). <paramref name="titleIn"/> is the app's own title rule (the shipped-titles table
    /// before the listing's own title); without it the listing's title in that language, else its own.
    /// </summary>
    public static BookText TextOf(StoreItem item, string? pick, string appLanguage, Func<StoreItem, string, string>? titleIn = null)
    {
        string language = ContentLanguage(pick, appLanguage);
        return new BookText(titleIn?.Invoke(item, language) ?? item.TitleIn(language) ?? item.Title, item.CreditsIn(language), item.BlurbIn(language));
    }

    /// <summary>The book page's author line: the credits in the story language, empty (so the line is hidden) when the book has none; never a language name (board 5).</summary>
    public static string AuthorLine(BookText text) => text.Credits ?? string.Empty;

    /// <summary>The language of the shop's app text (buttons, chips, prices): always the app language, whatever the story language is.</summary>
    public static string AppTextLanguage(string? pick, string appLanguage) => appLanguage;

    /// <summary>The flags of the book page's Languages line (Slice 698 B3, board 5).</summary>
    public sealed record FlagsLine(IReadOnlyList<string> Shown, int More);

    /// <summary>The most flags the Languages line draws before "+N more".</summary>
    public const int MaxFlags = 4;

    /// <summary>The flags: the current language leads, then the user's other story languages in their order, then the book's other languages; at most <see cref="MaxFlags"/>, the rest counted in <c>More</c>. No names.</summary>
    public static FlagsLine Flags(IReadOnlyList<string> userLanguages, string current, IEnumerable<string> bookLanguages)
    {
        List<string> all = [.. new[] { current }.Concat(userLanguages).Concat(bookLanguages).Where(code => !string.IsNullOrWhiteSpace(code)).Distinct(StringComparer.Ordinal)];
        return new FlagsLine(all.Take(MaxFlags).ToList(), Math.Max(0, all.Count - MaxFlags));
    }

    /// <summary>The language a menu or switch choice saves: null (nothing happens) when nothing was chosen or the language is the one already shown.</summary>
    public static string? PickToSave(string shown, string? picked) =>
        string.IsNullOrWhiteSpace(picked) || string.Equals(picked, shown, StringComparison.Ordinal) ? null : picked;

    /// <summary>Whether a title or credit line is set right to left and so aligns to the right edge of its card (only the text and the pill under it; the card itself never mirrors).</summary>
    public static bool AlignsEnd(string? text) => TextDirection.StartsRightToLeft(text);

    /// <summary>The usage rule of <c>store_story_language</c>: the shop shows a story language other than the app language, and only the first time per language in one app run.</summary>
    public sealed class Counted
    {
        private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

        /// <summary>True when the shop is on screen, <paramref name="shown"/> differs from <paramref name="appLanguage"/> and was not yet counted in this run; the language is then remembered. A hidden shop never counts and never marks the language.</summary>
        public bool ShouldCount(string shown, string appLanguage, bool shopOnScreen)
        {
            if (!shopOnScreen || string.IsNullOrWhiteSpace(shown) || string.Equals(shown, appLanguage, StringComparison.Ordinal))
            {
                return false;
            }

            lock (_seen)
            {
                return _seen.Add(shown);
            }
        }
    }
}
