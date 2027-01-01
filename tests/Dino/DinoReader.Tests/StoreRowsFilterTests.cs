using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 776 part C: the top rows of the store home (Free books, On offer, Paperbacks) and the new filters (On offer, Paperback available, ages 1-5 and 6-9, Author), over books with their own ids.
public class StoreRowsFilterTests
{
    private const string Link = "https://www.amazon.co.uk/dp/B0TEST0001";
    private static int _next;

    private static StoreItem Book(string title, int? min = 3, int? max = 5, BookSale sale = BookSale.Paid, string[]? writers = null, string[]? paperbackLanguages = null, StoreTag[]? tags = null)
    {
        string id = (++_next).ToString("x32");
        Dictionary<string, string>? links = paperbackLanguages?.ToDictionary(language => language, _ => Link);
        return new StoreItem(id, title, "en", 1, 1, 10, 8, null, "/d", null, min, max, null, Tags: tags, Sale: sale, Authors: writers, Paperbacks: links);
    }

    private static StoreFilterContext Offers(params StoreItem[] on) => new("en", on.Select(item => item.Id).ToHashSet());

    private static string[] Titles(IEnumerable<StoreItem> items) => [.. items.Select(item => item.Title)];

    private static StoreChoice OnOffer => StoreChoice.Price(StorePriceChoice.OnOffer);

    private static StoreHomePlan<StoreItem> Plan(IReadOnlyList<StoreItem> items, StoreFilterContext context) =>
        StoreHome.Plan(items, item => item, [], item => context.IsOnOffer(item), item => StoreFilter.HasPaperback(item, context.Language));

    // ---- the rows on top ----

    [Fact]
    public void TheTopRows_AreFreeThenOnOfferThenPaperbacks_AndEachNeedsABook()
    {
        StoreItem free = Book("Free", sale: BookSale.Free);
        StoreItem offer = Book("Offer");
        StoreItem paper = Book("Paper", paperbackLanguages: ["en"]);
        StoreHomePlan<StoreItem> plan = Plan([paper, offer, free], Offers(offer));

        Assert.Equal([StoreTopRow.Free, StoreTopRow.OnOffer, StoreTopRow.Paperbacks], plan.TopRows);
        Assert.Equal(["Offer"], Titles(plan.OnOffer));
        Assert.Equal(["Paper"], Titles(plan.Paperbacks));
    }

    [Fact]
    public void ARowWithNoBooks_IsNotInThePlan_ForAnEmptyListNoOffersAndNoPaperbacks()
    {
        Assert.Empty(Plan([], StoreFilterContext.None).TopRows);
        StoreHomePlan<StoreItem> plain = Plan([Book("A"), Book("B")], StoreFilterContext.None);
        Assert.Empty(plain.TopRows);
        Assert.Empty(plain.OnOffer);
        Assert.Empty(plain.Paperbacks);
        Assert.Equal([StoreTopRow.Free], Plan([Book("A", sale: BookSale.Free)], StoreFilterContext.None).TopRows);
    }

    [Fact]
    public void WithoutTheNewPredicates_TheOldPlanIsUnchanged()
    {
        StoreHomePlan<StoreItem> plan = StoreHome.Plan([Book("A", sale: BookSale.Free)], item => item, []);
        Assert.Empty(plan.OnOffer);
        Assert.Empty(plan.Paperbacks);
    }

    [Theory]
    [InlineData(StoreTopRow.Free, "free", StorePriceChoice.Free)]
    [InlineData(StoreTopRow.OnOffer, "on_offer", StorePriceChoice.OnOffer)]
    public void SeeAllOnAPriceRow_OpensAllBooksWithThatPriceFilter(StoreTopRow row, string detail, StorePriceChoice price)
    {
        Assert.Equal(StoreChoice.Price(price), StoreHome.FilterOf(row));
        Assert.Equal(detail, StoreHome.RowOpenedDetail(row));
    }

