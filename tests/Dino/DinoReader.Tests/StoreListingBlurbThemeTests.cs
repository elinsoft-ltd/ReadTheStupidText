using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 648 A1 and A3: a store book's blurbs and themes (validation, meta.json, the app's reading of the list) and its three small first-page pictures. All on made-up books, never the real ones.</summary>
[Collection(StoreOutputFolderCollection.Name)] // StoreBuilder.OutputFolder is process-wide
public sealed class StoreListingBlurbThemeTests : IDisposable
{
    private const string Id = "0123456789abcdef0123456789abcdef";
    private const string BookId = "7d0e5a4e000040008000000000000c01";

    private readonly string _root = Directory.CreateTempSubdirectory("store-listing").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    private static string Entry(string extra) =>
        $$"""{"stories":[{"id":"{{Id}}","title":"Bear","language":"en","schemaVersion":1,"version":1,"downloadUrl":"/api/stories/x/download?v=1"{{extra}}}]}""";

    private BookFolder Book(BookKind kind = BookKind.Store, Dictionary<string, string>? blurbs = null, string[]? themes = null) =>
        new("made-up", _root, new BookInfo(kind, BookId, "Made Up", 1, 3, 6, "Me", "Mine", 0, "2026-12-01", 0, null, null, null, null, null, Blurbs: blurbs, Themes: themes));

