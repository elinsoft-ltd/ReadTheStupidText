namespace DinoReader.Core;

/// <summary>
/// Slice 775 C1d: a one-way gate opened when the first page has its first layout. Background start work (the saved list's read, the start price read, the download-part sweep) waits for it, so it takes no processor time
/// from the start itself; the wait is bounded, so a start with no window (a push) still does its work. Pure: no clock but the timeout it is given.
/// </summary>
public sealed class FirstLayoutGate
{
    /// <summary>The longest a background reader waits for the first layout.</summary>
    public static readonly TimeSpan DefaultWait = TimeSpan.FromSeconds(5);

    // Asynchronous continuations: whoever calls Open() (the main thread, at the layout) never runs a waiter's code inline.
    private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The first layout happened (or something else opened the gate).</summary>
    public bool IsOpen => _open.Task.IsCompleted;

    /// <summary>Opens the gate; opening it again, or from a second window, does nothing.</summary>
    public void Open() => _open.TrySetResult();

    /// <summary>Waits until the gate is open or <paramref name="timeout"/> passes; true when it is open. Returns at once when already open.</summary>
    public async Task<bool> WaitAsync(TimeSpan timeout)
    {
        if (IsOpen)
        {
            return true;
        }

        using var stop = new CancellationTokenSource();
        Task finished = await Task.WhenAny(_open.Task, Task.Delay(timeout, stop.Token));
        stop.Cancel();
        return ReferenceEquals(finished, _open.Task);
    }
}
