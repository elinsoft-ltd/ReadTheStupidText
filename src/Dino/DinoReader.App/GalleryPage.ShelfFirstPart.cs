using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans;

namespace DinoReader;

// Slice 775 C1e (c): the child's shelf of 200 books draws its first screenful first. ChildShelfTiles makes only the first part (Core's ShelfFirstPart works out how many) and leaves the rest as a pending ShelfRest;
// once the first part is laid out and a cover shows (or a second has passed) the rest is appended at the end, a few tiles a main-thread turn, in the same order, so nothing on screen moves.
// Everything here runs on the main thread except the waits; a generation number says whether a pending rest is still wanted: any new rebuild (the lock, a language, a store change), a swap of the layout and the page going away end it.
public partial class GalleryPage
{
	private const int RestFirstCoverWaitMs = 1000; // no cover shows (offline, no picture): the rest starts anyway
	private const int RestLayoutGapMs = 100; // the first part gets one layout pass before the rest adds more
	private const int RestBatchTiles = 8;
	private const int RestBatchMs = 30; // a turn makes tiles for at most this long, so no turn holds the main thread near 100 ms
	private const int RestTurnGapMs = 16; // one frame between the turns
	private const double TitleRowHeight = 36; // the tile's title row (TileTitleHeight in GalleryPage.xaml); an estimate that is too small only makes the first part longer
	private const double CoverHeightPerWidth = 1.0; // the least height of a cover: also on the short side on purpose

	// What is still to be made: the covers from Next on, and how to make one tile from a cover (the same code that made the first part).
	private sealed class ShelfRest(IReadOnlyList<ShelfCover> covers, int from, Func<ShelfCover, StoryTile?> make)
	{
		public IReadOnlyList<ShelfCover> Covers { get; } = covers;
		public Func<ShelfCover, StoryTile?> Make { get; } = make;
		public int Next { get; set; } = from;
		public int Added { get; set; }
		public bool CoverLanded { get; set; }
		public IReadOnlyDictionary<string, string> Stamps { get; set; } = new Dictionary<string, string>();
		public Stopwatch Clock { get; } = new();
	}

	private ShelfRest? _pendingRest; // set while ChildShelfTiles runs, taken by StartShelfRest (main thread)
	private ShelfRest? _rest; // the rest that is being added, null when the shelf is whole (main thread)
	private int _restGeneration; // raised by every drop; a rest that finds another number stops
	private TaskCompletionSource? _restTrigger;

	// How many covers the first main-thread step makes. A shelf that already has tiles, or whose list is no longer than the first part, is built whole, as today.
	private int FirstPartEnd(IReadOnlyList<ShelfCover> covers, int darkCount)
	{
		if (_items.Count > 0)
		{
			return covers.Count;
		}

		int own = covers.Count(cover => cover.Tap == ShelfTap.Read);
		int total = covers.Count + darkCount;
		int first = ShelfFirstPart.Count(ShelfColumns(), Math.Max(StoryList.Height, 0), ShelfRowHeight(), darkCount + own, total);
		return ShelfFirstPart.IsCut(first, total) ? Math.Max(first - darkCount, own) : covers.Count;
	}

	private int ShelfColumns() => StoryList.ItemsLayout is GridItemsLayout grid ? grid.Span : 0;

	private double ShelfRowHeight()
	{
		int columns = ShelfColumns();
		if (columns < 1 || StoryList.Width <= 0 || StoryList.ItemsLayout is not GridItemsLayout grid)
		{
			return 0;
		}

		return StoryList.Width / columns * CoverHeightPerWidth + TitleRowHeight + grid.VerticalItemSpacing;
	}

	// Called at the start of every shelf build: a pending or running rest is no longer wanted, the build makes the whole list from what is on the shelf.
	private void DropShelfRest()
	{
		_restGeneration++;
		_rest = null;
		_pendingRest = null;
		_restTrigger?.TrySetResult();
	}

