using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 801: the one rule that keeps a store book closed until its sound in the reading language is on the phone.
public sealed class BookDoorTests
{
    private static StoreItem Item(IReadOnlyDictionary<string, AudioPackInfo>? audio) =>
        new("pigs", "Pigs", "en", 1, 1, 5, 3, null, "https://x/pigs", Audio: audio);

    private static AudioPackInfo Newer() => new(1, 1000, "https://x/p.zip") { Schema = new BookSchema(ReaderSchema.Version + 1, []) };

    private static BookDoorLook Look(StoreItem? listed, string language = "de", bool onPhone = false, bool listKnown = true, bool rejected = false, bool failed = false, bool online = true,
        bool store = true, bool family = false) =>
        new(store, family, onPhone, listKnown, listed, language, rejected, failed, online);

    private static StoreItem WithPack(string language) => Item(new Dictionary<string, AudioPackInfo> { [language] = CurrentReader.Pack(1, 1000, "https://x/p.zip") });

    [Fact]
    public void The_german_case_of_the_bug_is_closed_as_newer_app_never_open_and_silent()
    {
        StoreItem listed = Item(new Dictionary<string, AudioPackInfo> { ["de"] = Newer() }); // the list holds only a pack for a newer reader; the English pack is on the phone
        BookDoorAnswer answer = BookDoor.Of(Look(listed, "de", onPhone: false));
        Assert.Equal(BookDoorReason.NewerApp, answer.Reason);
        Assert.False(answer.IsOpen);
        Assert.False(answer.CanArrive);
    }

    [Fact]
    public void A_pack_on_the_phone_opens_the_book_whatever_the_list_says()
    {
        Assert.True(BookDoor.Of(Look(Item(new Dictionary<string, AudioPackInfo> { ["de"] = Newer() }), onPhone: true)).IsOpen);
        Assert.True(BookDoor.Of(Look(null, onPhone: true, listKnown: false)).IsOpen);
    }

    [Fact]
    public void An_own_book_and_a_wholly_family_recorded_book_are_open()
    {
        Assert.True(BookDoor.Of(Look(null, store: false, listKnown: false)).IsOpen);
        Assert.True(BookDoor.Of(Look(WithPack("de"), family: true, online: false)).IsOpen);
    }

    [Fact]
    public void A_book_the_live_list_no_longer_holds_stays_open()
    {
        Assert.True(BookDoor.Of(Look(null)).IsOpen);
    }

    [Fact]
    public void With_no_list_known_at_all_a_store_book_is_closed_as_offline()
    {
        Assert.Equal(BookDoorReason.Offline, BookDoor.Of(Look(null, listKnown: false)).Reason);
    }

    [Fact]
    public void A_language_the_list_has_no_sound_for_is_closed_as_not_listed()
    {
        Assert.Equal(BookDoorReason.NotListed, BookDoor.Of(Look(WithPack("fr"))).Reason);
        Assert.Equal(BookDoorReason.NotListed, BookDoor.Of(Look(Item(null))).Reason);
    }

    [Fact]
    public void A_listed_pack_not_on_the_phone_is_coming_failed_or_offline()
    {
        StoreItem listed = WithPack("de");
        Assert.Equal(BookDoorReason.Coming, BookDoor.Of(Look(listed)).Reason);
        Assert.Equal(BookDoorReason.Failed, BookDoor.Of(Look(listed, failed: true)).Reason);
        Assert.Equal(BookDoorReason.Failed, BookDoor.Of(Look(listed, rejected: true)).Reason); // a pack that did not fit the text counts as failed
        Assert.Equal(BookDoorReason.Offline, BookDoor.Of(Look(listed, online: false)).Reason);
        Assert.All(new[] { BookDoorReason.Coming, BookDoorReason.Failed, BookDoorReason.Offline }, reason => Assert.True(BookDoorAnswer.Closed(reason).CanArrive));
    }

