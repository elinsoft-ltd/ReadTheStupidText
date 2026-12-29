// Slice 743 A1 probe (removed before review).
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Core;

/// <summary>Slice 739 B6: which file of a store download a <c>store_download_resume</c> count is about.</summary>
public enum ResumeFile
{
    Book,
    Audio,
}

/// <summary>Slice 739 B6: how a download that was cut ended: continued from the bytes on disk, started again from zero, or given up after the retries.</summary>
public enum ResumeOutcome
{
    Resumed,
    Restarted,
    GaveUp,
}

/// <summary>Slice 739 B6: the closed wire names of the <c>store_download_resume</c> detail (<c>&lt;file&gt;:&lt;outcome&gt;</c>); <c>worker/events/lists.ts</c> lists the same.</summary>
public static class ResumeWire
{
    public static string NameOf(ResumeFile file) => file switch
    {
        ResumeFile.Book => "book",
        ResumeFile.Audio => "audio",
        _ => throw new ArgumentOutOfRangeException(nameof(file)),
    };

    public static string NameOf(ResumeOutcome outcome) => outcome switch
    {
        ResumeOutcome.Resumed => "resumed",
        ResumeOutcome.Restarted => "restarted",
        ResumeOutcome.GaveUp => "gave_up",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
    };

    public static string Detail(ResumeFile file, ResumeOutcome outcome) => $"{NameOf(file)}:{NameOf(outcome)}";
}

/// <summary>
/// Slice 739 B1: what one file's attempts did, so the end of the download reports ONE outcome: <see cref="ResumeOutcome.Resumed"/> when some attempt finished by continuing from disk,
/// <see cref="ResumeOutcome.Restarted"/> when a part had to be thrown away (and no attempt resumed), <see cref="ResumeOutcome.GaveUp"/> when the retries ran out. A clean download reports nothing.
/// </summary>
public sealed class ResumeTally(Action<ResumeOutcome>? report = null, DownloadRunState? run = null)
{
    /// <summary>Slice 739 D4: the run this file belongs to, told when its retry wait starts and ends (the book's only; an audio pack's tally has none).</summary>
    internal DownloadRunState? Run { get; } = run;

    public bool Resumed { get; private set; }

    public bool Restarted { get; private set; }

    public bool GaveUp { get; private set; }

    internal void MarkResumed() => Resumed = true;

    internal void MarkRestarted() => Restarted = true;

    internal void Finish()
    {
        if (Resumed)
        {
            report?.Invoke(ResumeOutcome.Resumed);
        }
        else if (Restarted)
        {
            report?.Invoke(ResumeOutcome.Restarted);
        }
    }

    internal void GiveUp()
    {
        GaveUp = true;
        report?.Invoke(ResumeOutcome.GaveUp);
    }
}

/// <summary>Slice 739 B1: the part file's length is not the length the server declared. The part is already deleted, so the next try starts clean.</summary>
public sealed class ResumeLengthException(long length, long expected) : IOException($"The download is {length} bytes, the server said {expected}.");

/// <summary>Slice 739 B1: the ETag and total length of a part file, kept beside it (<c>&lt;part&gt;.meta</c>).</summary>
public sealed record PartMeta(string ETag, long Total);

/// <summary>Slice 739 B1: everything one resumable fetch needs; the app supplies the real send, the disk and the stall rule, a test supplies a fake handler.</summary>
public sealed class ResumeFetch
{
    /// <summary>Sends the GET (the app's request with its purchase proof), letting <c>decorate</c> add the Range headers.</summary>
    public required Func<Action<HttpRequestMessage>, CancellationToken, Task<GuardedResponse>> Send { get; init; }

    /// <summary>Throws for any status the fetch does not handle itself (the refusals 402, 403, 404, a 400 message, any other failure).</summary>
    public required Func<GuardedResponse, CancellationToken, Task> EnsureSuccess { get; init; }

    public required string PartPath { get; init; }

    public required long Cap { get; init; }

    public int BufferBytes { get; init; } = 81920;

    public TimeSpan StallTimeout { get; init; } = StoreDownloadRun.StallTimeout;

    /// <summary>Bytes so far INCLUDING what was already on disk, and the total when known: the bar never goes back to zero on a resume.</summary>
    public Action<long, long?>? OnBytes { get; init; }

