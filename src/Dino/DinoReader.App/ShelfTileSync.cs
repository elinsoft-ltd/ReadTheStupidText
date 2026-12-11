using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using DinoReader.Core;
using MainThreadSpans = DinoReader.Testing.MainThreadSpans;

namespace DinoReader;

/// <summary>What <see cref="ShelfTileSync.Apply"/> did: <see cref="Events"/> collection events raised on the bound list, <see cref="Updated"/> tiles replaced because what they show changed, and for a reset the new collection the caller must bind.</summary>
internal sealed record ShelfSyncResult(ShelfEditKind Kind, int Events, int Updated, ObservableCollection<object>? NewItems);

/// <summary>
/// Slice 601: brings the shelf's bound tile list to the tiles just built with the fewest collection events (a subscription flip used to clear it and add every tile again: 25 adds cost 8.5 s of main thread on iOS).
/// A <see cref="StoryTile"/> is an immutable record, so a tile whose shown state changed (lapsed, price, title, cover, the story itself) is replaced at its own index with the indexer, one Replace event for that cell and none for the others.
/// Which tiles changed is read from a key per book id: the story's own hash (computed off the main thread, <see cref="StampsOf"/>) plus everything the tile template shows that is not in the story.
/// </summary>
internal sealed class ShelfTileSync
{
	private Dictionary<string, string> _keys = [];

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
		catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException)
		{
			// no-fallback: a story that cannot be written is simply treated as changed, so its tile is replaced
			return Guid.NewGuid().ToString("N");
		}
	}

	private static string KeyOf(StoryTile tile, IReadOnlyDictionary<string, string> stamps) =>
		string.Join('|', stamps.GetValueOrDefault(tile.Story.Id, string.Empty), tile.Title, tile.IsLapsed, tile.BuyPrice, tile.CoverImagePath, tile.Mode.IsGrownUp);

	/// <summary>Edits <paramref name="items"/> to hold <paramref name="built"/>; on a reset <paramref name="items"/> is left alone and the result carries the new collection.</summary>
	internal ShelfSyncResult Apply(ObservableCollection<object> items, IReadOnlyList<StoryTile> built, IReadOnlyDictionary<string, string> stamps)
	{
		Dictionary<string, string> newKeys = built.ToDictionary(tile => tile.Story.Id, tile => KeyOf(tile, stamps), StringComparer.Ordinal);
		List<string> shownIds = [.. items.OfType<StoryTile>().Select(tile => tile.Story.Id)];
		List<string> builtIds = [.. built.Select(tile => tile.Story.Id)];
		ShelfTilePlan plan = items.Count == shownIds.Count && builtIds.Distinct(StringComparer.Ordinal).Count() == builtIds.Count
			? ShelfTileEdit.Plan(shownIds, builtIds, ShelfTileEdit.MaxEvents)
			: ShelfTilePlan.ResetAll;
		ShelfSyncResult result = plan.Kind == ShelfEditKind.Reset // only removes and inserts are held to the limit; any number of in-place replaces rides along
			? Reset(built)
			: EditInPlace(items, built, plan, newKeys);
		_keys = newKeys;
		return result;
	}

	private static ShelfSyncResult Reset(IReadOnlyList<StoryTile> built)
	{
		ObservableCollection<object> fresh;
		using (MainThreadSpans.Measure("StoryList.AddItems")) // the new collection is not bound yet: no event reaches the list
		{
			fresh = new ObservableCollection<object>(built);
		}

		return new ShelfSyncResult(ShelfEditKind.Reset, 1, 0, fresh);
	}

	private ShelfSyncResult EditInPlace(ObservableCollection<object> items, IReadOnlyList<StoryTile> built, ShelfTilePlan plan, Dictionary<string, string> newKeys)
	{
		using (MainThreadSpans.Measure("StoryList.EditItems"))
		{
			foreach (ShelfTileStep step in plan.Steps)
			{
				if (step.Insert)
				{
					items.Insert(step.Index, built[step.Index]);
				}
				else
				{
					items.RemoveAt(step.Index);
				}
			}
		}

		int updated = 0;
		using (MainThreadSpans.Measure("StoryTile.UpdateInPlace"))
		{
			for (int i = 0; i < built.Count; i++)
			{
				string id = built[i].Story.Id;
				if (_keys.TryGetValue(id, out string? old) && old != newKeys[id])
				{
					items[i] = built[i]; // one Replace event: that cell binds the new tile
					updated++;
				}
			}
		}

		return new ShelfSyncResult(plan.Kind, plan.Steps.Count, updated, null);
	}
}
