namespace DinoReader.Core;

/// <summary>Why a turn's old page went away (Slice 755 9a): at once, because the new picture was there, or because the time limit was over.</summary>
public enum PageSwapReason
{
    AtOnce,
    Loaded,
    Limit,
}

/// <summary>
/// The rules of a page turn that keeps the old page on screen until the new picture is there (Slice 755 9a). Pure: the caller
/// reads the clock and applies the answers to views. A turn gets a generation number; an event that carries an earlier one does nothing.
/// </summary>
public sealed class PageSwap
{
    /// <summary>A slow or broken picture never holds the old page longer than this.</summary>
    public const long LimitMilliseconds = 300;

    private bool _pending;
    private bool _started;
    private long _beganAt;
    private int _shownPage = -1;
    private bool _shownHasPicture;

    /// <summary>The number of the newest turn.</summary>
    public int Generation { get; private set; }

    /// <summary>Whether an old page is still being kept.</summary>
    public bool Pending => _pending;

    /// <summary>
    /// Starts a turn to <paramref name="page"/>. True: keep the old page until <see cref="OnLoading"/> or <see cref="OnTick"/> ends it
    /// (only from a page with a picture to another page with one, in the same layout, never for a redraw of the same page).
    /// False: the old page goes at once. Either way the swap of any earlier turn is over.
    /// </summary>
    public bool Begin(int page, bool hasPicture, bool sameLayout, long nowMilliseconds)
    {
        Generation++;
        bool keep = sameLayout && hasPicture && _shownHasPicture && page != _shownPage;
        _shownPage = page;
        _shownHasPicture = hasPicture;
        _pending = keep;
        _started = false;
        _beganAt = nowMilliseconds;
        return keep;
    }

    /// <summary>
    /// The new picture's <c>IsLoading</c> changed. Loaded or failed means it went from true to false after it was seen true;
    /// false before it was ever true is "not started", never "loaded".
    /// </summary>
    public PageSwapReason? OnLoading(int generation, bool isLoading)
    {
        if (!_pending || generation != Generation)
        {
            return null;
        }

        if (isLoading)
        {
            _started = true;
            return null;
        }

        return _started ? End(PageSwapReason.Loaded) : null;
    }

    /// <summary>The clock ticked: after <see cref="LimitMilliseconds"/> without the picture the swap happens anyway.</summary>
    public PageSwapReason? OnTick(int generation, long nowMilliseconds)
    {
        if (!_pending || generation != Generation || nowMilliseconds - _beganAt < LimitMilliseconds)
        {
            return null;
        }

        return End(PageSwapReason.Limit);
    }

    /// <summary>The caller's own timer for the limit fired (it is the clock, so a timer a few milliseconds early still ends the swap).</summary>
    public PageSwapReason? Expire(int generation) =>
        !_pending || generation != Generation ? null : End(PageSwapReason.Limit);

    /// <summary>A new layout, theme or renderer, or leaving the page: the swap is over now and a late event does nothing. The page shown stays known.</summary>
    public bool Finish()
    {
        bool was = _pending;
        _pending = false;
        Generation++;
        return was;
    }

    /// <summary>Whole milliseconds since the turn began.</summary>
    public long ElapsedMilliseconds(long nowMilliseconds) => nowMilliseconds - _beganAt;

    private PageSwapReason End(PageSwapReason reason)
    {
        _pending = false;
        return reason;
    }
}
