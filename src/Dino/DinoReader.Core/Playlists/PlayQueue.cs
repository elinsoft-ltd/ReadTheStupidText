namespace DinoReader.Core.Playlists;

/// <summary>
/// Slice 598 item 1: the order a playing playlist moves through. Built from the books that will play now (<see cref="PlaylistRules.PlayableIds"/>): the first, the next, the previous and the end. A book that
/// fails to load is skipped (<see cref="Skip"/>); a playlist with nothing playable never starts. "Story n of m" counts only the books that will play (decision 18). After the last book the queue is over
/// (<see cref="Next"/> is null): there is no wrap to the first (decision 17).
/// </summary>
public sealed class PlayQueue
{
    private readonly List<string> _ids;
    private readonly HashSet<string> _failed = [];
    private int _index = -1;

    public PlayQueue(IEnumerable<string> playableIds)
    {
        _ids = [.. playableIds.Distinct()];
    }

    /// <summary>How many books the queue holds (m in "story n of m"); a book that failed to load still counts.</summary>
    public int Count => _ids.Count;

    public bool NothingToPlay => _ids.Count == 0;

    /// <summary>The 1-based place of the current book, 0 before <see cref="Start"/>.</summary>
    public int Position => _index < 0 ? 0 : _index + 1;

    public string? Current => _index >= 0 && _index < _ids.Count ? _ids[_index] : null;

    public bool IsOver { get; private set; }

    /// <summary>Goes to the first book that has not failed; null when there is none (nothing playable, or all failed).</summary>
    public string? Start()
    {
        _index = -1;
        IsOver = false;
        return Move(+1);
    }

    /// <summary>Goes to the next book that has not failed; null after the last one (the queue is then over, <see cref="Current"/> stays on the last book).</summary>
    public string? Next() => Move(+1);

    /// <summary>Goes to the previous book that has not failed; null when there is none before the current one (the current one stays).</summary>
    public string? Previous() => Move(-1);

    /// <summary>The current book could not be read: it is skipped from now on.</summary>
    public void Skip(string id) => _failed.Add(id);

    /// <summary>Puts the queue back on <paramref name="id"/> after a move found nothing that opens, so the place shown is the book still on screen.</summary>
    public void GoTo(string id)
    {
        int at = _ids.IndexOf(id);
        if (at >= 0)
        {
            _index = at;
        }
    }

    /// <summary>True when every book of the queue failed, so a full round found nothing playable and the playlist stops.</summary>
    public bool AllFailed => _ids.Count > 0 && _ids.All(_failed.Contains);

    public bool HasNext
    {
        get
        {
            for (int i = _index + 1; i < _ids.Count; i++)
            {
                if (!_failed.Contains(_ids[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>True when an earlier book that is not skipped exists (the lock screen's "previous story").</summary>
    public bool HasPrevious
    {
        get
        {
            for (int i = _index - 1; i >= 0; i--)
            {
                if (!_failed.Contains(_ids[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }

    private string? Move(int step)
    {
        for (int i = _index + step; i >= 0 && i < _ids.Count; i += step)
        {
            if (!_failed.Contains(_ids[i]))
            {
                _index = i;
                return _ids[i];
            }
        }

        if (step > 0 && _index >= 0)
        {
            IsOver = true;
        }

        return null;
    }
}
