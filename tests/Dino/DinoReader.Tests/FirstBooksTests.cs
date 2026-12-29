using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>The shelf's background queue banner, all that is left of the first-run book picker's rules (Slice 701).</summary>
public class FirstBooksTests
{
    [Theory]
    [InlineData(0, QueueLine.Hidden)] // Slice 596: books on their way say so on their own covers
    [InlineData(1, QueueLine.OneFailed)]
    [InlineData(2, QueueLine.ManyFailed)]
    [InlineData(9, QueueLine.ManyFailed)]
    public void The_banner_shows_only_books_that_failed(int booksFailed, QueueLine expected) =>
        Assert.Equal(expected, FirstBooks.LineFor(booksFailed));
}
