using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

/// <summary>Slice 814: a book opens on its front cover while the title is said and ends on its back cover while the ending is.</summary>
public sealed class CoverPagesTests
{
    private const int Front = SkipPlanner.FrontCoverPage;
    private const int Pages = 3;
    private const int Back = Pages; // the page after the last one

    private static VoicedSegment Piece(int page) => new("page " + page, "", page * 10, (page * 10) + 9, page * 10);

    private static VoicedSegment Line(SpokenLine line) => SpokenTitleAndEnding.SegmentOf(line, "line", "/p/line.m4a")!.Value;

    // What the page does with a read, piece by piece (ReadingPage.Covers): a line goes to its cover, a piece of the story to its page.
    private static List<int> Shown(PageFollower follower, IReadOnlyList<VoicedSegment> read, bool frontCover = true, bool backCover = true, Action<int>? before = null)
    {
        var shown = new List<int>();
        for (int i = 0; i < read.Count; i++)
        {
            before?.Invoke(i);
            switch (SpokenTitleAndEnding.TagOf(read[i])?.Line)
            {
                case null:
                    follower.Read(read[i].SourceStart / 10);
                    break;
                case SpokenLine.Ending:
                    if (backCover)
                    {
                        follower.ReadCover(Back, Pages - 1);
                    }

                    break;
                default:
                    if (frontCover)
                    {
                        follower.ReadCover(Front, 0, asked: true);
                    }

                    break;
            }

            shown.Add(follower.ShownPage);
        }

        return shown;
    }

    private static IReadOnlyList<VoicedSegment> Read(bool title = true, bool ending = true) =>
        SpokenTitleAndEnding.Surround([Piece(0), Piece(1), Piece(2)], true, title ? Line(SpokenLine.Title) : null, ending ? Line(SpokenLine.Ending) : null);

    [Fact]
    public void ABookIsReadFromItsCoverToItsBackCover()
    {
        var follower = new PageFollower();
        Assert.Equal([Front, 0, 1, 2, Back], Shown(follower, Read()));
        Assert.Equal(Pages - 1, follower.ReadingPage); // a cover is no page: the last page read stays page 3
        Assert.True(follower.IsFollowing);
    }

    [Fact]
    public void AMissingTitleOrEndingGoesStraightToItsPage()
    {
        Assert.Equal([0, 1, 2, Back], Shown(new PageFollower(), Read(title: false)));
        Assert.Equal([Front, 0, 1, 2], Shown(new PageFollower(), Read(ending: false)));
        var follower = new PageFollower();
        Shown(follower, Read(ending: false));
        Assert.True(follower.ReadCover(Back, Pages - 1)); // the story ended: it still turns
        Assert.False(follower.ReadCover(Back, Pages - 1)); // once
    }

    [Fact]
    public void ABookWithNoCoversStaysOnItsFirstAndLastPage() =>
        Assert.Equal([0, 0, 1, 2, 2], Shown(new PageFollower(), Read(), frontCover: false, backCover: false));

    [Fact]
    public void AChildWhoSwipedAwayIsNotPulledToTheBackCover()
    {
        var follower = new PageFollower();
        List<int> shown = Shown(follower, Read(), before: i =>
        {
            if (i == 3)
            {
                follower.Swiped(0);
            }
        });

        Assert.Equal(0, shown[^1]);
        Assert.False(follower.IsFollowing);
        follower.Swiped(Back); // they look at the cover themselves: the ending is said there
        Assert.True(follower.IsFollowing);
    }

    [Fact]
    public void AChildAlreadyOnTheBackCoverFollowsTheEndingThere()
    {
        var follower = new PageFollower();
        follower.Read(2);
        follower.Swiped(Back);
        Assert.True(follower.IsWandering);
        Assert.False(follower.ReadCover(Back, 2)); // no turn
        Assert.True(follower.IsFollowing);
    }

    [Fact]
    public void JumpingBackToTheReadingGoesToTheCoverWhoseLineIsSaid()
    {
        var follower = new PageFollower();
        follower.Read(2);
        follower.Swiped(0);
        follower.ReadCover(Back, 2);
        Assert.Equal(0, follower.ShownPage);
        follower.Resume();
        Assert.Equal(Back, follower.ShownPage);
    }

