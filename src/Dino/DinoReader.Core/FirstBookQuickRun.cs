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
    /// and the caller did not cancel, <paramref name="fetchQuick"/> runs instead. <paramref name="checkAfter"/> and <paramref name="clock"/> (the time since the watch started, Slice 840 F) are for tests only.
    /// Slice 596: <paramref name="judged"/> (the run's first book only) hears the verdict: slow the moment it is made, normal once the package is here. With it a book that lists no quick package is watched too, and never dropped.
    /// </summary>
    public static async Task<PictureSize> RunAsync(StoreItem item, PictureSize size, bool mayGoQuick, CancellationToken cancel,
        Func<SlowLinkWatch?, CancellationToken, Task<PictureSize>> fetch, Func<SlowLinkWatch, Task<PictureSize>> fetchQuick, Action<SlowLinkWatch>? kept = null, TimeSpan? checkAfter = null, Action<LinkSpeed>? judged = null, Action? decided = null, Func<TimeSpan>? clock = null)
    {
        if (!mayGoQuick && judged is null)
        {
            return await fetch(null, cancel);
        }

        using var watch = new SlowLinkWatch(cancel, item.BytesFor(size), checkAfter, clock, cancelOnSlow: mayGoQuick, onSlow: () => judged?.Invoke(LinkSpeed.Slow), onDecided: decided);
        try
        {
            PictureSize fetched = await fetch(watch, watch.Token);
            decided?.Invoke(); // Slice 739 C2: the watched fetch ended whole: nothing is measured any more (a failed attempt is no such end, so a retry is judged again)
            kept?.Invoke(watch);
            if (!watch.Slow)
            {
                judged?.Invoke(LinkSpeed.Normal);
            }

            return fetched;
        }
        catch (OperationCanceledException) when (watch.Switched && !cancel.IsCancellationRequested)
        {
            // no-fallback: the slow-link rule dropped the standard download on purpose; the quick package is fetched instead
            return await fetchQuick(watch);
        }
    }
}
