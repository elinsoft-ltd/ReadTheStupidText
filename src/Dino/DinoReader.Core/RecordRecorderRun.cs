namespace DinoReader.Core;

/// <summary>The one state of the recorder (Slice 279, design 2): Record, Skip, Next, a swipe and "Use Dino's voice" act only in Idle; Stop only in Recording; everything waits while Stopping, which ends
/// only after the recorder has stopped and the take is kept. Starting is the wait for the microphone to open.</summary>
public enum RecorderState
{
    Idle,
    Starting,
    Recording,
    Stopping,
}

/// <summary>How the recorder answered a start: running, the microphone was refused, or it failed another way (<see cref="RecorderStart.Error"/>).</summary>
public enum RecorderStartKind
{
    Started,
    MicRefused,
    Failed,
}

public sealed record RecorderStart(RecorderStartKind Kind, Exception? Error = null);

/// <summary>What the clock tick does: nothing, show the recording's elapsed time, or move the playback's progress on (Slice 557).</summary>
public enum RecordTickAction
{
    None,
    ShowElapsed,
    AdvancePlayback,
}

/// <summary>
/// Slice 557 (moved out of the Record page so a test runs it against a fake recorder, passed as plain delegates): how a recorder start and a cancel end, and what each timer tick does. The page keeps the permission
/// request, the alerts and the clock label.
/// </summary>
public static class RecordRecorderRun
{
    /// <summary>Starts the recorder into <paramref name="path"/>; a refusal (<see cref="UnauthorizedAccessException"/>) and any other failure are returned, never thrown.</summary>
    public static async Task<RecorderStart> StartAsync(Func<string, Task> start, string path)
    {
        try
        {
            await start(path);
            return new RecorderStart(RecorderStartKind.Started);
        }
        catch (UnauthorizedAccessException ex)
        {
            // no-fallback: the caller tells the person the microphone was refused; nothing is recorded
            return new RecorderStart(RecorderStartKind.MicRefused, ex);
        }
        catch (Exception ex)
        {
            // no-fallback: the caller tells the person the recording failed; nothing is recorded
            return new RecorderStart(RecorderStartKind.Failed, ex);
        }
    }

    /// <summary>Cancels a recorder that did not stop, waiting at most <paramref name="timeout"/>; a failure is handed to <paramref name="onFailure"/> and never thrown.</summary>
    public static async Task CancelAsync(Func<Task> cancel, TimeSpan timeout, Action<Exception>? onFailure = null)
    {
        try
        {
            await cancel().WaitAsync(timeout);
        }
        catch (Exception ex)
        {
            // no-fallback: the recorder is already being given up; the caller's failure alert is shown either way
            onFailure?.Invoke(ex);
        }
    }

    /// <summary>Stops the recorder and returns its length; a recorder that never returns within <paramref name="timeout"/> throws <see cref="TimeoutException"/>, so the page can end as a failed recording and be left.</summary>
    public static Task<TimeSpan> StopAsync(Func<Task<TimeSpan>> stop, TimeSpan timeout) => stop().WaitAsync(timeout);

    /// <summary>What one timer tick does: recording shows the elapsed time, playback of a clip or take advances its progress, otherwise nothing.</summary>
    public static RecordTickAction Tick(bool recording, bool playing) =>
        recording ? RecordTickAction.ShowElapsed : playing ? RecordTickAction.AdvancePlayback : RecordTickAction.None;
}
