using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

public class ClipMissesTests
{
    [Fact]
    public void ALookedUpAgainPieceCountsOnce()
    {
        var misses = new ClipMisses();
        misses.Note(3, ClipMiss.TextMismatch);
        misses.Note(3, ClipMiss.TextMismatch);
        misses.Note(4, ClipMiss.FileMissing);
        misses.Note(4, ClipMiss.FileMissing);
        misses.Note(5, ClipMiss.None);

        Assert.Equal(1, misses.TextMismatch);
        Assert.Equal(1, misses.FileMissing);
    }

    [Fact]
    public void FirstPositionForNamesTheLowestMissedPositionOfTheFallbackReason()
    {
        // Slice 572: the analytics fallback row names the first missed pack position, by the reason it reports
        var misses = new ClipMisses();
        misses.Note(1, ClipMiss.TextMismatch, 9);
        misses.Note(2, ClipMiss.TextMismatch, 4);
        misses.Note(3, ClipMiss.NoClip, 2);
        misses.Note(4, ClipMiss.FileMissing, 7);
        misses.Note(5, ClipMiss.TextMismatch, -1); // a read that found no place for the piece names none

        Assert.Equal(2, misses.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.TextMismatch)); // the no-entry piece at 2 counts as a mismatch
        Assert.Equal(2, misses.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.NoClip));
        Assert.Equal(7, misses.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.FileMissing));
        Assert.Null(new ClipMisses().FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.TextMismatch));
        Assert.Null(misses.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.NoPack));
    }

    [Fact]
    public void ClipMissingNamesTheLowestMissingFilePosition()
    {
        // review: a partial read reports clip_missing when more files than hashes missed
        var misses = new ClipMisses();
        misses.Note(1, ClipMiss.FileMissing, 7);
        misses.Note(2, ClipMiss.FileMissing, 2);
        misses.Note(3, ClipMiss.TextMismatch, 1);

        Assert.Equal(2, misses.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.ClipMissing));
    }

    [Fact]
    public void TextMismatchTakesTheLowestOfHashMissesAndNoEntryPieces()
    {
        // review: NoClip pieces are counted in TextMismatch, so the row's text_mismatch names the lowest of both
        var mixed = new ClipMisses();
        mixed.Note(1, ClipMiss.NoClip, 3);
        mixed.Note(2, ClipMiss.TextMismatch, 9);
        Assert.Equal(3, mixed.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.TextMismatch));

        var onlyNoClip = new ClipMisses();
        onlyNoClip.Note(1, ClipMiss.NoClip, 5);
        Assert.Equal(5, onlyNoClip.FirstPositionFor(Sirous.Reading.Application.Usage.FallbackReason.TextMismatch));
    }

    [Fact]
    public void ReasonIsTextMismatchWhenAnyHashMissed()
    {
        var misses = new ClipMisses();
        misses.Note(1, ClipMiss.FileMissing);
        Assert.Equal(DeviceVoiceReason.ClipMissing, misses.Reason);

        misses.Note(2, ClipMiss.TextMismatch);
        Assert.Equal(DeviceVoiceReason.TextMismatch, misses.Reason);
    }
}
