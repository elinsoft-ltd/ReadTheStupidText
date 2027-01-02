namespace DinoReader.Core;

/// <summary>
/// Auto-follow (Decision 80): the shown page follows the page being read until the child swipes
/// somewhere else. Swiping back onto the reading page, pressing Play or tapping a sentence follows
/// again. While the child is elsewhere, <see cref="IsWandering"/> is true (the "Reading page N" pill).
/// Slice 814: a cover is shown with <see cref="ReadCover"/> while its line is said (<see cref="ReadingPage"/> stays a story page, so a cover has no page number), and <see cref="JumpTo"/> keeps
/// the page Next or Previous went to on screen while the read still says words of the page before it.
/// </summary>
public sealed class PageFollower
{
    private int? _cover; // the cover the book is on (its line is said, or it waits there); null in the story
    private int _held = -1; // the page a jump went to: reading on an earlier page does not turn back to it

    public int ReadingPage { get; private set; }

    public int ShownPage { get; private set; }

    public bool IsFollowing { get; private set; } = true;

    public bool IsWandering => !IsFollowing;

    private bool OnCover => _cover is { } cover && ShownPage == cover;

    /// <summary>Reading reached <paramref name="page"/>; the shown page goes with it only while following.
    /// A wanderer who is already looking at that page is following again: the pill has nothing to say.</summary>
    public void Read(int page)
    {
        _cover = null;
        ReadingPage = page;
        if (IsFollowing && page < _held)
        {
            return; // the child went ahead by Next: the words of the page before are still being said
        }

        _held = -1;
        if (page == ShownPage)
        {
            IsFollowing = true;
        }

        if (IsFollowing)
        {
            ShownPage = page;
        }
    }

    /// <summary>The pages were laid out again (a new size or mode), so page numbers changed. The reading page is
    /// remapped; a follower goes with it, a wanderer keeps looking at <paramref name="shownPage"/>, the page
    /// that now holds what they were looking at. A cover stays a cover (Slice 814), and so does a page a jump went ahead to.</summary>
    public void Relaid(int readingPage, int shownPage)
    {
        ReadingPage = readingPage;
        if (!IsFollowing)
        {
            ShownPage = shownPage;
            IsFollowing = shownPage == readingPage;
            return;
        }

        if (OnCover)
        {
            _cover = shownPage; // the back cover's number follows the page count
            ShownPage = shownPage;
            return;
        }

        _held = _held >= 0 && shownPage > readingPage ? shownPage : -1;
        ShownPage = _held >= 0 ? shownPage : readingPage;
    }

    /// <summary>The child moved to <paramref name="page"/> by hand.</summary>
    public void Swiped(int page)
    {
        _held = -1;
        ShownPage = page;
        IsFollowing = page == ReadingPage || page == _cover;
    }

    /// <summary>Follow again and jump to the page being read (or the cover whose line is being said). A follower already looks at the right page.</summary>
    public void Resume()
    {
        if (IsFollowing)
        {
            return;
        }

        IsFollowing = true;
        ShownPage = _cover ?? ReadingPage;
    }

    /// <summary>Start following at <paramref name="page"/> (a tap on a sentence, or a fresh read).</summary>
    public void ResumeAt(int page)
    {
        _cover = null;
        _held = -1;
        ReadingPage = page;
        IsFollowing = true;
        ShownPage = page;
    }

    /// <summary>Next or Previous went to <paramref name="page"/>: as <see cref="ResumeAt"/>, and the page stays on screen while the read is still on an earlier one (a sentence or recording that began there).</summary>
    public void JumpTo(int page)
    {
        ResumeAt(page);
        _held = page;
    }

    /// <summary>
    /// Slice 814: the book is on <paramref name="cover"/> (its index on the surface) now. A child who is following goes there; one who looks at another page is left alone unless they asked for it
    /// (<paramref name="asked"/>: Play from the start, Next or Previous). <paramref name="readingPage"/> is the story page beside it. True when the shown page changed.
    /// </summary>
    public bool ReadCover(int cover, int readingPage, bool asked = false)
    {
        _cover = cover;
        _held = -1;
        ReadingPage = readingPage;
        IsFollowing |= asked || ShownPage == cover;
        if (!IsFollowing || ShownPage == cover)
        {
            return false;
        }

        ShownPage = cover;
        return true;
    }
}
