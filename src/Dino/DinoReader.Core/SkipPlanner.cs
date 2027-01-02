namespace DinoReader.Core;

/// <summary>Where Next or Previous lands (Slice 814).</summary>
public enum PageJumpKind
{
    /// <summary>Nothing moves: Previous on the front cover, Next on the back cover, or the first or last page of a book without that cover.</summary>
    None,
    FrontCover,
    StoryPage,
    BackCover,
}

/// <summary>One jump: the page to show (only for <see cref="PageJumpKind.StoryPage"/>) and the first sentence on it, -1 for a page with no words.</summary>
public readonly record struct PageJump(PageJumpKind Kind, int Page = -1, int Sentence = -1);

/// <summary>What the reading screen shows, as far as a jump cares. A page is what the reader shows as one page: a screen of text in text view, a spread on an open foldable.</summary>
/// <param name="StoryPages">The story's pages, without either cover.</param>
/// <param name="HasFrontCover">The front cover is shown before the first page (<see cref="SkipPlanner.FrontCoverPage"/>).</param>
/// <param name="EndsOnBackCover">The story ends on a back cover with a picture of its own; false for a book without one and for the live credits page (Good Enough), which only a swipe reaches.</param>
public readonly record struct PageJumpBook(int StoryPages, bool HasFrontCover, bool EndsOnBackCover);

/// <summary>
/// Next and Previous on the reading screen move by one whole page, from the page on screen and never from the sentence being read (Slice 814). Whether the read goes on at the target or the page only
/// turns is the page's decision; this says only where a press lands.
/// </summary>
public static class SkipPlanner
{
    /// <summary>The index of the front cover page: before the story's first page (0), so every story page keeps its number.</summary>
    public const int FrontCoverPage = -1;

    /// <summary>The jump from <paramref name="shownPage"/> (<see cref="FrontCoverPage"/>, a story page, or the page after the last one: the back cover).</summary>
    /// <param name="firstSentenceOf">The first sentence on a page, or -1 when it has no words.</param>
    public static PageJump Plan(int shownPage, int delta, PageJumpBook book, Func<int, int> firstSentenceOf)
    {
        if (book.StoryPages <= 0 || delta == 0)
        {
            return default;
        }

        bool next = delta > 0;
        if (next && shownPage >= book.StoryPages)
        {
            return default; // already on the back cover
        }

        int target = Math.Min(shownPage, book.StoryPages) + (next ? 1 : -1);
        if (target < 0)
        {
            return shownPage >= 0 && book.HasFrontCover ? new PageJump(PageJumpKind.FrontCover) : default;
        }

        if (target >= book.StoryPages)
        {
            return book.EndsOnBackCover ? new PageJump(PageJumpKind.BackCover) : default;
        }

        return new PageJump(PageJumpKind.StoryPage, target, firstSentenceOf(target));
    }

    /// <summary>
    /// True when a Next lands on words that are already being heard: the same sentence, or the family's recording (<paramref name="playingRange"/>) that runs over both screens. The screen then turns and the sound carries on.
    /// </summary>
    public static bool CarriesOn(int targetSentence, int currentSentence, (int First, int Last)? playingRange) =>
        targetSentence >= 0 && (targetSentence == currentSentence
            || (playingRange is { } range && targetSentence >= range.First && targetSentence <= range.Last));
}
