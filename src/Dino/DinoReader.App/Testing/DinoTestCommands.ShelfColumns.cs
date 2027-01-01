#if DEBUG
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 753 (Debug only, Android and iOS alike through the shared dispatcher): the shelf's covers sit in their columns after an add, a remove or a reorder. The rule is <see cref="ShelfColumnsCheck"/> (Core, unit tested);
/// the native list is read and moved by <see cref="ShelfNativeList"/>.
/// <c>shelf-columns label=&lt;step&gt; tiles=any|up|down|same</c> waits (6 s at most) until the list holds one more / one fewer / as many tiles as at the last settled call (any: no count, the first call; a word, because a + in an iOS URL is a space)
/// and the covers on screen stopped moving, then logs <c>[ShelfColumns] &lt;step&gt; items=.. covers=.. span=.. gap=.. rtl=.. scrolled=.. frames=&lt;left&gt;,&lt;top&gt;,&lt;width&gt;,&lt;height&gt;;...</c> (dp, in the list's own coordinates) and one verdict line:
/// <c>HOOK shelf-columns ok step=&lt;step&gt; rows=&lt;r&gt; covers=&lt;n&gt;</c> or <c>HOOK shelf-columns failed step=&lt;step&gt; &lt;what&gt;</c>. Each step has its own label, so an ok line of an earlier step never stands in for a later one.
/// When the screen shows fewer than two rows (a phone held sideways), the list is scrolled by one row at once (no animation, 3 s at most), read again and put back; both reads are judged together.
/// <c>shelf-remove from=&lt;slot&gt;</c> removes the book on that 1-based slot with <c>StoreClient.RemoveFromShelfAsync</c> (the library delete, then the same LibraryChanged -> RefreshShelfAsync -> ApplyShelfEdit the book's own Remove ends in; the confirm alert is not driven);
/// logs <c>HOOK shelf-remove ok &lt;book id&gt;</c> or <c>failed ...</c>. Adding is <c>import-test-book id=thanks-book</c> (a new book id: the same refresh as a Store Get); a reorder is <c>shelf-reorder-move from= to=</c> and a tap on ReorderDone.
/// <c>shelf-spacing mode=on|off</c>: Android only, switches the spacing refresh (<c>ShelfSpacingRefresh</c>) off to show the fault without the fix; on iOS it changes nothing.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string ShelfColumnsName = "shelf-columns";
	private const string ShelfRemoveName = "shelf-remove";
	private const string ShelfSpacingName = "shelf-spacing";
	private const string OrientationKey = "orientation"; // shelf-columns orientation=landscape: fails when the page is not wider than tall
	private const string SidewaysValue = "landscape";
	private const int ShelfSettleMilliseconds = 6000;
	private const int ShelfPollMilliseconds = 200;
	private const int ShelfScrollLimitMilliseconds = 3000;
	private static int _shelfTilesSeen = -1; // the tile count of the last settled shelf-columns read; tiles=up|down|same are judged against it

	/// <summary>One settled read of the shelf: tiles bound, columns, the gap between columns (dp), the list's own direction and the covers on screen.</summary>
	private sealed record ShelfRead(int Items, int Span, double Gap, bool Rtl, IReadOnlyList<CoverFrame> Frames);

	private static string SetShelfSpacing(string mode)
	{
		if (mode is not ("on" or "off"))
		{
			return $"{TestHookDispatcher.Failed} {TestHookDispatcher.Unknown} mode {mode}";
		}

#if ANDROID
		ShelfSpacingRefresh.Enabled = mode == "on";
#endif
		return $"{TestHookDispatcher.Ok} {mode}";
	}

	private static async Task ShelfRemoveAsync(TestHookCommand command)
	{
		try
		{
			NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
			if (root?.RootPage is not GalleryPage gallery || !int.TryParse(command.Get(ReorderFromKey, string.Empty), out int slot))
			{
				Log($"{ShelfRemoveName} failed no gallery or bad from");
				return;
			}

			var layout = await MainThread.InvokeOnMainThreadAsync(gallery.DebugShelfLayout);
			string? bookId = layout is { } shown && slot >= 1 && slot <= shown.SourceIds.Count ? shown.SourceIds[slot - 1] : null;
			if (bookId is null)
			{
				Log($"{ShelfRemoveName} failed no book on slot {slot}");
				return;
			}

			await IPlatformApplication.Current!.Services.GetRequiredService<StoreClient>().RemoveFromShelfAsync(bookId);
			Log($"{ShelfRemoveName} ok {bookId}");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ShelfRemoveName} fault {TestHookLog.FaultSummary(ex)}");
		}
	}

	private static async Task ShelfColumnsAsync(TestHookCommand command)
	{
		string step = command.Get(LabelKey, string.Empty);
		try
		{
			int? tiles = WantedShelfTiles(command.Get(TilesKey, string.Empty));
			if (step.Length == 0 || tiles == -1)
			{
				Log($"{ShelfColumnsName} failed step={step} needs label= and tiles=any|up|down|same (any first)");
				return;
			}

			NavigationPage? root = await WaitForAsync(() => Task.FromResult(GalleryRoot()));
			if (root?.RootPage is GalleryPage page && command.Get(OrientationKey, string.Empty) == SidewaysValue && !await MainThread.InvokeOnMainThreadAsync(() => page.Width > page.Height))
			{
				Log($"{ShelfColumnsName} failed step={step} the screen is not held sideways (the page is taller than wide)"); // Slice 794: a flow that rotated the screen checks that it did
				return;
			}

			Log(root?.RootPage is GalleryPage gallery ? await SettledShelfVerdictAsync(gallery, step, tiles) : $"{ShelfColumnsName} failed step={step} no gallery");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{ShelfColumnsName} fault step={step} {TestHookLog.FaultSummary(ex)}");
		}
	}

	// null: any count; -1: the call is wrong (an unknown word, or up/down/same before a first call has settled).
	private static int? WantedShelfTiles(string change) => change switch
	{
		"any" => null,
		"up" when _shelfTilesSeen >= 0 => _shelfTilesSeen + 1,
		"down" when _shelfTilesSeen >= 0 => _shelfTilesSeen - 1,
		"same" when _shelfTilesSeen >= 0 => _shelfTilesSeen,
		_ => -1,
	};

	// Settles, takes a second read after a scroll when the screen shows fewer than two rows, then judges. A read that never settles is a failure.
	private static async Task<string> SettledShelfVerdictAsync(GalleryPage gallery, string step, int? tiles)
	{
		(ShelfRead? settled, int items) = await WaitSettledShelfAsync(gallery, tiles);
		if (settled is null)
		{
			return $"{ShelfColumnsName} failed step={step} not settled after {ShelfSettleMilliseconds} ms (items={items}, wanted {tiles})";
		}

		_shelfTilesSeen = settled.Items;
		(ShelfRead read, double scrolled) = await WithMoreRowsAsync(gallery, settled);
		TestHookLog.Write(FormattableString.Invariant($"[ShelfColumns] {step} items={read.Items} covers={read.Frames.Count} span={read.Span} gap={read.Gap:0.##} rtl={read.Rtl} scrolled={scrolled:0.#} frames={ShelfColumnsCheck.Describe(read.Frames)}"));
		string? problem = ShelfColumnsCheck.Judge(read.Frames, read.Gap, read.Span, read.Rtl);
		return problem is null
			? FormattableString.Invariant($"{ShelfColumnsName} ok step={step} rows={ShelfColumnsCheck.RowsOf(read.Frames).Count} covers={read.Frames.Count}")
			: $"{ShelfColumnsName} failed step={step} {problem}";
	}

	// Reads the covers every 200 ms until two reads in a row are the same, with the expected number of tiles bound.
	private static async Task<(ShelfRead? Read, int Items)> WaitSettledShelfAsync(GalleryPage gallery, int? tiles)
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		IReadOnlyList<CoverFrame>? previous = null;
		int items = -1;
		while (clock.ElapsedMilliseconds < ShelfSettleMilliseconds)
		{
			if (await MainThread.InvokeOnMainThreadAsync(() => ReadShelfFrames(gallery)) is { } now)
			{
				items = now.Items;
				bool steady = previous is not null && ShelfColumnsCheck.SameFrames(previous, now.Frames);
				if ((tiles is null || items == tiles) && steady && now.Frames.Count > 0)
				{
					return (now, items);
				}

				previous = now.Frames;
			}

			await Task.Delay(ShelfPollMilliseconds);
		}

		return (null, items);
	}

	private static ShelfRead? ReadShelfFrames(GalleryPage gallery)
	{
		if (gallery.DebugShelfLayout() is not { } layout || ShelfNativeList.Frames(layout.List) is not { } frames)
		{
			return null;
		}

		return new ShelfRead(layout.SourceIds.Count, layout.Span, layout.Gap, ShelfNativeList.IsRightToLeft(layout.List), frames);
	}

	// A screen with fewer than two rows (a phone held sideways) is read a second time after the list moved by one row; the list is put back. Returns the read to judge and how far the list moved (dp, 0 when it did not).
	private static async Task<(ShelfRead Read, double Scrolled)> WithMoreRowsAsync(GalleryPage gallery, ShelfRead first)
	{
		if (!ShelfColumnsCheck.NeedsMoreRows(first.Frames))
		{
			return (first, 0);
		}

		try
		{
			return await ScrollAndReadAsync(gallery, first).WaitAsync(TimeSpan.FromMilliseconds(ShelfScrollLimitMilliseconds));
		}
		catch (TimeoutException)
		{
			// no-fallback: Debug test hook, a read that took too long is judged as the first read alone (the scroll puts the list back by itself)
			TestHookLog.Write("[ShelfColumns] second read timed out, judging the first read alone");
			return (first, 0);
		}
	}

	private static async Task<(ShelfRead Read, double Scrolled)> ScrollAndReadAsync(GalleryPage gallery, ShelfRead first)
	{
		CollectionView? list = await MainThread.InvokeOnMainThreadAsync(() => gallery.DebugShelfLayout()?.List);
		double row = first.Frames[0].Height;
		double moved = list is null ? 0 : await MainThread.InvokeOnMainThreadAsync(() => ScrollAnyWay(list, row));
		if (list is null || moved == 0)
		{
			return (first, 0);
		}

		try
		{
			await Task.Delay(ShelfPollMilliseconds);
			ShelfRead? second = await MainThread.InvokeOnMainThreadAsync(() => ReadShelfFrames(gallery));
			return second is null ? (first, 0) : (first with { Frames = ShelfColumnsCheck.Combine(first.Frames, second.Frames, moved) }, moved);
		}
		finally
		{
			await MainThread.InvokeOnMainThreadAsync(() => ShelfNativeList.ScrollBy(list, -moved));
		}
	}

	// Down by a row; when the list is already at its end, up by a row. Returns the distance moved (signed, dp).
	private static double ScrollAnyWay(CollectionView list, double row)
	{
		double down = ShelfNativeList.ScrollBy(list, row);
		return down != 0 ? down : ShelfNativeList.ScrollBy(list, -row);
	}
}
#endif
