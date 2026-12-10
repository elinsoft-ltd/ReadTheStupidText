using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 523: the stored usage queue's replace-by-id and add-with-rollback, with a fake "stored" copy standing for the Preferences save.</summary>
public class UsageQueueEditTests
{
    private static UsageEvent Buy(string id, bool? unverified = null) =>
        UsageEvent.ForNoBook(UsageEventName.Purchase, UsageEvent.NoLanguage, "book.bought", 1, "1.0.0", AppPlatform.Android, DateTimeOffset.UnixEpoch) with { Id = id, Unverified = unverified };

    // A stand-in for the stored queue: Save copies the list, so a kill (a process that never reaches the next step) leaves exactly the last saved copy.
    private sealed class Store
    {
        public List<UsageEvent> Saved { get; private set; } = [];

        public bool FailNext { get; set; }

        public int Saves { get; private set; }

        public void Save(IReadOnlyList<UsageEvent> queue)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new IOException("disk full");
            }

            Saved = [.. queue];
            Saves++;
        }
    }

    [Fact]
    public void The_answer_replaces_the_queued_row_by_id_in_place_with_one_save()
    {
        Store store = new();
        List<UsageEvent> queue = [Buy("a"), Buy("b", unverified: true), Buy("c")];

        bool replaced = UsageQueueEdit.TryReplace(queue, e => e.Id == "b", e => e with { Test = null, Unverified = null }, store.Save);

        Assert.True(replaced);
        Assert.Equal(["a", "b", "c"], queue.Select(e => e.Id));
        Assert.Null(queue[1].Unverified);
        Assert.Equal(1, store.Saves);
        Assert.Null(store.Saved[1].Unverified);
    }

    [Fact]
    public void A_kill_before_the_replace_leaves_the_unverified_row_in_the_stored_queue()
    {
        Store store = new();
        List<UsageEvent> queue = [];
        UsageQueueEdit.AddCapped(queue, [Buy("x", unverified: true)], 100, null, store.Save); // step 1 of the buy: queued unverified

        // the process is killed here: only what was saved survives
        Assert.Single(store.Saved);
        Assert.Equal("x", store.Saved[0].Id);
        Assert.True(store.Saved[0].Unverified);
    }

    [Fact]
    public void A_kill_during_the_replace_leaves_the_old_row_never_none_or_two()
    {
        Store store = new();
        List<UsageEvent> queue = [];
        UsageQueueEdit.AddCapped(queue, [Buy("x", unverified: true)], 100, null, store.Save);
        store.FailNext = true; // the kill lands inside the one save

        Assert.Throws<IOException>(() => UsageQueueEdit.TryReplace(queue, e => e.Id == "x", e => e with { Unverified = null }, store.Save));

        Assert.Single(store.Saved);
        Assert.True(store.Saved[0].Unverified);
    }

    [Fact]
    public void A_failed_save_rolls_the_in_memory_queue_back_on_a_replace_and_on_an_add()
    {
        Store store = new();
        List<UsageEvent> queue = [Buy("a"), Buy("b", unverified: true)];
        store.FailNext = true;
        Assert.Throws<IOException>(() => UsageQueueEdit.TryReplace(queue, e => e.Id == "b", e => e with { Unverified = null }, store.Save));
        Assert.True(queue[1].Unverified);

        store.FailNext = true;
        Assert.Throws<IOException>(() => UsageQueueEdit.AddCapped(queue, [Buy("c")], 100, null, store.Save));
        Assert.Equal(["a", "b"], queue.Select(e => e.Id));
    }

    [Fact]
    public void A_retry_with_the_same_id_changes_the_one_row_and_never_adds_a_second()
    {
        Store store = new();
        List<UsageEvent> queue = [Buy("x", unverified: true)];

        Assert.True(UsageQueueEdit.TryReplace(queue, e => e.Id == "x", e => e with { Test = true, Unverified = null }, store.Save));
        Assert.True(UsageQueueEdit.TryReplace(queue, e => e.Id == "x", e => e with { Test = true, Unverified = null }, store.Save));

        Assert.Single(queue);
        Assert.True(queue[0].Test);
    }

    [Fact]
    public void A_row_that_is_no_longer_queued_is_not_replaced_and_nothing_is_saved()
    {
        Store store = new();
        List<UsageEvent> queue = [Buy("a")]; // "x" was already sent

        Assert.False(UsageQueueEdit.TryReplace(queue, e => e.Id == "x", e => e with { Unverified = null }, store.Save));

        Assert.Equal(0, store.Saves);
        Assert.Equal(["a"], queue.Select(e => e.Id));
    }

    [Fact]
    public void Offline_the_row_stays_queued_across_the_replace_until_a_send_takes_it()
    {
        Store store = new();
        List<UsageEvent> queue = [];
        UsageQueueEdit.AddCapped(queue, [Buy("x", unverified: true)], 100, null, store.Save);
        UsageQueueEdit.TryReplace(queue, e => e.Id == "x", e => e with { Unverified = null }, store.Save);

        Assert.Single(store.Saved); // still one row, no send happened, the answer is in the stored copy
        Assert.Null(store.Saved[0].Unverified);
    }
}
