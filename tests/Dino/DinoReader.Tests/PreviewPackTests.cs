using System.IO.Compression;
using System.Text;
using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 648 E2: the free preview's cut (no text of page 3 or later, the cast of the first pages), its per-language proof, and its sound pack. Fixtures only: the books are not in git.</summary>
public sealed class PreviewPackTests : IDisposable
{
    private const string Title = "The Fixture Tale";
    private const string PageOne = "Anna woke early. She looked at the sky.\n\nAnna said:\n\"What a lovely day!\"";
    private const string PageTwo = "Ben ran in. He was out of breath.\n\nBen said:\n\"Come and see!\"";
    private const string PageThree = "Cara hid behind the tree. She was very quiet.\n\nCara said:\n\"Found you both!\"";
    private const string PageFour = "They laughed until the sun went down.";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "preview-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Story Whole()
    {
        Story story = StarterBuilder.Build("0123456789abcdef0123456789abcdef", Title, string.Join("\n---\n", PageOne, PageTwo, PageThree, PageFour), 1);
        var fa = new Dictionary<string, string> { [Title] = "داستان", ["Anna woke early."] = "آنا زود بیدار شد.", ["Cara hid behind the tree."] = "کارا پشت درخت قایم شد.", ["They laughed until the sun went down."] = "تا غروب خندیدند." };
        var speak = new Dictionary<string, string> { ["Cara hid behind the tree."] = "کارا پشت درخت", ["Anna woke early."] = "آنا زود" };
        return story with
        {
            BackCover = new BackCover("Back", false, "x", 2026, 12),
            Translations = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["fa"] = fa, [BundledTranslations.SpeakKey("fa")] = speak },
        };
    }

    [Fact]
    public void TheCutKeepsTheFirstTwoPagesAndDropsTheBackCover()
    {
        Story cut = PreviewPack.Cut(Whole());

        Assert.Equal([PageOne, PageTwo], cut.Pages.Select(p => p.Text));
        Assert.Null(cut.BackCover);
        Assert.Equal(Title, cut.Title);
    }

    [Fact]
    public void TheCastKeepsOnlyTheSpeakersOfThoseTwoPages()
    {
        Story whole = Whole();
        Story cut = PreviewPack.Cut(whole);

        Assert.Contains(whole.Cast, m => m.Name == "Cara");
        Assert.DoesNotContain(cut.Cast, m => m.Name == "Cara");
        Assert.Contains(cut.Cast, m => m.Name == "Anna");
        Assert.Contains(cut.Cast, m => m.Name == "Ben");
    }

    [Fact]
    public void NoTableKeepsAnEntryOfALaterPage_NotTheSpeakTableEither()
    {
        Story cut = PreviewPack.Cut(Whole());

        Assert.Equal(["Anna woke early.", Title], cut.Translations!["fa"].Keys.Order(StringComparer.Ordinal).OrderBy(k => k == Title ? 1 : 0));
        Assert.Equal(["Anna woke early."], cut.Translations![BundledTranslations.SpeakKey("fa")].Keys);
        Assert.Empty(PreviewPack.Leaks(Whole(), cut));
    }

    [Fact]
    public void ALaterPageTextLeftInAFileIsFound_AsAPositionNeverText()
    {
        Story whole = Whole();
        Story cut = PreviewPack.Cut(whole);
        Story leaky = cut with { Translations = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["fa"] = new Dictionary<string, string> { ["Cara hid behind the tree."] = "x" } } };

        IReadOnlyList<int> leaks = PreviewPack.Leaks(whole, leaky);

        Assert.Single(leaks);
    }

    // A later piece that a kept page says inside a longer sentence (as whole words) gives nothing away.
    private const string SaidInPageOne = "Anna saw that the sky was blue, and so she smiled.";
    private const string LaterEcho = "the sky was blue";

    private static Story EchoBook(string pageFour) =>
        StarterBuilder.Build("0123456789abcdef0123456789abcdef", Title, string.Join("\n---\n", SaidInPageOne, PageTwo, PageThree, pageFour), 1);

    private static int PieceOf(Story story, string text) => StoryPieces.Of(story).ToList().FindIndex(p => p.Segment.Text == text);

    [Fact]
    public void ALaterPieceWhoseWordsAKeptPageSaysIsNoLeak_AndThePreviewIsMade()
    {
        Story whole = EchoBook(LaterEcho);
        Assert.True(PieceOf(whole, LaterEcho) >= 0);

        (Story? cut, IReadOnlyList<string> problems) = PreviewPack.Prove("fixture", whole);

        Assert.True(cut is not null, string.Join("; ", problems));
        Assert.Empty(PreviewPack.Leaks(whole, cut));
    }

    [Fact]
    public void LaterTextLeftInACutPageIsFound_EvenWhenTheKeptPagesDoNotSayIt()
    {
        Story whole = Whole();
        Story cut = PreviewPack.Cut(whole);
        Story leaky = cut with { Pages = [cut.Pages[0], new StoryPage(cut.Pages[1].Text + "\n\nSoon Cara hid behind the tree. And so on.")] };

        Assert.Single(PreviewPack.Leaks(whole, leaky));
    }

    [Fact]
    public void LaterTextLeftInACastName_IsFound()
    {
        Story whole = Whole();
        Story cut = PreviewPack.Cut(whole);
        Story leaky = cut with { Cast = [.. cut.Cast, cut.Cast[0] with { Name = "Cara hid behind the tree." }] };

        Assert.Single(PreviewPack.Leaks(whole, leaky));
    }

    [Fact]
    public void ALaterPieceThatAKeptPageHoldsOnlyAsPartOfALongerWord_IsNotExcused()
    {
        Story whole = StarterBuilder.Build("0123456789abcdef0123456789abcdef", Title, string.Join("\n---\n", "Anna ranted loudly.", PageTwo, PageThree, "Anna ran"), 1);
        Story cut = PreviewPack.Cut(whole);
        Story leaky = cut with { Translations = new Dictionary<string, IReadOnlyDictionary<string, string>> { ["fa"] = new Dictionary<string, string> { ["Anna ran"] = "x" } } };

        Assert.True(PieceOf(whole, "Anna ran") >= 0);
        Assert.Single(PreviewPack.Leaks(whole, leaky));
    }

    [Fact]
    public void ABookOfTwoPagesHasNoPreview()
    {
        Story two = Whole() with { Pages = Whole().Pages.Take(2).ToList() };

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => PreviewPack.Cut(two));
        Assert.Contains("2 page", error.Message);
    }

    [Fact]
    public void TheProofPassesWhenTheCutSpeaksTheFirstPiecesOfTheWholeBook_InEveryLanguage()
    {
        Story whole = Whole();

        Assert.Empty(PreviewPack.CutProblems("fixture", whole, PreviewPack.Cut(whole), ["en", "fa", "de"]));
    }

    [Fact]
    public void TheProofFailsWithALanguageAndAPosition_WhenAPieceIsCutDifferently()
    {
        // A cut whose third piece reads differently from the whole book's (here: another word) must fail, naming the language and the position and never the text.
        Story whole = Whole();
        Story cut = PreviewPack.Cut(whole);
        Story other = cut with { Pages = [new StoryPage(cut.Pages[0].Text.Replace("looked", "gazed")), cut.Pages[1]] };

        IReadOnlyList<string> problems = PreviewPack.CutProblems("fixture", whole, other, ["en"]);

        Assert.Single(problems);
        Assert.StartsWith("[en] spoken piece 1 of the cut differs", problems[0]);
        Assert.DoesNotContain("gazed", problems[0]);

        // A cut that is only a shorter prefix of the same pieces is still a sound cut.
        Assert.Empty(PreviewPack.CutProblems("fixture", whole, cut with { Pages = [cut.Pages[0]] }, ["en"]));
    }

    // Page 2 ends on a long quote and page 3 opens with a "said:" line, which the splitter reads as the quote's attribution (the two live seagull books).
    private const string QuotePageTwo = "Ben ran in.\n\nBen said:\n\"Come and see! It is lovely! Everyone is here!\"";
    private const string SaidPageThree = "Cara said:\n\"Found you both!\"";

    private static Story SaidBook(int pages) =>
        StarterBuilder.Build("0123456789abcdef0123456789abcdef", Title, string.Join("\n---\n", new[] { PageOne, QuotePageTwo, SaidPageThree, PageFour }.Take(pages)), 1);

    [Fact]
    public void AnOrdinaryBookGetsTwoPages_AndABookWhosePageThreeOpensWithSaidGetsThree()
    {
        Assert.Equal(2, PreviewPack.Prove("fixture", Whole()).Cut!.Pages.Count);

        (Story? cut, IReadOnlyList<string> problems) = PreviewPack.Prove("fixture", SaidBook(4));

        Assert.True(cut is not null, string.Join("; ", problems.Where(p => p.StartsWith("3 pages", StringComparison.Ordinal)).Take(3)));
        Assert.Equal(3, cut.Pages.Count);
        Assert.Empty(problems);
        Assert.Empty(PreviewPack.CutProblems("fixture", SaidBook(4), cut, PreviewPack.Languages));
    }

    [Fact]
    public void ABookThatFailsAtTwoAndAtThreePages_HasNoPreviewAndANamedError()
    {
        (Story? cut, IReadOnlyList<string> problems) = PreviewPack.Prove("fixture", SaidBook(3));

        Assert.Null(cut);
        Assert.Contains(problems, p => p.StartsWith("2 pages: ", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("3 pages: ", StringComparison.Ordinal));
        Assert.DoesNotContain(problems, p => p.Contains("lovely"));
    }

    private static byte[] Manifest(IEnumerable<(int Index, string Text)> entries, bool withSpoken = true)
    {
        var rows = entries.Select(e => new Dictionary<string, object> { ["index"] = e.Index, ["sentence"] = e.Index, ["hash"] = PremadeAudio.HashOf(e.Text), ["clip"] = $"c{e.Index}.m4a", ["text"] = e.Text });
        var root = new Dictionary<string, object> { ["version"] = 3, ["book"] = "fixture", ["language"] = "en", ["entries"] = rows.ToList() };
        if (withSpoken)
        {
            root["spoken"] = new Dictionary<string, object>
            {
                ["title"] = new Dictionary<string, object> { ["hash"] = PremadeAudio.HashOf(Title), ["clip"] = "title.m4a" },
                ["ending"] = new Dictionary<string, object> { ["hash"] = "e", ["clip"] = "ending.m4a" },
                ["nowStory"] = new Dictionary<string, object> { ["hash"] = "n", ["clip"] = "now.m4a" },
            };
        }

        return JsonSerializer.SerializeToUtf8Bytes(root);
    }

    [Fact]
    public void TheCutManifestKeepsTheTitleAndTheEntriesOfTheFirstPieces_WithTheirIndexAndHash()
    {
        Story whole = Whole();
        SentenceListing all = SentenceDump.Build("fixture", whole, "en");
        SentenceListing first = SentenceDump.Build("fixture", PreviewPack.Cut(whole), "en");
        byte[] manifest = Manifest(all.Sentences.Select(s => (s.Index, s.Text)));

        (byte[] cutBytes, IReadOnlyList<string> clips, IReadOnlyList<int> mismatches) = PreviewPack.CutManifest(manifest, first.Sentences);

        using JsonDocument doc = JsonDocument.Parse(cutBytes);
        JsonElement entries = doc.RootElement.GetProperty("entries");
        Assert.Equal(first.Sentences.Count, entries.GetArrayLength());
        Assert.Equal(Enumerable.Range(0, first.Sentences.Count), entries.EnumerateArray().Select(e => e.GetProperty("index").GetInt32()));
        Assert.Equal(first.Sentences.Select(s => PremadeAudio.HashOf(s.Text)), entries.EnumerateArray().Select(e => e.GetProperty("hash").GetString()));
        Assert.Equal(["title"], doc.RootElement.GetProperty("spoken").EnumerateObject().Select(p => p.Name));
        Assert.Contains("title.m4a", clips);
        Assert.DoesNotContain("ending.m4a", clips);
        Assert.DoesNotContain("now.m4a", clips);
        Assert.Equal(first.Sentences.Count + 1, clips.Count);
        Assert.Empty(mismatches);
        Assert.DoesNotContain(PageThree.Split('\n')[0].Split('.')[0], Encoding.UTF8.GetString(cutBytes));
    }

    [Fact]
    public void AnEntryWhoseHashIsNotTheCutPiecesIsNamedByPosition()
    {
        Story whole = Whole();
        SentenceListing first = SentenceDump.Build("fixture", PreviewPack.Cut(whole), "en");
        byte[] manifest = Manifest(first.Sentences.Select(s => (s.Index, s.Index == 1 ? "something else" : s.Text)));

        (_, _, IReadOnlyList<int> mismatches) = PreviewPack.CutManifest(manifest, first.Sentences);

        Assert.Equal([1], mismatches);
    }

    [Fact]
    public void ThePreviewZipIsDeterministic_ManifestFirst_AndCarriesTheFullPacksSchemaFields()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(Path.Combine(_folder, "b.m4a"), [2]);
        File.WriteAllBytes(Path.Combine(_folder, "a.m4a"), [1]);
        byte[] manifest = Encoding.UTF8.GetBytes("{\"version\":3,\"entries\":[]}");
        string one = Path.Combine(_folder, "one.zip");
        string two = Path.Combine(_folder, "two.zip");
        var schema = new BookSchema(2, [1]);

        PreviewPack.WriteAudioZip(one, _folder, manifest, ["a.m4a", "b.m4a"], schema);
        PreviewPack.WriteAudioZip(two, _folder, manifest, ["a.m4a", "b.m4a"], schema);

        Assert.Equal(File.ReadAllBytes(one), File.ReadAllBytes(two));
        using ZipArchive zip = ZipFile.OpenRead(one);
        Assert.Equal(["manifest.json", "a.m4a", "b.m4a"], zip.Entries.Select(e => e.FullName));
        using var reader = new StreamReader(zip.GetEntry("manifest.json")!.Open());
        string text = reader.ReadToEnd();
        Assert.StartsWith("{\"Schema-version\":2,\"Compatibility-Schema-Versions\":[1],", text);
    }

    [Fact]
    public void FileNamesCarryTheStoryAndThePackVersion_AndPacksParse()
    {
        Assert.Equal("preview-v3.dino", PreviewPack.PackageFileName(3));
        Assert.Equal("preview-audio-fa-v2.zip", PreviewPack.AudioFileName("fa", 2));
        Assert.Equal(new Dictionary<string, int> { ["fa"] = 2, ["de"] = 1 }, PreviewPack.ParsePacks("fa:2,de:1"));
        Assert.Empty(PreviewPack.ParsePacks("-"));
        Assert.Empty(PreviewPack.ParsePacks(null));
    }

    [Fact]
    public void APictureBooksCutHoldsOnlyTheKeptPagesLinesAndBoxes()
    {
        // Good Enough style (lines.json): the page text is its lines joined, each line has a box.
        StoryPage Page(string image, params string[] lines) =>
            new(string.Join("\n", lines), image, lines.Select((l, i) => new PageLine(l, new NormalizedRect(0.1, 0.1 + i * 0.1, 0.5, 0.08))).ToList());
        Story whole = Whole() with
        {
            Pages = [Page("a.jpg", "Anna woke early."), Page("b.jpg", "Ben ran home."), Page("c.jpg", "Cara hid behind the tree.", "Dino waved."), Page("d.jpg", "They laughed until the sun went down.")],
        };

        Story cut = PreviewPack.Cut(whole);

        Assert.Equal(["Anna woke early.", "Ben ran home."], cut.Pages.SelectMany(p => p.Lines!).Select(l => l.Text));
        Assert.All(cut.Pages, p => Assert.NotEmpty(p.Lines!));
        Assert.Empty(PreviewPack.Leaks(whole, cut));
        Assert.DoesNotContain(cut.Pages, p => p.Text.Contains("Cara") || p.Text.Contains("Dino"));
        Assert.Throws<InvalidOperationException>(() => PreviewPack.ParsePacks("xx:1"));
        Assert.Throws<InvalidOperationException>(() => PreviewPack.ParsePacks("fa:0"));
    }

    // Slice 808 B: a picture that is a Git LFS pointer, or not a JPEG or PNG, stops the package; the message names the file only.
    private const string PointerText = "version https://git-lfs.github.com/spec/v1\noid sha256:0000000000000000000000000000000000000000000000000000000000000000\nsize 123456\n";

    private (Story Cut, FileStoryLibrary Library) PicturedCut(byte[] pageOne, byte[] pageTwo, byte[]? cover)
    {
        var library = new FileStoryLibrary(Path.Combine(_folder, "lib"));
        // Built by hand, so this test needs no book files (content/dino is not in every checkout).
        var cut = new Story("0123456789abcdef0123456789abcdef", Title, "en", DateTimeOffset.UnixEpoch, [new StoryPage(PageOne, "page-1.jpg"), new StoryPage(PageTwo, "page-2.jpg")], [], CoverStyle.Colour, 0, "narrator");
        Directory.CreateDirectory(library.FolderOf(cut.Id));
        File.WriteAllBytes(library.TryResolveFile(cut.Id, "page-1.jpg")!, pageOne);
        File.WriteAllBytes(library.TryResolveFile(cut.Id, "page-2.jpg")!, pageTwo);
        if (cover is not null)
        {
            File.WriteAllBytes(library.TryResolveFile(cut.Id, "cover.jpg")!, cover);
            cut = cut with { CoverStyle = CoverStyle.Picture, CoverFile = "cover.jpg" };
        }

        return (cut, library);
    }

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void RealJpegAndPngPicturesAreAccepted()
    {
        (Story cut, FileStoryLibrary library) = PicturedCut(Jpeg, Png, Jpeg);

        Assert.Empty(PreviewPack.BadPictures(cut, library));
    }

    [Fact]
    public async Task AStubPictureFailsThePackage_NamingTheFileOnly()
    {
        (Story cut, FileStoryLibrary library) = PicturedCut(Jpeg, Encoding.ASCII.GetBytes(PointerText), Encoding.ASCII.GetBytes(PointerText));
        string package = Path.Combine(_folder, "out.dino");

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => PreviewPack.WritePackageAsync(cut, library, package, 1));

        Assert.Contains("cover.jpg, page-2.jpg", error.Message);
        Assert.DoesNotContain("page-1.jpg", error.Message);
        Assert.DoesNotContain("Anna", error.Message);
        Assert.False(File.Exists(package), "no package is written");
    }

    [Fact]
    public void AMissingPictureAndATextThatIsNotAPictureAreBad()
    {
        (Story cut, FileStoryLibrary library) = PicturedCut(Jpeg, Encoding.ASCII.GetBytes("<html>nope</html>"), null);
        File.Delete(library.TryResolveFile(cut.Id, "page-1.jpg")!);

        Assert.Equal(["page-1.jpg", "page-2.jpg"], PreviewPack.BadPictures(cut, library));
    }
}
