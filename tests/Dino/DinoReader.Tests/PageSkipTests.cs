using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 814: Next and Previous jump a whole page, from the page on screen.</summary>
public sealed class PageSkipTests
{
    private static readonly PageJumpBook Book = new(StoryPages: 4, HasFrontCover: true, EndsOnBackCover: true);

    // Page 1 holds sentences 0-2, page 2 one sentence (3), page 3 has no words, page 4 sentences 4-5.
    private static readonly int[] FirstSentences = [0, 3, -1, 4];

    private static PageJump Jump(int shown, int delta, PageJumpBook? book = null) =>
        SkipPlanner.Plan(shown, delta, book ?? Book, page => FirstSentences[page]);

    [Theory]
    [InlineData(0, 1, 1, 3)]
    [InlineData(1, -1, 0, 0)]
    [InlineData(1, 1, 2, -1)] // a page with no words is stopped on
    [InlineData(3, -1, 2, -1)]
    [InlineData(2, 1, 3, 4)]
    public void APressGoesToTheStartOfThePageBesideTheShownOne(int shown, int delta, int page, int sentence) =>
        Assert.Equal(new PageJump(PageJumpKind.StoryPage, page, sentence), Jump(shown, delta));

    [Fact]
    public void TheCoversAreTheFirstAndLastStop()
    {
        Assert.Equal(PageJumpKind.FrontCover, Jump(0, -1).Kind);
        Assert.Equal(PageJumpKind.BackCover, Jump(3, 1).Kind);
        Assert.Equal(new PageJump(PageJumpKind.StoryPage, 0, 0), Jump(SkipPlanner.FrontCoverPage, 1));
        Assert.Equal(new PageJump(PageJumpKind.StoryPage, 3, 4), Jump(4, -1));
        Assert.Equal(PageJumpKind.None, Jump(SkipPlanner.FrontCoverPage, -1).Kind);
        Assert.Equal(PageJumpKind.None, Jump(4, 1).Kind);
    }

    [Fact]
    public void ABookWithoutTheCoversStopsAtItsFirstAndLastPage()
    {
        var plain = new PageJumpBook(4, HasFrontCover: false, EndsOnBackCover: false);

        Assert.Equal(PageJumpKind.None, Jump(0, -1, plain).Kind);
        Assert.Equal(PageJumpKind.None, Jump(3, 1, plain).Kind);
        Assert.Equal(new PageJump(PageJumpKind.StoryPage, 3, 4), Jump(4, -1, plain)); // the live credits page, reached by a swipe
    }

    [Fact]
    public void NothingMovesBeforeThePagesAreLaidOut() =>
        Assert.Equal(PageJumpKind.None, SkipPlanner.Plan(0, 1, new PageJumpBook(0, true, true), _ => 0).Kind);

    [Fact]
    public void FastPressesMoveOnePageEach()
    {
        int shown = SkipPlanner.FrontCoverPage;
        var seen = new List<int>();
        for (PageJump jump = Jump(shown, 1); jump.Kind == PageJumpKind.StoryPage; jump = Jump(shown, 1))
        {
            shown = jump.Page;
            seen.Add(shown);
        }

        Assert.Equal([0, 1, 2, 3], seen);
        for (PageJump jump = Jump(shown, -1); jump.Kind == PageJumpKind.StoryPage; jump = Jump(shown, -1))
        {
            shown = jump.Page;
        }

        Assert.Equal(0, shown);
    }

    [Theory]
    [InlineData(5, 5, true)] // one sentence over both screens
    [InlineData(5, 4, false)] // the next screen starts with a sentence not heard yet: it plays from its start
    [InlineData(-1, 4, false)] // a page with no words
    public void ASentenceThatIsBeingHeardCarriesOnOverTheNextScreen(int target, int current, bool carriesOn) =>
        Assert.Equal(carriesOn, SkipPlanner.CarriesOn(target, current, null));

