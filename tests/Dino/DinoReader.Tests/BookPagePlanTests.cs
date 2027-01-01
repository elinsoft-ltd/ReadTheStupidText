using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648c (C3): the book page's buttons for every combination of free or paid, member or not, on the shelf or not and price loaded or not; the pill; the two rows' rules.
public class BookPagePlanTests
{
    private const string Price = "£0.99";
    private const string Monthly = "£1.99";

    private static StoreCardPlan Card(bool free, bool onShelf, string? price, StoreAnswer answer = StoreAnswer.Answered)
    {
        StoreItem item = Book("b", free: free);
        return BookAccess.Plan(true, item, onShelf, new HashSet<string>(), new HashSet<string>(), price, answer);
    }

    private static BookPageInput Input(StoreCardPlan card, bool free, bool member = false, bool bought = false, BookPagePrices prices = BookPagePrices.Loaded, string? monthly = Monthly) =>
        new(card, free, member, bought, false, false, false, monthly, prices);

    private static StoreItem Book(string id, bool free = false, string? author = null, int? ageMin = null, int? ageMax = null, params StoreTheme[] themes) =>
        new(id, id, "en", 1, 1, 10, 5, null, "/dl", AgeMin: ageMin, AgeMax: ageMax, Author: author, Sale: free ? BookSale.Free : BookSale.Paid, Themes: themes);

