using System.Text.RegularExpressions;

namespace DinoReader.Tests;

/// <summary>
/// Slice 774 B1, B3 and B4: how the grown-ups' gate page is wired (the pure rules are in <see cref="GateLayoutTests"/>, <see cref="GateKeypadTests"/> and <see cref="UiUsageGateCountsTests"/>). The page is MAUI code this test project does not
/// build, so its source is read. The class name starts with <c>UiUsage</c> so the test map runs it with the other source scanners.
/// </summary>
public sealed class UiUsageGatePageTests
{
    private const string App = "src/Dino/DinoReader.App/";
    private static readonly string Page = SourceText.Read(App + "GatePage.xaml.cs");
    private static readonly string Keys = SourceText.Read(App + "GatePage.Keys.cs");
    private static readonly string Xaml = SourceText.Read(App + "GatePage.xaml");

    [Theory]
    [InlineData("_counts.Passed()", "Submit")]
    [InlineData("_counts.WrongAnswer()", "Submit")]
    [InlineData("_counts.Left()", "Leave")]
    public void Each_count_is_sent_from_one_place(string count, string method)
    {
        Assert.Single(Regex.Matches(Page, Regex.Escape(count)));
        Assert.Contains(count, SourceText.BodyOf(Page, method));
    }

    [Fact]
    public void The_three_ways_out_count_as_left_and_a_gate_the_app_closes_does_not()
    {
        Assert.Contains("Leave();", SourceText.BodyOf(Page, "OnBackButtonPressed"));
        Assert.Contains("Leave();", SourceText.BodyOf(Page, "OnBackClicked"));
        Assert.Matches(@"case DinoKeyAction\.Back:\s+Leave\(\);", Page);
        Assert.Equal(3, Regex.Matches(Page, @"(?<!void )\bLeave\(\);").Count);
        Assert.Contains("public Task DismissAsync() => CloseAsync(false);", Page);
        Assert.DoesNotContain("_counts", SourceText.BodyOf(Page, "CloseAsync"));
    }

    [Fact]
    public void No_count_carries_what_was_asked_or_typed()
    {
        Assert.All(Regex.Matches(Page, @"_counts\.\w+\(([^)]*)\)").AsEnumerable(), call => Assert.Equal(string.Empty, call.Groups[1].Value));
        Assert.All(Regex.Matches(Page + Keys, @"UiUsage\.\w+\([^;]*").AsEnumerable(), call => Assert.DoesNotContain("_answer", call.Value));
        Assert.All(Regex.Matches(Page + Keys, @"TestHookLog\.Write\([^;]*|TraceHold\([^;]*").AsEnumerable(), call => Assert.DoesNotContain("_answer", call.Value));
    }

    [Fact]
    public void The_sum_is_shown_and_the_sentence_is_read_out()
    {
        Assert.Contains("QuestionText() => AppResources.GateQuestion(_challenge.Left, _challenge.Right)", Page);
        string show = SourceText.BodyOf(Page, "ShowQuestion");
        Assert.Contains("string sum = AppResources.GateSum(_challenge.Left, _challenge.Right);", show);
        Assert.Contains("string spoken = QuestionText();", show);
        Assert.Contains("foreach (Label question in new[] { SheetQuestion, CardQuestion })", show);
        Assert.Contains("question.Text = sum;", show);
        Assert.Contains("SemanticProperties.SetDescription(question, spoken);", show);
        Assert.Contains("ReadOut(QuestionText());", SourceText.BodyOf(Page, "ShowQuestionStep"));
        Assert.Contains("ReadOut($\"{AppResources.Gate_NotQuite} {QuestionText()}\");", SourceText.BodyOf(Page, "Submit"));
        Assert.Equal(2, Regex.Matches(Xaml, "AutomationId=\"GateQuestion\"").Count);
    }

    [Fact]
    public void A_wrong_answer_clears_the_field_says_so_and_asks_again()
    {
        string submit = SourceText.BodyOf(Page, "Submit");
        Assert.Matches(@"_answer = string\.Empty;\s+ShowMessage\(AppResources\.Gate_NotQuite\);\s+ShowQuestion\(\);", submit);
    }

