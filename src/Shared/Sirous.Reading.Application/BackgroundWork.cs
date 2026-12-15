using System.Diagnostics;
using Sirous.Reading.Application.Usage;

namespace Sirous.Reading.Application;

/// <summary>
/// Slice 554: the one way to start work nobody awaits. <see cref="Run"/> starts the task, keeps it while it runs, reports a failure once as a fallback
/// (its <see cref="FallbackArea"/> and <see cref="FallbackReason"/>), and treats a cancel as no failure. <see cref="WhenIdleAsync"/> waits for every task started so far,
/// for a test and for a page that is leaving. New background work goes through here; <c>AsyncGuardTests</c> counts the hand-started kind and its baseline may only go down.
/// </summary>
public static class BackgroundWork
{
    private static readonly BackgroundWorkRunner Default = new(null);

    /// <summary>Where a failed task is reported; the app sets it once at start-up. A failure before that is kept (a few) and reported when the sink arrives.</summary>
    public static void UseSink(IFallbackSink sink) => Default.UseSink(sink);

    /// <summary>
    /// Starts <paramref name="work"/> now (on the caller's thread until its first await) and returns a task that never faults; a failure is reported as a fallback.
    /// A cancel is no failure, unless it is an HttpClient timeout, or <paramref name="cancel"/> was given and was not cancelled.
    /// </summary>
    public static Task Run(string area, Func<Task> work, string reason = FallbackReason.BackgroundFailed) => Default.Run(area, work, reason);

    /// <inheritdoc cref="Run"/>
    public static Task RunCancellable(string area, Func<Task> work, string reason, CancellationToken cancel) => Default.RunCancellable(area, work, reason, cancel);

    /// <summary>Completes when every task started with <see cref="Run"/> (including ones started meanwhile) has finished.</summary>
    public static Task WhenIdleAsync() => Default.WhenIdleAsync();
}

/// <summary>The instance behind <see cref="BackgroundWork"/>; a test makes its own with a recording sink.</summary>
public sealed class BackgroundWorkRunner(IFallbackSink? sink)
{
    private const int MaxBuffered = 32;

    private readonly object _gate = new();
    private readonly HashSet<Task> _running = [];
    private readonly List<(string Area, string Reason)> _beforeSink = [];
    private IFallbackSink? _sink = sink;

    /// <summary>Sets the sink and reports the failures that came before it (crash-reporter start-up runs before the app builds its sink).</summary>
    public void UseSink(IFallbackSink next)
    {
        (string Area, string Reason)[] waiting;
        lock (_gate)
        {
            _sink = next;
            waiting = [.. _beforeSink];
            _beforeSink.Clear();
        }

        foreach (var (area, reason) in waiting)
        {
            ReportGeneralFallback(next, area, reason);
        }
    }

    public Task Run(string area, Func<Task> work, string reason = FallbackReason.BackgroundFailed) => RunCancellable(area, work, reason, default);

    public Task RunCancellable(string area, Func<Task> work, string reason, CancellationToken cancel)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            _running.Add(done.Task);
        }

        _ = Execute(area, work, reason, cancel, done);
        return done.Task;
    }

    public async Task WhenIdleAsync()
    {
        while (true)
        {
            Task[] snapshot;
            lock (_gate)
            {
                snapshot = [.. _running];
            }

            if (snapshot.Length == 0)
            {
                return;
            }

            await Task.WhenAll(snapshot).ConfigureAwait(false);
        }
    }

    private async Task Execute(string area, Func<Task> work, string reason, CancellationToken cancel, TaskCompletionSource done)
    {
        try
        {
            await work().ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!IsTimeout(ex, cancel))
        {
            // no-fallback: a cancelled task is not a failed one
            Log($"background work cancelled ({area})");
        }
        catch (Exception ex)
        {
            Log($"background work failed ({area}/{reason}): {ex.Message}");
            ReportGeneralFallback(area, reason);
        }
        finally
        {
            lock (_gate)
            {
                _running.Remove(done.Task);
            }

            done.TrySetResult();
        }
    }

    // An HttpClient timeout surfaces as a TaskCanceledException with a TimeoutException inside; a caller who passed a token and did not cancel it did not cancel either.
    private static bool IsTimeout(OperationCanceledException ex, CancellationToken cancel) =>
        ex.InnerException is TimeoutException || (cancel.CanBeCanceled && !cancel.IsCancellationRequested);

    private void ReportGeneralFallback(string area, string reason)
    {
        IFallbackSink? current;
        lock (_gate)
        {
            current = _sink;
            if (current is null && _beforeSink.Count < MaxBuffered)
            {
                _beforeSink.Add((area, reason));
            }
        }

        if (current is not null)
        {
            ReportGeneralFallback(current, area, reason);
        }
    }

    private static void ReportGeneralFallback(IFallbackSink sink, string area, string reason)
    {
        try
        {
            sink.Report(area, reason);
        }
        catch (Exception)
        {
            // no-fallback: a sink never throws; if one does, reporting it must not fail the caller
        }
    }

    // Debug-only line for each branch (a device check can tell a cancel from a failure).
    [Conditional("DEBUG")]
    private static void Log(string line) => Debug.WriteLine($"[BackgroundWork] {line}");
}
