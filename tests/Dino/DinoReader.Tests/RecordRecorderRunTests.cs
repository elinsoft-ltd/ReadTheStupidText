using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 557: how a recorder start and cancel end, what a tick does, and the Next and row-state rules, against a fake recorder (plain delegates).</summary>
public sealed class RecordRecorderRunTests
{
    [Fact]
    public async Task A_start_that_works_is_Started_and_got_the_path()
    {
        string? path = null;

        RecorderStart start = await RecordRecorderRun.StartAsync(p => { path = p; return Task.CompletedTask; }, "take.m4a");

        Assert.Equal(RecorderStartKind.Started, start.Kind);
        Assert.Equal("take.m4a", path);
    }

    [Fact]
    public async Task A_refused_microphone_is_MicRefused_never_thrown()
    {
        RecorderStart start = await RecordRecorderRun.StartAsync(_ => throw new UnauthorizedAccessException("no mic"), "take.m4a");

        Assert.Equal(RecorderStartKind.MicRefused, start.Kind);
        Assert.Equal("no mic", start.Error!.Message);
    }

    [Fact]
    public async Task Any_other_start_failure_is_Failed_with_its_error()
    {
        RecorderStart start = await RecordRecorderRun.StartAsync(_ => Task.FromException(new InvalidOperationException("busy")), "take.m4a");

        Assert.Equal(RecorderStartKind.Failed, start.Kind);
        Assert.IsType<InvalidOperationException>(start.Error);
    }

    [Fact]
    public async Task A_stop_returns_the_length_and_a_recorder_that_never_returns_times_out()
    {
        Assert.Equal(TimeSpan.FromSeconds(3), await RecordRecorderRun.StopAsync(() => Task.FromResult(TimeSpan.FromSeconds(3)), TimeSpan.FromSeconds(5)));

        await Assert.ThrowsAsync<TimeoutException>(() => RecordRecorderRun.StopAsync(() => new TaskCompletionSource<TimeSpan>().Task, TimeSpan.FromMilliseconds(50)));
    }

    [Fact]
    public async Task A_cancel_that_throws_or_hangs_is_reported_and_never_thrown()
    {
        var errors = new List<Exception>();

        await RecordRecorderRun.CancelAsync(() => Task.FromException(new IOException("x")), TimeSpan.FromSeconds(5), errors.Add);
        await RecordRecorderRun.CancelAsync(() => new TaskCompletionSource().Task, TimeSpan.FromMilliseconds(50), errors.Add);

        Assert.IsType<IOException>(errors[0]);
        Assert.IsType<TimeoutException>(errors[1]);
    }

    [Theory]
    [InlineData(true, true, RecordTickAction.ShowElapsed)]
    [InlineData(true, false, RecordTickAction.ShowElapsed)]
    [InlineData(false, true, RecordTickAction.AdvancePlayback)]
    [InlineData(false, false, RecordTickAction.None)]
    public void A_tick_shows_the_clock_while_recording_else_moves_playback_on(bool recording, bool playing, RecordTickAction expected) =>
        Assert.Equal(expected, RecordRecorderRun.Tick(recording, playing));

    [Theory]
    [InlineData(RecorderState.Idle, false, RecordRowState.NotRecorded)]
    [InlineData(RecorderState.Idle, true, RecordRowState.Recorded)]
    [InlineData(RecorderState.Starting, true, RecordRowState.Recording)]
    [InlineData(RecorderState.Recording, false, RecordRowState.Recording)]
    [InlineData(RecorderState.Stopping, true, RecordRowState.Recording)]
    public void The_row_state_counts_starting_and_stopping_as_recording(RecorderState recorder, bool recorded, RecordRowState expected) =>
        Assert.Equal(expected, RecordStepRules.StateOf(recorder, recorded));

    [Theory]
    [InlineData(true, true, 0, 3, NextStep.Advance)]
    [InlineData(true, true, 2, 3, NextStep.Finish)]
    [InlineData(true, true, 0, 1, NextStep.Finish)]
    [InlineData(false, true, 0, 3, NextStep.Stay)]
    [InlineData(true, false, 0, 3, NextStep.Stay)]
    public void Next_moves_on_only_when_idle_and_recorded_and_finishes_on_the_last_piece(bool idle, bool recorded, int index, int count, NextStep expected) =>
        Assert.Equal(expected, RecordStepRules.AfterNext(idle, recorded, index, count));
}
