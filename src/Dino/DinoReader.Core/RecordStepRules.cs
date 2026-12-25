namespace DinoReader.Core;

/// <summary>Where a piece on the Record screen is: nothing recorded yet, a take kept, or the microphone running (Starting and Stopping count as running).</summary>
public enum RecordRowState
{
    NotRecorded,
    Recorded,
    Recording,
}

/// <summary>Which controls the Record screen shows. A control that is not shown keeps its space, so nothing jumps between states (Slice 481, mock RC1).</summary>
public sealed record RecordRowShown(bool Skip, bool Record, bool Stop, bool Redo, bool Play, bool Next, bool Back, bool Done)
{
    /// <summary>True for a button on the row under the words (Skip, Record, Stop, Record again, Play, Next or Finish).</summary>
    public bool AnyOnRow => Skip || Record || Stop || Redo || Play || Next;
}

/// <summary>What Next does (Slice 557): nothing (not idle, or the piece is not recorded), go to the next piece, or finish on the last one.</summary>
public enum NextStep
{
    Stay,
    Advance,
    Finish,
}

/// <summary>The per-state button rule of the Record screen (Slice 481, Claude Design RC1): Skip and Next are never shown together; while recording only Stop shows, with Back and Done hidden too.</summary>
public static class RecordStepRules
{
    /// <summary>The row state of a piece (Slice 557): Starting, Recording and Stopping all count as recording; otherwise a kept or new take makes it Recorded.</summary>
    public static RecordRowState StateOf(RecorderState recorder, bool recorded) =>
        recorder != RecorderState.Idle ? RecordRowState.Recording : recorded ? RecordRowState.Recorded : RecordRowState.NotRecorded;

    /// <summary>What Next does at piece <paramref name="index"/> of <paramref name="count"/>: only an idle recorder with the piece recorded moves on; the last piece finishes.</summary>
    public static NextStep AfterNext(bool idle, bool recorded, int index, int count) =>
        !idle || !recorded ? NextStep.Stay : index >= count - 1 ? NextStep.Finish : NextStep.Advance;

    /// <summary>
    /// What shows for <paramref name="state"/>. Not recorded: Skip + Record (no Skip in the onboarding or when <paramref name="listening"/>, its space kept). Recorded: Record again, Play and Next (Finish on the last
    /// step, the same slot). Recording: Stop only. Done is also hidden in the onboarding, where Finish is the way on, and on the book's ending line, where Skip or Finish ends the walk.
    /// Slice 486 (mock RC3): on the title and ending steps (<paramref name="line"/>) a saved recording shows the big Record button again, in the middle, and Next: no small Record again and no Play. "Listen and change" keeps a page's buttons,
    /// and so does a <paramref name="newTake"/> not saved yet, so the person can play it before Next replaces the old one.
    /// </summary>
    public static RecordRowShown ShownFor(RecordRowState state, bool onboarding, bool listening, SpokenLine? line = null, bool newTake = false)
    {
        bool recording = state == RecordRowState.Recording;
        bool recorded = state == RecordRowState.Recorded;
        bool recordAgain = recorded && line is not null && !listening && !newTake;
        return new RecordRowShown(
            Skip: state == RecordRowState.NotRecorded && !onboarding && !listening,
            Record: state == RecordRowState.NotRecorded || recordAgain,
            Stop: recording,
            Redo: recorded && !recordAgain,
            Play: recorded && !recordAgain,
            Next: recorded,
            Back: !recording,
            Done: !recording && !onboarding && line != SpokenLine.Ending);
    }
}
