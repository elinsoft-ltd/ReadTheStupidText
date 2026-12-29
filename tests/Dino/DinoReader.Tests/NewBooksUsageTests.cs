using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 712 item 6: the new-books pop-up and tap counts, run through the seams in Core.</summary>
public class NewBooksUsageTests
{
    private sealed class Run
    {
        public List<string> Events { get; } = [];
        public List<(string From, int Total)> Counts { get; } = [];
        public int Failed { get; private set; }

        public Task<bool> ShowAsync(bool canShow, Func<Task> push, string from, int total, bool countThrows = false, bool saveThrows = false) =>
            NewBooksShownCount.ShowAsync(
                canShow,
                push,
                () =>
                {
                    Events.Add("saved");
                    if (saveThrows)
                    {
                        throw new InvalidOperationException("save failed");
                    }
                },
                _ => Failed++,
                (f, t) =>
                {
                    Counts.Add((f, t));
                    Events.Add("counted");
                    if (countThrows)
                    {
                        throw new InvalidOperationException("count failed");
                    }
                },
                from,
                total);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(5, 5, 0)]
    [InlineData(7, 4, 3)] // seven books: four covers and "+3", the count is still seven
    public async Task One_count_per_pop_up_with_the_real_number_of_books(int books, int covers, int more)
    {
        NewBooksSlots slots = NewBooksRules.Slots(Enumerable.Range(0, books).Select(i => new StoreItem($"b{i}", "Title", "en", 1, 1, 12, 6, null, "/d", AddedAt: DateTimeOffset.Parse("2026-12-01T00:00:00Z").AddDays(-i))).ToList());
        Assert.Equal(covers, slots.Covers.Count);
        Assert.Equal(more, slots.MoreCount);
        var run = new Run();

        Assert.True(await run.ShowAsync(true, () => Task.CompletedTask, UsageDetail.NewBooksFromStart, slots.Total));

        Assert.Equal([(UsageDetail.NewBooksFromStart, books)], run.Counts);
        Assert.Equal(["saved", "counted"], run.Events); // counted after the shown time is saved
    }

    [Fact]
    public async Task A_skipped_pop_up_counts_nothing()
    {
        var run = new Run();

        Assert.False(await run.ShowAsync(false, () => Task.CompletedTask, UsageDetail.NewBooksFromStart, 3));

        Assert.Empty(run.Counts);
        Assert.Empty(run.Events);
    }

    [Fact]
    public async Task A_failed_push_counts_nothing_and_saves_nothing()
    {
        var run = new Run();

        Assert.False(await run.ShowAsync(true, () => throw new InvalidOperationException("push"), UsageDetail.NewBooksFromStart, 3));

        Assert.Empty(run.Counts);
        Assert.Empty(run.Events);
        Assert.Equal(1, run.Failed);
    }

    [Theory]
    [InlineData(UsageDetail.NewBooksFromStart)]
    [InlineData(UsageDetail.NewBooksFromNotification)]
    public async Task The_count_carries_the_way_in(string from)
    {
        var run = new Run();

        await run.ShowAsync(true, () => Task.CompletedTask, from, 2);

        Assert.Equal(from, Assert.Single(run.Counts).From);
    }

    [Fact]
    public async Task A_failed_count_leaves_the_pop_up_shown()
    {
        var run = new Run();

        Assert.True(await run.ShowAsync(true, () => Task.CompletedTask, UsageDetail.NewBooksFromStart, 2, countThrows: true));

        Assert.Equal(0, run.Failed);
    }

    [Fact]
    public async Task A_failed_save_after_the_push_still_counts_the_pop_up_once_and_keeps_it_up()
    {
        var run = new Run();

        Assert.True(await run.ShowAsync(true, () => Task.CompletedTask, UsageDetail.NewBooksFromStart, 3, saveThrows: true));

        Assert.Equal(0, run.Failed); // the push-failed path undoes the pop-up's state: it must not run for a pop-up that is on screen
        Assert.Equal([(UsageDetail.NewBooksFromStart, 3)], run.Counts);
    }

    private static Func<string, string?> Message(string? since) => key => key == NewBooksPushRules.SinceKey ? since : null;

    [Fact]
    public void A_tap_counts_once_however_many_tries_showing_takes()
    {
        int counted = 0;
        var taps = new NewBooksTapCount();
        taps.Attach(() => counted++);

        Assert.True(taps.TryReceive(Message("2026-12-20T10:00:00Z"), out DateTimeOffset since));

        // the tries to show the pop-up never reach the counter: only a received tap does
        Assert.Equal(DateTimeOffset.Parse("2026-12-20T10:00:00Z"), since);
        Assert.Equal(1, counted);
    }

    [Fact]
    public void A_tap_that_started_the_app_counts_once_when_the_counter_appears()
    {
        int counted = 0;
        var taps = new NewBooksTapCount();

        taps.TryReceive(Message("2026-12-20T10:00:00Z"), out _);
        Assert.Equal(0, counted);

        taps.Attach(() => counted++);
        taps.Attach(() => counted++); // attaching again counts no tap twice

        Assert.Equal(1, counted);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not a time")]
    public void A_message_without_a_release_time_counts_nothing(string? since)
    {
        int counted = 0;
        var taps = new NewBooksTapCount();
        taps.Attach(() => counted++);

        Assert.False(taps.TryReceive(Message(since), out _));

        Assert.Equal(0, counted);
        taps.Attach(() => counted++);
        Assert.Equal(0, counted);
    }

    [Fact]
    public void A_failed_tap_count_does_not_stop_the_tap()
    {
        var taps = new NewBooksTapCount();
        taps.Attach(() => throw new InvalidOperationException("count"));

        Assert.True(taps.TryReceive(Message("2026-12-20T10:00:00Z"), out _));
    }

    [Theory]
    [InlineData("PRIVACY.md")]
    [InlineData("site/dino/privacy.html")]
    public void Privacy_text_does_not_deny_the_new_books_counts(string file)
    {
        string text = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), file));
        string flat = System.Text.RegularExpressions.Regex.Replace(text, "\\s+", " ");

        Assert.DoesNotContain("sends no count about the notification itself", flat);
        Assert.DoesNotContain("The only count is the answer", flat);
    }
}
