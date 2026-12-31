using System.Diagnostics;
using System.Net;
using System.Text;
using Sirous.Reading.Application.Usage;

namespace Sirous.Reading.Mobile.Shared.Usage;

/// <summary>How a <see cref="UsageQueueSender{TEvent}"/> queues, encodes and addresses one app's counts.</summary>
/// <param name="BaseAddress">The app's own host; no redirect is ever followed.</param>
/// <param name="EnabledKey">The preference key of the user's switch (on by default).</param>
/// <param name="QueueKey">The name under which counts not sent yet are kept: a preference key, on Windows a file name (Slice 788, <see cref="UsageQueueFile"/>).</param>
/// <param name="LogName">The app's name in debug lines.</param>
/// <param name="MaxBatch">The most counts in one request (the Worker refuses more).</param>
/// <param name="Telemetry">The remote config's switch and sample rate now in force.</param>
/// <param name="TelemetryKnown">True once a real config backs <paramref name="Telemetry"/>; false while it is only the default, when the queue is kept, not cleared.</param>
/// <param name="ToJson">The request body for a batch.</param>
/// <param name="ParseQueue">Reads the stored queue (never throws).</param>
/// <param name="QueueToJson">Writes the queue for storage.</param>
/// <param name="Roll">Slice 250: the sampling roll (0 up to but not including 1) of the whole session, so a sampled session is complete and an unsampled one sends nothing; null rolls once for this sender (RTST).</param>
/// <param name="IsNoise">Slice 352: true for a row that may be dropped first when the queue is full (Dino Reader's tap, screen and setting rows); null keeps the oldest-first rule for every row.</param>
/// <param name="ClientLabel">Slice 786 F: the label header added to each post to the app's own host; null (RTST) adds none.</param>
/// <param name="SendsBeta">Slice 251: true for an app whose TestFlight builds send their counts to the beta dataset (Dino Reader; they post to the beta route). False keeps today's rule: a build the gate blocks sends nothing.</param>
public sealed record UsageQueueOptions<TEvent>(
    string BaseAddress,
    string EnabledKey,
    string QueueKey,
    string LogName,
    int MaxBatch,
    Func<(bool Enabled, double SampleRate)> Telemetry,
    Func<bool> TelemetryKnown,
    Func<IReadOnlyList<TEvent>, string> ToJson,
    Func<string?, List<TEvent>> ParseQueue,
    Func<IReadOnlyList<TEvent>, string> QueueToJson,
    bool SendsBeta = false,
    double? Roll = null,
    Func<TEvent, bool>? IsNoise = null,
    ClientLabelSource? ClientLabel = null)
    where TEvent : class;

