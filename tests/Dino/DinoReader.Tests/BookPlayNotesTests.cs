using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 643 B1: which of the three one-time play counts a start and a finish send, from the note the phone keeps per store book.</summary>
public sealed class BookPlayNotesTests
{
    private const string Book = "0123456789abcdef0123456789abcdef";
    private const string OtherBook = "fedcba9876543210fedcba9876543210";
    private static readonly DateOnly Day = new(2026, 12, 14);

    private readonly Dictionary<string, string> _saved = [];

    // A new instance over the same saved values is what an app restart gives.
    private BookPlayNotes Notes() => new(key => _saved.GetValueOrDefault(key), (key, value) => _saved[key] = value, () => _canCount);

    private bool _canCount = true;

    [Fact]
    public void NothingIsNotedWhileCountsWouldBeDropped()
    {
        BookPlayNotes notes = Notes();
        _canCount = false;

        Assert.Empty(notes.Start(Book, Day));
        Assert.Null(notes.Finish(Book, Day));
        Assert.Empty(_saved);

        _canCount = true;
        Assert.Equal(UsageEventName.BookFirstFinish, notes.Finish(Book, Day));
        Assert.Equal([UsageEventName.BookReplayed, UsageEventName.BookStartedMonth], notes.Start(Book, Day));
    }

    [Fact]
    public void AMonthlyNoteDatedInTheFutureIsDueAgain()
    {
        BookPlayNotes notes = Notes();
        notes.Start(Book, Day.AddDays(400));

        Assert.Equal([UsageEventName.BookStartedMonth], notes.Start(Book, Day));
        Assert.Empty(notes.Start(Book, Day.AddDays(1)));
    }

    [Fact]
    public void AFailingSettingsStoreCountsNothingAndDoesNotThrow()
    {
        BookPlayNotes notes = new(_ => throw new InvalidOperationException(), (_, _) => { }, () => true);

        Assert.Empty(notes.Start(Book, Day));
        Assert.Null(notes.Finish(Book, Day));
    }

    [Fact]
    public void TheFirstFinishIsCountedOnce()
    {
        BookPlayNotes notes = Notes();

        Assert.Equal(UsageEventName.BookFirstFinish, notes.Finish(Book, Day));
        Assert.Null(notes.Finish(Book, Day));
        Assert.Null(notes.Finish(Book, Day.AddDays(60)));
        Assert.Equal(UsageEventName.BookFirstFinish, notes.Finish(OtherBook, Day));
    }

    [Fact]
    public void AReplayIsCountedOnlyAfterAFinishAndOnlyOnce()
    {
        BookPlayNotes notes = Notes();

        Assert.DoesNotContain(UsageEventName.BookReplayed, notes.Start(Book, Day));
        Assert.DoesNotContain(UsageEventName.BookReplayed, notes.Start(Book, Day));
        notes.Finish(Book, Day);

        Assert.Equal([UsageEventName.BookReplayed], notes.Start(Book, Day));
        Assert.Empty(notes.Start(Book, Day));
        Assert.DoesNotContain(UsageEventName.BookReplayed, notes.Start(OtherBook, Day));
    }

    [Fact]
    public void AMonthlyStartIsCountedAgainAfter30DaysAndNotBefore()
    {
        BookPlayNotes notes = Notes();

        Assert.Equal([UsageEventName.BookStartedMonth], notes.Start(Book, Day));
        Assert.Empty(notes.Start(Book, Day.AddDays(29)));
        Assert.Equal([UsageEventName.BookStartedMonth], notes.Start(Book, Day.AddDays(30)));
        Assert.Empty(notes.Start(Book, Day.AddDays(59)));
        Assert.Equal([UsageEventName.BookStartedMonth], notes.Start(Book, Day.AddDays(60)));
    }

    [Fact]
    public void TheNotesSurviveAnAppRestart()
    {
        Notes().Start(Book, Day);
        Notes().Finish(Book, Day);

        Assert.Null(Notes().Finish(Book, Day));
        Assert.Equal([UsageEventName.BookReplayed], Notes().Start(Book, Day.AddDays(1)));
        Assert.Empty(Notes().Start(Book, Day.AddDays(1)));
    }

    [Theory]
    [InlineData(UsageEventName.BookFirstFinish)]
    [InlineData(UsageEventName.BookReplayed)]
    [InlineData(UsageEventName.BookStartedMonth)]
    public void ADemoReadSendsNoPlayCount(string name)
    {
        Assert.False(DemoReadCounting.Counts(name, demoRead: true));
        Assert.True(DemoReadCounting.Counts(name, demoRead: false));
    }

    [Fact]
    public void AnOwnBookGetsNoNote()
    {
        BookPlayNotes notes = Notes();

        Assert.Empty(notes.Start(null, Day));
        Assert.Null(notes.Finish(null, Day));
        Assert.Empty(_saved);
    }
}
