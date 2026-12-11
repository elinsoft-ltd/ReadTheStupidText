namespace DinoReader.Core;

/// <summary>What a shelf rebuild does to the bound tile list (Slice 601): nothing, a few removes and inserts, or one reset.</summary>
public enum ShelfEditKind
{
    /// <summary>The same book ids in the same order: the collection is not touched (a changed tile is replaced in place by the caller).</summary>
    Keep,

    /// <summary>Removes and inserts for the books that went and came, applied in order, whatever their number.</summary>
    Edit,

    /// <summary>A kept book moved or an id is repeated: the caller clears the same collection and adds every built tile.</summary>
    Reset,
}

/// <summary>A run of neighbouring tiles to remove with one list change: <see cref="Count"/> tiles from <see cref="Start"/> (Slice 606).</summary>
public readonly record struct ShelfRemoveRun(int Start, int Count);

/// <summary>One step of an <see cref="ShelfEditKind.Edit"/> plan: <see cref="Insert"/> false removes the tile at <see cref="Index"/> of the list as it stands at that step; true inserts the built tile that sits at <see cref="Index"/> of the built list, at that same index.</summary>
public readonly record struct ShelfTileStep(bool Insert, int Index);

/// <summary>The answer of <see cref="ShelfTileEdit.Plan"/>.</summary>
public sealed record ShelfTilePlan(ShelfEditKind Kind, IReadOnlyList<ShelfTileStep> Steps)
{
    public static readonly ShelfTilePlan KeepAll = new(ShelfEditKind.Keep, []);

    public static readonly ShelfTilePlan ResetAll = new(ShelfEditKind.Reset, []);
}

/// <summary>
/// Slice 601: a subscription flip rebuilt the whole shelf (clear, then one add per tile) and each of those collection events cost the main thread 180 to 700 ms on iOS with 20 tiles.
/// This is the pure comparison of the book ids on show with the ids just built: the smallest edit. Swapping the list's source for a new collection cost more on both platforms than clear-and-add on the same one, so it is never done.
/// </summary>
public static class ShelfTileEdit
{
    /// <summary>
    /// Same ids in the same order: <see cref="ShelfEditKind.Keep"/>. Ids gone and ids new, the kept ids in the same relative order, any number of them:
    /// <see cref="ShelfEditKind.Edit"/> (removes from the highest index down, then inserts from the lowest built index up, so each index is right when it is used).
    /// A kept id that moved or a repeated id: <see cref="ShelfEditKind.Reset"/>.
    /// </summary>
    public static ShelfTilePlan Plan(IReadOnlyList<string> shownIds, IReadOnlyList<string> builtIds)
    {
        if (shownIds.SequenceEqual(builtIds, StringComparer.Ordinal))
        {
            return ShelfTilePlan.KeepAll;
        }

        HashSet<string> shown = new(shownIds, StringComparer.Ordinal);
        HashSet<string> built = new(builtIds, StringComparer.Ordinal);
        if (shown.Count != shownIds.Count || built.Count != builtIds.Count)
        {
            return ShelfTilePlan.ResetAll; // a repeated id has no safe edit
        }

        if (!shownIds.Where(built.Contains).SequenceEqual(builtIds.Where(shown.Contains), StringComparer.Ordinal))
        {
            return ShelfTilePlan.ResetAll; // a kept book moved
        }

        List<ShelfTileStep> steps = [];
        for (int i = shownIds.Count - 1; i >= 0; i--)
        {
            if (!built.Contains(shownIds[i]))
            {
                steps.Add(new ShelfTileStep(false, i));
            }
        }

        for (int i = 0; i < builtIds.Count; i++)
        {
            if (!shown.Contains(builtIds[i]))
            {
                steps.Add(new ShelfTileStep(true, i));
            }
        }

        return new ShelfTilePlan(ShelfEditKind.Edit, steps);
    }

    /// <summary>
    /// Slice 606: the remove steps of a plan joined into runs of neighbouring indices, one list change per run instead of one per book (8 removes were 702 ms on iOS).
    /// Each run is the lowest index and a count, in the order to apply them (highest first, so every index is still right when it is used). Inserts are not part of it.
    /// </summary>
    public static IReadOnlyList<ShelfRemoveRun> RemoveRuns(ShelfTilePlan plan)
    {
        List<ShelfRemoveRun> runs = [];
        foreach (ShelfTileStep step in plan.Steps.Where(s => !s.Insert))
        {
            if (runs.Count > 0 && runs[^1].Start == step.Index + 1)
            {
                runs[^1] = new ShelfRemoveRun(step.Index, runs[^1].Count + 1);
            }
            else
            {
                runs.Add(new ShelfRemoveRun(step.Index, 1));
            }
        }

        return runs;
    }
}
