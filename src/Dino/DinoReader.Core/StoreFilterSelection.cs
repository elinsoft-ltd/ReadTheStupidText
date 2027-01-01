namespace DinoReader.Core;

/// <summary>
/// Slice 648 D2, D3: which filters are on, as data (the old age-band request and author picker are gone). It never changes: every tap makes a new selection, in the order the choices were switched on
/// (the chips and the count line show them in that order). The page only calls it and redraws.
/// </summary>
public sealed class StoreFilterSelection
{
    private const string NameSeparator = ", ";
    private const string PartSeparator = " · ";

    /// <summary>No filter on.</summary>
    public static StoreFilterSelection None { get; } = new([]);

    public StoreFilterSelection(IReadOnlyList<StoreChoice> choices) => Choices = choices;

    /// <summary>The choices that are on, in the order they were switched on.</summary>
    public IReadOnlyList<StoreChoice> Choices { get; }

    public bool IsEmpty => Choices.Count == 0;

    public bool IsOn(StoreChoice choice) => Choices.Contains(choice);

    /// <summary>The groups that have a choice on, in group order.</summary>
    public IEnumerable<StoreFilterGroup> Groups => Choices.Select(c => c.Group).Distinct().Order();

    /// <summary>The choices of one group that are on.</summary>
    public IReadOnlyList<StoreChoice> In(StoreFilterGroup group) => Choices.Where(c => c.Group == group).ToList();

    /// <summary>Whether any choice of the group is on (what a download counts as "age filter set", Slice 134).</summary>
    public bool Has(StoreFilterGroup group) => Choices.Any(c => c.Group == group);

    /// <summary>The selection with the choice switched on; the same selection when it already is.</summary>
    public StoreFilterSelection With(StoreChoice choice) => IsOn(choice) ? this : new([.. Choices, choice]);

    /// <summary>The selection with the choice switched off (the chip's ×); the same selection when it was not on.</summary>
    public StoreFilterSelection Without(StoreChoice choice) => IsOn(choice) ? new([.. Choices.Where(c => c != choice)]) : this;

    /// <summary>A chip tap in the sheet or the panel: off becomes on, on becomes off.</summary>
    public StoreFilterSelection Toggle(StoreChoice choice) => IsOn(choice) ? Without(choice) : With(choice);

    /// <summary>The selection with the Author filter set to <paramref name="writer"/> (one writer at a time: a pick replaces the one before), or with no Author filter when it is null.</summary>
    public StoreFilterSelection WithAuthor(string? writer)
    {
        StoreFilterSelection without = new([.. Choices.Where(c => c.Group != StoreFilterGroup.Author)]);
        return string.IsNullOrWhiteSpace(writer) ? without : without.With(StoreChoice.Author(writer));
    }

    /// <summary>The writer the Author filter is on for, else null.</summary>
    public string? Writer => In(StoreFilterGroup.Author).Select(c => c.AsAuthor).FirstOrDefault();

    /// <summary>
    /// The selection a saved or linked list of choices means today (Slice 776 part C): an old age key ("3-5", "6-8", "8-10") becomes the new age filter or filters its range overlaps, a choice the app no longer knows is left out,
    /// a choice twice is on once. Nothing saves a selection today (it belongs to the visit), so this is the one door every restored or linked choice goes through.
    /// </summary>
    public static StoreFilterSelection Restore(IEnumerable<StoreChoice> saved)
    {
        StoreFilterSelection selection = None;
        foreach (StoreChoice choice in saved.SelectMany(Current))
        {
            selection = selection.With(choice);
        }

        return selection;
    }

    /// <summary>The choice or choices of today an older choice maps to: an age range to every age filter it overlaps (none when it overlaps none), any other choice to itself.</summary>
    public static IReadOnlyList<StoreChoice> Current(StoreChoice saved)
    {
        if (saved.Group != StoreFilterGroup.Age)
        {
            return saved.Group == StoreFilterGroup.Author && string.IsNullOrWhiteSpace(saved.Key) ? [] : [saved];
        }

        if (saved.AsAge is not { } range)
        {
            return [];
        }

        return [.. StoreFilter.AgeBands.Where(band => band.Min <= range.Max && band.Max >= range.Min).Select(band => StoreChoice.Age(band.Min, band.Max))];
    }

    /// <summary>"Clear all".</summary>
    public StoreFilterSelection Cleared() => IsEmpty ? this : None;

    /// <summary>The count line of the All books page: "9 books" with no filter, "3 books · Kids' favourite" with one, "2 books · Kids' favourite, Bedtime" with two. The words come from the caller (the UI language).</summary>
    public string CountLine(int count, Func<int, string> booksText, Func<StoreChoice, string> nameOf) =>
        IsEmpty ? booksText(count) : booksText(count) + PartSeparator + string.Join(NameSeparator, Choices.Select(nameOf));
}
