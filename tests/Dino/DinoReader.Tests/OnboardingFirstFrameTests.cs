using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 750 P2: the size an onboarding page is placed for before the platform gives it one, and the source check that every page on the shell uses it.</summary>
public class OnboardingFirstFrameTests
{
    [Fact]
    public void A_phone_held_sideways_is_guessed_wide_and_gives_the_two_pane_shape()
    {
        (double w, double h) = OnboardingFirstFrame.Guess(windows: false, 2400, 1080, 2.75);
        Assert.True(w > h);
        OnboardingShape shape = OnboardingLayout.LanguagesShape(w, h, windows: false, default, null);
        Assert.True(shape.Split);
    }

    [Fact]
    public void A_phone_held_upright_is_guessed_tall_and_stays_one_column()
    {
        (double w, double h) = OnboardingFirstFrame.Guess(windows: false, 1080, 2400, 2.75);
        OnboardingShape shape = OnboardingLayout.LanguagesShape(w, h, windows: false, default, null);
        Assert.False(shape.Split);
    }

    [Theory]
    [InlineData(0, 1080, 2400)]
    [InlineData(2.75, 0, 2400)]
    [InlineData(2.75, 1080, 0)]
    public void An_unknown_display_gives_no_guess(double density, double width, double height) =>
        Assert.Equal((0d, 0d), OnboardingFirstFrame.Guess(false, width, height, density));

    [Fact]
    public void Windows_gets_the_default_window_never_the_monitor()
    {
        Assert.Equal((OnboardingFirstFrame.WindowsDefaultWidth, OnboardingFirstFrame.WindowsDefaultHeight), OnboardingFirstFrame.Guess(true, 3840, 2160, 1.5));
    }

    [Theory]
    [InlineData("FirstRunPage.xaml.cs")]
    [InlineData("OnboardingListenPage.cs")]
    [InlineData("OnboardingNotifyPage.cs")]
    public void Every_page_on_the_shell_places_it_before_the_first_draw_and_marks_the_first_size(string file)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));
        Assert.Contains("OnHandlerChanged", source);
        Assert.Contains("FirstFrameWatch.Guess()", source);
        Assert.Contains("_firstFrame.Seen(width, height, _shape is not null)", source);
    }

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "ReadTheStupidText.slnx")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        return dir ?? throw new InvalidOperationException("repository root not found");
    }
}
