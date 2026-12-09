using DinoReader.Core;

namespace DinoReader.Tests;

public class StoryTranslationTests
{
    private static SplitSegment Piece(string text, int start, int end, string? character = null, SegmentKind kind = SegmentKind.Quote) =>
        new(new Segment(kind, text, start, end, character), start + 1);

    private static Task<string> Upper(string text, CancellationToken ct) => Task.FromResult(text.ToUpperInvariant());

    [Fact]
    public async Task A_translated_piece_keeps_its_character_kind_and_source_range()
    {
        SplitSegment[] pieces = [Piece("hello", 10, 17, "Peter"), Piece("then he left.", 18, 31, null, SegmentKind.Narration)];

        var result = await StoryTranslation.TranslateAsync(pieces, Upper, CancellationToken.None);

        Assert.Equal(new[] { "HELLO", "THEN HE LEFT." }, result.Select(p => p.Segment.Text));
        Assert.Equal(new[] { (10, 17), (18, 31) }, result.Select(p => (p.Segment.SourceStart, p.Segment.SourceEnd)));
        Assert.Equal(new string?[] { "Peter", null }, result.Select(p => p.Segment.CharacterId));
        Assert.Equal(SegmentKind.Narration, result[1].Segment.Kind);
    }

    [Fact]
    public async Task A_piece_without_letters_is_not_sent_to_the_translator()
    {
        int calls = 0;
        Task<string> Count(string text, CancellationToken ct) { calls++; return Task.FromResult(text); }

        var result = await StoryTranslation.TranslateAsync([Piece("...", 0, 5)], Count, CancellationToken.None);

        Assert.Equal(0, calls);
        Assert.Equal("...", result.Single().Segment.Text);
    }

    [Fact]
    public async Task An_empty_translation_keeps_the_source_text()
    {
        var result = await StoryTranslation.TranslateAsync([Piece("hello", 0, 7)], (_, _) => Task.FromResult("  "), CancellationToken.None);

        Assert.Equal("hello", result.Single().Segment.Text);
    }

    [Fact]
    public async Task A_long_translation_is_cut_into_pieces_that_all_keep_the_source_range()
    {
        string sentence = "Word ".Repeat(30).Trim() + ".";
        string translated = string.Join(" ", Enumerable.Repeat(sentence, 3));

        var result = await StoryTranslation.TranslateAsync([Piece("x", 5, 9, "A")], (_, _) => Task.FromResult(translated), CancellationToken.None);

        Assert.True(result.Count > 1);
        Assert.All(result, p => Assert.True(p.Segment.Text.Length <= StoryTranslation.MaxSpokenChars));
        Assert.All(result, p => Assert.Equal((5, 9, "A"), (p.Segment.SourceStart, p.Segment.SourceEnd, p.Segment.CharacterId)));
    }

