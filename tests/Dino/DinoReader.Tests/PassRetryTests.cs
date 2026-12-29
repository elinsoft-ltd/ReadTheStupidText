using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 746 line g: a gallery pass that threw is asked for again, at most three times in a row, so a cold start cannot leave the rail without its lock row. The app's own files are MAUI code the test project cannot load, so their wiring is read from the source.</summary>
public class PassRetryTests
{
    private const UiWork Owed = UiWork.Chrome | UiWork.TabBuild;

    [Fact]
    public void Three_failures_in_a_row_ask_for_another_pass_and_the_fourth_does_not()
    {
        var retry = new PassRetry();

        bool[] asked = [.. Enumerable.Range(0, 6).Select(_ => retry.Failed().Retry)];

        Assert.Equal([true, true, true, false, false, false], asked);
    }

    [Fact]
    public void A_streak_of_failures_is_reported_once()
    {
        var retry = new PassRetry();

        bool[] reported = [.. Enumerable.Range(0, 5).Select(_ => retry.Failed().Report)];

        Assert.Equal([true, false, false, false, false], reported);
    }

    [Fact]
    public void A_pass_that_worked_starts_the_count_and_the_report_again()
    {
        var retry = new PassRetry();
        for (int i = 0; i < 5; i++)
        {
            retry.Failed();
        }

        Assert.True(retry.Succeeded());

        Assert.Equal(new PassFailure(Report: true, Retry: true), retry.Failed());
        Assert.Equal(new PassFailure(Report: false, Retry: true), retry.Failed());
    }

    [Fact]
    public void A_pass_that_worked_with_no_failure_before_it_ends_no_streak()
    {
        var retry = new PassRetry();
        Assert.False(retry.Succeeded());

        retry.Failed();
        Assert.True(retry.Succeeded());
        Assert.False(retry.Succeeded());
    }

    [Fact]
    public void The_wait_is_short_but_not_nothing() => Assert.InRange(PassRetry.Delay, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(500));

    [Fact]
    public async Task The_retry_takes_the_work_the_failed_pass_owed()
    {
        var page = new FakePage(failures: 1);

        await page.RequestChromeAsync();
        Assert.True(page.Pending.Has(Owed));
        Assert.Single(page.Delayed);
        Assert.Equal(1, page.Builds); // nothing ran again inside the failing pass

        await page.RunDelayedAsync();

        Assert.Equal(2, page.Builds);
        Assert.False(page.Pending.Any);
        Assert.Empty(page.Delayed);
        Assert.Equal(1, page.Reports);
    }

    [Fact]
    public async Task A_build_that_always_throws_stops_after_the_third_retry_and_keeps_its_work_for_the_next_request()
    {
        var page = new FakePage(failures: 4);

        await page.RequestChromeAsync();
        for (int i = 0; i < 10; i++)
        {
            await page.RunDelayedAsync();
        }

        Assert.Equal(1 + PassRetry.MaxTries, page.Builds);
        Assert.Equal(1, page.Reports);
        Assert.True(page.Pending.Has(Owed));

        await page.RequestChromeAsync();
        Assert.Equal(2 + PassRetry.MaxTries, page.Builds);
        Assert.False(page.Pending.Any);
    }

    [Fact]
    public async Task A_page_torn_down_before_the_retry_runs_nothing_and_builds_when_it_is_back()
    {
        var page = new FakePage(failures: 1);
        await page.RequestChromeAsync();

        page.HasHandler = false;
        await page.RunDelayedAsync();
        Assert.Equal(1, page.Builds);

        page.HasHandler = true;
        await page.ReplayAsync();
        Assert.Equal(2, page.Builds);
        Assert.False(page.Pending.Any);
    }

    [Fact]
    public async Task A_retry_after_another_pass_did_the_work_builds_nothing()
    {
        var page = new FakePage(failures: 1);
        await page.RequestChromeAsync();
        await page.RequestChromeAsync();
        Assert.Equal(2, page.Builds);

        await page.RunDelayedAsync();

        Assert.Equal(2, page.Builds);
    }

    [Fact]
    public void The_page_asks_again_after_the_wait_and_reports_only_the_first_failure()
    {
        string failure = Member("GalleryPage.xaml.cs", "private void ReportPassFailure(");

        Assert.Contains("_pending.Request(PassRetryWork);", failure);
        Assert.Contains("_passRetry.Failed();", failure);
        Assert.Contains("if (failure.Report)\n\t\t{\n\t\t\tDinoFallbacks.Report(FallbackArea.Ui, FallbackReason.LayoutFailed);", failure);
        Assert.Contains("if (failure.Retry)\n\t\t{\n\t\t\tDispatcher.DispatchDelayed(PassRetry.Delay, Replay);", failure);
        Assert.Contains("PassRetryWork = UiWork.Chrome | UiWork.TabBuild;", Source("GalleryPage.xaml.cs"));
    }

    [Fact]
    public void A_pass_that_threw_is_not_replayed_at_once_and_only_a_finished_one_ends_the_streak()
    {
        string end = Member("GalleryPage.xaml.cs", "private void EndUiPass(");

        Assert.Contains("_pending.Restore(left);", end);
        Assert.Contains("!threw && !_pending.Has(PassRetryWork) && _passRetry.Succeeded()", end);
        Assert.Contains("_replayWanted && !threw", end);
    }

