#if DEBUG
using Sirous.Reading.Application;
using Sirous.Reading.Mobile.Shared.Testing;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader.Testing;

/// <summary>
/// Slice 625 (Debug only, Android broadcast and iOS URL alike): the hooks of the reorder mode's touch drag checks.
/// <c>reorder-tiles</c> logs every tile of the open reorder mode as <c>HOOK reorder-tiles tile &lt;story id&gt; &lt;left&gt;,&lt;top&gt;,&lt;right&gt;,&lt;bottom&gt; wiggle=0|1</c>, then
/// <c>HOOK reorder-tiles ok &lt;count&gt; view=&lt;left&gt;,&lt;top&gt;,&lt;right&gt;,&lt;bottom&gt;</c> (the scroll's visible part). Android: screen pixels, what <c>adb shell input</c> takes; iOS: window points.
/// <c>reorder-drag from=&lt;slot&gt; to=&lt;slot&gt;</c> (1-based, rows top to bottom, left to right; negative counts from the end) runs the drag a finger runs, from the tile's pan callbacks, because Maestro's swipe moves nothing on iOS 27.2 (Testing/CLAUDE.md, Slice 433).
/// It does not touch the platform's gesture or the native finger position (the drag's log line says <c>source=offset</c>): a real finger is the S21 check's and a phone's job. Ends <c>HOOK reorder-drag ok &lt;ids in the new order&gt;</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string ReorderTilesName = "reorder-tiles";
	private const string ReorderDragName = "reorder-drag";
	private const int DragSteps = 20;
	private const int DragStepMilliseconds = 50;
	private const int ScrollSettleMilliseconds = 500;

	// Called from ChainBigShelfHooks, like ChainReorderPerfHooks: chains onto the app's commands.
	private static void ChainReorderTileHooks()
	{
		Func<TestHookCommand, string?>? previous = TestHookDispatcher.AppCommands;
		TestHookDispatcher.AppCommands = command => ReorderTileCommand(command) ?? previous?.Invoke(command);
		TestHookDispatcher.AppLaunchKeys = TestHookDispatcher.AppLaunchKeys.Concat([ReorderFromKey, ReorderToKey]).Distinct().ToList();
	}

	private static string? ReorderTileCommand(TestHookCommand command)
	{
		switch (command.Name)
		{
			case ReorderTilesName:
				_ = BackgroundWork.Run(FallbackArea.Ui, ReorderTilesAsync, FallbackReason.TapFailed); // both catch everything themselves and log it
				return StartedOutcome;
			case ReorderDragName:
				_ = BackgroundWork.Run(FallbackArea.Ui, () => ReorderDragAsync(command), FallbackReason.TapFailed);
				return StartedOutcome;
			default:
				return null;
		}
	}

	// One tile as it is shown now; Rect in screen pixels (Android) or window points (iOS), Density turns it into the dp the drag is given in.
	private sealed record ShownTile(Grid View, string Id, Rect Rect, double Density);

	private static async Task ReorderTilesAsync()
	{
		try
		{
			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				List<ShownTile> tiles = ShownTiles();
				if (tiles.Count == 0)
				{
					Log($"{ReorderTilesName} failed the reorder mode is not open");
					return;
				}

				foreach (ShownTile tile in tiles)
				{
					Log($"{ReorderTilesName} tile {tile.Id} {Sides(tile.Rect)} wiggle={(tile.View.AnimationIsRunning(ShelfReorderTiles.WiggleAnimation) ? 1 : 0)}");
				}

				Log($"{ReorderTilesName} ok {tiles.Count} view={Sides(ScrollRect(tiles[0].View))}");
			});
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ReorderTilesName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static string Sides(Rect rect) => FormattableString.Invariant($"{rect.Left:0},{rect.Top:0},{rect.Right:0},{rect.Bottom:0}");

	// The reorder tiles of the gallery page, in slot order: rows top to bottom (a row is what is within half a tile of its first tile, as the wiggle turns each a little), then left to right.
	private static List<ShownTile> ShownTiles()
	{
		if (GalleryRoot()?.RootPage is not GalleryPage gallery)
		{
			return [];
		}

		List<ShownTile> tiles = [];
		foreach (Grid view in ((IVisualTreeElement)gallery).GetVisualTreeDescendants().OfType<Grid>().Where(g => g.AutomationId == ShelfReorderTiles.TileId && IsOnShownBranch(g)))
		{
			if (view.Children.OfType<StoryCover>().FirstOrDefault()?.BindingContext is StoryTile story && NativeRect(view) is { } native)
			{
				tiles.Add(new ShownTile(view, story.Story.Id, native.Rect, native.Density));
			}
		}

		List<ShownTile> ordered = [];
		List<ShownTile> row = [];
		foreach (ShownTile tile in tiles.OrderBy(t => t.Rect.Top))
		{
			if (row.Count > 0 && tile.Rect.Top - row[0].Rect.Top > row[0].Rect.Height / 2)
			{
				ordered.AddRange(row.OrderBy(t => t.Rect.Left));
				row.Clear();
			}

			row.Add(tile);
		}

		ordered.AddRange(row.OrderBy(t => t.Rect.Left));
		return ordered;
	}

	private static bool IsOnShownBranch(VisualElement element)
	{
		for (Element? current = element; current is VisualElement visual; current = current.Parent)
		{
			if (!visual.IsVisible)
			{
				return false;
			}
		}

		return true;
	}

	private static ScrollView? ScrollOf(VisualElement tile)
	{
		for (Element? current = tile.Parent; current is not null; current = current.Parent)
		{
			if (current is ScrollView scroll)
			{
				return scroll;
			}
		}

		return null;
	}

	private static Rect ScrollRect(VisualElement tile) => ScrollOf(tile) is { } scroll && NativeRect(scroll) is { } native ? native.Rect : Rect.Zero;

	private static (Rect Rect, double Density)? NativeRect(VisualElement element)
	{
#if ANDROID
		if (element.Handler?.PlatformView is Android.Views.View native && native.Width > 0)
		{
			int[] at = new int[2];
			native.GetLocationOnScreen(at);
			return (new Rect(at[0], at[1], native.Width, native.Height), native.Context?.Resources?.DisplayMetrics?.Density ?? 1);
		}
#elif IOS
		if (element.Handler?.PlatformView is UIKit.UIView native && native.Window is not null)
		{
			CoreGraphics.CGRect inWindow = native.ConvertRectToView(native.Bounds, null);
			return (new Rect(inWindow.X, inWindow.Y, inWindow.Width, inWindow.Height), 1);
		}
#endif
		return null;
	}

	private static async Task ReorderDragAsync(TestHookCommand command)
	{
		try
		{
			if (!int.TryParse(command.Get(ReorderFromKey, string.Empty), out int from) || !int.TryParse(command.Get(ReorderToKey, string.Empty), out int to))
			{
				Log($"{ReorderDragName} failed bad from/to");
				return;
			}

			string outcome = await MainThread.InvokeOnMainThreadAsync(() => DriveDragAsync(from, to));
			Log($"{ReorderDragName} {outcome}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ReorderDragName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static async Task<string> DriveDragAsync(int from, int to)
	{
#if ANDROID || IOS
		List<ShownTile> tiles = ShownTiles();
		// A negative slot counts from the end (-1 is the last book), so a flow needs not know how many books the shelf holds.
		from = from < 0 ? tiles.Count + 1 + from : from;
		to = to < 0 ? tiles.Count + 1 + to : to;
		if (from < 1 || to < 1 || from > tiles.Count || to > tiles.Count || GalleryRoot()?.RootPage is not GalleryPage gallery)
		{
			return $"failed slot out of range ({tiles.Count} tiles)";
		}

		// Both books into view first: a drag that ends outside it would scroll at the edge under a finger that is not there, and drop somewhere else.
		if (ScrollOf(tiles[from - 1].View) is { } scroll)
		{
			await scroll.ScrollToAsync(tiles[from - 1].View, ScrollToPosition.Center, false);
			await Task.Delay(ScrollSettleMilliseconds);
			tiles = ShownTiles();
			if (from > tiles.Count || to > tiles.Count)
			{
				return "failed the tiles went away while scrolling";
			}
		}

		ShownTile source = tiles[from - 1];
		ShownTile target = tiles[to - 1];
		if (!IsClearOfEdgeBands(target))
		{
			return $"failed slot {to} is outside the view or in its edge scroll band: the two slots are too far apart";
		}

		if (!ReorderTouchPan.DebugCallbacks.TryGetValue(source.View, out ReorderPanCallbacks? pan))
		{
			return "failed the tile has no drag";
		}

		Func<ReorderFinger?>? finger = pan.Finger;
		pan.Finger = null; // no touch is down, so the native finger position would be stale: the view works from the offsets given here
		try
		{
			double dx = (target.Rect.Center.X - source.Rect.Center.X) / source.Density;
			double dy = (target.Rect.Center.Y - source.Rect.Center.Y) / source.Density;
			if (!pan.Began(source.Rect.Width / 2 / source.Density, source.Rect.Height / 2 / source.Density))
			{
				return "failed the drag was refused (another drag, or the covers are still being built)";
			}

			for (int step = 1; step <= DragSteps; step++)
			{
				pan.Moved(dx * step / DragSteps, dy * step / DragSteps);
				await Task.Delay(DragStepMilliseconds);
			}

			pan.Ended(false);
		}
		finally
		{
			pan.Finger = finger;
		}

		return DropOutcome(gallery.DebugReorderMove(1, 1), source.Id, to); // a move onto its own place changes nothing and answers the order
#else
		await Task.CompletedTask;
		return "failed no touch drag on this platform";
#endif
	}

	// A drop further into the view's edge band than this would have scrolled the shelf under the finger, and landed somewhere else.
	private static bool IsClearOfEdgeBands(ShownTile tile)
	{
		Rect view = ScrollRect(tile.View);
		double band = ShelfReorderView.EdgeBand * tile.Density;
		return tile.Rect.Center.Y >= view.Top + band && tile.Rect.Center.Y <= view.Bottom - band;
	}

	// `ok <order>` only when the dragged book really is at the slot it was dropped on.
	private static string DropOutcome(string order, string sourceId, int to)
	{
		bool landed = Array.IndexOf(order.Split(','), sourceId) == to - 1;
		return landed ? $"{TestHookDispatcher.Ok} {order}" : $"failed the book is not at slot {to} after the drop: {order}";
	}
}
#endif
