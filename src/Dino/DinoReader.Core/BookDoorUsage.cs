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
    public static string StageOf(PackWaitEnd end, bool overtaken) => overtaken ? Left : end switch
    {
        PackWaitEnd.Installed => Arrived,
        PackWaitEnd.Cancelled or PackWaitEnd.Left => Left,
        _ => Failed,
    };
}