    [Fact]
    public void ASwipeFromTheCoverToPageOneIsNotWandering_AndTheStoryGoesOnThere()
    {
        var follower = new PageFollower();
        follower.ReadCover(Front, 0, asked: true);
        follower.Swiped(0);
        Assert.False(follower.IsWandering);
        follower.Read(0);
        follower.Read(1);
        Assert.Equal(1, follower.ShownPage);
    }

    [Fact]
    public void TurningThePhoneStaysOnEitherCover()
    {
        var follower = new PageFollower();
        follower.ReadCover(Front, 0, asked: true);
        follower.Relaid(0, Front);
        Assert.Equal(Front, follower.ShownPage);

        follower.Read(2);
        follower.ReadCover(Back, 2);
        follower.Relaid(4, 7); // text pages: other numbers, the back cover is now page 8
        Assert.Equal(7, follower.ShownPage);
        follower.Relaid(2, Back);
        Assert.Equal(Back, follower.ShownPage);
        Assert.True(follower.IsFollowing);
    }

    [Fact]
    public void TheTitleIsSaidOncePerOpening_AndAgainFromTheCoverOrWhenReadAgain()
    {
        var title = new OpeningTitle();
        Assert.True(title.IsDue(onFrontCover: false)); // a book with no cover picture says it over page 1
        title.Over();
        Assert.False(title.IsDue(onFrontCover: false)); // Previous from page 2 to page 1, or Next from the cover
        Assert.True(title.IsDue(onFrontCover: true)); // Previous from page 1 to the cover
        title.Renew();
        Assert.True(title.IsDue(onFrontCover: false));
    }

    // ---- The counts (Analytics) ----

    private sealed class Recorded
    {
        public List<string> Rows { get; } = [];

        public CoverCounts Counts(bool titleSound = true) => new((name, detail) => Rows.Add($"{name}:{detail}"), () => titleSound);
    }

    [Fact]
    public void AWholeReadCountsEachCoverOnce()
    {
        var recorded = new Recorded();
        CoverCounts counts = recorded.Counts();
        counts.Shown(CoverPlace.FrontCover, "itself");
        counts.Shown(CoverPlace.FrontCover, "itself"); // a redraw or a rotation
        counts.Shown(CoverPlace.StoryPage, "itself");
        counts.Shown(CoverPlace.StoryPage, "itself");
        counts.Shown(CoverPlace.BackCover, "itself");
        counts.EndingStarted();
        counts.EndingStopped(whole: true);
        counts.EndingStopped(whole: true);
        counts.ReadAgain();
        counts.Closed();

        Assert.Equal(["cover_shown:title", "cover_left:itself", "back_cover_shown:itself", "ending_done:whole", "read_again:"], recorded.Rows);
    }

    [Theory]
    [InlineData("itself")]
    [InlineData("next")]
    [InlineData("swipe")]
    public void TheCoverSaysHowItWent(string how)
    {
        var recorded = new Recorded();
        CoverCounts counts = recorded.Counts(titleSound: false);
        counts.Shown(CoverPlace.FrontCover, "itself");
        counts.Shown(CoverPlace.StoryPage, how);
        counts.Shown(CoverPlace.FrontCover, "next"); // the same opening: no second showing
        counts.Shown(CoverPlace.StoryPage, how);
        counts.Shown(CoverPlace.BackCover, how);

        Assert.Equal(["cover_shown:silent", $"cover_left:{how}", $"back_cover_shown:{how}"], recorded.Rows);
    }

    [Fact]
    public void ABookClosedOnItsCoverOrDuringItsEndingSaysSo()
    {
        var recorded = new Recorded();
        CoverCounts counts = recorded.Counts();
        counts.Shown(CoverPlace.FrontCover, "itself");
        counts.Closed();
        counts.Closed();
        Assert.Equal(["cover_shown:title", "cover_left:closed"], recorded.Rows);

        recorded.Rows.Clear();
        counts = recorded.Counts();
        counts.EndingStopped(whole: false); // never heard: nothing ended
        counts.EndingStarted();
        counts.EndingStopped(whole: false);
        Assert.Equal(["ending_done:left"], recorded.Rows);
    }

