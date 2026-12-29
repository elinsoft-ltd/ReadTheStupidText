namespace DinoReader.Core;

/// <summary>
/// Slice 672 item 2: where a child that was taken out of a layout goes back, so the layout keeps its first (z) order. Pure: it takes the original order and the children now in the layout.
/// </summary>
public static class DeferredChildren
{
    /// <summary>
    /// The index to insert <paramref name="child"/> at: just before the first child now in the layout that came after it originally, else at the end. A child that was never in the original
    /// order (one added later) is skipped, it keeps its own place.
    /// </summary>
    public static int InsertIndex<T>(IReadOnlyList<T> original, IReadOnlyList<T> current, T child) where T : class
    {
        int childAt = IndexOf(original, child);
        for (int i = 0; i < current.Count; i++)
        {
            int at = IndexOf(original, current[i]);
            if (childAt >= 0 && at > childAt)
            {
                return i;
            }
        }

        return current.Count;
    }

    private static int IndexOf<T>(IReadOnlyList<T> list, T item) where T : class
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }
}
