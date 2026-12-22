using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

public class PictureTextBookTests
{
    [Fact]
    public void SortNaturally_PutsTwoBeforeTen_AndIgnoresTheFolder()
    {
        IReadOnlyList<string> sorted = PictureTextBook.SortNaturally(["c/10.jpg", "a/1.jpg", "b/2.jpg", "d/Page3.JPG"]);

        Assert.Equal(["a/1.jpg", "b/2.jpg", "c/10.jpg", "d/Page3.JPG"], sorted);
    }

    [Fact]
    public void SortNaturally_ComparesDigitRunsAsNumbers_NotText()
    {
        IReadOnlyList<string> sorted = PictureTextBook.SortNaturally(["p10.jpg", "p9.jpg", "p01.jpg", "P2.jpg"]);

        Assert.Equal(["p01.jpg", "P2.jpg", "p9.jpg", "p10.jpg"], sorted);
    }

    [Fact]
    public void IsPictureText_NeedsAPictureAndTextAndNoLines()
    {
        var line = new PageLine("x", new NormalizedRect(0, 0, 1, 1));

        Assert.True(PictureTextBook.IsPictureText(new StoryPage("Text", "a.jpg")));
        Assert.False(PictureTextBook.IsPictureText(new StoryPage("Text")));
        Assert.False(PictureTextBook.IsPictureText(new StoryPage(string.Empty, "a.jpg")));
        Assert.False(PictureTextBook.IsPictureText(new StoryPage("Text", "a.jpg", [line])));
    }

