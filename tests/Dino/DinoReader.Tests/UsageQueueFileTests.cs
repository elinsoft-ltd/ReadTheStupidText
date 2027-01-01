using System.Text;
using DinoReader.Core;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader.Tests;

/// <summary>Slice 788: the Windows file that keeps the counts not sent yet, on real files in a temporary folder, with the preference value of an earlier version as a plain field.</summary>
public sealed class UsageQueueFileTests : IDisposable
{
    private const int WindowsPreferenceLimitBytes = 8 * 1024; // ApplicationData.LocalSettings: "Each setting can be up to 8K bytes in size"

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "usage-queue-" + Guid.NewGuid().ToString("N"));
    private string? _old;

    private string FilePath => Path.Combine(_folder, "dino.usage.queue.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // A new one is what the next launch sees.
    private UsageQueueFile Launch() => new(FilePath, () => _old, () => _old = null);

    /// <summary>A count with every field <c>UsageCounter.Stamp</c> sets, as a Windows visit makes them.</summary>
    private static UsageEvent Row(int seq) =>
        UsageEvent.ForNoBook(UsageEventName.ReorderMoved, UsageEvent.NoLanguage, "", 1, "1.150.16", AppPlatform.Windows, new DateTimeOffset(2026, 12, 31, 1, 39, 7, TimeSpan.Zero)) with
        {
            Session = "0123456789abcdef0123456789abcdef",
            Seq = seq,
            UiLang = "en",
            InstallAge = UsageContext.InstallAgeOf(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), 30),
            LaunchNo = UsageContext.LaunchNoOf(30),
            SinceLaunch = 40 + seq,
            Screen = UiScreens.Shelf,
            ListenNo = UsageContext.ListenNoOf(12),
            PlanState = UsageContext.PlanPaid,
        };

    private static List<UsageEvent> Rows(int count) => [.. Enumerable.Range(1, count).Select(Row)];

    private static List<UsageEvent> Read(UsageQueueFile store) => UsageBatch.ParseQueue(store.Read());

    private static void Save(UsageQueueFile store, IReadOnlyList<UsageEvent> queue)
    {
        if (queue.Count == 0)
        {
            store.Remove();
            return;
        }

        store.Write(UsageBatch.QueueToJson(queue));
    }

    [Fact]
    public void Twelve_ordinary_counts_are_more_than_one_Windows_preference_holds()
    {
        string json = UsageBatch.QueueToJson(Rows(12));

        TestContext.Current.TestOutputHelper?.WriteLine($"12 counts: {json.Length} characters, {Encoding.Unicode.GetByteCount(json)} bytes as Windows keeps them");
        Assert.True(Encoding.Unicode.GetByteCount(json) > WindowsPreferenceLimitBytes, $"{json.Length} characters");
    }

    [Fact]
    public void A_queue_far_over_8_KB_is_stored_and_read_back_whole()
    {
        List<UsageEvent> queue = Rows(200);

        Save(Launch(), queue);

        Assert.True(new FileInfo(FilePath).Length > 4 * WindowsPreferenceLimitBytes);
        Assert.Equal(queue, Read(Launch()));
    }

    [Fact]
    public void Counts_waiting_from_the_installed_version_are_taken_over_once()
    {
        _old = UsageBatch.QueueToJson(Rows(3));
        UsageQueueFile store = Launch();
        List<UsageEvent> queue = Read(store);
        Assert.Equal(Rows(3), queue);

        UsageQueueEdit.AddCapped(queue, [Row(4)], 200, null, q => Save(store, q));

        Assert.Null(_old);
        Assert.Equal(Rows(4), Read(Launch()));
    }

    [Fact]
    public void Sent_counts_do_not_come_back_when_the_old_value_could_not_be_deleted()
    {
        _old = UsageBatch.QueueToJson(Rows(3));
        var stuck = new UsageQueueFile(FilePath, () => _old, () => throw new InvalidOperationException("settings locked"));
        Assert.Equal(3, Read(stuck).Count);

        Save(stuck, []); // all three were sent; the old value stays behind

        Assert.NotNull(_old);
        UsageQueueFile next = Launch();
        Assert.Empty(Read(next));
        Save(next, Rows(1));
        Assert.Null(_old); // and the next save deletes it after all
    }

    [Fact]
    public void Switching_off_forgets_the_file_and_the_old_value()
    {
        _old = UsageBatch.QueueToJson(Rows(3));
        Save(Launch(), []); // cleared before anything was read
        Assert.Null(_old);
        Assert.Empty(Read(Launch()));

        Save(Launch(), Rows(5));
        Save(Launch(), []);

        Assert.Empty(Read(Launch()));
        Assert.Equal(0, new FileInfo(FilePath).Length);
    }

    [Fact]
    public void A_kill_in_the_middle_of_a_write_keeps_the_last_whole_queue()
    {
        Save(Launch(), Rows(3));
        File.WriteAllText(FilePath + ".tmp", UsageBatch.QueueToJson(Rows(4))[..100]);

        UsageQueueFile store = Launch();
        Assert.Equal(Rows(3), Read(store));
        Save(store, Rows(4));

        Assert.Equal(Rows(4), Read(Launch()));
        Assert.Equal([FilePath], Directory.GetFiles(_folder));
    }

    [Fact]
    public void A_kill_in_the_middle_of_the_first_write_keeps_the_old_value()
    {
        _old = UsageBatch.QueueToJson(Rows(3));
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath + ".tmp", "[{\"name\":");

        Assert.Equal(Rows(3), Read(Launch()));
    }

    [Theory]
    [InlineData("[{\"name\":\"reorder_mo")]
    [InlineData("\0\0\0\0")]
    [InlineData("")]
    public void A_damaged_file_is_an_empty_queue_and_later_counts_are_kept(string damaged)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, damaged);
        UsageQueueFile store = Launch();
        Assert.Empty(Read(store));

        Save(store, Rows(2));

        Assert.Equal(Rows(2), Read(Launch()));
    }

    [Fact]
    public void A_file_that_cannot_be_opened_is_not_an_empty_queue_and_is_read_once_it_is_free()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "only Windows refuses to read a file another handle holds");
        Save(Launch(), Rows(2));
        UsageQueueFile store = Launch();
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Throws<IOException>(() => store.Read());
        }

        Assert.Equal(Rows(2), Read(store));
    }

    // Held without delete sharing: it can be read, but nothing can be moved over it.
    private FileStream HoldAgainstAMove() => File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

    [Fact]
    public void A_file_held_for_a_moment_is_saved_by_trying_the_move_again()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "only Windows refuses to move over a file another handle holds");
        Save(Launch(), Rows(1));
        using FileStream held = HoldAgainstAMove();
        List<int> pauses = [];
        var store = new UsageQueueFile(FilePath, () => null, () => { }, ms =>
        {
            pauses.Add(ms);
            held.Dispose();
        });

        Save(store, Rows(2));

        Assert.Equal(Rows(2), Read(Launch()));
        Assert.Single(pauses);
    }

    [Fact]
    public void A_file_held_all_along_fails_the_save_after_under_50_ms_of_pauses()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "only Windows refuses to move over a file another handle holds");
        Save(Launch(), Rows(1));
        List<int> pauses = [];
        using (HoldAgainstAMove())
        {
            var store = new UsageQueueFile(FilePath, () => null, () => { }, pauses.Add);
            Assert.ThrowsAny<Exception>(() => Save(store, Rows(2)));
        }

        Assert.InRange(pauses.Sum(), 1, 49);
        Assert.Equal(Rows(1), Read(Launch()));
    }

    [Fact]
    public void A_failed_write_rolls_the_count_back_and_keeps_what_was_stored()
    {
        UsageQueueFile store = Launch();
        List<UsageEvent> queue = Rows(2);
        Save(store, queue);
        Directory.CreateDirectory(FilePath + ".tmp"); // a folder where the temporary file goes: the write fails on every system

        Assert.ThrowsAny<Exception>(() => UsageQueueEdit.AddCapped(queue, [Row(3)], 200, null, q => Save(store, q)));

        Assert.Equal(Rows(2), queue);
        Assert.Equal(Rows(2), Read(Launch()));
        Directory.Delete(FilePath + ".tmp");
        UsageQueueEdit.AddCapped(queue, [Row(3)], 200, null, q => Save(store, q));
        Assert.Equal(Rows(3), Read(Launch()));
    }

    [Fact]
    public void A_failed_first_write_keeps_the_old_value()
    {
        _old = UsageBatch.QueueToJson(Rows(2));
        Directory.CreateDirectory(FilePath + ".tmp");

        Assert.ThrowsAny<Exception>(() => Save(Launch(), Rows(3)));

        Assert.Equal(Rows(2), Read(Launch()));
    }
}
