using DinoReader.Testing;

namespace DinoReader.Tests;

public class DinoWaitHookPlanTests
{
    [Theory]
    [InlineData("", DinoWaitAction.Show)]
    [InlineData("show", DinoWaitAction.Show)]
    [InlineData("off", DinoWaitAction.Hide)]
    public void No_mode_shows_the_wait_and_off_takes_it_away(string mode, DinoWaitAction expected) =>
        Assert.Equal(expected, DinoWaitHookPlan.ActionOf(mode));

    [Theory]
    [InlineData("hide")]
    [InlineData("OFF")]
    public void Any_other_mode_is_refused(string mode) => Assert.Null(DinoWaitHookPlan.ActionOf(mode));
}
