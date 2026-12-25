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

    /// <summary>The book's shop words in <see cref="ContentLanguage"/> of the pick and the app language.</summary>
    public static BookText TextOf(StoreItem item, string? pick, string appLanguage)
    {
        string language = ContentLanguage(pick, appLanguage);
        return new BookText(item.TitleIn(language) ?? item.Title, item.CreditsIn(language), item.BlurbIn(language));
    }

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
