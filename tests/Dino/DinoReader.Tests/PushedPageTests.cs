using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 part D: a page that closes while it is still being pushed (an instant face match) is popped after the push, never during it.</summary>
public sealed class PushedPageTests
{
    [Fact]
    public async Task A_pop_asked_during_the_push_runs_after_it()
    {
        var page = new PushedPage();
        var platform = new TaskCompletionSource();
        List<string> order = [];
        Task? pop = null;

        Task push = page.ShowAsync(async () =>
        {
            pop = page.PopAsync(() => Note(order, "popped"));
            await platform.Task;
            order.Add("pushed");
        });

        Assert.Empty(order);
        platform.SetResult();
        await push;
        await pop!;
        Assert.Equal(["pushed", "popped"], order);
    }

    [Fact]
    public async Task A_pop_after_the_push_runs_at_once()
    {
        var page = new PushedPage();
        List<string> order = [];
        await page.ShowAsync(() => Note(order, "pushed"));

        Task pop = page.PopAsync(() => Note(order, "popped"));

        Assert.True(pop.IsCompletedSuccessfully);
        Assert.Equal(["pushed", "popped"], order);
    }

    [Fact]
    public async Task A_push_that_fails_does_not_keep_a_pop_waiting()
    {
        var page = new PushedPage();
        await Assert.ThrowsAsync<InvalidOperationException>(() => page.ShowAsync(() => throw new InvalidOperationException()));

        Task pop = page.PopAsync(() => Task.CompletedTask);

        Assert.True(pop.IsCompletedSuccessfully);
    }

    private static Task Note(List<string> order, string what)
    {
        order.Add(what);
        return Task.CompletedTask;
    }
}