    [Fact]
    public void The_pad_and_the_field_show_the_languages_digits_and_OK_waits_for_one()
    {
        Assert.Contains("Text = NativeDigits.Shown(key, AppResources.BackCover_Digits)", SourceText.BodyOf(Page, "MakeDigitKey"));
        string answer = SourceText.BodyOf(Page, "ShowAnswer");
        Assert.Contains("NativeDigits.Shown(_answer, AppResources.BackCover_Digits)", answer);
        Assert.Contains("ShowOk(SheetPad, _answer.Length > 0);", answer);
        Assert.Contains("ShowOk(CardPad, _answer.Length > 0);", answer);
        Assert.Contains("ok.IsEnabled = on;", SourceText.BodyOf(Page, "ShowOk"));
        Assert.Contains("PadKeys = [\"1\", \"2\", \"3\", \"4\", \"5\", \"6\", \"7\", \"8\", \"9\", \"0\", BackspaceKey, OkKey]", Page);
    }

    [Fact]
    public void The_six_answers_to_choose_from_are_gone()
    {
        foreach (string gone in new[] { "AnswerChoices", "FillAnswerKeys", "MakeAnswerKey", "Gate_SumQuestion", "Gate_WhatIs", "Gate_TypeOrClickWindows", "Common_Cancel" })
        {
            Assert.DoesNotContain(gone, Page + Xaml);
        }
    }

    [Fact]
    public void Back_to_my_books_is_at_the_foot_of_both_steps_on_the_sheet_and_the_card()
    {
        Assert.Equal(2, Regex.Matches(Xaml, @"Text=""\{x:Static res:AppResources\.Gate_BackToMyBooks\}""").Count);
        Assert.DoesNotMatch(@"(BackButton|BackHost|CardBack|CardBackHost)\.IsVisible", Page); // no step hides it
    }

    // Slice 818: the hold step's ScrollView measures with an endless width, which a wrapping FlexLayout takes as none: one line per word. The heights are GateKeypadTests (CaptionLines); this is the wiring.
    [Fact]
    public void The_caption_is_as_high_as_its_lines_and_the_cards_content_has_a_width()
    {
        string hint = SourceText.Read(App + "CaptionHint.cs");
        Assert.DoesNotContain("new FlexLayout", hint);
        Assert.DoesNotContain("FlexLayout _", hint);
        Assert.Contains("return new Size(lines.Width, lines.Height);", hint);
        Assert.Contains("CaptionLines.Pack(", hint);
        Assert.Matches(@"Card\.Padding = [^;]+;\s+(//[^\n]*\s+)*CardGrid\.WidthRequest = Math\.Max\(0, \(_shape\?\.CardWidth \?\? 0\) - Card\.Padding\.HorizontalThickness\);", SourceText.BodyOf(Page, "PlaceCardBody"));
    }

    // Slice 818: the key is its own bordered cap in a wrapping sentence, never a filled text span (which Windows drew away from its word in a right-to-left line).
    [Fact]
    public void The_keys_cap_is_its_own_bordered_element_and_the_touch_hint_stays_plain_text()
    {
        string hint = SourceText.Read(App + "CaptionHint.cs");
        Assert.Matches(@"<local:CaptionHint x:Name=""CardHoldHint""", Xaml);
        Assert.Matches(@"<local:CaptionHint x:Name=""CardTypeHint""", Xaml);
        Assert.DoesNotContain("FormattedText", Page);
        Assert.DoesNotContain("BackgroundColor = KeyCapFill", Page);
        Assert.Contains("new Border", hint);
        Assert.Contains("SemanticProperties.SetDescription(this, _caption)", hint);
        Assert.Contains("CardHoldHint.ShowPlain(AppResources.Gate_KeepHolding);", SourceText.BodyOf(Page, "ShowCardStep"));
    }

