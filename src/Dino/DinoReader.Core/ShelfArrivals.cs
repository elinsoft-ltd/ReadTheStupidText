namespace DinoReader.Core;

/// <summary>Slice 596: one book the grown-up added that is not on the shelf yet, for its dark cover: its listing entry, where it stands in the queue and how far it is (<see cref="CoverProgress.Arriving"/>).</summary>
public sealed record ArrivingBook(StoreItem Item, QueuedBookState State, int Percent);

/// <summary>Slice 596: which books the shelf draws as a dark cover, and where. A book is ready when its pictures and its main-language sound are in.</summary>
public static class ShelfArrivals
{
    /// <summary>
    /// The dark covers in front of the shelf, in shelf order: the shelf puts the newest book first, so the one added last comes first and each cover brightens in the place its book will take. A book already on the shelf is drawn
    /// as itself, unless its download still runs (its pictures landed, its sound did not yet) and its door is open.
    /// </summary>
    /// <param name="closed">Slice 801: the shelf books the one door rule (<see cref="BookDoor"/>) keeps closed (their sound in the reading language is not on the phone, whatever the queue says). One that is on the shelf is
    /// never a front cover: it keeps its own tile in its own place, drawn dark, so it does not jump to the front and back and a grown-up can still remove and reorder it.</param>
    public static IReadOnlyList<ArrivingBook> Dark(IReadOnlyList<ArrivingBook> queued, IReadOnlySet<string> onShelf, IReadOnlySet<string>? closed = null) =>
        [.. queued.Where(book => !onShelf.Contains(book.Item.Id) || (book.State == QueuedBookState.Downloading && closed?.Contains(book.Item.Id) != true)).Reverse()];

    /// <summary>Slice 801: how a closed book's cover stands: a coming sound waits or runs, a failed or offline one shows the retry badge, a sound only a newer app can take, or none listed, waits dark with no clock.</summary>
    public static ArrivingBook ClosedCover(StoreItem item, BookDoorReason reason, int percent) => new(item, reason switch
    {
        BookDoorReason.Coming when percent > 0 => QueuedBookState.Downloading,
        BookDoorReason.Failed or BookDoorReason.Offline => QueuedBookState.Failed,
        _ => QueuedBookState.Queued,
    }, reason == BookDoorReason.Coming ? percent : 0);

    /// <summary>Slice 801: the entry a closed shelf book's cover is drawn from when no store list names it (a first start with no internet and no saved list): the book on the phone itself, with nothing to download.</summary>
    public static StoreItem StandIn(Story book) => new(book.SourceId ?? book.Id, book.Title, book.Language, 0, 0, book.Pages.Count, null, null, string.Empty);

    /// <summary>Whether the shelf shows other dark covers than it should: the tiles are then built again; a new percent or a failed download only redraws the one cover.</summary>
    public static bool Differ(IReadOnlyList<ArrivingBook> dark, IReadOnlyList<string> shownIds) =>
        !dark.Select(book => book.Item.Id).SequenceEqual(shownIds, StringComparer.OrdinalIgnoreCase);
}
