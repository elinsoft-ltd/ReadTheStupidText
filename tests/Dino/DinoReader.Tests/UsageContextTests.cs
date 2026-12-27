using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 351: who and when on every count. Buckets only, no id; the stored first-launch day and count never reach the JSON.
public class UsageContextTests
{
    private static readonly DateOnly Day1 = new(2026, 11, 1);

    [Theory]
    [InlineData(1, 0, "first")]
    [InlineData(2, 0, "d0")]
    [InlineData(2, 1, "d1_7")]
    [InlineData(3, 7, "d1_7")]
    [InlineData(3, 8, "d8_30")]
    [InlineData(9, 30, "d8_30")]
    [InlineData(9, 31, "m1_3")]
    [InlineData(9, 90, "m1_3")]
    [InlineData(9, 91, "m3_6")]
    [InlineData(9, 180, "m3_6")]
    [InlineData(9, 181, "m6_9")]
    [InlineData(9, 270, "m6_9")]
    [InlineData(9, 271, "m9_12")]
    [InlineData(9, 365, "m9_12")]
    [InlineData(9, 366, "y1")]
    [InlineData(9, 730, "y1")]
    [InlineData(9, 731, "y2")]
    [InlineData(9, 1095, "y2")]
    [InlineData(9, 1096, "y3")]
    [InlineData(9, 1460, "y3")]
    [InlineData(9, 1461, "y4")]
    [InlineData(9, 1825, "y4")]
    [InlineData(40, 1826, "y5_plus")]
    [InlineData(40, 4000, "y5_plus")]
    public void InstallAge_ChangesAtTheBucketEdges(int launchNumber, int daysLater, string expected)
    {
        Assert.Equal(expected, UsageContext.InstallAgeOf(Day1, Day1.AddDays(daysLater), launchNumber));
    }

    [Fact]
    public void InstallAge_AClockThatWentBackwardsIsStillTheSameDay()
    {
        Assert.Equal("d0", UsageContext.InstallAgeOf(Day1, Day1.AddDays(-3), 4));
    }

    [Theory]
    [InlineData(0, "1")]
    [InlineData(1, "1")]
    [InlineData(2, "2")]
    [InlineData(3, "3_5")]
    [InlineData(5, "3_5")]
    [InlineData(6, "6_20")]
    [InlineData(20, "6_20")]
    [InlineData(21, "21_100")]
    [InlineData(100, "21_100")]
    [InlineData(101, "100_plus")]
    [InlineData(5000, "100_plus")]
    public void LaunchNo_ChangesAtTheBucketEdges(int launchNumber, string expected)
    {
        Assert.Equal(expected, UsageContext.LaunchNoOf(launchNumber));
    }

