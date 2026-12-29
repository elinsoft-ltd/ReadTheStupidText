using System.IO.Compression;
using System.Text;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 622 item 3: the text the store serves now against the pack it serves now, by position and hash; a report line never holds book text.</summary>
public sealed class LiveTextCompareTests
{
    private const string Fa = "fa";

    private static SentenceListing Listing(string[] texts, params SpokenBookLine[] spoken) =>
        new("book", Fa, texts.Select((text, index) => new SpokenSentence(index, index, text, text, null, true)).ToList(), spoken);

    private static ManifestEntry[] Pack(params string[] texts) => texts.Select((text, index) => new ManifestEntry(index, PremadeAudio.HashOf(text), text)).ToArray();

    private static Dictionary<string, ManifestSpoken> Title(string text) => new() { ["title"] = new ManifestSpoken("title", PremadeAudio.HashOf(text), null, null) };

    private static LiveTextResult Compare(ManifestEntry[] pack, SentenceListing live) => LiveTextCompare.Compare(pack, null, live, live);

    [Fact]
    public void A_pack_made_from_the_live_text_matches_in_every_piece()
    {
        LiveTextResult result = Compare(Pack("one", "two", "three"), Listing(["one", "two", "three"]));

        Assert.Equal((3, 3), (result.Compared, result.Matching));
        Assert.Empty(result.Mismatched);
        Assert.Empty(result.RepoDiffers);
    }

    [Fact]
    public void A_piece_whose_text_changed_is_named_by_position_and_both_hashes()
    {
        LiveTextResult result = Compare(Pack("one", "old two", "three"), Listing(["one", "two", "three"]));

        Assert.Equal(new TextMismatch("1", PremadeAudio.HashOf("two"), PremadeAudio.HashOf("old two")), Assert.Single(result.Mismatched));
        Assert.Equal((3, 2), (result.Compared, result.Matching));
    }

    [Fact]
    public void A_piece_only_one_side_has_is_a_mismatch()
    {
        Assert.Equal(new TextMismatch("1", PremadeAudio.HashOf("two"), null), Assert.Single(Compare(Pack("one"), Listing(["one", "two"])).Mismatched));
        Assert.Equal(new TextMismatch("1", null, PremadeAudio.HashOf("two")), Assert.Single(Compare(Pack("one", "two"), Listing(["one"])).Mismatched));
    }

    [Fact]
    public void The_title_and_ending_lines_are_compared_only_when_the_pack_has_them()
    {
        SentenceListing live = Listing(["one"], new SpokenBookLine("title", "New title"));

        Assert.Equal("title", Assert.Single(LiveTextCompare.Compare(Pack("one"), Title("Old title"), live, live).Mismatched).Piece);
        Assert.Equal(2, LiveTextCompare.Compare(Pack("one"), Title("New title"), live, live).Matching);
        Assert.Equal((1, 0), (Compare(Pack("one"), live).Compared, Compare(Pack("one"), live).Mismatched.Count)); // an older pack, with no spoken section
    }

    [Fact]
    public void A_repo_text_newer_than_the_stores_is_said_and_is_no_mismatch()
    {
        LiveTextResult result = LiveTextCompare.Compare(Pack("one", "two"), null, Listing(["one", "two"]), Listing(["one", "new two"]));

        Assert.Empty(result.Mismatched);
        Assert.Equal("1", Assert.Single(result.RepoDiffers));
        Assert.Contains("repo text differs from the live text at 1", LiveTextCompare.LineOf("book", Live(), result));
    }

    [Fact]
    public void A_line_names_versions_counts_and_hashes_and_no_book_text()
    {
        string line = LiveTextCompare.LineOf("book", Live(), Compare(Pack("one", "old secret words"), Listing(["one", "secret words"])));

        Assert.Contains("text v12, pack v3: compared 2, matching 1, mismatched 1; piece 1 text " + PremadeAudio.HashOf("secret words")[..12], line);
        Assert.DoesNotContain("secret", line);
    }

    [Fact]
    public void A_pack_that_cannot_be_compared_says_why_and_is_never_counted_as_matching()
    {
        LiveTextResult result = LiveTextCompare.ComparePack(Zip("other.txt", "x"), Listing(["one"]), Listing(["one"]));

        Assert.Contains(PremadeAudio.ManifestFile, result.NotCompared);
        Assert.Contains("not compared", LiveTextCompare.LineOf("book", Live(), result));
        Assert.Contains("0 book languages compared, 1 not compared; pieces compared 0, matching 0", LiveTextCompare.TotalsOf([result]));
    }

    [Fact]
    public void A_live_packs_own_manifest_is_read()
    {
        string manifest = $$"""{"version":3,"language":"fa","entries":[{"index":0,"hash":"{{PremadeAudio.HashOf("one")}}","clip":"a.m4a","text":"one"}]}""";

        LiveTextResult result = LiveTextCompare.ComparePack(Zip(PremadeAudio.ManifestFile, manifest), Listing(["one"]), Listing(["one"]));

        Assert.Null(result.NotCompared);
        Assert.Equal(1, result.Matching);
    }

    [Fact]
    public void A_book_whose_live_text_cannot_be_had_is_not_compared_in_any_language()
    {
        List<LiveTextResult> results = LiveAudioCheck.CompareTexts(Books.Folder("good-enough"), Live() with { TextUrl = "/dl/text" }, _ => throw new HttpRequestException("403"));

        Assert.Equal(AudioCoverage.OfferedLanguages.Count, results.Count);
        Assert.All(results, r => Assert.Contains("403", r.NotCompared));
    }

    private static LiveStory Live() => new("aa", 12, new Dictionary<string, string>(), null, new Dictionary<string, int> { [Fa] = 3 });

    private static ZipArchive Zip(string name, string content)
    {
        var stream = new MemoryStream();
        using (var writer = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using Stream entry = writer.CreateEntry(name).Open();
            entry.Write(Encoding.UTF8.GetBytes(content));
        }

        return new ZipArchive(stream, ZipArchiveMode.Read);
    }
}
