using System.Text.Json;

namespace DinoReader.Core;

/// <summary>
/// The order a grown-up gave the shelf (Slice 264): a list of book ids kept in <c>shelf-order.json</c> in the library root. Pure rules only; the file is read and
/// written by <see cref="FileStoryLibrary"/>. A book missing from the list (a new store, own or restored book) comes first, then the listed ids in their order;
/// listed ids that are no longer on the shelf are dropped. No list, or one that does not parse, leaves today's order.
/// </summary>
public static class ShelfOrder
{
    public const string FileName = "shelf-order.json";

    /// <summary>The books in shelf order: unlisted ones first (in the order given), then the listed ones in the stored order.</summary>
    public static List<T> Apply<T>(IReadOnlyList<T> items, Func<T, string> idOf, IReadOnlyList<string> stored)
    {
        if (stored.Count == 0)
        {
            return [.. items];
        }

        var position = new Dictionary<string, int>();
        foreach (string id in stored)
        {
            position.TryAdd(id, position.Count);
        }

        List<T> unlisted = [.. items.Where(item => !position.ContainsKey(idOf(item)))];
        IEnumerable<T> listed = items.Where(item => position.ContainsKey(idOf(item))).OrderBy(item => position[idOf(item)]);
        return [.. unlisted, .. listed];
    }

    /// <summary>Slice 775 C1: the items with those that are <paramref name="first"/> (a book just bought) moved to the front; both groups keep the order given.</summary>
    public static List<T> WithFirst<T>(IReadOnlyList<T> items, Func<T, bool> first) => [.. items.Where(first), .. items.Where(item => !first(item))];

    /// <summary>The order with <paramref name="id"/> taken out and put at <paramref name="slot"/> (0-based, clamped), as a drop or an arrow key does. 1..4 with 1 at slot 3 gives 2,3,4,1.</summary>
    public static List<string> MoveToSlot(IReadOnlyList<string> order, string id, int slot)
    {
        List<string> result = [.. order.Where(other => other != id)];
        result.Insert(Math.Clamp(slot, 0, result.Count), id);
        return result;
    }

    /// <summary>
    /// The order to store after a reorder of the books <paramref name="shown"/>: stored ids that were not shown (on disk but not on the screen) stay, each right after the id that preceded it
    /// in the stored list (first if none did), so they keep their old relative place instead of coming back at the front.
    /// </summary>
    public static List<string> MergeShown(IReadOnlyList<string> stored, IReadOnlyList<string> shown)
    {
        List<string> result = [.. shown.Distinct()]; // a repeated id would come out twice in the stored list (Slice 298)
        var shownSet = new HashSet<string>(shown);
        for (int i = 0; i < stored.Count; i++)
        {
            if (shownSet.Contains(stored[i]) || result.Contains(stored[i]))
            {
                continue;
            }

            int at = i == 0 ? 0 : result.IndexOf(stored[i - 1]) + 1; // the previous stored id is already in result (shown, or kept just before)
            result.Insert(Math.Max(at, 0), stored[i]);
        }

        return result;
    }

    /// <summary>Slice 596: the stored ids with <paramref name="newId"/> where <paramref name="oldId"/> was (a book's new copy). Unchanged when the old one is not listed, or the new one already has a place.</summary>
    public static List<string> Replace(IReadOnlyList<string> stored, string oldId, string newId) =>
        stored.Contains(newId) ? [.. stored] : [.. stored.Select(id => id == oldId ? newId : id)];

    /// <summary>The stored ids without <paramref name="id"/>, so a book removed from the shelf and added again does not return to its old slot.</summary>
    public static List<string> Without(IReadOnlyList<string> stored, string id) => [.. stored.Where(other => other != id)];

    /// <summary>
    /// The ids in a stored file; an empty list when the text is missing. Text that is not a JSON list of strings throws <see cref="ShelfOrderUnreadableException"/> (an <see cref="IOException"/>),
    /// so the library, which already reports an unreadable order file and falls back to the default order, counts it too.
    /// </summary>
    public static IReadOnlyList<string> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json)?.Where(id => !string.IsNullOrEmpty(id)).ToList() ?? [];
        }
        catch (JsonException ex)
        {
            // no-fallback: a pure parser with no sink; rethrown as an IOException that FileStoryLibrary reports (shelf_order_unreadable) where it reads the file
            throw new ShelfOrderUnreadableException(ex);
        }
    }

    public static string Serialize(IReadOnlyList<string> ids) => JsonSerializer.Serialize(ids);
}

/// <summary>The shelf order file holds text that is not a JSON list of ids. An <see cref="IOException"/>, so the places that already treat an unreadable order file as "use the default order" report it.</summary>
public sealed class ShelfOrderUnreadableException(Exception inner) : IOException("The shelf order file is not a list of book ids.", inner);
