using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>The shelf's background queue banner, all that is left of the first-run book picker's rules (Slice 701).</summary>
public class FirstBooksTests
{
    [Theory]
    [InlineData(0, 0, 2, QueueLine.Failed)]
    [InlineData(0, 0, 0, QueueLine.Hidden)]
    [InlineData(3, 1, 2, QueueLine.OneBook)]
    public void The_banner_shows_a_failed_job_only_when_nothing_is_running(int jobs, int books, int failed, QueueLine expected) =>
        Assert.Equal(expected, FirstBooks.LineFor(jobs, books, failed));

    [Theory]
    [InlineData(0, 0, QueueLine.Hidden)]
    [InlineData(0, 2, QueueLine.Hidden)]
    [InlineData(3, 0, QueueLine.Audio)]
    [InlineData(4, 1, QueueLine.OneBook)]
    [InlineData(5, 2, QueueLine.ManyBooks)]
    public void The_shelf_queue_banner_is_hidden_with_no_job_and_counts_books_before_audio(int jobs, int books, QueueLine expected) =>
        Assert.Equal(expected, FirstBooks.LineFor(jobs, books));
}
