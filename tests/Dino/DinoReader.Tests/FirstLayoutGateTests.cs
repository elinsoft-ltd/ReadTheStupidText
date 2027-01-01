using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 C1d: background start work waits (bounded) for the first layout.
public sealed class FirstLayoutGateTests
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    [Fact]
    public void The_app_opens_the_gate_at_the_first_layout_and_the_client_no_longer_starts_the_read_when_built()
    {
        string app = Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string client = File.ReadAllText(Path.Combine(app, "StoreClient.cs"));
        string window = File.ReadAllText(Path.Combine(app, "App.xaml.cs"));
        string create = client[client.IndexOf("private static SavedListMemory CreateSavedList", StringComparison.Ordinal)..];
        create = create[..create.IndexOf("LoadSavedListingMarked(IFallbackSink", StringComparison.Ordinal)];

        Assert.DoesNotContain(".Start()", create);
        Assert.Contains("OpenSavedListAtFirstLayout(navigation, store)", window);
        Assert.Contains("page.SizeChanged -= OnSizeChanged", window);
        Assert.Contains("WaitForListMomentAsync()", client); // Slice 775 C1e (e): the sweep and the price read wait for the list moment, which waits for the first layout
        Assert.Contains("_firstLayout.WaitAsync(FirstLayoutGate.DefaultWait)", File.ReadAllText(Path.Combine(app, "StoreClient.ShelfIndex.cs")));
    }

    [Fact]
    public async Task A_waiter_continues_after_the_gate_opens()
    {
        var gate = new FirstLayoutGate();
        Task<bool> waiting = gate.WaitAsync(Patience);
        Assert.False(waiting.IsCompleted);

        gate.Open();

        Assert.True(await waiting.WaitAsync(Patience, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_open_gate_answers_at_once()
    {
        var gate = new FirstLayoutGate();
        gate.Open();

        Task<bool> waiting = gate.WaitAsync(Patience);

        Assert.True(waiting.IsCompleted);
        Assert.True(await waiting);
    }

    [Fact]
    public async Task A_gate_never_opened_gives_up_after_the_timeout()
    {
        var gate = new FirstLayoutGate();

        Assert.False(await gate.WaitAsync(Short));
        Assert.False(gate.IsOpen);
    }

    [Fact]
    public async Task Opening_twice_is_harmless()
    {
        var gate = new FirstLayoutGate();
        gate.Open();
        gate.Open();

        Assert.True(gate.IsOpen);
        Assert.True(await gate.WaitAsync(Short));
    }

    [Fact]
    public async Task Open_never_runs_a_waiters_code_on_the_thread_that_opens()
    {
        var gate = new FirstLayoutGate();
        using var release = new ManualResetEventSlim(false);
        Task waiter = Task.Run(async () =>
        {
            await gate.WaitAsync(Patience);
            release.Wait(Patience); // the waiter's own code holds its thread: run inline, Open() would be held with it
        }, TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken); // let the waiter start waiting

        Task opening = Task.Run(gate.Open, TestContext.Current.CancellationToken);
        bool openReturned = opening.Wait(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        release.Set();
        await waiter.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.True(openReturned);
    }
}
