namespace DinoReader.Core;

/// <summary>The steps of the tour that follows setup (Slice 701 part D; two stops since Slice 778). The numbers are what is saved, so a closed app resumes at the same step: never renumber or reuse them.</summary>
public enum TourStep
{
    /// <summary>T1: the Store's "Free books" row; a tap on a free book shelves it.</summary>
    FreeBook = 1,

    /// <summary>T2: the ⋮ button of the first book on the shelf.</summary>
    BookMenu = 2,

    /// <summary>Retired (Slice 778): the Playlists stop. Never shown; a saved 3 counts as finished. The number is never reused.</summary>
    Playlists = 3,

    /// <summary>Retired (Slice 778): the Settings stop. Never shown; a saved 4 counts as finished. The number is never reused.</summary>
    Settings = 4,

    /// <summary>Retired (Slice 778): the lock stop. Never shown; a saved 5 counts as finished. The number is never reused.</summary>
    Lock = 5,
}

/// <summary>
/// The tour's step list and what is saved (Slice 701 part D2): the step a restart resumes at, and "done", stored once. Pure: the caller keeps the two numbers in <see cref="ITourStore"/>.
/// The tour is over for good when <see cref="ITourStore.Done"/> is set, whatever step is saved.
/// </summary>
public static class TourSteps
{
    /// <summary>The stops the tour shows.</summary>
    public const int Count = 2;

    /// <summary>The highest number ever saved by an older app (the retired stops 3 to 5 included).</summary>
    private const int HighestSaved = 5;

    /// <summary>The Preferences key of the saved step (0 = none).</summary>
    public const string StepKey = "dino.tour.step.v1";

    /// <summary>The Preferences key that says the tour ended once, for good.</summary>
    public const string DoneKey = "dino.tour.done.v1";

    public static readonly IReadOnlyList<TourStep> Order = [TourStep.FreeBook, TourStep.BookMenu];

    /// <summary>The 1-based number of <paramref name="step"/>.</summary>
    public static int NumberOf(TourStep step) => (int)step;

    /// <summary>The step after <paramref name="step"/>, or null when the tour ends (the tap on the ⋮ ends it).</summary>
    public static TourStep? After(TourStep step) => step == TourStep.FreeBook ? TourStep.BookMenu : null;

    /// <summary>A saved number made valid: only the two shown stops resume; 0, a retired 3 to 5 (<see cref="IsRetired"/>) or anything else means no step to show.</summary>
    public static TourStep? Saved(int stored) => stored is >= 1 and <= Count ? (TourStep)stored : null;

    /// <summary>True for a number an older app saved at one of the retired stops (3 to 5): the tour counts as finished.</summary>
    public static bool IsRetired(int stored) => stored > Count && stored <= HighestSaved;

    /// <summary>True for any number a test hook may save (a shown or a retired stop).</summary>
    public static bool IsSavedNumber(int stored) => stored is >= 1 and <= HighestSaved;

    /// <summary>
    /// A tap on the ⋮ ends the tour only at T2 with the layer on screen and no other action running (Slice 778): a press with no layer up, or while another action holds the page, leaves the tour where it is
    /// and opens the book's sheet as any other ⋮ does.
    /// </summary>
    public static bool MenuEndsTour(TourStep? current, bool layerUp, bool busy) => current == TourStep.BookMenu && layerUp && !busy;

    /// <summary>
    /// While the layer is up, a key that switches tab (Ctrl+1 to 4, Ctrl+Tab) changes nothing unless it opens the tab the step itself points at (T1 the Store, T2 Books); With no layer up every tab is free.
    /// </summary>
    public static bool TabKeyAllowed(TourStep? current, bool layerUp, CornerTab tab) => !layerUp || current switch
    {
        TourStep.FreeBook => tab == CornerTab.Store,
        TourStep.BookMenu => tab == CornerTab.Books,
        _ => false,
    };

    /// <summary>The name a <c>tour_step</c> count carries for <paramref name="step"/> (mirrored in <c>worker/events/lists.ts</c>).</summary>
    public static string NameOf(TourStep step) => step switch
    {
        TourStep.FreeBook => TourUsage.FreeBook,
        TourStep.BookMenu => TourUsage.BookMenu,
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, "A retired step is never counted."),
    };
}

/// <summary>The detail of a <c>tour_step</c> count: one name per shown step reached, and <see cref="Done"/> for the tour ending. <see cref="Playlists"/>, <see cref="Settings"/> and <see cref="Lock"/> are only the Worker's list for older apps (<c>worker/events/lists.ts</c> keeps them); this app never sends them.</summary>
public static class TourUsage
{
    public const string FreeBook = "free_book";
    public const string BookMenu = "book_menu";
    public const string Playlists = "playlists";
    public const string Settings = "settings";
    public const string Lock = "lock";
    public const string Done = "done";

    public static readonly IReadOnlyList<string> All = [FreeBook, BookMenu, Playlists, Settings, Lock, Done];
}

/// <summary>Where the tour keeps its two numbers (the app's Preferences; a dictionary in tests).</summary>
public interface ITourStore
{
    /// <summary>The saved step number, 0 when none.</summary>
    int Step { get; set; }

    bool Done { get; set; }
}

/// <summary>
/// The tour's saved progress (Slice 701 part D2). <see cref="Begin"/> starts it at T1 once, <see cref="Reach"/> saves the step before it is shown, and <see cref="Complete"/> ends it: done is stored first and the
/// saved step is cleared second, so a kill between the two writes still reads as done, and a kill before either resumes at the last step. Done is stored once: later calls change nothing and say so.
/// </summary>
public sealed class TourProgress(ITourStore store)
{
    /// <summary>The tour is over for good.</summary>
    public bool IsDone => store.Done;

