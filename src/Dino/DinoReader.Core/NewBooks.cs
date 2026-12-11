namespace DinoReader.Core;

/// <summary>Where the takeover keeps its saved times (Slice 470). The app uses <c>Preferences</c>; the tests use <see cref="InMemoryNewBooksTimes"/>.</summary>
public interface INewBooksTimes
{
    /// <summary>The last time the Store opened (or the install / update time, see <see cref="NewBooksRules.Migrate"/>).</summary>
    DateTimeOffset? LastVisit { get; set; }

    /// <summary>The release time of the newest book a takeover has already shown.</summary>
    DateTimeOffset? NewestShown { get; set; }

    /// <summary>When a takeover was last shown (the 7-day wait counts from here).</summary>
    DateTimeOffset? LastShownAt { get; set; }

    /// <summary>True once the first launch of this version has set <see cref="LastVisit"/>.</summary>
    bool Migrated { get; set; }
}

/// <summary>The takeover's saved times held in memory, for tests.</summary>
public sealed class InMemoryNewBooksTimes : INewBooksTimes
{
    public DateTimeOffset? LastVisit { get; set; }

    public DateTimeOffset? NewestShown { get; set; }

    public DateTimeOffset? LastShownAt { get; set; }

    public bool Migrated { get; set; }
}

/// <summary>What the takeover draws: up to <see cref="NewBooksRules.MaxSlots"/> covers, newest first, and how many more books the "+N" tile stands for (0 for no tile). <see cref="Total"/> is the real count for the heading.</summary>
public sealed record NewBooksSlots(IReadOnlyList<StoreItem> Covers, int MoreCount, int Total)
{
    /// <summary>The slots drawn: the covers, then the "+N" tile when there is one (at most 5).</summary>
    public int SlotCount => Covers.Count + (MoreCount > 0 ? 1 : 0);
}

/// <summary>
/// Slice 470, the rules of the "new books" takeover with no MAUI types. A book is new when its release time is after both the last Store visit and the newest release already shown;
/// the takeover shows only when there are new books and at least <see cref="WaitDays"/> days have passed since one was last shown (no saved time counts as long ago).
/// </summary>
public static class NewBooksRules
{
    public const int WaitDays = 7;
    public const int MaxSlots = 5;

    /// <summary>First launch of this version, on a new install and after an update alike: the visit time is now, so no old book shows as new. Returns true when it set the time.</summary>
    public static bool Migrate(INewBooksTimes times, DateTimeOffset now)
    {
        if (times.Migrated)
        {
            return false;
        }

        times.LastVisit = now;
        times.Migrated = true;
        return true;
    }

    /// <summary>
    /// The Store showed its list <paramref name="listed"/> (call it only after a list loaded and was drawn): every book in it counts as seen, so the visit time becomes the newest release time in the list, never earlier than the saved one
    /// and never "now" (a book released after the list was fetched stays new). It does not restart the 7 days.
    /// </summary>
    public static void RecordStoreVisit(INewBooksTimes times, IEnumerable<StoreItem> listed)
    {
        DateTimeOffset? newest = listed.Select(i => i.AddedAt).Max();
        times.LastVisit = Latest(times.LastVisit, newest);
    }

    /// <summary>True when no takeover was shown yet, or the last one was <see cref="WaitDays"/> days ago or more.</summary>
    public static bool WaitOver(INewBooksTimes times, DateTimeOffset now) =>
        times.LastShownAt is not { } shown || now - shown >= TimeSpan.FromDays(WaitDays);

    /// <summary>The books released after the last visit and after the newest release already shown, newest first. A book with no release time is never new.</summary>
    public static IReadOnlyList<StoreItem> NewBooks(IEnumerable<StoreItem> items, INewBooksTimes times)
    {
        DateTimeOffset? floor = Latest(times.LastVisit, times.NewestShown);
        return Since(items, floor);
    }

    /// <summary>The books for a cold start: <see cref="NewBooks"/> when the wait is over, else none.</summary>
    public static IReadOnlyList<StoreItem> DueOnColdStart(IEnumerable<StoreItem> items, INewBooksTimes times, DateTimeOffset now) =>
        WaitOver(times, now) ? NewBooks(items, times) : [];

    /// <summary>The books released after <paramref name="since"/>, newest first, for a notification tap: it ignores the saved times and the wait.</summary>
    public static IReadOnlyList<StoreItem> Since(IEnumerable<StoreItem> items, DateTimeOffset? since) =>
        [.. items.Where(i => i.AddedAt is { } added && (since is null || added > since)).OrderByDescending(i => i.AddedAt)];

    /// <summary>A takeover was shown for <paramref name="shown"/> (newest first): the newest release and the time are saved, which restarts the 7 days.</summary>
    public static void RecordShown(INewBooksTimes times, IReadOnlyList<StoreItem> shown, DateTimeOffset now)
    {
        times.LastShownAt = now;
        DateTimeOffset? newest = shown.Select(i => i.AddedAt).Max();
        times.NewestShown = Latest(times.NewestShown, newest);
    }

    /// <summary>Up to 5 books show as covers; more than 5 gives the 4 newest and a "+N" tile with N = total - 4. <paramref name="newestFirst"/> is already in order.</summary>
    public static NewBooksSlots Slots(IReadOnlyList<StoreItem> newestFirst)
    {
        if (newestFirst.Count <= MaxSlots)
        {
            return new NewBooksSlots(newestFirst, 0, newestFirst.Count);
        }

        int covers = MaxSlots - 1;
        return new NewBooksSlots([.. newestFirst.Take(covers)], newestFirst.Count - covers, newestFirst.Count);
    }

    /// <summary>The Store group's order after a cover tap: <paramref name="newestFirst"/> with the tapped book (when it is one of them) moved to the top, the rest still newest first.</summary>
    public static IReadOnlyList<StoreItem> WithFirst(IReadOnlyList<StoreItem> newestFirst, string? firstId)
    {
        StoreItem? first = firstId is null ? null : newestFirst.FirstOrDefault(book => book.Id == firstId);
        return first is null ? newestFirst : [first, .. newestFirst.Where(book => book.Id != firstId)];
    }

    private static DateTimeOffset? Latest(DateTimeOffset? a, DateTimeOffset? b) =>
        a is null ? b : b is null ? a : a > b ? a : b;
}