    [Fact]
    public void SeeAllOnPaperbacks_OpensAllBooksWithPaperbackAvailable()
    {
        Assert.Equal(StoreChoice.Paperback, StoreHome.FilterOf(StoreTopRow.Paperbacks));
        Assert.Equal("paperbacks", StoreHome.RowOpenedDetail(StoreTopRow.Paperbacks));
        Assert.Equal(["free", "on_offer", "paperbacks"], StoreHome.RowOpenedDetails);
    }

    [Fact]
    public void ASeeAllOpensExactlyTheBooksOfItsRow()
    {
        StoreItem offer = Book("Offer");
        StoreItem paper = Book("Paper", paperbackLanguages: ["en"]);
        StoreItem free = Book("Free", sale: BookSale.Free);
        StoreItem[] books = [free, offer, paper];
        StoreFilterContext context = Offers(offer);
        StoreHomePlan<StoreItem> plan = Plan(books, context);
        foreach (StoreTopRow row in plan.TopRows)
        {
            IReadOnlyList<StoreItem> opened = StoreFilter.Apply(books, StoreFilterSelection.None.With(StoreHome.FilterOf(row)), context: context);
            Assert.Equal(Titles(plan.BooksOf(row)), Titles(opened));
        }
    }

    [Fact]
    public void AnOfferRead_ThatArrivesLate_AddsTheRow_AndAnEndedOneTakesItAway()
    {
        StoreItem a = Book("A");
        StoreItem b = Book("B");
        Assert.Empty(Plan([a, b], StoreFilterContext.None).OnOffer);
        Assert.Equal(["B"], Titles(Plan([a, b], Offers(b)).OnOffer));
        Assert.Empty(Plan([a, b], Offers()).OnOffer);

        Assert.Equal(StoreHome.RowChange.Add, StoreHome.ChangeOf(null, [b.Id]));
        Assert.Equal(StoreHome.RowChange.None, StoreHome.ChangeOf(null, []));
        Assert.Equal(StoreHome.RowChange.None, StoreHome.ChangeOf([b.Id], [b.Id]));
        Assert.Equal(StoreHome.RowChange.Replace, StoreHome.ChangeOf([b.Id], [a.Id, b.Id]));
        Assert.Equal(StoreHome.RowChange.Remove, StoreHome.ChangeOf([b.Id], []));
    }

    [Fact]
    public void AnOfferRow_AppearsInItsPlace_AmongTheRowsOfItsOwnPane()
    {
        StoreTopRow[] all = [StoreTopRow.Free, StoreTopRow.OnOffer, StoreTopRow.Paperbacks];
        Assert.Equal(1, StoreHome.SlotOf(StoreTopRow.OnOffer, all, _ => 0));
        Assert.Equal(0, StoreHome.SlotOf(StoreTopRow.OnOffer, [StoreTopRow.OnOffer, StoreTopRow.Paperbacks], _ => 0));
        Func<StoreTopRow, int> duo = row => (int)DuoShopRules.HomePaneOf(DuoRowOf(row));
        Assert.Equal(0, StoreHome.SlotOf(StoreTopRow.Paperbacks, all, duo)); // the right screen's first row
        Assert.Equal(1, StoreHome.SlotOf(StoreTopRow.OnOffer, all, duo)); // under Free books at the left
    }

    private static DuoHomeRow DuoRowOf(StoreTopRow row) => row switch
    {
        StoreTopRow.Free => DuoHomeRow.Free,
        StoreTopRow.OnOffer => DuoHomeRow.OnOffer,
        _ => DuoHomeRow.Paperbacks,
    };

    [Fact]
    public void TheTwoScreenHome_GivesEveryTopRowAPane()
    {
        foreach (StoreTopRow row in Enum.GetValues<StoreTopRow>())
        {
            Assert.True(Enum.IsDefined(DuoShopRules.HomePaneOf(DuoRowOf(row))));
        }

        Assert.Equal(DuoPane.Left, DuoShopRules.HomePaneOf(DuoHomeRow.OnOffer));
        Assert.Equal(DuoPane.Right, DuoShopRules.HomePaneOf(DuoHomeRow.Paperbacks));
    }