    [Fact]
    public void AFamilyRecordingThatRunsOnCarriesOn_AndTheNextPageAfterItDoesNot()
    {
        Assert.True(SkipPlanner.CarriesOn(6, 3, (3, 8)));
        Assert.False(SkipPlanner.CarriesOn(9, 3, (3, 8)));
    }

    [Fact]
    public void TheScreenStaysWhereNextWent_WhileTheReadIsStillOnTheScreenBefore()
    {
        var follower = new PageFollower();
        follower.Read(1);
        follower.JumpTo(2);
        follower.Read(1); // the next piece of the same sentence, or the recording's own page clock
        Assert.Equal(2, follower.ShownPage);
        Assert.True(follower.IsFollowing); // no "Reading page" pill
        follower.Relaid(1, 3); // turned sideways meanwhile
        Assert.Equal(3, follower.ShownPage);
        follower.Read(3);
        follower.Read(4);
        Assert.Equal(4, follower.ShownPage);
    }

    [Fact]
    public void ResumeKeepsTheScreenAJumpWentTo()
    {
        var follower = new PageFollower();
        follower.JumpTo(2);
        follower.Read(1);
        follower.Resume();
        Assert.Equal(2, follower.ShownPage);
    }

    [Fact]
    public void ATapOnASentenceOrASwipeEndsTheHold()
    {
        var follower = new PageFollower();
        follower.JumpTo(3);
        follower.ResumeAt(1);
        follower.Read(2);
        Assert.Equal(2, follower.ShownPage);

        follower.JumpTo(3);
        follower.Read(2);
        follower.Swiped(2);
        follower.Read(2);
        Assert.Equal(2, follower.ShownPage);
    }

    // ReadingPage needs MAUI, so the wiring is pinned on its source (the pattern of AnimalSoundClipTests).
    [Fact]
    public void TheButtonsAndTheArrowKeysJumpPages_ExceptInAPlaylist()
    {
        string page = ReadingSources.Page().ReplaceLineEndings("\n");

        Assert.Equal(2, page.Split("await JumpPageAsync(").Length - 1);
        Assert.Contains("JumpInPlaylist(1);\n\t\t\treturn;\n\t\t}\n\n\t\tawait JumpPageAsync(1);", page);
        Assert.Contains("case DinoKeyAction.NextPage:\n\t\t\t\tOnNextTapped(this, EventArgs.Empty);", page);
        Assert.Contains("case DinoKeyAction.PreviousPage:\n\t\t\t\tOnPreviousTapped(this, EventArgs.Empty);", page);
        Assert.Contains("if (!OnFrontCoverPage && PreviewNextOpensEnd(delta))", page); // the free preview's own end page comes first
    }

    [Fact]
    public void WithNothingPlayingAJumpStartsNoRead()
    {
        string page = ReadingSources.Page().ReplaceLineEndings("\n");
        int start = page.IndexOf("private void TurnIdlePage(", StringComparison.Ordinal);
        string idle = page[start..page.IndexOf("\n\t}", start, StringComparison.Ordinal)];

        Assert.DoesNotContain("Start", idle);
        Assert.Contains("DropRead();", idle);
        Assert.Contains("_session.MoveTo(jump.Sentence);", idle);
    }

    [Fact]
    public void TheLabelsSayPageInEveryLanguage()
    {
        string folder = Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Resources", "Strings");
        string english = Path.Combine(folder, "AppResources.resx");
        Assert.Equal("Next page", ValueOf(english, "Reading_Next"));
        Assert.Equal("Previous page", ValueOf(english, "Reading_Previous"));
        foreach (string language in UiLanguage.Supported.Where(code => code != UiLanguage.English))
        {
            string file = Path.Combine(folder, $"AppResources.{language}.resx");
            string next = ValueOf(file, "Reading_Next");
            string previous = ValueOf(file, "Reading_Previous");
            Assert.NotEqual(next, previous);
            Assert.NotEqual("Next page", next);
            Assert.NotEqual("Previous page", previous);
        }
    }

    private static string ValueOf(string file, string key) =>
        System.Xml.Linq.XDocument.Load(file).Descendants("data").Single(d => (string?)d.Attribute("name") == key).Element("value")!.Value;
}
