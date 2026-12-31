using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 part E: the paperback row's choice (language, English with "in English", none) and the links the app accepts.
public class PaperbackLinkTests
{
    private const string Id = "0123456789abcdef0123456789abcdef";
    private const string English = "https://www.amazon.co.uk/dp/B0TEST0001";
    private const string German = "https://www.amazon.de/dp/B0TEST0002";

    private static readonly Dictionary<string, string> Both = new() { ["en"] = English, ["de"] = German };

    [Fact]
    public void Choose_TakesTheLinkOfTheChosenLanguage()
    {
        PaperbackLink.Choice? choice = PaperbackLink.Choose(Both, "de");
        Assert.Equal(new PaperbackLink.Choice(German, "de", InEnglish: false), choice);
    }

    [Fact]
    public void Choose_FallsBackToEnglishAndSaysSo()
    {
        PaperbackLink.Choice? choice = PaperbackLink.Choose(Both, "fa");
        Assert.Equal(new PaperbackLink.Choice(English, "en", InEnglish: true), choice);
    }

    [Fact]
    public void Choose_EnglishChosenIsNotInEnglish()
    {
        Assert.False(PaperbackLink.Choose(Both, "en")!.InEnglish);
    }

    [Fact]
    public void Choose_GivesNothingWithoutALinkOrWithoutEnglishToFallBackTo()
    {
        Assert.Null(PaperbackLink.Choose(null, "en"));
        Assert.Null(PaperbackLink.Choose(new Dictionary<string, string>(), "en"));
        Assert.Null(PaperbackLink.Choose(new Dictionary<string, string> { ["de"] = German }, "fa"));
    }

    [Fact]
    public void Choose_AnUnacceptableLinkIsNone_SoTheEnglishOneShows()
    {
        var links = new Dictionary<string, string> { ["en"] = English, ["fa"] = "http://amazon.de/dp/B0TEST0003" };
        Assert.Equal(new PaperbackLink.Choice(English, "en", InEnglish: true), PaperbackLink.Choose(links, "fa"));
    }

