namespace DinoReader.Core;

/// <summary>What a start does once it has met the process that owns the app's single-instance key (Slice 764 item 2).</summary>
public enum SingleInstanceAction
{
    /// <summary>End now: another process owns the window and was told to show it.</summary>
    End,

    /// <summary>Open the app: the owner is gone, or nothing could be asked, so the user must still get a window.</summary>
    Run,
}

/// <summary>
/// Slice 764 item 2: the pure decisions of the Windows single-instance code (<c>Platforms/Windows/SingleInstanceHost.cs</c>), where the platform calls are. Any failure of that code runs the app:
/// a start that cannot be sure the window exists elsewhere never ends.
/// </summary>
public static class SingleInstanceRules
{
    /// <summary>What the first process writes to its window trace when a second start reached it (Slice 794). <c>tools/desktop-vm/checks/dino-force-end.ps1</c> looks for these words.</summary>
    public const string TakenOverLine = "Dino second start: taken over";

    /// <summary>
    /// The second process's choice after it asked the owner to show its window: it ends whether or not the redirect reported success (a slow owner still shows the window when ready),
    /// unless the owner process is gone, when it opens the app itself.
    /// </summary>
    public static SingleInstanceAction AfterRedirect(bool ownerAlive) => ownerAlive ? SingleInstanceAction.End : SingleInstanceAction.Run;

    /// <summary>The choice when the single-instance code itself failed: always open the app.</summary>
    public static SingleInstanceAction AfterFailure() => SingleInstanceAction.Run;
}

/// <summary>
/// Slice 764 item 2: remembers a "show your window" request that arrives before the window exists, so it is shown when ready and never lost. Safe to call from any thread
/// (the owner's <c>Activated</c> event may come on a thread of the platform's choosing).
/// </summary>
public sealed class PendingActivation
{
    private readonly object _gate = new();
    private bool _windowReady;
    private bool _pending;

    /// <summary>A start asked for the window. True when it can be shown now; false when it is remembered until <see cref="WindowReady"/>.</summary>
    public bool Request()
    {
        lock (_gate)
        {
            if (_windowReady)
            {
                return true;
            }

            _pending = true;
            return false;
        }
    }

    /// <summary>The window now exists. True when a request waited for it (show it now, once).</summary>
    public bool WindowReady()
    {
        lock (_gate)
        {
            _windowReady = true;
            bool waited = _pending;
            _pending = false;
            return waited;
        }
    }

    /// <summary>The window is gone (closing): a later request is remembered again, for the next window of this process.</summary>
    public void WindowGone()
    {
        lock (_gate)
        {
            _windowReady = false;
        }
    }
}
