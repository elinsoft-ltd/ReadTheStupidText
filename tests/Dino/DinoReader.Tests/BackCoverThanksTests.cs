using System.Globalization;
using System.Xml.Linq;
using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Domain.Reading;

namespace DinoReader.Tests;

/// <summary>Slice 494: a back cover can thank someone in a sentence the book's writer wrote per language; English when the language has none; absent changes nothing.</summary>
public class BackCoverThanksTests
{
    private const string StringsFolder = "src/Dino/DinoReader.App/Resources/Strings";
    private const string Book = "gol-baghali-cat";
    private const string SearchWords = "Ye Gorbe Bud";
    private const string FarsiSearchWords = "یه گربه بود";

    private static readonly BackCoverText Text = new(Lookup);

    private static readonly Dictionary<string, string> Thanks = new() { ["en"] = "Thanks, Sam.", ["fa"] = "سپاس، سام.", ["de"] = "Danke, Sam." };

    private static string Lookup(string key, CultureInfo culture)
    {
        string file = culture.Name.Length == 0 ? "AppResources.resx" : $"AppResources.{culture.Name}.resx";
        return ValueOf(file, key) ?? ValueOf("AppResources.resx", key) ?? key;
    }

    private static string? ValueOf(string file, string key)
    {
        string path = Path.Combine(Books.RepoRoot(), StringsFolder, file);
        return !File.Exists(path) ? null : XDocument.Load(path).Descendants("data").FirstOrDefault(d => (string?)d.Attribute("name") == key)?.Element("value")?.Value;
    }

    private static BackCover Cover(Dictionary<string, string>? thanks) => new("Aesop", true, BackCover.Maker, 2026, 11, ThanksByLanguage: thanks);

    [Fact]
    public void The_thanks_line_is_shown_last_before_the_date_in_en_fa_and_one_more_language()
    {
        BackCover cover = Cover(Thanks);

        Assert.Equal([BackCoverLineKind.OriginalStoryBy, BackCoverLineKind.RetoldBy, BackCoverLineKind.Illustration, BackCoverLineKind.Thanks, BackCoverLineKind.Date], cover.Lines().Select(l => l.Kind));
        foreach ((string language, string sentence) in Thanks)
        {
            IReadOnlyList<string> lines = Text.LinesIn(cover, language);
            Assert.Equal(5, lines.Count);
            Assert.Equal(sentence, lines[^2]);
        }
    }

    [Fact]
    public void A_book_without_thanks_shows_the_lines_it_always_did()
    {
        BackCover cover = Cover(null);

        Assert.Equal([BackCoverLineKind.OriginalStoryBy, BackCoverLineKind.RetoldBy, BackCoverLineKind.Illustration, BackCoverLineKind.Date], cover.Lines().Select(l => l.Kind));
        Assert.Equal(4, Text.LinesIn(cover, "fa").Count);
        Assert.DoesNotContain("\n\n\n", BackCoverEnglish.PageText(cover));
        Assert.Null(BackCover.TryCreate("Aesop", true, null, "2026-11", null, null, []) !.ThanksByLanguage);
    }

    [Fact]
    public void A_language_with_no_sentence_reads_english_never_an_empty_line()
    {
        IReadOnlyList<string> lines = Text.LinesIn(Cover(Thanks), "ja");

        Assert.Equal(5, lines.Count);
        Assert.Equal("Thanks, Sam.", lines[^2]);
        Assert.All(lines, line => Assert.NotEqual(string.Empty, line));
    }

    [Fact]
    public void A_book_with_no_english_and_no_sentence_for_the_language_shows_no_empty_line()
    {
        IReadOnlyList<string> lines = Text.LinesIn(Cover(new() { ["fa"] = "سپاس" }), "de");

        Assert.Equal(4, lines.Count);
        Assert.DoesNotContain(string.Empty, lines);
    }

    [Fact]
    public void The_english_credits_page_an_older_app_reads_ends_with_the_sentence_before_the_date()
    {
        string page = BackCoverEnglish.PageText(Cover(Thanks));

        Assert.EndsWith("Thanks, Sam.\n\nNovember 2026", page);
    }

