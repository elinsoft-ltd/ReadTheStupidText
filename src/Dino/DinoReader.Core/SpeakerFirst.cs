namespace DinoReader.Core;

/// <summary>
/// Speaker first (Slice 254, moved to translation time by Slice 280). Persian and Arabic say who speaks before what is said ("پیم گفت: ..."), so when a story is translated
/// into one of them a line written in the source's order, quote then dialogue tag (then the rest of the quote), is joined as tag, quote, quote (<see cref="Join"/>), once, as the translated
/// story is built: the page, the highlight and the pre-made clips all follow that one order and nothing reorders while reading.
/// Only the order of the pieces changes: every piece keeps its text, speaker and source range (so its clip), and the tag put in front of its quote is marked
/// (<see cref="SplitSegment.IntroducesQuote"/>) so the page shows a colon after it. Every quote with a tag that finishes its sentence is regrouped (Slice 491): the whole tag first, then every quote piece in order, whichever sentence the quote began in and whatever the tag says
/// (a tag whose translation holds an action part, <see cref="ActionMarker"/>, reads its saying part first and its action part after the quote: the owner's 2026-11-30 rule, the action is not "said"). The source sentence of a piece can then run backwards in that order, so a regrouped line's pieces all take the one sentence that shows the line
/// (<see cref="HighlightSentences"/>), and the saved manifests and the listening track's pages never go back; the live read keeps its mark forward with <see cref="HighlightMarks"/>.
/// </summary>
public static class SpeakerFirst
{
    /// <summary>Persian: «X گفت:» comes first (Slice 254, checked against its translations).</summary>
    public const string Persian = "fa";

    /// <summary>Arabic: «قال X:» comes first (Slice 254).</summary>
    public const string Arabic = "ar";

    /// <summary>
    /// Between the saying part and the action part of a dialogue tag's translation (Slice 491: «Pim said ⟂ and ran home»): a tag with an action is read as two narrator clips, the saying before the quote and the action after it.
    /// One named constant for the page, the audio, the dump and <c>check</c>.
    /// </summary>
    public const string ActionMarker = " ⟂ ";

    private static readonly HashSet<string> Languages = [Persian, Arabic];

    private const char ColonMark = ':';
    private const string TagStops = ".،,؛;。۔";
    private const string OpenEnded = "!?؟…";
    private const string ContinuingMarks = ",،";

    /// <summary>One piece of the regrouped list: the index it had, and whether it is a tag that now introduces its quote (so its stop becomes a colon).</summary>
    public sealed record Move(int Index, bool EndsWithColon = false);

    /// <summary>Whether a read in <paramref name="language"/> puts the speaker first.</summary>
    public static bool Applies(string? language) => language is not null && Languages.Contains(UiLanguage.Resolve(language));

    /// <summary>
    /// Whether a read of a story written in <paramref name="storyLanguage"/> is regrouped speaker first when spoken in <paramref name="spokenLanguage"/>:
    /// the language puts the speaker first, the read really is a translation, and <paramref name="translated"/> (a failed or skipped translation leaves the story as it was).
    /// The one decision the app and the sentence dump both use.
    /// </summary>
    public static bool Regroups(string? spokenLanguage, string? storyLanguage, bool translated) =>
        translated && Applies(spokenLanguage) && UiLanguage.Resolve(spokenLanguage) != UiLanguage.Resolve(storyLanguage);

    /// <summary>
    /// The translation-time join (Slice 280), the one function the app and the sentence dump both call: the translated <paramref name="translated"/> pieces of a story written in
    /// <paramref name="storyLanguage"/>, joined speaker first for <paramref name="spokenLanguage"/> using only the pieces there are (no new translation, no new clip); the same list for any other language.
    /// </summary>
    public static IReadOnlyList<SplitSegment> Join(
        IReadOnlyList<SplitSegment> translated, string? spokenLanguage, string? storyLanguage, string sourceText, IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<int>? pageStarts = null)
    {
        if (!Regroups(spokenLanguage, storyLanguage, translated: true))
        {
            return translated;
        }

        return Apply(translated, Plan(translated, spokenLanguage, sourceText, sentences, pageStarts), markTags: true, sourceText);
    }

    /// <summary>The story's own pieces in the order <see cref="Join"/> reads them in <paramref name="language"/> (texts untouched), so the animal sounds count a line the way the read hears it.</summary>
    public static IReadOnlyList<SplitSegment> JoinedSourceOrder(IReadOnlyList<SplitSegment> pieces, string? language, string sourceText, IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<int>? pageStarts = null) =>
        Applies(language) ? Apply(pieces, Plan(pieces, language, sourceText, sentences, pageStarts), markTags: false) : pieces;

