namespace DinoReader.Core;

/// <summary>
/// Which words a parent's recording covers (Slice 279): a page and a run of that page's sentences, counted from 0 on the page (the sentence the page's text starts with is 0).
/// A recording made before Slice 279 covers its whole page; it keeps the key <see cref="OfPage"/> and its file name <c>rec-&lt;page&gt;.m4a</c>.
/// Since Slice 286 a clip also belongs to one story language (<see cref="Language"/>, a short code): the same sentences recorded in two languages are two clips.
/// </summary>
public readonly record struct StoryClipKey(int Page, int First, int Last, string Language)
{
    /// <summary>The story language the clip was recorded in; empty only for a key that names no language (a whole-page lookup that matches any).</summary>
    public string Language { get => _language ?? string.Empty; init => _language = value ?? string.Empty; }

    // A default(StoryClipKey) or an array element never ran the constructor: its field is null and reads as "" (and equals a key built with "").
    private readonly string? _language = Language ?? string.Empty;

    /// <summary>Slice 395: true when <see cref="First"/> and <see cref="Last"/> count the page's parts (its quote and narration segments, from 0) instead of its sentences: the clip stands in for those parts only,
    /// and its file name carries a <c>p</c> before the range (<c>rec-&lt;lang&gt;-&lt;page&gt;-p&lt;first&gt;-&lt;last&gt;.m4a</c>). Every key made before this slice has it false.</summary>
    public bool IsPart { get; init; }

    /// <summary>Slice 486: the line around the book this clip says (its title or its ending), null for a clip of the book's own pages. Such a clip belongs to no page: its range is 0 to 0 of page 0 and means nothing,
    /// it never overlaps a page's clip, and its file is <c>rec-&lt;lang&gt;-title.m4a</c> or <c>rec-&lt;lang&gt;-ending.m4a</c>.</summary>
    public SpokenLine? Line { get; init; }

    /// <summary>Whether the clip stands for whole sentences of a page: neither parts of one (<see cref="IsPart"/>) nor a line around the book (<see cref="Line"/>).</summary>
    public bool IsSentences => !IsPart && Line is null;

    /// <summary>Equal when page, range, kind, line and language match; a null and an empty language are the same.</summary>
    public bool Equals(StoryClipKey other) => Page == other.Page && First == other.First && Last == other.Last && Language == other.Language && IsPart == other.IsPart && Line == other.Line;

    public override int GetHashCode() => HashCode.Combine(Page, First, Last, Language, IsPart, Line);

    /// <summary>The key of the family's own <paramref name="line"/> (the title or the ending) in <paramref name="language"/> (Slice 486).</summary>
    public static StoryClipKey OfLine(SpokenLine line, string language) => new StoryClipKey(0, 0, 0, NoLanguage) { Line = line }.In(language);

    /// <summary>This key for <paramref name="language"/> (resolved to the app's short code).</summary>
    public StoryClipKey In(string language) => this with { Language = UiLanguage.Resolve(language) };

    /// <summary>The language of a key that names none (the pre-Slice-286 file names, a lookup that matches any language); said out loud so no caller forgets to give a language.</summary>
    public const string NoLanguage = "";

    /// <summary>The <see cref="Last"/> of a clip that covers its whole page, whatever the page's sentence count.</summary>
    public const int WholePage = int.MaxValue;

    /// <summary>The key of a recording that covers the whole of <paramref name="page"/> (today's one-clip-per-page recording).</summary>
    public static StoryClipKey OfPage(int page, string language) => new(page, 0, WholePage, language);

    /// <summary>The key of a clip that stands in for parts <paramref name="first"/> to <paramref name="last"/> of <paramref name="page"/> (Slice 395).</summary>
    public static StoryClipKey OfParts(int page, int first, int last, string language) => new(page, first, last, language) { IsPart = true };

    /// <summary>Whether this is a whole-page clip made before pieces existed (its file is <c>rec-&lt;page&gt;.m4a</c>).</summary>
    public bool IsWholePage => IsSentences && First == 0 && Last == WholePage;

    /// <summary>Whether the two clips of the same language and kind share a sentence (or a part, for two part clips), so only one of them can stand (clips of different languages never overlap).
    /// A part clip and a sentence clip never overlap, whatever sentences the parts lie in: saving one kind never removes the other.</summary>
    public bool Overlaps(StoryClipKey other) => Page == other.Page && Language == other.Language && IsPart == other.IsPart && Line == other.Line && First <= other.Last && other.First <= Last;

    /// <summary>Whether the key is a usable range (not negative, first not after last).</summary>
    public bool IsValid => Page >= 0 && First >= 0 && Last >= First;

    /// <summary>Whether the clip's sentences all exist on a page that now has <paramref name="sentenceCount"/> of them (for a part clip: its parts on a page with that many parts); a whole-page clip always fits.
    /// A clip that does not was recorded for other words: it is left in the story but neither plays nor counts as recorded.</summary>
    public bool FitsPage(int sentenceCount) => IsWholePage || Last < sentenceCount;
}
