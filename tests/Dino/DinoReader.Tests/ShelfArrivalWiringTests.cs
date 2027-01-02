using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 596, review fixes: when <c>shelf_arrived</c> is taken, and the places in the app (not built for tests, so their source is read) that keep the shelf, the playlists and the dark covers right.</summary>
public class ShelfArrivalWiringTests
{
    private static string App(params string[] path) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path]));

    // The text of one member: from its signature to the next blank line followed by a member or comment at the same depth.
    private static string Member(string source, string signature)
    {
        string text = source.ReplaceLineEndings("\n");
        int start = text.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"not found: {signature}");
        int end = text.IndexOf("\n\t}", start, StringComparison.Ordinal);
        return text[start..end];
    }

    [Fact]
    public async Task The_count_is_taken_twenty_seconds_after_the_first_look_and_once_per_wait()
    {
        var waited = new List<TimeSpan>();
        var ended = new TaskCompletionSource();
        var timer = new ShelfArrivalTimer(delay =>
        {
            waited.Add(delay);
            return ended.Task;
        });
        int taken = 0;
        Task Take()
        {
            taken++;
            return Task.CompletedTask;
        }

        Task first = timer.StartAsync(Take);
        await timer.StartAsync(Take); // a second look while the wait runs starts nothing

        Assert.Equal([TimeSpan.FromSeconds(20)], waited);
        Assert.Equal(0, taken);
        ended.SetResult();
        await first;
        Assert.Equal(1, taken);
        await timer.StartAsync(Take); // a take that counted nothing (no book left) can be asked again
        Assert.Equal(2, taken);
    }

    [Fact]
    public void Shelf_arrived_reads_the_library_at_that_moment_whether_or_not_the_shelf_is_in_front()
    {
        string arrivals = App("GalleryPage.Arrivals.cs");
        string take = Member(arrivals, "private async Task TakeShelfArrivedAsync()");

        Assert.Contains("DownloadQuality.ArrivalTimer.StartAsync(TakeShelfArrivedAsync)", Member(arrivals, "private void CountShelfArrived()"));
        Assert.Contains("await _library.ListAsync()", take);
        Assert.DoesNotContain("_appeared", take);
        Assert.DoesNotContain("_listHidden", take);
        Assert.Contains("CountShelfArrived();", Member(App("GalleryPage.xaml.cs"), "private void ApplyTab()")); // the tour's switch to Books is a first look too
    }

    [Fact]
    public void A_shelf_watched_again_redraws_its_dark_covers_and_bars()
    {
        string watch = Member(App("GalleryPage.Arrivals.cs"), "private void WatchArrivals()");

        Assert.Contains("ArrivingCover.RefreshAll();", watch);
        Assert.Contains("UpdatingBar.RefreshAll();", watch);
        Assert.Contains("redraw(view);", Member(App("ArrivingCover.cs"), "public void Watch(T view)"));
    }

    [Fact]
    public void The_dark_face_asks_for_no_size_so_it_cannot_be_taller_than_the_picture()
    {
        string cover = App("ArrivingCover.cs");

        Assert.Contains("_face = new FaceView {", cover);
        Assert.Contains("private sealed class FaceView : GraphicsView", cover);
        Assert.Contains("return Size.Zero;", Member(cover, "protected override Size MeasureOverride(double widthConstraint, double heightConstraint)\n\t\t{"));
    }

    [Fact]
    public void Playlist_play_waits_for_a_swap_and_reads_the_shelf_and_the_playlist_again()
    {
        string gallery = App("GalleryPage.xaml.cs").ReplaceLineEndings("\n");
        int start = gallery.IndexOf("private Task PlayPlaylistAsync(", StringComparison.Ordinal);
        string play = gallery[start..gallery.IndexOf("\n\t});", start, StringComparison.Ordinal)];

        Assert.True(play.IndexOf("await SwapsEndedAsync();", StringComparison.Ordinal) >= 0);
        Assert.True(play.IndexOf("await SwapsEndedAsync();", StringComparison.Ordinal) < play.IndexOf("await _library.ListAsync()", StringComparison.Ordinal));
        Assert.Contains("GetRequiredService<PlaylistStore>().LoadAsync()", play);
        Assert.DoesNotContain("_lastShelfStories", play);
    }

    [Theory]
    [InlineData("private async Task ReplaceAsync(", "await TakePlaceAsync(stored.Id, fresh.Id);", "await library.DeleteAsync(stored.Id);")]
    [InlineData("private async Task RecoverInterruptedSwapAsync()", "await TakePlaceAsync(marker.OldId, fresh.Id);", "await DeleteAllAsync(copies.Where(c => c.Id == marker.OldId));")]
    [InlineData("private async Task RemoveDuplicatesAsync(", "await TakePlaceAsync(extra.Id, keep.Id);", "await library.DeleteAsync(extra.Id);")]
    public void A_copy_that_takes_anothers_place_takes_it_before_the_old_one_goes(string method, string move, string delete)
    {
        string source = App("StarterStories.cs");
        string body = Member(source, method);
        int moved = body.IndexOf(move, StringComparison.Ordinal);

        Assert.True(moved >= 0 && moved < body.IndexOf(delete, StringComparison.Ordinal));
        string takePlace = Member(source, "private async Task TakePlaceAsync(");
        Assert.Contains("await library.ReplaceInOrderAsync(oldId, newId);", takePlace);
        Assert.Contains("await MoveInPlaylistsAsync(oldId, newId);", takePlace);
    }

    [Fact]
    public void A_refused_or_landed_book_leaves_an_earlier_runs_saved_jobs_too()
    {
        string queue = App("FirstBookPrefetch.cs");

        Assert.Contains("BackgroundJobRules.NotDone(outcome, store.DownloadErrorFor(item.Id)?.Kind, afterLagRetries: ride?.Waiting is not null)", Member(queue, "private async Task<BackgroundResult> RunPackageAsync("));
        string next = Member(queue, "private async Task<bool> RunNextJobAsync()");
        int removed = next.IndexOf("_unresumed.RemoveAll(old => BackgroundJobRules.DoneWith(old, job, counted));", StringComparison.Ordinal);
        Assert.True(removed >= 0 && removed < next.IndexOf("Save();\n\t\t\tcancel.Dispose();", StringComparison.Ordinal));
    }

    [Fact]
    public void The_tours_book_is_queued_before_any_wait_so_the_shelf_shows_it_at_once()
    {
        Assert.Contains("GetAsync(row, settleFirst: false)", Member(App("Tour", "StorePage.Tour.cs"), "private void TourGet("));
        string get = Member(App("StorePage.xaml.cs"), "private async Task GetAsync(StoreRow row, bool settleFirst = true)");

        Assert.Contains("if (settleFirst)", get);
        Assert.True(get.IndexOf("if (settleFirst)", StringComparison.Ordinal) < get.IndexOf("await SettlePurchasesBehindWaitAsync();", StringComparison.Ordinal));
    }

    [Fact]
    public void Try_again_on_a_saved_book_asks_for_the_list_again()
    {
        string queue = App("BackgroundBooks.Arrivals.cs");

        Assert.Contains("BackgroundJobRules.UnresumedState(job, _listUnread)", Member(queue, "public IReadOnlyList<ArrivingBook> Arrivals()"));
        Assert.Contains("RetryUnread(", Member(queue, "public void Retry(string bookId)"));
        Assert.Contains("BackgroundWork.Run(FallbackArea.Store, ResumeAsync, FallbackReason.StoreFailed)", Member(queue, "private void RetryUnread("));
        Assert.Contains("RetryUnread(", Member(App("FirstBookPrefetch.cs"), "public void Retry()"));
        Assert.Contains("AskAgainLater();", Member(App("FirstBookPrefetch.cs"), "public async Task ResumeAsync()"));
        Assert.Contains("_resumed = false;", Member(queue, "private void AskAgainLater()"));
    }
}
