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
/// It knows only where the gate was opened from: no question, answer or digit can reach a count through it.
/// </summary>
/// <param name="origin">Where the gate was opened from.</param>
/// <param name="passed">Counts <c>gate_passed</c>.</param>
/// <param name="wrongAnswer">Counts <c>gate_wrong_answer</c>.</param>
/// <param name="left">Counts <c>gate_left</c>.</param>
public sealed class GateCounts(GateOrigin origin, Action<GateOrigin> passed, Action<GateOrigin> wrongAnswer, Action<GateOrigin> left)
{
    private bool _ended;

    /// <summary>The right answer opened the lock.</summary>
    public void Passed() => End(passed);

    /// <summary>The grown-up gave up: "Back to my books", the system's Back or Esc. Not for a gate the app closes by itself.</summary>
    public void Left() => End(left);

    /// <summary>An answer was sent and it was wrong.</summary>
    public void WrongAnswer()
    {
        if (!_ended)
        {
            wrongAnswer(origin);
        }
    }

    private void End(Action<GateOrigin> count)
    {
        if (!_ended)
        {
            _ended = true;
            count(origin);
        }
    }
}
