using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>The first-run and intro skeleton at the sizes of the onboarding mock's frames (Slice 325 part D).</summary>
public class OnboardingShapeTests
{
    private static OnboardingShape Phone(double w, double h, bool intro = false) => OnboardingLayout.Shape(w, h, windows: false, intro);

    [Theory]
    [InlineData(375, 667, true)]
    [InlineData(393, 852, false)]
    [InlineData(599, 900, false)]
    public void Under_600_wide_the_page_is_one_column_and_under_700_tall_it_is_compact(double w, double h, bool compact)
    {
        OnboardingShape shape = Phone(w, h);
        Assert.Equal(OnboardingMode.Stack, shape.Mode);
        Assert.Equal(OnboardingFamily.Phone, shape.Family);
        Assert.Equal(0, shape.LeftPane);
        Assert.Equal(compact, shape.Compact);
    }

    [Theory]
    [InlineData(852, 393, OnboardingFamily.PhoneLandscape, 300, 300)]
    [InlineData(820, 1180, OnboardingFamily.TabletPortrait, 320, 320)]
    [InlineData(1180, 820, OnboardingFamily.TabletLandscape, 460, 560)]
    public void From_600_wide_the_page_has_two_panes_with_the_left_pane_of_its_family(double w, double h, OnboardingFamily family, double pane, double introPane)
    {
        OnboardingShape shape = Phone(w, h);
        Assert.Equal(OnboardingMode.Split, shape.Mode);
        Assert.Equal(family, shape.Family);
        Assert.Equal(pane, shape.LeftPane);
        Assert.False(shape.Compact);
        Assert.Equal(introPane, Phone(w, h, intro: true).LeftPane);
    }

    [Theory]
    [InlineData(1100, 760, 380, 500)]
    [InlineData(800, 560, 380, 500)]
    public void The_windows_head_has_a_380_pane_and_a_500_intro_pane(double w, double h, double pane, double introPane)
    {
        OnboardingShape shape = OnboardingLayout.Shape(w, h, windows: true, intro: false);
        Assert.Equal(OnboardingFamily.Windows, shape.Family);
        Assert.Equal(pane, shape.LeftPane);
        Assert.Equal(introPane, OnboardingLayout.Shape(w, h, windows: true, intro: true).LeftPane);
    }

    [Theory]
    [InlineData(393, 852, 2, 50, 28)]
    [InlineData(375, 667, 2, 44, 26)]
    [InlineData(852, 393, 3, 46, 24)]
    [InlineData(1180, 820, 2, 64, 34)]
    [InlineData(820, 1180, 2, 64, 34)]
    public void Language_buttons_follow_the_frames(double w, double h, int columns, double height, double flag)
    {
        OnboardingShape shape = Phone(w, h);
        Assert.Equal(columns, OnboardingLayout.LanguageColumns(shape));
        Assert.Equal(height, OnboardingLayout.LanguageButtonHeight(shape));
        Assert.Equal(flag, OnboardingLayout.FlagSize(shape));
    }

    [Fact]
    public void The_windows_language_page_is_two_wide_buttons()
    {
        OnboardingShape shape = OnboardingLayout.Shape(1100, 760, windows: true, intro: false);
        Assert.Equal(2, OnboardingLayout.LanguageColumns(shape));
        Assert.Equal(64, OnboardingLayout.LanguageButtonHeight(shape));
    }

