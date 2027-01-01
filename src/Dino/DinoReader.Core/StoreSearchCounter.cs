namespace DinoReader.Core;

/// <summary>
/// Slice 776 A4: the one <c>store_search</c> count of a search. The page asks once typing has stopped; the answer is the closed detail (<see cref="StoreUsage.SearchFound"/> or
/// <see cref="StoreUsage.SearchNothing"/>) made from the result alone, so no typed letter can reach a count. The same settled words are counted once, never again while they stay.
/// </summary>
public sealed class StoreSearchCounter
{
    private string? _counted;

    /// <summary>The detail to send for the settled <paramref name="typed"/> words, or null: nothing typed, or these words were already counted.</summary>
    public string? Settled(string? typed, StoreSearch.Result result)
    {
        string words = (typed ?? string.Empty).Trim();
        if (words.Length == 0)
        {
            _counted = null;
            return null;
        }

        if (string.Equals(words, _counted, StringComparison.Ordinal))
        {
            return null;
        }

        _counted = words;
        return result.IsEmpty ? StoreUsage.SearchNothing : StoreUsage.SearchFound;
    }

    /// <summary>A new search starts when the page opens again.</summary>
    public void Reset() => _counted = null;
}
