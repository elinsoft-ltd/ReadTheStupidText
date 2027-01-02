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
    private static readonly string Ways = SourceText.Read(App + "GatePage.Ways.cs");
    private static readonly string Keys =SourceText.Read(App + "GatePage.Keys.cs");
    private static readonly string Xaml = SourceText.Read(App + "GatePage.xaml");

    [Theory]
    [InlineData("_counts.Passed(method)", "Opened")]
    [InlineData("_counts.WrongAnswer(LockDoor.Sum)", "Submit")]
    [InlineData("_counts.WrongAnswer(LockDoor.Passcode)", "ShowPasscodeAnswer")]
    [InlineData("_counts.Left()", "Leave")]
    [InlineData("_wayCounts.LeftTheLock()", "Leave")]
    [InlineData("_wayCounts.FaceFailed()", "FaceAnswered")]
    [InlineData("_wayCounts.Chose(door)", "OpenDoor")]
    [InlineData("_wayCounts.ForgotPressed()", "ForgotPasscode")]
    [InlineData("_wayCounts.ForgotProven(method)", "Proven")]
    [InlineData("_wayCounts.ForgotCancelled()", "ProveByPhoneAsync")]
    public void Each_count_is_sent_from_one_place(string count, string method)
    {
        Assert.Single(Regex.Matches(Page + Ways, Regex.Escape(count)));
        Assert.Contains(count, SourceText.BodyOf(Page + Ways, method));
    }

    // Slice 826 D3, D6: each way opens the lock through the one place that counts it, with its own name.
    [Fact]
    public void Each_way_opens_the_lock_with_its_own_name()
    {
        Assert.Contains("Proven(LockDoor.Sum);", SourceText.BodyOf(Page, "Submit"));
        Assert.Contains("Opened(LockDoor.Face);", SourceText.BodyOf(Ways, "FaceAnswered"));
        Assert.Contains("Opened(LockDoor.Passcode);", SourceText.BodyOf(Ways, "ShowPasscodeAnswer"));
        Assert.Contains("Proven(LockDoor.PhoneCode);", SourceText.BodyOf(Ways, "PhoneCodeAnswered"));
        Assert.Single(Regex.Matches(Page + Ways, @"CloseAsync\(true\)"));
        Assert.Contains("CloseAsync(true)", SourceText.BodyOf(Ways, "Opened"));
    }

    // Slice 826 D2, D5: with nothing saved the gate is the one before this slice.
    [Fact]
    public void Nothing_saved_shows_the_hold_and_the_sum_as_before()
    {
        Assert.Contains("page.UseWays(LockWaysStore.Read());", SourceText.BodyOf(SourceText.Read(App + "GrownUpGate.cs"), "RequestAsync"));
        Assert.Matches(@"if \(ways is null\)\s+\{\s+return;\s+\}", SourceText.BodyOf(Ways, "UseWays"));
        Assert.Contains("if (_ways is { } ways && !_prepared)", SourceText.BodyOf(Ways, "StartWays"));
        Assert.Contains("if (_flow is null ||", SourceText.BodyOf(Ways, "PlaceWay"));
        Assert.Contains("AutomationId=\"GateHoldRing\"", Xaml);
        Assert.Contains("AutomationId=\"GateCardHoldRing\"", Xaml);
    }

    // Slice 826: an answer that comes after the gate closed, or for a way that is not asked any more, opens nothing.
    [Theory]
    [InlineData("PrepareAsync", "if (_closing)")]
    [InlineData("AskPhoneAsync", "if (_closing)")]
    [InlineData("ProveByPhoneAsync", "if (_closing || !_flow!.Forgot)")]
    [InlineData("MakeNewPasscodeAsync", "if (_closing)")]
    [InlineData("CheckPasscodeAsync", "if (_closing || _flow is not { Door: LockDoor.Passcode })")]
    public void A_late_answer_is_looked_at_only_while_the_gate_still_asks_for_it(string method, string guard)
    {
        string body = SourceText.BodyOf(Ways, method);
        int answer = body.LastIndexOf("await ", body.LastIndexOf(guard, StringComparison.Ordinal), StringComparison.Ordinal);

        Assert.True(answer > 0, $"{method} checks the gate before its answer came");
    }

    [Fact]
    public void The_app_closing_the_gate_takes_the_new_passcode_page_away_first()
    {
        string close = SourceText.BodyOf(Page, "CloseAsync");

        Assert.True(close.IndexOf("await CloseMakingAsync();", StringComparison.Ordinal) < close.IndexOf("Navigation.PopModalAsync()", StringComparison.Ordinal));
        string dismiss = SourceText.BodyOf(SourceText.Read(App + "Lock/PasscodeMakePage.cs"), "DismissAsync");
        Assert.Contains("TrySetResult(PasscodeMakeResult.Left)", dismiss);
        Assert.DoesNotContain("PasscodeUsageCounter", dismiss);
    }

    // Slice 826 D7: every button of the ways is a real button named by its words; the dots and the words drawn over a button are no second element.
    [Fact]
    public void A_screen_reader_finds_every_way_as_a_named_button()
    {
        string views = SourceText.Read(App + "Lock/LockWayViews.cs");

        Assert.Contains("SemanticProperties.SetDescription(button, text);", SourceText.BodyOf(views, "Face"));
        Assert.Contains("SemanticProperties.SetDescription(button, said);", SourceText.BodyOf(views, "Disc"));
        Assert.Contains("SetIsInAccessibleTree(view, false)", SourceText.BodyOf(views, "Silent"));
        Assert.Contains("PasscodeTypedSaid(_typing.Typed)", SourceText.Read(App + "Lock/PasscodeEnterView.cs"));
        Assert.Contains("ReadOut(SpokenTitle(door));", SourceText.BodyOf(Ways, "ShowDoor"));
    }

    // An open box is never given up on by the page, however long it stays silent: no press counts it as failed. "Back to my books" leaves, and the next open asks again.
    [Fact]
    public void A_box_that_has_not_answered_is_not_counted_as_failed()
    {
        Assert.Contains("if (_closing || _flow is null || _asking)", SourceText.BodyOf(Ways, "ForgotPasscode"));
        Assert.Contains("LockWayViews.Disc(icon, said, look, Ask)", SourceText.BodyOf(Ways, "AskScreen"));
        Assert.DoesNotContain("DeviceUnlockResult.Error", Ways);
    }

    // The 30-second wait stops only the keys:the other ways and "Forgot the passcode?" are not part of the pad that is switched off.
    [Fact]
    public void The_wait_switches_off_the_pad_and_nothing_else()
    {
        string view = SourceText.Read(App + "Lock/PasscodeEnterView.cs");

        Assert.Single(Regex.Matches(view, @"\.IsEnabled = "));
        Assert.Contains("_pad.IsEnabled = _typing.SecondsLeft == 0;", view);
        Assert.DoesNotContain("IsEnabled", Ways);
    }

    // Slice 818 kept: a digit, Delete and Space go to the lock, and Enter belongs to a button the user went to.
    [Fact]
    public void The_keyboard_types_the_passcode_and_leaves_a_focused_button_alone()
    {
        Assert.Contains("return PressPasscodeKey(key);", SourceText.BodyOf(Page, "PressAnswerKey"));
        Assert.Contains("|| AnyWayFocused()", Page);
        Assert.Contains("AnyWayFocused())", SourceText.BodyOf(Page, "StartKeyHold"));
        Assert.Contains("KeepOffTheTabOrder(key);", SourceText.BodyOf(Ways, "PasscodeScreen"));
    }

    // Slice 826: an instant face match closes the gate while it is still being pushed, and a pop then leaves the sheet on the screen.
    [Fact]
    public void The_gate_is_popped_only_after_its_push_has_ended()
    {
        string request = SourceText.BodyOf(SourceText.Read(App + "GrownUpGate.cs"), "RequestAsync");

        Assert.Contains("await page.Pushed.PushAsync(() => navigation.PushModalAsync(page, animated: false));", request);
        Assert.Contains("await Pushed.PopAsync(() => Navigation.PopModalAsync());", SourceText.BodyOf(Page, "CloseAsync"));
        Assert.Single(Regex.Matches(Page + Ways, @"Navigation\.PopModalAsync\("));
    }

    // Slice 826: the window moves the focus to a button of a rebuilt screen by itself; only the keyboard's own move gives a button the Enter of the passcode screen.
    [Fact]
    public void The_passcode_screens_keys_ask_the_focus_rule_and_each_screen_starts_anew()
    {
        Assert.Contains("AnswerKeyApplies(erase: true) && PressAnswerKey(BackspaceKey)", Page);
        Assert.Contains("AnswerKeyApplies(erase: false) && PressAnswerKey(OkKey)", Page);
        Assert.Contains("GateKeypad.KeyIsForTyping(erase, PasscodeShown, AnyButtonFocused(), DesktopTips.IsWindows || _focusMovedByUser, _focusWalked)", Page);
        Assert.Contains("_focusWalked |= e.FocusState == Microsoft.UI.Xaml.FocusState.Keyboard;", SourceText.BodyOf(Page, "OnGettingFocus"));
        Assert.Contains("_focusMovedByUser = _focusWalked = true;", SourceText.BodyOf(Keys, "OnNativeKey"));
        Assert.Contains("_focusWalked = false;", SourceText.BodyOf(Page, "OnAppearing"));
        Assert.Contains("_focusWalked = false;", SourceText.BodyOf(Ways, "ShowDoor"));
    }

    // The boards LockFace, LockFaceNo and PassEnter: the icon and the words stand together in the button's middle, on every width.
    [Fact]
    public void A_ways_icon_and_words_stand_together_in_the_buttons_middle()
    {
        string face = SourceText.BodyOf(SourceText.Read(App + "Lock/LockWayViews.cs"), "Face");

        Assert.Contains("MaximumWidthRequest = room", face);
        Assert.Contains("HorizontalOptions = LayoutOptions.Center, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto)]", face);
        Assert.DoesNotContain("GridLength.Star", face);
        Assert.DoesNotContain("LayoutOptions.Fill", face);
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
        string[] closed = [string.Empty, "method", "door", "LockDoor.Sum", "LockDoor.Passcode"]; // Slice 826: the way, a closed word, or nothing
        Assert.All(Regex.Matches(Page + Ways, @"_(?:wayC|c)ounts\.\w+\(([^)]*)\)").AsEnumerable(), call => Assert.Contains(call.Groups[1].Value, closed));
        Assert.All(Regex.Matches(Ways, @"TraceWays\([^;]*").AsEnumerable(), call => Assert.DoesNotMatch("numbers|ready|digit|_typing", call.Value));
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
