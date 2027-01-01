using DinoReader.Core;

namespace DinoReader.Tests;

public sealed class BookAskThrottleTests
{
    private static readonly DateTimeOffset Start = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(false, 5, false)] // the page appeared again: held
    [InlineData(false, 31, true)]
    [InlineData(true, 5, true)] // Slice 801: a person's retry tap is never held
    [InlineData(true, 0, true)]
    public void ASecondAsk_IsHeldOnlyWhenItIsAutomaticAndSoon(bool byPerson, int secondsLater, bool allowed)
    {
        var throttle = new BookAskThrottle(Window);
        Assert.True(throttle.Allows("book", Start, byPerson: false));

        Assert.Equal(allowed, throttle.Allows("book", Start.AddSeconds(secondsLater), byPerson));
    }

    [Fact]
    public void APersonsAsk_StillHoldsTheAutomaticOneThatFollows()
    {
        var throttle = new BookAskThrottle(Window);
        Assert.True(throttle.Allows("book", Start, byPerson: true));

        Assert.False(throttle.Allows("book", Start.AddSeconds(1), byPerson: false));
        Assert.True(throttle.Allows("other", Start.AddSeconds(1), byPerson: false));
    }
}
