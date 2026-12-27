using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using FallbackTally = Sirous.Reading.Application.Usage.FallbackTally;

namespace DinoReader.Tests;

/// <summary>
/// Slice 622 item 2: the first <c>premade_audio</c> fallback row of a session carries the text version, the pack version and the missed position, whichever caller reports first.
/// The lookup is run for real; that the reader's one-piece report (which comes before the read's own) goes through it is read from the source, since no test project compiles the MAUI reader.
/// </summary>
public sealed class PremadeFallbackVersionsTests
{
    private const string Shelf = "0f8fad5b-d9cb-469f-a165-70867728950e";
    private const string Fa = "fa";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);

    private sealed record Row(string Reason, int? Text, int? Pack, int? Position);

    [Fact]
    public async Task A_silent_piece_reported_before_the_read_gives_a_first_row_with_versions_and_position()
    {
        var misses = new ClipMisses();
        misses.Note(1, ClipMiss.TextMismatch, 6);
        misses.Note(2, ClipMiss.TextMismatch, 9);
        string reason = ClipMisses.SilentPieceReasonFor(true, misses.Reason, misses)!;
        var tally = new FallbackTally();
        var rows = new List<Row>();
        var versions = new PremadeFallbackVersions(_ => 28, (_, _) => 5, _ => { });

        void Report(string why, int? position)
        {
            if (FallbackTally.IsFirst(tally.Note(FallbackArea.PremadeAudio, why, Shelf, Fa)))
            {
                versions.Then(Shelf, Fa, found => rows.Add(new Row(why, found.Text, found.Pack, position)));
            }
        }

        Report(reason, misses.FirstPositionFor(reason)); // the piece, when it is shown for a beat
        Report(FallbackReason.TextMismatch, misses.FirstPositionFor(FallbackReason.TextMismatch)); // then the read's own report, on its first clip: no row of its own
        await versions.SettledAsync(Limit);

        Assert.Equal(new Row(FallbackReason.TextMismatch, 28, 5, 6), Assert.Single(rows));
    }

    [Fact]
    public async Task A_pack_swap_in_progress_never_holds_the_caller()
    {
        using var swapDone = new ManualResetEventSlim();
        InstalledBookVersions? queued = null;
        var versions = new PremadeFallbackVersions(_ => 28, (_, _) => { swapDone.Wait(Limit); return 6; }, _ => { });

        versions.Then(Shelf, Fa, found => queued = found); // returns here although the pack version is still waiting
        Assert.Null(queued);
        await versions.SettledAsync(Short); // a send gives up on it after its limit
        Assert.Null(queued);

        swapDone.Set();
        await versions.SettledAsync(Limit);
        Assert.Equal(new InstalledBookVersions(28, 6), queued);
    }

    [Fact]
    public async Task A_send_waits_for_every_row_still_being_looked_up()
    {
        using var gate = new ManualResetEventSlim();
        int queued = 0;
        var versions = new PremadeFallbackVersions(_ => 1, (_, language) => { if (language == Fa) { gate.Wait(Limit); } return 1; }, _ => { });
        versions.Then(Shelf, Fa, _ => Interlocked.Increment(ref queued));
        versions.Then(Shelf, "en", _ => Interlocked.Increment(ref queued));

        Task settled = versions.SettledAsync(Limit);
        Assert.False(settled.IsCompleted);
        gate.Set();
        await settled;

        Assert.Equal(2, queued);
    }

    [Fact]
    public async Task A_version_that_cannot_be_read_still_sends_the_row_with_the_other_one()
    {
        InstalledBookVersions? queued = null;
        var log = new List<string>();
        var versions = new PremadeFallbackVersions(_ => 28, (_, _) => throw new IOException("locked"), log.Add);

        versions.Then(Shelf, Fa, found => queued = found);
        await versions.SettledAsync(Limit);

        Assert.Equal(new InstalledBookVersions(28, null), queued);
        Assert.Contains(log, line => line.Contains("pack version could not be read (IOException)"));
    }

    [Fact]
    public void An_own_book_is_queued_at_once_and_asks_for_no_version()
    {
        InstalledBookVersions? queued = null;
        var versions = new PremadeFallbackVersions(_ => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(), _ => { });

        versions.Then(null, Fa, found => queued = found);

        Assert.Equal(default(InstalledBookVersions), queued);
        Assert.True(versions.SettledAsync(Limit).IsCompleted);
    }

    [Fact]
    public void The_readers_one_piece_report_names_the_missed_position()
    {
        Assert.Contains("ReportFallback(Sirous.Reading.Application.Usage.FallbackArea.PremadeAudio, reason, read);", Source("Reading", "ReadingSession.Premade.cs"));
        Assert.Contains("_usage.RecordFallback(story, area, reason, language, () => counted = true, read?.Misses?.FirstPositionFor(reason));", Source("Reading", "ReadingSession.Recordings.cs"));
        Assert.Contains("why.Misses), story, reading, why.Misses);", Source("Reading", "ReadingSession.VoicedRead.cs"));
        Assert.Contains("Misses = misses,", Source("Reading", "ReadingSession.Steps.cs"));
    }

    [Fact]
    public void The_counter_adds_the_versions_to_every_first_premade_audio_row_and_no_caller_reads_them()
    {
        string counter = Source("UsageCounter.cs");
        Assert.Contains("if (first && area == FallbackArea.PremadeAudio) { _versions.Then(story.SourceId, readIn, installed =>", counter);
        Assert.Contains("textVersion: installed.Text, packVersion: installed.Pack, missedPosition: missedPosition));", counter);
        Assert.Contains("await _versions.SettledAsync(VersionsLimit);", counter);
        Assert.DoesNotContain("InstalledVersion(", Source("Reading", "ReadingCounts.cs")); // it waits behind a pack swap: never on the reading path
    }

    private static string Source(params string[] path) =>
        Regex.Replace(File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])), @"\s+", " ");
}
