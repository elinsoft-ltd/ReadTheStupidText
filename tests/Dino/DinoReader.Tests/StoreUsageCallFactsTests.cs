using System.Text.Json;
using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;
using Sirous.Reading.Application.Usage;
using UsageBatch = DinoReader.Core.UsageBatch;
using UsageEvent = DinoReader.Core.UsageEvent;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader.Tests;

/// <summary>Slice 754 E1, E2, E6: whose fault a store failure was: the closed lists the Worker keeps by position, the facts a <c>store:*</c> row carries, and its once-per-kind rule.</summary>
public class StoreUsageCallFactsTests
{
    private static readonly StoreCallFacts Cover = new(StoreCallSource.OurServer, StoreCallSite.Cover, ElapsedMs: 15_000);
    private static readonly StoreCallFacts List = new(StoreCallSource.OurServer, StoreCallSite.BookList, 503, 4, 900);

    internal static string[] WorkerList(string name)
    {
        Match list = Regex.Match(WorkerEventsSource.Read(StarterBuilder.RepoRoot()), @"export const " + name + @" = \[(?<names>[^\]]*)\]");
        Assert.True(list.Success, name);
        return [.. Regex.Matches(list.Groups["names"].Value, "\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value)];
    }

    [Fact]
    public void The_Worker_keeps_the_same_words_in_the_same_places()
    {
        // The order is the stored number: a word moved here or there changes what old rows mean.
        Assert.Equal(StoreCallSource.All, WorkerList("STORE_CALL_SOURCES"));
        Assert.Equal(StoreCallSite.All, WorkerList("STORE_CALL_SITES"));
        Assert.Equal(StoreCallNetwork.All, WorkerList("STORE_CALL_NETWORKS"));
    }

    [Fact]
    public void The_stored_words_never_move()
    {
        Assert.Equal(["our_server", "google", "apple", "microsoft", "app"], StoreCallSource.All.Take(5));
        Assert.Equal(["other", "book_list", "cover", "inside_picture", "book_file", "book_update", "saved_list", "shop_page", "prices", "owned", "buy", "redeem", "manage", "plan_end", "acknowledge"], StoreCallSite.All.Take(15));
        Assert.Equal(["offline", "wifi", "cellular", "ethernet", "other"], StoreCallNetwork.All.Take(5));
    }

    [Theory]
    [InlineData(PurchaseProofs.AndroidStore, "google")]
    [InlineData(PurchaseProofs.IosStore, "apple")]
    [InlineData(PurchaseProofs.WindowsStore, "microsoft")]
    [InlineData("fake", "app")]
    public void Each_platforms_store_has_its_company(string platform, string source) => Assert.Equal(source, StoreCallSource.OfPlatform(platform));

    [Theory]
    [InlineData(false, true, false, false, "offline")]
    [InlineData(true, true, true, false, "wifi")]
    [InlineData(true, false, true, false, "cellular")]
    [InlineData(true, true, false, true, "ethernet")]
    [InlineData(true, false, false, false, "other")]
    public void The_network_is_its_kind_only(bool internet, bool wifi, bool cellular, bool ethernet, string kind) =>
        Assert.Equal(kind, StoreCallNetwork.Of(internet, wifi, cellular, ethernet));

    [Fact]
    public void Numbers_outside_what_the_Worker_keeps_are_brought_in_or_dropped()
    {
        Assert.Equal((null, 9, 1_000_000), Numbers(new StoreCallFacts("app", "other", 42, 12, 5_000_000).InRange()));
        Assert.Equal((599, 1, 0), Numbers(new StoreCallFacts("app", "other", 599, 0, -5).InRange()));
        Assert.Equal((null, null, null), Numbers(new StoreCallFacts("app", "other").InRange()));
        Assert.Equal(1_000_000, StoreCallFacts.Milliseconds(TimeSpan.FromHours(3)));
        Assert.Equal(1500, StoreCallFacts.Milliseconds(TimeSpan.FromSeconds(1.5)));

        static (int?, int?, int?) Numbers(StoreCallFacts facts) => (facts.HttpStatus, facts.Try, facts.ElapsedMs);
    }

    [Theory]
    [InlineData(FallbackReason.StoreTimeout, "our_server", "other")]
    [InlineData(FallbackReason.PurchaseNotValid, "our_server", "book_file")]
    [InlineData(FallbackReason.BillingError, "google", "prices")]
    [InlineData(FallbackReason.BuyAskFailed, "google", "buy")]
    [InlineData(FallbackReason.AcknowledgeFailed, "google", "acknowledge")]
    [InlineData(FallbackReason.StoreSettleTimeout, "google", "owned")]
    [InlineData(FallbackReason.StoreFailed, "app", "other")]
    public void A_place_with_no_facts_of_its_own_still_says_who_that_reason_is_about(string reason, string source, string site)
    {
        StoreCallFacts facts = StoreCallFacts.OfReason(reason, PurchaseProofs.AndroidStore);

        Assert.Equal((source, site), (facts.Source, facts.Site));
    }

    [Fact]
    public void A_cover_that_failed_never_hides_the_list_that_failed_after_it()
    {
        var tally = new StoreFallbackTally();

        Assert.Equal(1, tally.Note(FallbackReason.StoreTimeout, "", "", Cover, null).Count);
        Assert.Equal(1, tally.Note(FallbackReason.StoreTimeout, "", "", List, null).Count);
        Assert.Equal(2, tally.Note(FallbackReason.StoreTimeout, "", "", Cover, null).Count);

        StoreFallbackRow repeat = Assert.Single(tally.TakeRepeats()); // the list failed once and is already told
        Assert.Equal((2, "cover"), (repeat.Count, repeat.Facts.Site));
        Assert.Empty(tally.TakeRepeats());
    }

    [Fact]
    public void The_session_total_row_carries_the_latest_code_and_facts_and_never_an_older_code()
    {
        var tally = new StoreFallbackTally();
        var prices = new StoreCallFacts(StoreCallSource.Google, StoreCallSite.Prices, Try: 1);
        tally.Note(FallbackReason.BillingError, "", "", prices, null); // first: a time-out, no code
        tally.Note(FallbackReason.BillingError, "", "", prices with { Try = 2 }, 3);
        StoreFallbackRow total = Assert.Single(tally.TakeRepeats());
        Assert.Equal((2, 3, 2), (total.Count, total.StoreCode, total.Facts.Try));

        tally.Note(FallbackReason.BillingError, "", "", prices with { Try = 3 }, null); // the latest has none: the old code must not ride on its row
        Assert.Null(Assert.Single(tally.TakeRepeats()).StoreCode);
        Assert.Null(tally.Note(FallbackReason.PricesMissing, "9", "", prices, 7).StoreCode); // only the reasons that carry a code
    }

    [Fact]
    public void Two_price_groups_are_two_kinds()
    {
        var tally = new StoreFallbackTally();
        Assert.Equal(1, tally.Note(FallbackReason.PricesMissing, "1", "", Cover, null).Count);
        Assert.Equal(("2", 1), (tally.Note(FallbackReason.PricesMissing, "2", "", Cover, null).Part, 1));
        Assert.Empty(tally.TakeRepeats());
    }

    [Fact]
    public void A_sink_that_keeps_no_facts_gets_the_same_fallback_as_before()
    {
        var facts = new Sink();
        ((IFallbackSink)facts).ReportStore(FallbackArea.Store, FallbackReason.BillingError, List, 3);
        Assert.Equal((FallbackReason.BillingError, List, (int?)3, (string?)null), Assert.Single(facts.Rows));

        var plain = new PlainSink();
        ((IFallbackSink)plain).ReportStore(FallbackArea.Store, FallbackReason.BillingError, List, 3);
        Assert.Equal((FallbackArea.Store, FallbackReason.BillingError), Assert.Single(plain.Rows));
    }

    [Fact]
    public void A_row_carries_its_facts_in_the_fields_the_Worker_reads_and_every_other_row_carries_none()
    {
        UsageEvent row = UsageEvent.ForNoBook(UsageEventName.Fallback, "none", "store:store_http_5xx", 1, "2.0.0", AppPlatform.Android, DateTimeOffset.UnixEpoch);

        string json = UsageBatch.ToJson([row.WithCall(List with { Network = StoreCallNetwork.Wifi })]);
        JsonElement sent = JsonDocument.Parse(json).RootElement.GetProperty("events")[0];
        Assert.Equal(("our_server", "book_list", 503, "wifi", 4, 900), (Text("failSource"), Text("failSite"), Number("httpStatus"), Text("network"), Number("tryNo"), Number("elapsedMs")));

        string plain = UsageBatch.ToJson([row]);
        foreach (string field in (string[])["failSource", "failSite", "httpStatus", "network", "tryNo", "elapsedMs", "ownedUnread"])
        {
            Assert.DoesNotContain(field, plain); // an old Worker, and a row of another kind, see exactly what they saw before
        }

        string? Text(string name) => sent.GetProperty(name).GetString();
        int Number(string name) => sent.GetProperty(name).GetInt32();
    }

    [Fact]
    public void The_Worker_reads_every_field_name_the_app_writes()
    {
        string worker = WorkerEventsSource.Read(StarterBuilder.RepoRoot());
        foreach (string field in (string[])["failSource", "failSite", "httpStatus", "network", "tryNo", "elapsedMs", "ownedUnread"])
        {
            Assert.Contains(field, worker);
        }
    }

    [Fact]
    public void The_test_build_line_names_the_event_and_only_the_fields_it_has()
    {
        UsageEvent row = UsageEvent.ForNoBook(UsageEventName.Fallback, "none", "store:store_timeout", 1, "2.0.0", AppPlatform.Ios, DateTimeOffset.UnixEpoch) with { Count = 1 };

        Assert.Equal("analytics-event fallback detail=store:store_timeout count=1 source=our_server site=cover ms=15000", row.WithCall(Cover).MarkerLine());
        Assert.Equal("analytics-event store_offer detail=buy", (row with { Name = UsageEventName.StoreOffer, Detail = "buy", Count = null }).MarkerLine());
    }

    [Theory]
    [InlineData(false, null, 900_010)] // no answer in time
    [InlineData(true, "StoreKit.StoreKitError:3", 3)]
    [InlineData(true, null, StoreCodes.None)] // an answer that names no error is not a time-out
    public void An_iPhone_price_request_with_no_answer_has_its_own_code(bool answered, string? error, int code)
    {
        Assert.Equal(code, StoreCodes.OfStoreKitPrices(answered, error));
        Assert.InRange(StoreCodes.PriceTimedOut, 0, StoreCodes.Max);
    }

    private sealed class Sink : IStoreFallbackSink
    {
        public List<(string Reason, StoreCallFacts Facts, int? Code, string? Part)> Rows { get; } = [];

        public void Report(string area, string reason, string? language = null) => Assert.Fail("the facts were dropped");

        public void ReportStore(string area, string reason, StoreCallFacts facts, int? storeCode, string? part) => Rows.Add((reason, facts, storeCode, part));
    }

    private sealed class PlainSink : IFallbackSink
    {
        public List<(string Area, string Reason)> Rows { get; } = [];

        public void Report(string area, string reason, string? language = null) => Rows.Add((area, reason));
    }
}