    /// <summary>The step a start resumes at, or null when the tour is done or has not begun.</summary>
    public TourStep? Current => store.Done ? null : TourSteps.Saved(store.Step);

    /// <summary>True when the tour never began on this install: not done and no step saved (an install from before the tour, or a test reset). Setup's end always begins it, so an install that ran the new setup is never this.</summary>
    public bool NeverStarted => !store.Done && Current is null && !TourSteps.IsRetired(store.Step);

    /// <summary>True when a tour is saved part way and not done.</summary>
    public bool IsPending => Current is not null;

    /// <summary>Setup just ended: saves T1 unless the tour is done or already running. True when T1 was saved now.</summary>
    public bool Begin()
    {
        Settle();
        if (store.Done || Current is not null)
        {
            return false;
        }

        store.Step = (int)TourStep.FreeBook;
        return true;
    }

    /// <summary>
    /// An older app saved a retired step (3 to 5): the tour counts as finished, saved as done once and counted never (Slice 778). Done is written first and the step cleared second, as <see cref="Complete"/> does.
    /// True when it settled now.
    /// </summary>
    public bool Settle()
    {
        if (store.Done || !TourSteps.IsRetired(store.Step))
        {
            return false;
        }

        store.Done = true;
        store.Step = 0;
        return true;
    }

    /// <summary>Saves <paramref name="step"/> as the one a restart resumes at. Ignored once done, and never goes back to an earlier step.</summary>
    public bool Reach(TourStep step)
    {
        if (store.Done || (Current is { } now && (int)step <= (int)now))
        {
            return false;
        }

        store.Step = (int)step;
        return true;
    }

    /// <summary>The tap moved the tour on: saves the step after <paramref name="from"/>, or completes after the last. Returns the new step, or null when the tour ended (or was already past <paramref name="from"/>).</summary>
    public TourStep? Advance(TourStep from)
    {
        if (TourSteps.After(from) is not { } next)
        {
            Complete();
            return null;
        }

        Reach(next);
        return next;
    }

    /// <summary>Ends the tour: done first, then the saved step cleared. False when it had already ended (done is stored once).</summary>
    public bool Complete()
    {
        if (store.Done)
        {
            return false;
        }

        store.Done = true;
        store.Step = 0;
        return true;
    }
}

/// <summary>
/// Slice 596: the book T1 asked for downloads behind the open shelf, so T2 has nothing to ring until it lands. The lock waits with it (Slice 701: the lock does nothing during the tour): without this the 30 seconds ran out
/// on a slow download, and the book landed on a locked shelf with no ⋮ to ring. Only a download that really runs holds: a failed one, and one still queued (no internet at launch), leave the normal clock.
/// It waits only while the Books tab is in front: on any other tab the grown-up shelf is usable with nothing over it, so the normal clock runs.
/// </summary>
public static class TourBookWait
{
    public static bool Holds(TourStep step, bool booksInFront, bool anyBookReady, IReadOnlyList<ArrivingBook> arrivals) =>
        step == TourStep.BookMenu && booksInFront && !anyBookReady && arrivals.Any(book => book.State == QueuedBookState.Downloading);
}

/// <summary>What the Store and the shelf say about free books at T1 (Slice 701 part D, finding 4): how many free books are on the shelf, whether the Store is in front with its home drawn and no free row in it, whether the Store has loaded. A row that is only missing because the tab is hidden or not laid out yet is not "no free row".</summary>
public readonly record struct TourFreeShelf(int OnShelf, bool NoFreeRow, bool Loaded);

/// <summary>
/// T1 counts as done when a free book lands on the shelf by any route (the row, "See all", a detail page), or when one is already there and the Store in front has drawn its home with no free row. Nothing is judged before the Store has loaded,
/// so a Store that is offline or still loading never moves the tour on by itself.
/// </summary>
public sealed class TourFreeBook
{
    private int? _baseline;

    public bool Landed(TourFreeShelf shelf)
    {
        if (!shelf.Loaded)
        {
            return false;
        }

        _baseline = _baseline is { } before ? Math.Min(before, shelf.OnShelf) : shelf.OnShelf;
        return shelf.OnShelf > _baseline || (shelf.NoFreeRow && shelf.OnShelf > 0);
    }

    public void Reset() => _baseline = null;
}

/// <summary>Brings a step's tab to the front at most once per app run, so a tour that cannot be completed never keeps pulling the person back.</summary>
public sealed class TourPullOnce
{
    private readonly HashSet<TourStep> _pulled = [];

    public bool TryPull(TourStep step) => _pulled.Add(step);

    public void Reset() => _pulled.Clear();
}

/// <summary>How long the tour waits before looking for a missing target again: quickly at first, then slower, never past <see cref="MaxMilliseconds"/>.</summary>
public static class TourPoll
{
    public const int BaseMilliseconds = 400;
    public const int MaxMilliseconds = 5000;
    private const int QuickLooks = 5;

    /// <summary>True for the quick looks (about 2 s): while a step's target is still being waited for, the lock's hold bridges the gap between one measured layer and the next, so it never drops for a poll (Slice 750 Q1).</summary>
    public static bool Bridges(int misses) => misses <= QuickLooks;

    public static int DelayMilliseconds(int misses) =>
        misses < QuickLooks ? BaseMilliseconds : (int)Math.Min(MaxMilliseconds, BaseMilliseconds * Math.Pow(2, misses - QuickLooks + 1));
}