    [Fact]
    public void PaidNotSubscribed_ShowsBuyWithPrice_AndDinoPlusWithMonthlyPrice()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, Price), free: false));

        Assert.Equal(BookMain.Buy, plan.Main);
        Assert.Equal(Price, plan.BuyPrice);
        Assert.True(plan.DinoPlusButton);
        Assert.Equal(Monthly, plan.PlusMonthlyPrice);
        Assert.False(plan.IncludedLine);
    }

    [Theory]
    [InlineData(BookPagePrices.Loading)]
    [InlineData(BookPagePrices.Failed)]
    public void MonthlyPriceNotLoaded_DinoPlusButtonHasNoPrice(BookPagePrices prices)
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, Price), free: false, prices: prices));

        Assert.True(plan.DinoPlusButton);
        Assert.Null(plan.PlusMonthlyPrice);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void LoadedButBlankMonthlyPrice_DinoPlusButtonHasNoPrice(string? monthly)
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, Price), free: false, monthly: monthly));

        Assert.Null(plan.PlusMonthlyPrice);
    }

    [Fact]
    public void PaidMember_GetsGetForFreeWithTheIncludedLine_AndNoBuyOrPlusButton()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null), free: false, member: true) with { Card = new StoreCardPlan(BookState.Owned, StoreAction.Get, null) });

        Assert.Equal(BookMain.GetForFree, plan.Main);
        Assert.True(plan.IncludedLine);
        Assert.False(plan.DinoPlusButton);
        Assert.Null(plan.BuyPrice);
    }

    // Slice 648c review #2: the tap follows the plan that drew the button, not a row state that can lag behind it.
    [Fact]
    public void Tap_SubscriptionStartedElsewhere_PaidBookDrawnGetForFree_TapsGet_NotBuy()
    {
        // the row still says Buy (it replans later), but the live snapshot says the account is a member: the page draws "Get for free"
        BookPagePlan plan = BookPagePlan.Choose(Input(new StoreCardPlan(BookState.Owned, StoreAction.Get, null), free: false, member: true));

        Assert.Equal(BookMain.GetForFree, plan.Main);
        Assert.Equal(BookTap.Get, plan.Tap);
    }

    [Fact]
    public void Tap_SubscriptionEndedElsewhere_PaidBookDrawnBuy_TapsBuy_NotGet()
    {
        // the row still says Get (a member's), but the live snapshot says no access now: the page draws "Buy"
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, Price), free: false));

        Assert.Equal(BookMain.Buy, plan.Main);
        Assert.Equal(BookTap.Buy, plan.Tap);
    }

    [Theory]
    [InlineData(BookMain.Get, BookTap.Get)]
    [InlineData(BookMain.GetForFree, BookTap.Get)]
    [InlineData(BookMain.TryAgain, BookTap.Get)]
    [InlineData(BookMain.Buy, BookTap.Buy)]
    [InlineData(BookMain.None, BookTap.Nothing)]
    [InlineData(BookMain.Downloading, BookTap.Nothing)]
    [InlineData(BookMain.OnShelf, BookTap.Nothing)]
    [InlineData(BookMain.Waiting, BookTap.Nothing)]
    [InlineData(BookMain.ConnectToBuy, BookTap.Nothing)]
    [InlineData(BookMain.PlusOnly, BookTap.Nothing)]
    [InlineData(BookMain.PricesLoading, BookTap.Nothing)]
    [InlineData(BookMain.PricesFailed, BookTap.Nothing)]
    public void Tap_EveryMainButton_HasOneAction(BookMain main, BookTap expected)
    {
        Assert.Equal(expected, new BookPagePlan(main, null, false, false, null).Tap);
    }

    // Slice 648c with Slice 647: the page-wide price notice and the monthly price decide the Plus price state.
    [Theory]
    [InlineData(PriceNotice.None, Monthly, BookPagePrices.Loaded)]
    [InlineData(PriceNotice.Loading, Monthly, BookPagePrices.Loaded)] // a kept price is never hidden
    [InlineData(PriceNotice.Failed, Monthly, BookPagePrices.Loaded)]
    [InlineData(PriceNotice.Loading, null, BookPagePrices.Loading)]
    [InlineData(PriceNotice.Failed, null, BookPagePrices.Failed)]
    [InlineData(PriceNotice.None, null, BookPagePrices.Failed)] // never a price, never an endless spinner
    [InlineData(PriceNotice.None, " ", BookPagePrices.Failed)]
    [InlineData(PriceNotice.Loading, "", BookPagePrices.Loading)]
    public void PriceState_FromNoticeAndMonthlyPrice(PriceNotice notice, string? monthly, BookPagePrices expected)
    {
        Assert.Equal(expected, BookPagePriceState.Of(notice, monthly));
    }

    [Fact]
    public void PricesLoading_ShowsNoButton_NoBuyPrice_AndPlusWithoutPrice()
    {
        StoreCardPlan card = Card(false, false, null, StoreAnswer.PricesLoading);
        BookPagePlan plan = BookPagePlan.Choose(Input(card, free: false, prices: BookPagePrices.Loading, monthly: null) with { Notice = PriceNotice.Loading });

        Assert.Equal(StoreAction.PricesLoading, card.Action);
        Assert.Equal(BookMain.PricesLoading, plan.Main);
        Assert.Null(plan.BuyPrice);
        Assert.Equal(BookTap.Nothing, plan.Tap);
        Assert.True(plan.DinoPlusButton);
        Assert.Null(plan.PlusMonthlyPrice);
    }

    [Fact]
    public void NoPriceAnywhere_ShowsThePageMessage_NotTheSingleRedNote()
    {
        StoreCardPlan card = Card(false, false, null, StoreAnswer.PriceQueryFailed);
        BookPagePlan plan = BookPagePlan.Choose(Input(card, free: false, prices: BookPagePrices.Failed, monthly: null) with { Notice = PriceNotice.Failed });

        Assert.Equal(BookMain.PricesFailed, plan.Main);
        Assert.Equal(BookTap.Nothing, plan.Tap);
        Assert.Null(plan.PlusMonthlyPrice);
    }

    [Fact]
    public void OneBookWithNoProductAmongPricedOnes_IsPlusOnly()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null), free: false) with { Notice = PriceNotice.None });

        Assert.Equal(BookMain.PlusOnly, plan.Main);
        Assert.Equal(BookPageUsage.OfferPlusOnly, plan.OfferState);
    }

    [Fact]
    public void OfflineStore_KeepsTheCalmConnectNote_EvenWithAFailedNotice()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null, StoreAnswer.NotReached), free: false, prices: BookPagePrices.Failed, monthly: null) with { Notice = PriceNotice.Failed });

        Assert.Equal(BookMain.ConnectToBuy, plan.Main);
    }

    [Fact]
    public void FreeBookAndShelfBook_IgnoreThePriceNotice()
    {
        foreach (PriceNotice notice in Enum.GetValues<PriceNotice>())
        {
            Assert.Equal(BookMain.Get, BookPagePlan.Choose(Input(Card(true, false, null), free: true) with { Notice = notice }).Main);
            Assert.Equal(BookMain.OnShelf, BookPagePlan.Choose(Input(new StoreCardPlan(BookState.Owned, StoreAction.OnShelf, null), free: false) with { Notice = notice }).Main);
        }
    }

    [Fact]
    public void PaidMemberWhoBoughtTheBook_GetsPlainGet()
    {
        BookPageInput input = Input(new StoreCardPlan(BookState.Owned, StoreAction.Get, null), free: false, member: true, bought: true);

        BookPagePlan plan = BookPagePlan.Choose(input);

        Assert.Equal(BookMain.Get, plan.Main);
        Assert.False(plan.IncludedLine);
    }

    [Fact]
    public void FreeBook_GetsGet_WhoeverReads_AndNoPlusButton()
    {
        foreach (bool member in new[] { false, true })
        {
            BookPagePlan plan = BookPagePlan.Choose(Input(Card(true, false, null), free: true, member: member));

            Assert.Equal(BookMain.Get, plan.Main);
            Assert.False(plan.IncludedLine || plan.DinoPlusButton);
        }
    }

    [Fact]
    public void EveryCombination_OnShelfWinsOverBuyButtons()
    {
        foreach (bool free in new[] { false, true })
        {
            foreach (bool member in new[] { false, true })
            {
                foreach (BookPagePrices prices in Enum.GetValues<BookPagePrices>())
                {
                    BookPagePlan plan = BookPagePlan.Choose(Input(new StoreCardPlan(free ? BookState.Free : BookState.Owned, StoreAction.OnShelf, null), free, member, prices: prices));

                    Assert.Equal(BookMain.OnShelf, plan.Main);
                    Assert.False(plan.DinoPlusButton || plan.IncludedLine);
                    Assert.Null(plan.BuyPrice);
                }
            }
        }
    }

    [Fact]
    public void EveryCombination_DinoPlusOnlyForPaidNotSubscribedAndPurchasable()
    {
        foreach (bool free in new[] { false, true })
        {
            foreach (bool member in new[] { false, true })
            {
                foreach (StoreAction action in Enum.GetValues<StoreAction>())
                {
                    foreach (BookPagePrices prices in Enum.GetValues<BookPagePrices>())
                    {
                        BookPagePlan plan = BookPagePlan.Choose(Input(new StoreCardPlan(BookState.Buyable, action, action == StoreAction.Buy ? Price : null), free, member, prices: prices));

                        bool purchasable = action is StoreAction.Buy or StoreAction.ConnectToBuy or StoreAction.NotForSaleNow or StoreAction.PricesLoading;
                        Assert.Equal(!free && !member && purchasable, plan.DinoPlusButton);
                        Assert.Equal(plan.DinoPlusButton && prices == BookPagePrices.Loaded, plan.PlusMonthlyPrice is not null);
                    }
                }
            }
        }
    }

    [Fact]
    public void PaidNoPrice_StoreNotReached_ShowsConnectToBuy_AndStillOffersDinoPlusWithoutPrice()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null, StoreAnswer.NotReached), free: false, prices: BookPagePrices.Failed));

        Assert.Equal(BookMain.ConnectToBuy, plan.Main);
        Assert.True(plan.DinoPlusButton);
        Assert.Null(plan.PlusMonthlyPrice);
    }

    [Fact]
    public void PaidNoPrice_StoreAnswered_IsPlusOnly_WithPreviewAndPlusAndNoPrice()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null, StoreAnswer.Answered), free: false) with { PreviewListed = true });

        Assert.Equal(BookMain.PlusOnly, plan.Main);
        Assert.Null(plan.BuyPrice);
        Assert.True(plan.DinoPlusButton);
        Assert.True(plan.PreviewButton);
        Assert.Equal(BookTap.Nothing, plan.Tap);
    }

    [Fact]
    public void PaidNoPrice_BeforeThePriceReadEnded_IsLoading_NeverPlusOnly()
    {
        StoreCardPlan card = BookAccess.Plan(true, Book("b"), false, new HashSet<string>(), new HashSet<string>(), null, StoreAnswer.Answered, priceRead: false);
        BookPagePlan plan = BookPagePlan.Choose(Input(card, free: false));

        Assert.Equal(StoreAction.PricesLoading, card.Action); // review 1 #1: the row draws its own "Checking prices..." strip for it
        Assert.False(card.PlusOnly);
        Assert.Equal(BookMain.PricesLoading, plan.Main);
        Assert.Null(plan.OfferState);
    }

    [Theory]
    [InlineData(StoreAnswer.NotReached)]
    [InlineData(StoreAnswer.PricesLoading)]
    public void AStoreThatHasNotAnswered_IsNeverPlusOnly(StoreAnswer answer)
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null, answer), free: false));

        Assert.NotEqual(BookMain.PlusOnly, plan.Main);
    }

    [Fact]
    public void ConnectNote_IsTheConnectOfferState()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, null, StoreAnswer.NotReached), free: false));

        Assert.Equal(BookMain.ConnectToBuy, plan.Main);
        Assert.Equal(BookPageUsage.OfferConnect, plan.OfferState);
    }

    [Fact]
    public void APricedBook_IsTheBuyOfferState_AndAnOfferWhenTheNormalPriceIsHigher()
    {
        Assert.Equal(BookPageUsage.OfferBuy, BookPagePlan.Choose(Input(Card(false, false, Price), free: false)).OfferState);

        var offer = new BookPrice(Price, 0.99m, "GBP", null, 1.99m);
        StoreCardPlan card = new(BookState.Buyable, StoreAction.Buy, Price, false, offer);
        BookPagePlan plan = BookPagePlan.Choose(Input(card, free: false));

        Assert.Equal(BookPageUsage.OfferOffer, plan.OfferState);
        Assert.Equal("£1.99", plan.BuyLook!.CrossedOut);
        Assert.Equal(Price, plan.BuyLook.Current);
    }

    [Fact]
    public void AFreeBookOrADownload_HasNoOfferState()
    {
        Assert.Null(BookPagePlan.Choose(Input(Card(true, false, null), free: true)).OfferState);
        Assert.Null(BookPagePlan.Choose(Input(Card(false, false, Price), free: false) with { Downloading = true }).OfferState);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void TheTrialWordsShowOnlyWhenTheStoreSaysThisPersonCanHaveATrial(bool? trial, bool shown)
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(false, false, Price), free: false) with { TrialAvailable = trial });

        Assert.True(plan.DinoPlusButton);
        Assert.Equal(shown, plan.PlusTrialWords);
    }

    [Fact]
    public void NoPlusCard_NoTrialWords()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(Card(true, false, null), free: true) with { TrialAvailable = true });

        Assert.False(plan.PlusTrialWords);
    }

    [Fact]
    public void Pending_ShowsTheWaitingNote_WithNoPlusButton()
    {
        BookPagePlan plan = BookPagePlan.Choose(Input(new StoreCardPlan(BookState.Pending, StoreAction.Waiting, null), free: false));

        Assert.Equal(BookMain.Waiting, plan.Main);
        Assert.False(plan.DinoPlusButton);
    }

    [Fact]
    public void DownloadingBeatsEverything_AndFailedShowsTryAgain_ExceptWhenTheBookIsGone()
    {
        StoreCardPlan buy = Card(false, false, Price);

        Assert.Equal(BookMain.Downloading, BookPagePlan.Choose(Input(buy, false) with { Downloading = true, Failed = true }).Main);
        Assert.Equal(BookMain.TryAgain, BookPagePlan.Choose(Input(buy, false) with { Failed = true }).Main);
        Assert.Equal(BookMain.None, BookPagePlan.Choose(Input(buy, false) with { Failed = true, Gone = true }).Main);
        Assert.False(BookPagePlan.Choose(Input(buy, false) with { Downloading = true }).DinoPlusButton);
    }

    [Theory]
    [InlineData(true, false, true, "£0.99", StorePill.OnYourShelf)]
    [InlineData(true, true, false, null, StorePill.Free)]
    [InlineData(false, true, false, "£0.99", StorePill.Included)]
    [InlineData(false, false, false, "£0.99", StorePill.Price)]
    [InlineData(false, false, false, null, StorePill.None)]
    [InlineData(false, false, false, " ", StorePill.None)]
    public void Pill_FollowsShelfThenFreeThenMemberThenPrice(bool free, bool member, bool onShelf, string? price, StorePill expected)
    {
        Assert.Equal(expected, StorePills.Of(free, member, onShelf, price));
    }

    [Fact]
    public void SameAuthor_ListsTheOthersWithTheSameAuthorText_InListOrder()
    {
        StoreItem a = Book("a", author: "Ann Writer");
        StoreItem b = Book("b", author: " ann writer ");
        StoreItem c = Book("c", author: "Someone Else");
        StoreItem d = Book("d", author: "Ann Writer");

        Assert.Equal(["b", "d"], BookPageRows.SameAuthor(a, [a, b, c, d]).Select(i => i.Id));
    }

    [Fact]
    public void SameAuthor_FindsABookWithTwoAuthors_UnderEachName_NotOnlyUnderTheCombinedText()
    {
        StoreItem both = new("both", "both", "en", 1, 1, 10, 5, null, "/dl", Author: "Ashkan Sirous and Anne Holm", Authors: ["Ashkan Sirous", "Anne Holm"]);
        StoreItem ashkan = Book("ashkan", author: "Ashkan Sirous");
        StoreItem anne = Book("anne", author: " anne holm ");
        StoreItem other = Book("other", author: "Someone Else");
        StoreItem[] all = [both, ashkan, anne, other];

        Assert.Equal(["ashkan"], BookPageRows.SameAuthor(both, all).Select(i => i.Id));
        Assert.Equal(["both"], BookPageRows.SameAuthor(ashkan, all).Select(i => i.Id));
        Assert.Equal(["both"], BookPageRows.SameAuthor(anne, all).Select(i => i.Id));
        Assert.Empty(BookPageRows.SameAuthor(other, all));
    }

    [Fact]
    public void MoreBy_NamesTheFirstWriterWhoHasOtherBooks_AndListsOnlyThatWritersBooks()
    {
        StoreItem both = new("both", "both", "en", 1, 1, 10, 5, null, "/dl", Author: "Ashkan Sirous and Anne Holm", Authors: ["Ashkan Sirous", "Anne Holm"]);
        StoreItem anne = Book("anne", author: " anne holm ");

        Assert.Equal("Anne Holm", BookPageRows.MoreByWriter(both, [both, anne])); // the first writer has no other book
        Assert.Equal(["anne"], BookPageRows.SameAuthor(both, [both, anne]).Select(i => i.Id));
        Assert.Equal("Ashkan Sirous", BookPageRows.MoreByWriter(both, [both, anne, Book("ashkan", author: "Ashkan Sirous")]));
        Assert.Null(BookPageRows.MoreByWriter(both, [both]));
    }

    [Fact]
    public void SameAuthor_TraditionalTales_HaveNoWriter_AndDoNotListEachOther()
    {
        StoreItem a = Book("a", author: "Traditional");
        StoreItem b = Book("b", author: " TRADITIONAL ");

        Assert.Empty(BookPageRows.SameAuthor(a, [a, b]));
        Assert.Empty(BookPageRows.SameAuthor(b, [a, b]));
    }

    [Fact]
    public void SameAuthor_ARetellingCreditBesideTraditional_DoesNotGroupBooks()
    {
        StoreItem retold = new("retold", "retold", "en", 1, 1, 10, 5, null, "/dl", Author: "Traditional and Ashkan Sirous", Authors: ["Traditional", "Ashkan Sirous"]);
        StoreItem own = Book("own", author: "Ashkan Sirous");

        Assert.Empty(BookPageRows.SameAuthor(retold, [retold, own]));
        Assert.Empty(BookPageRows.SameAuthor(own, [retold, own]));
    }

    [Fact]
    public void SameAuthor_IsHidden_WhenNoOtherOrNoAuthor()
    {
        StoreItem a = Book("a", author: "Ann Writer");
        StoreItem none = Book("n");

        Assert.Empty(BookPageRows.SameAuthor(a, [a, Book("c", author: "Other")]));
        Assert.Empty(BookPageRows.SameAuthor(none, [none, Book("m")]));
    }

    [Fact]
    public void IfYouLike_SharedThemeFirst_ThenSameAgeRange_NeverTheBookItself()
    {
        StoreItem me = Book("me", ageMin: 3, ageMax: 5, themes: [StoreTheme.Bedtime]);
        StoreItem age = Book("age", ageMin: 3, ageMax: 5, themes: [StoreTheme.Funny]);
        StoreItem theme = Book("theme", ageMin: 6, ageMax: 8, themes: [StoreTheme.Bedtime, StoreTheme.Animals]);
        StoreItem other = Book("other", ageMin: 6, ageMax: 8, themes: [StoreTheme.Funny]);

        IReadOnlyList<StoreItem> row = BookPageRows.IfYouLike(me, [me, age, theme, other], []);

        Assert.Equal(["theme", "age"], row.Select(i => i.Id));
    }

    [Fact]
    public void IfYouLike_NeverRepeatsTheAuthorRow_AndIsCappedAtSix()
    {
        StoreItem me = Book("me", author: "A", themes: [StoreTheme.Animals]);
        List<StoreItem> all = [me, .. Enumerable.Range(0, 9).Select(n => Book($"x{n}", author: n == 0 ? "A" : "B", themes: [StoreTheme.Animals]))];
        IReadOnlyList<StoreItem> authorRow = BookPageRows.SameAuthor(me, all);

        IReadOnlyList<StoreItem> row = BookPageRows.IfYouLike(me, all, authorRow);

        Assert.Equal(["x0"], authorRow.Select(i => i.Id));
        Assert.Equal(BookPageRows.MostLikeThis, row.Count);
        Assert.DoesNotContain(row, item => item.Id == "x0" || item.Id == "me");
    }

    [Fact]
    public void IfYouLike_IsHidden_WhenNothingSharesAThemeOrAge()
    {
        StoreItem me = Book("me", ageMin: 3, ageMax: 5, themes: [StoreTheme.Bedtime]);
        StoreItem far = Book("far", ageMin: 6, ageMax: 8, themes: [StoreTheme.Funny]);
        StoreItem noAges = Book("noAges");

        Assert.Empty(BookPageRows.IfYouLike(me, [me, far, noAges], []));
        Assert.Empty(BookPageRows.IfYouLike(noAges, [noAges, me], [])); // a book with no age range and no theme matches nothing
    }
}
