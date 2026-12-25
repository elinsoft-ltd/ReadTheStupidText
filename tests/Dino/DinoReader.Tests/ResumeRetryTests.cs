using System.Net;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 739 B3/B4/B6: the retry loop, the keep-or-delete rules for parts and the resume count.</summary>
public class ResumeRetryTests
{
    private static Task NoOnline(CancellationToken token) => Task.Delay(Timeout.Infinite, token);

    private static async Task<(List<TimeSpan> Waits, List<bool> Waiting, List<ResumeOutcome> Reported)> RunAsync(Func<int, Task> attempt, Func<CancellationToken, Task>? online = null, CancellationToken cancel = default)
    {
        var waits = new List<TimeSpan>();
        var waiting = new List<bool>();
        var reported = new List<ResumeOutcome>();
        int calls = 0;
        try
        {
            await ResumeRetry.RunAsync(() => attempt(calls++), ex => ResumeRetry.IsDrop(ex, cancel.IsCancellationRequested), (wait, _) =>
            {
                waits.Add(wait);
                return Task.CompletedTask;
            }, online ?? NoOnline, waiting.Add, new ResumeTally(reported.Add), cancel);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException or OperationCanceledException)
        {
            // the test reads what was recorded; the failure itself is asserted by the caller through the lists
            waits.Add(TimeSpan.MinValue);
        }

        return (waits, waiting, reported);
    }

