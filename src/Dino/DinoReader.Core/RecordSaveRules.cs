namespace DinoReader.Core;

/// <summary>Slice 735: where on the Record screen a take failed to save (the wire names are the <c>record_save_failed</c> detail's first half).</summary>
public enum RecordSaveWhere
{
    First,
    Next,
    BackSwipe,
    Leave,
}

/// <summary>Slice 735: what became of a take that failed to save (the detail's second half).</summary>
public enum RecordSaveOutcome
{
    Shown,
    RetrySaved,
    RetryFailed,
    LeftUnsaved,
}

/// <summary>What the person chose when told a take was not saved while leaving.</summary>
public enum LeaveChoice
{
    TryAgain,
    LeaveWithoutSaving,
}

/// <summary>
/// Slice 735: the one place the Record screen's take that did not save is held. A failed take is never dropped without the person choosing it (Decision 1); a later take that saves replaces it, file and all (Decision 3).
/// Every method returns the take the slot let go of, so the page deletes its file.
/// </summary>
public sealed class RecordTakeSlot<T>
    where T : class
{
    /// <summary>The take waiting (a new take over a kept clip, or one that did not save), or null.</summary>
    public T? Take { get; private set; }

    /// <summary>True when <see cref="Take"/> was tried and did not save.</summary>
    public bool Unsaved { get; private set; }

    /// <summary>A new take over a kept clip waits for Next: it replaces the earlier waiting take, which is returned.</summary>
    public T? Hold(T take) => Swap(take, unsaved: false);

    /// <summary>A take that did not save stays as the new take and is marked unsaved: it replaces the earlier waiting take, which is returned.</summary>
    public T? HoldUnsaved(T take) => Swap(take, unsaved: true);

    /// <summary>The waiting take is being saved: the slot is empty meanwhile, and the take is given back to hold again if the save fails.</summary>
    public T? TakeForSave()
    {
        T? take = Take;
        Take = null;
        Unsaved = false;
        return take;
    }

    /// <summary>A take saved (the first take of a piece, or a committed one): any other take still waiting, such as a failed one, is let go and returned.</summary>
    public T? Saved(T saved)
    {
        T? other = Take is { } held && !ReferenceEquals(held, saved) ? held : null;
        Take = null;
        Unsaved = false;
        return other;
    }

    /// <summary>The waiting take is dropped by the person's choice ("Keep the old one", "Leave without saving", Dino's voice): it is returned.</summary>
    public T? Drop()
    {
        T? take = Take;
        Take = null;
        Unsaved = false;
        return take;
    }

    private T? Swap(T take, bool unsaved)
    {
        T? earlier = Take is { } held && !ReferenceEquals(held, take) ? held : null;
        Take = take;
        Unsaved = unsaved;
        return earlier;
    }
}

/// <summary>Slice 735: the rules for a take that did not save. The page asks, a test runs them.</summary>
public static class RecordSaveRules
{
    /// <summary>Whether the page may go on to another piece (Next, Finish, the swipe back) after a save attempt: only when no unsaved take is left.</summary>
    public static bool MayMoveOn(bool unsaved) => !unsaved;

    /// <summary>Whether the iOS edge swipe is on: Back is shown (not recording) and no take is unsaved.</summary>
    public static bool EdgeSwipeAllowed(bool backShown, bool unsaved) => backShown && !unsaved;

    /// <summary>Whether leaving must ask first: a take that did not save is waiting.</summary>
    public static bool LeaveAsks(bool unsaved) => unsaved;

    /// <summary>Whether Skip, Dino's voice and Undo may act now (Record again and "Keep the old one" always may: the person chooses to drop the take): never silently over an unsaved take.</summary>
    public static bool MayReplaceTake(bool unsaved) => !unsaved;

    /// <summary>Whether the answer to the "not saved" dialog drops the take: only when leaving, and only the accept button ("Leave without saving"); a false or dismissed answer never does.</summary>
    public static bool DropsTake(bool leaving, bool accepted) => leaving && accepted;

    /// <summary>Whether the answer tries the save again: when leaving every answer but "Leave without saving" (a dismissal included); otherwise only the accept button ("Try again").</summary>
    public static bool TriesAgain(bool leaving, bool accepted) => leaving ? !accepted : accepted;

    /// <summary>The <c>record_save_failed</c> detail, <c>&lt;where&gt;:&lt;outcome&gt;</c>.</summary>
    public static string Detail(RecordSaveWhere where, RecordSaveOutcome outcome) =>
        string.Concat(WhereName(where), UsageDetail.WaitSeparator, OutcomeName(outcome));

    /// <summary>Every <c>where</c> wire name, in the order the Worker lists them.</summary>
    public static IReadOnlyList<string> WhereNames { get; } = [.. Enum.GetValues<RecordSaveWhere>().Select(WhereName)];

    /// <summary>Every <c>outcome</c> wire name, in the order the Worker lists them.</summary>
    public static IReadOnlyList<string> OutcomeNames { get; } = [.. Enum.GetValues<RecordSaveOutcome>().Select(OutcomeName)];

    private static string WhereName(RecordSaveWhere where) => where switch
    {
        RecordSaveWhere.Next => "next",
        RecordSaveWhere.BackSwipe => "back_swipe",
        RecordSaveWhere.Leave => "leave",
        _ => "first",
    };

    private static string OutcomeName(RecordSaveOutcome outcome) => outcome switch
    {
        RecordSaveOutcome.RetrySaved => "retry_saved",
        RecordSaveOutcome.RetryFailed => "retry_failed",
        RecordSaveOutcome.LeftUnsaved => "left_unsaved",
        _ => "shown",
    };
}
