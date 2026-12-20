using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 D2, D3: the selection as data (what a chip tap, the × and "Clear all" leave behind) and the count line's text.
public class StoreFilterSelectionTests
{
    private static readonly StoreChoice New = StoreChoice.Highlight(StoreTag.New);
    private static readonly StoreChoice Kids = StoreChoice.Highlight(StoreTag.KidsFavourite);
    private static readonly StoreChoice Bedtime = StoreChoice.Theme(StoreThemeChoice.Bedtime);

    private static string Books(int n) => n == 1 ? "1 book" : n + " books";

    private static string Name(StoreChoice choice) => choice.Key switch
    {
        nameof(StoreTag.KidsFavourite) => "Kids' favourite",
        _ => choice.Key,
    };

    [Fact]
    public void ANewSelection_IsEmpty()
    {
        Assert.True(StoreFilterSelection.None.IsEmpty);
        Assert.Empty(StoreFilterSelection.None.Groups);
    }

    [Fact]
    public void AddingAChoice_KeepsTheOrderTheyWereSwitchedOn()
    {
        StoreFilterSelection selection = StoreFilterSelection.None.With(Kids).With(Bedtime).With(New);
        Assert.Equal([Kids, Bedtime, New], selection.Choices);
        Assert.Equal([StoreFilterGroup.Highlights, StoreFilterGroup.Themes], selection.Groups);
    }

    [Fact]
    public void AddingAChoiceThatIsOn_ChangesNothing()
    {
        StoreFilterSelection selection = StoreFilterSelection.None.With(Kids);
        Assert.Same(selection, selection.With(Kids));
    }

    [Fact]
    public void Toggle_SwitchesAChoiceOnThenOff()
    {
        StoreFilterSelection on = StoreFilterSelection.None.Toggle(Kids);
        Assert.True(on.IsOn(Kids));
        Assert.True(on.Toggle(Kids).IsEmpty);
    }

    [Fact]
    public void TheCross_RemovesOnlyThatChoice()
    {
        StoreFilterSelection two = StoreFilterSelection.None.With(Kids).With(Bedtime);
        Assert.Equal([Bedtime], two.Without(Kids).Choices);
        Assert.Same(two, two.Without(New));
    }

    [Fact]
    public void ClearAll_EmptiesTheSelection()
    {
        Assert.True(StoreFilterSelection.None.With(Kids).With(Bedtime).Cleared().IsEmpty);
    }

    [Fact]
    public void Has_SaysWhichGroupsAreOn()
    {
        StoreFilterSelection selection = StoreFilterSelection.None.With(StoreChoice.Age(3, 5));
        Assert.True(selection.Has(StoreFilterGroup.Age));
        Assert.False(selection.Has(StoreFilterGroup.Price));
    }

    [Fact]
    public void TheCountLine_WithNoFilter_IsJustTheCount() =>
        Assert.Equal("9 books", StoreFilterSelection.None.CountLine(9, Books, Name));

    [Fact]
    public void TheCountLine_WithOneFilter_NamesIt() =>
        Assert.Equal("3 books · Kids' favourite", StoreFilterSelection.None.With(Kids).CountLine(3, Books, Name));

    [Fact]
    public void TheCountLine_WithTwoFilters_JoinsTheNamesWithAComma() =>
        Assert.Equal("2 books · Kids' favourite, Bedtime", StoreFilterSelection.None.With(Kids).With(Bedtime).CountLine(2, Books, Name));

    [Fact]
    public void TheCountLine_OfOneBook_UsesTheSingular() =>
        Assert.Equal("1 book · Kids' favourite", StoreFilterSelection.None.With(Kids).CountLine(1, Books, Name));
}
