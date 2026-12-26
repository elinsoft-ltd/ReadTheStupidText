namespace DinoReader.Core;

/// <summary>
/// Slice 596 item 9: when <c>shelf_arrived</c> is taken: <see cref="TakenAfter"/> after the shelf first shows with a book added, whatever is in front by then. One wait at a time; main thread only.
/// </summary>
public sealed class ShelfArrivalTimer(Func<TimeSpan, Task> wait)
{
    public static readonly TimeSpan TakenAfter = TimeSpan.FromSeconds(20);

    private bool _waiting;

    /// <summary>Waits, then runs <paramref name="take"/>. A call while one waits does nothing; after it ended a later look at the shelf may start again (the caller remembers that it counted).</summary>
    public async Task StartAsync(Func<Task> take)
    {
        if (_waiting)
        {
            return;
        }

        _waiting = true;
        try
        {
            await wait(TakenAfter);
            await take();
        }
        finally
        {
            _waiting = false;
        }
    }
}
