using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 557: the Record intro's cut cache and the data behind its language cards and speaker counts.</summary>
public sealed class RecordIntroRulesTests
{
    private static readonly RecordChoice Choice = new(RecordMode.PerCharacter, new HashSet<string> { "b", "a" });

    private static IReadOnlyList<RecordPiece> Pieces() => [new RecordPiece(StoryClipKey.OfPage(0, "en"), "Narrator", "One.")];

    [Fact]
    public void The_cut_key_names_the_language_mode_and_the_ticks_in_a_fixed_order()
    {
        Assert.Equal("en|PerCharacter|a,b", RecordCutCache.KeyOf("en", Choice));
        Assert.Equal(RecordCutCache.KeyOf("en", Choice), RecordCutCache.KeyOf("en", new RecordChoice(RecordMode.PerCharacter, new HashSet<string> { "a", "b" })));
        Assert.NotEqual(RecordCutCache.KeyOf("en", Choice), RecordCutCache.KeyOf("fa", Choice));
    }

    [Fact]
    public void A_cut_is_returned_only_for_the_key_it_was_made_for_and_forgotten_by_Clear()
    {
        var cache = new RecordCutCache();
        string key = RecordCutCache.KeyOf("en", Choice);
        Assert.Null(cache.Get(key));

        IReadOnlyList<RecordPiece> pieces = Pieces();
        cache.Set(key, pieces);
        Assert.Same(pieces, cache.Get(key));
        Assert.Null(cache.Get(RecordCutCache.KeyOf("fa", Choice)));

        cache.Clear();
        Assert.Null(cache.Get(key));
    }

    private static RecordCount Count(int recorded = 5, RecordProgress? cut = null, bool failed = false, RecordMode mode = RecordMode.PerCharacter, RecordProgress? pages = null, bool pending = false) =>
        RecordIntroRules.LanguageCount(recorded, cut, failed, mode, () => pages, pending);

    [Fact]
    public void A_language_with_nothing_recorded_says_so_whatever_else_is_known() =>
        Assert.Equal(RecordCountKind.None, Count(recorded: 0, cut: new RecordProgress(1, 2, RecordUnit.Lines), failed: true).Kind);

    [Fact]
    public void A_cut_language_shows_its_own_progress() =>
        Assert.Equal(new RecordCount(RecordCountKind.Progress, 3, 9), Count(cut: new RecordProgress(3, 9, RecordUnit.Lines)));

    [Fact]
    public void A_failed_whole_page_language_counts_pages_and_a_failed_per_line_one_says_retry()
    {
        Assert.Equal(new RecordCount(RecordCountKind.Progress, 2, 7), Count(failed: true, mode: RecordMode.WholePage, pages: new RecordProgress(2, 7, RecordUnit.Pages)));
        Assert.Equal(RecordCountKind.Retry, Count(failed: true, mode: RecordMode.PerCharacter, pages: new RecordProgress(2, 7, RecordUnit.Pages)).Kind);
        Assert.Equal(RecordCountKind.Retry, Count(failed: true, mode: RecordMode.WholePage, pages: null).Kind); // the source book is not cut yet: never a wrong number
    }

    [Fact]
    public void An_uncut_language_is_pending_while_cutting_else_blank()
    {
        Assert.Equal(RecordCountKind.Pending, Count(pending: true).Kind);
        Assert.Equal(RecordCountKind.Blank, Count(pending: false).Kind);
    }

    [Fact]
    public void The_pages_progress_is_asked_only_when_the_words_failed()
    {
        bool asked = false;

        RecordIntroRules.LanguageCount(5, new RecordProgress(1, 2, RecordUnit.Lines), false, RecordMode.WholePage, () => { asked = true; return null; }, false);

        Assert.False(asked);
    }

    [Fact]
    public void A_speaker_row_is_pending_or_blank_until_its_lines_are_cut()
    {
        Assert.Equal(RecordSpeakerCountKind.Pending, RecordIntroRules.SpeakerCount(null, true, () => default, cutPending: true).Kind);
        Assert.Equal(RecordSpeakerCountKind.Blank, RecordIntroRules.SpeakerCount(null, true, () => default, cutPending: false).Kind);
    }

    [Fact]
    public void A_speaker_row_with_nothing_recorded_shows_its_line_count_and_asks_for_no_progress()
    {
        bool asked = false;

        RecordSpeakerCount count = RecordIntroRules.SpeakerCount(24, false, () => { asked = true; return default; }, cutPending: false);

        Assert.Equal(new RecordSpeakerCount(RecordSpeakerCountKind.Lines, 0, 24, false), count);
        Assert.False(asked);
    }

    [Fact]
    public void A_speaker_row_with_recordings_shows_progress_and_is_complete_only_when_all_are_done_and_there_are_some()
    {
        Assert.Equal(new RecordSpeakerCount(RecordSpeakerCountKind.Progress, 0, 24, false), RecordIntroRules.SpeakerCount(24, true, () => new RecordProgress(0, 24, RecordUnit.Lines), false));
        Assert.True(RecordIntroRules.SpeakerCount(9, true, () => new RecordProgress(9, 9, RecordUnit.Lines), false).Complete);
        Assert.False(RecordIntroRules.SpeakerCount(0, true, () => new RecordProgress(0, 0, RecordUnit.Lines), false).Complete);
    }
}
