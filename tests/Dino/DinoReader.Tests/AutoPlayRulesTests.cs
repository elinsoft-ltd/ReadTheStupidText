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
}
