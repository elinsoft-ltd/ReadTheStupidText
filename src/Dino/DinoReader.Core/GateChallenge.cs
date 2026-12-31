namespace DinoReader.Core;

/// <summary>The result of an answer to the grown-up gate's question.</summary>
public enum GateOutcome
{
    Passed,
    WrongRerolled,
}

/// <summary>
/// The multiplication behind the grown-up gate (Slice 774b): a number from 12 to 19 times one from 3 to 9. A wrong
/// answer rolls another question, never the one just asked, so a child cannot grind through guesses on one question.
/// </summary>
public sealed class GateChallenge
{
    public const int MinLeft = 12;
    public const int MaxLeft = 19;
    public const int MinRight = 3;
    public const int MaxRight = 9;

    private const int RightCount = MaxRight - MinRight + 1;
    private const int QuestionCount = (MaxLeft - MinLeft + 1) * RightCount;

    private readonly Random _random;
    private int _question;

    public GateChallenge(Random? random = null)
    {
        _random = random ?? Random.Shared;
        _question = _random.Next(QuestionCount);
    }

    public int Left => MinLeft + _question / RightCount;

    public int Right => MinRight + _question % RightCount;

    public int Answer => Left * Right;

    public GateOutcome Submit(int answer)
    {
        if (answer == Answer)
        {
            return GateOutcome.Passed;
        }

        RollAnother();
        return GateOutcome.WrongRerolled;
    }

    // One of the other questions: the number drawn skips over the current one, so the same question never comes twice in a row.
    private void RollAnother()
    {
        int drawn = _random.Next(QuestionCount - 1);
        _question = drawn < _question ? drawn : drawn + 1;
    }
}
