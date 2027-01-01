namespace DinoReader.Core;

/// <summary>A copy that is on this device's shelf, in shelf order: <see cref="StoreId"/> is the store's id of the book (null when it did not come from the store), <see cref="Locked"/> whether it was never bought or its plan ended.</summary>
public readonly record struct ShelfCopy(string StoryId, string? StoreId, bool Locked);

/// <summary>
/// Slice 805 (Decision 183): which books the child's shelf shows and in which order, pure. The shelf holds only the books the family got or bought, in the family's order, a book just bought before them.
/// A book the family did not get or buy is only in the Store: the store's list never reaches the shelf. A locked copy (the plan ended, or it was never bought) is hidden, its files kept (Slices 384 and 666).
/// </summary>
public static class ShelfBooks
{
    /// <param name="copies">The copies on the device, already in the family's order (<see cref="ShelfOrder.Apply{T}"/>).</param>
    /// <param name="justBought">Store ids of the books bought since the shelf was last ordered: a copy that was bought keeps its old place in the stored order, and comes first all the same.</param>
    /// <returns>The story ids to draw, in order: unlocked copies only, a book with two copies of one store id once (at its first place), copies with no store id each their own book.</returns>
    public static IReadOnlyList<string> Own(IReadOnlyList<ShelfCopy> copies, IReadOnlySet<string>? justBought = null)
    {
        HashSet<string> bought = new(justBought ?? new HashSet<string>(), StringComparer.OrdinalIgnoreCase); // the caller's set may compare by case: this list never depends on it
        List<ShelfCopy> own = ShelfOrder.WithFirst(OneOfEach([.. copies.Where(copy => !copy.Locked)]), copy => copy.StoreId is { } id && bought.Contains(id));
        return [.. own.Select(copy => copy.StoryId)];
    }

    // A book with two copies of one store id shows once, at its first place (the family's order); copies with no store id are each their own book.
    private static List<ShelfCopy> OneOfEach(List<ShelfCopy> copies)
    {
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        return [.. copies.Where(copy => copy.StoreId is not { } id || seen.Add(id))];
    }
}
