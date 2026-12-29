#if DEBUG
using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 753, the platform half of the Debug hook <c>shelf-columns</c>: reads the cover frames of the shelf's native list (RecyclerView on Android, UICollectionView on iOS), says which way the list itself lays out
/// and moves it by a distance with no animation. Frames are in dp (points on iOS) and relative to the visible part of the list, so a read after a scroll is comparable once the scroll distance is added back
/// (<see cref="ShelfColumnsCheck.Combine"/>). The Windows head has no native list: every call reports none. Main thread only.
/// </summary>
internal static class ShelfNativeList
{
    /// <summary>The covers the native list has attached now, or null when it has no native view yet.</summary>
    internal static IReadOnlyList<CoverFrame>? Frames(CollectionView list) => FramesOf(list);

    /// <summary>True when the native list itself lays its columns out right to left (the effective direction, not the page's FlowDirection, which stays MatchParent).</summary>
    internal static bool IsRightToLeft(CollectionView list) => RightToLeftOf(list);

    /// <summary>Scrolls the native list down by <paramref name="dp"/> (up when negative) at once, no animation, and returns how far it really moved in dp (0 at either end, or with no native list).</summary>
    internal static double ScrollBy(CollectionView list, double dp) => ScrollNative(list, dp);

#if ANDROID
    private static AndroidX.RecyclerView.Widget.RecyclerView? Recycler(CollectionView list) => list.Handler?.PlatformView as AndroidX.RecyclerView.Widget.RecyclerView;

    private static double Density => DeviceDisplay.Current.MainDisplayInfo.Density;

    private static IReadOnlyList<CoverFrame>? FramesOf(CollectionView list)
    {
        if (Recycler(list) is not { } recycler)
        {
            return null;
        }

        List<CoverFrame> frames = [];
        for (int i = 0; i < recycler.ChildCount; i++)
        {
            Android.Views.View? child = recycler.GetChildAt(i);
            if (child is not null && recycler.GetChildAdapterPosition(child) >= 0)
            {
                // The bounds leave out the decoration's insets, so a gap is what the decoration left between two bounds.
                frames.Add(new CoverFrame(child.Left / Density, child.Top / Density, child.Width / Density, child.Height / Density));
            }
        }

        return frames;
    }

    private static bool RightToLeftOf(CollectionView list) => Recycler(list)?.LayoutDirection == Android.Views.LayoutDirection.Rtl;

    // RecyclerView.ScrollBy runs the layout at once and reports what it moved to every OnScrollListener, so the listener's sum is the exact distance (a clamped scroll at either end moves less).
    private static double ScrollNative(CollectionView list, double dp)
    {
        if (Recycler(list) is not { } recycler)
        {
            return 0;
        }

        using var listener = new MovedListener();
        recycler.AddOnScrollListener(listener);
        try
        {
            recycler.ScrollBy(0, (int)Math.Round(dp * Density));
        }
        finally
        {
            recycler.RemoveOnScrollListener(listener);
        }

        return listener.Moved / Density;
    }

    private sealed class MovedListener : AndroidX.RecyclerView.Widget.RecyclerView.OnScrollListener
    {
        internal int Moved { get; private set; }

        public override void OnScrolled(AndroidX.RecyclerView.Widget.RecyclerView recyclerView, int dx, int dy) => Moved += dy;
    }
#elif IOS
    private static IReadOnlyList<CoverFrame>? FramesOf(CollectionView list)
    {
        if (Collection(list) is not { } collection)
        {
            return null;
        }

        // A cell's frame is in content coordinates: take the scroll offset off, so a frame is where it shows in the list.
        double x = collection.ContentOffset.X;
        double y = collection.ContentOffset.Y;
        return collection.VisibleCells.Select(cell => new CoverFrame(cell.Frame.X - x, cell.Frame.Y - y, cell.Frame.Width, cell.Frame.Height)).ToList();
    }

    private static bool RightToLeftOf(CollectionView list) => Collection(list)?.EffectiveUserInterfaceLayoutDirection == UIKit.UIUserInterfaceLayoutDirection.RightToLeft;

    private static double ScrollNative(CollectionView list, double dp)
    {
        if (Collection(list) is not { } collection)
        {
            return 0;
        }

        double top = -collection.AdjustedContentInset.Top;
        double bottom = Math.Max(top, collection.ContentSize.Height - collection.Bounds.Height + collection.AdjustedContentInset.Bottom);
        double before = collection.ContentOffset.Y;
        double target = Math.Clamp(before + dp, top, bottom);
        collection.SetContentOffset(new CoreGraphics.CGPoint(collection.ContentOffset.X, target), false);
        collection.LayoutIfNeeded();
        return collection.ContentOffset.Y - before;
    }

    private static UIKit.UICollectionView? Collection(CollectionView list) => Find(list.Handler?.PlatformView as UIKit.UIView);

    private static UIKit.UICollectionView? Find(UIKit.UIView? view)
    {
        if (view is UIKit.UICollectionView found)
        {
            return found;
        }

        foreach (UIKit.UIView child in view?.Subviews ?? [])
        {
            if (Find(child) is { } inner)
            {
                return inner;
            }
        }

        return null;
    }
#else
    private static IReadOnlyList<CoverFrame>? FramesOf(CollectionView list) => null;

    private static bool RightToLeftOf(CollectionView list) => false;

    private static double ScrollNative(CollectionView list, double dp) => 0;
#endif
}
#endif
