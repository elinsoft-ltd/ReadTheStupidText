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

    // Slice 740: the sideways and stacked cards take the rest of the page and show whole lines only.
    [Theory]
    [InlineData(300, 9)]
    [InlineData(333, 10)]
    [InlineData(1000, 12)]
    public void WholeLinesHeight_IsPaddingPlusWholeLinesThatFit(double available, int expectedLines)
    {
        TextLines lines = Uniform(12);

        double height = PictureTextBook.WholeLinesHeight(available, lines, 31.5, 14);

        Assert.Equal(14 + Math.Min(expectedLines, 12) * 31.5, height, 3);
        Assert.True(height <= available + 0.01);
    }

    // Finding 7: the card's padding stays on the Border, so the scrolling area has no padding of its own and is a whole number of lines; a text that fits is not taller than itself.
    [Fact]
    public void WholeLinesHeight_WithoutPaddingIsWholeLinesOnly()
    {
        Assert.Equal(9 * 31.5, PictureTextBook.WholeLinesHeight(300, Uniform(12), 31.5, 0), 3);
    }

    [Fact]
    public void WholeLinesHeight_ShortTextIsAsTallAsItsLines()
    {
        Assert.Equal(3 * 31.5, PictureTextBook.WholeLinesHeight(300, Uniform(3), 31.5, 0), 3);
    }

    [Fact]
    public void WholeLinesHeight_AtLeastOneLine()
    {
        Assert.Equal(14 + 31.5, PictureTextBook.WholeLinesHeight(20, Uniform(5), 31.5, 14), 3);
    }

    [Fact]
    public void WholeLinesHeight_UnmeasuredUsesTheEstimatedPitch()
    {
        Assert.Equal(14 + 9 * 31.5, PictureTextBook.WholeLinesHeight(300, null, 31.5, 14), 3);
    }

    [Fact]
    public void WholeLinesHeight_TallLinesHoldFewer()
    {
        Assert.Equal(14 + 6 * 41, PictureTextBook.WholeLinesHeight(300, Uniform(12, 41), 31.5, 14), 3);
    }

    // Lines as a platform lays them out: a 21 pt font at 1.5 gives 31.5 dp lines; a line with a fallback-font glyph (CJK, Farsi) is taller.
    // Slice 802: the japanese page 6 of The Three Little Pigs on an iPad held sideways. The TextKit copy (490.68 in total, uneven lines) is shorter than the label UIKit draws (508 = 7 x 72.51).
    private static TextLines JapaneseCopy() =>
        Lines([70, 84.68, 60, 72.5, 70, 66.5, 67], 1);

    private static TextLines Lines(double[] heights, int width)
    {
        var tops = new List<double>();
        var bottoms = new List<double>();
        double y = 0;
        foreach (double h in heights)
        {
            tops.Add(y);
            y += h;
            bottoms.Add(y);
        }

        return new TextLines(tops, bottoms, Enumerable.Range(0, heights.Length).Select(i => i * width).ToList());
    }

    [Fact]
    public void WithDrawnHeight_JapanesePage6_SpreadsTheDrawnHeightOverEqualLines()
    {
        TextLines copy = JapaneseCopy();
        Assert.Equal(490.68, copy.Height, 2);

        TextLines fixedLines = copy.WithDrawnHeight(508);

        Assert.Equal(7, fixedLines.Count);
        Assert.Equal(508, fixedLines.Height, 3);
        Assert.Equal(508.0 / 7, fixedLines.Bottom(0) - fixedLines.Top(0), 3);
        Assert.Equal(508.0 / 7, fixedLines.Bottom(5) - fixedLines.Top(5), 3);
        Assert.Equal(copy.Top(0), fixedLines.Top(0));
        Assert.Equal(copy.LineOf(60), fixedLines.LineOf(60));
    }

    [Fact]
    public void WithDrawnHeight_KeepsTheTopAndTheStarts()
    {
        TextLines copy = new([12, 40, 70], [40, 70, 95], [0, 9, 30]);

        TextLines fixedLines = copy.WithDrawnHeight(100);

        Assert.Equal(12, fixedLines.Top(0), 3);
        Assert.Equal(112, fixedLines.Bottom(2), 3);
        Assert.Equal(0, fixedLines.LineOf(8));
        Assert.Equal(1, fixedLines.LineOf(9));
        Assert.Equal(2, fixedLines.LineOf(500));
    }

    [Theory]
    [InlineData(490.68)] // the copy's own total: the errors of the lines cancel
    [InlineData(491.6)] // a total within 1
    public void WithDrawnHeight_UnevenLinesWithAnAgreeingTotal_ComeBackEqual(double drawn)
    {
        TextLines copy = JapaneseCopy();

        TextLines result = copy.WithDrawnHeight(drawn);

        for (int line = 0; line < copy.Count; line++)
        {
            Assert.Equal(line * drawn / 7, result.Top(line), 6);
            Assert.Equal((line + 1) * drawn / 7, result.Bottom(line), 6);
        }
    }

    [Theory]
    [InlineData(507.5)] // the copy's own height, 7 x 72.5
    [InlineData(508.4)] // every line's bottom within 1
    public void WithDrawnHeight_EvenlyTallAgreeingLines_ReturnsTheLinesUnchanged(double drawn) =>
        AssertUnchanged(Uniform(7, 72.5), drawn);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void WithDrawnHeight_UnusableHeight_ReturnsTheLinesUnchanged(double drawn) =>
        AssertUnchanged(JapaneseCopy(), drawn);

    private static void AssertUnchanged(TextLines copy, double drawn)
    {
        TextLines result = copy.WithDrawnHeight(drawn);

        for (int line = 0; line < copy.Count; line++)
        {
            Assert.Equal(copy.Top(line), result.Top(line), 6);
            Assert.Equal(copy.Bottom(line), result.Bottom(line), 6);
        }
    }

    [Fact]
    public void WholeLinesHeightInPaddedCard_JapanesePage6_CorrectedLines_ShowTheWholeDrawnLabel()
    {
        double wrong = PictureTextBook.WholeLinesHeightInPaddedCard(700, 0, JapaneseCopy(), 72.5);
        double right = PictureTextBook.WholeLinesHeightInPaddedCard(700, 0, JapaneseCopy().WithDrawnHeight(508), 72.5);

        Assert.True(wrong < 508, $"the copy limits the scroll to {wrong}, inside the last line");
        Assert.True(right >= 508 - 0.001, $"the corrected lines give {right}");
    }

    [Fact]
    public void CutLine_JapanesePage6_JudgedOnTheDrawnLabel_FindsTheCutTheCopyMisses()
    {
        TextLines copy = JapaneseCopy();
        double viewport = PictureTextBook.WholeLinesHeightInPaddedCard(700, 0, copy, 72.5); // 490.68, the log's viewport

        Assert.Null(PictureTextBook.CutLine(copy, viewport)); // the log said cut=none
        Assert.NotNull(PictureTextBook.CutLine(copy.WithDrawnHeight(508), viewport)); // the drawn label has the edge inside its 7th line
    }

    // Slice 802, the Android tablet, Hindi page 16: the line heights a run logged. The line spacing leaves its blank under every line except the last, so an inner line less the last line is that blank, and every boundary moves up into it.
    private static TextLines HindiPage16() =>
        Lines([77.5, 62.5, 62.5, 62.5, 62.5, 62.5, 62.5, 62.5, 62.5, 45.5], 1);

    private static void AssertHeights(double[] expected, TextLines lines) =>
        Assert.Equal(expected, Enumerable.Range(0, lines.Count).Select(line => Math.Round(lines.Bottom(line) - lines.Top(line), 6)));

    [Fact]
    public void WithRoomAbove_Hindi_MovesEveryBoundaryUp2Dp_AndKeepsTheTotal()
    {
        TextLines hindi = HindiPage16();

        TextLines moved = hindi.WithRoomAbove(2);

        AssertHeights([75.5, 62.5, 62.5, 62.5, 62.5, 62.5, 62.5, 62.5, 62.5, 47.5], moved);
        Assert.Equal(hindi.Top(0), moved.Top(0), 6);
        Assert.Equal(623, moved.Height, 6);
        Assert.Equal(hindi.LineOf(5), moved.LineOf(5));
    }

    [Fact]
    public void WithRoomAbove_Hindi_TheWholeLineCardEnds2DpAboveTheReportedBoundary_WithNoCut()
    {
        TextLines hindi = HindiPage16();
        TextLines moved = hindi.WithRoomAbove(2);

        double before = PictureTextBook.WholeLinesHeightInPaddedCard(428, 28, hindi, hindi.Pitch);
        double after = PictureTextBook.WholeLinesHeightInPaddedCard(428, 28, moved, moved.Pitch);

        Assert.Equal(390, before, 6); // six whole lines
        Assert.Equal(388, after, 6);
        Assert.Null(PictureTextBook.CutLine(moved, after));
    }

    [Fact]
    public void WithRoomAbove_JapanesePage6OnTheTablet_MovesEveryBoundaryUp2Dp()
    {
        TextLines moved = Lines([79.5, 77.5, 77.5, 77.5, 77.5, 77.5, 57], 1).WithRoomAbove(2);

        AssertHeights([77.5, 77.5, 77.5, 77.5, 77.5, 77.5, 59], moved);
        Assert.Equal(524, moved.Height, 6);
    }

    [Theory]
    [InlineData(new double[] { 60, 60, 60 })] // no line spacing: the inner lines are no taller than the last one
    [InlineData(new double[] { 60, 60, 70 })] // a taller last line
    [InlineData(new double[] { 60 })]
    public void WithRoomAbove_NoBlankUnderTheLines_ReturnsTheLinesUnchanged(double[] heights) =>
        AssertHeights(heights, Lines(heights, 1).WithRoomAbove(2));

    [Fact]
    public void WithRoomAbove_NeverMoreThanHalfTheBlankTheSpacingAdds() =>
        AssertHeights([41.5, 43, 41.5], Lines([43, 43, 40], 1).WithRoomAbove(2)); // a 3 dp blank: 1.5

    // Slice 802, the iOS drawn-label check: a card is judged only once it is laid out at its cap (height, cap, content).
    [Theory]
    [InlineData(136, 111.51, 375.33)] // the iOS run, page 6: the new cap not applied yet
    [InlineData(297, 319.04, 425.67)] // page 1 sideways: still the first estimate under the cap its lines give
    [InlineData(810, 797.61, 942.63)] // the iPad run, page 5 sideways: laid out at the estimate (18 x 45), the cap already 11 measured lines
    [InlineData(112.6, 111.5, 500)]
    public void CardIsAtItsCap_HeightNotThatOfTheCap_False(double height, double cap, double content) =>
        Assert.False(PictureTextBook.CardIsAtItsCap(height, cap, content));

    [Theory]
    [InlineData(111.53, 111.53, 527.67)] // settled, more text than the cap
    [InlineData(80, 111.53, 80)] // settled, less text than the cap
    [InlineData(356, double.PositiveInfinity, 425.67)] // no cap on this view
    [InlineData(112.4, 111.5, 500)] // within 1 dp
    public void CardIsAtItsCap_SettledOrUncapped_True(double height, double cap, double content) =>
        Assert.True(PictureTextBook.CardIsAtItsCap(height, cap, content));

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
        Assert.Equal(32, PictureTextBook.ScrollTargetFor(Uniform(5), text, 19, 41.5, 10), 6); // line 1 starts at 31.5: rests on the whole dp under it (Slice 750 E1)
    }

    [Theory]
    [InlineData(0, 110, 10, 100)]
    [InlineData(70, 110, 10, 170)]
    [InlineData(31.5, 126, 0, 157.5)]
    public void VisibleBottom_IsTheViewportBottomInTextCoordinates(double scrollY, double viewport, double padding, double expected) =>
        Assert.Equal(expected, PictureTextBook.VisibleBottom(scrollY, viewport, padding), 6);

    // Mixed lines: 0-30, 30-70, 70-100, 100-130, 130-160.
    [Theory]
    [InlineData(50, 1)]
    [InlineData(115, 3)]
    [InlineData(31.5, 1)]
    [InlineData(158.5, 4)]
    [InlineData(100, null)]     // between two lines
    [InlineData(101, null)]     // within 1 dp under a line's top
    [InlineData(99, null)]      // within 1 dp over a line's bottom
    [InlineData(0, null)]
    [InlineData(-20, null)]
    [InlineData(200, null)]     // past the text
    public void CutLine_IsTheLineTheEdgeRunsThrough(double edge, int? expected) =>
        Assert.Equal(expected, PictureTextBook.CutLine(Mixed(), edge));

    [Fact]
    public void CutLine_NoLinesNoCut() => Assert.Null(PictureTextBook.CutLine(new TextLines([], [], []), 50));

    [Fact]
    public void CutLine_ACardOfWholeLinesCutsNothing_AndAHalfLineTallerOneCutsTheNext()
    {
        TextLines lines = Uniform(12);
        double height = PictureTextBook.UprightCardHeight(552, 8, lines, 31.5, 10);

        Assert.Null(PictureTextBook.CutLine(lines, PictureTextBook.VisibleBottom(lines.Top(3), height, 10)));
        int visible = PictureTextBook.FitLines(lines, height, 10);
        Assert.Equal(3 + visible, PictureTextBook.CutLine(lines, PictureTextBook.VisibleBottom(lines.Top(3), height + 15, 10)));
    }

    // Slice 706, the S21's numbers: the font size gives a 31.5 dp pitch, the lines are drawn about 50 dp apart. A card sized before its lines are read (UprightCardHeight with no lines) holds k estimated lines and
    // cuts the real line below, for every page height; one sized with the real pitch cuts none. The page heights are the picture's height (page less its 6 dp top).
    [Theory]
    [InlineData(150, 1, 0)]
    [InlineData(280, 2, 1)]
    [InlineData(400, 3, 1)]
    [InlineData(504.33, 4, 2)]     // the S21 with no pill (page 510.33)
    [InlineData(456.33, 3, 1)]     // the S21 with the pill shown (page 462.33)
    [InlineData(600, 5, 3)]
    [InlineData(700, 6, 3)]
    public void ACardSizedFromTheFontSize_CutsALineOfTheTallerRealText(double pictureHeight, int estimatedLines, int cutLine)
    {
        TextLines real = Uniform(12, 50);
        double unread = PictureTextBook.UprightCardHeight(pictureHeight, 8, null, 31.5, 10);

        Assert.Equal(10 + estimatedLines * 31.5, unread, 3);
        Assert.Equal(cutLine, PictureTextBook.CutLine(real, PictureTextBook.VisibleBottom(0, unread, 10)));
        Assert.Null(PictureTextBook.CutLine(real, PictureTextBook.VisibleBottom(0, PictureTextBook.UprightCardHeight(pictureHeight, 8, null, 50, 10), 10)));
        Assert.Null(PictureTextBook.CutLine(real, PictureTextBook.VisibleBottom(0, PictureTextBook.UprightCardHeight(pictureHeight, 8, real, 31.5, 10), 10)));
    }

    // The card is as tall as its tallest run of lines, so a window of shorter lines leaves room for part of the next one: a page with one tall line (another script, a fallback font) cuts at other scroll positions.
    [Fact]
    public void ACardAsTallAsItsTallestRun_CutsTheNextLineWhereTheWindowIsShorter()
    {
        TextLines lines = new([0, 70, 120, 170, 220, 270], [70, 120, 170, 220, 270, 320], [0, 20, 40, 60, 80, 100]);
        double height = PictureTextBook.UprightCardHeight(504.33, 8, lines, 50, 10);
        double target = PictureTextBook.ScrollTargetFor(lines, new string('x', 120), 45, height, 10);

        Assert.Equal(130, height, 6);
        Assert.Null(PictureTextBook.CutLine(lines, PictureTextBook.VisibleBottom(0, height, 10)));
        Assert.Equal(120, target, 6);
        // Here no top of a line is free of a cut and shows the sentence's line (Slice 750 E2): the target stays at the line's top and the settle decides after a hand.
        Assert.Equal(4, PictureTextBook.CutLine(lines, PictureTextBook.VisibleBottom(target, height, 10)));
    }

    // Slice 750 E2: one taller line (line 4, 100 dp) among 50 dp lines. A 200 dp card holds a run of three, so at the sentence's own line the window of shorter lines leaves room for a piece of the next one.
    [Fact]
    public void ScrollTargetFor_APageWithOneTallerLine_MovesToAWindowThatCutsNothing()
    {
        TextLines lines = new([0, 50, 100, 150, 200, 300, 350], [50, 100, 150, 200, 300, 350, 400], [0, 10, 20, 30, 40, 50, 60]);
        double target = PictureTextBook.ScrollTargetFor(lines, new string('x', 70), 12, 200, 0);

        Assert.Equal(0, target, 6); // line 1 starts at 50: the window at 50 would end at 250, through the tall line; the one at 0 ends at 200, between lines, and shows line 1 whole
        Assert.False(PictureTextBook.CutsLetters(lines, PictureTextBook.VisibleBottom(target, 200, 0)));
        Assert.True(lines.Bottom(1) <= PictureTextBook.VisibleBottom(target, 200, 0));
    }

    [Fact]
    public void ScrollTargetFor_UnevenLines_AlwaysRestsOnTheTopOfARealLine()
    {
        TextLines lines = new([0, 52.3, 103.3, 154.3, 205.3], [52.3, 103.3, 154.3, 205.3, 243], [0, 20, 40, 60, 80]);
        foreach (int line in Enumerable.Range(0, 5))
        {
            double target = PictureTextBook.ScrollTargetFor(lines, new string('x', 100), line * 20, 113.67, 10);

            Assert.Contains(target, Enumerable.Range(0, 5).Select(i => PictureTextBook.RestingTop(lines, i))); // the top of a real line, a whole dp: nothing of the line above shows
        }
    }

    [Theory]
    [InlineData(31.5, 32)]
    [InlineData(52.3, 53)]
    [InlineData(30, 30)]             // already whole: unchanged
    [InlineData(100.004, 100)]       // a rounding mistake of 100 stays 100
    public void RestingTop_IsTheTopRoundedUpToAWholeDp(double top, double expected) =>
        Assert.Equal(expected, PictureTextBook.RestingTop(new TextLines([top], [top + 30], [0]), 0), 6);

    [Fact]
    public void UprightCardHeight_IsTheSideCardsRule_OnAnyPicture()
    {
        TextLines lines = PhonePage();
        foreach (double picture in new[] { 300.0, 504.33, 600, 900 })
        {
            double cap = Math.Max(0, PictureTextBook.PanelHeightShare * picture - 8);

            Assert.Equal(PictureTextBook.WholeLinesHeight(cap, lines, 50, 10), PictureTextBook.UprightCardHeight(picture, 8, lines, 50, 10), 6);
            Assert.Equal(PictureTextBook.WholeLinesHeight(cap, null, 31.5, 10), PictureTextBook.UprightCardHeight(picture, 8, null, 31.5, 10), 6);
        }
    }

    // Slice 750 E1: where the padding goes decides the sum the scroll uses. The upright card puts it on the label's margin (so the scroll's padding is its top); the sideways and stacked cards leave it on the Border (so it is 0).
    // The app calls these two for the sum (PictureTextPages.PanelContent and FitFreeCard), so the sums are the Core's and testable. A card whose padding is the Border's counts none above its first line and loses it from the
    // height; one whose padding is the label's margin counts its top. With the free card's rule used for the upright card (or the reverse) the heights below differ, so a change of the wiring shows here.
    [Fact]
    public void PaddingOnTheBorder_IsTakenOffTheCardAndNothingIsCountedAboveTheFirstLine()
    {
        TextLines lines = PhonePage();
        const double padding = 20; // 10 above and 10 below

        double scroll = PictureTextBook.WholeLinesHeightInPaddedCard(150, padding, lines, 50);

        Assert.Equal(PictureTextBook.WholeLinesHeight(130, lines, 50, 0), scroll, 6);
        Assert.NotEqual(PictureTextBook.WholeLinesHeight(150, lines, 50, 10), scroll); // not the label-margin sum
        Assert.True(scroll + padding <= 150 + 1e-6, "the padding and the scroll fit the card");
    }

    [Fact]
    public void PaddingOnTheLabel_IsCountedAboveTheFirstLine()
    {
        Assert.Equal(10, PictureTextBook.ScrollPadWhenOnLabel(10));
        TextLines lines = PhonePage();
        Assert.Equal(PictureTextBook.UprightCardHeight(504.33, 8, lines, 50, PictureTextBook.ScrollPadWhenOnLabel(10)), PictureTextBook.UprightCardHeight(504.33, 8, lines, 50, 10), 6);
    }

    [Fact]
    public void TopFade_IsSolidOverTheWholeTopPadding_ThenEndsSoftly()
    {
        (double height, float solidShare) = PictureTextBook.TopFadeShape(10, 4);
        Assert.Equal(14, height);
        Assert.Equal(10, height * solidShare, 4);
    }

    // The S21 page the bug was seen on: 17 lines, the first taller and the last shorter than the rest, a card of 113.67 dp with 10 dp around the text.
    private const double PhoneViewport = 113.67;
    private const double PhoneLast = 761.33;

    private static TextLines PhonePage()
    {
        double[] heights = [52.3, .. Enumerable.Repeat(51.0, 15), 37.7];
        double[] tops = [.. heights.Select((_, line) => heights.Take(line).Sum())];
        return new TextLines(tops, [.. tops.Zip(heights, (top, height) => top + height)], [.. heights.Select((_, line) => line * 20)]);
    }

    [Theory]
    [InlineData(63.67, 53)]          // the drag that left only the tops of the next line's letters showing: the top of line 1 (52.3), rounded up
    [InlineData(90, 104)]            // past the middle: the top of line 2 (103.3), rounded up
    [InlineData(740, PhoneLast)]     // near the end: the end of the text
    [InlineData(52.3, 52.3)]         // only the blank above the letters shows: it stays
    [InlineData(0, 0)]               // the start and the end stay where they are
    [InlineData(0.5, 0.5)]
    [InlineData(PhoneLast, PhoneLast)]
    [InlineData(-30, 0)]             // pulled past the ends
    [InlineData(900, PhoneLast)]
    public void SettleTarget_IsTheNearestPlaceThatCutsNoLetters(double scrollY, double expected)
    {
        double target = PictureTextBook.SettleTarget(PhonePage(), scrollY, PhoneViewport, 10, PhoneLast);

        Assert.Equal(expected, target, 1);
        Assert.False(PictureTextBook.CutsLetters(PhonePage(), PictureTextBook.VisibleBottom(target, PhoneViewport, 10)));
    }

    [Fact]
    public void CutsLetters_TheDragOnThePhoneDid()
    {
        Assert.True(PictureTextBook.CutsLetters(PhonePage(), PictureTextBook.VisibleBottom(63.67, PhoneViewport, 10)));
        Assert.False(PictureTextBook.CutsLetters(Uniform(12), 63 + PictureTextBook.BlankAboveLetters));
        Assert.True(PictureTextBook.CutsLetters(Uniform(12), 63 + PictureTextBook.BlankAboveLetters + 0.5));
    }

    // Wherever a hand leaves the card, on lines of unequal height and with a blank paragraph line (line 2) between them, it ends inside the text, cuts nothing and does not move again.
    [Fact]
    public void SettleTarget_FromAnywhere_CutsNothingAndStays()
    {
        TextLines lines = new([0, 50, 100, 120, 190, 240, 290], [50, 100, 120, 190, 240, 290, 340], [0, 20, 40, 41, 60, 80, 100]);
        const double viewport = 130;
        const double last = 340 + 20 - viewport;
        for (double y = 0; y <= last; y += 0.5)
        {
            double target = PictureTextBook.SettleTarget(lines, y, viewport, 10, last);

            Assert.InRange(target, 0, last);
            Assert.True(target == y || !PictureTextBook.CutsLetters(lines, PictureTextBook.VisibleBottom(target, viewport, 10)), $"from {y}");
            Assert.Equal(target, PictureTextBook.SettleTarget(lines, target, viewport, 10, last), 6);
        }
    }

    [Fact]
    public void SettleTarget_TextThatFitsOrHasNoLines_DoesNotMove()
    {
        Assert.Equal(0, PictureTextBook.SettleTarget(Uniform(2), 0, 113, 10, -30));
        Assert.Equal(40, PictureTextBook.SettleTarget(new TextLines([], [], []), 40, 113, 10, 200));
    }

    // Slice 794: text-card-cut-lines.yaml drags 20% of a sideways phone in 2 s and flings 30% in 150 ms; the log names each.
    [Theory]
    [InlineData(40, 2000, CardGesture.Drag)]
    [InlineData(700, 150, CardGesture.Fling)]
    [InlineData(700, 48, CardGesture.Fling)] // the card's end stops it early
    public void Gesture_IsToldByTheCardsSpeed(int dpPerSecond, int forMs, CardGesture expected)
    {
        var watch = new CardGestureWatch();
        Move(watch, 1000, 0, dpPerSecond, forMs);

        Assert.Equal(expected, watch.Take());
        Assert.Equal(CardGesture.None, watch.Take());
    }

    [Fact]
    public void Gesture_ASlowDragThatStallsAndCatchesUp_IsStillADrag()
    {
        var watch = new CardGestureWatch();
        Move(watch, 1000, 0, 40, 500);
        watch.Moved(1800, 32); // no event for 300 ms, then the whole way at once

        Assert.Equal(CardGesture.Drag, watch.Take());
    }

    [Fact]
    public void Gesture_AfterARest_IsANewOne()
    {
        var watch = new CardGestureWatch();
        Move(watch, 1000, 0, 700, 150);
        Move(watch, 3000, 300, 40, 500); // nobody asked in between, and the card stood elsewhere

        Assert.Equal(CardGesture.Drag, watch.Take());
    }

    private static void Move(CardGestureWatch watch, long from, double y, int dpPerSecond, int forMs)
    {
        for (int ms = 0; ms <= forMs; ms += 16)
        {
            watch.Moved(from + ms, y + (dpPerSecond * ms / 1000.0));
        }
    }

    [Fact]
    public void Settle_AfterADrag_WaitsForTheFingerThenScrollsOnceAndRests()
    {
        var settle = new CaptionSettle();
        Assert.Equal(SettleStep.None, settle.Next(0, false, 0, 0));

        Assert.False(settle.Scrolled(1000, touched: true, byHand: true));
        Assert.Equal(SettleStep.Wait, settle.Next(1160, touched: true, 63.67, 50.63));
        Assert.Equal(SettleStep.Move, settle.Next(1400, touched: false, 63.67, 50.63));
        Assert.True(settle.Moving);
        Assert.True(settle.Scrolled(1420, touched: false, byHand: true)); // its own movement, so the view does not start the pause
        Assert.Equal(SettleStep.Wait, settle.Next(1500, touched: false, 55, 50.63));
        Assert.True(settle.Scrolled(1600, touched: false, byHand: false));
        Assert.Equal(SettleStep.Rest, settle.Next(1760, touched: false, 50.63, 50.63));
        Assert.False(settle.Pending);
        Assert.False(settle.Moving);
    }

    // Scrolled goes quiet under a resting finger too: only the platform's word that it lifted lets the card move. (Maestro cannot rest a finger, so this is the check for it.)
    [Fact]
    public void Settle_UnderARestingFinger_NeverMoves()
    {
        var settle = new CaptionSettle();
        settle.Scrolled(0, touched: true, byHand: true);
        for (long now = 150; now <= 60_000; now += 150)
        {
            Assert.Equal(SettleStep.Wait, settle.Next(now, touched: true, 63.67, 50.63));
        }

        Assert.Equal(SettleStep.Move, settle.Next(60_150, touched: false, 63.67, 50.63));
    }

    [Fact]
    public void Settle_WhileAFlingRuns_Waits()
    {
        var settle = new CaptionSettle();
        settle.Scrolled(0, touched: true, byHand: true);
        for (long now = 100; now <= 1000; now += 100)
        {
            Assert.False(settle.Scrolled(now, touched: false, byHand: true));
            Assert.Equal(SettleStep.Wait, settle.Next(now + CaptionSettle.QuietMs - 1, touched: false, now, 50));
        }

        Assert.Equal(SettleStep.Move, settle.Next(1000 + CaptionSettle.QuietMs, touched: false, 63, 50));
    }

    [Fact]
    public void Settle_ANewTouchWins_ThenItSettlesAgain()
    {
        CaptionSettle settle = Moving();

        Assert.False(settle.Scrolled(320, touched: true, byHand: true)); // the hand's again
        Assert.False(settle.Moving);
        Assert.Equal(SettleStep.Wait, settle.Next(600, touched: true, 58, 50));
        Assert.Equal(SettleStep.Move, settle.Next(800, touched: false, 58, 50));
    }

    // The touch only stopped the scroll and rests: nothing moves until it lifts, and what the hand moves after that is the hand's.
    [Fact]
    public void Settle_ATouchThatOnlyStopsIt_EndsTheSettlingScroll()
    {
        CaptionSettle settle = Moving();

        Assert.Equal(SettleStep.Wait, settle.Next(500, touched: true, 58, 50));
        Assert.False(settle.Moving);
        Assert.False(settle.Scrolled(510, touched: false, byHand: true));
    }

    [Fact]
    public void Settle_TheStorysOwnScroll_EndsIt()
    {
        CaptionSettle settle = Moving();
        settle.Cancel();

        Assert.False(settle.Scrolled(320, touched: false, byHand: false));
        Assert.False(settle.Pending);
        Assert.Equal(SettleStep.None, settle.Next(900, touched: false, 63, 50));
    }

    [Fact]
    public void Settle_AScrollThatNeverMovesTheCard_IsGivenUp()
    {
        CaptionSettle settle = Moving();

        Assert.Equal(SettleStep.Move, settle.Next(450, touched: false, 63, 50));
        Assert.Equal(SettleStep.Move, settle.Next(600, touched: false, 63, 50));
        Assert.Equal(SettleStep.GaveUp, settle.Next(750, touched: false, 63, 50));
        Assert.False(settle.Pending);
    }

    // A thumb rests on the picture while a second finger drags the card and lifts: only the thumb is left, so nothing holds the card.
    [Fact]
    public void Fingers_ASecondFingerLifting_LeavesTheCardFree()
    {
        var fingers = new FingersOnScreen();
        fingers.Down(0, 10, 10); // the picture
        fingers.Down(1, 50, 150); // the card
        Assert.True(fingers.AnyIn(0, 100, 100, 100));

        fingers.Lift(1);

        Assert.False(fingers.AnyIn(0, 100, 100, 100));
        Assert.True(fingers.AnyIn(0, 0, 100, 100));
    }

    [Fact]
    public void Fingers_ACancel_ForgetsThemAll()
    {
        var fingers = new FingersOnScreen();
        fingers.Down(0, 10, 10);
        fingers.Down(1, 50, 150);

        fingers.Clear();

        Assert.False(fingers.Any);
    }

    [Fact]
    public void Fingers_AnIdUsedAgain_StandsWhereTheNewFingerLanded()
    {
        var fingers = new FingersOnScreen();
        fingers.Down(1, 50, 150);
        fingers.Lift(1);

        fingers.Down(1, 10, 10);

        Assert.False(fingers.AnyIn(0, 100, 100, 100));
        Assert.True(fingers.AnyIn(0, 0, 100, 100));
    }

    // Slice 731: slop 8, a swipe over 100. Left is next for every book (the page layout never mirrors); slanted like a child's thumb counts too.
    [Theory]
    [InlineData(-150, 0, CaptionTurn.Next)]
    [InlineData(150, 0, CaptionTurn.Previous)]
    [InlineData(-150, 90, CaptionTurn.Next)]
    [InlineData(150, -90, CaptionTurn.Previous)]
    [InlineData(-60, 0, CaptionTurn.None)] // too short
    [InlineData(20, 150, CaptionTurn.None)] // a scroll
    [InlineData(-120, 121, CaptionTurn.None)]
    [InlineData(5, 5, CaptionTurn.None)] // a tap
    public void Drag_TurnsOnlyForASidewaysSwipe(double x, double y, CaptionTurn expected)
    {
        CaptionDrag drag = Pressed();
        for (int step = 1; step <= 10; step++)
        {
            drag.Move(200 + x * step / 10, 300 + y * step / 10);
        }

        Assert.Equal(expected, drag.Lift(200 + x));
        Assert.Equal(CaptionTurn.None, drag.Lift(200 + x)); // one lift, one turn
    }

    // Slice 750 E3: a curved swipe that starts upward (or down) is decided a scroll at once, and still turns the page when it ends clearly sideways, as on the picture; a real vertical scroll never does.
    [Theory]
    [InlineData(-200, -20, CaptionTurn.Next)]      // up a little, then far left
    [InlineData(200, 30, CaptionTurn.Previous)]
    [InlineData(-200, -101, CaptionTurn.None)]     // not clearly sideways: twice as far across as along is needed
    [InlineData(-60, -10, CaptionTurn.None)]       // clearly sideways, but too short
    [InlineData(20, -300, CaptionTurn.None)]       // a scroll
    [InlineData(-120, -300, CaptionTurn.None)]     // a scroll with a sideways drift
    public void Drag_ACurvedSwipeThatStartsUpward_TurnsWhenItEndsClearlySideways(double x, double y, CaptionTurn expected)
    {
        CaptionDrag drag = Pressed();
        Assert.False(drag.Move(200, 280)); // up first: a scroll
        Assert.Equal(CaptionDragKind.Scroll, drag.Kind);
        drag.Move(200 + x, 300 + y);

        Assert.Equal(expected, drag.Lift(200 + x, 300 + y));
        Assert.Equal(CaptionTurn.None, drag.Lift(200 + x, 300 + y)); // one lift, one turn
    }

    [Fact]
    public void Drag_ASidewaysSwipeKeptByTheLiftWithItsHeight_StillTurnsOnce()
    {
        CaptionDrag drag = Pressed();
        Assert.True(drag.Move(180, 300));

        Assert.Equal(CaptionTurn.Next, drag.Lift(60, 500));
        Assert.Equal(CaptionTurn.None, drag.Lift(60, 500));
    }

    // iOS: UIKit asks as the pan leaves Possible, when the translation can be near zero; the velocity says where the finger goes.
    [Theory]
    [InlineData(0, 0, -400, 30, true)]
    [InlineData(0, 0, 30, 400, false)]
    [InlineData(0.2, 6, -500, 20, true)]    // the translation is still mostly vertical, the velocity is not: the velocity decides
    [InlineData(9, 1, 0, 0, true)]          // no velocity: the translation decides
    [InlineData(1, 9, 0, 0, false)]
    [InlineData(0, 0, 0, 0, false)]         // nothing known: not sideways
    public void BeginsSideways_ReadsTheVelocityFirst(double tx, double ty, double vx, double vy, bool expected) =>
        Assert.Equal(expected, CaptionDrag.BeginsSideways(tx, ty, vx, vy));

    [Fact]
    public void BeginSideways_TurnsOnTheLiftOfAPanTheSystemBegan()
    {
        CaptionDrag drag = new(0, CaptionDrag.SwipeLength);
        drag.Down(0, 0);
        drag.BeginSideways();

        Assert.Equal(CaptionTurn.Previous, drag.Lift(CaptionDrag.SwipeLength + 1, 3));
    }

    [Fact]
    public void TouchTally_OnlyANearbySecondFingerCounts()
    {
        var tally = new TouchTally(150);
        tally.Down(500, 800);
        tally.PointerDown(1000, 800); // a thumb resting far away
        Assert.False(tally.SecondFinger);

        tally.PointerDown(560, 860);
        Assert.True(tally.SecondFinger);

        tally.Down(10, 10); // a new touch starts clean
        Assert.False(tally.SecondFinger);
    }

    [Fact]
    public void SwipeTurnGuard_OneTurnPerSwipe_AndNoneForTwoFingers()
    {
        var guard = new SwipeTurnGuard();

        Assert.False(guard.Allow(1000, secondFinger: true));
        Assert.True(guard.Allow(1000, secondFinger: false));
        Assert.False(guard.Allow(1005, secondFinger: false)); // the other recogniser's answer to the same swipe
        Assert.True(guard.Allow(1000 + SwipeTurnGuard.WindowMs, secondFinger: false));
    }

    [Fact]
    public void SwipeTurnGuard_ATouchTurnsOnce_HoweverSlowlyTheOtherRecogniserAnswers()
    {
        var guard = new SwipeTurnGuard();

        Assert.True(guard.Allow(1000, secondFinger: false, touch: 7));
        Assert.False(guard.Allow(1000 + SwipeTurnGuard.WindowMs * 3, secondFinger: false, touch: 7)); // a slow swipe: the answer comes well after the window
        Assert.True(guard.Allow(1000 + SwipeTurnGuard.WindowMs * 3, secondFinger: false, touch: 8));  // the next touch is its own
    }

    [Fact]
    public void SwipeTurnGuard_ATurnThatTurnedNothing_DoesNotHoldBackTheNextSwipe()
    {
        var guard = new SwipeTurnGuard();

        Assert.True(guard.Allow(1000, secondFinger: false));
        guard.Forget();
        Assert.True(guard.Allow(1005, secondFinger: false));
    }

    [Fact]
    public void SwipeTurnGuard_AfterATwoFingerRefusal_AValidSwipeOnTheNextTouchTurns()
    {
        var guard = new SwipeTurnGuard();

        Assert.False(guard.Allow(1000, secondFinger: true, touch: 7));
        Assert.True(guard.Allow(1010, secondFinger: false, touch: 8));
    }

    [Fact]
    public void WindowPress_FollowsTheFingerThatWentDownLast()
    {
        var press = new WindowPress();
        press.Down(0, 10, 20);
        press.Down(1, 300, 400);

        Assert.Equal(1, press.Id);
        Assert.Equal((300, 400), press.At);
    }

    [Fact]
    public void Drag_IsDecidedOnce()
    {
        CaptionDrag scroll = Pressed();
        Assert.False(scroll.Move(200, 308)); // still inside the tap area
        Assert.Equal(CaptionDragKind.Undecided, scroll.Kind);
        Assert.False(scroll.Move(203, 312));
        Assert.False(scroll.Move(20, 312));
        Assert.Equal(CaptionTurn.None, scroll.Lift(20));

        CaptionDrag swipe = Pressed();
        Assert.True(swipe.Move(188, 303));
        Assert.False(swipe.Move(180, 400)); // said once, and later drift does not make it a scroll
        Assert.Equal(CaptionDragKind.Sideways, swipe.Kind);
        Assert.Equal(CaptionTurn.Next, swipe.Lift(50));
    }

    [Fact]
    public void Drag_BroughtBack_TurnsNothing()
    {
        CaptionDrag drag = Pressed();
        drag.Move(20, 300);
        drag.Move(190, 300);

        Assert.Equal(CaptionTurn.None, drag.Lift(190));
    }

    // A second finger or a gesture the system takes: nothing more comes of this touch, whatever moves after it.
    [Fact]
    public void Drag_Cancelled_TurnsNothing()
    {
        CaptionDrag drag = Pressed();
        drag.Move(150, 300);
        drag.Cancel();

        Assert.False(drag.Move(20, 300));
        Assert.Equal(CaptionTurn.None, drag.Lift(20));
    }

    // The slow emulator lifted a finger far away with no move in between: the text took it as a tap and read, so the page must not turn as well.
    [Fact]
    public void Drag_LiftedWithoutAMove_IsTheTextsTap() => Assert.Equal(CaptionTurn.None, Pressed().Lift(20));

    // A thumb rests on a button and a second finger lands on the words: Android gives the words a press of their own, but the noted place and the moves are the thumb's.
    [Fact]
    public void Press_WithASecondFingerDown_IsNotTheCards()
    {
        var window = new WindowPress();
        window.Down(200, 300);
        Assert.Equal((200d, 300d), window.At);

        window.AnotherFinger();
        Assert.Null(window.At);

        window.Down(50, 60);
        Assert.Equal((50d, 60d), window.At);
    }

    private static CaptionDrag Pressed()
    {
        var drag = new CaptionDrag(slop: 8, leastTravel: 100);
        drag.Down(200, 300);
        return drag;
    }

    // A card whose settling scroll started at 300 ms.
    private static CaptionSettle Moving()
    {
        var settle = new CaptionSettle();
        settle.Scrolled(0, touched: true, byHand: true);
        Assert.Equal(SettleStep.Move, settle.Next(300, touched: false, 63, 50));
        return settle;
    }

    private static Story Original() => new("0123456789abcdef0123456789abcdef", "Title", "en", DateTimeOffset.UnixEpoch, [], [], CoverStyle.Colour, 0, "supertonic:M1");
}