    [Theory]
    [InlineData("bedtime", StoreTheme.Bedtime)]
    [InlineData("Animals", StoreTheme.Animals)]
    [InlineData("FUNNY", StoreTheme.Funny)]
    [InlineData("fairy-tales", StoreTheme.FairyTales)]
    [InlineData("Fairy tales", StoreTheme.FairyTales)]
    [InlineData("FairyTales", StoreTheme.FairyTales)]
    public void A_theme_is_read_from_its_wire_id_or_a_hand_written_spelling(string text, StoreTheme expected)
    {
        Assert.Equal(expected, StoreThemes.TryParse(text));
        Assert.Equal(expected, StoreThemes.TryParse(StoreThemes.WireId(expected)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("scary")]
    [InlineData("fairy")]
    public void Anything_that_is_no_theme_reads_as_none(string? text) => Assert.Null(StoreThemes.TryParse(text));

    [Fact]
    public void A_listing_with_blurbs_and_themes_is_read_with_the_app_language_and_an_english_fallback()
    {
        StoreItem item = Assert.Single(StoreCatalog.Parse(Entry(""","blurbs":{"en":"A small dino.","fa":"x"},"themes":["fairy-tales","Funny"]""")));

        Assert.Equal([StoreTheme.FairyTales, StoreTheme.Funny], item.ThemeList);
        Assert.Equal("x", item.BlurbIn("fa"));
        Assert.Equal("A small dino.", item.BlurbIn("en"));
        Assert.Equal("A small dino.", item.BlurbIn("de"));
    }

    [Fact]
    public void An_older_list_without_them_reads_as_none()
    {
        StoreItem item = Assert.Single(StoreCatalog.Parse(Entry("")));

        Assert.Empty(item.ThemeList);
        Assert.Null(item.BlurbIn("en"));
    }

    [Fact]
    public void Unknown_wrong_typed_and_extra_themes_and_bad_blurbs_are_dropped_without_losing_the_book()
    {
        StoreItem unknown = Assert.Single(StoreCatalog.Parse(Entry(""","themes":["bedtime","scary","bedtime","funny","animals"],"blurbs":{"en":""}""")));
        Assert.Equal([StoreTheme.Bedtime, StoreTheme.Funny], unknown.ThemeList);
        Assert.Null(unknown.BlurbIn("en"));

        StoreItem wrong = Assert.Single(StoreCatalog.Parse(Entry(""","themes":"bedtime","blurbs":["x"]""")));
        Assert.Empty(wrong.ThemeList);
        Assert.Null(wrong.BlurbIn("en"));
    }

    [Fact]
    public void The_small_page_pictures_are_worked_out_from_the_book_id()
    {
        Assert.Equal([$"/api/stories/{Id}/inside-1", $"/api/stories/{Id}/inside-2", $"/api/stories/{Id}/inside-3"], StoreCatalog.InsideUrlsOf(Id));
        Assert.Empty(StoreCatalog.InsideUrlsOf("not-an-id"));
        Assert.Equal(StoreCatalog.InsideUrlsOf(Id), Assert.Single(StoreCatalog.Parse(Entry(""))).InsideUrls);
    }

    [Fact]
    public void A_store_book_needs_an_english_blurb_and_one_or_two_known_themes()
    {
        Assert.Empty(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = "A small dino." }, themes: ["Fairy tales", "funny"])));
        Assert.Contains("English blurb", Assert.Single(StoreValidation.ListingProblems(Book(themes: ["funny"]))));
        Assert.Contains("English blurb", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: new() { ["fa"] = "x" }, themes: ["funny"]))));
        Assert.Contains("English blurb", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = "  " }, themes: ["funny"]))));
    }

    [Fact]
    public void A_blurb_the_worker_would_drop_is_refused_here()
    {
        Assert.Empty(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = new string('a', StoreCatalog.MaxBlurbLength), ["pt-br"] = "x" }, themes: ["funny"])));
        Assert.Contains("301 characters", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = new string('a', 301) }, themes: ["funny"]))));
        Assert.Contains("'EN_US'", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = "ok", ["EN_US"] = "x" }, themes: ["funny"]))));
    }

    [Fact]
    public void A_blank_translated_blurb_is_refused_because_the_worker_drops_it()
    {
        Assert.Contains("blurbs.fa is blank", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = "x", ["fa"] = "   " }, themes: ["funny"]))));
    }

    [Fact]
    public void More_than_the_limit_of_blurb_languages_are_refused_because_the_worker_stops_there()
    {
        var forty = Enumerable.Range(0, StoreCatalog.MaxTitleLanguages).ToDictionary(i => i == 0 ? "en" : $"{(char)('a' + i / 26)}{(char)('a' + i % 26)}", _ => "x");
        Assert.Empty(StoreValidation.ListingProblems(Book(blurbs: forty, themes: ["funny"])));

        forty["zz"] = "x";
        Assert.Contains($"at most {StoreCatalog.MaxTitleLanguages} languages", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: forty, themes: ["funny"]))));
    }

    [Fact]
    public void Twenty_two_blurb_languages_are_all_kept_and_none_is_refused()
    {
        Assert.True(StoreCatalog.MaxTitleLanguages >= 22);
        var twentyTwo = Enumerable.Range(0, 22).ToDictionary(i => i == 0 ? "en" : $"{(char)('a' + i / 26)}{(char)('a' + i % 26)}", _ => "x");
        Assert.Empty(StoreValidation.ListingProblems(Book(blurbs: twentyTwo, themes: ["funny"])));
    }

    [Fact]
    public void A_key_the_worker_lower_cases_and_trims_is_not_refused_and_counts_as_english()
    {
        Assert.Empty(StoreValidation.ListingProblems(Book(blurbs: new() { [" EN "] = "x", ["PT-BR"] = "y" }, themes: ["funny"])));
        Assert.Contains("language key 'e!'", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: new() { ["en"] = "x", ["e!"] = "y" }, themes: ["funny"]))));
    }

    [Theory]
    [InlineData("animals2")]
    [InlineData("fun-ny!!")]
    [InlineData("funny1")]
    [InlineData("fairy tales.")]
    public void A_theme_with_digits_or_punctuation_is_unknown(string text) => Assert.Null(StoreThemes.TryParse(text));

    [Theory]
    [InlineData("Fairy tales", StoreTheme.FairyTales)]
    [InlineData("fairy-tales", StoreTheme.FairyTales)]
    [InlineData("FairyTales", StoreTheme.FairyTales)]
    [InlineData(" Bedtime ", StoreTheme.Bedtime)]
    public void A_theme_name_or_wire_id_is_read(string text, StoreTheme expected) => Assert.Equal(expected, StoreThemes.TryParse(text));

    [Fact]
    public void The_same_theme_written_twice_is_refused()
    {
        var blurbs = new Dictionary<string, string> { ["en"] = "A small dino." };

        Assert.Contains("same theme twice", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: blurbs, themes: ["fairy-tales", "Fairy tales"]))));
    }

    [Fact]
    public void A_book_with_no_theme_too_many_themes_or_an_unknown_theme_is_refused()
    {
        var blurbs = new Dictionary<string, string> { ["en"] = "A small dino." };

        Assert.Contains("themes", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: blurbs))));
        Assert.Contains("themes", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: blurbs, themes: []))));
        Assert.Contains("at most 2", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: blurbs, themes: ["funny", "animals", "bedtime"]))));
        Assert.Contains("unknown theme 'scary'", Assert.Single(StoreValidation.ListingProblems(Book(blurbs: blurbs, themes: ["funny", "scary"]))));
    }

    [Fact]
    public void The_meta_json_carries_the_blurbs_and_the_themes_as_wire_ids_and_leaves_them_out_when_there_are_none()
    {
        var with = new StoreStorySpec(BookId, "Made Up", "", "One.\n\nTwo.", 0, "Mine", 3, 6, "Me", [], 1, "2026-12-01", Blurbs: new Dictionary<string, string> { ["fa"] = "y", ["en"] = "x" }, Themes: ["Fairy tales"]);
        Story story = StarterBuilder.Build(with.Id, with.Title, with.Text, with.ColourIndex);

        using JsonDocument meta = JsonDocument.Parse(StoreBuilder.MetaJson(with, story));
        Assert.Equal(["en", "fa"], meta.RootElement.GetProperty("blurbs").EnumerateObject().Select(p => p.Name));
        Assert.Equal(["fairy-tales"], meta.RootElement.GetProperty("themes").EnumerateArray().Select(e => e.GetString()));

        using JsonDocument none = JsonDocument.Parse(StoreBuilder.MetaJson(with with { Blurbs = null, Themes = null }, story));
        Assert.False(none.RootElement.TryGetProperty("blurbs", out _));
        Assert.False(none.RootElement.TryGetProperty("themes", out _));
    }

    private string[] MakeInside(int count, bool wrongSize = false)
    {
        Directory.CreateDirectory(Path.Combine(_root, InsidePictures.FolderName));
        byte[] good = StoreCover.Render("Page", CoverPalette.ColourAt(0));
        byte[] odd = JpegWriter.Encode([new byte[16 * 16], new byte[16 * 16], new byte[16 * 16]], 16, 16);
        return [.. Enumerable.Range(1, count).Select(n =>
        {
            string path = Path.Combine(_root, InsidePictures.FolderName, InsidePictures.SourceName(n));
            File.WriteAllBytes(path, wrongSize && n == 2 ? odd : good);
            return path;
        })];
    }

    [Fact]
    public void A_book_with_no_inside_files_has_no_problem_and_publishes_none()
    {
        Assert.Empty(InsidePictures.Problems(Book()));
        Assert.Empty(InsidePictures.Find(Book()));
    }

    [Fact]
    public void A_partial_or_wrongly_sized_inside_set_is_a_problem_and_a_complete_one_is_found()
    {
        MakeInside(2);
        Assert.Contains("2 of the 3", Assert.Single(InsidePictures.Problems(Book())));
        Assert.Empty(InsidePictures.Find(Book()));

        MakeInside(3, wrongSize: true);
        Assert.Contains("inside/2.jpg is 16x16, not 288x384", Assert.Single(InsidePictures.Problems(Book())));

        MakeInside(3);
        Assert.Empty(InsidePictures.Problems(Book()));
        Assert.Equal(3, InsidePictures.Find(Book()).Count);
    }

    [Fact]
    public async Task The_builder_writes_three_inside_files_of_the_cover_thumbnails_size_beside_the_cover()
    {
        string[] sources = MakeInside(3);
        var spec = new StoreStorySpec(BookId, "Made Up", "", "One.\n\nTwo.", 0, "Mine", 3, 6, "Me", [], 1, "2026-12-01");
        Story story = StarterBuilder.Build(spec.Id, spec.Title, spec.Text, spec.ColourIndex);
        string? previous = StoreBuilder.OutputFolder;
        StoreBuilder.OutputFolder = Path.Combine(_root, "out");
        try
        {
            var library = new FileStoryLibrary(Path.Combine(_root, "library"));
            await library.AddAsync(story);
            await StoreBuilder.WritePackageAsync(story, spec, library, string.Empty, insidePictures: sources);

            string folder = Path.Combine(StoreBuilder.OutputFolder, BookId);
            (int, int)? cover = JpegSize.Of(Path.Combine(folder, StoreBuilder.CoverFile)) is { } c ? (c.Width, c.Height) : null;
            for (int n = 1; n <= StoreCatalog.InsidePictureCount; n++)
            {
                string file = Path.Combine(folder, InsidePictures.PublishedName(n));
                Assert.True(File.Exists(file), file);
                Assert.Equal(cover, JpegSize.Of(file) is { } s ? (s.Width, s.Height) : null);
            }

            Assert.False(File.Exists(Path.Combine(folder, "inside-4.jpg")));
        }
        finally
        {
            StoreBuilder.OutputFolder = previous;
        }
    }

    [Fact]
    public void A_starter_needs_a_listing_and_an_inside_set_like_a_store_book_and_carries_them_into_its_spec()
    {
        Assert.Contains("English blurb", StoreValidation.ListingProblems(Book(BookKind.Starter)).First());
        Assert.Contains(StoreValidation.TextProblems(Book(BookKind.Starter)), p => p.Contains("English blurb"));
        MakeInside(2);
        Assert.Contains("2 of the 3", Assert.Single(InsidePictures.Problems(Book(BookKind.Starter))));

        foreach (BookFolder starter in Books.Starters)
        {
            Assert.Empty(StoreValidation.ListingProblems(starter));
            Assert.Empty(InsidePictures.Problems(starter));
            Assert.Equal(StoreCatalog.InsidePictureCount, InsidePictures.Find(starter).Count);
            StoreStorySpec spec = StoreBuilder.StarterEntries[starter.FileName].ToSpec(StarterBuilder.Build(starter.Info.Id, starter.Info.Title, starter.Text ?? "One.", starter.Info.Colour), starter.Info.Version);
            Assert.False(string.IsNullOrWhiteSpace(spec.Blurbs?["en"]));
            Assert.NotEmpty(spec.Themes!);
        }
    }

    [Fact]
    public async Task A_reused_output_folder_loses_inside_pictures_the_new_build_does_not_have()
    {
        string[] sources = MakeInside(3);
        var spec = new StoreStorySpec(BookId, "Made Up", "", "One.\n\nTwo.", 0, "Mine", 3, 6, "Me", [], 1, "2026-12-01");
        Story story = StarterBuilder.Build(spec.Id, spec.Title, spec.Text, spec.ColourIndex);
        string? previous = StoreBuilder.OutputFolder;
        StoreBuilder.OutputFolder = Path.Combine(_root, "out");
        try
        {
            var library = new FileStoryLibrary(Path.Combine(_root, "library"));
            await library.AddAsync(story);
            await StoreBuilder.WritePackageAsync(story, spec, library, string.Empty, insidePictures: sources);
            await StoreBuilder.WritePackageAsync(story, spec, library, string.Empty);

            Assert.Empty(Directory.GetFiles(Path.Combine(StoreBuilder.OutputFolder, BookId), "inside-*"));
        }
        finally
        {
            StoreBuilder.OutputFolder = previous;
        }
    }

    [Fact]
    public async Task A_book_with_no_inside_set_is_published_without_inside_files()
    {
        var spec = new StoreStorySpec(BookId, "Made Up", "", "One.\n\nTwo.", 0, "Mine", 3, 6, "Me", [], 1, "2026-12-01");
        Story story = StarterBuilder.Build(spec.Id, spec.Title, spec.Text, spec.ColourIndex);
        string? previous = StoreBuilder.OutputFolder;
        StoreBuilder.OutputFolder = Path.Combine(_root, "out");
        try
        {
            var library = new FileStoryLibrary(Path.Combine(_root, "library"));
            await library.AddAsync(story);
            await StoreBuilder.WritePackageAsync(story, spec, library, string.Empty);

            Assert.Empty(Directory.GetFiles(Path.Combine(StoreBuilder.OutputFolder, BookId), "inside-*"));
        }
        finally
        {
            StoreBuilder.OutputFolder = previous;
        }
    }
}