    [Theory]
    [InlineData(-1, "0")]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(2, "2")]
    [InlineData(3, "3_5")]
    [InlineData(6, "6_20")]
    [InlineData(21, "21_100")]
    [InlineData(101, "100_plus")]
    public void ListenNo_IsARangeAndNeverTheCount(int listens, string expected)
    {
        Assert.Equal(expected, UsageContext.ListenNoOf(listens));
    }

    [Fact]
    public void UsageLaunch_CountsListensOnAndSavesThemButSendsOnlyTheRange()
    {
        var store = new MemoryLaunchStore { FirstDay = "2026-11-01", Launches = 1, Listens = 4 };
        var launch = new UsageLaunch(store, Day1, () => 0);

        Assert.Equal("3_5", launch.ListenNo);
        launch.CountListen();
        launch.CountListen();

        Assert.Equal("6_20", launch.ListenNo);
        Assert.Equal(6, store.Listens);
    }

    [Fact]
    public async Task UsageLaunch_ListensCountedFromManyThreadsAreAllCounted()
    {
        // Slice 512: CountListen reads, adds and saves under one lock; without it two threads save the same number and listens are lost.
        var store = new MemoryLaunchStore { FirstDay = "2026-11-01", Launches = 1 };
        var launch = new UsageLaunch(store, Day1, () => 0);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(thread => Task.Run(() =>
        {
            for (int i = 0; i < 250; i++)
            {
                launch.CountListen();
                Assert.NotNull(launch.ListenNo);
            }
        })));

        Assert.Equal(2000, store.Listens);
    }

    [Fact]
    public void UsageLaunch_AListenStoreThatThrowsLeavesNoneAndSaysSo()
    {
        var launch = new UsageLaunch(new MemoryLaunchStore { FirstDay = "2026-11-01", Launches = 1, FailListens = true }, Day1, () => 0);

        launch.CountListen();

        Assert.Equal("none", launch.ListenNo);
        Assert.True(launch.StoreFailed);
    }

    [Fact]
    public void TheListenAndPlanFieldsGoOutAsCamelCaseJson_AndOlderRowsLeaveThemOut()
    {
        var count = new UsageEvent("book_listened", "own", "en", "own", false, "1.124.0", "android", "2026-12-05", 1, ListenNo: "3_5", PlanState: "trial_d3_5");

        using JsonDocument json = JsonDocument.Parse(UsageBatch.ToJson([count]));
        JsonElement sent = json.RootElement.GetProperty("events")[0];

        Assert.Equal("3_5", sent.GetProperty("listenNo").GetString());
        Assert.Equal("trial_d3_5", sent.GetProperty("planState").GetString());
        Assert.DoesNotContain("planState", UsageBatch.ToJson([count with { PlanState = null }]));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(999, 0)]
    [InlineData(1000, 1)]
    [InlineData(95_900, 95)]
    [InlineData(86_400_000, 86_400)]
    [InlineData(999_999_999, 86_400)]
    [InlineData(-5000, 0)]
    public void SinceLaunch_IsWholeSecondsCappedAtADay(long milliseconds, int expected)
    {
        Assert.Equal(expected, UsageContext.SinceLaunchOf(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void LaunchHistory_NothingStoredIsTheFirstLaunch()
    {
        LaunchHistory.Launch launch = LaunchHistory.Begin(null, 0, Day1);

        Assert.Equal(new LaunchHistory.Launch("2026-11-01", 1, "first", "1"), launch);
    }

    [Fact]
    public void LaunchHistory_AReturningLaunchCountsOnAndKeepsTheFirstDay()
    {
        LaunchHistory.Launch launch = LaunchHistory.Begin("2026-11-01", 4, Day1.AddDays(3));

        Assert.Equal(new LaunchHistory.Launch("2026-11-01", 5, "d1_7", "3_5"), launch);
    }

    [Theory]
    [InlineData("garbage", 3)]
    [InlineData("", 3)]
    [InlineData("2026-11-01", -2)]
    public void LaunchHistory_DamagedStorageStartsOverAsAFirstLaunch(string? day, int launches)
    {
        Assert.Equal(new LaunchHistory.Launch("2026-11-03", 1, "first", "1"), LaunchHistory.Begin(day, launches, new DateOnly(2026, 11, 3)));
    }

    [Fact]
    public void UsageLaunch_SavesTheNewValuesAndStampsTheBuckets()
    {
        var store = new MemoryLaunchStore { FirstDay = "2026-11-01", Launches = 5 };
        long now = 10_000;

        var launch = new UsageLaunch(store, Day1.AddDays(40), () => now);
        now += 12_500;

        Assert.Equal("m1_3", launch.InstallAge);
        Assert.Equal("6_20", launch.LaunchNo);
        Assert.Equal(12, launch.SinceLaunch());
        Assert.Equal(("2026-11-01", 6), (store.FirstDay, store.Launches));
    }

    [Fact]
    public void UsageLaunch_AStoreThatThrowsLeavesNoneBucketsAndSaysSo()
    {
        var launch = new UsageLaunch(new ThrowingLaunchStore(), Day1, () => 0);

        Assert.Equal("none", launch.InstallAge);
        Assert.Equal("none", launch.LaunchNo);
        Assert.True(launch.StoreFailed);
    }

    [Fact]
    public void TheContextFieldsGoOutAsCamelCaseJson_AndTheStoredDayAndCountDoNot()
    {
        var count = new UsageEvent("app_opened", "none", "en", "none", false, "1.124.0", "android", "2026-11-12", 1, UiLang: "fa", InstallAge: "first", LaunchNo: "1", SinceLaunch: 3);

        using JsonDocument json = JsonDocument.Parse(UsageBatch.ToJson([count]));
        JsonElement sent = json.RootElement.GetProperty("events")[0];

        Assert.Equal("fa", sent.GetProperty("uiLang").GetString());
        Assert.Equal("first", sent.GetProperty("installAge").GetString());
        Assert.Equal("1", sent.GetProperty("launchNo").GetString());
        Assert.Equal(3, sent.GetProperty("sinceLaunch").GetInt32());
        Assert.DoesNotContain("firstDay", json.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ACountQueuedByAnOlderBuildStillParses_AndLeavesTheFieldsOut()
    {
        var old = new UsageEvent("book_opened", "own", "en", "own", false, "1.123.0", "android", "2026-11-10", 1);

        Assert.DoesNotContain("uiLang", UsageBatch.ToJson([old]));
        UsageEvent back = UsageBatch.ParseQueue(UsageBatch.QueueToJson([old with { UiLang = "de", SinceLaunch = 7 }]))[0];

        Assert.Equal(("de", 7, null), (back.UiLang, back.SinceLaunch, back.InstallAge));
    }

    [Fact]
    public void TheWorkersClosedListsMatchTheAppsBuckets()
    {
        string events = WorkerEventsSource.Read(StarterBuilder.RepoRoot());

        string[] ages = [UsageContext.AgeFirst, UsageContext.AgeSameDay, UsageContext.AgeFirstWeek, UsageContext.AgeFirstMonth, UsageContext.AgeMonths1To3, UsageContext.AgeMonths3To6, UsageContext.AgeMonths6To9, UsageContext.AgeMonths9To12, UsageContext.AgeYear1, UsageContext.AgeYear2, UsageContext.AgeYear3, UsageContext.AgeYear4, UsageContext.AgeYears5Plus];
        string[] launches = [UsageContext.LaunchFirst, UsageContext.LaunchSecond, UsageContext.LaunchFew, UsageContext.LaunchMany, UsageContext.LaunchLots, UsageContext.LaunchOver];
        string[] plans = [UsageContext.PlanNever, UsageContext.PlanTrialDays1To2, UsageContext.PlanTrialDays3To5, UsageContext.PlanTrialDays6To7, UsageContext.PlanPaid, UsageContext.PlanExpired];
        string Quoted(IEnumerable<string> values) => string.Join(", ", values.Select(value => $"\"{value}\""));

        // the new lists first, then the old values an older build still sends (the Worker accepts both)
        Assert.Contains($"INSTALL_AGES = [{Quoted(ages)}]", events);
        Assert.Contains($"LAUNCH_NUMBERS = [{Quoted(launches)}]", events);
        Assert.Contains($"LISTEN_NUMBERS = [\"{UsageContext.ListenNone}\", {Quoted(launches)}]", events);
        Assert.Contains($"PLAN_STATES = [{Quoted(plans)}]", events);
        Assert.Contains($"OLD_INSTALL_AGES = [\"{UsageContext.AgeLater}\"]", events);
        Assert.Contains("OLD_LAUNCH_NUMBERS = [\"2_5\", \"21_plus\"]", events);
        string languages = string.Join(", ", UiLanguage.Supported.Select(code => $"\"{code}\""));
        Assert.Contains($"READING_LANGUAGES = [{languages}]", events); // uiLang is checked against the same fifteen codes
        Assert.Equal(86_400, UsageContext.MaxSinceLaunch);
        Assert.Contains("MAX_SINCE_LAUNCH = 86_400", events);
    }

    [Fact]
    public void ReentryGuard_SkipsANestedEntryOnTheSameThreadAndAllowsTheNextAfterDispose()
    {
        var guard = new ReentryGuard();

        using (IDisposable? outer = guard.TryEnter())
        {
            Assert.NotNull(outer);
            Assert.Null(guard.TryEnter());
        }

        using IDisposable? again = guard.TryEnter();
        Assert.NotNull(again);
    }

    // Slice 756: which campaign an install came from. The store's text goes in, one closed value comes out.
    [Theory]
    [InlineData("utm_source=tiktok&utm_medium=link&utm_campaign=tiktok-parents-en-2701", "tiktok-parents-en-2701")]
    [InlineData("utm_campaign=fb-mums-en-2701-2&utm_source=fb", "fb-mums-en-2701-2")]
    [InlineData("utm_campaign=test-install-en-2701", "test-install-en-2701")]
    [InlineData("utm_source=tiktok&utm_campaign=tiktok%2Dparents%2Den%2D2701", "tiktok-parents-en-2701")]
    [InlineData("utm_source%3Dtiktok%26utm_campaign%3Dtiktok-parents-en-2701", "tiktok-parents-en-2701")]
    [InlineData("utm_campaign=TikTok-Parents-EN-2701", "tiktok-parents-en-2701")]
    [InlineData("utm_campaign=google-parents-en-2701&gclid=Cj0KCQ", "google-parents-en-2701")]
    [InlineData("gclid=Cj0KCQ", "google-ads")]
    [InlineData("gbraid=0AAAAA&gad_source=1", "google-ads")]
    [InlineData("gclid=", "other")]
    [InlineData("fbclid=IwAR0", "other")]
    [InlineData("utm_source=apps.facebook.com&utm_campaign=fb4a&utm_content=%7B%22data%22%3A1%7D", "other")]
    [InlineData("utm_source=google-play&utm_medium=organic", "organic")]
    [InlineData("utm_source=(not%20set)&utm_medium=(not%20set)", "other")]
    [InlineData("", "organic")]
    [InlineData("   ", "organic")]
    [InlineData(null, "organic")]
    [InlineData("rubbish", "other")]
    [InlineData("%%%=&&==%zz", "other")]
    [InlineData("utm_campaign=tiktok-parents-en-2701%0A", "tiktok-parents-en-2701")]
    [InlineData("utm_campaign=tiktok-parents-en-\u0662\u0667\u0660\u0661", "other")]
    [InlineData("utm_campaign=mum@example.com", "other")]
    public void InstallCampaign_TurnsPlaysTextIntoOneAllowedValue(string? referrer, string expected)
    {
        Assert.Equal(expected, InstallCampaign.Of(referrer));
        Assert.True(InstallCampaign.IsValue(expected));
    }

    [Fact]
    public void InstallCampaign_AnOverLongNameIsOther()
    {
        string longest = $"{new string('a', InstallCampaign.MaxNameLength - "-b-en-2701".Length)}-b-en-2701";

        Assert.Equal(longest, InstallCampaign.Of($"utm_campaign={longest}"));
        Assert.Equal("other", InstallCampaign.Of($"utm_campaign=a{longest}"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("none")]
    [InlineData("gclid=1")]
    [InlineData("tiktok-parents-en-2701\n")]
    public void InstallCampaign_AnythingElseIsNotAValue(string? value) => Assert.False(InstallCampaign.IsValue(value));

    [Fact]
    public void InstallCampaign_TheWorkerHoldsTheSameWordsAndNamePattern()
    {
        string root = StarterBuilder.RepoRoot();
        string links = File.ReadAllText(Path.Combine(root, "worker", "campaign-links.ts"));

        Assert.Contains($"INSTALL_CAMPAIGN_WORDS = [{string.Join(", ", InstallCampaign.Words.Select(word => $"\"{word}\""))}]", WorkerEventsSource.Read(root));
        Assert.Contains($"SLUG = /{InstallCampaign.NamePattern.Replace("[0-9]", "\\d").Replace("\\z", "$")}/;", links);
        Assert.Contains($"MAX_SLUG_LENGTH = {InstallCampaign.MaxNameLength};", links);
    }

    [Fact]
    public async Task InstallCampaignRun_ReadsOnceSendsOnceAndKeepsTheValueForLaterLaunches()
    {
        var store = new MemoryCampaignStore();
        var source = new FakeInstallSource("tiktok-parents-en-2701");
        var sent = new List<string>();
        bool Send(string campaign)
        {
            sent.Add(campaign);
            return true;
        }

        var first = new InstallCampaignRun(store, source);
        Assert.Null(first.Campaign);
        await first.RunAsync(true, Send);
        await first.RunAsync(true, Send);
        var second = new InstallCampaignRun(store, source);
        Assert.Equal("tiktok-parents-en-2701", second.Campaign); // stamped from the first count of the next launch on
        await second.RunAsync(true, Send);

        Assert.Equal("tiktok-parents-en-2701", first.Campaign);
        Assert.Equal(["tiktok-parents-en-2701"], sent);
        Assert.Equal(1, source.Reads);
    }

    [Fact]
    public async Task InstallCampaignRun_ACountNotTakenYetIsSentWhenTheConfigArrives()
    {
        var run = new InstallCampaignRun(new MemoryCampaignStore(), new FakeInstallSource("organic"));
        int asked = 0;

        await run.RunAsync(true, _ => ++asked > 1); // no remote config yet: the count is dropped
        await run.RunAsync(true, _ => ++asked > 1);
        await run.RunAsync(true, _ => ++asked > 1);

        Assert.Equal(2, asked);
    }

    [Fact]
    public async Task InstallCampaignRun_WithCountsOffNothingIsReadSavedOrSent()
    {
        var store = new MemoryCampaignStore();
        var source = new FakeInstallSource("organic");
        var run = new InstallCampaignRun(store, source);

        await run.RunAsync(false, _ => throw new InvalidOperationException("sent with counts off"));

        Assert.Equal((0, null, null, 0), (source.Reads, run.Campaign, store.Campaign, store.FailedReads));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InstallCampaignRun_AFailedReadIsTriedAtTheNextLaunchThreeTimesThenUnavailable(bool throws)
    {
        var store = new MemoryCampaignStore();
        var source = new FakeInstallSource(null) { Throws = throws };
        var sent = new List<string>();
        for (int launch = 1; launch <= InstallCampaignRun.MaxReads + 1; launch++)
        {
            var run = new InstallCampaignRun(store, source);
            await run.RunAsync(true, Send);
            await run.RunAsync(true, Send); // a second call in the same launch never reads again
            Assert.Equal(launch < InstallCampaignRun.MaxReads ? null : "unavailable", run.Campaign);
        }

        Assert.Equal(InstallCampaignRun.MaxReads, source.Reads);
        Assert.Equal(["unavailable"], sent);

        bool Send(string campaign)
        {
            sent.Add(campaign);
            return true;
        }
    }

    [Fact]
    public async Task InstallCampaignRun_AReadThatWorksAfterAFailureGivesTheRealValue()
    {
        var store = new MemoryCampaignStore();
        await new InstallCampaignRun(store, new FakeInstallSource(null)).RunAsync(true, _ => true);
        var next = new InstallCampaignRun(store, new FakeInstallSource("google-ads"));

        await next.RunAsync(true, _ => true);

        Assert.Equal("google-ads", next.Campaign);
    }

    [Fact]
    public async Task InstallCampaignRun_APlatformWithNoSourceSendsNothingAndHasNoValue()
    {
        var run = new InstallCampaignRun(new MemoryCampaignStore(), source: null);

        await run.RunAsync(true, _ => throw new InvalidOperationException("sent without a source"));

        Assert.Null(run.Campaign);
    }

    [Fact]
    public async Task InstallCampaignRun_AStoreThatThrowsNeverReachesTheCaller()
    {
        var run = new InstallCampaignRun(new MemoryCampaignStore { FailSaves = true }, new FakeInstallSource("organic"));

        await run.RunAsync(true, _ => true);

        Assert.Null(run.Campaign);
    }

    [Theory]
    [InlineData(true, true, 0.5, 0.7, true)] // counts are on, this launch was not picked: settled unsent
    [InlineData(true, true, 0.5, 0.2, false)] // picked, so only the queue can settle it
    [InlineData(false, true, 0.5, 0.7, false)] // no remote config yet, or the switch is off
    [InlineData(true, false, 0.5, 0.7, false)] // counts are off remotely: ask again later
    public void InstallCampaignRun_NotPickedSettlesOnlyALaunchTheSampleLeftOut(bool known, bool enabled, double rate, double roll, bool expected) =>
        Assert.Equal(expected, InstallCampaignRun.NotPicked(known, new TelemetryConfig(enabled, rate), roll));

    [Fact]
    public void InstallCampaign_GoesOutAsInstallCampaign_AndIsLeftOutWhenUnknown()
    {
        var count = new UsageEvent("app_opened", "none", "en", "none", false, "1.124.0", "android", "2026-11-12", 1, InstallCampaign: "organic");

        using JsonDocument json = JsonDocument.Parse(UsageBatch.ToJson([count]));

        Assert.Equal("organic", json.RootElement.GetProperty("events")[0].GetProperty("installCampaign").GetString());
        Assert.DoesNotContain("installCampaign", UsageBatch.ToJson([count with { InstallCampaign = null }]));
        Assert.Equal("organic", UsageBatch.ParseQueue(UsageBatch.QueueToJson([count]))[0].InstallCampaign);
    }

    private sealed class FakeInstallSource(string? value) : IInstallSource
    {
        public int Reads { get; private set; }

        public bool Throws { get; init; }

        public Task<string?> ReadAsync()
        {
            Reads++;
            return Throws ? Task.FromException<string?>(new TimeoutException()) : Task.FromResult(value);
        }
    }

    private sealed class MemoryCampaignStore : IInstallCampaignStore
    {
        public string? Campaign { get; private set; }

        public int FailedReads { get; private set; }

        public bool CampaignSent { get; private set; }

        public bool FailSaves { get; init; }

        public void SaveCampaign(string campaign) => Campaign = FailSaves ? throw new InvalidOperationException("preferences unavailable") : campaign;

        public void SaveFailedReads(int failed) => FailedReads = failed;

        public void SaveCampaignSent() => CampaignSent = true;
    }

    private sealed class ThrowingLaunchStore : ILaunchStore
    {
        public string? FirstDay => throw new InvalidOperationException("preferences unavailable");

        public int Launches => 0;

        public int Listens => 0;

        public void Save(string firstDay, int launches) => throw new InvalidOperationException("preferences unavailable");

        public void SaveListens(int listens) => throw new InvalidOperationException("preferences unavailable");
    }

    private sealed class MemoryLaunchStore : ILaunchStore
    {
        public string? FirstDay { get; set; }

        public int Launches { get; set; }

        public int Listens { get; set; }

        public bool FailListens { get; set; }

        public void Save(string firstDay, int launches) => (FirstDay, Launches) = (firstDay, launches);

        public void SaveListens(int listens) => Listens = FailListens ? throw new InvalidOperationException("preferences unavailable") : listens;
    }
}