    [Theory]
    [InlineData(UsageEventName.CoverShown, "cover_shown")]
    [InlineData(UsageEventName.CoverLeft, "cover_left")]
    [InlineData(UsageEventName.BackCoverShown, "back_cover_shown")]
    [InlineData(UsageEventName.EndingDone, "ending_done")]
    [InlineData(UsageEventName.ReadAgain, "read_again")]
    public void TheEventsNameTheBookAndLanguage_AndADemoReadOrAPreviewCountsNone(string name, string wire)
    {
        Assert.Equal(wire, name);
        Assert.True(DemoReadCounting.Counts(name, demoRead: false));
        Assert.False(DemoReadCounting.Counts(name, demoRead: true));
        Assert.Contains($"  {wire}: {{ sources: BOOK_SOURCES, detail: ", File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "worker", "events", "dino.ts")));
        Assert.Contains("RecordBookCount(name, story, detail);", ReadingSources.Page()); // the one path that adds the book, its source and the language read
    }

    [Fact]
    public void TheWorkerKeepsTheSameClosedLists()
    {
        string lists = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "worker", "events", "lists.ts"));

        Assert.Contains($"COVER_SOUNDS = {Listed(UsageDetail.CoverWithTitle, UsageDetail.CoverSilent)}", lists);
        Assert.Contains($"COVER_TURNS = {Listed([.. UsageDetail.CoverTurns])}", lists);
        Assert.Contains($"COVER_LEFT_HOW = {Listed([.. UsageDetail.CoverTurns, UsageDetail.CoverClosed])}", lists);
        Assert.Contains($"ENDING_ENDS = {Listed(UsageDetail.EndingWhole, UsageDetail.EndingLeft)}", lists);
    }

    private static string Listed(params string[] values) => $"[{string.Join(", ", values.Select(v => $"\"{v}\""))}] as const";

    // ---- The wiring, pinned on the source: the page and the surface need MAUI ----

    [Fact]
    public void TheFrontCoverIsAPageBeforeTheFirst_SoNoPageNumberChanges()
    {
        string cover = AppSource("FrontCoverPages.cs");

        Assert.Equal(-1, SkipPlanner.FrontCoverPage);
        Assert.Contains("public int PageCount => inner.PageCount;", cover);
        Assert.Contains("Aspect = Aspect.AspectFit", cover); // the whole picture: filling the screen would cut the printed title
        Assert.Contains("new FrontCoverPages(renderer, frontCover)", AppSource("ReadingSurface.cs"));
    }

    [Fact]
    public void TheSessionExpectsTheTitleBeforeItMovesToTheFirstSentence()
    {
        string session = ReadingSources.Session().ReplaceLineEndings("\n");

        InOrder(session, "ExpectOpening(story, sentence, openingSaid);", "MoveTo(sentence);\n\t\tint id = ++_readSequence;");
        InOrder(session, "NoteLineOf(read);", "TryPlayPremade(read, premade)"); // the back cover shows before the ending is heard
        Assert.Contains("SetLine(null, whole: true);", session);
    }

    [Fact]
    public void TheButtonSaysReadAgainOnlyAfterTheEndingLine_AndTheSwitchHidesOnBothCovers()
    {
        string page = ReadingSources.Page();

        Assert.Contains("ReadAgainOffered => OnBackCoverPage && _session.LineNow != SpokenLine.Ending && !_endingDue;", page);
        Assert.Contains("Transport.Apply(state, _theme, ReadAgainOffered);", page);
        Assert.Contains("DinoKeyMap.ReadingScreenOf(PreviewRailShown, ReadAgainOffered)", page);
        Assert.Contains("BookEndAgain.IsVisible = ReadAgainOffered;", page);
        Assert.Contains("Modes.IsVisible = _storyHasPictures && !onBackCover && !OnFrontCoverPage;", page);
    }

    [Fact]
    public void AFreePreviewKeepsItsOwnEnd_AndAPlaylistHoldsASilentBackCoverForABeat()
    {
        string page = ReadingSources.Page();

        Assert.Contains("TurnsToBackCover => _endsOnBackCover && _preview is null", page);
        Assert.Contains("_endsOnBackCover = back?.BackPicture is not null;", page); // Good Enough's live credits page is never turned to
        Assert.Contains("await Task.Delay(PlaybackSteps.BeatMilliseconds);", page);
        InOrder(page, "TurnToBackCoverWhenFinished(); // Slice 814", "MoveOnWhenPlaylistBookEnds(); // Slice 598");
    }

    // Nothing is drawn over the front cover of an open book: the card takes both pages above the controls, and the back button floats in its corner with no title.
    [Fact]
    public void AnOpenBooksFrontCoverKeepsTheControlsAndTheTitleOffThePicture()
    {
        string page = ReadingSources.Page();

        Assert.Contains("BookCover => _book is not null && OnFrontCoverPage;", page);
        Assert.Contains("FloatingHeader => (Sideways || Stacked || BookCover) && !PreviewSplit;", page); // floating: the title is hidden and the back button is a chip
        Assert.Contains("FoldLayout.CoverControlsOf(pages)", page);
        Assert.Contains("(int row, int rows) = cover ? PlaylistMode is null ? (0, 2) : (1, 1) : spread ? (1, 1) : (0, 5);", page); // the card stops above the controls' rows
        Assert.Contains("PreviewDuo => _preview is not null && _book is not null && !OnFrontCoverPage", page); // the preview's two panes would draw their line and title over the cover
    }

    [Theory]
    [InlineData(428, 428, 0, 2)] // a crease hides nothing: centred across both pages
    [InlineData(416, 440, 1, 1)] // a hinge would hide the middle button: the right page
    public void TheControlsUnderAnOpenBooksCoverStayClearOfAHinge(double leftEdge, double rightEdge, int column, int span)
    {
        var pages = new BookPages(new PageRect(0, 0, leftEdge, 643), new PageRect(rightEdge, 0, 856 - rightEdge, 643));

        Assert.Equal((column, span), FoldLayout.CoverControlsOf(pages));
    }

    // The free preview's pages come from the Store's panes, whose line is 1 wide even on a flat fold: that is no hinge.
    [Theory]
    [InlineData(null, 0, 2)] // no fold position: two equal halves
    [InlineData(0.0, 0, 2)] // a crease
    [InlineData(24.0, 1, 1)] // a hinge
    public void TheControlsUnderAPreviewsCoverAreCentredUnlessAHingeWouldHideThem(double? gutterWidth, int column, int span)
    {
        FoldGutter? gutter = gutterWidth is { } wide ? new FoldGutter(400, wide) : null;
        BookPages pages = StoreLayout.PreviewPagesOf(800, 800, new FoldScreen(FoldDevice.Fold8Ultra, true), gutter)!.Value;

        Assert.Equal((column, span), FoldLayout.CoverControlsOf(pages));
    }

    // Leaving the preview's cover the flag button is already out of the picture (PlacePreviewTrailing took it), so its on-picture margin is reset whatever holds it.
    [Fact]
    public void TheLanguageButtonLosesItsOnPictureMarginWhereverItGoes()
    {
        string page = Regex.Replace(ReadingSources.Page(), @"\s+", " ");

        Assert.Contains("else { if (_languageButton.Parent == SurfaceHost) { HeaderControls.MoveInto(_languageButton, 0); } _languageButton.Margin = new Thickness(0); _languageButton.VerticalOptions = LayoutOptions.Center; }", page);
    }

    // `cover_shown` sends whether the title was said (`title` or `silent`), so every text that lists the cover counts says so.
    [Theory]
    [InlineData("PRIVACY.md")]
    [InlineData("STORE.md")]
    [InlineData("site/dino/privacy.html")]
    public void TheCoverCountsTextSaysWhetherTheTitleWasSaid(string file)
    {
        string text = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), file));

        Assert.Contains("whether its title was said over the front cover", Regex.Replace(text, @"\s+", " "), StringComparison.Ordinal);
    }

    private static void InOrder(string source, string first, string second)
    {
        int at = source.IndexOf(first, StringComparison.Ordinal);
        Assert.True(at >= 0, first);
        Assert.True(source.IndexOf(second, at, StringComparison.Ordinal) > at, second);
    }

    private static string AppSource(string file) => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file));
}