    [Fact]
    public async Task A_drop_is_tried_again_with_growing_waits_and_the_row_keeps_its_wait_state()
    {
        (List<TimeSpan> waits, List<bool> waiting, _) = await RunAsync(call => call < 3 ? throw new IOException("drop") : Task.CompletedTask, cancel: TestContext.Current.CancellationToken);

        Assert.Equal([TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)], waits);
        Assert.Equal([true, false, true, false, true, false], waiting);
        Assert.True(ResumeRetry.Waits.Zip(ResumeRetry.Waits.Skip(1), (a, b) => b > a).All(grew => grew));
    }

    [Fact]
    public async Task After_the_last_retry_it_gives_up_and_counts_it_once()
    {
        (List<TimeSpan> waits, _, List<ResumeOutcome> reported) = await RunAsync(_ => throw new HttpRequestException("no network"), cancel: TestContext.Current.CancellationToken);

        Assert.Equal(ResumeRetry.Waits.Count + 1, waits.Count); // every wait, then the failure that reached the caller (the marker)
        Assert.Equal([ResumeOutcome.GaveUp], reported);
    }

    [Fact]
    public async Task Coming_back_online_retries_at_once()
    {
        var waits = new List<TimeSpan>();
        int calls = 0;
        var tally = new ResumeTally();
        await ResumeRetry.RunAsync(
            () => calls++ == 0 ? throw new IOException("drop") : Task.CompletedTask,
            ex => ResumeRetry.IsDrop(ex, false),
            (wait, token) =>
            {
                waits.Add(wait);
                return Task.Delay(Timeout.Infinite, token);
            },
            _ => Task.CompletedTask,
            _ => { },
            tally,
            TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(2, calls);
        Assert.Single(waits);
    }

    [Theory]
    [InlineData(HttpStatusCode.PaymentRequired)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task A_refusal_is_never_retried_here(HttpStatusCode status)
    {
        int calls = 0;

        await Assert.ThrowsAsync<HttpRequestException>(() => ResumeRetry.RunAsync(
            () => calls++ >= 0 ? throw new HttpRequestException("refused", null, status) : Task.CompletedTask,
            ex => ResumeRetry.IsDrop(ex, false),
            (_, token) => Task.Delay(Timeout.Infinite, token),
            NoOnline,
            _ => { },
            new ResumeTally(),
            TestContext.Current.CancellationToken));

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Which_failures_are_a_drop()
    {
        Assert.True(ResumeRetry.IsDrop(new IOException("cut"), false));
        Assert.True(ResumeRetry.IsDrop(new TimeoutException(), false));
        Assert.True(ResumeRetry.IsDrop(new OperationCanceledException(), false)); // a stall nobody asked for
        Assert.True(ResumeRetry.IsDrop(new HttpRequestException("no network"), false));
        Assert.True(ResumeRetry.IsDrop(new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable), false));
        Assert.False(ResumeRetry.IsDrop(new OperationCanceledException(), true)); // the grown-up's Cancel deletes the part
        Assert.False(ResumeRetry.IsDrop(new HttpRequestException("gone", null, HttpStatusCode.NotFound), false));
        Assert.False(ResumeRetry.IsDrop(new IOException(StoreDownloadRun.TooLargeMessage), false));
        Assert.False(ResumeRetry.IsDrop(new InvalidDataException("not a zip"), false));
    }

    [Fact]
    public async Task The_grown_ups_cancel_is_not_retried()
    {
        using var cancel = new CancellationTokenSource();
        int calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ResumeRetry.RunAsync(
            () =>
            {
                calls++;
                cancel.Cancel();
                throw new OperationCanceledException(cancel.Token);
            },
            ex => ResumeRetry.IsDrop(ex, cancel.IsCancellationRequested),
            (_, token) => Task.Delay(Timeout.Infinite, token),
            NoOnline,
            _ => { },
            new ResumeTally(),
            cancel.Token));

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task The_outcome_is_resumed_restarted_or_gave_up_and_a_clean_download_counts_nothing()
    {
        var reported = new List<ResumeOutcome>();
        var clean = new ResumeTally(reported.Add);
        await ResumeRetry.RunAsync(() => Task.CompletedTask, _ => false, (_, _) => Task.CompletedTask, NoOnline, _ => { }, clean, TestContext.Current.CancellationToken);
        Assert.Empty(reported);

        Assert.Equal(["resumed", "restarted", "gave_up"], new[] { ResumeOutcome.Resumed, ResumeOutcome.Restarted, ResumeOutcome.GaveUp }.Select(ResumeWire.NameOf));
        Assert.Equal(["book", "audio"], new[] { ResumeFile.Book, ResumeFile.Audio }.Select(ResumeWire.NameOf));
    }

    [Fact]
    public void Part_names_are_fixed_per_book_version_and_size()
    {
        Assert.Equal("b1-v3-standard.part", PartFiles.BookPart("b1", 3, PictureSize.Standard));
        Assert.Equal("b1-v3-high.part", PartFiles.BookPart("b1", 3, PictureSize.High));
        Assert.Equal("b1-v3-quick.part", PartFiles.BookPart("b1", 3, PictureSize.Quick));
        Assert.Equal(PartFiles.BookPart("b1", 3, PictureSize.Standard), PartFiles.BookPart("b1", 3, PictureSize.StandardThenHigh));
        Assert.Equal("b1-fa-v2.part", PartFiles.PackPart("B1", "fa", 2));
    }

    [Fact]
    public void DeleteLeftoverParts_keeps_a_part_it_can_continue_and_deletes_the_rest()
    {
        TimeSpan fresh = TimeSpan.FromHours(3);
        Assert.Equal(PartVerdict.Keep, PartFiles.JudgeBookPart("b1-v3-standard.part", "b1", 3, fresh));
        Assert.Equal(PartVerdict.Keep, PartFiles.JudgeBookPart("b1-v3-standard.part.meta", "b1", 3, fresh));
        Assert.Equal(PartVerdict.Keep, PartFiles.JudgeBookPart("b1-v3-standard.part", "b1", null, fresh)); // the listing is not known yet
        Assert.Equal(PartVerdict.Delete, PartFiles.JudgeBookPart("b1-v2-standard.part", "b1", 3, fresh)); // an old version
        Assert.Equal(PartVerdict.Delete, PartFiles.JudgeBookPart("b1-v3-standard.part", "b1", 3, TimeSpan.FromDays(7.1)));
        Assert.Equal(PartVerdict.Delete, PartFiles.JudgeBookPart($"b1-{Guid.NewGuid():N}.part", "b1", 3, fresh)); // the old random name can never be continued
        Assert.False(PartFiles.IsBookPart("b1-fa-v3-standard.part", "b1")); // the part of another book id that starts the same
    }

    [Fact]
    public void An_audio_part_is_deleted_when_old_or_not_newer_than_the_installed_pack()
    {
        TimeSpan fresh = TimeSpan.FromHours(1);
        int? Installed(string book, string language) => book == "b1" && language == "fa" ? 2 : null;

        Assert.Equal(PartVerdict.Keep, PartFiles.JudgePackPart("b1-fa-v3.part", fresh, Installed));
        Assert.Equal(PartVerdict.Keep, PartFiles.JudgePackPart("b1-en-v1.part.meta", fresh, Installed));
        Assert.Equal(PartVerdict.Delete, PartFiles.JudgePackPart("b1-fa-v2.part", fresh, Installed));
        Assert.Equal(PartVerdict.Delete, PartFiles.JudgePackPart("b1-fa-v3.part", TimeSpan.FromDays(8), Installed));
        Assert.Equal(PartVerdict.Delete, PartFiles.JudgePackPart($"b1-fa-v3-{Guid.NewGuid():N}.part", fresh, Installed));
        Assert.Equal(("b1", "fa", 3), PartFiles.PackPartOf("b1-fa-v3.part"));
    }
}
