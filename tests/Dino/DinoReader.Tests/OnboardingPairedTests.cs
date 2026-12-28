using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 701 part E: the setup steps on Windows (boards win_O1-O6) and on an open foldable (duo_O1-O6), the picture on the left and the step on the right.</summary>
public class OnboardingPairedTests
{
    private static readonly FoldScreen DuoOpen = new(FoldDevice.Duo, true);

    private static OnboardingShape Windows(double width, double height) => OnboardingLayout.LanguagesShape(width, height, windows: true, FoldScreen.None, null);

    private static OnboardingShape Open(FoldDevice device, double width, double height, FoldGutter fold) =>
        OnboardingLayout.LanguagesShape(width, height, windows: false, new FoldScreen(device, true), fold);

    [Theory]
    [InlineData(1280, 768, 720, 560, false)] // the boards, less the title bar
    [InlineData(1920, 1000, 1360, 560, false)]
    [InlineData(1100, 728, 550, 550, false)] // the window Dino opens with
    [InlineData(800, 528, 400, 400, true)] // the smallest window
    [InlineData(760, 528, 360, 400, true)]
    public void A_windows_step_is_560_wide_or_half_a_smaller_window_beside_its_picture(double width, double height, double picture, double step, bool compact)
    {
        OnboardingShape shape = Windows(width, height);

        Assert.Equal(OnboardingMode.Paired, shape.Mode);
        Assert.Equal(OnboardingFamily.Windows, shape.Family);
        Assert.Equal(picture, shape.LeftPane);
        Assert.Equal(0, shape.Gap);
        Assert.Equal(step, shape.StepPane);
        Assert.Equal(compact, shape.Compact);
    }

    [Theory]
    [InlineData(FoldDevice.Duo, 867, 613, 433.5, 0)]
    [InlineData(FoldDevice.Duo, 900, 613, 450, 34)] // a hinge with a width: nothing stands on it
    [InlineData(FoldDevice.Fold8, 857, 643, 428.5, 0)]
    [InlineData(FoldDevice.Fold8Ultra, 800, 800, 400, 0)]
    public void An_open_foldable_has_the_picture_on_one_page_the_step_on_the_other_and_nothing_on_the_fold(FoldDevice device, double width, double height, double foldX, double foldWidth)
    {
        var fold = new FoldGutter(foldX, foldWidth);
        OnboardingShape shape = Open(device, width, height, fold);

        Assert.True(shape.Paired);
        Assert.True(shape.Compact);
        Assert.Equal(foldX - (foldWidth / 2), shape.LeftPane, 3);
        Assert.Equal(foldWidth, shape.Gap, 3);
        Assert.Equal(width, shape.LeftPane + shape.Gap + shape.StepPane, 3);
    }

    [Theory]
    [InlineData(375, 667, OnboardingMode.Stack)]
    [InlineData(412, 915, OnboardingMode.Stack)]
    [InlineData(852, 393, OnboardingMode.Split)]
    [InlineData(834, 1194, OnboardingMode.Centred)]
    [InlineData(1194, 834, OnboardingMode.Centred)]
    public void Phones_and_tablets_are_never_paired(double width, double height, OnboardingMode mode) =>
        Assert.Equal(mode, OnboardingLayout.LanguagesShape(width, height, windows: false, FoldScreen.None, null).Mode);

    [Fact]
    public void A_closed_foldable_and_half_of_an_open_one_are_the_phone_page()
    {
        Assert.Equal(OnboardingMode.Stack, OnboardingLayout.LanguagesShape(433, 613, windows: false, new FoldScreen(FoldDevice.Duo, false), null).Mode);
        Assert.Equal(OnboardingMode.Stack, OnboardingLayout.LanguagesShape(433, 613, windows: false, DuoOpen, new FoldGutter(216, 0)).Mode);
    }

    [Theory]
    [InlineData(0, 433.5)]
    [InlineData(84, 349.5)] // a side safe area: the page's content starts after it, the fold does not move
    [InlineData(600, 0)]
    public void The_picture_ends_at_the_fold_also_beside_a_safe_area(double inset, double column) =>
        Assert.Equal(column, OnboardingLayout.PairedPictureColumn(Open(FoldDevice.Duo, 867, 613, new FoldGutter(433.5, 0)), inset), 3);