    [Fact]
    public void A_closed_book_opens_again_when_what_closed_it_goes_away()
    {
        StoreItem listed = WithPack("de");
        Assert.False(BookDoor.Of(Look(listed, failed: true)).IsOpen);
        Assert.True(BookDoor.Of(Look(listed, failed: true, onPhone: true)).IsOpen); // the pack landed
        Assert.False(BookDoor.Of(Look(listed, online: false)).IsOpen);
        Assert.Equal(BookDoorReason.Coming, BookDoor.Of(Look(listed, online: true)).Reason); // the network is back: the sound is asked for again
        Assert.Equal(BookDoorReason.NewerApp, BookDoor.Of(Look(Item(new Dictionary<string, AudioPackInfo> { ["de"] = Newer() }))).Reason);
        Assert.True(BookDoor.Of(Look(WithPack("de"), "de", onPhone: true)).IsOpen); // the list refreshed and the app updated: the pack is taken
        Assert.Equal(BookDoorReason.Coming, BookDoor.Of(Look(listed, "de")).Reason);
        Assert.Equal(BookDoorReason.NotListed, BookDoor.Of(Look(listed, "fr")).Reason); // a language change asks the same rule again
    }

    [Fact]
    public void A_books_own_language_reads_with_no_pack_only_when_a_known_list_holds_no_sound_for_it()
    {
        Assert.False(BookDoor.OwnLanguageReads("en", "en", null, listKnown: false)); // first start with no internet: closed as offline, its own language included
        Assert.Equal(BookDoorReason.Offline, BookDoor.Of(Look(null, "en", listKnown: false)).Reason);
        Assert.True(BookDoor.OwnLanguageReads("en", "en-GB", WithPack("de"), listKnown: true));
        Assert.False(BookDoor.OwnLanguageReads("en", "en", WithPack("en"), listKnown: true)); // its sound is a pack like any other
        Assert.False(BookDoor.OwnLanguageReads("en", "de", WithPack("de"), listKnown: true));
        Assert.False(BookDoor.OwnLanguageReads(null, "en", WithPack("de"), listKnown: true));
    }

    [Fact]
    public void A_language_the_list_was_not_read_for_is_offline_without_a_network_and_coming_with_one_never_not_listed()
    {
        StoreItem held = WithPack("en"); // the family's list was read for English only; the language was just changed to German
        BookDoorAnswer offline = BookDoor.Of(Look(held, "de", online: false) with { ListRead = false });
        BookDoorAnswer online = BookDoor.Of(Look(held, "de", online: true) with { ListRead = false });
        Assert.Equal(BookDoorReason.Offline, offline.Reason);
        Assert.Equal(BookDoorReason.Coming, online.Reason);
        Assert.True(offline.CanArrive);
        Assert.True(online.CanArrive);
        Assert.Equal(BookDoorReason.NotListed, BookDoor.Of(Look(held, "de") with { ListRead = true }).Reason); // a list read for German with no German sound
    }

    [Fact]
    public void A_book_never_opens_silently_in_its_own_language_on_a_list_not_read_for_that_language()
    {
        Assert.True(BookDoor.OwnLanguageReads("en", "en", null, listKnown: true, listRead: true));
        Assert.False(BookDoor.OwnLanguageReads("en", "en", WithPack("de"), listKnown: true, listRead: false));
    }

    private static Story Recorded(params StoryClipKey[] clips) =>
        new("id", "Pigs", "en", DateTimeOffset.UnixEpoch, [new StoryPage("One. And more."), new StoryPage("Two. And more.")], [], CoverStyle.Colour, 0, string.Empty, UseRecordings: true,
            PieceRecordings: clips.ToDictionary(key => key, key => new PageRecording(key.Language, 1, StoryRecordings.FileNameOf(key))));

    private static StoryClipKey Take(int page, string language, int? sentence = null) =>
        sentence is { } only ? new StoryClipKey(page, only, only, language) : StoryClipKey.OfPage(page, language);

    [Fact]
    public void A_book_recorded_page_by_page_is_wholly_recorded_in_that_language_only()
    {
        Story whole = Recorded(Take(0, "de"), Take(1, "de"));

        Assert.True(BookDoorRecorded.Of(whole, "de"));
        Assert.False(BookDoorRecorded.Of(whole, "fr"));
        Assert.False(BookDoorRecorded.Of(Recorded(Take(0, "de")), "de")); // one page is missing
        Assert.False(BookDoorRecorded.Of(whole with { UseRecordings = false }, "de")); // "Read with my voice" is off
        Assert.False(BookDoorRecorded.Of(whole with { PieceRecordings = null }, "de"));
    }

