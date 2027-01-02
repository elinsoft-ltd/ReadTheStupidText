using DinoReader.BookBuilder;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

/// <summary>Slice 827: the "Rate Dino" row at the end of Settings opens the card's own store place and stops the card for good.</summary>
public class SettingsRateRowTests
{
    private static string App => Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine([App, .. parts]));

    [Fact]
    public void On_Android_the_store_opens_in_Google_Play_itself_before_any_other_choice() // Slice 829 C1
    {
        string source = Read("Platforms", "Android", "StoreUpdater.android.cs");

        Assert.Contains("PlayStorePackage = \"com.android.vending\"", source);
        int play = source.IndexOf("(MarketUri, PlayStorePackage), (MarketUri, null), (WebUri, null)", StringComparison.Ordinal);
        Assert.True(play > 0, "Play itself first, then today's market address, then the web page");
        Assert.Contains("intent.SetPackage(package);", source);
    }

    [Fact]
    public void The_rate_row_is_the_last_thing_Rebuild_adds_after_the_alerts_card()
    {
        string page = Read("SettingsPage.cs");
        int alerts = page.IndexOf("NewBooksPushCard.Build(", StringComparison.Ordinal);
        int rate = page.IndexOf("SettingsRows.RowsCard([RateDinoRow()])", StringComparison.Ordinal);
        int end = page.IndexOf("private int _columns", StringComparison.Ordinal);

        Assert.True(alerts > 0 && rate > alerts && rate < end, "the rate row must come after the alerts card and before the end of Rebuild");
    }

    [Fact]
    public void The_row_has_no_platform_switch_so_it_shows_on_Android_iOS_and_Windows()
    {
        string page = Read("SettingsPage.cs");
        int start = page.IndexOf("private Grid RateDinoRow()", StringComparison.Ordinal);
        string row = page[start..page.IndexOf("private Grid BackupRow()", StringComparison.Ordinal)];

        Assert.DoesNotContain("#if", row);
        Assert.Contains("RateReminderHost.OpenFromSettingsAsync", row);
        Assert.Contains("RateReminderHost.SettingsRowLine()", row);
        Assert.Contains("AppResources.RateReminder_Rate", row);
    }

    [Fact]
    public void A_tap_stops_the_card_first_then_opens_the_cards_own_opener_inside_the_visit_guard()
    {
        string host = Read("RateReminder", "RateReminderHost.cs");
        string method = SettingsMethod(host);

        int stop = method.IndexOf("Schedule.OnRate();", StringComparison.Ordinal);
        int guard = method.IndexOf("VisitGuard.WhileAsync", StringComparison.Ordinal);
        int open = method.IndexOf("RateOpener.OpenAsync", StringComparison.Ordinal);
        Assert.True(stop >= 0 && guard > stop && open > guard);
    }

    private static string SettingsMethod(string host)
    {
        int start = host.IndexOf("public static async Task OpenFromSettingsAsync(", StringComparison.Ordinal);
        return host[start..host.IndexOf("Debug hook: make the next unlock", start, StringComparison.Ordinal)];
    }

    [Fact]
    public void A_tap_on_the_row_is_counted_as_rate_dino_before_anything_else()
    {
        string method = SettingsMethod(Read("RateReminder", "RateReminderHost.cs"));

        Assert.Equal("rate_dino", UiControls.RateDino);
        Assert.Contains(UiControls.RateDino, UiControls.All);
        Assert.True(method.IndexOf("UiUsage.Tap(UiControls.RateDino)", StringComparison.Ordinal) is >= 0 and var tap && tap < method.IndexOf("Schedule.OnRate();", StringComparison.Ordinal));
    }

    [Fact]
    public void The_store_wait_from_Settings_shows_the_shared_overlay_with_Cancel_wired_to_the_token()
    {
        string method = SettingsMethod(Read("RateReminder", "RateReminderHost.cs"));
        string page = Read("SettingsPage.cs");

        Assert.Contains("wait.RunAsync(", method);
        Assert.Contains("canCancel: true", method);
        Assert.Contains("token => RateStoreWait.RunAsync(RateOpener.OpenAsync", method);
        Assert.DoesNotContain("CancellationToken.None", method);
        Assert.Contains("RateReminderHost.OpenFromSettingsAsync(_wait)", page);
    }

    [Fact]
    public void The_stop_mark_is_set_at_the_tap_even_when_the_store_fails_to_open()
    {
        var store = new Dictionary<string, string>();
        var schedule = new RateReminderSchedule(new MemoryStore(store));
        for (int i = 0; i < RateReminderSchedule.OpensNeeded; i++)
        {
            schedule.CountOpen(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        }

        schedule.OnRate();

        Assert.Equal("1", store[RateReminderSchedule.StoppedKey]);
        Assert.False(schedule.ShouldShow(new DateTimeOffset(2027, 3, 1, 9, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void The_cards_timing_is_unchanged()
    {
        Assert.Equal(14, RateReminderSchedule.WaitDays);
        Assert.Equal(10, RateReminderSchedule.OpensNeeded);
    }

    [Fact]
    public void The_line_under_the_title_is_in_every_language_and_keeps_its_store_placeholder()
    {
        string[] languages = ["", ".ar", ".da", ".de", ".es", ".fa", ".fi", ".fr", ".hi", ".it", ".ja", ".ko", ".nb", ".nl", ".pl", ".pt", ".ro", ".ru", ".sv", ".tr", ".uk", ".zh"];

        Assert.All(languages, language => Assert.Matches(
            "RateReminder_SettingsLine\" xml:space=\"preserve\"><value>[^<]*\\{0\\}[^<]*</value>",
            Read("Resources", "Strings", "Features", $"RateReminder{language}.resx")));
    }

    private sealed class MemoryStore(Dictionary<string, string> values) : IRateReminderStore
    {
        public string? Get(string key) => values.GetValueOrDefault(key);

        public void Set(string key, string value) => values[key] = value;
    }
}