    /// <summary>Whether a table value holds an action part after its saying part (<see cref="ActionMarker"/>).</summary>
    public static bool HasActionMark(string? value) => value is not null && value.Contains(ActionMarker);

    /// <summary>
    /// The saying part and the action part of a tag's translation, each trimmed. The action is empty (and the saying is the whole value, marker dropped) when the value has no <see cref="ActionMarker"/>
    /// or has nothing on one side of it.
    /// </summary>
    public static (string Saying, string Action) SplitAction(string value)
    {
        if (!HasActionMark(value))
        {
            return (value.Trim(), string.Empty);
        }

        string[] parts = value.Split(ActionMarker).Select(p => p.Trim()).ToArray();
        string action = string.Join(' ', parts.Skip(1).Where(p => p.Length > 0));
        return parts[0].Length > 0 && action.Length > 0 ? (parts[0], action) : (string.Join(' ', parts.Where(p => p.Length > 0)), string.Empty);
    }

    /// <summary>
    /// A narration piece whose translation holds the marker as its two pieces (the saying, then the action flagged <see cref="SplitSegment.ActionPart"/>), both keeping the tag's source range; any other piece as it is.
    /// </summary>
    public static IReadOnlyList<SplitSegment> SplitActionPiece(SplitSegment piece)
    {
        if (piece.Segment.Kind != SegmentKind.Narration || !HasActionMark(piece.Segment.Text))
        {
            return [piece];
        }

        (string saying, string action) = SplitAction(piece.Segment.Text);
        SplitSegment first = piece with { Segment = piece.Segment with { Text = saying } };
        return action.Length == 0 ? [first] : [first, piece with { Segment = piece.Segment with { Text = action }, ActionPart = true }];
    }

    /// <summary>
    /// The translated pieces and the story's own pieces (same count, same order) with every piece whose translation holds the marker cut in two, in step: the source piece is repeated and flagged for the action part,
    /// so a spoken piece still names the story piece it translates (the sentence dump, <c>join-audio</c>).
    /// </summary>
    public static (IReadOnlyList<SplitSegment> Translated, IReadOnlyList<SplitSegment> Source) ExpandActions(IReadOnlyList<SplitSegment> translated, IReadOnlyList<SplitSegment> source)
    {
        var outTranslated = new List<SplitSegment>(translated.Count);
        var outSource = new List<SplitSegment>(source.Count);
        for (int i = 0; i < translated.Count; i++)
        {
            IReadOnlyList<SplitSegment> parts = SplitActionPiece(translated[i]);
            outTranslated.AddRange(parts);
            outSource.AddRange(parts.Select(p => p.ActionPart ? source[i] with { ActionPart = true } : source[i]));
        }

        return (outTranslated, outSource);
    }

    /// <summary>
    /// The new order of the pieces: every index once, a tag first before the quote it belongs to, except the tags of a repeated speaker line dropped across a page turn (<see cref="DialogueLine.TagsDropped"/>), which are left out.
    /// Identity when the language does not put the speaker first. <paramref name="pageStarts"/> are the story text offsets where each page starts (<see cref="Story.PageStarts"/>); null means the text has no page turn.
    /// </summary>
    public static IReadOnlyList<Move> Plan(IReadOnlyList<SplitSegment> pieces, string? language, string sourceText, IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<int>? pageStarts = null) =>
        Scan(pieces, language, sourceText, sentences, null, pageStarts);

    /// <summary>
    /// The highlight sentence of each piece, in the order <see cref="Join"/> plays them (Slice 491): a piece of a regrouped line takes the sentence of the line's first piece in that order (its tag), the
    /// sentence a written line is shown under (<see cref="TranslatedStoryBuilder"/>), so the sentences never decrease; any other piece keeps the sentence holding its source start.
    /// </summary>
    public static IReadOnlyList<int> HighlightSentences(IReadOnlyList<SplitSegment> pieces, string? language, string sourceText, IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<int>? pageStarts = null)
    {
        var lines = new List<DialogueLine>();
        List<Move> order = Scan(pieces, language, sourceText, sentences, lines, pageStarts);
        var lineSentence = new Dictionary<int, int>();
        foreach (DialogueLine line in lines)
        {
            int shown = StorySentences.IndexAt(sentences, pieces[line.FirstHeard].Segment.SourceStart);
            line.Pieces.ToList().ForEach(i => lineSentence[i] = shown);
        }

        return order.Select(m => lineSentence.TryGetValue(m.Index, out int s) ? s : StorySentences.IndexAt(sentences, pieces[m.Index].Segment.SourceStart)).ToList();
    }

