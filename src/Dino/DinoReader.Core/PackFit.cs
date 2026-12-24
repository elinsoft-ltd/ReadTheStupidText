using System.Collections.Immutable;

namespace DinoReader.Core;

/// <summary>
/// Whether a sound pack was made for the text the phone holds (Slice 720 D3). The store's listing does not say which text a pack is for; only its manifest does, as the hash of every spoken piece at its place.
/// A book whose text is behind the store's can so still take a pack that says exactly its own words, and leave one that does not. The phone's texts come from the calls the reader itself makes. Pure.
/// </summary>
public static class PackFit
{
    /// <summary>
    /// The spoken pieces of <paramref name="story"/> read in <paramref name="language"/>, in the order a read from page 1 says them: the pieces as written for the book's own language, else its translation table's.
    /// Null when the book has no table for the language that covers every piece: it is not read in it, so no pack fits.
    /// </summary>
    public static async Task<IReadOnlyList<string>?> PhoneTextsAsync(Story story, string language, CancellationToken cancel)
    {
        string target = BundledTranslations.Key(language);
        IReadOnlyList<SplitSegment> pieces = StoryPieces.Of(story);
        if (BundledTranslations.Key(story.Language) == target)
        {
            return SpokenOf(pieces);
        }

        if (!BundledTranslations.Has(story, target) || BundledTranslations.MissesAny(story, target, pieces.Select(p => p.Segment.Text)))
        {
            return null;
        }

        IReadOnlyList<SentenceSpan> sentences = StorySentences.Build(story.Text, RecordSplitBook.RulesOf(story), story.BreakMap());
        return SpokenOf(await StoryTranslation.TranslateJoinedAsync(
            pieces, BundledTranslations.Compose(story, target, null), target, story.Language, story.Text, sentences, cancel,
            writtenLines: BundledTranslations.TableFor(story, target), pageStarts: story.PageStarts()));
    }

    /// <summary>
    /// True when every clip of <paramref name="audio"/> says the phone's piece at its place and the phone's last piece has a clip. A line added, removed or changed moves or changes a piece, so such a pack does not
    /// fit; a hole in the middle (a piece the pack never had a clip for) is no mismatch.
    /// </summary>
    public static bool Fits(PremadeAudio audio, IReadOnlyList<string>? phoneTexts)
    {
        if (phoneTexts is not { Count: > 0 })
        {
            return false;
        }

        int matched = Enumerable.Range(0, phoneTexts.Count).Count(index => audio.ClipAt(index, phoneTexts[index]) is not null);
        return matched == audio.Count && audio.Has(phoneTexts.Count - 1);
    }

    private static List<string> SpokenOf(IReadOnlyList<SplitSegment> pieces) => pieces.Select(p => p.Segment.Text).Where(PremadeAudio.IsSpoken).ToList();
}

/// <summary>
/// The packs that were fetched for a book whose text is behind and did not fit it (Slice 720 D3): one per book and language, with the pack's version and the state of the phone's text then. The same pack is not
/// fetched again until one of the two changes. Immutable; <see cref="Serialize"/> is what the app keeps in one preference.
/// </summary>
public sealed class PackRejections
{
    private const char Line = '\n';
    private const char Part = '|';

    public static readonly PackRejections None = new(ImmutableDictionary<string, string>.Empty);

    private readonly ImmutableDictionary<string, string> _byPack;

    private PackRejections(ImmutableDictionary<string, string> byPack) => _byPack = byPack;

    /// <summary>Reads what <see cref="Serialize"/> wrote; a line it cannot read is left out.</summary>
    public static PackRejections Parse(string? saved) =>
        new((saved ?? string.Empty).Split(Line, StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split(Part, 2)).Where(parts => parts.Length == 2)
            .GroupBy(parts => parts[0], StringComparer.Ordinal).ToImmutableDictionary(group => group.Key, group => group.Last()[1]));

    /// <summary>This record with the pack added; it replaces what was known for that book and language.</summary>
    public PackRejections With(string bookId, string language, int packVersion, string textState) =>
        new(_byPack.SetItem(KeyOf(bookId, language), StateOf(packVersion, textState)));

    /// <summary>Whether exactly this pack version was found not to fit exactly this text.</summary>
    public bool Holds(string bookId, string language, int packVersion, string textState) =>
        _byPack.TryGetValue(KeyOf(bookId, language), out string? state) && state == StateOf(packVersion, textState);

    public string Serialize() => string.Join(Line, _byPack.Select(pair => $"{pair.Key}{Part}{pair.Value}").Order(StringComparer.Ordinal));

    private static string KeyOf(string bookId, string language) => PackRepairLog.Key(bookId, BundledTranslations.Key(language));

    private static string StateOf(int packVersion, string textState) => $"{packVersion}{Part}{textState}";
}
