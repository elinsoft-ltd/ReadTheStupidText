using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 754 E3: <c>store_list</c> and <c>store_offer</c> once per shop visit, <c>payments_blocked</c> once per run, <c>purchase_finishing</c> at its two ends, and the counts held until the first settings arrive.</summary>
public class StoreUsageVisitTests
{
    private const string Pigs = "uk.sirous.dinoreader.book.pigs";
    private readonly List<(string Name, string Detail)> _sent = [];
    private TimeSpan _now;
    private string _kept = string.Empty;

    private ShopVisitCounts Visit() => new((name, detail) => _sent.Add((name, detail)), () => _now);

    private FinishingCounts Finishing() => new(() => _kept, saved => _kept = saved, detail => _sent.Add((UsageEventName.PurchaseFinishing, detail)));

    private static HashSet<string> Set(params string[] products) => [.. products];

    private static ListedPurchases Lists(params string[] products) => new(Set(products), Set());

    [Fact]
    public void The_Worker_lists_exactly_the_words_the_shop_counts_send()
    {
        Assert.Equal(ShopUsage.ListSources, StoreUsageCallFactsTests.WorkerList("STORE_LIST_SOURCES"));
        Assert.Equal(ShopUsage.OfferStates, StoreUsageCallFactsTests.WorkerList("STORE_OFFER_STATES"));
        Assert.Equal(ShopUsage.FinishingStates, StoreUsageCallFactsTests.WorkerList("PURCHASE_FINISHING_STATES"));
        Assert.Equal(ShopUsage.FinishingKinds, StoreUsageCallFactsTests.WorkerList("PURCHASE_FINISHING_KINDS"));
        string worker = WorkerEventsSource.Read(BookBuilder.StarterBuilder.RepoRoot());
        Assert.All((string[])[UsageEventName.StoreList, UsageEventName.StoreOffer, UsageEventName.PaymentsBlocked, UsageEventName.PurchaseFinishing], name => Assert.Contains($"{name}:", worker));
    }

    [Fact]
    public void A_visit_that_sees_books_and_a_Buy_button_sends_each_count_once_through_redraws_and_the_background()
    {
        ShopVisitCounts visit = Visit();
        visit.Begin();
        _now = TimeSpan.FromSeconds(4);
        visit.ListShown(ShopUsage.ListSaved);
        visit.Offer(ShopUsage.OfferLoading);
        visit.Offer(ShopUsage.OfferBuy);
        Assert.Equal([("store_list", ShopUsage.ListDetail("saved", TimeSpan.FromSeconds(4))), ("store_offer", "buy")], _sent); // Buy is told at once

        visit.ListShown(ShopUsage.ListLive); // the live list took the saved one's place
        visit.Offer(ShopUsage.OfferBuy);
        visit.Background();
        visit.Begin(); // a page went away over the shop, or the app came back
        visit.Offer(ShopUsage.OfferUnpriced);
        visit.End();
        visit.End();
        Assert.Equal(2, _sent.Count);
    }

    [Fact]
    public void A_visit_that_ends_before_any_answer_is_counted_as_having_seen_nothing()
    {
        ShopVisitCounts visit = Visit();
        visit.Begin();
        visit.Offer(ShopUsage.OfferNotSold); // an empty page before the list came offers nothing, not "nothing for sale"
        _now = TimeSpan.FromSeconds(2);
        visit.End();

        Assert.Equal([("store_list", ShopUsage.ListDetail("none", TimeSpan.FromSeconds(2))), ("store_offer", "loading")], _sent);
    }

    [Fact]
    public void An_app_sent_away_with_the_shop_open_is_counted_then_and_not_again()
    {
        ShopVisitCounts visit = Visit();
        visit.Begin();
        visit.ListShown(ShopUsage.ListLive);
        visit.Offer(ShopUsage.OfferUnpriced);
        visit.Background();
        visit.Offer(ShopUsage.OfferBuy); // came back and the prices arrived: this visit is told already
        visit.End();
        Assert.Equal(["store_list", "store_offer"], _sent.Select(s => s.Name));
        Assert.Equal("unpriced", _sent[1].Detail);
    }