    /// <summary>
    /// One quote with its dialogue tag (Slice 491): the source indexes of its tag pieces and quote pieces, and whether the join puts the tag first (<see cref="Regrouped"/>) or leaves the line as written, quote first.
    /// <paramref name="TagsDropped"/> (Slice 695): the tag repeats the speaker line the page before ended with, so the join leaves it out: it is not heard or shown, and a written-line entry (tag plus quote) is not shown for the line.
    /// The pieces and key of the line stay the source's, so a table entry still matches it.
    /// </summary>
    public sealed record DialogueLine(IReadOnlyList<int> Tags, IReadOnlyList<int> Quotes, bool Regrouped, bool TagsDropped = false)
    {
        /// <summary>The first piece of the line the join plays: its first tag, or its first quote when the tags are dropped.</summary>
        public int FirstHeard => TagsDropped ? Quotes[0] : Tags[0];

        /// <summary>Every piece of the line in the order the story has them (a regrouped line's pieces lie side by side in the source).</summary>
        public IReadOnlyList<int> Pieces => [.. Quotes.Concat(Tags).Order()];
    }

    /// <summary>Every quote that has a tag finishing its sentence, in story order: the lines the book must write whole, speaker first (<see cref="WrittenLines"/>). Empty when the language does not put the speaker first.</summary>
    public static IReadOnlyList<DialogueLine> Lines(IReadOnlyList<SplitSegment> pieces, string? language, string sourceText, IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<int>? pageStarts = null)
    {
        var lines = new List<DialogueLine>();
        Scan(pieces, language, sourceText, sentences, lines, pageStarts);
        return lines;
    }

    private static List<Move> Scan(IReadOnlyList<SplitSegment> pieces, string? language, string sourceText, IReadOnlyList<SentenceSpan> sentences, List<DialogueLine>? lines, IReadOnlyList<int>? pageStarts)
    {
        var moves = new List<Move>(pieces.Count);
        int i = 0;
        while (i < pieces.Count)
        {
            i = Applies(language) && sentences.Count > 0
                ? AddGroup(moves, pieces, i, sourceText, sentences, lines, pageStarts)
                : AddPlain(moves, i, i);
        }

        return moves;
    }

    /// <summary>
    /// The pieces in the order of <paramref name="order"/>, every text untouched; with <paramref name="markTags"/> the tag put in front of its quote is marked
    /// (<see cref="SplitSegment.IntroducesQuote"/>, shown with a colon by <see cref="Colon"/>).
    /// A tag whose text is still the story's own words (no translation came back for it) keeps no mark when <paramref name="sourceText"/> is given: no colon on a fallback.
    /// </summary>
    public static IReadOnlyList<SplitSegment> Apply(IReadOnlyList<SplitSegment> pieces, IReadOnlyList<Move> order, bool markTags, string? sourceText = null)
    {
        return order.Select(m => markTags && m.EndsWithColon && !IsSourceText(pieces[m.Index], sourceText) ? pieces[m.Index] with { IntroducesQuote = true } : pieces[m.Index]).ToList();
    }

    // A quote (its pieces, then the tag that finishes its sentence, whatever the tag says, and whichever sentence the quote began in) is regrouped; any other piece stays where it is (Slice 491, way chosen 2026-11-30).
    private static int AddGroup(List<Move> moves, IReadOnlyList<SplitSegment> pieces, int first, string text, IReadOnlyList<SentenceSpan> sentences, List<DialogueLine>? lines, IReadOnlyList<int>? pageStarts)
    {
        if (pieces[first].Segment.Kind != SegmentKind.Quote)
        {
            return AddPlain(moves, first, first);
        }

        int quoteEnd = SameSpeakerEnd(pieces, first, pageStarts);
        int tagEnd = TagEnd(pieces, quoteEnd, sentences, pageStarts);
        if (tagEnd == quoteEnd || IntroducesNextQuote(pieces, tagEnd, first, text, pageStarts))
        {
            return AddPlain(moves, first, quoteEnd);
        }

        return AddRegrouped(moves, pieces, first, quoteEnd, tagEnd, text, sentences, lines, pageStarts);
    }