    /// <summary>Opens the part file (append or truncate); the app wraps a disk failure as its storage failure.</summary>
    public Func<string, bool, Stream> OpenPart { get; init; } = (path, append) => new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write);

    public Func<Stream, ReadOnlyMemory<byte>, CancellationToken, Task> Write { get; init; } = async (target, bytes, cancel) => await target.WriteAsync(bytes, cancel);

    public required ResumeTally Tally { get; init; }
}

/// <summary>
/// Slice 739 B1/B2: one attempt at a download that carries on from the bytes on disk. A part has a fixed name and a <c>.meta</c> sidecar (strong ETag and total length); the next attempt asks <c>Range: bytes=n-</c> with
/// <c>If-Range: &lt;etag&gt;</c>. 206 appends, 200 starts again, 416 or a wrong length deletes and starts again, a different ETag is never used. Without a strong ETag and a known length nothing is resumed.
/// </summary>
public static class ResumableDownload
{
    public const string MetaExtension = ".meta";

    public static string MetaPathOf(string part) => part + MetaExtension;

    /// <summary>Deletes the part and its sidecar; never throws for a file that is gone.</summary>
    public static void DeletePart(string part)
    {
        DeleteQuietly(part);
        DeleteQuietly(MetaPathOf(part));
    }

    /// <summary>Fetches into <see cref="ResumeFetch.PartPath"/>; on return the file is whole (its length is the server's). A drop leaves the part and its sidecar for the next call.</summary>
    public static async Task FetchAsync(ResumeFetch fetch, CancellationToken cancel)
    {
        for (bool mayResume = true; ; mayResume = false)
        {
            PartMeta? meta = mayResume ? UsableMeta(fetch) : null;
            if (meta is null)
            {
                DeletePart(fetch.PartPath);
            }

            if (await AttemptAsync(fetch, meta, cancel))
            {
                return;
            }
        }
    }

    // The sidecar's numbers say the part can continue: it exists, is not empty, is shorter than the total and within the cap.
    private static PartMeta? UsableMeta(ResumeFetch fetch)
    {
        try
        {
            if (!File.Exists(fetch.PartPath) || !File.Exists(MetaPathOf(fetch.PartPath)))
            {
                return null;
            }

            PartMeta? meta = JsonSerializer.Deserialize<PartMeta>(File.ReadAllText(MetaPathOf(fetch.PartPath)));
            long length = new FileInfo(fetch.PartPath).Length;
            bool fits = meta is { ETag.Length: > 0 } && length > 0 && length < meta.Total && meta.Total <= fetch.Cap;
            return fits ? meta : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // no-fallback: an unreadable sidecar means the part cannot be trusted; it is deleted and the download starts clean
            return null;
        }
    }

    // True when the file is whole; false when the part had to be thrown away and the caller starts clean.
    private static async Task<bool> AttemptAsync(ResumeFetch fetch, PartMeta? meta, CancellationToken cancel)
    {
        long offset = meta is null ? 0 : new FileInfo(fetch.PartPath).Length;
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stall.CancelAfter(fetch.StallTimeout);
        using GuardedResponse response = await fetch.Send(request => AddRange(request, offset, meta), stall.Token);
        HttpStatusCode status = response.Message.StatusCode;
        if (meta is not null && status == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            return Discard(fetch);
        }

        bool partial = meta is not null && status == HttpStatusCode.PartialContent;
        if (!partial && status != HttpStatusCode.OK)
        {
            await fetch.EnsureSuccess(response, stall.Token);
            throw new HttpRequestException($"Unexpected answer {(int)status}.", null, status);
        }

        if (partial && !SameFile(response.Message, offset, meta!))
        {
            return Discard(fetch);
        }

        if (!partial && meta is not null)
        {
            fetch.Tally.MarkRestarted(); // the server sent the whole file again (a changed file, or no Range support)
        }

        long? total = partial ? meta!.Total : response.Message.Content.Headers.ContentLength;
        StoreDownloadRun.ThrowIfOverCap(total, fetch.Cap);
        if (!partial)
        {
            DeletePart(fetch.PartPath); // Slice 739b review 3: old bytes never sit beside the new ETag, even if the app is killed before the part is opened
            WriteMeta(fetch, response.Message, total);
        }

        await CopyAsync(fetch, response, offset, total, partial, stall);
        return Complete(fetch, total, partial);
    }