    // A screen reader or switch control: one ordinary button in place of the hold, decided once for every platform.
    [Fact]
    public void With_a_screen_reader_or_switch_control_the_hold_is_one_button_on_every_platform()
    {
        string alternative = SourceText.BodyOf(Page, "ShowHoldAlternative");
        Assert.Contains("ContinueButton.IsVisible = screenReaderOn;", alternative);
        Assert.Contains("CardContinue.IsVisible = screenReaderOn;", alternative);
        Assert.Contains("HoldRingHost.IsVisible = !screenReaderOn;", alternative);
        Assert.Contains("CardRingHost.IsVisible = !screenReaderOn;", alternative);
        Assert.DoesNotContain("#if", alternative);

        string reader = SourceText.Read(App + "ScreenReader.cs");
        Assert.Contains("manager.IsTouchExplorationEnabled || IsSwitchAccessOn(manager)", reader); // TalkBack, Switch Access
        Assert.Contains("\"com.google.android.accessibility.switchaccess/\"", reader); // Google's Switch Access
        Assert.Contains("\"com.samsung.accessibility/.universalswitch.UniversalSwitchService\"", reader); // Samsung's Universal Switch, short form
        Assert.Contains("\"com.samsung.accessibility/com.samsung.accessibility.universalswitch.UniversalSwitchService\"", reader); // and full form
        Assert.DoesNotContain("\"com.samsung.accessibility/\"", reader); // the package alone also holds the Assistant menu
        Assert.DoesNotContain("AssistantMenu", reader);
        Assert.Contains("UniversalSwitchServices.Contains(id, StringComparer.Ordinal)", reader);
        Assert.Contains("UIAccessibility.IsVoiceOverRunning || UIAccessibility.IsSwitchControlRunning", reader);
        Assert.Contains("IsScreenReaderFlagSet() || IsNarratorRunning()", reader); // NVDA and JAWS, Narrator
    }

    // A keyboard on a tablet goes the same way as the Windows window's keys: the typed character, the key map, the page's one handler.
    [Fact]
    public void A_tablets_keyboard_types_deletes_and_confirms_through_the_key_map()
    {
        Assert.Equal(2, Regex.Matches(Keys, @"DinoKeyMap\.DigitKeyOf\(").Count); // Android and iOS
        Assert.Equal(2, Regex.Matches(Keys, @"=> DinoKey\.Backspace,").Count);
        Assert.Equal(2, Regex.Matches(Keys, @"=> DinoKey\.Enter,").Count);
        Assert.Contains("DinoKeyMap.Resolve(key, DinoScreen.Gate", Keys);
        Assert.Contains("TakeKeyboard();", SourceText.BodyOf(Page, "ShowQuestionStep"));
        Assert.Contains("ReleaseKeyboard();", SourceText.BodyOf(Page, "OnDisappearing"));
        Assert.Contains("DinoKeyMap.DigitKeyOf(e.Character)", SourceText.Read(App + "Platforms/Windows/DinoKeyboard.cs"));
    }

    [Fact]
    public void The_hold_step_never_scrolls_and_the_question_step_does()
    {
        Assert.Matches(@"x:Name=""SheetScroll"" Orientation=""Neither""", Xaml);
        Assert.Matches(@"x:Name=""CardScroll"" Orientation=""Neither""", Xaml);
        Assert.Contains("SheetScroll.Orientation = ScrollOrientation.Vertical;", SourceText.BodyOf(Page, "ShowQuestionStep"));
    }

    [Fact]
    public void The_sum_is_left_to_right_in_every_language_and_the_message_takes_its_direction_from_its_text()
    {
        Assert.Equal(2, Regex.Matches(Xaml, @"AutomationId=""GateQuestion"" FlowDirection=""LeftToRight""").Count);
        Assert.DoesNotMatch(@"(Sheet|Card)Question\.FlowDirection", Page);
        Assert.Matches(@"SheetMessage\.FlowDirection = CardMessage\.FlowDirection = UiFlow\.ForText\(message\)", SourceText.BodyOf(Page, "ShowMessage"));
    }

    [Fact]
    public void The_gates_words_are_fitted_with_the_layout_rule_at_the_systems_text_size()
    {
        string fit = SourceText.BodyOf(Page, "FitWords");
        Assert.Contains("double scale = TextScale();", fit);
        Assert.Contains("GateLayout.LineSize(CardQuestion.Text", fit);
        Assert.Contains("FitWords();", SourceText.BodyOf(Page, "ShowQuestion"));
        Assert.Contains("FitWords();", SourceText.BodyOf(Page, "ApplyCrease")); // run on every size
    }
}
