namespace DinoReader.Core;

/// <summary>
/// Slice 557 (moved out of the Record intro page so a test runs it): the book's pieces cut for one language, mode and ticked set, kept once. A cut made for other choices is never returned, so a change of language,
/// mode or ticks cuts again.
/// </summary>
public sealed class RecordCutCache
{
    private (string Key, IReadOnlyList<RecordPiece> Pieces)? _cut;

    /// <summary>The key of a cut: the language, the mode and the ticked speakers in a fixed order.</summary>
    public static string KeyOf(string language, RecordChoice choice) => $"{language}|{choice.Mode}|{string.Join(',', choice.Ticked.Order(StringComparer.Ordinal))}";

    /// <summary>The cut made for <paramref name="key"/>, or null when there is none or it was made for other choices.</summary>
    public IReadOnlyList<RecordPiece>? Get(string key) => _cut is { } cut && cut.Key == key ? cut.Pieces : null;

    public void Set(string key, IReadOnlyList<RecordPiece> pieces) => _cut = (key, pieces);

    /// <summary>Forgets the cut (the story changed or the language was switched).</summary>
    public void Clear() => _cut = null;
}

/// <summary>What a language card's count line shows; the page picks the string for each kind (Slice 557).</summary>
public enum RecordCountKind
{
    /// <summary>Nothing recorded in that language yet.</summary>
    None,

    /// <summary>"<see cref="RecordCount.Done"/> of <see cref="RecordCount.Total"/>".</summary>
    Progress,

    /// <summary>The words could not be made: a tap tries again.</summary>
    Retry,

    /// <summary>Still being cut: a quiet mark, no number rather than a wrong one.</summary>
    Pending,

    /// <summary>No count, no mark.</summary>
    Blank,
}

public readonly record struct RecordCount(RecordCountKind Kind, int Done = 0, int Total = 0);

/// <summary>What the count of a speaker row shows (Slice 557): the line count with nothing recorded, the speaker's own progress (<see cref="Complete"/> when all are recorded), or a pending mark or blank while being cut.</summary>
public enum RecordSpeakerCountKind
{
    Pending,
    Blank,
    Lines,
    Progress,
}

public readonly record struct RecordSpeakerCount(RecordSpeakerCountKind Kind, int Done, int Total, bool Complete);

/// <summary>The content of the Record intro's language cards and speaker counts, returned as data: the page picks the strings and colours (Slice 557).</summary>
public static class RecordIntroRules
{
    /// <summary>
    /// The count line of a language card. Nothing recorded: None. Lines cut (<paramref name="cutProgress"/>): their progress. Words failed: a whole-page language counts pages, which every language shares
    /// (<paramref name="pagesProgress"/> is asked only then, and null means the source book is not cut yet), else Retry (per-line lines cannot be counted without the words: never a wrong "0 of N"). Otherwise Pending while
    /// <paramref name="cutPending"/>, else Blank.
    /// </summary>
    public static RecordCount LanguageCount(int recorded, RecordProgress? cutProgress, bool linesFailed, RecordMode mode, Func<RecordProgress?> pagesProgress, bool cutPending)
    {
        if (recorded == 0)
        {
            return new RecordCount(RecordCountKind.None);
        }

        if (cutProgress is { } progress)
        {
            return new RecordCount(RecordCountKind.Progress, progress.Done, progress.Total);
        }

        if (linesFailed)
        {
            return mode == RecordMode.WholePage && pagesProgress() is { } pages
                ? new RecordCount(RecordCountKind.Progress, pages.Done, pages.Total)
                : new RecordCount(RecordCountKind.Retry);
        }

        return new RecordCount(cutPending ? RecordCountKind.Pending : RecordCountKind.Blank);
    }

    /// <summary>The count of a speaker row: no lines yet (still being cut) is Pending or Blank; with nothing recorded the line count; with recordings the speaker's own progress, <c>Complete</c> when every line is done.</summary>
    public static RecordSpeakerCount SpeakerCount(int? lines, bool hasRecordings, Func<RecordProgress> progress, bool cutPending)
    {
        if (lines is not { } count)
        {
            return new RecordSpeakerCount(cutPending ? RecordSpeakerCountKind.Pending : RecordSpeakerCountKind.Blank, 0, 0, false);
        }

        if (!hasRecordings)
        {
            return new RecordSpeakerCount(RecordSpeakerCountKind.Lines, 0, count, false);
        }

        RecordProgress p = progress();
        return new RecordSpeakerCount(RecordSpeakerCountKind.Progress, p.Done, p.Total, p.Total > 0 && p.Done == p.Total);
    }
}
