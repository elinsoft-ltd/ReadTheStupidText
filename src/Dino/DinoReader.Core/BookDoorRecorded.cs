namespace DinoReader.Core;

/// <summary>Slice 801: whether a store book is wholly a family recording in a reading language ("Read with my voice"), so it needs no sound from the store and its door stays open. Pure, and answered from the story in memory alone.</summary>
public static class BookDoorRecorded
{
    /// <summary>
    /// True when every page with words plays a whole-page recording, false when some page has none at all, and null when a page is recorded in lines: only the lines of that language can then say whether all are there
    /// (<see cref="FamilyRecordedBooks"/> counts them in the background).
    /// </summary>
    public static bool? Of(Story story, string language)
    {
        if (!story.UseRecordings || (story.Recordings is null && story.PieceRecordings is null))
        {
            return false; // almost every book of the shelf ends here, so the shelf may ask for each tile
        }

        IReadOnlyList<StoryClipKey> playing = Playing(story, language);
        int[] pages = [.. Enumerable.Range(0, story.Pages.Count).Where(page => !string.IsNullOrWhiteSpace(story.Pages[page].Text))];
        if (pages.Length == 0 || pages.Any(page => !playing.Any(key => key.Page == page)))
        {
            return false;
        }

        return pages.All(page => playing.Any(key => key.Page == page && key.IsWholePage)) ? true : null;
    }

    /// <summary>What an answer for these recordings is kept under: the files that play in this language and the length of the words. A new take has a new file name, so it is counted again.</summary>
    public static string Signature(Story story, string language) =>
        $"{story.Pages.Sum(page => page.Text.Length)}|{string.Join('|', Playing(story, language).Select(key => StoryRecordings.FileOf(story, key)))}";

    // The family's title and ending are no page of the book.
    private static IReadOnlyList<StoryClipKey> Playing(Story story, string language) =>
        [.. StoryRecordings.PlayingClips(story, language).Concat(StoryRecordings.PlayingParts(story, language)).Where(key => key.Line is null)];
}

/// <summary>
/// Slice 801: the answers of <see cref="BookDoorRecorded"/> with the books recorded in lines counted once each, in the background: the shelf asks for every tile, so an ask never waits and never counts itself. Until the
/// count is there the answer is false (the book stays closed a moment longer, never silent). Thread-safe.
/// </summary>
/// <param name="count">Whether every line of the book is recorded in the language; it runs inside <paramref name="run"/>.</param>
/// <param name="run">Starts work in the background and reports a failure.</param>
/// <param name="changed">Told when an answer became another one, so the shelf looks again.</param>
public sealed class FamilyRecordedBooks(Func<Story, string, Task<bool>> count, Action<Func<Task>> run, Action changed)
{
    private sealed record Answer(string Signature, bool Whole);

    private readonly object _gate = new();
    private readonly Dictionary<string, Answer> _answers = new(StringComparer.OrdinalIgnoreCase);

    public bool IsWhole(Story story, string language)
    {
        if (BookDoorRecorded.Of(story, language) is { } known)
        {
            return known;
        }

        string key = $"{story.Id}|{UiLanguage.Resolve(language)}";
        string signature = BookDoorRecorded.Signature(story, language);
        bool before;
        lock (_gate)
        {
            Answer? have = _answers.GetValueOrDefault(key);
            before = have?.Whole ?? false;
            if (have?.Signature == signature)
            {
                return before;
            }

            _answers[key] = new Answer(signature, before); // the old answer stands while the new takes are counted, so the cover does not flicker
        }

        run(() => CountAsync(story, language, key, signature, before));
        return before;
    }

    private async Task CountAsync(Story story, string language, string key, string signature, bool before)
    {
        bool counted = false;
        bool whole = false;
        try
        {
            whole = await count(story, language);
            counted = true;
        }
        finally
        {
            Keep(key, signature, counted ? new Answer(signature, whole) : null);
        }

        if (whole != before)
        {
            changed();
        }
    }

    // A count that failed is forgotten, so the next ask counts again; a newer take's own count is never overwritten.
    private void Keep(string key, string signature, Answer? answer)
    {
        lock (_gate)
        {
            if (_answers.GetValueOrDefault(key)?.Signature != signature)
            {
                return;
            }

            if (answer is null)
            {
                _answers.Remove(key);
            }
            else
            {
                _answers[key] = answer;
            }
        }
    }
}
