using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;

namespace DinoReader;

/// <summary>
/// Slice 721: notices that a store's buying sheet went away without an answer. The page is covered while the sheet is open; once it is back in front and stays there for <paramref name="grace"/> (the store's own answer normally comes at once),
/// <see cref="Closed"/> completes. A page that is covered again meanwhile starts over, so a sheet that is still open never counts as closed.
/// </summary>
public sealed class SheetWatch(TimeSpan grace)
{
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _change;
    private int _covered;

    /// <summary>Completes when the page has been back in front for the grace time.</summary>
    public Task Closed => _closed.Task;

    /// <summary>Slice 754 part D: true once anything covered the page: the store's sheet was open.</summary>
    public bool WasCovered => Volatile.Read(ref _covered) == 1;

    /// <summary>Something covers the page: the sheet, or the whole app went to the background.</summary>
    public void PageCovered()
    {
        Interlocked.Increment(ref _change);
        Volatile.Write(ref _covered, 1);
    }

    /// <summary>The page is in front again. Before it was ever covered this says nothing (the sheet has not opened yet).</summary>
    public void PageInFront()
    {
        int change = Interlocked.Increment(ref _change);
        if (Volatile.Read(ref _covered) == 1)
        {
            BackgroundWork.Run(FallbackArea.Store, () => CloseAfterGraceAsync(change), FallbackReason.StoreFailed);
        }
    }

    private async Task CloseAfterGraceAsync(int change)
    {
        await Task.Delay(grace);
        if (Volatile.Read(ref _change) == change)
        {
            _closed.TrySetResult();
        }
    }
}