    [Theory]
    [InlineData(false, 0, true)] // the logo beside a language step
    [InlineData(true, 0, true)] // the notifications panel fills its pane
    [InlineData(true, 16, false)] // the listen and voice pictures: a card, its words panel at the bottom
    public void Only_a_pane_that_fills_its_side_reaches_the_bottom_edge(bool rightIsPicture, double pictureMargin, bool reaches) =>
        Assert.Equal(reaches, OnboardingLayout.PairedPaneReachesBottom(rightIsPicture, pictureMargin));

    [Fact]
    public void The_shell_frees_the_bottom_edge_of_the_pane_by_that_rule() =>
        Assert.Contains("if (paired && OnboardingLayout.PairedPaneReachesBottom(RightIsPicture, PictureMargin))", Source("OnboardingShell.Edges.cs"));

    [Fact]
    public void The_windows_sizes_are_the_boards()
    {
        OnboardingShape shape = Windows(1280, 768);

        Assert.Equal(30, OnboardingLayout.LanguagesHeading(shape));
        Assert.Equal(44, OnboardingLayout.LanguageButtonHeight(shape));
        Assert.Equal(6, OnboardingLayout.LanguageGap(shape));
        Assert.Equal(2, OnboardingLayout.LanguageColumns(shape));
        Assert.Equal(2, OnboardingLayout.LanguageColumns(shape, stories: true));
        Assert.Equal(new LanguageTile(26, 15, 12, 10), OnboardingLayout.LanguageTileOf(shape, stories: true));
        Assert.Equal(new PairedSizes(48, 40, 36, 18, 18, 96, 40, 16), OnboardingLayout.PairedSizesOf(shape));
        Assert.Equal(new LogoSizes(213, 28, 32, 14), OnboardingLayout.LogoSizesOf(shape, stories: false));
        Assert.Equal(double.NaN, OnboardingLayout.ContinueSize(shape).Width);
        Assert.Equal(56, OnboardingLayout.ContinueSize(shape).Height);
    }

    [Fact]
    public void The_duo_sizes_are_the_boards()
    {
        OnboardingShape shape = Open(FoldDevice.Duo, 867, 613, new FoldGutter(433.5, 0));

        Assert.Equal(24, OnboardingLayout.LanguagesHeading(shape));
        Assert.Equal(44, OnboardingLayout.LanguageButtonHeight(shape));
        Assert.Equal(6, OnboardingLayout.LanguageGap(shape));
        Assert.Equal(2, OnboardingLayout.LanguageColumns(shape));
        Assert.Equal(3, OnboardingLayout.LanguageColumns(shape, stories: true));
        Assert.Equal(new LanguageTile(26, 15, 12, 10), OnboardingLayout.LanguageTileOf(shape, stories: false));
        Assert.Equal(new LanguageTile(22, 14, 8, 6), OnboardingLayout.LanguageTileOf(shape, stories: true));
        Assert.Equal(new PairedSizes(22, 32, 20, 14, 16, 84, 35, 14), OnboardingLayout.PairedSizesOf(shape));
        Assert.Equal(new LogoSizes(150, 24, 26, 12), OnboardingLayout.LogoSizesOf(shape, stories: false));
        Assert.Equal(new LogoSizes(160, 24, 28, 14), OnboardingLayout.LogoSizesOf(shape, stories: true));
    }

    [Fact]
    public void A_narrow_page_keeps_the_story_languages_in_two_columns() =>
        Assert.Equal(2, OnboardingLayout.LanguageColumns(Open(FoldDevice.Fold8Ultra, 800, 800, new FoldGutter(400, 0)), stories: true));

    [Theory]
    [InlineData(375, 667, 26, 16)]
    [InlineData(412, 915, 28, 16)]
    [InlineData(834, 1194, 28, 17)]
    public void The_language_buttons_of_phones_and_tablets_keep_their_sizes(double width, double height, double flag, double name) =>
        Assert.Equal(new LanguageTile(flag, name, 12, 10), OnboardingLayout.LanguageTileOf(OnboardingLayout.LanguagesShape(width, height, windows: false, FoldScreen.None, null), stories: true));

