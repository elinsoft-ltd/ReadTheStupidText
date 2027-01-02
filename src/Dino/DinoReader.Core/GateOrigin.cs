namespace DinoReader.Core;

/// <summary>Where the grown-ups' gate was opened from (Slice 774 part B): the detail of the <c>gate_passed</c>, <c>gate_wrong_answer</c> and <c>gate_left</c> counts.</summary>
public enum GateOrigin
{
    /// <summary>Any place with no name of its own (the update page, the Sonos link page, the new-books pop-up).</summary>
    Other,

    /// <summary>The lock itself was tapped (the shelf's, or a playlist's reading page).</summary>
    Lock,

    /// <summary>The Store tab was tapped on the locked shelf.</summary>
    StoreTab,

    /// <summary>The Settings tab was tapped on the locked shelf.</summary>
    SettingsTab,

    /// <summary>The Playlists tab was tapped on the locked shelf.</summary>
    PlaylistsTab,

    /// <summary>"For grown-ups" at the end of a book's preview.</summary>
    PreviewEnd,
}

/// <summary>The words of <see cref="GateOrigin"/> that the counts carry.</summary>
public static class GateOrigins
{
    public const string Other = "other";
    public const string Lock = "lock";
    public const string StoreTab = "store_tab";
    public const string SettingsTab = "settings_tab";
    public const string PlaylistsTab = "playlists_tab";
    public const string PreviewEnd = "preview_end";

    public static string NameOf(GateOrigin origin) => origin switch
    {
        GateOrigin.Other => Other,
        GateOrigin.Lock => Lock,
        GateOrigin.StoreTab => StoreTab,
        GateOrigin.SettingsTab => SettingsTab,
        GateOrigin.PlaylistsTab => PlaylistsTab,
        GateOrigin.PreviewEnd => PreviewEnd,
        _ => throw new ArgumentOutOfRangeException(nameof(origin)),
    };
}

/// <summary>
/// The counts of one showing of the gate (Slice 774 B4): every wrong answer counts, then exactly one end, passed or left. Nothing counts after the end, so a second tap on "Back to my books" or a late key press adds nothing.
/// It knows only where the gate was opened from and which way was used (Slice 826 D6): no question, answer or digit can reach a count through it.
/// </summary>
/// <param name="origin">Where the gate was opened from.</param>
/// <param name="passed">Counts <c>gate_passed</c>.</param>
/// <param name="wrongAnswer">Counts <c>gate_wrong_answer</c>.</param>
/// <param name="left">Counts <c>gate_left</c>.</param>
public sealed class GateCounts(GateOrigin origin, Action<GateOrigin, LockDoor> passed, Action<GateOrigin, LockDoor> wrongAnswer, Action<GateOrigin> left)
{
    private bool _ended;

    /// <summary>The lock was opened by <paramref name="method"/>.</summary>
    public void Passed(LockDoor method) => End(() => passed(origin, method));

    /// <summary>The grown-up gave up: "Back to my books", the system's Back or Esc. Not for a gate the app closes by itself.</summary>
    public void Left() => End(() => left(origin));

    /// <summary>A sum or a passcode was sent and it was wrong.</summary>
    public void WrongAnswer(LockDoor method)
    {
        if (!_ended)
        {
            wrongAnswer(origin, method);
        }
    }

    /// <summary>The detail of <c>gate_passed</c> and <c>gate_wrong_answer</c>: "&lt;origin&gt;:&lt;method&gt;" from closed words.</summary>
    public static string Detail(GateOrigin origin, LockDoor method) => $"{GateOrigins.NameOf(origin)}:{LockDoors.NameOf(method)}";

    private void End(Action count)
    {
        if (!_ended)
        {
            _ended = true;
            count();
        }
    }
}

/// <summary>
/// Two counts of the lock's own ways (Slice 826 D6), from closed words only. <c>gate_face_failed</c>: face or fingerprint failed or was cancelled, and what the grown-up did next (one per failure, sent when they do it).
/// <c>passcode_forgot</c>: "Forgot the passcode?" was pressed, and how it ended (once per press). A lock the app closes by itself sends neither.
/// </summary>
/// <param name="faceFailed">Counts <c>gate_face_failed</c> with one of <see cref="FaceNexts"/>.</param>
/// <param name="forgot">Counts <c>passcode_forgot</c> with one of <see cref="ForgotEnds"/>.</param>
public sealed class LockWayCounts(Action<string> faceFailed, Action<string> forgot)
{
    public const string Retry = "retry";
    public const string Left = "left";
    public const string Cancelled = "cancelled";
    public static readonly string[] FaceNexts = [Retry, LockDoors.NameOf(LockDoor.Passcode), LockDoors.NameOf(LockDoor.Sum), LockDoors.NameOf(LockDoor.PhoneCode), Left];
    public static readonly string[] ForgotEnds = [LockDoors.NameOf(LockDoor.PhoneCode), LockDoors.NameOf(LockDoor.Sum), Cancelled];
    private bool _faceWaits;
    private bool _forgotWaits;

    /// <summary>The face or fingerprint ask ended without a match.</summary>
    public void FaceFailed() => _faceWaits = true;

    /// <summary>"Forgot the passcode?" was pressed.</summary>
    public void ForgotPressed() => _forgotWaits = true;

    /// <summary>The grown-up proved who they are, by the phone's code or the sum.</summary>
    public void ForgotProven(LockDoor proof) => EndForgot(LockDoors.NameOf(proof));

    /// <summary>The phone's code box was given up.</summary>
    public void ForgotCancelled() => EndForgot(Cancelled);

    /// <summary>A way was chosen: what came after a failed face, and the end of an unfinished "Forgot the passcode?".</summary>
    public void Chose(LockDoor door)
    {
        EndFace(door == LockDoor.Face ? Retry : LockDoors.NameOf(door));
        ForgotCancelled();
    }

    /// <summary>"Back to my books", the system's Back or Esc.</summary>
    public void LeftTheLock()
    {
        EndFace(Left);
        ForgotCancelled();
    }

    private void EndFace(string next)
    {
        if (_faceWaits)
        {
            _faceWaits = false;
            faceFailed(next);
        }
    }

    private void EndForgot(string end)
    {
        if (_forgotWaits)
        {
            _forgotWaits = false;
            forgot(end);
        }
    }
}
