using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using DinoReader.Core;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans;

namespace DinoReader;

/// <summary>Slice 606: the shelf's bound list. Adds one change that removes a run of neighbouring items as a single collection event (a plain ObservableCollection raises one per item).</summary>
internal sealed class ShelfItems : ObservableCollection<object>
{
	/// <summary>Removes <paramref name="count"/> items from <paramref name="start"/> and raises one Remove event naming all of them.</summary>
	internal void RemoveRange(int start, int count)
	{
		CheckReentrancy();
		List<object> removed = [.. Items.Skip(start).Take(count)];
		for (int i = 0; i < removed.Count; i++)
		{
			Items.RemoveAt(start);
		}

		OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
		OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
		OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removed, start));
	}
}

/// <summary>What <see cref="ShelfTileSync.Apply"/> did: <see cref="Events"/> collection events raised on the bound list and <see cref="Updated"/> tiles replaced because what they show changed.</summary>
internal sealed record ShelfSyncResult(ShelfEditKind Kind, int Events, int Updated);

/// <summary>
/// Slice 601: brings the shelf's bound tile list to the tiles just built with the fewest collection events (a subscription flip used to clear it and add every tile again: 25 adds cost 8.5 s of main thread on iOS).
/// A <see cref="StoryTile"/> is an immutable record, so a tile whose shown state changed (lapsed, price, title, cover, the story itself) is replaced at its own index with the indexer, one Replace event for that cell and none for the others.
/// Which tiles changed is read from a key per book id: the story's own hash (computed off the main thread, <see cref="StampsOf"/>) plus everything the tile template shows that is not in the story.
/// </summary>
internal sealed class ShelfTileSync
{
	private Dictionary<string, string> _keys = [];
	private Dictionary<string, string> _corners = []; // Slice 606: the corner-only key per book (the lock), kept apart so a lock change notifies the tile instead of replacing it

	/// <summary>A hash of each story's whole stored form, by id. Slow for a big shelf: call it off the main thread. A story that cannot be written gets a one-off stamp, so its tile is always replaced.</summary>
	internal static Dictionary<string, string> StampsOf(IReadOnlyList<Story> stories)
	{
		Dictionary<string, string> stamps = [];
		foreach (Story story in stories)
		{
			stamps[story.Id] = StampOf(story);
		}

		return stamps;
	}