    [Fact]
    public async Task A_book_recorded_in_lines_is_counted_once_in_the_background_and_tells_the_shelf()
    {
        Story lines = Recorded(Take(0, "de"), Take(1, "de", sentence: 0));
        int counts = 0;
        int changes = 0;
        var work = new List<Task>();
        var books = new FamilyRecordedBooks((_, _) => { counts++; return Task.FromResult(true); }, run => work.Add(run()), () => changes++);

        Assert.Null(BookDoorRecorded.Of(lines, "de"));
        Assert.False(books.IsWhole(lines, "de")); // closed a moment longer, never silent
        await Task.WhenAll(work);
        Assert.True(books.IsWhole(lines, "de"));
        Assert.True(books.IsWhole(lines, "de"));
        Assert.Equal((1, 1), (counts, changes));
    }

    [Fact]
    public async Task A_count_that_failed_is_forgotten_and_asked_again()
    {
        Story lines = Recorded(Take(0, "de"), Take(1, "de", sentence: 0));
        int counts = 0;
        var work = new List<Task>();
        var books = new FamilyRecordedBooks((_, _) => ++counts == 1 ? Task.FromException<bool>(new IOException("gone")) : Task.FromResult(true), run => work.Add(run()), () => { });

        Assert.False(books.IsWhole(lines, "de"));
        await Assert.ThrowsAsync<IOException>(() => Task.WhenAll(work));
        work.Clear();
        Assert.False(books.IsWhole(lines, "de"));
        await Task.WhenAll(work);
        Assert.True(books.IsWhole(lines, "de"));
    }

    private sealed class DoorRun(Task previous) : ShelfRun("de", false, previous);

    // How a failed book's cover is drawn while no try of it runs, from the run book's own answer.
    private static BookDoorReason DrawnFailed(ShelfRunBook<DoorRun> runs, bool online = true) =>
        BookDoor.Drawn(BookDoorReason.Failed, trying: false, runs.IsOnItsWay("de", "pigs", expected: true), online);

    // A live run that failed this book earlier and still fetches another one.
    private static (ShelfRunBook<DoorRun> Runs, DoorRun Run) RunPastTheBook()
    {
        var runs = new ShelfRunBook<DoorRun>();
        DoorRun run = runs.Begin("de", visible: false, allowed: true, previous => new DoorRun(previous)).Run!;
        run.Pending.Add("other");
        run.Planned = true;
        return (runs, run);
    }

    [Fact]
    public void A_failed_book_is_drawn_as_coming_while_it_is_asked_for_and_waits_its_turn()
    {
        (ShelfRunBook<DoorRun> runs, DoorRun run) = RunPastTheBook();
        Assert.Equal(BookDoorReason.Failed, DrawnFailed(runs)); // failed, not asked: the badge stays

        runs.Ask("de", ["pigs"]);
        Assert.Equal(BookDoorReason.Coming, DrawnFailed(runs));
        Assert.Equal(BookDoorReason.Failed, DrawnFailed(runs, online: false)); // no network: the badge comes back

        run.Handled("pigs");
        Assert.Equal(BookDoorReason.Failed, DrawnFailed(runs)); // the try ended and failed again
    }

    [Fact]
    public void An_ask_that_ends_without_a_try_brings_the_badge_back()
    {
        (ShelfRunBook<DoorRun> runs, DoorRun run) = RunPastTheBook();
        runs.Ask("de", ["pigs"]);

        runs.End(run);

        Assert.Equal(BookDoorReason.Failed, DrawnFailed(runs));
    }

    [Fact]
    public void A_try_that_runs_is_drawn_as_coming_and_only_a_failed_book_is_redrawn()
    {
        Assert.Equal(BookDoorReason.Coming, BookDoor.Drawn(BookDoorReason.Failed, trying: true, onItsWay: false, online: false));
        Assert.All(Enum.GetValues<BookDoorReason>().Where(reason => reason != BookDoorReason.Failed),
            reason => Assert.Equal(reason, BookDoor.Drawn(reason, trying: true, onItsWay: true, online: true)));
    }

    [Fact]
    public void The_reasons_have_their_own_analytics_words()
    {
        Assert.Equal(["coming", "failed", "offline", "newer_app", "not_listed"], Enum.GetValues<BookDoorReason>().Select(BookDoor.Word));
    }
}