    [Fact]
    public async Task APictureTextStory_RoundTripsThroughAPackage()
    {
        string root = Path.Combine(Path.GetTempPath(), "dino-picture-text-" + Guid.NewGuid().ToString("N"));
        try
        {
            var library = new FileStoryLibrary(root);
            Story story = Original() with
            {
                Pages = [new StoryPage("One.", "page-1.jpg"), new StoryPage("Two.", "page-2.jpg")],
            };
            await library.AddAsync(story);
            foreach (StoryPage page in story.Pages)
            {
                await File.WriteAllBytesAsync(library.TryResolveFile(story.Id, page.ImageFile)!, [1, 2, 3], TestContext.Current.CancellationToken);
            }

            using var package = new MemoryStream();
            await StoryPackageWriter.WriteAsync(story, library, package);
            package.Position = 0;
            Story imported = await StoryPackageReader.ImportAsync(package, library);

            Assert.All(imported.Pages, p => Assert.True(PictureTextBook.IsPictureText(p)));
            Assert.Equal(["One.", "Two."], imported.Pages.Select(p => p.Text));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void StarterBuilder_WithPictures_NamesOnePicturePerPage()
    {
        Story bare = StarterBuilder.Build("id", "Title", "One.\n---\nTwo.", 0);

        Story withPictures = StarterBuilder.WithPictures(bare, ["1.jpg", "2.jpg"]);

        Assert.Equal([StarterBuilder.PictureName(0), StarterBuilder.PictureName(1)], withPictures.Pages.Select(p => p.ImageFile));
    }

    [Fact]
    public void StarterBuilder_WithoutPictures_ChangesNothing()
    {
        Story bare = StarterBuilder.Build("id", "Title", "One.\n---\nTwo.", 0);

        Assert.Same(bare, StarterBuilder.WithPictures(bare, []));
    }

    [Fact]
    public void StarterBuilder_FailsWhenThePictureCountDiffersFromThePages()
    {
        Story bare = StarterBuilder.Build("id", "Title", "One.\n---\nTwo.\n---\nThree.", 0);

        Assert.Throws<InvalidOperationException>(() => StarterBuilder.WithPictures(bare, ["1.jpg", "2.jpg"]));
    }

    [Fact]
    public void IsPictureTextBook_StaysTrueWhenTheBookMixesPictureOnlyAndTextOnlyPages()
    {
        StoryPage[] pages = [new("One.", "a.jpg"), new(string.Empty, "b.jpg"), new("Three.")];

        Assert.True(PictureTextBook.IsPictureTextBook(pages));
    }

    [Fact]
    public void IsPictureTextBook_IsFalseForAScannedBookWithLineBoxes()
    {
        StoryPage[] pages = [new("One.", "a.jpg", [new PageLine("One.", new NormalizedRect(0, 0, 1, 0.1))]), new(string.Empty, "b.jpg")];

        Assert.False(PictureTextBook.IsPictureTextBook(pages));
    }

    [Fact]
    public void CoverFromTop_WideAreaFillsTheWidthAndCropsTheBottom()
    {
        var frame = PictureTextBook.CoverFromTop(400, 300, 1.0);

        Assert.Equal((0.0, 0.0, 400.0, 400.0), frame);
    }

    [Fact]
    public void CoverFromTop_TallAreaFillsTheHeightAndCentresSideways()
    {
        var frame = PictureTextBook.CoverFromTop(200, 400, 1.0);

        Assert.Equal((-100.0, 0.0, 400.0, 400.0), frame);
    }

    [Fact]
    public void CoverFromTop_UnknownShapeFillsTheArea()
    {
        Assert.Equal((0.0, 0.0, 300.0, 200.0), PictureTextBook.CoverFromTop(300, 200, 0));
    }

    // Slice 189: the card is at most 30% of the picture, the 8 below it counted, and holds whole lines only (mock Batch 37 frame 91: four 31.5 lines under a 10 top padding on the 490-tall picture).
    [Fact]
    public void UprightCardHeight_MockPhoneHoldsFourWholeLines()
    {
        TextLines lines = Uniform(12);

        double height = PictureTextBook.UprightCardHeight(490, 8, lines, 31.5, 10);

        Assert.Equal(10 + 4 * 31.5, height, 3);
        Assert.True(height + 8 <= 0.30 * 490);
    }

    [Fact]
    public void UprightCardHeight_TallerLinesHoldFewer()
    {
        TextLines lines = Uniform(12, 40);

        Assert.Equal(10 + 3 * 40, PictureTextBook.UprightCardHeight(490, 8, lines, 31.5, 10), 3);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(490)]
    [InlineData(900)]
    [InlineData(1400)]
    public void UprightCardHeight_NeverTallerThanThirtyPercentOfThePicture(double pictureHeight)
    {
        TextLines lines = Uniform(40);

        double height = PictureTextBook.UprightCardHeight(pictureHeight, 8, lines, 31.5, 10);

        Assert.True(height + 8 <= 0.30 * pictureHeight + 0.01);
        Assert.Equal(0, (height - 10) % 31.5, 3);
    }

    [Fact]
    public void UprightCardHeight_ShortTextIsAsTallAsItsLines()
    {
        TextLines lines = Uniform(2);

        Assert.Equal(10 + 2 * 31.5, PictureTextBook.UprightCardHeight(900, 8, lines, 31.5, 10), 3);
    }

    [Fact]
    public void UprightCardHeight_AtLeastOneLineEvenOnATinyPicture()
    {
        TextLines lines = Uniform(5);

        Assert.Equal(10 + 31.5, PictureTextBook.UprightCardHeight(60, 8, lines, 31.5, 10), 3);
    }

    [Fact]
    public void UprightCardHeight_UnmeasuredUsesTheEstimatedPitch()
    {
        Assert.Equal(10 + 4 * 31.5, PictureTextBook.UprightCardHeight(490, 8, null, 31.5, 10), 3);
    }

    [Fact]
    public void UprightCardHeight_FarsiLinesTallerThanLatinGiveThree()
    {
        TextLines lines = Uniform(10, 41);

        Assert.Equal(10 + 3 * 41, PictureTextBook.UprightCardHeight(490, 8, lines, 31.5, 10), 3);
    }

    // Lines as a platform lays them out: a 21 pt font at 1.5 gives 31.5 dp lines; a line with a fallback-font glyph (CJK, Farsi) is taller.
    private static TextLines Uniform(int count, double pitch = 31.5, int width = 20) =>
        new(Enumerable.Range(0, count).Select(i => i * pitch).ToList(), Enumerable.Range(1, count).Select(i => i * pitch).ToList(),
            Enumerable.Range(0, count).Select(i => i * width).ToList());

    private static TextLines Mixed() => new([0, 30, 70, 100, 130], [30, 70, 100, 130, 160], [0, 20, 40, 60, 80]);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(19, 0)]
    [InlineData(20, 1)]
    [InlineData(79, 3)]
    [InlineData(80, 4)]
    [InlineData(500, 4)]
    public void LineOf_FindsTheLineHoldingTheCharacter(int offset, int expected) =>
        Assert.Equal(expected, Uniform(5).LineOf(offset));

    [Fact]
    public void TextLines_ReportHeightPitchAndTallestRun()
    {
        TextLines lines = Mixed();
        Assert.Equal(160, lines.Height);
        Assert.Equal(32, lines.Pitch);
        Assert.Equal(40, lines.TallestRun(1));
        Assert.Equal(70, lines.TallestRun(2));
        Assert.Equal(160, lines.TallestRun(99));
    }

    [Theory]
    [InlineData(10, 31.5, 1)]    // less than a line still shows one
    [InlineData(41.5, 10, 1)]
    [InlineData(73.0, 10, 2)]
    [InlineData(104.5, 10, 3)]
    [InlineData(1000, 10, 8)]
    public void FitLines_CountsWholeLines(double viewport, double padding, int expected) =>
        Assert.Equal(expected, PictureTextBook.FitLines(Uniform(8), viewport, padding));

    [Fact]
    public void FitLines_UsesTheTallestRunSoEveryWindowFits()
    {
        // Two lines starting at line 2 are 60 dp tall, so 10 + 60 must fit before the card is called a two-line card.
        Assert.Equal(1, PictureTextBook.FitLines(Mixed(), 65, 10));
        Assert.Equal(2, PictureTextBook.FitLines(Mixed(), 80, 10));
    }

    [Theory]
    [InlineData(0, 5, 2, 0)]
    [InlineData(1, 5, 2, 1)]
    [InlineData(4, 5, 2, 3)]     // the last line: the card is filled, not left half empty
    [InlineData(4, 2, 2, 0)]     // two-line page: always the top
    [InlineData(3, 8, 0, 3)]     // unknown visible lines is treated as one
    [InlineData(-1, 8, 2, 0)]
    public void TopLineFor_PutsTheSentenceStartAtTop_AndFillsTheCard(int start, int total, int visible, int expected) =>
        Assert.Equal(expected, PictureTextBook.TopLineFor(start, total, visible));

    [Theory]
    [InlineData("Once upon a time. Then", 0, 0)]
    [InlineData("Once upon a time. Then", 18, 18)]
    [InlineData("Once.  \n  Then", 5, 10)]       // leading blanks and a line break are skipped
    [InlineData("Once.   ", 5, 5)]                // only blanks left: stay where it was
    [InlineData("", 3, 0)]
    public void FirstInk_SkipsBlanksToTheFirstWord(string text, int from, int expected) =>
        Assert.Equal(expected, PictureTextBook.FirstInk(text, from));

    [Fact]
    public void ScrollTargetFor_IsTheTopOfTheSentencesFirstLine_NotAnEstimate()
    {
        // Mixed lines: tops 0, 30, 70, 100, 130; starts 0, 20, 40, 60, 80. A 3-line card (10 + 100 fits 110, a run of 3 is 100 at most).
        string text = new('x', 100);
        Assert.Equal(70, PictureTextBook.ScrollTargetFor(Mixed(), text, 45, 110, 10), 6);
        Assert.Equal(0, PictureTextBook.ScrollTargetFor(Mixed(), text, 5, 110, 10), 6);
        Assert.Equal(70, PictureTextBook.ScrollTargetFor(Mixed(), text, 95, 110, 10), 6);   // last window: the card stays full
        Assert.Equal(0, PictureTextBook.ScrollTargetFor(new TextLines([], [], []), text, 45, 110, 10));
    }

    [Fact]
    public void ScrollTargetFor_AfterTheCardIsResized_UsesTheNewViewport()
    {
        // The card is snapped to whole lines after the first read, so the same sentence needs a new target for the new height.
        string text = new('x', 100);
        Assert.Equal(70, PictureTextBook.ScrollTargetFor(Mixed(), text, 95, 110, 10), 6);
        Assert.Equal(0, PictureTextBook.ScrollTargetFor(Mixed(), text, 95, 190, 10), 6);
    }

    [Fact]
    public void ScrollTargetFor_ASentenceThatStartsOnAWrappedWord_IsOnTheLineItReallyStartsOn()
    {
        // The sentence "begins" at offset 19 (a space at the end of line 0); its first word is at 20, on line 1.
        string text = new string('x', 19) + " " + new string('y', 80);
        Assert.Equal(31.5, PictureTextBook.ScrollTargetFor(Uniform(5), text, 19, 41.5, 10), 6);
    }

    private static Story Original() => new("0123456789abcdef0123456789abcdef", "Title", "en", DateTimeOffset.UnixEpoch, [], [], CoverStyle.Colour, 0, "supertonic:M1");
}
