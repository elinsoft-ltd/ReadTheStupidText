using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 D1, D4, D5: the store home's rules (the Free row, each highlight row, the 3-book minimum, hidden rows, the just-arrived order) and the member pills.
public class StoreHomeTests
{
    private static int _next;

    private static StoreItem Book(string title, BookSale sale = BookSale.Paid, StoreTag[]? tags = null, StoreTheme[]? themes = null, int? minutes = 8, DateTimeOffset? added = null)
    {
        string id = (++_next).ToString("x32");
        return new StoreItem(id, title, "en", 1, 1, 10, minutes, null, "/d", Tags: tags, Sale: sale, Themes: themes, AddedAt: added);
    }

    private static StoreHomePlan<StoreItem> Plan(IReadOnlyList<StoreItem> items, params string[] justArrived) =>
        StoreHome.Plan(items, i => i, justArrived);

    private static string[] Titles(IEnumerable<StoreItem> items) => items.Select(i => i.Title).ToArray();

    [Fact]
    public void TheFreeRow_HoldsEveryFreeBook()
    {
        StoreItem[] items = [Book("A", BookSale.Free), Book("B"), Book("C", BookSale.Free), Book("D", BookSale.Free), Book("E", BookSale.Free), Book("F", BookSale.Free)];
        StoreHomePlan<StoreItem> plan = Plan(items);
        Assert.True(plan.ShowFree);
        Assert.Equal(["A", "C", "D", "E", "F"], Titles(plan.Free)); // all of them, not a first few
    }

    [Fact]
    public void NoFreeBook_HidesTheFreeRowAndTheFreeTile()
    {
        StoreHomePlan<StoreItem> plan = Plan([Book("A"), Book("B")]);
        Assert.False(plan.ShowFree);
        Assert.DoesNotContain(StoreTile.Free, plan.Tiles);
    }

    [Fact]
    public void TheFreeTile_ShowsWheneverThereIsAFreeBook_EvenOne() =>
        Assert.Contains(StoreTile.Free, Plan([Book("A", BookSale.Free)]).Tiles);

    [Fact]
    public void AHighlightRowWithNoBooks_IsHidden()
    {
        StoreHomePlan<StoreItem> plan = Plan([Book("A", tags: [StoreTag.Popular]), Book("B")]);
        Assert.Equal([StoreHighlightRow.Popular], plan.Highlights.Select(r => r.Kind));
        Assert.Empty(plan.BooksOf(StoreHighlightRow.JustArrived));
        Assert.Empty(plan.BooksOf(StoreHighlightRow.KidsFavourites));
    }

    [Fact]
    public void EachHighlightRow_HoldsTheBooksWithItsTag_InListOrder()
    {
        StoreItem[] items = [Book("A", tags: [StoreTag.KidsFavourite]), Book("B", tags: [StoreTag.Popular]), Book("C", tags: [StoreTag.KidsFavourite]), Book("D")];
        StoreHomePlan<StoreItem> plan = Plan(items);
        Assert.Equal(["A", "C"], Titles(plan.BooksOf(StoreHighlightRow.KidsFavourites)));
        Assert.Equal(["B"], Titles(plan.BooksOf(StoreHighlightRow.Popular)));
        Assert.Equal([StoreHighlightRow.KidsFavourites, StoreHighlightRow.Popular], plan.Highlights.Select(r => r.Kind));
    }

    [Fact]
    public void TheJustArrivedRow_IsTheNewBooks_NewestFirst()
    {
        DateTimeOffset day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        StoreItem[] items = [Book("Old", tags: [StoreTag.New], added: day), Book("Newest", tags: [StoreTag.New], added: day.AddDays(5)), Book("Middle", tags: [StoreTag.New], added: day.AddDays(2)), Book("Other")];
        Assert.Equal(["Newest", "Middle", "Old"], Titles(Plan(items).BooksOf(StoreHighlightRow.JustArrived)));
    }

    [Fact]
    public void TheNotificationsBooks_ComeFirstInTheJustArrivedRow_InTheOrderTheyWereGiven()
    {
        DateTimeOffset day = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        StoreItem a = Book("A", tags: [StoreTag.New], added: day.AddDays(9));
        StoreItem b = Book("B", tags: [StoreTag.New], added: day.AddDays(1));
        StoreItem c = Book("C", tags: [StoreTag.New], added: day.AddDays(3));
        StoreItem d = Book("D"); // the notification named a book that is not tagged New: it still leads the row
        Assert.Equal(["D", "B", "A", "C"], Titles(Plan([a, b, c, d], d.Id, b.Id).BooksOf(StoreHighlightRow.JustArrived)));
    }

