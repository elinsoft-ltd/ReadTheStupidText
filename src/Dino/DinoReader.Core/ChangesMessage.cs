namespace DinoReader.Core;

/// <summary>Whether this install had the app before the first version that could show the message (Slice 828).</summary>
public enum InstallAge
{
    /// <summary>A language was already chosen when a version with the message first started.</summary>
    HadTheApp,

    /// <summary>The first start of that version was the first start of the app: the message is never shown here, also later.</summary>
    New,
}

/// <summary>The words the message is shown with (boards <c>NewsBooks</c> and <c>NewsPlus</c>).</summary>
public enum ChangesMessageVersion
{
    /// <summary>The family keeps one or more of the old free books: their covers, and the backup part.</summary>
    FreeBooks,

    /// <summary>The same words with books the family has, and no backup part.</summary>
    OtherBooks,

    /// <summary>A Dino Plus member: no price.</summary>
    Plus,
}

/// <summary>What a <c>changes_message</c> count tells: that it is on screen, or how it closed.</summary>
public enum ChangesMessageEnd
{
    Shown,
    Ok,
    Backup,

    /// <summary>Closed without an answer: back, a lock, or the app left. It does not come back.</summary>
    Left,
}

/// <summary>Why the message can or cannot show now.</summary>
public enum ChangesMessageState
{
    Ready,
    NewInstall,
    AlreadyShown,

    /// <summary>The tour is saved part way (<see cref="TourProgress.IsPending"/>): it waits, so the tour never pulls a person off the page the message led them to.</summary>
    TourPending,

    /// <summary>The store list of this run does not sell any old free book yet, or no list was read in this run: it waits.</summary>
    ListNotLive,

    /// <summary>The family has no books at all, or only ones that are locked.</summary>
    NoBooks,
}

/// <summary>What is known at an unlock. <paramref name="KeptBooks"/> are the store ids of the family's own old free books (<see cref="KeptFreeBooks"/>), <paramref name="OtherBooks"/> the other books on the shelf they can open.</summary>
public sealed record ChangesMessageFacts(InstallAge? Install, bool AlreadyShown, bool TourPending, bool FreeListLive,bool IsPlus, IReadOnlyList<string> KeptBooks, IReadOnlyList<string> OtherBooks);

/// <summary>What to show. <paramref name="Covers"/> are the books whose covers may show, best first: the page takes the first <see cref="ChangesMessage.MaxCovers"/> it can draw.</summary>
public sealed record ChangesMessagePlan(ChangesMessageVersion Version, IReadOnlyList<string> Covers, bool HasBackup);

/// <summary>
/// Slice 828: the one-time message for people who already have the app ("Your books stay yours"). Pure. It is ready only once the change it speaks of is real: a store list read in this run sells at least one of the
/// 4 old free books. Until then it waits and holds back nothing (<see cref="UnlockQueue"/>). A price that is not known is left out; it never decides whether the message shows.
/// </summary>
public static class ChangesMessage
{
    public const int MaxCovers = 3;

    /// <summary>The usage count's name; the Worker's closed list (<c>EVENT_RULES</c> in <c>worker/events/dino.ts</c>) holds it.</summary>
    public const string EventName = "changes_message";

    private const string HadTheAppMark = "before";
    private const string NewInstallMark = "new";
    private const string PriceShown = "price";
    private const string NoPrice = "no_price";

    /// <summary>The mark to keep: the stored one when there is one (never rewritten), else by whether a language was already chosen at this first start.</summary>
    public static string InstallMark(string? stored, bool languageChosen) =>
        AgeOf(stored) is not null ? stored! : languageChosen ? HadTheAppMark : NewInstallMark;

    /// <summary>What a stored mark says; null when none was written.</summary>
    public static InstallAge? AgeOf(string? mark) => mark switch
    {
        HadTheAppMark => InstallAge.HadTheApp,
        NewInstallMark => InstallAge.New,
        _ => null,
    };

    /// <summary>True when the new free list is live: a list read in this run (never a saved one) no longer gives away one of the 4 old free books.</summary>
    public static bool FreeListLive(bool listReadThisRun, Func<string, bool> isSold) => listReadThisRun && KeptFreeBooks.Ids.Any(isSold);

    public static ChangesMessageState StateOf(ChangesMessageFacts facts) => facts switch
    {
        { Install: not InstallAge.HadTheApp } => ChangesMessageState.NewInstall,
        { AlreadyShown: true } => ChangesMessageState.AlreadyShown,
        { TourPending: true } => ChangesMessageState.TourPending,
        { FreeListLive: false } => ChangesMessageState.ListNotLive,
        { KeptBooks.Count: 0, OtherBooks.Count: 0 } => ChangesMessageState.NoBooks,
        _ => ChangesMessageState.Ready,
    };

    /// <summary>What to show now, or null when <see cref="StateOf"/> is not ready.</summary>
    public static ChangesMessagePlan? Plan(ChangesMessageFacts facts)
    {
        if (StateOf(facts) != ChangesMessageState.Ready)
        {
            return null;
        }

        bool kept = facts.KeptBooks.Count > 0;
        ChangesMessageVersion version = facts.IsPlus ? ChangesMessageVersion.Plus : kept ? ChangesMessageVersion.FreeBooks : ChangesMessageVersion.OtherBooks;
        return new ChangesMessagePlan(version, kept ? facts.KeptBooks : facts.OtherBooks, kept);
    }

    /// <summary>The store's own price of one book, as the Store page shows it; null (the sentence without a price) for a member, when no price is known, and when the books sold on their own do not share one.</summary>
    public static string? PriceFor(ChangesMessageVersion version, IEnumerable<StoreItem> listed, IReadOnlyDictionary<string, string> prices)
    {
        if (version == ChangesMessageVersion.Plus)
        {
            return null;
        }

        string[] known = [.. BookAccess.SoldAlone(listed).Select(item => BookAccess.PriceOf(item, prices)).OfType<string>().Distinct(StringComparer.Ordinal).Take(2)];
        return known.Length == 1 ? known[0] : null;
    }

    /// <summary>The count's detail: <c>end:version:covers:price</c>, every part from a closed list.</summary>
    public static string UsageDetail(ChangesMessageEnd end, ChangesMessageVersion version, int covers, bool priceShown) =>
        string.Join(UsageDetailSeparator, Wire(end), Wire(version), Math.Clamp(covers, 1, MaxCovers), priceShown ? PriceShown : NoPrice);

    private const char UsageDetailSeparator = ':';

    public static string Wire(ChangesMessageEnd end) => end switch
    {
        ChangesMessageEnd.Shown => "shown",
        ChangesMessageEnd.Ok => "ok",
        ChangesMessageEnd.Backup => "backup",
        ChangesMessageEnd.Left => "left",
        _ => throw new ArgumentOutOfRangeException(nameof(end)),
    };

    public static string Wire(ChangesMessageVersion version) => version switch
    {
        ChangesMessageVersion.FreeBooks => "free_books",
        ChangesMessageVersion.OtherBooks => "other_books",
        ChangesMessageVersion.Plus => "plus",
        _ => throw new ArgumentOutOfRangeException(nameof(version)),
    };
}