    // The tags in front, the quotes after them: "A," said Pim, "B," said Pim reads «Pim said, Pim said: A B», every piece kept.
    private static int AddRegrouped(List<Move> moves, IReadOnlyList<SplitSegment> pieces, int first, int quoteEnd, int tagEnd, string text, IReadOnlyList<SentenceSpan> sentences, List<DialogueLine>? lines, IReadOnlyList<int>? pageStarts)
    {
        int tagSentence = StorySentences.IndexAt(sentences, pieces[quoteEnd + 1].Segment.SourceStart);
        var tags = new List<int>(Enumerable.Range(quoteEnd + 1, tagEnd - quoteEnd));
        var quotes = new List<int>(Enumerable.Range(first, quoteEnd - first + 1));
        int last = tagEnd;
        while (EndsWithComma(pieces[last].Segment, text) && FollowingQuote(pieces, last, first, pageStarts) is { } next)
        {
            int nextEnd = SameSpeakerEnd(pieces, next, pageStarts);
            quotes.AddRange(Enumerable.Range(next, nextEnd - next + 1));
            last = nextEnd;
            int secondTag = TagEnd(pieces, nextEnd, sentences, pageStarts);
            if (secondTag == nextEnd || StorySentences.IndexAt(sentences, pieces[nextEnd + 1].Segment.SourceStart) != tagSentence)
            {
                break;
            }

            tags.AddRange(Enumerable.Range(nextEnd + 1, secondTag - nextEnd));
            last = secondTag;
        }

        (List<int> front, List<int> action) = OrderTags(tags, pieces);
        bool dropped = RepeatsSpeakerAcrossPage(pieces, first, tags, text, pageStarts);
        if (dropped)
        {
            front = [];
        }

        moves.AddRange(front.Select(k => new Move(k, EndsWithColon: k == front[^1])));
        moves.AddRange(quotes.Select(k => new Move(k)));
        moves.AddRange(action.Select(k => new Move(k)));
        lines?.Add(new DialogueLine(tags, quotes, Regrouped: true, TagsDropped: dropped));
        return last + 1;
    }

    // A tag with an action reads its saying part first and its action part after the quote (Slice 491, owner 2026-11-30); a tag with none reads whole, first.
    private static (List<int> Front, List<int> Action) OrderTags(List<int> tags, IReadOnlyList<SplitSegment> pieces)
    {
        List<int> saying = tags.Where(k => !pieces[k].ActionPart).ToList();
        List<int> action = saying.Count > 0 ? tags.Where(k => pieces[k].ActionPart).ToList() : [];
        return (action.Count > 0 ? saying : tags, action);
    }

    // The quote of the same speaker that follows the tag directly, or null.
    private static int? FollowingQuote(IReadOnlyList<SplitSegment> pieces, int tagEnd, int first, IReadOnlyList<int>? pageStarts)
    {
        int next = tagEnd + 1;
        bool follows = next < pieces.Count
            && !PageBreakBetween(pieces, tagEnd, next, pageStarts)
            && pieces[next].Segment.Kind == SegmentKind.Quote
            && pieces[next].Segment.CharacterId == pieces[first].Segment.CharacterId;
        return follows ? next : null;
    }

    private static int AddPlain(List<Move> moves, int from, int to)
    {
        moves.AddRange(Enumerable.Range(from, to - from + 1).Select(k => new Move(k)));
        return to + 1;
    }

    // The last quote piece of the same speaker that follows without anything between.
    // A page turn stops it (Slice 695): the next page's quote is a line of its own.
    private static int SameSpeakerEnd(IReadOnlyList<SplitSegment> pieces, int first, IReadOnlyList<int>? pageStarts)
    {
        int end = first;
        while (end + 1 < pieces.Count && pieces[end + 1].Segment.Kind == SegmentKind.Quote && pieces[end + 1].Segment.CharacterId == pieces[first].Segment.CharacterId
            && !PageBreakBetween(pieces, end, end + 1, pageStarts))
        {
            end++;
        }

        return end;
    }

    // The narration pieces that finish the quote's own sentence are its dialogue tag (the same rule the animal sounds use).
    // A page turn ends the sentence (Slice 695): a narration piece on the next page is never this quote's tag.
    private static int TagEnd(IReadOnlyList<SplitSegment> pieces, int quoteEnd, IReadOnlyList<SentenceSpan> sentences, IReadOnlyList<int>? pageStarts)
    {
        int sentence = StorySentences.IndexAt(sentences, pieces[quoteEnd].Segment.SourceEnd - 1);
        int last = quoteEnd;
        while (sentence >= 0 && last + 1 < pieces.Count && pieces[last + 1].Segment.Kind == SegmentKind.Narration && pieces[last + 1].Segment.SourceStart < sentences[sentence].End && !PageBreakBetween(pieces, last, last + 1, pageStarts))
        {
            last++;
        }

        return last;
    }