    [Fact]
    public async Task Cancelling_stops_the_translation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            StoryTranslation.TranslateAsync([Piece("hello", 0, 7)], Upper, cts.Token));
    }

    [Fact]
    public void Spoken_text_is_cut_at_a_space_when_one_sentence_is_too_long()
    {
        string text = string.Join(" ", Enumerable.Repeat("word", 120));

        var runs = StoryTranslation.SplitSpoken(text);

        Assert.True(runs.Count > 1);
        Assert.All(runs, r => Assert.True(r.Length <= StoryTranslation.MaxSpokenChars));
        Assert.Equal(text, string.Join(" ", runs));
    }

    [Fact]
    public void Spoken_text_with_no_spaces_is_cut_anywhere()
    {
        var runs = StoryTranslation.SplitSpoken(new string('好', 450));

        Assert.Equal(3, runs.Count);
        Assert.Equal(450, runs.Sum(r => r.Length));
    }

    [Fact]
    public void A_hard_cut_in_unspaced_text_keeps_an_empty_gap_and_a_space_cut_keeps_a_space()
    {
        // Slice 512: no space to cut at (ja, zh): every fragment after the first has an empty gap.
        var hard = StoryTranslation.CutLong((new string('好', 450), "\n")).ToList();
        Assert.Equal(["\n", "", ""], hard.Select(f => f.Gap));

        // A cut at a space still leaves the space.
        var soft = StoryTranslation.CutLong((string.Join(" ", Enumerable.Repeat("word", 120)), "")).ToList();
        Assert.True(soft.Count > 1);
        Assert.All(soft.Skip(1), f => Assert.Equal(" ", f.Gap));
    }

    [Fact]
    public void A_hard_cut_never_splits_a_surrogate_pair()
    {
        // Slice 546: the 200th character is the high half of a pair, so the cut moves one earlier and the pair starts the next fragment.
        string text = new string('好', StoryTranslation.MaxSpokenChars - 1) + "\U0001F600" + new string('好', 10);
        var fragments = StoryTranslation.CutLong((text, "")).ToList();

        Assert.Equal(2, fragments.Count);
        Assert.All(fragments, f => Assert.False(char.IsHighSurrogate(f.Text[^1]) || char.IsLowSurrogate(f.Text[0])));
        Assert.StartsWith("\U0001F600", fragments[1].Text);
        Assert.Equal(text, string.Concat(fragments.Select(f => f.Text)));
    }

    [Fact]
    public void Short_text_stays_whole()
    {
        Assert.Equal(new[] { "One. Two! Three?" }, StoryTranslation.SplitSpoken("One. Two! Three?"));
    }

    // Slice 505: the line break between two sentences of a translated piece stays, so the text still hashes to the pre-made clip's.
    [Fact]
    public void A_line_break_between_sentences_is_kept_and_other_gaps_stay_a_space()
    {
        Assert.Equal(new[] { "Yummy!\nChickpeas! Yes." }, StoryTranslation.SplitSpoken("Yummy!\nChickpeas!   Yes."));
    }

    // Slice 506: Japanese and Chinese write no space after a full-width stop, so the joined text must not gain one.
    [Theory]
    [InlineData("わあ！なんてすてきなくつ！")]
    [InlineData("ふたりは豆をうえました。いち、に、さん。")]
    [InlineData("你好？有人在家吗？我是空的！")]
    [InlineData("你好呀。\n你没事吧？你好！")]
    public void No_space_is_added_after_a_full_width_stop(string text)
    {
        Assert.Equal(new[] { text }, StoryTranslation.SplitSpoken(text));
    }

    // The 200-character limit counts the real gap: an empty gap adds nothing, a blank-line gap adds its whole length.
    [Fact]
    public void Two_full_width_sentences_of_exactly_200_characters_stay_one_run()
    {
        string text = new string('あ', 99) + "。" + new string('い', 99) + "。";
        Assert.Equal(200, text.Length);
        Assert.Equal(new[] { text }, StoryTranslation.SplitSpoken(text));
    }

    [Fact]
    public void A_blank_line_gap_that_pushes_a_run_past_200_characters_splits_it()
    {
        string first = new string('a', 10) + "!";
        string second = new string('b', 187) + "!";
        Assert.Equal(new[] { first, second }, StoryTranslation.SplitSpoken(first + "\n\n" + second));
    }

    [Fact]
    public void A_full_width_mark_inside_Latin_text_is_not_a_boundary_without_a_space()
    {
        Assert.Equal(new[] { "Hello！World" }, StoryTranslation.SplitSpoken("Hello！World"));
    }

    // The pre-made clip's hash is of the text exactly as the table wrote it, so every kind of break run comes through as written.
    [Theory]
    [InlineData("Yum!\n\nYes.")]
    [InlineData("Yum!\r\nYes.")]
    [InlineData("Yum! \nYes.")]
    [InlineData("A.\nB.\n\nC. D.\r\nE.")]
    public void A_gap_with_a_line_break_comes_through_exactly_as_written(string text)
    {
        Assert.Equal(new[] { text }, StoryTranslation.SplitSpoken(text));
    }

    [Fact]
    public void A_break_at_the_run_boundary_starts_the_next_run_without_a_leading_break()
    {
        string first = new string('a', 150) + ".";
        string second = new string('b', 150) + ".";

        Assert.Equal(new[] { first, second }, StoryTranslation.SplitSpoken(first + "\n" + second));
    }

    [Fact]
    public void A_break_before_a_cut_long_sentence_sits_before_its_first_piece_only()
    {
        string head = new string('x', 190);
        string tail = new string('y', 100) + ".";

        Assert.Equal(new[] { "A.\n" + head, tail }, StoryTranslation.SplitSpoken("A.\n" + head + " " + tail));
    }

    [Fact]
    public void A_break_inside_a_long_sentence_that_has_none_is_not_invented()
    {
        string head = new string('x', 120);
        string tail = new string('y', 120) + ".";

        Assert.Equal(new[] { head, tail }, StoryTranslation.SplitSpoken(head + " " + tail));
    }

    [Fact]
    public async Task Pieces_translate_in_parallel_but_come_back_in_story_order()
    {
        var pieces = Enumerable.Range(0, 8).Select(i => Piece("p" + i, i * 10, i * 10 + 5)).ToList();
        int running = 0, peak = 0;

        var result = await StoryTranslation.TranslateAsync(pieces, async (text, _) =>
        {
            peak = Math.Max(peak, Interlocked.Increment(ref running));
            await Task.Delay(20);
            Interlocked.Decrement(ref running);
            return text.ToUpperInvariant() + ".";
        }, CancellationToken.None, maxParallel: 3);

        Assert.Equal(pieces.Select(p => p.Segment.Text.ToUpperInvariant() + "."), result.Select(r => r.Segment.Text));
        Assert.InRange(peak, 2, 3);
    }

    [Fact]
    public async Task A_cancelled_read_stops_translating_further_pieces()
    {
        var pieces = Enumerable.Range(0, 20).Select(i => Piece("p" + i, i * 10, i * 10 + 5)).ToList();
        using var cts = new CancellationTokenSource();
        int started = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => StoryTranslation.TranslateAsync(pieces, async (text, token) =>
        {
            if (Interlocked.Increment(ref started) == 2) cts.Cancel();
            await Task.Delay(20, token);
            return text;
        }, cts.Token, maxParallel: 1));

        Assert.True(started < pieces.Count);
    }

    [Fact]
    public async Task The_first_fault_cancels_the_remaining_pieces()
    {
        var pieces = Enumerable.Range(0, 20).Select(i => Piece("p" + i, i * 10, i * 10 + 5)).ToList();
        int started = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => StoryTranslation.TranslateAsync(pieces, async (text, token) =>
        {
            if (Interlocked.Increment(ref started) == 2) throw new InvalidOperationException("boom");
            await Task.Delay(20, token);
            return text;
        }, CancellationToken.None, maxParallel: 1));

        Assert.True(started < pieces.Count);
    }
}

internal static class StringRepeat
{
    public static string Repeat(this string s, int count) => string.Concat(Enumerable.Repeat(s, count));

}
