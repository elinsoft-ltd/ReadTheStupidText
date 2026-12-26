namespace DinoReader.Core;

/// <summary>
/// The shelf's download banner (Slice 459, Slice 596): it speaks of failures only; a book on its way shows its own progress on its cover.
/// </summary>
public static class FirstBooks
{
    /// <summary>Which line the banner shows: nothing while no book failed, also while other books are still coming (the failed cover and Try again are there at once).</summary>
    public static QueueLine LineFor(int booksFailed) => booksFailed switch
    {
        <= 0 => QueueLine.Hidden,
        1 => QueueLine.OneFailed,
        _ => QueueLine.ManyFailed,
    };
}

/// <summary>Slice 617: which book and page the listen and voice steps use when none of the four free demo books is on the shelf.</summary>
public static class FirstBooksDemo
{
    /// <summary>
    /// Slice 617: the demo page of a book that is not one of the four free books: the first page where two characters speak, else the first page where one does; the character is the first speaker of that page.
    /// Null when no page of the book has a speaking character (the steps then have nothing to play and carry on).
    /// </summary>
    public static OnboardingDemoPage? PageFor(string storeId, RecordBook book)
    {
        List<(int Page, List<string> Speakers)> pages = book.Sentences
            .GroupBy(s => s.Page)
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, SpeakersOf(g)))
            .Where(p => p.Item2.Count > 0)
            .ToList();
        (int Page, List<string> Speakers) page = pages.FirstOrDefault(p => p.Speakers.Count >= 2);
        page = page.Speakers is null ? pages.FirstOrDefault() : page;
        return page.Speakers is null ? null : new OnboardingDemoPage(storeId, page.Page + 1, page.Speakers[0]);
    }

    // The characters who speak on one page, in order of first line, counted as the voice step cuts the page: whole sentences with their Parts ignored (it cuts with Parts = null), so a chosen character always has a line.
    private static List<string> SpeakersOf(IEnumerable<RecordSentence> sentences) =>
        sentences
            .Select(s => s.Speaker)
            .Where(speaker => speaker != RecordSplit.Storyteller)
            .Distinct()
            .ToList();
}

public enum QueueLine
{
    Hidden,
    OneFailed,
    ManyFailed,
}

public enum BackgroundJobKind
{
    Package,
    Pack,
}

public enum BackgroundResult
{
    Done,
    Failed,
    Cancelled,

    /// <summary>Slice 596: the store refused a user-started Get for good (the purchase is not valid, also after the lag retries): the book leaves the queue.</summary>
    Refused,
}

/// <summary>One background fetch: a book's package (with its main pack) or one language's pack of a book on the shelf. <paramref name="Attempts"/> counts the times it failed (kept across launches; <see cref="BackgroundJobRules.MaxRetryLaunches"/>).</summary>
public sealed record BackgroundJob(string BookId, BackgroundJobKind Kind, string? Language, int Attempts = 0);
