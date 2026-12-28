using System.Collections.Concurrent;

namespace DinoReader.Core;

/// <summary>
/// The books opened in this launch and the language each is written in (Slice 720 D2). Audio follows the family's languages for the whole shelf (Slice 267); an opened book also asks for the pack of its own
/// language, for that one book only, and keeps asking on every later pass (the hourly retry, the app return) until the pack is in. Thread-safe.
/// </summary>
public sealed class OpenedBookAudio
{
    private readonly ConcurrentDictionary<string, string> _own = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The book was opened; <paramref name="ownLanguage"/> is the language it is written in.</summary>
    public void Opened(string bookId, string ownLanguage) => _own[bookId] = BundledTranslations.Key(ownLanguage);

    /// <summary>The language an opened book is written in; null for a book not opened in this launch.</summary>
    public string? OwnLanguageOf(string bookId) => _own.GetValueOrDefault(bookId);

    /// <summary>Whether <paramref name="bookId"/> was opened and <paramref name="language"/> is its own.</summary>
    public bool AsksFor(string bookId, string language) => _own.TryGetValue(bookId, out string? own) && own == BundledTranslations.Key(language);

    /// <summary>Whether some opened book is written in <paramref name="language"/>.</summary>
    public bool AnyAsksFor(string language) => _own.Values.Contains(BundledTranslations.Key(language));

    /// <summary>The languages one opened book needs sound in: the family's, then its own when the family does not have it.</summary>
    public static IReadOnlyList<string> LanguagesOf(IEnumerable<string> family, string ownLanguage) =>
        [.. family.Append(BundledTranslations.Key(ownLanguage)).DistinctBy(BundledTranslations.Key)];

    /// <summary>The languages a pass runs in: the family's, then the own language of each opened book that still needs its pack (<paramref name="stillNeeded"/>: book id, language).</summary>
    public IReadOnlyList<string> RunLanguages(IEnumerable<string> family, Func<string, string, bool> stillNeeded) =>
        [.. family.Concat(_own.Where(book => stillNeeded(book.Key, book.Value)).Select(book => book.Value)).DistinctBy(BundledTranslations.Key)];

    /// <summary>The shelf books a run in <paramref name="language"/> may fetch: all of them for a family language, else only the opened books written in it.</summary>
    public ISet<string> ShelfFor(string language, IEnumerable<string> family, ISet<string> shelf)
    {
        string key = BundledTranslations.Key(language);
        return family.Any(member => BundledTranslations.Key(member) == key) ? shelf : shelf.Where(id => AsksFor(id, key)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The languages a save of the story languages takes out of the picture: each <paramref name="known"/> language (a state, a run or a Cancel mark) the family does not hold.</summary>
    public static IReadOnlyList<string> LeftFamily(IEnumerable<string> family, IEnumerable<string> known)
    {
        HashSet<string> kept = [.. family.Select(BundledTranslations.Key)];
        return [.. known.Where(code => !kept.Contains(BundledTranslations.Key(code))).Distinct()];
    }

    /// <summary>
    /// What happens to one such language's run (Slice 750 G), decided in the same locked step that acts on it. A live run that was never a family language's (<paramref name="liveOpenedOnly"/>) and still serves an opened
    /// book is left alone (<see cref="ShelfDropAction.Keep"/>: restarting it would throw away a download in flight); any other live run an opened book is written in is replaced by a quiet run for those books
    /// (<see cref="ShelfDropAction.Restart"/>: nothing else would fetch that pack); the rest is stopped.
    /// </summary>
    public ShelfDropAction ActionFor(string language, bool live, bool liveOpenedOnly) =>
        live && AnyAsksFor(language) ? (liveOpenedOnly ? ShelfDropAction.Keep : ShelfDropAction.Restart) : ShelfDropAction.Stop;

    /// <summary>Forgets the opened books that are no longer on the shelf (a removed book keeps no run asking for its own language); returns how many were forgotten.</summary>
    public int Forget(Func<string, bool> onShelf)
    {
        int forgotten = 0;
        foreach (string id in _own.Keys.Where(id => !onShelf(id)).ToList())
        {
            if (_own.TryRemove(id, out _))
            {
                forgotten++;
            }
        }

        return forgotten;
    }
}

/// <summary>What a save of the story languages does with the run of a language that left the family set.</summary>
public enum ShelfDropAction
{
    Stop,
    Restart,
    Keep,
}
