using System.Globalization;

namespace DinoReader.Core;

/// <summary>The result of an answer to the grown-up gate's question.</summary>
public enum GateOutcome
{
    Passed,
    WrongRerolled,
}

/// <summary>
/// The addition behind the grown-up gate (Slices 803 and 807): two numbers from 9 to 41, the larger at least 12, that add up to
/// 50 at most and whose last digits add up to 10 or more, so a young child cannot answer it. A wrong answer rolls another
/// question, never the pair just asked (in either order), so a child cannot grind through guesses on one question.
/// </summary>
public sealed class GateChallenge
{
    public const int MinNumber = 9;
    public const int MaxNumber = 41;
    public const int MaxAnswer = 50;

    private const int MinLargerNumber = 12;
    private const int Ten = 10;
    private const char LeftToRightOverride = '\u202D';
    private const char PopDirection = '\u202C';
    private const char NoBreakSpace = '\u00A0';

    // Every pair once, the smaller number first; which of the two stands on the left is drawn with the pair.
    private static readonly (int Small, int Large)[] Pairs = [.. CarryPairs()];

    private readonly Random _random;
    private int _pair;
    private bool _largeFirst;

    public GateChallenge(Random? random = null)
    {
        _random = random ?? Random.Shared;
        Ask(_random.Next(Pairs.Length));
    }

    public int Left => _largeFirst ? Pairs[_pair].Large : Pairs[_pair].Small;

    public int Right => _largeFirst ? Pairs[_pair].Small : Pairs[_pair].Large;

    public int Answer => Left + Right;

    /// <summary>
    /// The sum as it is shown, "17 + 26 = ?" in the language's ten <paramref name="digits"/>: never broken over two lines, and forced left to right, because the
    /// digits of Arabic (bidi class AN) would otherwise swap the two numbers even in a left-to-right line.
    /// </summary>
    public static string SumText(int left, int right, string digits)
    {
        string sum = string.Create(CultureInfo.InvariantCulture, $"{left} + {right} = ?").Replace(' ', NoBreakSpace);
        return LeftToRightOverride + NativeDigits.Shown(sum, digits) + PopDirection;
    }

    public GateOutcome Submit(int answer)
    {
        if (answer == Answer)
        {
            return GateOutcome.Passed;
        }

        RollAnother();
        return GateOutcome.WrongRerolled;
    }

    // One of the other pairs: the number drawn skips over the current one, so the same pair never comes twice in a row.
    private void RollAnother()
    {
        int drawn = _random.Next(Pairs.Length - 1);
        Ask(drawn < _pair ? drawn : drawn + 1);
    }

    private void Ask(int pair)
    {
        _pair = pair;
        _largeFirst = _random.Next(2) == 1;
    }

    private static IEnumerable<(int Small, int Large)> CarryPairs() =>
        from small in Enumerable.Range(MinNumber, MaxNumber - MinNumber + 1)
        from large in Enumerable.Range(small, MaxNumber - small + 1)
        where large >= MinLargerNumber && small + large <= MaxAnswer && (small % Ten) + (large % Ten) >= Ten
        select (small, large);
}
