namespace DinoReader.Core;

/// <summary>
/// Slice 626: the decisions of <c>StoreClient.FetchBookPackageWithSwitchAsync</c> without the download, so a test can call the code the app runs: the gate (the caller allows quick and the store lists a quick package),
/// the watch sized by the package fetched (<see cref="StoreItem.BytesFor"/>, Slice 474 item 1), and the catch filter (a switch is the watch's, never the grown-up's own cancel).
/// </summary>
public static class FirstBookQuickRun
{
    /// <summary>True when the first book's download is watched for the slow-link switch.</summary>
    public static bool MayGoQuick(bool allowQuick, StoreItem item) => allowQuick && item.HasQuick;

    /// <summary>
    /// Runs <paramref name="fetch"/> (the standard or high-res download; it gets the watch, or null when nothing is watched, and the token it must honour) and returns its size. When the watch switched
    /// and the caller did not cancel, <paramref name="fetchQuick"/> runs instead. <paramref name="checkAfter"/> is for tests only.
    /// </summary>
    public static async Task<PictureSize> RunAsync(StoreItem item, PictureSize size, bool mayGoQuick, CancellationToken cancel,
        Func<SlowLinkWatch?, CancellationToken, Task<PictureSize>> fetch, Func<SlowLinkWatch, Task<PictureSize>> fetchQuick, Action<SlowLinkWatch>? kept = null, TimeSpan? checkAfter = null)
    {
        if (!mayGoQuick)
        {
            return await fetch(null, cancel);
        }

        using var watch = new SlowLinkWatch(cancel, item.BytesFor(size), checkAfter);
        try
        {
            PictureSize fetched = await fetch(watch, watch.Token);
            kept?.Invoke(watch);
            return fetched;
        }
        catch (OperationCanceledException) when (watch.Switched && !cancel.IsCancellationRequested)
        {
            // no-fallback: the slow-link rule dropped the standard download on purpose; the quick package is fetched instead
            return await fetchQuick(watch);
        }
    }
}