    [Theory]
    [InlineData(500, 100, 60, 560)] // a row wholly above the view: the scroll moves by its height, nothing on screen moves
    [InlineData(500, 500, 60, 560)]
    [InlineData(100, 300, 60, 100)] // below the top of the view: the scroll stays
    [InlineData(0, 40, 60, 0)]
    [InlineData(500, 100, -60, 440)] // a row taken away above the view
    [InlineData(500, 600, -60, 500)] // one taken away from below the view
    [InlineData(500, 480, -60, 480)] // one that reached into the view: the view starts where it began
    public void TheScroll_KeepsWhatIsOnScreenWhereItIs_WhenARowAppearsAboveIt(double scroll, double rowTop, double height, double expected) =>
        Assert.Equal(expected, StoreHome.ScrollAfterChange(scroll, rowTop, height));

    [Fact]
    public void TwoRowsChangingInOnePass_AddUpInOneColumn()
    {
        Assert.Equal(640, StoreHome.ScrollAfterChanges(500, [(0, 100, 60), (0, 300, 80)])); // two rows added above the view
        Assert.Equal(520, StoreHome.ScrollAfterChanges(500, [(0, 100, -60), (0, 300, 80)])); // one taken away, one added
        Assert.Equal(560, StoreHome.ScrollAfterChanges(500, [(0, 100, 60), (0, 900, 80)])); // the second one lies below the view
        Assert.Equal(500, StoreHome.ScrollAfterChanges(500, []));
    }

    [Fact]
    public void TheTwoColumnsOfTwoPanes_DoNotAddUp()
    {
        Assert.Equal(580, StoreHome.ScrollAfterChanges(500, [(0, 100, 60), (1, 100, 80)]));
        Assert.Equal(560, StoreHome.ScrollAfterChanges(500, [(0, 100, 60), (1, 900, 80)]));
    }

    // ---- the filters ----

    [Fact]
    public void AnAgeFilter_TakesABookWhoseOwnRangeOverlapsIt()
    {
        StoreItem eightToTen = Book("8-10", 8, 10);
        StoreItem twoToFive = Book("2-5", 2, 5);
        StoreItem fiveToEight = Book("5-8", 5, 8);
        StoreItem tenToTwelve = Book("10-12", 10, 12);
        StoreItem none = Book("none", null, null);
        StoreItem[] books = [eightToTen, twoToFive, fiveToEight, tenToTwelve, none];
        Assert.Equal(["8-10", "5-8"], Titles(StoreFilter.Apply(books, StoreFilterSelection.None.With(StoreChoice.Age(6, 9)))));
        Assert.Equal(["2-5", "5-8"], Titles(StoreFilter.Apply(books, StoreFilterSelection.None.With(StoreChoice.Age(1, 5)))));
        Assert.Equal(["8-10", "2-5", "5-8"], Titles(StoreFilter.Apply(books, StoreFilterSelection.None.With(StoreChoice.Age(1, 5)).With(StoreChoice.Age(6, 9)))));
    }

    [Theory]
    [InlineData("3-5", new[] { "1-5" })]
    [InlineData("2-5", new[] { "1-5" })]
    [InlineData("6-8", new[] { "6-9" })]
    [InlineData("6-9", new[] { "6-9" })]
    [InlineData("8-10", new[] { "6-9" })]
    [InlineData("5-8", new[] { "1-5", "6-9" })]
    [InlineData("0-18", new[] { "1-5", "6-9" })]
    [InlineData("10-12", new string[0])]
    public void AnOldAgeKey_BecomesTheNewFilterOrFiltersItOverlaps(string old, string[] expected)
    {
        StoreFilterSelection restored = StoreFilterSelection.Restore([new StoreChoice(StoreFilterGroup.Age, old)]);
        Assert.Equal(expected, restored.Choices.Select(choice => choice.Key));
    }

    [Fact]
    public void Restore_KeepsOtherChoices_DropsTheUnreadable_AndCountsADoubleOnce()
    {
        StoreFilterSelection restored = StoreFilterSelection.Restore(
        [
            StoreChoice.Price(StorePriceChoice.Free),
            new StoreChoice(StoreFilterGroup.Age, "3-5"),
            new StoreChoice(StoreFilterGroup.Age, "1-5"),
            new StoreChoice(StoreFilterGroup.Age, "soon"),
            new StoreChoice(StoreFilterGroup.Author, " "),
        ]);
        Assert.Equal([StoreChoice.Price(StorePriceChoice.Free), StoreChoice.Age(1, 5)], restored.Choices);
    }

