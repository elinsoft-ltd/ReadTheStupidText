namespace DinoReader.Core;

/// <summary>Translates one piece of text; the app plugs the on-device translator in here.</summary>
public delegate Task<string> PieceTranslator(string text, CancellationToken cancellationToken);

/// <summary>
/// Translates a story after speakers have been attributed in its own language (Slice 66, Decision 74).
/// Each sentence piece keeps its kind, character and source range (<see cref="Segment.SourceStart"/> to
/// <see cref="Segment.SourceEnd"/>, which the reading screen highlights), while its <see cref="Segment.Text"/>
/// becomes the translation the voice speaks. A translation too long for one speech chunk is cut into
/// several pieces that all keep the same source range, so the highlight stays on the source sentence.
/// </summary>
public static class StoryTranslation
{
    /// <summary>The longest spoken piece: the speech chunker keeps text up to this length in one chunk.</summary>
    public const int MaxSpokenChars = 200;

    private const string SentenceEnds = ".!?…؟।॥。！？";

    /// <summary>How many pieces are translated at once: the first audio waits for the whole story, so the wait is divided.</summary>
    public const int DefaultParallelism = 4;

    /// <summary>
    /// Translates every piece, up to <paramref name="maxParallel"/> at a time, and returns them in story order.
    /// Cancelling <paramref name="cancellationToken"/> (a stopped or superseded read) stops starting new pieces and throws
    /// <see cref="OperationCanceledException"/>.
    /// </summary>
    public static async Task<IReadOnlyList<SplitSegment>> TranslateAsync(
        IReadOnlyList<SplitSegment> pieces, PieceTranslator translate, CancellationToken cancellationToken, int maxParallel = DefaultParallelism)
    {
        using var gate = new SemaphoreSlim(Math.Max(1, maxParallel));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<IEnumerable<SplitSegment>>[] work = pieces.Select(p => GatedAsync(p, translate, gate, linked)).ToArray();
        try
        {
            IEnumerable<SplitSegment>[] done = await Task.WhenAll(work);
            return done.SelectMany(d => d).ToList();
        }
        catch
        {
            await linked.CancelAsync();
            ObserveAll(work);
            throw;
        }
    }

    /// <summary>
    /// <see cref="TranslateAsync"/> and then the speaker-first join (Slice 280, <see cref="SpeakerFirst.Join"/>): the translated story a Persian or Arabic read plays and shows comes out already in its
    /// reading order, built only from the pieces just translated. Any other language is returned as translated.
    /// A book that writes a dialogue line whole (<paramref name="writtenLines"/>, the language's table, Slice 491) has that line shown as written (<see cref="WrittenLines"/>): the join still orders the pieces, nothing is marked. A regrouped line a converted table has no entry for is passed, by key, to <paramref name="writtenLineMissed"/> (Core cannot report; the app counts it as a fallback) and keeps the join's own marking.
    /// </summary>
    public static async Task<IReadOnlyList<SplitSegment>> TranslateJoinedAsync(
        IReadOnlyList<SplitSegment> pieces, PieceTranslator translate, string? spokenLanguage, string? storyLanguage, string sourceText, IReadOnlyList<SentenceSpan> sentences,
        CancellationToken cancellationToken, int maxParallel = DefaultParallelism, IReadOnlyDictionary<string, string>? writtenLines = null,
        Action<string>? writtenLineMissed = null, IReadOnlyList<int>? pageStarts = null)
    {
        IReadOnlyList<SplitSegment> translated = await TranslateAsync(pieces, translate, cancellationToken, maxParallel);
        IReadOnlyList<SplitSegment> joined = SpeakerFirst.Join(translated, spokenLanguage, storyLanguage, sourceText, sentences, pageStarts);
        return writtenLines is null || !SpeakerFirst.Regroups(spokenLanguage, storyLanguage, translated: true)
            ? joined
            : WrittenLines.Apply(pieces, joined, SpeakerFirst.Lines(pieces, spokenLanguage, sourceText, sentences, pageStarts), writtenLines, writtenLineMissed);
    }

    // Lets the pieces that were cancelled by the first fault finish, so none of their exceptions goes unobserved.
    private static void ObserveAll(Task[] work)
    {
        foreach (Task task in work) _ = task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
    }

