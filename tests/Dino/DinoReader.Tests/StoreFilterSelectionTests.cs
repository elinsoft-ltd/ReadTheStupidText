using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 555: what a chip tap and an author pick leave behind, and which chips show; every branch.</summary>
public class StoreFilterSelectionTests
{
    private static StoreFilterState State(StoreAgeBand band = StoreAgeBand.All, string? author = null, bool chips = true, params StoreAgeBand[] visible) =>
        new(band, author, visible, chips, [], false);

    [Fact]
    public void TappingTheRequestedBandAgain_ChangesNothing() =>
        Assert.Null(StoreFilterSelection.SelectBand(StoreAgeBand.UpTo5, StoreAgeBand.UpTo5, State(StoreAgeBand.UpTo5)));

    [Fact]
    public void TappingAllAges_WhileAnEmptyBandIsRequested_StillClearsTheRequest()
    {
        // the requested band (6-9) holds no story, so the resolved band is All; the tap on All must not be taken for "already selected"
        StoreFilterRequest? request = StoreFilterSelection.SelectBand(StoreAgeBand.All, StoreAgeBand.From6To9, State(StoreAgeBand.All));

        Assert.Equal(new StoreFilterRequest(StoreAgeBand.All, null), request);
    }

    [Fact]
    public void ChangingBand_KeepsTheAuthorTheShownListOffers() =>
        Assert.Equal(new StoreFilterRequest(StoreAgeBand.From6To9, "Aesop"), StoreFilterSelection.SelectBand(StoreAgeBand.From6To9, StoreAgeBand.All, State(author: "Aesop")));

    [Fact]
    public void ChangingBand_DropsAnAuthorTheShownListDoesNotOffer() =>
        Assert.Equal(new StoreFilterRequest(StoreAgeBand.UpTo5, null), StoreFilterSelection.SelectBand(StoreAgeBand.UpTo5, StoreAgeBand.All, State(author: null)));

    [Fact]
    public void AuthorChoices_StartWithAnyoneThenEachAuthor()
    {
        IReadOnlyList<StoreAuthorChoice> choices = StoreFilterSelection.AuthorChoices("Anyone", ["Aesop", "Potter"], "Cancel");

        Assert.Equal([new StoreAuthorChoice("Anyone", null), new("Aesop", "Aesop"), new("Potter", "Potter")], choices);
    }

    [Fact]
    public void AuthorChoices_NumberALabelThatRepeatsAnEarlierOneOrCancel()
    {
        IReadOnlyList<StoreAuthorChoice> choices = StoreFilterSelection.AuthorChoices("Anyone", ["Anyone", "Cancel"], "Cancel");

        Assert.Equal(["Anyone", "Anyone (2)", "Cancel (2)"], choices.Select(c => c.Label).ToArray());
        Assert.Equal(["Anyone", "Cancel"], choices.Skip(1).Select(c => c.Author).ToArray());
    }

    [Fact]
    public void AuthorChoices_WithNoAuthors_OffersOnlyAnyone() =>
        Assert.Equal([new StoreAuthorChoice("Anyone", null)], StoreFilterSelection.AuthorChoices("Anyone", [], "Cancel"));

    [Fact]
    public void PickAuthor_ReturnsTheRequestForTheButton()
    {
        IReadOnlyList<StoreAuthorChoice> choices = StoreFilterSelection.AuthorChoices("Anyone", ["Aesop"], "Cancel");

        Assert.Equal(new StoreFilterRequest(StoreAgeBand.UpTo5, "Aesop"), StoreFilterSelection.PickAuthor(choices, "Aesop", StoreAgeBand.UpTo5));
        Assert.Equal(new StoreFilterRequest(StoreAgeBand.UpTo5, null), StoreFilterSelection.PickAuthor(choices, "Anyone", StoreAgeBand.UpTo5));
    }

    [Fact]
    public void PickAuthor_DismissedOrUnknown_ChangesNothing()
    {
        IReadOnlyList<StoreAuthorChoice> choices = StoreFilterSelection.AuthorChoices("Anyone", ["Aesop"], "Cancel");

        Assert.Null(StoreFilterSelection.PickAuthor(choices, null, StoreAgeBand.All));
        Assert.Null(StoreFilterSelection.PickAuthor(choices, "Cancel", StoreAgeBand.All));
    }

    [Theory]
    [InlineData(false, StoreAgeBand.All, false)] // the chips are hidden altogether
    [InlineData(false, StoreAgeBand.UpTo5, false)]
    [InlineData(true, StoreAgeBand.All, true)] // "All ages" shows whenever the chips do
    [InlineData(true, StoreAgeBand.UpTo5, true)] // a band with a story
    [InlineData(true, StoreAgeBand.From6To9, false)] // a band with none is only hidden
    public void ChipVisible_FollowsTheChipsAndTheBandsWithStories(bool chipsShown, StoreAgeBand band, bool expected) =>
        Assert.Equal(expected, StoreFilterSelection.ChipVisible(State(chips: chipsShown, visible: StoreAgeBand.UpTo5), band));

    [Fact]
    public void FilterFlags_CountOnlyAFilterInForce()
    {
        Assert.False(StoreFilterSelection.AgeFilterSet(State()));
        Assert.True(StoreFilterSelection.AgeFilterSet(State(StoreAgeBand.UpTo5)));
        Assert.False(StoreFilterSelection.AuthorFilterSet(State()));
        Assert.True(StoreFilterSelection.AuthorFilterSet(State(author: "Aesop")));
    }
}
