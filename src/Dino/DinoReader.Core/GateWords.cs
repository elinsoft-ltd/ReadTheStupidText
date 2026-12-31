using System.Globalization;

namespace DinoReader.Core;

/// <summary>
/// The numbers the grown-up gate's question says in words (Slice 774b), and the name of each one's text. The two ranges of
/// <see cref="GateChallenge"/> do not overlap, so a word only ever stands in one place of the sentence and one form of it is enough.
/// </summary>
public static class GateWords
{
    private const string KeyPrefix = "Gate_Number";

    /// <summary>Every number a question can hold: 3 to 9, then 12 to 19.</summary>
    public static IReadOnlyList<int> Numbers { get; } =
        [.. Range(GateChallenge.MinRight, GateChallenge.MaxRight), .. Range(GateChallenge.MinLeft, GateChallenge.MaxLeft)];

    /// <summary>The name of the text that holds the word for <paramref name="number"/>.</summary>
    public static string KeyOf(int number) => KeyPrefix + number.ToString(CultureInfo.InvariantCulture);

    private static IEnumerable<int> Range(int first, int last) => Enumerable.Range(first, last - first + 1);
}