    private static async Task CopyAsync(ResumeFetch fetch, GuardedResponse response, long offset, long? total, bool append, CancellationTokenSource stall)
    {
        await using Stream body = await response.OpenBodyAsync(fetch.StallTimeout, stall.Token);
        await using Stream file = fetch.OpenPart(fetch.PartPath, append);
        await StoreBodyReader.CopyAsync(body, fetch.Cap - offset, fetch.BufferBytes, (chunk, token) => fetch.Write(file, chunk, token), done =>
        {
            stall.CancelAfter(fetch.StallTimeout);
            fetch.OnBytes?.Invoke(offset + done, total);
        }, stall.Token);
    }

    private static bool Complete(ResumeFetch fetch, long? total, bool partial)
    {
        long length = new FileInfo(fetch.PartPath).Length;
        if (total is { } expected && length != expected)
        {
            DeletePart(fetch.PartPath);
            throw new ResumeLengthException(length, expected);
        }

        DeleteQuietly(MetaPathOf(fetch.PartPath));
        if (partial)
        {
            fetch.Tally.MarkResumed();
        }

        return true;
    }

    private static bool Discard(ResumeFetch fetch)
    {
        DeletePart(fetch.PartPath);
        fetch.Tally.MarkRestarted();
        return false;
    }

    private static void AddRange(HttpRequestMessage request, long offset, PartMeta? meta)
    {
        if (meta is null)
        {
            return;
        }

        request.Headers.Range = new RangeHeaderValue(offset, null);
        request.Headers.IfRange = new RangeConditionHeaderValue(new EntityTagHeaderValue(meta.ETag));
    }

    // The 206 continues exactly where the part ends, of a file of the same total length and (when it names one) the same ETag.
    private static bool SameFile(HttpResponseMessage response, long offset, PartMeta meta)
    {
        ContentRangeHeaderValue? range = response.Content.Headers.ContentRange;
        EntityTagHeaderValue? tag = response.Headers.ETag;
        return range is { From: { } from, Length: { } length } && from == offset && length == meta.Total && (tag is null || tag.Tag == meta.ETag);
    }

    // Only a strong ETag and a known length can be asked for again; anything else leaves no sidecar, so the part is never continued.
    private static void WriteMeta(ResumeFetch fetch, HttpResponseMessage response, long? total)
    {
        EntityTagHeaderValue? tag = response.Headers.ETag;
        if (tag is { IsWeak: false } && total is > 0)
        {
            File.WriteAllText(MetaPathOf(fetch.PartPath), JsonSerializer.Serialize(new PartMeta(tag.Tag, total.Value)));
        }
        else
        {
            DeleteQuietly(MetaPathOf(fetch.PartPath));
        }
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // no-fallback: housekeeping delete of a temp file; a leftover is judged again by the next start
        }
    }
}