    [Fact]
    public void PaperbackAvailable_UsesTheBookPagesRule_TheLanguageLinkElseTheEnglishOne()
    {
        StoreItem english = Book("En", paperbackLanguages: ["en"]);
        StoreItem german = Book("De", paperbackLanguages: ["de"]);
        StoreItem none = Book("None");
        StoreItem[] books = [english, german, none];
        StoreFilterSelection on = StoreFilterSelection.None.With(StoreChoice.Paperback);
        Assert.Equal(["En"], Titles(StoreFilter.Apply(books, on, context: new StoreFilterContext("fa", new HashSet<string>()))));
        Assert.Equal(["En", "De"], Titles(StoreFilter.Apply(books, on, context: new StoreFilterContext("de", new HashSet<string>()))));
        Assert.Equal(english.PaperbackFor("fa") is not null, StoreFilter.HasPaperback(english, "fa"));
    }

    [Fact]
    public void TheAuthorFilter_FindsTwoWritersOnOneBook_AndTraditionalIsNoOne()
    {
        StoreItem both = Book("Both", writers: ["Aesop", "Ashkan Sirous"]);
        StoreItem aesop = Book("Aesop only", writers: ["Aesop"]);
        StoreItem tale = Book("Tale", writers: ["Traditional"]);
        StoreItem[] books = [both, aesop, tale];
        Assert.Equal(["Both", "Aesop only"], Titles(StoreFilter.Apply(books, StoreFilterSelection.None.WithAuthor("aesop"))));
        Assert.Equal(["Both"], Titles(StoreFilter.Apply(books, StoreFilterSelection.None.WithAuthor("Ashkan Sirous"))));
        Assert.Empty(StoreFilter.Apply(books, StoreFilterSelection.None.WithAuthor("Traditional")));
        Assert.Equal(["Aesop", "Ashkan Sirous"], StoreFilter.Offered(books, item => item, _ => false, StoreFilterSelection.None).In(StoreFilterGroup.Author).Select(choice => choice.Key));
    }

    [Fact]
    public void APickReplacesThePickBefore_AndNullClearsIt()
    {
        StoreFilterSelection one = StoreFilterSelection.None.With(StoreChoice.Paperback).WithAuthor("Aesop");
        Assert.Equal("Aesop", one.Writer);
        StoreFilterSelection other = one.WithAuthor("Ashkan Sirous");
        Assert.Equal("Ashkan Sirous", other.Writer);
        Assert.Single(other.In(StoreFilterGroup.Author));
        Assert.Null(other.WithAuthor(null).Writer);
        Assert.True(other.WithAuthor(null).IsOn(StoreChoice.Paperback));
    }

    [Fact]
    public void ANameNeverLeavesThePhone_TheAuthorFilterCountsAsTheWordAuthor()
    {
        Assert.Equal("author", StoreFilter.UsageIdOf(StoreChoice.Author("Ashkan Sirous")));
        Assert.Equal("on_offer", StoreFilter.UsageIdOf(OnOffer));
        Assert.Equal("paperback", StoreFilter.UsageIdOf(StoreChoice.Paperback));
        Assert.Equal("age_1_5", StoreFilter.UsageIdOf(StoreChoice.Age(1, 5)));
        Assert.Equal("age_6_9", StoreFilter.UsageIdOf(StoreChoice.Age(6, 9)));
        Assert.Equal("free", StoreFilter.UsageIdOf(StoreChoice.Price(StorePriceChoice.Free)));
    }

