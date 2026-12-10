namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>Slice 523 (review finding 3): what a replace did. <c>NotQueued</c> means no row matched (already sent, or never queued); <c>Failed</c> means the save threw and the row is as it was.</summary>
public enum UsageReplace
{
    Replaced,
    NotQueued,
    Failed,
}

/// <summary>
/// Slice 523: the two edits of the stored usage queue that must be one save and must roll back. Pure (the save is passed in), so the kill, failed-save, retry and offline cases are tested without MAUI Preferences.
/// An edit changes the in-memory list, saves it ONCE, and when the save throws puts the list back as it was before the edit and lets the exception go on: the count is then neither queued nor counted twice.
/// </summary>
public static class UsageQueueEdit
{
    /// <summary>Swaps the first row <paramref name="matches"/> for <paramref name="change"/> of it, in place (same position), in one <paramref name="save"/>; false (nothing saved) when no row matches.</summary>
    public static bool TryReplace<TEvent>(List<TEvent> queue, Func<TEvent, bool> matches, Func<TEvent, TEvent> change, Action<IReadOnlyList<TEvent>> save)
    {
        int index = queue.FindIndex(new Predicate<TEvent>(matches));
        if (index < 0)
        {
            return false;
        }

        List<TEvent> before = [.. queue];
        queue[index] = change(queue[index]);
        SaveOrRollBack(queue, before, save);
        return true;
    }

    /// <summary>Appends <paramref name="counts"/>, trims to <paramref name="max"/> (noise first, see <see cref="UsageQueueTrim"/>) and saves once; a failed save puts the list back as it was.</summary>
    public static void AddCapped<TEvent>(List<TEvent> queue, IEnumerable<TEvent> counts, int max, Func<TEvent, bool>? isNoise, Action<IReadOnlyList<TEvent>> save)
    {
        List<TEvent> before = [.. queue];
        queue.AddRange(counts);
        UsageQueueTrim.ToCap(queue, max, isNoise);
        SaveOrRollBack(queue, before, save);
    }

    private static void SaveOrRollBack<TEvent>(List<TEvent> queue, List<TEvent> before, Action<IReadOnlyList<TEvent>> save)
    {
        try
        {
            save(queue);
        }
        catch
        {
            queue.Clear();
            queue.AddRange(before);
            throw;
        }
    }
}
