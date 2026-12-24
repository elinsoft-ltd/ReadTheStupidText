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
}