    [Fact]
    public void The_best_state_of_the_visit_is_sent_when_it_ends_and_the_next_visit_starts_over()
    {
        ShopVisitCounts visit = Visit();
        visit.Begin();
        visit.ListShown(ShopUsage.ListLive);
        visit.Offer(ShopUsage.OfferBlocked);
        visit.Offer(ShopUsage.OfferLoading); // Try again
        Assert.Single(_sent);
        visit.End();
        visit.Begin();
        visit.ListShown(ShopUsage.ListLive);
        visit.Offer(ShopUsage.OfferBuy);
        visit.End();
        Assert.Equal(["blocked", "buy"], _sent.Where(s => s.Name == "store_offer").Select(s => s.Detail));
        Assert.Equal(2, _sent.Count(s => s.Name == "store_list"));
    }

    [Fact]
    public void Nothing_is_counted_while_the_shop_is_not_open()
    {
        ShopVisitCounts visit = Visit();
        visit.ListShown(ShopUsage.ListLive);
        visit.Offer(ShopUsage.OfferBuy);
        visit.Background();
        visit.End();
        Assert.Empty(_sent);
    }

    [Theory]
    [InlineData(ShopUsage.OfferBuy, StoreAnswer.Answered, StoreAction.NotForSaleNow, StoreAction.Buy, StoreAction.Get)]
    [InlineData(ShopUsage.OfferLoading, StoreAnswer.PricesLoading, StoreAction.PricesLoading, StoreAction.Get)]
    [InlineData(ShopUsage.OfferUnpriced, StoreAnswer.NotReached, StoreAction.ConnectToBuy, StoreAction.Get)]
    [InlineData(ShopUsage.OfferUnpriced, StoreAnswer.Answered, StoreAction.NotForSaleNow)]
    [InlineData(ShopUsage.OfferBlocked, StoreAnswer.PaymentsBlocked, StoreAction.NotForSaleNow, StoreAction.Get)]
    [InlineData(ShopUsage.OfferBlocked, StoreAnswer.Restricted, StoreAction.NotForSaleNow)]
    [InlineData(ShopUsage.OfferNotSold, StoreAnswer.PaymentsBlocked, StoreAction.Get, StoreAction.OnShelf)] // a member, or every book owned
    [InlineData(ShopUsage.OfferNotSold, StoreAnswer.Answered)]
    public void What_the_cards_show_is_what_the_visit_offered(string offer, StoreAnswer answer, params StoreAction[] cards) => Assert.Equal(offer, ShopUsage.OfferOf(cards, answer));

    [Fact]
    public void Payments_blocked_is_told_once_per_run_with_the_platform()
    {
        var told = new List<string>();
        var once = new PaymentsBlockedOnce(told.Add);
        Parallel.For(0, 20, _ => once.Shown(AppPlatform.Android));
        Assert.Equal(["android"], told);
    }

    [Theory]
    [InlineData(true, "shown:book", "listed:book")]
    [InlineData(false, "shown:book", "ruled_out:book")]
    public void A_late_purchase_is_told_when_shown_and_at_its_end(bool listed, params string[] expected)
    {
        FinishingCounts counts = Finishing();
        counts.Bought(Pigs);
        counts.Read(Set(Pigs), Set(Pigs), Lists()); // the read behind the page: silent
        Assert.Empty(_sent);
        counts.Shown(Pigs);
        counts.Shown(Pigs);
        counts.Read(Set(Pigs), Set(Pigs), Lists());
        counts.Read(Set(Pigs), Set(), listed ? Lists(Pigs) : Lists());
        counts.Read(Set(), Set(), Lists(Pigs));
        Assert.Equal(expected, _sent.Select(s => s.Detail));
        Assert.Equal(string.Empty, _kept);
    }

    [Fact]
    public void A_purchase_listed_while_its_page_waits_was_never_shown_as_being_finished()
    {
        FinishingCounts counts = Finishing();
        counts.Bought(Pigs);
        counts.Read(Set(Pigs), Set(), Lists(Pigs));
        Assert.Empty(_sent);
    }

