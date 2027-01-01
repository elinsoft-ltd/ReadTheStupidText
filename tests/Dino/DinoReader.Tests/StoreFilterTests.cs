using System.Text.Json;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 D2, D3: the filter rules (inside a group, across groups, Not on my shelf, offered choices, the live count).
public class StoreFilterTests
{
    private static StoreItem Item(string title, int? min = 3, int? max = 5, int? minutes = 6, BookSale sale = BookSale.Free, StoreTag[]? tags = null, StoreTheme[]? themes = null, string? author = null) =>
        new("0123456789abcdef0123456789abcdef", title, "en", 1, 1, 10, minutes, null, "/d", null, min, max, author, Tags: tags, Sale: sale, Themes: themes);

    private static readonly StoreItem[] Items =
    [
        Item("Peter", 3, 5, 4, BookSale.Free, [StoreTag.New], [StoreTheme.Animals, StoreTheme.Bedtime]),
        Item("Duckling", 3, 5, 7, BookSale.Paid, [StoreTag.KidsFavourite], [StoreTheme.Animals]),
        Item("Lion", 6, 8, 5, BookSale.Paid, [StoreTag.Popular], [StoreTheme.Animals, StoreTheme.Funny]),
        Item("Moon", 6, 8, 12, BookSale.Paid, [StoreTag.KidsFavourite], [StoreTheme.Bedtime]),
        Item("Plain", null, null, null, BookSale.Free),
    ];

    private static string[] Titles(params StoreChoice[] on) => Titles(_ => false, on);

    private static string[] Titles(Func<StoreItem, bool> onShelf, params StoreChoice[] on) =>
        StoreFilter.Apply(Items, new StoreFilterSelection(on), onShelf).Select(i => i.Title).ToArray();

    [Fact]
    public void NoFilter_ShowsEveryBook() => Assert.Equal(5, Titles().Length);

    [Fact]
    public void InsideOneGroup_ChoicesWiden()
    {
        Assert.Equal(["Peter", "Duckling", "Moon"], Titles(StoreChoice.Highlight(StoreTag.New), StoreChoice.Highlight(StoreTag.KidsFavourite)));
    }

    [Fact]
    public void AcrossGroups_ChoicesNarrow()
    {
        Assert.Equal(["Moon"], Titles(StoreChoice.Highlight(StoreTag.KidsFavourite), StoreChoice.Theme(StoreThemeChoice.Bedtime)));
        Assert.Equal(["Duckling", "Moon"], Titles(StoreChoice.Highlight(StoreTag.KidsFavourite)));
    }

    [Fact]
    public void ThemeGroup_WidensInsideItself_AndFiltersByTheme()
    {
        Assert.Equal(["Peter", "Duckling", "Lion", "Moon"], Titles(StoreChoice.Theme(StoreThemeChoice.Animals), StoreChoice.Theme(StoreThemeChoice.Bedtime)));
        Assert.Equal(["Lion"], Titles(StoreChoice.Theme(StoreThemeChoice.Funny)));
    }

    [Fact]
    public void ShortReads_AreFiveMinutesOrLess_AndABookWithNoMinutesIsNot()
    {
        Assert.Equal(["Peter", "Lion"], Titles(StoreChoice.Theme(StoreThemeChoice.ShortReads)));
        Assert.True(StoreFilter.IsShortRead(Item("Edge", minutes: 5)));
        Assert.False(StoreFilter.IsShortRead(Item("Over", minutes: 6)));
    }

    [Fact]
    public void Age_MatchesTheExactRangeTheBookCarries_AndABookWithNoRangeNever()
    {
        Assert.Equal(["Peter", "Duckling"], Titles(StoreChoice.Age(3, 5)));
        Assert.Equal(["Peter", "Duckling", "Lion", "Moon"], Titles(StoreChoice.Age(3, 5), StoreChoice.Age(6, 8)));
        Assert.DoesNotContain("Plain", Titles(StoreChoice.Age(3, 5), StoreChoice.Age(6, 8)));
    }

    [Fact]
    public void PriceFree_IsTheFreeBooks()
    {
        Assert.Equal(["Peter", "Plain"], Titles(StoreChoice.Price(StorePriceChoice.Free)));
    }

    [Fact]
    public void NotOnMyShelf_IsTheBooksNotDownloaded()
    {
        Assert.Equal(["Duckling", "Moon", "Plain"], Titles(item => item.Title is "Peter" or "Lion", StoreChoice.Price(StorePriceChoice.NotOnShelf)));
    }

    [Fact]
    public void FreeAndNotOnMyShelf_WidenInsideThePriceGroup_ThenNarrowWithOtherGroups()
    {
        Func<StoreItem, bool> onShelf = item => item.Title == "Peter";
        Assert.Equal(["Peter", "Duckling", "Lion", "Moon", "Plain"], Titles(onShelf, StoreChoice.Price(StorePriceChoice.Free), StoreChoice.Price(StorePriceChoice.NotOnShelf)));
        Assert.Equal(["Moon"], Titles(onShelf, StoreChoice.Price(StorePriceChoice.NotOnShelf), StoreChoice.Theme(StoreThemeChoice.Bedtime)));
    }