	// Called once the first part is on the shelf.
	private void StartShelfRest(IReadOnlyDictionary<string, string> stamps)
	{
		if (_pendingRest is not { } rest)
		{
			return;
		}

		_pendingRest = null;
		rest.Stamps = stamps;
		rest.Clock.Restart();
		_rest = rest;
		var trigger = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		_restTrigger = trigger;
		if (_items.OfType<StoryTile>().Any(tile => tile.Cover is not null && tile.HasImage))
		{
			trigger.TrySetResult(); // a cover from the phone's cache is already on the first part
		}

		int generation = _restGeneration;
		BackgroundWork.Run(FallbackArea.Store, () => RunShelfRestAsync(rest, generation, trigger), FallbackReason.StoreFailed);
	}

	private async Task RunShelfRestAsync(ShelfRest rest, int generation, TaskCompletionSource trigger)
	{
		try
		{
			await Task.WhenAny(trigger.Task, Task.Delay(RestFirstCoverWaitMs));
			await Task.Delay(RestLayoutGapMs);
			bool more = true;
			while (more)
			{
				await OnUiThreadAsync(() => more = AppendRestBatch(rest, generation));
				if (more)
				{
					await Task.Delay(RestTurnGapMs);
				}
			}
		}
		catch (Exception ex) when (ex is not OutOfMemoryException)
		{
			// no-fallback: the shelf is asked to build whole below, which holds every book; nothing is lost and the user sees the same shelf
			_ = RequestShelfRefresh(true);
		}
	}

	// One main-thread turn: makes up to a batch of tiles and appends them. False when the rest is over or no longer wanted.
	private bool AppendRestBatch(ShelfRest rest, int generation)
	{
		if (generation != _restGeneration || Handler is null)
		{
			return false;
		}

		using var span = MainThreadSpans.Measure(nameof(AppendRestBatch));
		AppendRestTiles(rest);
#if ANDROID
		ShelfSpacingRefresh.Request(StoryList); // Slice 753: every edit of the bound list asks for the covers' column insets again; the new cells are laid out by each batch
#endif
		if (rest.Next < rest.Covers.Count)
		{
			return true;
		}

		EndShelfRest(rest);
		return false;
	}

	// Makes and adds one tile at a time until the turn's time or tile count is used, so the time of the adds (one list event each) counts too, not only the time of making the tiles.
	private void AppendRestTiles(ShelfRest rest)
	{
		var clock = Stopwatch.StartNew();
		int added = 0;
		while (rest.Next < rest.Covers.Count && added < RestBatchTiles && clock.ElapsedMilliseconds < RestBatchMs)
		{
			if (rest.Make(rest.Covers[rest.Next++]) is { } tile)
			{
				_tileSync.Append(_items, [tile], rest.Stamps);
				added++;
			}
		}

		rest.Added += added;
	}

	private void EndShelfRest(ShelfRest rest)
	{
		_rest = null;
		_services.GetRequiredService<StoreClient>().ShelfWhole(); // Slice 775 C1e (e): the full list may load now
#if DEBUG
		DinoReader.Testing.LayoutPassTrace.Note($"[Subscription] shelf rest added tiles={rest.Added} ms={rest.Clock.ElapsedMilliseconds}"); // Slice 775 C1e: the shelf is whole now; a flow that reads the last tiles waits for this line
#endif
		if (rest.CoverLanded)
		{
			_ = RequestShelfRefresh(true); // covers landed while the rest ran and started no new fetches: one rebuild of the whole shelf (as every landing did before) starts the next ones
		}
	}

	// A cover landed while the rest is still to come: the tiles on the shelf take their picture one by one (the same code that made them), and the rest may start. False when no rest is waiting: the caller rebuilds as always.
	private async Task<bool> RefreshShownCoversAsync()
	{
		bool handled = false;
		await OnUiThreadAsync(() => handled = ReplaceShownCovers());
		return handled;
	}

	private bool ReplaceShownCovers()
	{
		if (_rest is not { } rest || Handler is null)
		{
			return false;
		}

		for (int i = 0; i < _items.Count; i++)
		{
			if (_items[i] is StoryTile { Cover.Listed: not null } shown && rest.Make(shown.Cover!) is { } fresh && fresh.ShownKey != shown.ShownKey)
			{
				_tileSync.ReplaceAt(_items, i, fresh, rest.Stamps);
			}
		}

		rest.CoverLanded = true;
		_restTrigger?.TrySetResult();
		return true;
	}
}