	private static string StampOf(Story story)
	{
		try
		{
			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(StoryJson.Serialize(story))));
		}
		catch (Exception ex) when (ex is not OutOfMemoryException)
		{
			// no-fallback: any story that cannot be written (a serializer failure of any kind) is simply treated as changed, so its tile is replaced and the other books still rebuild
			return Guid.NewGuid().ToString("N");
		}
	}

	// The story's own hash plus the tile's ShownKey: every value the tile templates bind, as the tile computes it now (so the app language, the price text and the lock all count).
	private static string KeyOf(StoryTile tile, IReadOnlyDictionary<string, string> stamps) =>
		string.Join('#', stamps.GetValueOrDefault(tile.Story.Id, string.Empty), tile.ShownKey);

	/// <summary>Edits <paramref name="items"/> to hold <paramref name="built"/>; a reset clears the same collection and adds every tile (a new collection bound as the list's source cost more).</summary>
	internal ShelfSyncResult Apply(ShelfItems items, IReadOnlyList<StoryTile> built, IReadOnlyDictionary<string, string> stamps)
	{
		Dictionary<string, string> newKeys = ShelfTileKeys.ById(built.Select(tile => (tile.Story.Id, KeyOf(tile, stamps)))); // never throws on a repeated id: Plan sends that list to a reset
		Dictionary<string, string> newCorners = ShelfTileKeys.ById(built.Select(tile => (tile.Story.Id, tile.CornerKey)));
		List<string> shownIds = [.. items.OfType<StoryTile>().Select(tile => tile.Story.Id)];
		List<string> builtIds = [.. built.Select(tile => tile.Story.Id)];
		ShelfTilePlan plan = items.Count == shownIds.Count
			? ShelfTileEdit.Plan(shownIds, builtIds)
			: ShelfTilePlan.ResetAll;
		ShelfSyncResult result = plan.Kind == ShelfEditKind.Reset
			? Reset(items, built)
			: EditInPlace(items, built, plan, newKeys, newCorners);
		_keys = newKeys;
		_corners = newCorners;
		return result;
	}

	/// <summary>Slice 775 C1e (c): adds <paramref name="tiles"/> at the end of the list, in order, and remembers their keys, so a later <see cref="Apply"/> sees them as already shown. Nothing already in the list moves.</summary>
	internal void Append(ShelfItems items, IReadOnlyList<StoryTile> tiles, IReadOnlyDictionary<string, string> stamps)
	{
		foreach (StoryTile tile in tiles)
		{
			items.Add(tile);
			Remember(tile, stamps);
		}
	}

	/// <summary>Slice 775 C1e (c): one cell shows <paramref name="tile"/> now (a cover landed while the rest of the shelf was still to come).</summary>
	internal void ReplaceAt(ShelfItems items, int index, StoryTile tile, IReadOnlyDictionary<string, string> stamps)
	{
		items[index] = tile;
		Remember(tile, stamps);
	}

	private void Remember(StoryTile tile, IReadOnlyDictionary<string, string> stamps)
	{
		_keys[tile.Story.Id] = KeyOf(tile, stamps);
		_corners[tile.Story.Id] = tile.CornerKey;
	}

	private static ShelfSyncResult Reset(ShelfItems items, IReadOnlyList<StoryTile> built)
	{
		using (MainThreadSpans.Measure("StoryList.ResetItems"))
		{
			items.Clear();
			foreach (StoryTile tile in built)
			{
				items.Add(tile);
			}
		}

		return new ShelfSyncResult(ShelfEditKind.Reset, built.Count + 1, 0);
	}

	private ShelfSyncResult EditInPlace(ShelfItems items, IReadOnlyList<StoryTile> built, ShelfTilePlan plan, Dictionary<string, string> newKeys, Dictionary<string, string> newCorners)
	{
		int events = 0;
		using (MainThreadSpans.Measure("StoryList.EditItems"))
		{
			events = RemoveGone(items, plan) + InsertNew(items, built, plan);
		}

		int updated = 0;
		using (MainThreadSpans.Measure("StoryTile.UpdateInPlace"))
		{
			for (int i = 0; i < built.Count; i++)
			{
				string id = built[i].Story.Id;
				switch (ShelfTileKeys.Compare(_keys.GetValueOrDefault(id), newKeys[id], _corners.GetValueOrDefault(id), newCorners[id]))
				{
					case TileChange.Replace:
						items[i] = built[i]; // one Replace event: that cell binds the new tile
						updated++;
						break;
					case TileChange.CornerOnly:
						(items[i] as StoryTile)?.NotifyCornerChanged(); // Slice 606: the same tile, no collection event; its "..." dot follows the live mode
						break;
				}
			}
		}

		return new ShelfSyncResult(plan.Kind, events, updated);
	}

	// Slice 606: neighbouring removes are one list change where the platform list takes a range remove (off everywhere, see RangeRemoveIsSafe); others, and a lone book, go one at a time.
	private static int RemoveGone(ShelfItems items, ShelfTilePlan plan)
	{
		IReadOnlyList<ShelfRemoveRun> runs = ShelfTileEdit.RemoveRuns(plan);
		foreach (ShelfRemoveRun run in runs)
		{
			if (run.Count > 1 && RangeRemoveIsSafe)
			{
				items.RemoveRange(run.Start, run.Count);
			}
			else
			{
				for (int i = 0; i < run.Count; i++)
				{
					items.RemoveAt(run.Start + run.Count - 1 - i); // highest first, as the plan's indices expect
				}
			}
		}

		return runs.Sum(run => run.Count > 1 && RangeRemoveIsSafe ? 1 : run.Count);
	}

	private static int InsertNew(ShelfItems items, IReadOnlyList<StoryTile> built, ShelfTilePlan plan)
	{
		int inserted = 0;
		foreach (ShelfTileStep step in plan.Steps.Where(s => s.Insert))
		{
			items.Insert(step.Index, built[step.Index]);
			inserted++;
		}

		return inserted;
	}

	// Slice 606 (d): a Remove event naming several neighbouring items is read by MAUI's iOS list as one range. On iOS only: the S21 (Android) showed 3 ms for the 8-book single removes, so nothing to gain there; Windows keeps single removes.
	// Measured and rejected: iOS simulator run 49893905914 (range remove on, Debug) gave `shelf edit=Edit events=8 updated=0`, `shelf rebuild ms=194`; the single removes of run 49853555216 gave events=8, 195 ms. No faster, so it stays off everywhere.
	private static bool RangeRemoveIsSafe => false;
}