    [Fact]
    public void TheLiveCount_FollowsTheSelection()
    {
        Assert.Equal(5, StoreFilter.Count(Items, i => i, _ => false, StoreFilterSelection.None));
        Assert.Equal(2, StoreFilter.Count(Items, i => i, _ => false, StoreFilterSelection.None.With(StoreChoice.Highlight(StoreTag.KidsFavourite))));
        Assert.Equal(1, StoreFilter.Count(Items, i => i, _ => false, StoreFilterSelection.None.With(StoreChoice.Highlight(StoreTag.KidsFavourite)).With(StoreChoice.Theme(StoreThemeChoice.Bedtime))));
    }

    [Fact]
    public void AThemeIsOfferedOnlyWhenThreeBooksHaveIt()
    {
        StoreOffer offer = StoreFilter.Offered(Items, i => i, _ => false, StoreFilterSelection.None);
        Assert.Equal([StoreChoice.Theme(StoreThemeChoice.Animals)], offer.In(StoreFilterGroup.Themes)); // Bedtime 2, Funny 1, Short reads 2: hidden
    }

    [Fact]
    public void AThemeWithTwoBooks_StaysShownWhileItIsOn()
    {
        StoreFilterSelection on = StoreFilterSelection.None.With(StoreChoice.Theme(StoreThemeChoice.Funny));
        StoreOffer offer = StoreFilter.Offered(Items, i => i, _ => false, on);
        Assert.Equal([StoreChoice.Theme(StoreThemeChoice.Animals), StoreChoice.Theme(StoreThemeChoice.Funny)], offer.In(StoreFilterGroup.Themes));
    }

    [Fact]
    public void AChoiceNoBookCarries_IsNotOffered_AndAnEmptyGroupIsLeftOut()
    {
        StoreItem[] few = [Item("One", 3, 5, 6, BookSale.Free, [StoreTag.New])];
        StoreOffer offer = StoreFilter.Offered(few, i => i, _ => false, StoreFilterSelection.None);
        Assert.Equal([StoreChoice.Highlight(StoreTag.New)], offer.In(StoreFilterGroup.Highlights));
        Assert.Empty(offer.In(StoreFilterGroup.Themes));
        Assert.DoesNotContain(StoreFilterGroup.Themes, offer.Groups.Keys);
        Assert.Equal([StoreChoice.Price(StorePriceChoice.Free), StoreChoice.Price(StorePriceChoice.NotOnShelf)], offer.In(StoreFilterGroup.Price));
    }

    [Fact]
    public void NotOnMyShelf_IsNotOffered_WhenEveryBookIsOnTheShelf()
    {
        StoreOffer offer = StoreFilter.Offered(Items, i => i, _ => true, StoreFilterSelection.None);
        Assert.Equal([StoreChoice.Price(StorePriceChoice.Free)], offer.In(StoreFilterGroup.Price));
    }

    [Fact]
    public void TheAgeGroup_OffersOnlyTheTwoBandsABookOverlaps_InOrder()
    {
        StoreOffer offer = StoreFilter.Offered(Items, i => i, _ => false, StoreFilterSelection.None);
        Assert.Equal([StoreChoice.Age(1, 5), StoreChoice.Age(6, 9)], offer.In(StoreFilterGroup.Age));
        StoreItem[] young = [Item("A", 2, 5), Item("B", 3, 5)];
        Assert.Equal([StoreChoice.Age(1, 5)], StoreFilter.Offered(young, i => i, _ => false, StoreFilterSelection.None).In(StoreFilterGroup.Age));
        StoreItem[] none = [Item("A", null, null), Item("B", 10, 12)];
        Assert.Empty(StoreFilter.Offered(none, i => i, _ => false, StoreFilterSelection.None).In(StoreFilterGroup.Age));
    }

    [Fact]
    public void AnAgeThatIsOn_StaysShown_EvenWhenNoBookCarriesItAny()
    {
        StoreFilterSelection on = StoreFilterSelection.None.With(StoreChoice.Age(9, 9));
        Assert.Contains(StoreChoice.Age(9, 9), StoreFilter.Offered(Items, i => i, _ => false, on).In(StoreFilterGroup.Age));
    }

    [Fact]
    public void AChoice_ReadsBackItsParts()
    {
        Assert.Equal(StoreTag.Popular, StoreChoice.Highlight(StoreTag.Popular).AsTag);
        Assert.Equal(StoreThemeChoice.FairyTales, StoreChoice.Theme(StoreThemeChoice.FairyTales).AsTheme);
        Assert.Equal((3, 5), StoreChoice.Age(3, 5).AsAge);
        Assert.Equal(StorePriceChoice.NotOnShelf, StoreChoice.Price(StorePriceChoice.NotOnShelf).AsPrice);
        Assert.Null(StoreChoice.Theme(StoreThemeChoice.Funny).AsTag);
    }

    [Fact]
    public void SameAuthor_IgnoresLetterCase() => Assert.True(StoreFilter.SameAuthor("Aesop", "aesop"));

    [Fact]
    public void EveryBookJsonRange_IsANumberedRange()
    {
        string[] files = Directory.GetFiles(Books.RequireContentRoot(), "book.json", SearchOption.AllDirectories);
        Assert.NotEmpty(files);
        foreach (string file in files)
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file));
            Assert.True(doc.RootElement.TryGetProperty("ageMin", out JsonElement ageMin) && ageMin.ValueKind == JsonValueKind.Number, $"{file}: ageMin must be a number");
            Assert.True(doc.RootElement.TryGetProperty("ageMax", out JsonElement ageMax) && ageMax.ValueKind == JsonValueKind.Number, $"{file}: ageMax must be a number (the Age filter groups books by their exact range)");
        }
    }
}
