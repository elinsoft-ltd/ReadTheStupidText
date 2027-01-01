using System.Text.RegularExpressions;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>Slice 788: Windows keeps the counts not sent yet in a file and the phones in a preference, and the sender has no other way to its queue. Read from the source: no test project compiles the store picker, a MAUI file. The file itself runs in <see cref="UsageQueueFileTests"/>, the sender in <see cref="UsageQueueSenderTests"/>.</summary>
public class UsageQueueStoreWiringTests
{
    private static string Source(string name) =>
        Regex.Replace(File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "src", "Shared", "Sirous.Reading.Mobile.Shared", "Usage", name)), @"\s+", " ");

    [Fact]
    public void Windows_picks_the_file_and_the_other_platforms_the_preference()
    {
        string source = Source("UsageQueueStores.cs");

        Assert.Contains("#if WINDOWS return new UsageQueueFile(Path.Combine(FileSystem.AppDataDirectory, queueKey + \".json\"), preference.Read, preference.Remove); #else return preference; #endif", source);
        Assert.Single(Regex.Matches(source, "#if"));
        Assert.Contains("Read() => Preferences.Default.Get(key, (string?)null);", source);
        Assert.Contains("Write(string json) => Preferences.Default.Set(key, json);", source);
        Assert.Contains("Remove() => Preferences.Default.Remove(key);", source);
    }

    [Fact]
    public void The_sender_reads_writes_and_removes_its_queue_only_through_the_store()
    {
        string source = Source("UsageQueueSender.cs");

        Assert.Contains("_store ??= UsageQueueStores.For(options.QueueKey);", source);
        Assert.Contains("options.ParseQueue(Store().Read())", source);
        Assert.Contains("Store().Remove();", source);
        Assert.Contains("Store().Write(options.QueueToJson(queue));", source);
        Assert.Single(Regex.Matches(source, @"options\.QueueKey\b"));
    }
}
