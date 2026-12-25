namespace DinoReader.Tests;

/// <summary>Slice 721: a store sheet counts as gone only when the page was covered and is back in front for the grace time.</summary>
public class SheetWatchTests
{
    private static readonly TimeSpan Grace = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan WellPast = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task A_page_back_in_front_for_the_grace_time_means_the_sheet_is_gone()
    {
        var watch = new SheetWatch(Grace);
        watch.PageCovered();
        watch.PageInFront();

        await watch.Closed.WaitAsync(Patience, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_page_that_was_never_covered_or_is_still_covered_is_not_an_ending()
    {
        var notYetOpen = new SheetWatch(Grace);
        notYetOpen.PageInFront();
        var open = new SheetWatch(Grace);
        open.PageCovered();

        await Task.Delay(WellPast, TestContext.Current.CancellationToken);

        Assert.False(notYetOpen.Closed.IsCompleted);
        Assert.False(open.Closed.IsCompleted);
    }

    [Fact]
    public async Task Coming_back_to_a_sheet_that_is_still_open_covers_the_page_again_and_starts_over()
    {
        var watch = new SheetWatch(Grace);
        watch.PageCovered();
        watch.PageInFront(); // the app comes back to the front...
        watch.PageCovered(); // ...and its sheet is still on top

        await Task.Delay(WellPast, TestContext.Current.CancellationToken);
        Assert.False(watch.Closed.IsCompleted);

        watch.PageInFront();
        await watch.Closed.WaitAsync(Patience, TestContext.Current.CancellationToken);
    }
}
