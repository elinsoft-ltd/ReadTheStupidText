using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 482: a book starts reading by itself once per open.
public class AutoPlayRulesTests
{
    [Fact]
    public void A_plain_open_starts_once_and_never_again()
    {
        var rules = new AutoPlayRules();

        Assert.True(rules.TryClaim(introRead: false, demoRead: false, onboarding: false, alreadyStarted: false));
        Assert.False(rules.TryClaim(false, false, false, false));
        Assert.False(rules.TryClaim(false, false, false, false));
    }

    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    public void Intro_demo_onboarding_and_an_already_started_read_never_auto_start(bool intro, bool demo, bool onboarding, bool started)
    {
        var rules = new AutoPlayRules();

        Assert.False(rules.TryClaim(intro, demo, onboarding, started));
        Assert.False(rules.TryClaim(false, false, false, false)); // the claim is spent either way
    }

    [Fact]
    public void A_new_open_gets_its_own_start()
    {
        Assert.True(new AutoPlayRules().TryClaim(false, false, false, false));
        Assert.True(new AutoPlayRules().TryClaim(false, false, false, false));
    }

    // Slice 593 (item 10): an empty first look does not spend the claim; the look that finds sentences still starts the read once.
    [Fact]
    public void An_empty_first_look_keeps_the_claim_for_a_later_look_that_finds_sentences()
    {
        var rules = new AutoPlayRules();

        Assert.False(rules.TryClaim(false, false, false, false, nothingToRead: true));
        Assert.True(rules.TryClaim(false, false, false, false));
        Assert.False(rules.TryClaim(false, false, false, false));
    }

    // Slice 593 (items 8, 9, 11, 12): the page guards, checked on the source because the page is a MAUI type.
    [Fact]
    public void The_page_guards_the_auto_start_against_a_restart_switch_a_skip_and_a_test_flag_of_another_page()
    {
        string root = DinoReader.BookBuilder.StarterBuilder.RepoRoot();
        string page = Flat(File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "ReadingPage.xaml.cs")));
        string session = Flat(File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "ReadingSession.cs")));

        Assert.Contains("sessionStarts != _session.StartRequests", page); // 8: a start made straight on the session
        Assert.Contains("StartRequests++;", session);
        // 11: a page jump counts; Slice 720 C1: one taken by a read waiting for its pack does not, so that read stays pending (Slice 814: in Reading/ReadingPage.Covers.cs; a jump that moves nothing never gets there)
        Assert.Contains("if (mark < 0 || !_packWaiter.TryJoin(mark)) { _readRequests++;", Flat(ReadingSources.Page()));
        Assert.Contains("default: return; } RenderChrome();", Flat(ReadingSources.Page()));
        Assert.Contains("if (SuppressAutoPlay)", page); // 9: per page, set through StoryActions.ReadAsync's beforeLoad
        Assert.DoesNotContain("SuppressAutoPlayForTests", page);
        string actions = Flat(File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "StoryActions.cs")));
        string hook = Flat(File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.App", "Testing", "DinoTestCommands.cs")));
        Assert.Contains("beforeLoad?.Invoke(reading); // Slice 593 (item 9)", actions);
        Assert.Contains("beforeLoad: page => page.SuppressAutoPlay = suppressAutoPlay", hook);
        Assert.DoesNotContain("SuppressAutoPlayForTests", hook);
        // 12 (Slice 482 Decision 1, "any book"): every origin auto-plays, so the claim takes no origin
        Assert.DoesNotContain("ReadOrigin", Flat(File.ReadAllText(Path.Combine(root, "src", "Dino", "DinoReader.Core", "AutoPlayRules.cs"))));
    }

    private static string Flat(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
}
