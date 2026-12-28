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
    public void A_known_window_size_wins_over_the_display_and_the_windows_default()
    {
        Assert.Equal((540d, 1100d), OnboardingFirstFrame.Guess(false, 2400, 1080, 2.75, 540, 1100));
        Assert.Equal((600d, 400d), OnboardingFirstFrame.Guess(true, 3840, 2160, 1.5, 600, 400));
    }

    [Theory]
    [InlineData(-1, 700)]
    [InlineData(500, 0)]
    [InlineData(0, 0)]
    public void An_unknown_window_size_falls_back_to_the_display(double windowWidth, double windowHeight) =>
        Assert.Equal((1080d / 2.75, 2400d / 2.75), OnboardingFirstFrame.Guess(false, 1080, 2400, 2.75, windowWidth, windowHeight));

    [Fact]
    public void Windows_gets_the_default_window_never_the_monitor()
    {
        Assert.Equal((OnboardingFirstFrame.WindowsDefaultWidth, OnboardingFirstFrame.WindowsDefaultHeight), OnboardingFirstFrame.Guess(true, 3840, 2160, 1.5));
    }
}
