using System.Diagnostics;

namespace DinoReader.Core;

/// <summary>Slice 739 A1: the closed list of stages a user's store download is timed in.</summary>
public enum StoreDownloadStage
{
    PurchaseCheck,
    BookFetch,
    BookImport,
    AudioFetch,
    AudioUnpack,
}

/// <summary>
/// Slice 739 A1: names the five stages and times one. A stage is reported to a sink the caller gives (the app's one place, which writes the device log and
/// later also counts it for analytics) only when it finished: a stage that throws or is cancelled reports nothing and the exception passes through unchanged.
/// </summary>
public static class StoreDownloadStages
{
    /// <summary>The log line's prefix, shared by the stage lines and the total.</summary>
    public const string LinePrefix = "[StoreTime]";

    /// <summary>The name of the whole-download line; log-only, not one of <see cref="StoreDownloadStage"/>.</summary>
    public const string TotalName = "total";

    /// <summary>The stage's wire name (the analytics detail will use the same).</summary>
    public static string NameOf(StoreDownloadStage stage) => stage switch
    {
        StoreDownloadStage.PurchaseCheck => "purchase_check",
        StoreDownloadStage.BookFetch => "book_fetch",
        StoreDownloadStage.BookImport => "book_import",
        StoreDownloadStage.AudioFetch => "audio_fetch",
        StoreDownloadStage.AudioUnpack => "audio_unpack",
        _ => throw new ArgumentOutOfRangeException(nameof(stage)),
    };

    /// <summary>One log line: the name and whole milliseconds, nothing about the book or the user.</summary>
    public static string Line(string name, TimeSpan elapsed) => $"{LinePrefix} stage={name} ms={(long)elapsed.TotalMilliseconds}";

    /// <summary>A moment to time from; hand it to <see cref="Report"/>.</summary>
    public static long Start() => Stopwatch.GetTimestamp();

    /// <summary>Tells <paramref name="sink"/> how long <paramref name="stage"/> has taken since <paramref name="startedAt"/>.</summary>
    public static void Report(StoreDownloadStage stage, long startedAt, Action<StoreDownloadStage, TimeSpan> sink) =>
        sink(stage, Stopwatch.GetElapsedTime(startedAt));

    public static async Task<T> TimeAsync<T>(StoreDownloadStage stage, Func<Task<T>> work, Action<StoreDownloadStage, TimeSpan> sink)
    {
        long started = Start();
        T result = await work();
        Report(stage, started, sink);
        return result;
    }

    public static async Task TimeAsync(StoreDownloadStage stage, Func<Task> work, Action<StoreDownloadStage, TimeSpan> sink)
    {
        long started = Start();
        await work();
        Report(stage, started, sink);
    }
}