    [Theory]
    [InlineData(FoldDevice.None, true, false, false, OnboardingDevice.Phone)]
    [InlineData(FoldDevice.None, false, true, true, OnboardingDevice.Ipad)]
    [InlineData(FoldDevice.None, false, true, false, OnboardingDevice.Tablet)]
    [InlineData(FoldDevice.None, false, false, false, OnboardingDevice.Computer)]
    [InlineData(FoldDevice.Duo, false, true, false, OnboardingDevice.Phone)] // Android calls an open foldable a tablet
    public void The_voice_stays_on_this_phone_ipad_tablet_or_computer(FoldDevice device, bool phone, bool tablet, bool ios, OnboardingDevice expected) =>
        Assert.Equal(expected, OnboardingLayout.DeviceOf(device == FoldDevice.None ? FoldScreen.None : new FoldScreen(device, true), phone, tablet, ios));

    // Windows has no push, so its setup is four steps and the voice step is the last; a phone, also an open one, asks about new books after it.
    [Theory]
    [InlineData(false, 4)]
    [InlineData(true, 5)]
    public void Every_step_of_the_path_is_counted_with_and_without_the_notifications_step(bool push, int count)
    {
        List<string> names = [];
        for (OnboardingStep? step = OnboardingStep.Language; step is { } now; step = OnboardingFlow.After(now, push))
        {
            names.Add(OnboardingFlow.NameOf(now));
        }

        Assert.Equal(count, OnboardingFlow.Count(push));
        Assert.Equal(IntroSteps.Onboarding.Take(count), names);
    }

    // intro_step is sent where a step is left, so the arrangement of the page can never keep one from being counted: the shell and the paired parts hold no step, no count and no way on.
    [Fact]
    public void The_paired_page_only_places_views_and_every_step_still_sends_its_count()
    {
        string left = Source("FirstRunPage.xaml.cs") + Source("OnboardingSteps.Languages.cs") + Source("OnboardingSteps.Route.cs");
        foreach (OnboardingStep step in Enum.GetValues<OnboardingStep>())
        {
            Assert.Matches($@"StepDone\([^;]*OnboardingStep\.{step}\b", left);
        }

        Assert.DoesNotContain("Paired", Source("OnboardingSteps.Route.cs"));
        foreach (string file in new[] { "OnboardingShell.Paired.cs", "OnboardingPairedParts.cs" })
        {
            Assert.DoesNotMatch(new Regex("OnboardingUsage|OnboardingRoute|UiUsage|Clicked"), Source(file));
        }
    }

    [Fact]
    public void The_listen_step_explains_the_flags_only_when_the_picture_has_them()
    {
        string listen = Source("OnboardingListenPage.cs");

        Assert.Contains("BuildExplainer(languages.Count > 1)", listen);
        Assert.Contains("flags ? [follow, speaker, change] : [follow, speaker]", listen);
    }

    // Hindi and Korean need the bundled Noto: a label's font follows its own text, set together with the text.
    [Theory]
    [InlineData("OnboardingNotifyPage.cs", "_note.FontFamily = DinoFonts.ForText(note, DinoFonts.Ui);")]
    [InlineData("OnboardingNotifyPage.cs", "FontFamily = DinoFonts.ForText(text, DinoFonts.Ui),")]
    [InlineData("OnboardingVoicePage.cs", "_privacy.FontFamily = DinoFonts.ForText(_privacy.Text, DinoFonts.Ui);")]
    [InlineData("OnboardingSteps.Languages.cs", "_body.FontFamily = DinoFonts.ForText(_body.Text, DinoFonts.Ui);")]
    [InlineData("OnboardingSteps.Languages.cs", "FontFamily = DinoFonts.ForText(text, DinoFonts.Ui), LineHeight = 1.2")]
    public void An_onboarding_label_takes_the_font_of_its_own_script(string file, string line)
    {
        Assert.Contains(line, Source(file));
        Assert.DoesNotContain("FontFamily = DinoFonts.Ui,", Source(file));
    }

    private static string Source(string file) => File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", file));
}