    [Fact]
    public void TheAuthorList_IsAToZ_ByTheNameInTheStoryLanguage_WithTheBookCounts_AndTraditionalIsNeverListed()
    {
        Dictionary<string, IReadOnlyDictionary<string, string>> names = new() { ["Zed Writer"] = new Dictionary<string, string> { ["de"] = "Anna Schreiber" } };
        string id = (++_next).ToString("x32");
        StoreItem zed = new(id, "Z", "en", 1, 1, 10, 8, null, "/d", null, 3, 5, null, Authors: ["Zed Writer", "Aesop"], AuthorTranslations: names);
        StoreItem aesop = Book("A", writers: ["Aesop"]);
        StoreItem tale = Book("T", writers: ["Traditional"]);
        StoreItem[] books = [zed, aesop, tale];

        IReadOnlyList<StoreSearch.AuthorHit> english = StoreFilter.AuthorPick(books, null, ["en"]);
        Assert.Equal(["Aesop", "Zed Writer"], english.Select(hit => hit.Shown));
        Assert.Equal([2, 1], english.Select(hit => hit.BookCount)); // two writers on one book count on both

        IReadOnlyList<StoreSearch.AuthorHit> german = StoreFilter.AuthorPick(books, " ", ["de", "en"]);
        Assert.Equal(["Aesop", "Anna Schreiber"], german.Select(hit => hit.Shown));
        Assert.Equal("Zed Writer", german[1].Original);
    }

    [Fact]
    public void TypingInTheAuthorList_FindsAWriterByAnyStoryLanguageNameAndByTheOriginalName()
    {
        Dictionary<string, IReadOnlyDictionary<string, string>> names = new() { ["Ashkan Sirous"] = new Dictionary<string, string> { ["fa"] = "اشکان سیروس" } };
        string id = (++_next).ToString("x32");
        StoreItem book = new(id, "B", "en", 1, 1, 10, 8, null, "/d", null, 3, 5, null, Authors: ["Ashkan Sirous"], AuthorTranslations: names);
        Assert.Equal(["Ashkan Sirous"], StoreFilter.AuthorPick([book], "ash", ["en", "fa"]).Select(hit => hit.Writer));
        Assert.Equal(["Ashkan Sirous"], StoreFilter.AuthorPick([book], "اش", ["en", "fa"]).Select(hit => hit.Writer));
        Assert.Empty(StoreFilter.AuthorPick([book], "اش", ["en"]));
        Assert.Empty(StoreFilter.AuthorPick([book], "zzz", ["en", "fa"]));
    }

    // ---- no filter without a book ----

    [Fact]
    public void NothingIsOffered_ForAnEmptyList()
    {
        StoreOffer offer = StoreFilter.Offered(Array.Empty<StoreItem>(), item => item, _ => false, StoreFilterSelection.None);
        Assert.Empty(offer.Groups);
    }

    [Fact]
    public void WithNoOffers_NoPaperbacks_AndOneAuthor_OnlyWhatABookCarriesIsOffered()
    {
        StoreItem only = Book("Only", 3, 5, BookSale.Paid, ["Aesop"]);
        StoreOffer offer = StoreFilter.Offered([only], item => item, _ => false, StoreFilterSelection.None, StoreFilterContext.None);
        Assert.DoesNotContain(OnOffer, offer.In(StoreFilterGroup.Price));
        Assert.Empty(offer.In(StoreFilterGroup.Paperback));
        Assert.Equal([StoreChoice.Age(1, 5)], offer.In(StoreFilterGroup.Age));
        Assert.Equal([StoreChoice.Author("Aesop")], offer.In(StoreFilterGroup.Author));
    }

    [Fact]
    public void AFilterThatIsOn_StaysShown_EvenWhenNoBookMatchesAnyMore()
    {
        StoreFilterSelection on = StoreFilterSelection.None.With(OnOffer).With(StoreChoice.Paperback);
        StoreOffer offer = StoreFilter.Offered([Book("A")], item => item, _ => false, on, StoreFilterContext.None);
        Assert.Contains(OnOffer, offer.In(StoreFilterGroup.Price));
        Assert.Contains(StoreChoice.Paperback, offer.In(StoreFilterGroup.Paperback));
    }

