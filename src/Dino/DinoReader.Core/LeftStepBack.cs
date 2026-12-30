namespace DinoReader.Core;

/// <summary>
/// Slice 769 A7. While a story plays, a Left goes back one sentence and restarts the read there; the read then
/// moves on one sentence before the next press, so presses a second or so apart only undid the read's own step
/// and page 1 never showed. A Left pressed within <see cref="WindowMilliseconds"/> of the previous one steps back
/// from where that previous Left landed. Pure: the time is passed in. The caller drops the memory with
/// <see cref="Clear"/> (Next) and gives a <c>readToken</c> that changes whenever a read starts in any other way,
/// which also drops it.
/// </summary>
public sealed class LeftStepBack
{
    /// <summary>How long after a Left the next one still counts as a continuation of it.</summary>
    public const long WindowMilliseconds = 3000;

    private int _landed = -1;
    private long _atMilliseconds;
    private int _readToken;

    /// <summary>The sentence a Left steps back from: the previous landing when this press continues it, else the current sentence.</summary>
    public int StartFrom(int currentSentence, long nowMilliseconds, bool playingOrLoading, int readToken)
    {
        bool continues = playingOrLoading && _landed >= 0 && readToken == _readToken
            && nowMilliseconds >= _atMilliseconds && nowMilliseconds - _atMilliseconds <= WindowMilliseconds;
        if (!continues)
        {
            Clear();
            return currentSentence;
        }

        return currentSentence >= _landed ? _landed : currentSentence;
    }

    /// <summary>Remember where a Left that restarted the read landed; <paramref name="readToken"/> is the token the read it starts will carry.</summary>
    public void Landed(int targetSentence, long nowMilliseconds, int readToken)
    {
        _landed = targetSentence;
        _atMilliseconds = nowMilliseconds;
        _readToken = readToken;
    }

    /// <summary>Forget the last Left.</summary>
    public void Clear() => _landed = -1;
}
