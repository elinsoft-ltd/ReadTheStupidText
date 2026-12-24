using System.Text.RegularExpressions;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;

namespace DinoReader.Tests;

// Slice 313: a shelf book's text and its audio pack stay in step: which books are behind the store, which packs wait for their text, and what a silent piece reports.
public sealed class BookTextCurrencyTests
{
    private static ISet<string> Shelf(params string[] ids) => new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);

    private static StoreItem Book(string id, int version, int farsiPack)
    {
        var audio = new Dictionary<string, AudioPackInfo> { ["fa"] = CurrentReader.Pack(farsiPack, 1000, $"https://x/{id}-fa.zip") };
        return new StoreItem(id, id, "en", 1, version, 5, 3, null, "https://x/" + id, Audio: audio);
    }

    private static Func<string, int?> Recorded(params (string Id, int Version)[] versions) =>
        id => versions.Where(v => v.Id == id).Select(v => (int?)v.Version).FirstOrDefault();

    [Fact]
    public void A_shelf_book_below_the_store_version_is_behind()
    {
        var store = new[] { new StoreBookVersion("a", 6), new StoreBookVersion("b", 3) };

        IReadOnlyList<StoreBookVersion> behind = BookTextCurrency.Behind(store, Shelf("a", "b"), Recorded(("a", 5), ("b", 3)));

        Assert.Equal(["a"], behind.Select(b => b.Id));
    }

    [Fact]
    public void A_book_with_no_recorded_version_counts_as_the_first_release()
    {
        IReadOnlyList<StoreBookVersion> behind = BookTextCurrency.Behind([new StoreBookVersion("a", 2)], Shelf("a"), Recorded());

        Assert.Single(behind);
    }

    [Fact]
    public void A_store_book_that_is_not_on_the_shelf_is_never_behind()
    {
        Assert.Empty(BookTextCurrency.Behind([new StoreBookVersion("a", 9)], Shelf("other"), Recorded(("a", 1))));
    }

    [Fact]
    public void Still_behind_keeps_an_update_waiting_and_an_unfetched_baseline_but_not_skipped_books()
    {
        var decisions = new[]
        {
            new BookUpdateDecision("a", BookUpdateAction.Update),
            new BookUpdateDecision("b", BookUpdateAction.NeedsBaseline),
            new BookUpdateDecision("c", BookUpdateAction.Skip, BookUpdateSkip.Edited),
            new BookUpdateDecision("d", BookUpdateAction.Skip, BookUpdateSkip.UpToDate),
            new BookUpdateDecision("e", BookUpdateAction.Update),
        };

        ISet<string> still = BookTextCurrency.StillBehind(decisions, ["A", "b", "c", "d"]);

        Assert.Equal(2, still.Count);
        Assert.Contains("a", still);
        Assert.Contains("b", still);
        Assert.DoesNotContain("e", still);
    }

    [Fact]
    public void The_weekly_stage_skips_a_book_given_up_for_that_store_version_and_keeps_every_other_decision()
    {
        // Slice 317 item 6: a permanent 404 was fetched and reported Failed again on every weekly check.
        var decisions = new List<BookUpdateDecision>
        {
            new("gone", BookUpdateAction.Update),
            new("newer", BookUpdateAction.Update),
            new("fine", BookUpdateAction.Update),
            new("edited", BookUpdateAction.Skip, BookUpdateSkip.Edited),
        };
        Func<string, int?> storeVersion = id => id switch { "gone" => 6, "newer" => 7, "fine" => 3, _ => null };
        Func<string, int, bool> givenUp = (id, version) => (id == "gone" && version == 6) || (id == "newer" && version == 6);

        IReadOnlyList<BookUpdateDecision> result = BookTextCurrency.SkipGivenUp(decisions, storeVersion, givenUp);

        Assert.Equal(new BookUpdateDecision("gone", BookUpdateAction.Skip, BookUpdateSkip.NotInStore), result[0]);
        Assert.Equal(BookUpdateAction.Update, result[1].Action); // given up for 6, the store is at 7 now: tried again
        Assert.Equal(BookUpdateAction.Update, result[2].Action);
        Assert.Equal(decisions[3], result[3]);
    }

    [Fact]
    public void A_missing_pack_is_fetched_while_the_text_is_behind_and_must_fit_the_text_on_the_phone()
    {
        // Slice 720 D3: the update cannot install (skipped_schema), and only one language's text changed. The listing does not say for which text the pack is, so it is fetched and checked.
        ShelfAudioWork work = ShelfAudioPlan.For([Book("freddy", 6, 3)], Shelf("freddy"), "fa", (_, _) => null, "en", textBehind: Shelf("freddy"));

        Assert.True(Assert.Single(work.Needed).MustFit);
        Assert.Empty(work.NoAudioTitles);
    }

    [Fact]
    public void An_installed_pack_is_kept_and_not_replaced_while_the_text_is_behind()
    {
        // Freddy, 2026-11-07: v5 text on the phone, a pack made for v6 in the store. The pack that reads today stays; the text goes first.
        ShelfAudioWork work = ShelfAudioPlan.For([Book("freddy", 6, 3)], Shelf("freddy"), "fa", (_, _) => 2, "en", textBehind: Shelf("freddy"));

        Assert.Empty(work.Needed);
        Assert.Empty(work.NoAudioTitles);
    }

    [Fact]
    public void A_pack_that_did_not_fit_is_not_fetched_again_until_the_store_has_another_version()
    {
        Func<string, int, bool> rejected = (id, version) => id == "freddy" && version == 3;

        Assert.Empty(ShelfAudioPlan.For([Book("freddy", 6, 3)], Shelf("freddy"), "fa", (_, _) => null, "en", Shelf("freddy"), rejected).Needed);
        Assert.Single(ShelfAudioPlan.For([Book("freddy", 6, 4)], Shelf("freddy"), "fa", (_, _) => null, "en", Shelf("freddy"), rejected).Needed);
        Assert.False(Assert.Single(ShelfAudioPlan.For([Book("freddy", 6, 3)], Shelf("freddy"), "fa", (_, _) => null, "en", Shelf(), rejected).Needed).MustFit); // the text came: the pack is for it
    }

    [Fact]
    public void A_behind_book_with_no_pack_listed_needs_none_and_gets_no_note()
    {
        ShelfAudioWork work = ShelfAudioPlan.For([Book("freddy", 6, 3)], Shelf("freddy"), "sv", (_, _) => null, "en", textBehind: Shelf("freddy"));

        Assert.Empty(work.Needed);
        Assert.Empty(work.NoAudioTitles);
    }

    [Fact]
    public void The_pack_is_fetched_once_the_text_is_current()
    {
        StoreItem freddy = Book("freddy", version: 6, farsiPack: 3);

        ShelfAudioWork work = ShelfAudioPlan.For([freddy], Shelf("freddy"), "fa", (_, _) => 2, "en", textBehind: Shelf());

        Assert.Equal(["freddy"], work.Needed.Select(n => n.Item.Id));
    }

    [Fact]
    public void A_book_whose_text_is_current_is_planned_as_before_beside_one_that_is_behind()
    {
        ShelfAudioWork work = ShelfAudioPlan.For([Book("old", 6, 3), Book("new", 2, 1)], Shelf("old", "new"), "fa", (_, _) => null, "en", textBehind: Shelf("old"));

        Assert.Equal([("old", true), ("new", false)], work.Needed.Select(n => (n.Item.Id, n.MustFit)));
    }

    [Fact]
    public void A_silent_piece_of_a_pack_out_of_line_with_the_text_reports_text_mismatch()
    {
        var misses = new ClipMisses();
        misses.Note(0, ClipMiss.TextMismatch);
        misses.Note(1, ClipMiss.FileMissing);

        Assert.Equal(FallbackReason.TextMismatch, ClipMisses.SilentPieceReason(DeviceVoiceReason.ClipMissing, misses));
    }

    [Fact]
    public void A_silent_piece_with_only_missing_files_reports_file_missing()
    {
        var misses = new ClipMisses();
        misses.Note(0, ClipMiss.FileMissing);

        Assert.Equal(FallbackReason.FileMissing, ClipMisses.SilentPieceReason(DeviceVoiceReason.ClipMissing, misses));
    }

    [Fact]
    public void A_silent_piece_the_pack_never_had_reports_no_clip_but_a_hash_miss_still_wins()
    {
        var misses = new ClipMisses();
        misses.Note(0, ClipMiss.NoClip);
        Assert.Equal(FallbackReason.NoClip, ClipMisses.SilentPieceReason(DeviceVoiceReason.ClipMissing, misses));

        misses.Note(1, ClipMiss.TextMismatch);
        Assert.Equal(FallbackReason.TextMismatch, ClipMisses.SilentPieceReason(DeviceVoiceReason.ClipMissing, misses));
    }

    [Theory]
    [InlineData(DeviceVoiceReason.NoPack)]
    [InlineData(DeviceVoiceReason.ClipMissing)]
    public void A_silent_piece_of_an_own_book_reports_nothing_but_a_shelf_books_names_its_cause(DeviceVoiceReason reason)
    {
        Assert.Null(ClipMisses.SilentPieceReasonFor(false, reason, null));
        Assert.Null(ClipMisses.SilentPieceReasonFor(false, reason, new ClipMisses()));
        Assert.Equal(ClipMisses.SilentPieceReason(reason, null), ClipMisses.SilentPieceReasonFor(true, reason, null));
    }

    [Theory]
    [InlineData(FallbackReason.NoPack)]
    [InlineData(FallbackReason.PackFailed)]
    [InlineData(FallbackReason.TextMismatch)]
    public void A_whole_read_of_an_own_book_reports_no_pack_fallback_but_a_shelf_book_keeps_its_reason(string reason)
    {
        Assert.Null(ClipMisses.ReadReasonFor(false, reason));
        Assert.Equal(reason, ClipMisses.ReadReasonFor(true, reason));
    }

    [Fact]
    public void A_pack_with_nothing_looked_up_reports_clip_missing()
    {
        Assert.Equal(FallbackReason.ClipMissing, ClipMisses.SilentPieceReason(DeviceVoiceReason.ClipMissing, new ClipMisses()));
    }

    [Theory]
    [InlineData(DeviceVoiceReason.TextMismatch, FallbackReason.TextMismatch)]
    [InlineData(DeviceVoiceReason.NoPack, FallbackReason.NoPack)]
    [InlineData(DeviceVoiceReason.PackFailed, FallbackReason.PackFailed)]
    [InlineData(DeviceVoiceReason.ClipMissing, FallbackReason.ClipMissing)]
    public void With_no_pack_opened_the_read_reason_decides(DeviceVoiceReason reason, string expected)
    {
        Assert.Equal(expected, ClipMisses.SilentPieceReason(reason, null));
    }

    [Theory]
    [InlineData(BookUpdateResult.Staged, 5, 6, "staged:5:6")]
    [InlineData(BookUpdateResult.Updated, 1, 12, "updated:1:12")]
    [InlineData(BookUpdateResult.SkippedEdited, 5, 6, "skipped_edited:5:6")]
    [InlineData(BookUpdateResult.Failed, -1, 6, "failed:0:6")]
    [InlineData(BookUpdateResult.Failed, 17, 18, "failed:17:18")] // Slice 591: the one production failure, a store v17 -> v18 update
    public void The_book_update_detail_is_result_from_to(string result, int from, int to, string expected)
    {
        Assert.Equal(expected, BookUpdateUsage.Detail(result, from, to));
    }

    [Fact]
    public void The_book_update_event_name_is_the_one_the_worker_accepts()
    {
        Assert.Equal("book_update", DinoReader.Core.UsageEventName.BookUpdate);
        Assert.Equal(["staged", "updated", "skipped_edited", "failed", "skipped_schema"], BookUpdateResult.All);
    }

    [Fact]
    public void The_Worker_takes_exactly_the_book_update_results_the_app_can_send()
    {
        string source = WorkerEventsSource.Read(RepoRoot());
        Match list = Regex.Match(source, @"BOOK_UPDATE_RESULTS = \[(?<names>[^\]]*)\]");

        Assert.True(list.Success);
        string[] inWorker = Regex.Matches(list.Groups["names"].Value, "\"(?<name>[a-z_]+)\"").Select(m => m.Groups["name"].Value).ToArray();
        Assert.Equal(BookUpdateResult.All.Order(), inWorker.Order());
    }

    [Fact]
    public void A_book_whose_edit_was_settled_for_the_store_version_is_not_behind()
    {
        var store = new[] { new StoreBookVersion("a", 6), new StoreBookVersion("b", 6) };

        IReadOnlyList<StoreBookVersion> behind = BookTextCurrency.Behind(store, Shelf("a", "b"), Recorded(("a", 5), ("b", 5)), Recorded(("a", 6)));

        Assert.Equal(["b"], behind.Select(b => b.Id));
    }

    [Fact]
    public void A_seen_version_below_the_store_version_leaves_the_book_behind()
    {
        IReadOnlyList<StoreBookVersion> behind = BookTextCurrency.Behind([new StoreBookVersion("a", 7)], Shelf("a"), Recorded(("a", 5)), Recorded(("a", 6)));

        Assert.Single(behind);
    }

    [Fact]
    public void A_book_given_up_for_a_version_is_given_up_for_that_version()
    {
        Assert.True(BookTextGiveUp.IsGivenUp(BookTextGiveUp.Note(6), 6));
    }

    [Fact]
    public void A_newer_store_version_is_not_given_up()
    {
        Assert.False(BookTextGiveUp.IsGivenUp(BookTextGiveUp.Note(6), 7));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("6:3")]
    public void Nothing_stored_or_an_unreadable_note_is_not_given_up(string? note)
    {
        Assert.False(BookTextGiveUp.IsGivenUp(note, 6));
    }

    [Fact]
    public void NameBehind_names_each_book_with_installed_and_store_version_in_id_order()
    {
        var store = new[] { new StoreBookVersion("bbbbbbbb22222222", 21), new StoreBookVersion("aaaaaaaa11111111", 4) };
        string line = BookTextCurrency.NameBehind(new[] { "bbbbbbbb22222222", "aaaaaaaa11111111", "cccccccc" }, store, id => id.StartsWith('b') ? 5 : null);
        Assert.Equal("aaaaaaaa v?>v4, bbbbbbbb v5>v21, cccccccc v?>v?", line);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root not found.");
    }
}