/// <summary>Slice 739 B3: a drop or stall is tried again by itself with growing waits; coming back online tries at once; a refusal is never retried here.</summary>
public static class ResumeRetry
{
    /// <summary>The pauses before each retry (2, 5, 10, 20 s); after the last one the failure goes to the caller and the row shows Try again.</summary>
    public static readonly IReadOnlyList<TimeSpan> Waits = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20)];

    public static TimeSpan? NextWait(int retriesDone) => retriesDone >= 0 && retriesDone < Waits.Count ? Waits[retriesDone] : null;

    /// <summary>
    /// True for a connection that dropped or stalled (a timeout, a stall's cancel nobody asked for, a cut body, a missing or 5xx answer, a wrong length), which keeps its part file.
    /// False for the grown-up's cancel, a refusal or any other 4xx (402, 403, 404 stay with <c>PurchaseLagRetry</c>), a package over the cap and anything else.
    /// </summary>
    public static bool IsDrop(Exception ex, bool callerCancelled) => ex switch
    {
        OperationCanceledException => !callerCancelled,
        TimeoutException => true,
        HttpRequestException http => http.StatusCode is null || (int)http.StatusCode >= 500,
        IOException io => io.Message != StoreDownloadRun.TooLargeMessage,
        _ => false,
    };

    /// <summary>
    /// Runs <paramref name="attempt"/>; a drop is retried after <see cref="Waits"/> or at once when
    /// <paramref name="backOnline"/> completes. Reports the file's one outcome through <paramref name="tally"/>.
    /// </summary>
    public static async Task RunAsync(Func<Task> attempt, Func<Exception, bool> isDrop, Func<TimeSpan, CancellationToken, Task> delay, Func<CancellationToken, Task> backOnline, ResumeTally tally, CancellationToken cancel)
    {
        for (int retries = 0; ; retries++)
        {
            TimeSpan wait;
            try
            {
                await attempt();
                tally.Finish();
                return;
            }
            catch (Exception ex) when (!cancel.IsCancellationRequested && isDrop(ex))
            {
                // no-fallback: a dropped or stalled connection is tried again from the bytes on disk; the failure that is left after the last retry reaches the caller, who reports it
                if (NextWait(retries) is not { } next)
                {
                    tally.GiveUp();
                    throw;
                }

                wait = next;
            }

            tally.Run?.SetNetworkWait(true); // Slice 739 D4: only so a Cancel pressed now is counted as a network wait
            try
            {
                await WaitAsync(wait, delay, backOnline, cancel); // no UI state of its own: the row keeps its normal downloading look and Cancel ends this wait at once
            }
            finally
            {
                tally.Run?.SetNetworkWait(false);
            }
        }
    }

    private static async Task WaitAsync(TimeSpan wait, Func<TimeSpan, CancellationToken, Task> delay, Func<CancellationToken, Task> backOnline, CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        Task timer = delay(wait, stop.Token);
        Task online = backOnline(stop.Token);
        Task first = await Task.WhenAny(timer, online);
        stop.Cancel();
        try
        {
            await Task.WhenAll(timer, online);
        }
        catch (OperationCanceledException) when (first.IsCompletedSuccessfully)
        {
            // no-fallback: the other of the two waits was cancelled because this one finished first
        }
    }
}

/// <summary>What a start of the app does with a part file it finds (Slice 739 B4).</summary>
public enum PartVerdict
{
    Keep,
    Delete,
}

/// <summary>Slice 739 B1/B4/B5: the names of part files and the rules for which ones may be continued.</summary>
public static partial class PartFiles
{
    /// <summary>A part older than this is deleted, whatever it is.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

    private const string PartExtension = ".part";

    /// <summary>A book package's part: fixed per book, version and picture size, so a file of another version or size is never continued and a quick package's bytes are never the standard one's.</summary>
    public static string BookPart(string bookId, int version, PictureSize size) => $"{bookId}-v{version}-{SizeWord(size)}{PartExtension}";

    /// <summary>An audio pack's part: fixed per book, language and pack version.</summary>
    public static string PackPart(string bookId, string language, int version) => $"{bookId.ToLowerInvariant()}-{language}-v{version}{PartExtension}";

    /// <summary>The sidecar of a part file name is judged with its part: <c>x.part.meta</c> answers as <c>x.part</c>.</summary>
    public static string PartNameOf(string fileName) => fileName.EndsWith(ResumableDownload.MetaExtension, StringComparison.OrdinalIgnoreCase) ? fileName[..^ResumableDownload.MetaExtension.Length] : fileName;

    /// <summary>True for a file (part or sidecar) of one of this book's package parts.</summary>
    public static bool IsBookPart(string fileName, string bookId) => BookPartVersion(PartNameOf(fileName), bookId) is not null;

    /// <summary>
    /// What to do with a book package part found at the start of a download or of the app: deleted when it is a part of the old naming (a random name that can never be continued), older than <see cref="MaxAge"/>,
    /// or of another version than <paramref name="currentVersion"/> (when the listing is known); kept otherwise.
    /// </summary>
    public static PartVerdict JudgeBookPart(string fileName, string bookId, int? currentVersion, TimeSpan age)
    {
        string name = PartNameOf(fileName);
        if (age > MaxAge || LeftoverParts.IsPartOf(name, bookId))
        {
            return PartVerdict.Delete;
        }

        int? version = BookPartVersion(name, bookId);
        return version is null || (currentVersion is { } current && version != current) ? PartVerdict.Delete : PartVerdict.Keep;
    }

