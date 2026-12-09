namespace DinoReader.Core;

/// <summary>The band and author the grown-up asked for (not what the list resolved to): what a chip tap or an author pick leaves behind (Slice 394).</summary>
public sealed record StoreFilterRequest(StoreAgeBand Band, string? Author);

/// <summary>One button of the author sheet: the text it shows (unique among the buttons) and the author it picks (null for "Anyone").</summary>
public sealed record StoreAuthorChoice(string Label, string? Author);

/// <summary>
/// Slice 555: what a tap on the store's age chips or its author row does, as data in and data out (the page only calls it and redraws). The filter itself is <see cref="StoreFilter"/>;
/// this is the request each tap leaves behind and which chips and buttons show.
/// </summary>
public static class StoreFilterSelection
{
    /// <summary>
    /// The request a chip tap leaves, or null when it changes nothing. The tap is compared with the <em>requested</em> band, not the resolved one: tapping "All ages" while a requested band is empty must still clear the request.
    /// The shown author is kept only when the shown list offers it (<see cref="StoreFilterState.Author"/>); one it does not offer is dropped for good (Slice 394 decision).
    /// </summary>
    public static StoreFilterRequest? SelectBand(StoreAgeBand tapped, StoreAgeBand requested, StoreFilterState shown) =>
        tapped == requested ? null : new StoreFilterRequest(tapped, shown.Author);

    /// <summary>The author sheet's buttons: "Anyone" first, then each author of the band, a label that repeats an earlier one (or the Cancel text) getting a number (<see cref="ChoiceLabels.Unique"/>).</summary>
    public static IReadOnlyList<StoreAuthorChoice> AuthorChoices(string anyoneLabel, IEnumerable<string> authorsInBand, string cancelLabel)
    {
        var choices = new List<StoreAuthorChoice> { new(anyoneLabel, null) };
        foreach (string author in authorsInBand)
        {
            choices.Add(new StoreAuthorChoice(ChoiceLabels.Unique(author, choices.Select(c => c.Label).ToList(), cancelLabel), author));
        }

        return choices;
    }

    /// <summary>The request after the sheet closed with <paramref name="picked"/> (a button's label), or null when it was dismissed or names no button (nothing changes). "Anyone" clears the author.</summary>
    public static StoreFilterRequest? PickAuthor(IReadOnlyList<StoreAuthorChoice> choices, string? picked, StoreAgeBand requestedBand)
    {
        if (picked is null || choices.FirstOrDefault(c => c.Label == picked) is not { } choice)
        {
            return null;
        }

        return new StoreFilterRequest(requestedBand, choice.Author);
    }

    /// <summary>Whether the chip of <paramref name="band"/> shows: only while the chips show at all (two bands have a story), "All ages" always then, a band only if it has a story.</summary>
    public static bool ChipVisible(StoreFilterState state, StoreAgeBand band) =>
        state.ChipsShown && (band == StoreAgeBand.All || state.VisibleBands.Contains(band));

    /// <summary>True when the age chips narrow the list (a band other than "All ages" is in force): what a download counts as "age filter set" (Slice 134).</summary>
    public static bool AgeFilterSet(StoreFilterState state) => state.Band != StoreAgeBand.All;

    /// <summary>True when an author is in force: what a download counts as "author filter set" (Slice 134).</summary>
    public static bool AuthorFilterSet(StoreFilterState state) => state.Author is not null;
}