    [Fact]
    public void A_restart_neither_counts_it_again_nor_loses_its_end_and_a_plan_says_plan()
    {
        FinishingCounts first = Finishing();
        first.Bought(SubscriptionProducts.Monthly);
        first.Shown(SubscriptionProducts.Monthly);

        FinishingCounts next = Finishing(); // the app was started again
        next.Read(Set(SubscriptionProducts.Monthly), Set(SubscriptionProducts.Monthly), Lists());
        next.Read(Set(SubscriptionProducts.Monthly), Set(), Lists(SubscriptionProducts.Yearly)); // Play names one subscription for both plans
        Assert.Equal(["shown:plan", "listed:plan"], _sent.Select(s => s.Detail));
    }

    [Fact]
    public void A_purchase_left_by_an_app_that_was_killed_behind_the_page_is_shown_first_by_the_next_run()
    {
        Finishing().Bought(Pigs);
        FinishingCounts next = Finishing();
        next.Read(Set(Pigs), Set(), Lists(Pigs));
        Assert.Equal(["shown:book", "listed:book"], _sent.Select(s => s.Detail));
    }

    [Fact]
    public void A_note_that_cannot_be_read_or_saved_breaks_nothing()
    {
        var counts = new FinishingCounts(() => throw new InvalidOperationException(), _ => throw new InvalidOperationException(), detail => _sent.Add(("", detail)));
        counts.Bought(Pigs);
        counts.Shown(Pigs);
        counts.Shown(Pigs);
        Assert.Single(_sent);
    }

    private static UsageEvent Count(string name, string detail, string? id = null) =>
        UsageEvent.ForNoBook(name, "none", detail, 1, "2.0.0", AppPlatform.Android, DateTimeOffset.UnixEpoch) with { Id = id };

    [Fact]
    public void Shop_and_purchase_counts_wait_for_the_first_settings_in_order_and_then_no_longer()
    {
        bool known = false;
        var held = new HeldCounts(() => known);
        Assert.True(Hold(UsageEventName.StoreList, "saved:0-1s"));
        Assert.True(Hold(UsageEventName.Purchase, "book.shown"));
        Assert.True(Hold(UsageEventName.Purchase, "book.started"));
        Assert.True(Hold(UsageEventName.Fallback, "store:store_timeout"));
        Assert.False(Hold(UsageEventName.Fallback, "pack:network")); // as before: only the shop's
        Assert.False(Hold(UsageEventName.AppOpened, ""));
        Assert.False(Hold(UsageEventName.Purchase, "code.bought")); // the phone notes a redeemed code as counted once it is really queued

        known = true;
        Assert.False(Hold(UsageEventName.Purchase, "book.bought"));
        Assert.Equal(["saved:0-1s", "book.shown", "book.started", "store:store_timeout"], held.Take().Select(e => e.Detail));
        Assert.Empty(held.Take());

        bool Hold(string name, string detail) => held.TryHold(name, detail, () => Count(name, detail));
    }

    [Fact]
    public void A_held_purchase_takes_the_test_checks_answer_and_the_first_counts_are_the_ones_kept()
    {
        var held = new HeldCounts(() => false);
        held.TryHold(UsageEventName.Purchase, "book.bought", () => Count(UsageEventName.Purchase, "book.bought", "a"));
        Assert.True(held.TryReplace("a", e => e with { Test = true }));
        Assert.False(held.TryReplace("b", e => e));
        for (int i = 1; i < HeldCounts.Max; i++)
        {
            Assert.True(held.TryHold(UsageEventName.StoreOffer, "buy", () => Count(UsageEventName.StoreOffer, "buy")));
        }

        Assert.False(held.TryHold(UsageEventName.StoreOffer, "buy", () => Count(UsageEventName.StoreOffer, "buy")));
        Assert.True(held.Take()[0].Test);

        held.TryHold(UsageEventName.StoreOffer, "buy", () => Count(UsageEventName.StoreOffer, "buy"));
        held.Clear(); // the grown-up turned counting off
        Assert.Empty(held.Take());
    }
}
