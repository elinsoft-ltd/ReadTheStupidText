namespace DinoReader.Core;

/// <summary>
/// Slice 486: the two short steps around a book on the Record screen, its name before page 1 and its ending line after the last page. They are walked like any other piece (their key is
/// <see cref="StoryClipKey.OfLine"/>) but belong to no page, so nothing that counts lines or pages counts them: "n of m", the intro's "all done" and a book recorded before they existed all stay as they were.
/// </summary>
public static class RecordLines
{
    /// <summary>The line a stored name stands for (<c>Title</c> or <c>Ending</c>), or null for any other text: the playlist's "Now, the story of …" is never recorded.</summary>
    public static SpokenLine? LineNamed(string? name) => name switch
    {
        nameof(SpokenLine.Title) => SpokenLine.Title,
        nameof(SpokenLine.Ending) => SpokenLine.Ending,
        _ => null,
    };

    /// <summary>Whether <paramref name="piece"/> is the title or the ending step.</summary>
    public static bool IsLine(RecordPiece piece) => piece.Key.Line is not null;

    /// <summary>The step that records the book's name in <paramref name="language"/>; <paramref name="title"/> is that name.</summary>
    public static RecordPiece TitleStep(string title, string language) => new(StoryClipKey.OfLine(SpokenLine.Title, language), RecordSplit.Storyteller, title);

    /// <summary>The step that records the ending line of the book named <paramref name="title"/> in <paramref name="language"/>: the sentence the narrator would say (<see cref="StoryEndingLine.Ending"/>).</summary>
    public static RecordPiece EndingStep(string title, string language) =>
        new(StoryClipKey.OfLine(SpokenLine.Ending, language), RecordSplit.Storyteller, StoryEndingLine.Ending(UiLanguage.Resolve(language), title));

    /// <summary><paramref name="pieces"/> (the book's own) with the title step first and the ending step last. No piece to record means no steps either.</summary>
    public static IReadOnlyList<RecordPiece> Around(IReadOnlyList<RecordPiece> pieces, string title, string language) =>
        pieces.Count == 0 ? pieces : [TitleStep(title, language), .. pieces, EndingStep(title, language)];

    /// <summary>The walk of "Listen and change": the recorded <paramref name="pieces"/> with the title and the ending around them, each only when the family recorded it.</summary>
    public static IReadOnlyList<RecordPiece> AroundRecorded(Story story, IReadOnlyList<RecordPiece> pieces, string title, string language)
    {
        RecordPiece[] opening = [TitleStep(title, language)];
        RecordPiece[] closing = [EndingStep(title, language)];
        return [.. opening.Where(p => RecordSplitWalk.IsRecorded(story, p)), .. pieces, .. closing.Where(p => RecordSplitWalk.IsRecorded(story, p))];
    }

    /// <summary>Whether the family recorded the title or the ending in <paramref name="language"/>.</summary>
    public static bool AnyRecorded(Story story, string language) => AroundRecorded(story, [], story.Title, language).Count > 0;

    /// <summary>Where the walk of <see cref="Around"/> begins when the walk of the book's own pieces would begin at <paramref name="ownStart"/>: the title step for a book started from its first piece ("Start recording",
    /// "Record again from the start"), else that same piece. So a title skipped before later pages were recorded is not asked for again by "Record the rest", only by "Record again from the start".</summary>
    public static int StartIndex(int ownStart) => ownStart <= 0 ? 0 : ownStart + 1;

    /// <summary>The book's own pieces of a walk: what the header's "Line n of m" and "part n of m" count, which the title and ending steps are no part of.</summary>
    public static List<RecordPiece> OwnOf(IReadOnlyList<RecordPiece> steps) => steps.Where(p => !IsLine(p)).ToList();
}