    [Fact]
    public void AnIdTheListDoesNotHold_IsLeftOut() =>
        Assert.Empty(Plan([Book("A")], "ffffffffffffffffffffffffffffffff").BooksOf(StoreHighlightRow.JustArrived));

    [Fact]
    public void ATheme_NeedsThreeBooksForATile()
    {
        StoreTheme[] bedtime = [StoreTheme.Bedtime];
        Assert.DoesNotContain(StoreTile.Bedtime, Plan([Book("A", themes: bedtime), Book("B", themes: bedtime)]).Tiles);
        Assert.Contains(StoreTile.Bedtime, Plan([Book("A", themes: bedtime), Book("B", themes: bedtime), Book("C", themes: bedtime)]).Tiles);
    }

    [Fact]
    public void ShortReads_NeedThreeBooksOfFiveMinutesOrLess_Too()
    {
        StoreHomePlan<StoreItem> two = Plan([Book("A", minutes: 5), Book("B", minutes: 3), Book("C", minutes: 6), Book("D", minutes: null)]);
        Assert.DoesNotContain(StoreTile.ShortReads, two.Tiles);
        StoreHomePlan<StoreItem> three = Plan([Book("A", minutes: 5), Book("B", minutes: 3), Book("C", minutes: 1)]);
        Assert.Contains(StoreTile.ShortReads, three.Tiles);
    }

    [Fact]
    public void TheTiles_FollowTheBoardsOrder_FreeLast()
    {
        StoreTheme[] fairy = [StoreTheme.FairyTales];
        StoreTheme[] bedtime = [StoreTheme.Bedtime];
        StoreItem[] items = [Book("A", BookSale.Free, themes: fairy), Book("B", themes: fairy), Book("C", themes: fairy), Book("D", themes: bedtime), Book("E", themes: bedtime), Book("F", themes: bedtime)];
        Assert.Equal([StoreTile.Bedtime, StoreTile.FairyTales, StoreTile.Free], Plan(items).Tiles);
    }

    [Fact]
    public void AnEmptyList_ShowsNothing()
    {
        StoreHomePlan<StoreItem> plan = Plan([]);
        Assert.False(plan.ShowFree);
        Assert.Empty(plan.Highlights);
        Assert.Empty(plan.Tiles);
    }

    [Fact]
    public void SeeAll_OpensAllBooksWithTheRowsFilter()
    {
        Assert.Equal(StoreChoice.Price(StorePriceChoice.Free), StoreHome.FreeFilter);
        Assert.Equal(StoreChoice.Highlight(StoreTag.New), StoreHome.FilterOf(StoreHighlightRow.JustArrived));
        Assert.Equal(StoreChoice.Highlight(StoreTag.KidsFavourite), StoreHome.FilterOf(StoreHighlightRow.KidsFavourites));
        Assert.Equal(StoreChoice.Highlight(StoreTag.Popular), StoreHome.FilterOf(StoreHighlightRow.Popular));
    }

    [Fact]
    public void ATile_OpensAllBooksWithItsFilter()
    {
        Assert.Equal(StoreChoice.Theme(StoreThemeChoice.FairyTales), StoreHome.FilterOf(StoreTile.FairyTales));
        Assert.Equal(StoreChoice.Theme(StoreThemeChoice.ShortReads), StoreHome.FilterOf(StoreTile.ShortReads));
        Assert.Equal(StoreChoice.Price(StorePriceChoice.Free), StoreHome.FilterOf(StoreTile.Free));
    }

    // The member pills (boards MemberMain, MemberBook): every price pill becomes Included, Free stays Free, a book on the shelf says so.
    [Theory]
    [InlineData(false, false, false, "£1.99", StorePill.Price)]
    [InlineData(false, true, false, "£1.99", StorePill.Included)]
    [InlineData(true, true, false, null, StorePill.Free)]
    [InlineData(false, true, true, "£1.99", StorePill.OnYourShelf)]
    [InlineData(false, false, false, null, StorePill.None)]
    public void ThePill_ForAMemberAndANonMember(bool free, bool member, bool onShelf, string? price, StorePill expected) =>
        Assert.Equal(expected, StorePills.Of(free, member, onShelf, price));
}
