using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 C1c: the saved store list is read and parsed once per launch and shared; a save replaces it; a load that began before a save never overwrites it.
public sealed class SavedListMemoryTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static StoreItem Item(string id) => new(id, "Made-up book " + id, "en", 1, 1, 5, 3, null, "https://x/" + id);

    private static IReadOnlyDictionary<string, StoreItem> Listed(params string[] ids) => SavedListMemory.IndexOf(ids.Select(Item));

    private sealed class Counting(IReadOnlyDictionary<string, StoreItem> result)
    {
        public int Loads;

        public IReadOnlyDictionary<string, StoreItem> Load()
        {
            Interlocked.Increment(ref Loads);
            return result;
        }
    }

    [Fact]
    public async Task The_file_is_read_and_parsed_once_for_several_callers()
    {
        var source = new Counting(Listed("a", "b"));
        var memory = new SavedListMemory(source.Load);
        memory.Start();

        Assert.Equal(2, memory.Current.Count);
        Assert.Equal(2, (await memory.GetAsync()).Count);
        Assert.Equal(2, memory.Current.Count);
        Assert.Equal(2, (await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => memory.GetAsync()))).Sum(list => list.Count) / 8);
        Assert.Equal(1, source.Loads);
    }

    [Fact]
    public void Nothing_is_read_until_started_or_asked()
    {
        var source = new Counting(Listed("a"));
        var memory = new SavedListMemory(source.Load);

        Assert.Equal(0, source.Loads);
        Assert.Single(memory.Current);
        Assert.Equal(1, source.Loads);
    }

    [Fact]
    public void The_newest_save_wins_in_memory_and_is_not_parsed_again()
    {
        var source = new Counting(Listed("old"));
        var memory = new SavedListMemory(source.Load);
        Assert.True(memory.Current.ContainsKey("old"));

        Assert.True(memory.Save(Listed("new1", "new2"), () => true));

        Assert.Equal(["new1", "new2"], memory.Current.Keys);
        Assert.Equal(1, source.Loads);
    }

    [Fact]
    public async Task A_load_begun_before_a_save_does_not_overwrite_it()
    {
        using var inside = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var memory = new SavedListMemory(() =>
        {
            inside.Set();
            Assert.True(release.Wait(Patience, TestContext.Current.CancellationToken));
            return Listed("older");
        });
        memory.Start();
        Assert.True(inside.Wait(Patience, TestContext.Current.CancellationToken));

        Task<bool> save = Task.Run(() => memory.Save(Listed("newer"), () => true), TestContext.Current.CancellationToken);
        Assert.True(await save);
        release.Set();

        Assert.Equal(["newer"], (await memory.GetAsync()).Keys);
        Assert.Equal(["newer"], memory.Current.Keys);
    }

    [Fact]
    public async Task Two_saves_leave_the_later_one_whichever_finishes_its_write_first()
    {
        var memory = new SavedListMemory(() => Listed());
        using var firstInside = new ManualResetEventSlim();
        using var releaseFirst = new ManualResetEventSlim();

        Task<bool> first = Task.Run(() => memory.Save(Listed("first"), () =>
        {
            firstInside.Set();
            Assert.True(releaseFirst.Wait(Patience));
            return true;
        }));
        Assert.True(firstInside.Wait(Patience, TestContext.Current.CancellationToken));
        Task<bool> second = Task.Run(() => memory.Save(Listed("second"), () => true)); // asks while the first still writes: it takes its turn after it
        await Task.Delay(100, TestContext.Current.CancellationToken);
        releaseFirst.Set();
        await Task.WhenAll(first, second);

        Assert.Equal(["second"], memory.Current.Keys);
    }

    [Fact]
    public void Saves_one_after_another_leave_the_last()
    {
        var memory = new SavedListMemory(() => Listed());
        memory.Save(Listed("one"), () => true);
        memory.Save(Listed("two"), () => true);
        Assert.Equal(["two"], memory.Current.Keys);
    }

    [Fact]
    public void A_failed_save_keeps_the_old_copy()
    {
        var memory = new SavedListMemory(() => Listed("kept"));
        Assert.Single(memory.Current);

        Assert.False(memory.Save(Listed("lost"), () => false));
        Assert.Throws<IOException>(() => memory.Save(Listed("lost"), () => throw new IOException("disk full")));

        Assert.Equal(["kept"], memory.Current.Keys);
        Assert.True(memory.Save(Listed("later"), () => true)); // the lock was let go: a later save works
        Assert.Equal(["later"], memory.Current.Keys);
    }

    [Fact]
    public async Task A_damaged_empty_or_missing_file_is_an_empty_list_read_once()
    {
        var source = new Counting(Listed()); // the loader's answer for a damaged, empty or missing file
        var memory = new SavedListMemory(source.Load);

        Assert.Empty(memory.Current);
        Assert.Empty(await memory.GetAsync());
        Assert.Empty(memory.Current);
        Assert.Equal(1, source.Loads);
    }

    [Fact]
    public async Task A_load_that_throws_is_told_once_and_never_read_again_by_a_synchronous_ask_Slice801()
    {
        int calls = 0;
        var failures = new List<Exception>();
        var memory = new SavedListMemory(() => ++calls == 1 ? throw new IOException("locked") : Listed("a"), failures.Add);

        Assert.Empty(memory.Current);
        Assert.Empty(memory.Current);
        Assert.Equal(1, calls);
        Assert.Single(failures);
        Assert.True(memory.IsSettled); // the shelf draws its closed covers, as a tap answers
        Assert.False(memory.IsLoaded);

        Assert.Equal(["a"], (await memory.GetAsync()).Keys); // a background ask reads again
        Assert.Equal(["a"], memory.Current.Keys);
    }

    [Fact]
    public async Task A_load_that_throws_gives_an_empty_list_to_an_async_caller_too()
    {
        int calls = 0;
        var memory = new SavedListMemory(() => ++calls == 1 ? throw new InvalidOperationException("x") : Listed("a"));

        Assert.Empty(await memory.GetAsync());
        Assert.Equal(["a"], (await memory.GetAsync()).Keys);
    }

    [Fact]
    public void A_caller_never_waits_longer_than_the_wait_given_and_the_empty_answer_is_not_kept()
    {
        using var release = new ManualResetEventSlim();
        var memory = new SavedListMemory(() =>
        {
            release.Wait(Patience);
            return Listed("slow");
        }, wait: TimeSpan.FromMilliseconds(50));

        Assert.Empty(memory.Current); // gave up
        release.Set();

        Assert.True(SpinWait.SpinUntil(() => memory.Current.ContainsKey("slow"), Patience)); // the load finished and is kept
    }

    [Fact]
    public void The_load_never_runs_on_the_callers_thread_so_a_blocked_caller_cannot_deadlock_it()
    {
        int callerThread = Environment.CurrentManagedThreadId;
        int loadThread = -1;
        var memory = new SavedListMemory(() =>
        {
            loadThread = Environment.CurrentManagedThreadId;
            return Listed("a");
        });
        var context = new SingleThreadContext();
        SynchronizationContext? before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            Assert.Single(memory.Current); // blocks this thread, whose context nothing is pumping: the load must not need it
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }

        Assert.NotEqual(callerThread, loadThread);
        Assert.Equal(0, context.Posted);
    }

    [Fact]
    public async Task Nothing_is_read_until_a_start_or_an_ask_and_then_it_is_loaded()
    {
        var source = new Counting(Listed("a"));
        var memory = new SavedListMemory(source.Load);

        Assert.False(memory.IsLoaded);
        Assert.Equal(0, source.Loads);

        await memory.GetAsync().WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.True(memory.IsLoaded);
        Assert.Equal(1, source.Loads);
    }

    private sealed class SingleThreadContext : SynchronizationContext
    {
        public int Posted;

        public override void Post(SendOrPostCallback d, object? state) => Interlocked.Increment(ref Posted);
    }

    [Fact]
    public async Task An_action_runs_only_while_the_list_given_is_still_the_one_in_memory()
    {
        IReadOnlyDictionary<string, StoreItem> loaded = Listed("a");
        var memory = new SavedListMemory(() => loaded);
        Assert.Same(loaded, await memory.GetAsync());
        int ran = 0;

        Assert.True(memory.RunIfCurrent(loaded, () => ran++));

        IReadOnlyDictionary<string, StoreItem> newer = Listed("a", "b");
        Assert.True(memory.Save(newer, () => true));
        Assert.False(memory.RunIfCurrent(loaded, () => ran++));
        Assert.Equal(1, ran);
    }

    [Fact]
    public async Task An_action_waits_for_a_save_that_holds_the_lock()
    {
        var memory = new SavedListMemory(() => Listed("a"));
        IReadOnlyDictionary<string, StoreItem> saved = Listed("s");
        var inside = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        Task save = Task.Run(() => memory.Save(saved, () =>
        {
            inside.SetResult();
            release.Task.Wait(Patience);
            return true;
        }), TestContext.Current.CancellationToken);
        await inside.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        int ran = 0;
        Task run = Task.Run(() => memory.RunIfCurrent(saved, () => ran++), TestContext.Current.CancellationToken);

        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.False(run.IsCompleted); // the action is behind the save, never between its file move and its memory swap
        release.SetResult();
        await Task.WhenAll(save, run).WaitAsync(Patience, TestContext.Current.CancellationToken);
        Assert.Equal(1, ran);
    }

    [Fact]
    public void An_index_keeps_saved_order_ignores_case_and_lets_a_later_entry_replace_an_earlier_one_in_place()
    {
        StoreItem later = Item("A");
        IReadOnlyDictionary<string, StoreItem> index = SavedListMemory.IndexOf([Item("a"), Item("b"), later]);

        Assert.Equal(["a", "b"], index.Keys);
        Assert.Same(later, index["a"]);
        Assert.True(index.ContainsKey("B"));
    }
}
