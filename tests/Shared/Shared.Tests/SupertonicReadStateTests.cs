using Sirous.Reading.Application.Reading;

namespace ReadTheStupidText.Tests;

public class SupertonicReadStateTests
{
    [Fact]
    public void Begin_generation_makes_the_new_one_current_and_the_old_one_not()
    {
        var state = new SupertonicReadState();

        (int first, _) = state.BeginGeneration();
        (int second, _) = state.BeginGeneration();

        Assert.NotEqual(first, second);
        Assert.False(state.IsCurrent(first));
        Assert.True(state.IsCurrent(second));
    }

    [Fact]
    public void Begin_generation_cancels_the_previous_synthesis_token()
    {
        // The 2026-10-24 chunk-skip bug: a skip must cancel the old run before the new one plays.
        var state = new SupertonicReadState();
        (_, CancellationToken old) = state.BeginGeneration();

        (_, CancellationToken fresh) = state.BeginGeneration();

        Assert.True(old.IsCancellationRequested);
        Assert.False(fresh.IsCancellationRequested);
    }

    [Fact]
    public void Invalidate_cancels_the_synthesis_and_supersedes_the_generation()
    {
        var state = new SupertonicReadState();
        (int generation, CancellationToken token) = state.BeginGeneration();

        state.InvalidateGeneration();

        Assert.True(token.IsCancellationRequested);
        Assert.False(state.IsCurrent(generation));
    }

    [Fact]
    public void Invalidate_before_any_read_does_not_throw()
    {
        var state = new SupertonicReadState();

        state.InvalidateGeneration();

        Assert.True(state.IsCurrent(1));
    }

    [Fact]
    public void A_swap_begun_after_a_skip_wins_over_the_skip_generation()
    {
        var state = new SupertonicReadState();
        (int skip, _) = state.BeginGeneration();
        (int swap, _) = state.BeginGeneration();

        Assert.False(state.IsCurrent(skip));
        Assert.True(state.IsCurrent(swap));
    }

    [Fact]
    public void Prepare_is_refused_while_a_read_is_in_progress()
    {
        var state = new SupertonicReadState();

        Assert.Null(state.BeginPrepare(() => true));
    }

    [Fact]
    public void A_newer_prepare_cancels_the_one_in_flight()
    {
        var state = new SupertonicReadState();
        CancellationToken first = state.BeginPrepare(() => false)!.Value;

        CancellationToken second = state.BeginPrepare(() => false)!.Value;

        Assert.True(first.IsCancellationRequested);
        Assert.False(second.IsCancellationRequested);
    }

    [Fact]
    public void Starting_a_read_cancels_the_prepare_under_the_gate()
    {
        var state = new SupertonicReadState();
        CancellationToken prepare = state.BeginPrepare(() => false)!.Value;

        lock (state.Gate)
        {
            state.CancelPrepareLocked();
        }

        Assert.True(prepare.IsCancellationRequested);
    }

    [Fact]
    public void Cancel_prepare_with_none_in_flight_does_nothing()
    {
        var state = new SupertonicReadState();

        state.CancelPrepare();

        Assert.NotNull(state.BeginPrepare(() => false));
    }

    [Fact]
    public void Dispose_cancels_both_tokens()
    {
        var state = new SupertonicReadState();
        (_, CancellationToken synth) = state.BeginGeneration();
        CancellationToken prepare = state.BeginPrepare(() => false)!.Value;

        state.Dispose();

        Assert.True(synth.IsCancellationRequested);
        Assert.True(prepare.IsCancellationRequested);
    }

    [Fact]
    public void Dispose_twice_is_safe()
    {
        var state = new SupertonicReadState();
        state.BeginGeneration();
        state.BeginPrepare(() => false);

        state.Dispose();
        state.Dispose();
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void A_skip_needs_a_read_that_is_not_idle(bool hasRead, bool idle, bool expected) =>
        Assert.Equal(expected, SupertonicReadState.CanSkip(hasRead, idle));

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    public void A_voice_swap_needs_a_new_voice_a_next_chunk_and_no_own_voice(
        bool sameVoice, bool lastChunk, bool nextHasOwnVoice, bool expected) =>
        Assert.Equal(expected, SupertonicReadState.ShouldSwapVoice(sameVoice, lastChunk, nextHasOwnVoice));

    [Fact]
    public void A_voice_in_another_model_folder_needs_its_own_engine()
    {
        Assert.True(SupertonicReadState.NeedsOwnEngine("fa", "en"));
        Assert.False(SupertonicReadState.NeedsOwnEngine("en", "en"));
    }

    [Fact]
    public void Recording_the_last_unknown_duration_reports_the_total_as_newly_known()
    {
        var timing = new ReadTimingTracker();
        timing.Start(2);

        Assert.False(SupertonicReadState.RecordChunkDuration(timing, 0, TimeSpan.FromSeconds(2)));
        Assert.True(SupertonicReadState.RecordChunkDuration(timing, 1, TimeSpan.FromSeconds(3)));
    }

    [Fact]
    public void Re_recording_a_duration_after_the_total_is_known_reports_nothing()
    {
        var timing = new ReadTimingTracker();
        timing.Start(1);
        SupertonicReadState.RecordChunkDuration(timing, 0, TimeSpan.FromSeconds(2));

        Assert.False(SupertonicReadState.RecordChunkDuration(timing, 0, TimeSpan.FromSeconds(2)));
    }
}