    [Fact]
    public void A_corner_tab_build_starts_from_nothing()
    {
        string rebuild = Member("CornerTabs.cs", "private void Rebuild()");

        Assert.Contains("Children.Clear();\n\t\t(_tip, _lockHint, _lockGlyph, _lockLabel, _lockBox) = (null, null, null, null, null);", rebuild);
        Assert.Contains("\n\t\tNewItems();", rebuild);
        Assert.Contains("(_roots, _hits, _hovered) = (roots, hits, -1);", Member("CornerTabs.cs", "private void NewItems()"));
        Assert.Contains("Pulse = new LockPulse();", Member("CornerTabs.cs", "private void NewItems()"));
    }

    [Fact]
    public void A_corner_tab_build_puts_in_only_its_own_new_layout_and_never_moves_a_view_of_an_earlier_one()
    {
        string all = Source("CornerTabs.cs") + Source("Tour", "CornerTabs.Stacked.cs");

        Assert.Equal(2, all.Split("Children.Add(").Length - 1); // the build itself, and the tip into the rail's foot
        Assert.Contains("\n\t\tChildren.Add(build);", Member("CornerTabs.cs", "private void Rebuild()"));
        Assert.DoesNotContain("this.Add(", all);
        Assert.DoesNotContain(".Remove(", all); // a view taken from its old parent is a view about to be put in again
        Assert.Equal(1, all.Split("new Border[").Length - 1);
        Assert.Equal(1, all.Split("new Button[").Length - 1);
    }

    [Fact]
    public void What_a_replaced_builds_views_still_raise_is_dropped()
    {
        Assert.Contains("ReferenceEquals(_roots[i], root)", Source("CornerTabs.cs"));
        foreach (string signature in (string[])["private Border NewRoot(", "private Button NewTabHit(", "private Button NewLockHit(", "private void SetHover("])
        {
            Assert.Contains("IsCurrent(", Member("CornerTabs.cs", signature));
        }

        Assert.Contains("ReferenceEquals(tip, _tip)", Member("CornerTabs.cs", "private void AskTipFitOnceBuilt("));
    }

    [Fact]
    public void The_rail_foot_uses_the_shared_gap_and_a_new_tip_is_measured_once_it_has_a_native_side()
    {
        string rail = Member("CornerTabs.cs", "private void BuildRail(");

        Assert.Contains("Spacing = CornerLayout.RailFootGap", rail);
        Assert.Contains("Margin = new Thickness(0, 0, 0, CornerLayout.RailFootGap)", rail);
        Assert.Contains("tip.HandlerChanged += (_, _) => AskTipFitOnceBuilt(tip);", rail);
        Assert.Contains("_tip?.Handler is null", Member("CornerTabs.cs", "private void AskTipFit()"));
        Assert.Contains("if (!_building &&", Member("CornerTabs.cs", "private void AskTipFitOnceBuilt("));
    }

    [Fact]
    public void The_stall_timer_posts_nothing_before_windows_has_a_main_thread()
    {
        string source = Source("Testing", "MainThreadStallTrace.cs");

        Assert.Contains("#if WINDOWS\n\t\tWindowStateManager.Default.GetActiveWindow()?.DispatcherQueue is not null;\n#else\n\t\ttrue;\n#endif", source);
        Assert.Contains("if (HasMainThread && Meter.OnTimer(", Member("Testing/MainThreadStallTrace.cs", "private static void Tick()"));
    }

    private static string Source(params string[] path) =>
        File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])).ReplaceLineEndings("\n");

    // The text of one member: from its signature to its closing brace.
    private static string Member(string file, string signature)
    {
        string text = Source(file.Split('/'));
        int start = text.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"not found: {signature}");
        return text[start..text.IndexOf("\n\t}", start, StringComparison.Ordinal)];
    }

    // The page's wiring around the real queue, pass, record and retry, with a build that throws the first few times.
    private sealed class FakePage
    {
        private readonly LatestWinsQueue<UiWork> _passes;
        private readonly PassRetry _retry = new();
        private int _failures;

        public FakePage(int failures)
        {
            _failures = failures;
            var pass = new ShelfUiPass(Pending, () => HasHandler, Runnable, _ => Task.CompletedTask, BuildAsync);
            _passes = new LatestWinsQueue<UiWork>((a, b) => a | b, pass.RunAsync, OnError);
        }

        public PendingUiWork Pending { get; } = new();

        public Queue<Func<Task>> Delayed { get; } = new();

        public bool HasHandler { get; set; } = true;

        public int Builds { get; private set; }

        public int Reports { get; private set; }

        public Task RequestChromeAsync()
        {
            Pending.Request(UiWork.Chrome);
            return _passes.Request(UiWork.Chrome);
        }

        public Task ReplayAsync() => UiWorkRules.ShouldReplay(Pending.Snapshot(), Runnable()) ? _passes.Request(UiWork.None) : Task.CompletedTask;

        public Task RunDelayedAsync() => Delayed.TryDequeue(out Func<Task>? next) ? next() : Task.CompletedTask;

        private UiWork Runnable() => UiWorkRules.Runnable(HasHandler, tabsHandler: true, windowSized: true);

        // The chrome part is done before the tabs throw, as in the app: the pass itself gives nothing back.
        private Task BuildAsync(UiWork taken)
        {
            Builds++;
            if (_failures > 0)
            {
                _failures--;
                throw new InvalidOperationException("half-built rail");
            }

            _retry.Succeeded();
            return Task.CompletedTask;
        }

        private void OnError(Exception ex)
        {
            Pending.Request(Owed);
            PassFailure failure = _retry.Failed();
            Reports += failure.Report ? 1 : 0;
            if (failure.Retry)
            {
                Delayed.Enqueue(ReplayAsync);
            }
        }
    }
}
