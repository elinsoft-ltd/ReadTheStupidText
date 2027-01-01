using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 788: the real <see cref="UsageQueueSender{TEvent}"/> over the real Windows file (stand-ins for MAUI in <c>UsageQueueSenderStubs.cs</c>): no count is lost or sent twice when the file cannot be read or saved.</summary>
public sealed class UsageQueueSenderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "usage-sender-" + Guid.NewGuid().ToString("N"));
    private readonly string _key = "queue-" + Guid.NewGuid().ToString("N");
    private readonly List<string?[]> _sent = [];
    private bool _telemetryKnown = true;

    private string FilePath => Path.Combine(_folder, "dino.usage.queue.json");

    public void Dispose()
    {
        UsageQueueStores.Stores.TryRemove(_key, out _);
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // A phone's preference as far as the sender can tell: it does not keep rows it could not save.
    private sealed class PreferenceLike : IUsageQueueStore
    {
        private string? _value;

        public bool Fail { get; set; }

        public string? Read() => _value;

        public void Write(string json) => _value = Fail ? throw new IOException("disk full") : json;

        public void Remove() => _value = Fail ? throw new IOException("disk full") : null;
    }

    private static UsageEvent Row(string id) =>
        UsageEvent.ForNoBook(UsageEventName.Purchase, UsageEvent.NoLanguage, "book.bought", 1, "1.0.0", AppPlatform.Windows, DateTimeOffset.UnixEpoch) with { Id = id };

    private UsageQueueFile WindowsFile() => new(FilePath, () => null, () => { });

    private static string?[] Stored(IUsageQueueStore store) => [.. UsageBatch.ParseQueue(store.Read()).Select(row => row.Id)];

    private UsageQueueSender<UsageEvent> Sender(IUsageQueueStore store)
    {
        UsageQueueStores.Stores[_key] = store;
        return new UsageQueueSender<UsageEvent>(new UsageQueueOptions<UsageEvent>(
            "https://example.invalid", _key + ".enabled", _key, "Test", 40, () => (true, 1.0), () => _telemetryKnown, Body, UsageBatch.ParseQueue, UsageBatch.QueueToJson, Roll: 0));
    }

    private string Body(IReadOnlyList<UsageEvent> batch)
    {
        _sent.Add([.. batch.Select(row => row.Id)]);
        return "[]";
    }

    private static bool Count(UsageQueueSender<UsageEvent> sender, string id) => sender.Enqueue((_, _) => Row(id));

    private void Waiting(IUsageQueueStore store, params string[] ids) => store.Write(UsageBatch.QueueToJson([.. ids.Select(Row)]));

    // A folder where the temporary file goes: every save fails until it is deleted.
    private void BlockSaves() => Directory.CreateDirectory(FilePath + ".tmp");

    private void AllowSaves() => Directory.Delete(FilePath + ".tmp");

    [Fact]
    public async Task Rows_in_a_file_locked_at_the_first_count_are_still_there_and_sent()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "only Windows refuses to read a file another handle holds");
        Waiting(WindowsFile(), "a", "b");
        UsageQueueSender<UsageEvent> sender = Sender(WindowsFile());
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(Count(sender, "locked"));
        }

        Assert.True(Count(sender, "c"));
        await sender.FlushAsync();

        Assert.Equal([["a", "b", "c"]], _sent);
    }

    [Fact]
    public async Task A_delivered_batch_that_could_not_be_saved_is_not_resent_or_backed_off_and_is_saved_at_the_next_flush()
    {
        Waiting(WindowsFile(), "a");
        UsageQueueSender<UsageEvent> sender = Sender(WindowsFile());
        BlockSaves();
        await sender.FlushAsync();
        AllowSaves();

        await sender.FlushAsync();
        Assert.Empty(Stored(WindowsFile()));
        Count(sender, "b");
        await sender.FlushAsync();

        Assert.Equal([["a"], ["b"]], _sent);
    }

    [Fact]
    public async Task Cleared_rows_that_could_not_be_saved_leave_the_file_at_the_next_flush()
    {
        Waiting(WindowsFile(), "a", "b");
        UsageQueueSender<UsageEvent> sender = Sender(WindowsFile());
        BlockSaves();
        sender.Enabled = false;
        AllowSaves();

        sender.Enabled = true;
        await sender.FlushAsync();

        Assert.Empty(Stored(WindowsFile()));
        Assert.Empty(_sent);
    }

    [Fact]
    public async Task A_count_that_could_not_be_saved_stays_queued_for_the_next_save()
    {
        _telemetryKnown = false; // nothing is sent, so the flush only saves
        UsageQueueSender<UsageEvent> sender = Sender(WindowsFile());
        BlockSaves();
        Assert.True(Count(sender, "a"));
        AllowSaves();

        await sender.FlushAsync();

        Assert.Equal(["a"], Stored(WindowsFile()));
    }

    [Fact]
    public void A_count_the_preference_could_not_save_is_dropped_as_before()
    {
        PreferenceLike store = new() { Fail = true };
        UsageQueueSender<UsageEvent> sender = Sender(store);
        Assert.False(Count(sender, "a"));
        store.Fail = false;

        Assert.True(Count(sender, "b"));

        Assert.Equal(["b"], Stored(store));
    }

    [Fact]
    public async Task A_delivered_batch_the_preference_could_not_save_backs_off_as_before()
    {
        PreferenceLike store = new();
        Waiting(store, "a");
        UsageQueueSender<UsageEvent> sender = Sender(store);
        store.Fail = true;
        await sender.FlushAsync();
        store.Fail = false;

        Count(sender, "b");
        await sender.FlushAsync();

        Assert.Equal([["a"]], _sent);
    }
}