    [Fact]
    public void Equality_and_the_hash_code_include_the_thanks()
    {
        BackCover with = Cover(new() { ["en"] = "A" });

        Assert.Equal(with, Cover(new() { ["en"] = "A" }));
        Assert.NotEqual(with, Cover(new() { ["en"] = "B" }));
        Assert.NotEqual(with, Cover(null));
        Assert.NotEqual(with.GetHashCode(), Cover(null).GetHashCode());
    }

    [Fact]
    public void The_thanks_travels_in_story_json_and_a_book_without_it_writes_no_key()
    {
        Story Make(BackCover cover) => new("a02c0731b7ac475a896e9184f3575e7b", "T", "en", DateTimeOffset.UnixEpoch, [new StoryPage("One."), new StoryPage("Two.")], [], CoverStyle.Colour, 0, string.Empty, BackCover: cover);

        Story back = StoryJson.Deserialize(StoryJson.Serialize(Make(Cover(Thanks))));

        Assert.Equal(Cover(Thanks), back.BackCover);
        Assert.DoesNotContain("thanksByLanguage", StoryJson.Serialize(Make(Cover(null))));
    }

    [Fact]
    public void The_hash_changes_with_the_thanks_only_when_the_book_has_one()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dino-thankshash-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            BookInfo info = Books.Folder("lion-and-mouse").Info;
            string plain = BookHash.Of(new BookFolder("t", folder, info));

            Assert.Equal(plain, BookHash.Of(new BookFolder("t", folder, info with { ThanksByLanguage = null })));
            Assert.NotEqual(plain, BookHash.Of(new BookFolder("t", folder, info with { ThanksByLanguage = new() { ["en"] = "A" } })));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void An_empty_thanks_map_hashes_like_no_thanks()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dino-thankshash-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            BookInfo info = Books.Folder("lion-and-mouse").Info;

            Assert.Equal(BookHash.Of(new BookFolder("t", folder, info)), BookHash.Of(new BookFolder("t", folder, info with { ThanksByLanguage = new() })));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Every_starter_keeps_the_hash_it_was_stamped_with()
    {
        Assert.All(Books.Starters, book => Assert.Equal(book.Info.ContentHash, BookHash.Of(book)));
    }

    [Fact]
    public void Check_refuses_a_thanks_with_an_unknown_language_a_blank_sentence_or_no_english()
    {
        BookInfo info = Books.Folder("lion-and-mouse").Info;

        Assert.Null(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = null }));
        Assert.Null(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = new() }));
        Assert.Null(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = Thanks }));
        Assert.NotNull(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = new() { ["en"] = "A", ["fa-IR"] = "B" } }));
        Assert.NotNull(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = new() { ["en"] = "A", ["de"] = " " } }));
        Assert.NotNull(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = new() { ["fa"] = "B" } }));
        Assert.NotNull(Books.ThanksByLanguageProblem(info with { ThanksByLanguage = new() { ["en"] = "", ["fa"] = "B" } }));
    }

    [Fact]
    public void A_thanks_of_only_blank_sentences_adds_no_line()
    {
        BackCover cover = Cover(new() { ["en"] = " ", ["fa"] = "" });

        Assert.DoesNotContain(BackCoverLineKind.Thanks, cover.Lines().Select(l => l.Kind));
        Assert.Equal(Cover(null).Lines().Count, cover.Lines().Count);
    }

    [Fact]
    public void Golbaghali_thanks_in_every_supported_language_and_keeps_the_search_words()
    {
        BookInfo info = Books.Folder(Book).Info;

        Assert.NotNull(info.ThanksByLanguage);
        Assert.Equal(UiLanguage.Supported.Count, info.ThanksByLanguage!.Count);
        foreach ((string language, string sentence) in info.ThanksByLanguage)
        {
            Assert.Contains(language == "fa" ? FarsiSearchWords : SearchWords, sentence);
        }

        Assert.Equal(info.ThanksByLanguage["en"], Text.LinesIn(info.BackCover!, "en")[^2]);
        Assert.Equal(info.ThanksByLanguage["fa"], Text.LinesIn(info.BackCover!, "fa")[^2]);
        Assert.Equal(info.ThanksByLanguage["ja"], Text.LinesIn(info.BackCover!, "ja")[^2]);
    }
}