    /// <summary>The same rule for an audio pack part: deleted when too old, of the old naming, or when its version is not newer than the installed one (<paramref name="installedVersion"/>, null for none).</summary>
    public static PartVerdict JudgePackPart(string fileName, TimeSpan age, Func<string, string, int?> installedVersionOf)
    {
        Match match = PackPartName().Match(PartNameOf(fileName));
        if (age > MaxAge || !match.Success)
        {
            return PartVerdict.Delete;
        }

        int version = int.Parse(match.Groups["version"].Value);
        return installedVersionOf(match.Groups["book"].Value, match.Groups["language"].Value) is { } installed && installed >= version ? PartVerdict.Delete : PartVerdict.Keep;
    }

    /// <summary>
    /// Slice 739b review 2: the start-of-app sweep of the book download folder. Deletes a file that is not a part of the current naming, a part older than <see cref="MaxAge"/>, a part of another version than the listing's
    /// (when <paramref name="listedVersionOf"/> knows it), a part with no sidecar and a sidecar with no part; never a file of a book <paramref name="isRunning"/> says a download holds. Returns how many files it deleted.
    /// </summary>
    public static int SweepBookFolder(string folder, Func<string, int?> listedVersionOf, Func<string, bool> isRunning, DateTime nowUtc)
    {
        if (!Directory.Exists(folder))
        {
            return 0;
        }

        int removed = 0;
        foreach (string path in Directory.EnumerateFiles(folder).ToList())
        {
            if (File.Exists(path) && SweepVerdict(path, listedVersionOf, isRunning, nowUtc) == PartVerdict.Delete)
            {
                ResumableDownload.DeletePart(PartNameOfPath(path));
                removed++;
            }
        }

        return removed;
    }

    private static string PartNameOfPath(string path) => path.EndsWith(ResumableDownload.MetaExtension, StringComparison.OrdinalIgnoreCase) ? path[..^ResumableDownload.MetaExtension.Length] : path;

    private static PartVerdict SweepVerdict(string path, Func<string, int?> listedVersionOf, Func<string, bool> isRunning, DateTime nowUtc)
    {
        string part = PartNameOfPath(path);
        Match match = BookPartAny().Match(Path.GetFileName(part));
        if (!match.Success)
        {
            return PartVerdict.Delete; // the old random naming (or anything else) can never be continued
        }

        string book = match.Groups["book"].Value;
        if (isRunning(book))
        {
            return PartVerdict.Keep;
        }

        bool paired = File.Exists(part) && File.Exists(ResumableDownload.MetaPathOf(part));
        bool otherVersion = listedVersionOf(book) is { } current && current != int.Parse(match.Groups["version"].Value);
        return !paired || otherVersion || nowUtc - File.GetLastWriteTimeUtc(path) > MaxAge ? PartVerdict.Delete : PartVerdict.Keep;
    }

    /// <summary>The book id and language an audio pack part name carries, or null.</summary>
    public static (string Book, string Language, int Version)? PackPartOf(string fileName)
    {
        Match match = PackPartName().Match(PartNameOf(fileName));
        return match.Success ? (match.Groups["book"].Value, match.Groups["language"].Value, int.Parse(match.Groups["version"].Value)) : null;
    }

    private static int? BookPartVersion(string partName, string bookId)
    {
        string prefix = bookId + "-";
        if (!partName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        Match match = BookPartRest().Match(partName[prefix.Length..]);
        return match.Success ? int.Parse(match.Groups["version"].Value) : null;
    }

    private static string SizeWord(PictureSize size) => size switch
    {
        PictureSize.Quick => "quick",
        PictureSize.High => "high",
        _ => "standard",
    };

    [GeneratedRegex(@"^(?<book>.+)-v(?<version>\d+)-(standard|high|quick)\.part$", RegexOptions.IgnoreCase)]
    private static partial Regex BookPartAny();

    [GeneratedRegex(@"^v(?<version>\d+)-(standard|high|quick)\.part$", RegexOptions.IgnoreCase)]
    private static partial Regex BookPartRest();

    [GeneratedRegex(@"^(?<book>[0-9a-z]+(?:-[0-9a-z]+)*?)-(?<language>[a-z]{2,3})-v(?<version>\d+)\.part$", RegexOptions.IgnoreCase)]
    private static partial Regex PackPartName();
}
