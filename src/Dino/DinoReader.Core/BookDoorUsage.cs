namespace DinoReader.Core;

/// <summary>
/// Slice 801: the detail of the <c>book_closed</c> count, <c>&lt;reason&gt;.&lt;stage&gt;</c>. The stage says where the closed book was met: <c>shown</c> (first drawn closed in a shelf visit), <c>tap</c> (a tap on the closed cover),
/// <c>update</c> (the tap that leads to the update), or how a wait in a book ended: <c>arrived</c> (the sound came), <c>failed</c> (it did not), <c>left</c> (the person cancelled or left). The Worker checks the same lists.
/// </summary>
public static class BookDoorUsage
{
    public const string Shown = "shown";
    public const string Tap = "tap";
    public const string Update = "update";
    public const string Arrived = "arrived";
    public const string Failed = "failed";
    public const string Left = "left";

    public static IReadOnlyList<string> Stages { get; } = [Shown, Tap, Update, Arrived, Failed, Left];

    public static string Detail(BookDoorReason reason, string stage) => $"{BookDoor.Word(reason)}.{stage}";

    /// <summary>The stage a wait in a book ended in (Slice 801).</summary>
    public static string StageOf(PackWaitEnd end) => end switch
    {
        PackWaitEnd.Installed => Arrived,
        PackWaitEnd.Cancelled or PackWaitEnd.Left => Left,
        _ => Failed,
    };
}

/// <summary>
/// Slice 801: which closed shelf books were seen closed, so the counts of <c>shown</c> (first drawn closed in a visit), <c>arrived</c> (its sound landed while the child was on the shelf) and <c>failed</c> (the download that was
/// coming failed) are owed exactly once each. Keys are <c>book id + reading language</c>: a book that is open only because the language changed is not an arrival. Thread-safe.
/// </summary>
public sealed class ClosedWatch
{
    private readonly object _gate = new();
    private Dictionary<string, BookDoorReason> _seen = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A new shelf visit: every closed book is shown again.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            _seen = new Dictionary<string, BookDoorReason>(StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>The counts owed after a look: <paramref name="closedNow"/> is each closed book's key and reason; <paramref name="shelfKeys"/> is the key of every book on the shelf (a book gone from the shelf is no arrival).</summary>
    public IReadOnlyList<(string Key, string Detail)> Look(IReadOnlyDictionary<string, BookDoorReason> closedNow, IReadOnlySet<string> shelfKeys)
    {
        List<(string Key, string Detail)> owed = [];
        lock (_gate)
        {
            foreach ((string key, BookDoorReason reason) in closedNow)
            {
                if (!_seen.TryGetValue(key, out BookDoorReason before))
                {
                    owed.Add((key, BookDoorUsage.Detail(reason, BookDoorUsage.Shown)));
                }
                else if (before != reason && reason == BookDoorReason.Failed)
                {
                    owed.Add((key, BookDoorUsage.Detail(before, BookDoorUsage.Failed)));
                }
            }

            foreach ((string key, BookDoorReason before) in _seen)
            {
                if (!closedNow.ContainsKey(key) && shelfKeys.Contains(key))
                {
                    owed.Add((key, BookDoorUsage.Detail(before, BookDoorUsage.Arrived)));
                }
            }

            _seen = new Dictionary<string, BookDoorReason>(closedNow, StringComparer.OrdinalIgnoreCase);
        }

        return owed;
    }
}
