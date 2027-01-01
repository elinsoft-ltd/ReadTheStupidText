namespace DinoReader.Core;

/// <summary>
/// How often one book may be asked for its packs again. A page appears again after every sheet that covered it, so an automatic ask is held for <paramref name="window"/>;
/// a person's tap (a retry badge, a cover, a language pick) is never held (Slice 801).
/// </summary>
public sealed class BookAskThrottle(TimeSpan window)
{
    private readonly Dictionary<string, DateTimeOffset> _lastAsked = [];
    private readonly Lock _gate = new();

    public bool Allows(string bookId, DateTimeOffset now, bool byPerson)
    {
        lock (_gate)
        {
            if (!byPerson && _lastAsked.TryGetValue(bookId, out DateTimeOffset last) && now - last < window)
            {
                return false;
            }

            _lastAsked[bookId] = now;
            return true;
        }
    }
}
