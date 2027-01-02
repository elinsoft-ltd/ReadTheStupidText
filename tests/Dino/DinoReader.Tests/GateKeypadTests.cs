using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 164: the gate's number pad and the store's author labels, moved out of their pages.
public class GateKeypadTests
{
    [Fact]
    public void Digits_append_up_to_the_limit()
    {
        string answer = string.Empty;
        answer = GateKeypad.Press(answer, "4");
        answer = GateKeypad.Press(answer, "7");
        answer = GateKeypad.Press(answer, "1");

        Assert.Equal("47", answer);
    }

    // Slice 807: the answers go up to 50, so the pad takes two digits.
    [Fact]
    public void The_largest_answer_fits_the_pad_and_uses_every_digit_it_allows()
    {
        string largest = GateChallenge.MaxAnswer.ToString(System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(GateKeypad.MaxAnswerDigits, largest.Length);
        Assert.Equal(largest, largest.Aggregate(string.Empty, (typed, digit) => GateKeypad.Press(typed, digit.ToString())));
    }

    [Fact]
    public void Backspace_removes_the_last_digit_and_is_safe_when_empty()
    {
        Assert.Equal("4", GateKeypad.Press("47", GateKeypad.BackspaceKey));
        Assert.Equal(string.Empty, GateKeypad.Press(string.Empty, GateKeypad.BackspaceKey));
    }

    [Fact]
    public void Ok_submits_and_leaves_the_answer()
    {
        Assert.True(GateKeypad.IsSubmit(GateKeypad.OkKey));
        Assert.False(GateKeypad.IsSubmit("5"));
        Assert.Equal("12", GateKeypad.Press("12", GateKeypad.OkKey));
    }

    [Fact]
    public void Label_is_the_name_when_free()
    {
        Assert.Equal("Ann", ChoiceLabels.Unique("Ann", ["Anyone"], "Cancel"));
    }

    [Fact]
    public void Label_gets_a_number_when_taken_or_reserved()
    {
        Assert.Equal("Anyone (2)", ChoiceLabels.Unique("Anyone", ["Anyone"], "Cancel"));
        Assert.Equal("Cancel (2)", ChoiceLabels.Unique("Cancel", ["Anyone"], "Cancel"));
        Assert.Equal("Ann (3)", ChoiceLabels.Unique("Ann", ["Ann", "Ann (2)"], "Cancel"));
    }

    [Fact]
    public void Caption_splits_around_the_key_word()
    {
        CaptionParts parts = CaptionParts.Split("With the mouse, or hold the Space bar.", "Space bar");
        Assert.Equal("With the mouse, or hold the ", parts.Before);
        Assert.Equal("Space bar", parts.Key);
        Assert.Equal(".", parts.After);
    }

    [Theory]
    [InlineData("o mantén pulsada la barra espaciadora.", "Barra espaciadora", "o mantén pulsada la ", "barra espaciadora", ".")]
    [InlineData("hold mellemrumstasten nede", "Mellemrumstast", "hold ", "mellemrumstasten", " nede")]
    [InlineData("スペースキーを押し続けます", "スペースキー", "", "スペースキー", "を押し続けます")]
    public void Caption_matches_the_key_ignoring_case_and_takes_the_captions_own_spelling(string caption, string key, string before, string cap, string after)
    {
        CaptionParts parts = CaptionParts.Split(caption, key);
        Assert.Equal(before, parts.Before);
        Assert.Equal(cap, parts.Key);
        Assert.Equal(after, parts.After);
    }

    [Fact]
    public void Caption_cuts_by_the_matched_length_when_the_caption_holds_an_ignorable_character()
    {
        CaptionParts parts = CaptionParts.Split("hold the Spa­ce bar now", "Space bar");
        Assert.Equal("hold the ", parts.Before);
        Assert.Equal("Spa­ce bar", parts.Key);
        Assert.Equal(" now", parts.After);
    }

    private static string[] RunsOf(string caption, string key) =>
        [.. CaptionParts.Split(caption, key).Runs().Select(run => string.Concat(run.Select(piece => piece.IsKey ? $"[{piece.Text}]" : piece.Text)))];

    [Fact]
    public void Runs_keep_the_word_order_and_the_key_in_its_place()
    {
        Assert.Equal(["Type", "the", "answer,", "then", "[Enter]"], RunsOf("Type the answer, then Enter", "Enter"));
    }

    [Fact]
    public void Runs_keep_punctuation_that_touches_the_key_beside_it_and_the_keys_own_space_inside_it()
    {
        Assert.Equal(["or", "hold", "the", "[Space bar]."], RunsOf("or hold the Space bar.", "Space bar"));
        Assert.Equal(["(", "[Enter]", ")"], RunsOf("( Enter )", "Enter"));
        Assert.Equal(["“[Enter]”", "بزن"], RunsOf("“Enter” بزن", "Enter"));
    }

    [Fact]
    public void Runs_may_break_beside_the_key_in_a_caption_written_without_spaces_and_add_no_gap_there()
    {
        Assert.Equal(["マウスで、または", "[スペースキー]", "を押し続けます。"], RunsOf("マウスで、またはスペースキーを押し続けます。", "スペースキー"));
        Assert.All(CaptionParts.Split("スペースキーを押し続けます", "スペースキー").Runs().SelectMany(run => run), piece => Assert.True(piece.Touching));
    }

    [Fact]
    public void Runs_mark_nothing_as_touching_when_the_translation_has_its_spaces()
    {
        Assert.All(CaptionParts.Split("Type the answer, then Enter.", "Enter").Runs().SelectMany(run => run), piece => Assert.False(piece.Touching));
    }

    [Fact]
    public void Runs_of_a_caption_without_the_key_are_one_plain_piece()
    {
        IReadOnlyList<IReadOnlyList<CaptionPiece>> runs = CaptionParts.Split("Tippe die Zahl", "Enter").Runs();
        Assert.Equal([new CaptionPiece("Tippe die Zahl", false)], runs.Single());
    }

    private static readonly CaptionRunSize[] WordsAndKey = [new(40, 20), new(60, 26), new(50, 20)];

    [Fact]
    public void Lines_that_fit_are_one_centred_line_with_each_run_centred_in_its_height()
    {
        CaptionLines lines = CaptionLines.Pack(WordsAndKey, 200, rightToLeft: false);
        Assert.Equal((150, 26), (lines.Width, lines.Height));
        Assert.Equal([new CaptionSpot(25, 3), new CaptionSpot(65, 0), new CaptionSpot(125, 3)], lines.Spots);
    }

    [Fact]
    public void Lines_break_before_the_run_that_does_not_fit_and_the_height_is_their_sum()
    {
        CaptionLines lines = CaptionLines.Pack(WordsAndKey, 120, rightToLeft: false);
        Assert.Equal((100, 46), (lines.Width, lines.Height));
        Assert.Equal([new CaptionSpot(10, 3), new CaptionSpot(50, 0), new CaptionSpot(35, 26)], lines.Spots);
    }

    [Fact]
    public void Lines_of_a_right_to_left_caption_start_at_the_right()
    {
        CaptionLines lines = CaptionLines.Pack(WordsAndKey, 120, rightToLeft: true);
        Assert.Equal(46, lines.Height);
        Assert.Equal([new CaptionSpot(70, 3), new CaptionSpot(10, 0), new CaptionSpot(35, 26)], lines.Spots);
    }

    [Fact]
    public void Lines_give_a_run_wider_than_the_width_its_own_line_sticking_out_evenly()
    {
        CaptionLines lines = CaptionLines.Pack([new(30, 20), new(120, 20), new(30, 20)], 100, rightToLeft: false);
        Assert.Equal((100, 60), (lines.Width, lines.Height));
        Assert.Equal(new CaptionSpot(-10, 20), lines.Spots[1]);
    }

    // The fault itself: an endless width was taken as none, one line per word, and the hint kept that height.
    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NaN)]
    [InlineData(0)]
    public void Lines_at_an_endless_or_unknown_width_are_one_line(double width)
    {
        CaptionLines lines = CaptionLines.Pack(WordsAndKey, width, rightToLeft: false);
        Assert.Equal((150, 26), (lines.Width, lines.Height));
        Assert.Equal(0, lines.Spots[0].X);
    }

    [Fact]
    public void Lines_after_a_narrow_pass_have_the_wide_height_and_a_rounded_width_never_breaks_one()
    {
        Assert.Equal(66, CaptionLines.Pack(WordsAndKey, 10, rightToLeft: false).Height);
        Assert.Equal(26, CaptionLines.Pack(WordsAndKey, 368, rightToLeft: false).Height);
        Assert.Equal(26, CaptionLines.Pack(WordsAndKey, 149.4, rightToLeft: false).Height);
        Assert.Equal((0, 0), (CaptionLines.Pack([], 100, false).Width, CaptionLines.Pack([], 100, false).Height));
    }

    // Slice 826 part D: the window gives a button of the passcode screen the focus by itself; Delete must still take a number back, and that Enter must not press the button.
    [Theory]
    [InlineData(true, false, true)] // the window gave the focus: Delete
    [InlineData(false, false, true)] // the window gave the focus: Enter is swallowed
    [InlineData(true, true, true)] // Tab took the person to a button: Delete still deletes
    [InlineData(false, true, false)] // Tab took the person to a button: Enter presses it
    public void On_the_passcode_screen_only_an_Enter_on_a_button_walked_to_is_the_buttons(bool erase, bool walkedThere, bool typing)
    {
        // focusIsTheUsers is always true on Windows, whoever moved the focus
        Assert.Equal(typing, GateKeypad.KeyIsForTyping(erase, passcode: true, buttonFocused: true, focusIsTheUsers: true, walkedThere));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void On_the_sum_both_keys_go_to_a_button_whose_focus_is_the_persons(bool erase)
    {
        Assert.False(GateKeypad.KeyIsForTyping(erase, passcode: false, buttonFocused: true, focusIsTheUsers: true, walkedThere: false));
        Assert.True(GateKeypad.KeyIsForTyping(erase, passcode: false, buttonFocused: true, focusIsTheUsers: false, walkedThere: false));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void With_no_button_focused_the_keys_are_for_typing(bool erase, bool passcode)
    {
        Assert.True(GateKeypad.KeyIsForTyping(erase, passcode, buttonFocused: false, focusIsTheUsers: true, walkedThere: true));
    }

    [Theory]
    [InlineData("Tippe die Zahl", "Enter")]
    [InlineData("Anything", "")]
    public void Caption_without_the_key_word_comes_back_whole(string caption, string key)
    {
        CaptionParts parts = CaptionParts.Split(caption, key);
        Assert.Equal(caption, parts.Before);
        Assert.Equal(string.Empty, parts.Key);
        Assert.Equal(string.Empty, parts.After);
    }
}