    [Theory]
    [InlineData(820, 1180, false, OnboardingMode.Centred, 34, 10, 56)] // Slice 701, boards pad_O1 and pad_O2
    [InlineData(1180, 820, false, OnboardingMode.Centred, 34, 10, 56)]
    [InlineData(393, 852, false, OnboardingMode.Stack, 28, 8, 50)] // px_O1
    [InlineData(375, 667, false, OnboardingMode.Stack, 24, 6, 44)] // i8_O1
    [InlineData(852, 393, false, OnboardingMode.Split, 21, 8, 46)]
    [InlineData(700, 760, true, OnboardingMode.Split, 30, 12, 64)] // narrower than any Dino window
    [InlineData(1280, 720, true, OnboardingMode.Paired, 30, 6, 44)] // Slice 750 P2: real Windows window sizes: a laptop screen and the test VM's work area
    [InlineData(1024, 700, true, OnboardingMode.Paired, 30, 6, 44)]
    public void The_language_steps_are_one_centred_column_on_a_tablet_only(double w, double h, bool windows, OnboardingMode mode, double heading, double gap, double height)
    {
        OnboardingShape shape = OnboardingLayout.LanguagesShape(w, h, windows, FoldScreen.None, null);

        Assert.Equal(mode, shape.Mode);
        Assert.Equal(heading, OnboardingLayout.LanguagesHeading(shape));
        Assert.Equal(gap, OnboardingLayout.LanguageGap(shape));
        Assert.Equal(height, OnboardingLayout.LanguageButtonHeight(shape));
        if (mode == OnboardingMode.Paired) { Assert.True(shape.LeftPane > 0); return; } // the paired page's left half is the picture
        Assert.Equal(mode == OnboardingMode.Split ? OnboardingLayout.Shape(w, h, windows, intro: false).LeftPane : 0, shape.LeftPane);
    }

    [Theory]
    [InlineData(1180, false, true)] // an iPad held upright shows the whole list in the middle of the page
    [InlineData(1180, true, true)]
    [InlineData(820, false, false)] // held sideways the column fills the height and the list scrolls inside it
    [InlineData(820, true, false)]
    public void A_tablet_centres_a_language_step_only_when_the_whole_list_fits(double height, bool foot, bool fits)
    {
        OnboardingShape shape = OnboardingLayout.LanguagesShape(height > 1000 ? 820 : 1180, height, windows: false, FoldScreen.None, null);

        Assert.Equal(fits, OnboardingLayout.LanguagesFit(height, shape, UiLanguage.Supported.Count, foot));
    }

    [Theory]
    [InlineData(393, 852, false, double.NaN, 56)]
    [InlineData(852, 393, false, 220, 50)]
    [InlineData(1180, 820, false, 220, 50)]
    [InlineData(1100, 760, true, 260, 52)]
    public void The_main_button_is_56_high_stacked_and_a_fixed_size_beside_the_panes(double w, double h, bool windows, double width, double height)
    {
        (double actualWidth, double actualHeight) = OnboardingLayout.ContinueSize(OnboardingLayout.Shape(w, h, windows, intro: false));
        Assert.Equal(width, actualWidth);
        Assert.Equal(height, actualHeight);
    }

    [Theory]
    [InlineData(393, 852, false, 1.0)]
    [InlineData(375, 667, false, 0.8)]
    [InlineData(852, 393, false, 0.8)]
    [InlineData(820, 1180, false, 1.15)]
    [InlineData(1180, 820, false, 1.6)]
    [InlineData(1100, 760, true, 1.4)]
    [InlineData(380, 700, true, 1.0)]
    [InlineData(380, 500, true, 0.8)]
    public void The_intro_picture_scales_as_drawn(double w, double h, bool windows, double scale) =>
        Assert.Equal(scale, OnboardingLayout.ArtScale(OnboardingLayout.Shape(w, h, windows, intro: true)));

    [Theory]
    [InlineData(1000, 20, 440)]
    [InlineData(393, 20, 353)]
    [InlineData(30, 20, 0)]
    public void The_centred_column_is_440_at_most(double width, double pad, double expected) =>
        Assert.Equal(expected, OnboardingLayout.CentredWidth(width, pad));

    [Fact]
    public void The_notify_panel_is_hidden_when_the_bell_has_no_room_instead_of_staying_an_empty_tinted_box()
    {
        // MAUI page code cannot run on Linux: a source check (Slice 750 part P).
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingNotifyPage.cs");
        Assert.Contains("_panel.IsVisible = shape.Paired || circle > 0;", page);
        Assert.Contains("_panel.MinimumHeightRequest = _panel.IsVisible ? free : 0;", page);
    }

    [Fact]
    public void The_voice_pages_skip_button_is_capped_beside_the_record_button()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/OnboardingVoicePage.cs");
        Assert.Contains("_skip.MaximumWidthRequest", page);
        Assert.Contains("_foot.SizeChanged += (_, _) => CapSkip();", page);
    }
}
