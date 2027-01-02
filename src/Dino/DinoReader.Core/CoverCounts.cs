namespace DinoReader.Core;

/// <summary>Slice 814: what kind of page the reading screen shows.</summary>
public enum CoverPlace
{
    StoryPage,
    FrontCover,
    BackCover,
}

/// <summary>
/// Slice 814: the counts of the two covers, one instance per opening of a book. The page says which place is on screen and how it got there, and when the ending line starts and stops; this decides which count
/// that is. The front cover is counted shown once per opening and left once per opening, the back cover each time it comes on screen. A cover is never a page: nothing here touches the pages read.
/// </summary>
/// <param name="record">Takes the event's name (<see cref="UsageEventName"/>) and its closed detail; the caller adds the book, its source and the language.</param>
/// <param name="titleSound">Whether the title is said over the front cover; asked once, when the cover is first shown.</param>
public sealed class CoverCounts(Action<string, string> record, Func<bool> titleSound)
{
    private CoverPlace _place = CoverPlace.StoryPage;
    private bool _frontShown;
    private bool _frontLeft;
    private bool _endingPlays;

    /// <summary>The place now on screen; a repeat of the same place (a redraw, a rotation) counts nothing. <paramref name="how"/> is one of <see cref="UsageDetail.CoverTurns"/>.</summary>
    public void Shown(CoverPlace place, string how)
    {
        if (place == _place)
        {
            return;
        }

        bool leftFront = _place == CoverPlace.FrontCover;
        _place = place;
        if (leftFront)
        {
            LeaveFront(how);
        }

        if (place == CoverPlace.FrontCover && !_frontShown)
        {
            _frontShown = true;
            record(UsageEventName.CoverShown, titleSound() ? UsageDetail.CoverWithTitle : UsageDetail.CoverSilent);
        }
        else if (place == CoverPlace.BackCover)
        {
            record(UsageEventName.BackCoverShown, how);
        }
    }

    /// <summary>The book was closed.</summary>
    public void Closed()
    {
        if (_place == CoverPlace.FrontCover)
        {
            LeaveFront(UsageDetail.CoverClosed);
        }

        _place = CoverPlace.StoryPage;
    }

    /// <summary>The ending line is heard.</summary>
    public void EndingStarted() => _endingPlays = true;

    /// <summary>The ending line stopped: <paramref name="whole"/> when it was said to its end. Counts nothing when it was never heard (its clip did not open).</summary>
    public void EndingStopped(bool whole)
    {
        if (_endingPlays)
        {
            _endingPlays = false;
            record(UsageEventName.EndingDone, whole ? UsageDetail.EndingWhole : UsageDetail.EndingLeft);
        }
    }

    /// <summary>"Read again" was pressed.</summary>
    public void ReadAgain() => record(UsageEventName.ReadAgain, string.Empty);

    private void LeaveFront(string how)
    {
        if (!_frontLeft)
        {
            _frontLeft = true;
            record(UsageEventName.CoverLeft, how);
        }
    }
}