    [Theory]
    [InlineData("https://amazon.com/dp/B0TEST0001", true)]
    [InlineData("https://www.amazon.de/dp/B0TEST0001", true)]
    [InlineData("http://amazon.com/dp/B0TEST0001", false)]
    [InlineData("https://amazon.com.evil.io/dp/B0TEST0001", false)]
    [InlineData("https://evilamazon.com/dp/B0TEST0001", false)]
    [InlineData("https://user:pw@amazon.com/dp/B0TEST0001", false)]
    [InlineData("https://amazon.com:8443/dp/B0TEST0001", false)]
    [InlineData("intent://amazon.com/dp/B0TEST0001#Intent;scheme=https;end", false)]
    [InlineData("not a link", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsAcceptable_OnlyHttpsAmazon(string? link, bool expected)
    {
        Assert.Equal(expected, PaperbackLink.IsAcceptable(link));
    }

    [Fact]
    public void Parse_ReadsTheLinksAndDropsABadOneAlone()
    {
        string json = """{"stories":[{"id":"0123456789abcdef0123456789abcdef","title":"Bear","language":"en","schemaVersion":1,"version":1,"downloadUrl":"/d","paperbacks":{"en":"https://www.amazon.co.uk/dp/B0TEST0001","fa":"http://x.example/dp/1","xx":"https://www.amazon.de/dp/B0TEST0002"}}]}""";
        StoreItem item = Assert.Single(StoreCatalog.Parse(json));
        Assert.Equal(new Dictionary<string, string> { ["en"] = English }, item.Paperbacks);
        Assert.Equal(English, item.PaperbackFor("fa")!.Url);
    }

    [Theory]
    [InlineData("")]
    [InlineData(",\"paperbacks\":5")]
    [InlineData(",\"paperbacks\":[\"a\"]")]
    [InlineData(",\"paperbacks\":{\"en\":7}")]
    public void Parse_NoFieldOrAWrongTypedOneKeepsTheBookWithNoRow(string field)
    {
        string json = "{\"stories\":[{\"id\":\"" + Id + "\",\"title\":\"Bear\",\"language\":\"en\",\"schemaVersion\":1,\"version\":1,\"downloadUrl\":\"/d\"" + field + "}]}";
        StoreItem item = Assert.Single(StoreCatalog.Parse(json));
        Assert.Null(item.PaperbackFor("en"));
    }

    [Fact]
    public void Shown_CountsOncePerPageOpeningAndLinkLanguage()
    {
        var counter = new PaperbackShownCounter();
        PaperbackLink.Choice? english = PaperbackLink.Choose(Both, "en");

        Assert.Null(counter.Take(1, null)); // no link, no row
        Assert.Equal("en", counter.Take(1, english));
        Assert.Null(counter.Take(1, english)); // a redraw
        Assert.Null(counter.Take(1, PaperbackLink.Choose(Both, "fa"))); // another story language, the same English link
        Assert.Equal("de", counter.Take(1, PaperbackLink.Choose(Both, "de"))); // the story language changed the link
        Assert.Null(counter.Take(1, english)); // and back: this opening counted it already
        Assert.Equal("en", counter.Take(2, english)); // the page opened again
    }

    [Theory]
    [InlineData(UsageEventName.PaperbackShown)]
    [InlineData(UsageEventName.PaperbackOpened)]
    public void TheWorkerTakesBothCountsAboutAStoreBook_WithTheLinksLanguage(string name)
    {
        Assert.Matches($@"\n  {name}: \{{ sources: \[SHELF_SOURCE\], detail: detailIn\(READING_LANGUAGES\)", WorkerEventsSource.Read(RepoRoot()));
    }

    [Fact]
    public void ThePageFiresBothCounts_TheOpenOnlyWhenTheLinkOpened()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.BookPage.cs"));

        Assert.Matches(@"_paperbackCounter\.Take\(_bookVisit, choice\) is \{ \} language\)\s*\{\s*_usage\.RecordShelfBook\(UsageEventName\.PaperbackShown, item\.Id, item\.Language, language\);", page);
        Assert.Matches(@"if \(await Launcher\.Default\.OpenAsync\(new Uri\(choice\.Url\)\)\)\s*\{\s*_usage\.RecordShelfBook\(UsageEventName\.PaperbackOpened, item\.Id, item\.Language, choice\.Language\);", page);
    }

    // Mock Paper.dc.html: a 24 open book, the two lines, an 18 box-and-arrow, both stroked 2.2.
    [Fact]
    public void TheRowsIconsAreTheMocks()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.BookPage.cs"));
        string icons = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "IconView.cs"));

        Assert.Matches(@"new IconView \{ Kind = IconKind\.Paperback, Color = BookPriceInk, Size = 24, StrokeWidth = PaperbackIconStroke,", page);
        Assert.Matches(@"new IconView \{ Kind = IconKind\.OpensOutside, Color = Color\.FromArgb\(""#5a5470""\), Size = 18, StrokeWidth = PaperbackIconStroke,", page);
        Assert.Matches(@"PaperbackIconStroke = 2\.2;", page);
        Assert.Matches(@"grid\.Add\(book, 0\);\s*grid\.Add\(words, 1\);\s*grid\.Add\(outside, 2\);", page);
        Assert.Contains("[IconKind.Paperback] = \"M5 4h10a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3z M5 17a3 3 0 0 1 3-3h10\"", icons);
        Assert.Contains("[IconKind.OpensOutside] = \"M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5\"", icons);
        Assert.Matches(@"ExactGridKinds = \[[^\]]*IconKind\.Paperback, IconKind\.OpensOutside", icons);
    }

    // Larger system text or a long translation makes the two lines taller than the mock's 60: the row may grow, never clip.
    [Fact]
    public void TheRowHasAMinimumHeightNeverAFixedOne()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.BookPage.cs"));

        Assert.Matches(@"MinimumHeightRequest = PaperbackRowMinHeight,", page);
        Assert.DoesNotMatch(@"(?<!Minimum)HeightRequest = PaperbackRow", page);
    }

    private static string RepoRoot()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "worker", "paperbacks.ts")))
        {
            root = Path.GetFullPath(Path.Combine(root, ".."));
        }

        return root;
    }

    [Fact]
    public void TheShopsAmazonListEqualsTheWorkers()
    {
        string worker = File.ReadAllText(Path.Combine(RepoRoot(), "worker", "paperbacks.ts"));
        Match list = Regex.Match(worker, @"AMAZON_TOP_LEVELS = \[(.*?)\]");
        string[] theirs = Regex.Matches(list.Groups[1].Value, "\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(theirs, PaperbackLink.AmazonTopLevels);
    }
}
