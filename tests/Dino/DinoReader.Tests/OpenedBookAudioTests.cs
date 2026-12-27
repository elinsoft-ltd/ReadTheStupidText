using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 720 D2: an opened book asks for the pack of its own language too, for itself only; the shelf still follows the family's languages.
public sealed class OpenedBookAudioTests
{
    private static readonly string[] Family = ["fa", "sv"];

    private static ISet<string> Shelf(params string[] ids) => new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);

    private static OpenedBookAudio Opened(string id = "pigs", string language = "en")
    {
        var opened = new OpenedBookAudio();
        opened.Opened(id, language);
        return opened;
    }

    [Fact]
    public void A_family_without_the_books_language_asks_for_it_when_the_book_opens()
    {
        Assert.Equal(["fa", "sv", "en"], OpenedBookAudio.LanguagesOf(Family, "en-GB"));
        Assert.Equal(["fa", "sv"], OpenedBookAudio.LanguagesOf(Family, "sv-SE"));
        Assert.True(Opened().AsksFor("PIGS", "en-GB"));
        Assert.False(Opened().AsksFor("pigs", "sv"));
        Assert.False(Opened().AsksFor("wolf", "en"));
        Assert.True(Opened().AnyAsksFor("en"));
        Assert.False(Opened().AnyAsksFor("fr"));
        Assert.Equal("en", Opened().OwnLanguageOf("pigs"));
        Assert.Null(Opened().OwnLanguageOf("wolf"));
    }

    [Fact]
    public void Opening_one_book_does_not_fetch_its_language_for_the_whole_shelf()
    {
        ISet<string> shelf = Shelf("pigs", "wolf", "lion");

        Assert.Equal(["pigs"], Opened().ShelfFor("en", Family, shelf));
        Assert.Equal(shelf, Opened().ShelfFor("fa", Family, shelf));
        Assert.Equal(shelf, Opened().ShelfFor("en", ["en", "fa"], shelf));
        Assert.Empty(new OpenedBookAudio().ShelfFor("en", Family, shelf));
    }

    [Fact]
    public void Every_later_pass_runs_in_the_books_language_until_its_pack_is_in()
    {
        OpenedBookAudio opened = Opened();

        Assert.Equal(["fa", "sv", "en"], opened.RunLanguages(Family, (_, _) => true));
        Assert.Equal(Family, opened.RunLanguages(Family, (_, _) => false));
        Assert.Equal(["en", "fa"], opened.RunLanguages(["en", "fa"], (_, _) => true));
    }

    [Fact]
    public void A_save_of_the_story_languages_drops_only_what_left_the_family()
    {
        Assert.Equal(["en", "fr"], OpenedBookAudio.LeftFamily(Family, ["fa", "en", "fr", "en"]));
        Assert.Empty(OpenedBookAudio.LeftFamily(["en", "fa"], ["en", "fa"])); // a family language is never dropped
    }

    [Fact]
    public void A_live_run_an_opened_book_is_written_in_is_replaced_but_one_that_never_was_the_familys_is_left_alone()
    {
        OpenedBookAudio opened = Opened();

        Assert.Equal(ShelfDropAction.Restart, opened.ActionFor("en", live: true, liveOpenedOnly: false)); // the family just dropped it: a quiet run for the opened books must follow
        Assert.Equal(ShelfDropAction.Keep, opened.ActionFor("en", live: true, liveOpenedOnly: true)); // already that run: restarting it would throw a download in flight away
        Assert.Equal(ShelfDropAction.Stop, opened.ActionFor("en", live: false, liveOpenedOnly: false)); // nothing was fetching: the drop starts nothing
        Assert.Equal(ShelfDropAction.Stop, opened.ActionFor("fr", live: true, liveOpenedOnly: false)); // no opened book is written in it
    }

    [Fact]
    public void A_book_that_left_the_shelf_is_forgotten_and_asks_for_no_pack()
    {
        var opened = new OpenedBookAudio();
        opened.Opened("kept", "en");
        opened.Opened("gone", "fr");

        Assert.Equal(1, opened.Forget(id => id == "kept"));

        Assert.True(opened.AnyAsksFor("en"));
        Assert.False(opened.AnyAsksFor("fr"));
        Assert.Null(opened.OwnLanguageOf("gone"));
        Assert.Equal(["fa", "sv", "en"], opened.RunLanguages(Family, (_, _) => true));
    }
}
