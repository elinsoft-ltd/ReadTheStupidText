namespace DinoReader.Core;

/// <summary>Slice 801: why a book stays closed. The words are the analytics values, so they are never renamed.</summary>
public enum BookDoorReason
{
    /// <summary>The sound in the reading language is being fetched, or waits for its turn.</summary>
    Coming,

    /// <summary>The sound was fetched and did not come or did not fit the text on the phone.</summary>
    Failed,

    /// <summary>There is no network (or no book list at all yet), so the sound cannot come now.</summary>
    Offline,

    /// <summary>The store holds the sound only for a newer app: the parent updates the app.</summary>
    NewerApp,

    /// <summary>The store lists the book and holds no sound in this language at all.</summary>
    NotListed,
}

/// <summary>The answer of <see cref="BookDoor.Of"/>: open, or closed with the one reason.</summary>
public readonly record struct BookDoorAnswer(BookDoorReason? Reason)
{
    public static BookDoorAnswer Open { get; } = new(null);

    public bool IsOpen => Reason is null;

    public static BookDoorAnswer Closed(BookDoorReason reason) => new(reason);

    /// <summary>The closed books whose sound can still arrive by itself: the shelf shows them with the clock or the retry badge, not the update words.</summary>
    public bool CanArrive => Reason is BookDoorReason.Coming or BookDoorReason.Failed or BookDoorReason.Offline;
}

/// <summary>
/// What is known about one book in one reading language, passed in so the rule never touches the disk, the network or a clock (Slice 801).
/// </summary>
/// <param name="IsStoreBook">The book came from the store (an own or imported book has no store sound).</param>
/// <param name="WhollyFamilyRecorded">Every page of the book is a family recording in this language: no sound is needed from the store.</param>
/// <param name="SoundOnPhone">The book's sound in this language is on the phone: any working version of its pack, or the book's own language, which its package carries.</param>
/// <param name="ListKnown">A store list is known at all (this launch's, else the saved one).</param>
/// <param name="Listed">The book's entry in the known list, or null when the list does not hold it any more.</param>
/// <param name="Language">The reading language.</param>
/// <param name="PackRejected">The pack was fetched and did not fit the text on the phone.</param>
/// <param name="PackFailed">The last try to fetch the pack failed.</param>
/// <param name="Online">The phone has a network.</param>
/// <param name="ListRead">The known list was read for <paramref name="Language"/> (it then holds that language's sound when the store has any); false right after a language change, until the list is read again (Slice 832 B2).</param>
public readonly record struct BookDoorLook(
    bool IsStoreBook, bool WhollyFamilyRecorded, bool SoundOnPhone, bool ListKnown, StoreItem? Listed, string Language, bool PackRejected, bool PackFailed, bool Online, bool ListRead = true);

/// <summary>
/// Slice 801: the one rule that says whether a book may be opened in a reading language (Slice 596: "a book is ready when its pictures and its main-language sound are in"). Every way into a read asks it, so no path
/// reads a store book silently. Pure. A book that is on the phone with a working older pack stays open; the rule never looks at the pack's version.
/// </summary>
public static class BookDoor
{
    public static BookDoorAnswer Of(BookDoorLook look)
    {
        if (!look.IsStoreBook || look.WhollyFamilyRecorded || look.SoundOnPhone)
        {
            return BookDoorAnswer.Open;
        }

        if (!look.ListKnown)
        {
            return BookDoorAnswer.Closed(BookDoorReason.Offline); // nothing is known about the store, so no sound can be asked for
        }

        if (look.Listed is not { } item)
        {
            return BookDoorAnswer.Open; // the live list no longer holds the book: no sound can ever come, and a closed door would shut it for good
        }

        return ClosedFor(look, item);
    }

    /// <summary>
    /// Whether a book reads in its own language as it always did, with no pack: a list is known and holds no sound in that language for it, so nothing can come (the own language is a pack too, Slice 720 D2).
    /// With no list known at all nobody can say so: the book stays closed as offline, its own language included.
    /// </summary>
    public static bool OwnLanguageReads(string? bookLanguage, string language, StoreItem? listed, bool listKnown, bool listRead = true)
    {
        string key = BundledTranslations.Key(language);
        return listKnown && listRead && bookLanguage is not null && BundledTranslations.Key(bookLanguage) == key && listed?.ListedAudioIn(key) is null;
    }

    private static BookDoorAnswer ClosedFor(BookDoorLook look, StoreItem item)
    {
        if (item.ListedAudioIn(look.Language) is null)
        {
            // a list never read for this language says nothing about its sound: it is asked for again (online) or cannot be (offline)
            return look.ListRead ? BookDoorAnswer.Closed(BookDoorReason.NotListed) : BookDoorAnswer.Closed(look.Online ? BookDoorReason.Coming : BookDoorReason.Offline);
        }

        if (item.AudioIn(look.Language) is null)
        {
            return BookDoorAnswer.Closed(BookDoorReason.NewerApp);
        }

        if (look.PackRejected || look.PackFailed)
        {
            return BookDoorAnswer.Closed(BookDoorReason.Failed);
        }

        return BookDoorAnswer.Closed(look.Online ? BookDoorReason.Coming : BookDoorReason.Offline);
    }

    /// <summary>
    /// How a closed book's cover is drawn: a failed one is drawn as coming while its sound is being tried, or while it is asked for and waits its turn and there is a network. An ask that came to nothing is neither,
    /// so its retry badge comes back.
    /// </summary>
    /// <param name="onItsWay">A live run still has to fetch the book, reads the list, or was asked for it (<see cref="ShelfRunBook{TRun}.IsOnItsWay"/>).</param>
    public static BookDoorReason Drawn(BookDoorReason reason, bool trying, bool onItsWay, bool online) =>
        reason == BookDoorReason.Failed && (trying || (onItsWay && online)) ? BookDoorReason.Coming : reason;

    /// <summary>The analytics word of a reason (Slice 801), the first half of the <c>book_closed</c> detail (<see cref="BookDoorUsage"/>).</summary>
    public static string Word(BookDoorReason reason) => reason switch
    {
        BookDoorReason.Coming => "coming",
        BookDoorReason.Failed => "failed",
        BookDoorReason.Offline => "offline",
        BookDoorReason.NewerApp => "newer_app",
        _ => "not_listed",
    };
}