    private static async Task<IEnumerable<SplitSegment>> GatedAsync(
        SplitSegment piece, PieceTranslator translate, SemaphoreSlim gate, CancellationTokenSource linked)
    {
        CancellationToken cancellationToken = linked.Token;
        await gate.WaitAsync(cancellationToken);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await TranslatePieceAsync(piece, translate, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await linked.CancelAsync();
            throw;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Cuts spoken text into runs of whole sentences of at most <see cref="MaxSpokenChars"/> characters; a longer sentence is cut at a space (or anywhere, with none).</summary>
    public static IReadOnlyList<string> SplitSpoken(string text)
    {
        var runs = new List<string>();
        string current = string.Empty;
        foreach ((string sentence, string gap) in Sentences(text.Trim()).SelectMany(CutLong))
        {
            string joiner = gap.Contains('\n') || gap.Length == 0 ? gap : " ";
            if (current.Length > 0 && current.Length + joiner.Length + sentence.Length > MaxSpokenChars)
            {
                runs.Add(current);
                current = string.Empty;
            }

            // Slice 505: the gap a translation wrote between two sentences stays as written when it holds a line break (the pre-made clip's text hash is of the text as written: "\n\n", CRLF), any other gap is a space.
            // Slice 506: a full-width stop (Japanese, Chinese) needs no space after it, so the gap there is empty and stays empty.
            current = current.Length == 0 ? sentence : current + joiner + sentence;
        }

        if (current.Length > 0) runs.Add(current);
        return runs;
    }

    private static async Task<IEnumerable<SplitSegment>> TranslatePieceAsync(
        SplitSegment piece, PieceTranslator translate, CancellationToken cancellationToken)
    {
        if (!piece.Segment.Text.Any(char.IsLetter)) return [piece];
        string translated = (await translate(piece.Segment.Text, cancellationToken)).Trim();
        if (translated.Length == 0) return [piece];
        // A tag's translation with an action part (Slice 491) comes out as its two pieces, the saying and the action, each cut for speech on its own.
        IEnumerable<SplitSegment> parts = SpeakerFirst.SplitActionPiece(piece with { Segment = piece.Segment with { Text = translated } });
        return parts.SelectMany(part => SplitSpoken(part.Segment.Text).Select(text => part with { Segment = part.Segment with { Text = text } }));
    }

    // Each sentence with the whitespace gap, exactly as written, between it and the one before.
    private static IEnumerable<(string Text, string Gap)> Sentences(string text)
    {
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (!EndsSentence(text, i)) continue;
            yield return Trimmed(text[start..(i + 1)]);
            start = i + 1;
        }

        if (start < text.Length) yield return Trimmed(text[start..]);
    }

    private static (string Text, string Gap) Trimmed(string raw)
    {
        string text = raw.Trim();
        return (text, raw[..(raw.Length - raw.TrimStart().Length)]);
    }

    // A terminator ends a sentence at a space, at the end, or (CJK full-width marks) anywhere.
    private static bool EndsSentence(string text, int i)
    {
        if (!SentenceEnds.Contains(text[i])) return false;
        bool fullWidth = text[i] is '。' or '！' or '？';
        return fullWidth || i + 1 >= text.Length || char.IsWhiteSpace(text[i + 1]);
    }

    internal static IEnumerable<(string Text, string Gap)> CutLong((string Text, string Gap) item)
    {
        string sentence = item.Text;
        string gap = item.Gap;
        while (sentence.Length > MaxSpokenChars)
        {
            int cut = sentence.LastIndexOf(' ', MaxSpokenChars);
            bool hardCut = cut <= 0;
            if (hardCut) cut = char.IsLowSurrogate(sentence[MaxSpokenChars]) ? MaxSpokenChars - 1 : Devanagari.SafeCut(sentence, MaxSpokenChars); // Slice 546: never split a surrogate pair
            yield return (sentence[..cut].TrimEnd(), gap);
            // Slice 512: a hard cut inside a run with no spaces (ja, zh) leaves no gap: a space there would be added to the spoken text.
            gap = hardCut && !char.IsWhiteSpace(sentence[cut]) ? string.Empty : " ";
            sentence = sentence[cut..].TrimStart();
        }

        if (sentence.Length > 0) yield return (sentence, gap);
    }
}