    [Fact]
    public void ALateOfferRead_BringsTheChoice_AndTheCountFollowsIt()
    {
        StoreItem a = Book("A");
        StoreItem b = Book("B");
        StoreItem[] books = [a, b];
        StoreFilterSelection on = StoreFilterSelection.None.With(OnOffer);
        Assert.DoesNotContain(OnOffer, StoreFilter.Offered(books, item => item, _ => false, StoreFilterSelection.None, Offers()).In(StoreFilterGroup.Price));
        Assert.Equal(0, StoreFilter.Count(books, item => item, _ => false, on, Offers()));

        StoreFilterContext late = Offers(b);
        Assert.Contains(OnOffer, StoreFilter.Offered(books, item => item, _ => false, StoreFilterSelection.None, late).In(StoreFilterGroup.Price));
        Assert.Equal(1, StoreFilter.Count(books, item => item, _ => false, on, late));
    }

    // ---- "Show N books" for every pair of filters ----

    [Fact]
    public void ShowNBooks_IsRightForEveryPairOfFilters()
    {
        StoreItem[] books =
        [
            Book("1", 1, 4, BookSale.Free, ["Aesop"], ["en"], [StoreTag.New]),
            Book("2", 3, 6, BookSale.Paid, ["Aesop", "Ashkan Sirous"], null, [StoreTag.Popular]),
            Book("3", 8, 10, BookSale.Paid, ["Ashkan Sirous"], ["de"]),
            Book("4", 7, 9, BookSale.Free, ["Traditional"], ["en"], [StoreTag.Popular]),
            Book("5", null, null, BookSale.Paid, null),
        ];
        StoreFilterContext context = Offers(books[1], books[2]);
        HashSet<string> shelf = [books[0].Id, books[3].Id];
        Func<StoreItem, bool> onShelf = item => shelf.Contains(item.Id);
        StoreChoice[] choices =
        [
            .. StoreFilter.Offered(books, item => item, onShelf, StoreFilterSelection.None, context).Groups.Values.SelectMany(group => group),
            StoreChoice.Price(StorePriceChoice.NotOnShelf),
        ];
        Assert.Contains(OnOffer, choices);
        Assert.Contains(StoreChoice.Paperback, choices);
        Assert.Contains(StoreChoice.Author("Aesop"), choices);

        int pairs = 0;
        foreach (StoreChoice first in choices.Distinct())
        {
            foreach (StoreChoice second in choices.Distinct())
            {
                StoreFilterSelection selection = StoreFilterSelection.None.With(first).With(second);
                int expected = books.Count(book => Passes(book, first, onShelf, context) is var one && Passes(book, second, onShelf, context) is var two && (first.Group == second.Group ? one || two : one && two));
                Assert.Equal(expected, StoreFilter.Count(books, item => item, onShelf, selection, context));
                Assert.Equal(expected, StoreFilter.Apply(books, selection, onShelf, context).Count);
                pairs++;
            }
        }

        Assert.Equal(choices.Distinct().Count() * choices.Distinct().Count(), pairs);
        Assert.True(pairs >= 64);
    }

    // The same answer worked out in the plainest way, apart from the rule under test.
    private static bool Passes(StoreItem book, StoreChoice choice, Func<StoreItem, bool> onShelf, StoreFilterContext context) => choice.Group switch
    {
        StoreFilterGroup.Price => choice.AsPrice switch
        {
            StorePriceChoice.Free => book.Sale == BookSale.Free,
            StorePriceChoice.OnOffer => context.OfferIds.Contains(book.Id),
            _ => !onShelf(book),
        },
        StoreFilterGroup.Paperback => book.Paperbacks is { } links && (links.ContainsKey(context.Language) || links.ContainsKey("en")),
        StoreFilterGroup.Age => book.AgeMin is { } from && book.AgeMax is { } to && from <= choice.AsAge!.Value.Max && to >= choice.AsAge.Value.Min,
        StoreFilterGroup.Author => book.Authors?.Contains(choice.Key, StringComparer.OrdinalIgnoreCase) == true,
        StoreFilterGroup.Highlights => book.Tags?.Contains(choice.AsTag!.Value) == true,
        _ => StoreFilter.HasTheme(book, choice.AsTheme!.Value),
    };
}