    // Whether a page starts between piece <paramref name="a"/> and piece <paramref name="b"/>: a real page boundary of the story (Story.PageStarts), never a blank line inside one page (paragraphs are blank-line separated too).
    internal static bool PageBreakBetween(IReadOnlyList<SplitSegment> pieces, int a, int b, IReadOnlyList<int>? pageStarts)
    {
        if (pageStarts is null)
        {
            return false;
        }

        int next = FirstAfter(pageStarts, pieces[a].Segment.SourceEnd);
        return next < pageStarts.Count && pageStarts[next] <= pieces[b].Segment.SourceStart;
    }

    // Slice 719: the page starts rise, and this is asked for every pair of pieces of a book, so the first one after a place is found by halving.
    private static int FirstAfter(IReadOnlyList<int> starts, int place)
    {
        int low = 0;
        int high = starts.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (starts[middle] > place)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }

    // Slice 695: a tag ending with a continuing mark, followed by the opening quote of another speaker, is the tag of the quote after it: it stays where it is written.
    private static bool IntroducesNextQuote(IReadOnlyList<SplitSegment> pieces, int tagEnd, int first, string text, IReadOnlyList<int>? pageStarts)
    {
        Segment tag = pieces[tagEnd].Segment;
        int next = tagEnd + 1;
        if (!EndsWithComma(tag, text) || next >= pieces.Count || pieces[next].Segment.Kind != SegmentKind.Quote || PageBreakBetween(pieces, tagEnd, next, pageStarts))
        {
            return false;
        }

        return pieces[next].Segment.CharacterId != pieces[first].Segment.CharacterId;
    }

    // Slice 695 (owner 2026-12-21): the same speaker goes on talking on the next page with the very same speaker line (Jack pages 5 and 6), so that page starts with the words and no second speaker line.
    private static bool RepeatsSpeakerAcrossPage(IReadOnlyList<SplitSegment> pieces, int first, List<int> tags, string text, IReadOnlyList<int>? pageStarts) =>
        first > 0
        && pieces[first - 1].Segment.Kind == SegmentKind.Quote
        && pieces[first - 1].Segment.CharacterId == pieces[first].Segment.CharacterId
        && PageBreakBetween(pieces, first - 1, first, pageStarts)
        && tags.All(k => !pieces[k].ActionPart)
        && LastTagOnPreviousPage(pieces, first, pageStarts) is { } before
        && Collapse(string.Concat(tags.Select(k => pieces[k].Segment.Text + " "))).Trim(TagStops.ToCharArray()) == before;

    // The speaker line the previous page ended with (its last narration piece, trimmed of its stop), or null when that page has none.
    private static string? LastTagOnPreviousPage(IReadOnlyList<SplitSegment> pieces, int first, IReadOnlyList<int>? pageStarts)
    {
        for (int k = first - 1; k >= 0 && (k == first - 1 || !PageBreakBetween(pieces, k, k + 1, pageStarts)); k--)
        {
            if (pieces[k].Segment.Kind == SegmentKind.Narration)
            {
                return Collapse(pieces[k].Segment.Text).Trim(TagStops.ToCharArray());
            }
        }

        return null;
    }

    private static bool EndsWithComma(Segment tag, string text)
    {
        int end = Math.Min(tag.SourceEnd, text.Length);
        string written = text[Math.Min(tag.SourceStart, end)..end].TrimEnd();
        return written.Length > 0 && ContinuingMarks.Contains(written[^1]);
    }

    // No translation came back for the piece, so it still reads as the story's own words.
    private static bool IsSourceText(SplitSegment piece, string? sourceText)
    {
        if (sourceText is null)
        {
            return false;
        }

        int start = Math.Min(piece.Segment.SourceStart, sourceText.Length);
        int end = Math.Clamp(piece.Segment.SourceEnd, start, sourceText.Length);
        return Collapse(piece.Segment.Text) == Collapse(sourceText[start..end]);
    }

    private static string Collapse(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The tag as the page shows it in front of its quote: its stop becomes a colon (Display only: the clip is looked up by the text as translated).</summary>
    public static string Colon(string tag)
    {
        string text = tag.TrimEnd();
        if (text.Length == 0 || OpenEnded.Contains(text[^1]) || text[^1] == ColonMark)
        {
            return tag;
        }

        string bare = TagStops.Contains(text[^1]) ? text[..^1].TrimEnd() : text;
        return bare + ColonMark;
    }
}
