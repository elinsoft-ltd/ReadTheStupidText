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

    /// <summary>"Clear all".</summary>
    public StoreFilterSelection Cleared() => IsEmpty ? this : None;

    /// <summary>The count line of the All books page: "9 books" with no filter, "3 books · Kids' favourite" with one, "2 books · Kids' favourite, Bedtime" with two. The words come from the caller (the UI language).</summary>
    public string CountLine(int count, Func<int, string> booksText, Func<StoreChoice, string> nameOf) =>
        IsEmpty ? booksText(count) : booksText(count) + PartSeparator + string.Join(NameSeparator, Choices.Select(nameOf));
}
