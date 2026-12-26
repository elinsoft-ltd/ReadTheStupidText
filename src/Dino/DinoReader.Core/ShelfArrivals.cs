namespace DinoReader.Core;

/// <summary>Slice 596: one book the grown-up added that is not on the shelf yet, for its dark cover: its listing entry, where it stands in the queue and how far it is (<see cref="CoverProgress.Arriving"/>).</summary>
public sealed record ArrivingBook(StoreItem Item, QueuedBookState State, int Percent);

/// <summary>Slice 596: which books the shelf draws as a dark cover, and where. A book is ready when its pictures and its main-language sound are in.</summary>
public static class ShelfArrivals
{
    /// <summary>
    /// The dark covers, in shelf order: the shelf puts the newest book first, so the one added last comes first and each cover brightens in the place its book will take. A book already on the shelf is drawn as itself, unless
    /// its download still runs (its pictures landed, its sound did not yet).
    /// </summary>
    public static IReadOnlyList<ArrivingBook> Dark(IReadOnlyList<ArrivingBook> queued, IReadOnlySet<string> onShelf) =>
        queued.Where(book => book.State == QueuedBookState.Downloading || !onShelf.Contains(book.Item.Id)).Reverse().ToList();

    /// <summary>Whether the shelf shows other dark covers than it should: the tiles are then built again; a new percent or a failed download only redraws the one cover.</summary>
    public static bool Differ(IReadOnlyList<ArrivingBook> dark, IReadOnlyList<string> shownIds) =>
        !dark.Select(book => book.Item.Id).SequenceEqual(shownIds, StringComparer.OrdinalIgnoreCase);
}
