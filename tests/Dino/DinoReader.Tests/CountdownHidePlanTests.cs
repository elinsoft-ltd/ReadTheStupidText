using DinoReader.Testing;

namespace DinoReader.Tests;

[Collection("CountdownHidePlan")]
public class CountdownHidePlanTests : IDisposable
{
    public CountdownHidePlanTests() => CountdownHidePlan.TryApply(CountdownHidePlan.ShowName, out _);

    public void Dispose() => CountdownHidePlan.TryApply(CountdownHidePlan.ShowName, out _);

    [Fact]
    public void The_chip_shows_its_words_until_the_hook_hides_them()
    {
        Assert.Equal("Unlocked · 592s", CountdownHidePlan.TextFor("Unlocked · 592s"));

        Assert.True(CountdownHidePlan.TryApply("hide", out _));
        Assert.Equal(string.Empty, CountdownHidePlan.TextFor("Unlocked · 556s"));

        Assert.True(CountdownHidePlan.TryApply("show", out _));
        Assert.Equal("Unlocked · 562s", CountdownHidePlan.TextFor("Unlocked · 562s"));
    }

    [Fact]
    public void The_rails_locks_itself_in_line_is_held_back_too()
    {
        string rail = "Locks itself in 592s";
        Assert.Equal(rail, CountdownHidePlan.TextFor(rail));

        CountdownHidePlan.TryApply("hide", out _);
        Assert.Equal(string.Empty, CountdownHidePlan.TextFor(rail));
    }

    [Theory]
    [InlineData("")]
    [InlineData("HIDE")]
    [InlineData("off")]
    public void Any_other_mode_is_refused_with_a_reason_and_changes_nothing(string mode)
    {
        CountdownHidePlan.TryApply("hide", out _);

        Assert.False(CountdownHidePlan.TryApply(mode, out string error));
        Assert.Contains("bad mode", error);
        Assert.True(CountdownHidePlan.Hidden);
    }

    [Fact]
    public void Enter_grown_up_hides_the_words_only_when_it_is_asked_to()
    {
        Assert.True(CountdownHidePlan.TryApplyOptional("", out _));
        Assert.False(CountdownHidePlan.Hidden);

        Assert.True(CountdownHidePlan.TryApplyOptional("hide", out _));
        Assert.True(CountdownHidePlan.TryApplyOptional("", out _));
        Assert.True(CountdownHidePlan.Hidden);

        Assert.False(CountdownHidePlan.TryApplyOptional("off", out string error));
        Assert.Contains("bad mode", error);
    }
}
