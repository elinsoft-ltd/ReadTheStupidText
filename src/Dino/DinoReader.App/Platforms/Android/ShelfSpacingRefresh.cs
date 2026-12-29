using AndroidX.RecyclerView.Widget;

namespace DinoReader;

/// <summary>
/// Slice 753 (Android only): the shelf's covers sit in their columns after the list changed in place.
/// MAUI's <c>SpacingItemDecoration.GetItemOffsets</c> gives each cover a left and right inset by the cover's span index (its column); RecyclerView keeps a view's decoration insets
/// until they are marked dirty, and an insert or remove in front of a cover moves it to another column without marking them (read in the MAUI source, not proved on a device).
/// <c>InvalidateItemDecorations</c> marks every child's insets dirty and requests a layout, so the next layout asks the decoration again. It is posted to the RecyclerView's own queue so it runs
/// after the adapter's change has been dispatched from the same call.
/// </summary>
internal static class ShelfSpacingRefresh
{
#if DEBUG
	/// <summary>Debug only (the <c>shelf-spacing mode=on|off</c> hook): false leaves the fault in, so one APK shows the flow failing without the fix and passing with it. This process only; always true in Release.</summary>
	internal static bool Enabled { get; set; } = true;
#endif

	/// <summary>Asks the shelf's native list to measure its covers' insets again. Does nothing when the page has no native list (not shown yet, or torn down). Main thread.</summary>
	internal static void Request(CollectionView list)
	{
#if DEBUG
		if (!Enabled)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[ShelfSpacing] refresh skipped: switched off");
			return;
		}
#endif
		if (list.Handler?.PlatformView is not RecyclerView recycler || recycler.Handle == IntPtr.Zero)
		{
			return;
		}

		recycler.Post(() =>
		{
			if (recycler.Handle != IntPtr.Zero && recycler.IsAttachedToWindow)
			{
				recycler.InvalidateItemDecorations();
			}
		});
	}
}