/// <summary>
/// The queue, batch and send logic behind an app's anonymous usage counts (Dino Reader Slice 133, Decisions 140-142; shared with Read The
/// Stupid Text in Slice 137). A count is queued on the device and sent in batches of at most <see cref="UsageQueueOptions{TEvent}.MaxBatch"/>
/// to <c>POST /api/events</c> on the app's host. Nothing is queued or sent when the user's switch is off, when the remote config has
/// telemetry off, or when this launch was not picked by the config's sample rate; the Worker drops everything again when telemetry is off.
/// </summary>
public sealed class UsageQueueSender<TEvent>(UsageQueueOptions<TEvent> options)
    where TEvent : class
{
    private const string EventsPath = "/api/events";
    private const int MaxQueued = 200;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // Only the app's own host, no redirects, no cookies.
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

    private static readonly TimeSpan FirstBackoff = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromHours(1);

    // Every read or change of the queue happens under this lock, on the in-memory copy, so a send that is in flight can neither
    // drop events recorded meanwhile nor bring back events a user switched off.
    private readonly object _queueLock = new();
    private readonly SemaphoreSlim _sending = new(1, 1);
    private readonly double _roll = options.Roll ?? Random.Shared.NextDouble();
    private IUsageQueueStore? _store; // made on first use, inside the callers' try: a counter that cannot find its folder must not stop the app
    private List<TEvent>? _queue;
    private bool _storeBehind; // a save failed, so the store holds older rows than _queue (only a store that KeepsUnsaved)
    private int _flushRequested;
    private int _failures;
    private DateTimeOffset _nextAttempt = DateTimeOffset.MinValue;

    private enum SendResult { Sent, Rejected, Retry }

    /// <summary>Whether counts may be sent at all; turning it off also forgets what was waiting.</summary>
    public bool Enabled
    {
        get => Preferences.Default.Get(options.EnabledKey, true);
        set
        {
            try
            {
                Preferences.Default.Set(options.EnabledKey, value);
                if (!value)
                {
                    Clear();
                }
            }
            catch (Exception ex)
            {
                // no-fallback: counting is best effort and must never change what the app does
                Debug.WriteLine($"{options.LogName} could not change the counts switch: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Queues the count <paramref name="make"/> builds from the sample rate and the time, unless counting is off for this launch (the
    /// function may answer null for a count that does not apply). Counting must never change what the user's action does: every failure
    /// here is logged and swallowed. Returns whether a count was queued.
    /// </summary>
    public bool Enqueue(Func<double, DateTimeOffset, TEvent?> make) =>
        EnqueueMany((sampleRate, now) => make(sampleRate, now) is { } count ? [count] : []) > 0;

    /// <summary>
    /// Queues every count <paramref name="make"/> builds in one queue write (Slice 191: a backup restore counts all its books at once), with the same
    /// rules and swallowed failures as <see cref="Enqueue"/>. Returns how many were queued.
    /// </summary>
    public int EnqueueMany(Func<double, DateTimeOffset, IReadOnlyList<TEvent>> make)
    {
        try
        {
            (int queued, bool batchFull) = EnqueueCore(make);
            if (batchFull)
            {
                _ = FlushAsync();
            }

            return queued;
        }
        catch (Exception ex)
        {
            // no-fallback: counting is best effort and must never change what the app does
            Debug.WriteLine($"{options.LogName} could not queue a count: {ex.Message}");
            return 0;
        }
    }

    /// <summary>
    /// Slice 523: swaps the one queued count <paramref name="matches"/> for <paramref name="change"/> of it, in place, in ONE queue save (never remove-then-add). False when no queued count matches (it was already sent, or counting is off)
    /// or the save failed (the in-memory queue is put back first). Never throws.
    /// </summary>
    public UsageReplace Replace(Func<TEvent, bool> matches, Func<TEvent, TEvent> change)
    {
        try
        {
            lock (_queueLock)
            {
                return UsageQueueEdit.TryReplace(Queue(), matches, change, Save) ? UsageReplace.Replaced : UsageReplace.NotQueued;
            }
        }
        catch (Exception ex)
        {
            // no-fallback: counting is best effort and must never change what the app does
            Debug.WriteLine($"{options.LogName} could not replace a count: {ex.Message}");
            return UsageReplace.Failed;
        }
    }

    private (int Queued, bool BatchFull) EnqueueCore(Func<double, DateTimeOffset, IReadOnlyList<TEvent>> make)
    {
        (bool enabled, double sampleRate) = options.Telemetry();
        if (!Enabled || !enabled || _roll >= sampleRate)
        {
            return (0, false);
        }

        IReadOnlyList<TEvent> counts = make(sampleRate, DateTimeOffset.UtcNow);
        if (counts.Count == 0)
        {
            return (0, false);
        }

        lock (_queueLock)
        {
            List<TEvent> queue = Queue();
            int before = queue.Count;
            UsageQueueEdit.AddCapped(queue, counts, MaxQueued, options.IsNoise, SaveOrKeep); // Slice 523: where the save throws, the queue is put back, so the count is neither queued nor counted twice
            // Only the count that first fills a batch starts a send: while a send keeps failing the queue stays full and must not spawn one per count.
            return (counts.Count, before < options.MaxBatch && queue.Count >= options.MaxBatch);
        }
    }

    /// <summary>Sends what is queued, a batch at a time. Never throws; a batch that could not be delivered stays queued and is tried again after a growing pause. Calls overlap safely.</summary>
    public Task FlushAsync()
    {
        // Off the caller's thread: on Android a request begun on the main thread throws NetworkOnMainThreadException (the queue and preferences work is also kept off it).
        return Task.Run(FlushOnPoolAsync);
    }

    private async Task FlushOnPoolAsync()
    {
        if (!await _sending.WaitAsync(0))
        {
            // A send is running and may already have passed its last look at the queue: ask it to look once more.
            Interlocked.Exchange(ref _flushRequested, 1);
            return;
        }

        try
        {
            await FlushOnceAsync();
        }
        finally
        {
            _sending.Release();
        }

        // A request that arrived while this send ran, even just before the release, is served now rather than at the next count or launch.
        if (Interlocked.Exchange(ref _flushRequested, 0) == 1)
        {
            await FlushOnPoolAsync();
        }
    }

    private async Task FlushOnceAsync()
    {
        try
        {
            SaveIfBehind();
            if (!Enabled)
            {
                Clear();
                return;
            }

            if (!options.TelemetryKnown())
            {
                // No config has ever been fetched, so "off" is only the default and says nothing: keep what is queued and try at the next flush.
                return;
            }

            if (!options.Telemetry().Enabled)
            {
                // Off means off: when the user's switch or a fetched remote config says so, whatever is queued is discarded, not kept for later.
                Clear();
                return;
            }

            if (DateTimeOffset.UtcNow >= _nextAttempt)
            {
                await SendQueuedAsync();
            }
        }
        catch (Exception ex)
        {
            // no-fallback: counting is best effort; the queue is kept and retried after a back-off
            Debug.WriteLine($"{options.LogName} could not send its counts: {ex.Message}");
            BackOff();
        }
    }

    private async Task SendQueuedAsync()
    {
        while (true)
        {
            List<TEvent> batch = Peek();
            if (batch.Count == 0)
            {
                return;
            }

            SendResult result = await PostAsync(batch);
            if (result == SendResult.Retry)
            {
                BackOff();
                return;
            }

            // A batch the Worker refused for good (old Worker, bad body) is dropped: sending it again could never succeed and would block the rest.
            _failures = 0;
            Remove(batch);
        }
    }

    private void BackOff()
    {
        _failures++;
        TimeSpan pause = FirstBackoff * Math.Pow(2, Math.Min(_failures - 1, 6));
        _nextAttempt = DateTimeOffset.UtcNow + (pause > MaxBackoff ? MaxBackoff : pause);
    }

    private async Task<SendResult> PostAsync(IReadOnlyList<TEvent> batch)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        string json = options.ToJson(batch);
        UsageSkipReason skip = UsageGate.Reason;
        string? path = UsageChannels.PathFor(EventsPath, UsageGate.Channel, options.SendsBeta); // Slice 251: one decision, so a beta batch can only go to the beta route
        if (path is null)
        {
            // Dry run (Slice 167): a test build or device builds the batch but never posts it. The line holds no id or text.
            Trace.WriteLine($"{options.LogName} usage batch of {batch.Count} not sent: {skip}");
#if DEBUG
            Debug.WriteLine($"{options.LogName} usage batch of {batch.Count} not sent: {skip}: {json}");
#endif
            return SendResult.Sent;
        }

#if DEBUG
        Debug.WriteLine($"{options.LogName} usage batch of {batch.Count}: {json}"); // counts hold no id or text, so the body is safe to log in a debug build
#endif
        using var body = new StringContent(json, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(options.BaseAddress), path)) { Content = body };
        ClientLabelSource.ApplyTo(options.ClientLabel, request);
        using HttpResponseMessage response = await Http.SendAsync(request, timeout.Token);
        return Classify(response.StatusCode);
    }

    // 2xx is delivered; 408 and 429 and every 5xx (the Worker's 503 when counting is not set up yet) are worth trying again; any other status is final.
    private static SendResult Classify(HttpStatusCode status)
    {
        int code = (int)status;
        if (code is >= 200 and < 300)
        {
            return SendResult.Sent;
        }

        return code is 408 or 429 or >= 500 ? SendResult.Retry : SendResult.Rejected;
    }

    private List<TEvent> Peek()
    {
        lock (_queueLock)
        {
            return Queue().Take(options.MaxBatch).ToList();
        }
    }

    private void Remove(IReadOnlyList<TEvent> sent)
    {
        lock (_queueLock)
        {
            List<TEvent> queue = Queue();
            // By reference, not by position or value: Enqueue may have trimmed the head meanwhile, and two counts can be equal.
            var delivered = new HashSet<TEvent>(sent, ReferenceEqualityComparer.Instance);
            if (queue.RemoveAll(delivered.Contains) > 0)
            {
                SaveOrKeep(queue);
            }
        }
    }

    private void Clear()
    {
        lock (_queueLock)
        {
            _queue = [];
            SaveOrKeep(_queue);
        }
    }

    private void SaveIfBehind()
    {
        lock (_queueLock)
        {
            if (_storeBehind)
            {
                SaveOrKeep(Queue());
            }
        }
    }

    // Call with _queueLock held.
    private IUsageQueueStore Store() => _store ??= UsageQueueStores.For(options.QueueKey);

    // Call with _queueLock held.
    private List<TEvent> Queue() => _queue ??= options.ParseQueue(Store().Read());

    // Call with _queueLock held.
    private void Save(IReadOnlyList<TEvent> queue)
    {
        if (queue.Count == 0)
        {
            Store().Remove();
        }
        else
        {
            Store().Write(options.QueueToJson(queue));
        }

        _storeBehind = false;
    }

    // Call with _queueLock held.
    private void SaveOrKeep(IReadOnlyList<TEvent> queue)
    {
        try
        {
            Save(queue);
        }
        catch (Exception ex) when (Store().KeepsUnsaved)
        {
            // no-fallback: counting is best effort; the rows in memory are right and are saved at the next count or flush
            _storeBehind = true;
            Debug.WriteLine($"{options.LogName} could not save its counts yet: {ex.Message}");
        }
    }
}
