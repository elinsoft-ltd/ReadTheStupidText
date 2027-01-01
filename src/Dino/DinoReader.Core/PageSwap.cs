namespace DinoReader.Core;

/// <summary>Why a turn's old page went away (Slice 755 9a): at once, because the new picture was there, or because the time limit was over.</summary>
public enum PageSwapReason
{
    AtOnce,
    Loaded,
    Limit,
}

/// <summary>How the card the page is drawn for compares with the one of the page on screen (Slice 755 9b).</summary>
public enum LayoutChange
{
    /// <summary>Nothing is on screen to keep, or the card changed a lot (rotation, fold, a much larger window): swap at once.</summary>
    Far,

    /// <summary>The same card size.</summary>
    Same,

    /// <summary>A small change (neither width nor height moved by more than a quarter): the old page may stay, as at a turn.</summary>
    Close,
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
    private readonly HashSet<int> _startedPictures = [];
    private readonly HashSet<int> _donePictures = [];
    private int _pictures;
    private bool _adding;
    private bool _loadedInAdd;
    private long _beganAt;
    private int _shownPage = -1;
    private bool _shownHasPicture;
    private bool _modeChanged;

    /// <summary>Whether a change of reading mode waits for the first draw that follows it.</summary>
    public bool ModeChangePending => _modeChanged;

    /// <summary>The number of the newest turn.</summary>
    public int Generation { get; private set; }

    /// <summary>Whether an old page is still being kept.</summary>
    public bool Pending => _pending;

    /// <summary>Whether a card of <paramref name="newWidth"/> x <paramref name="newHeight"/> is the same as, close to or far from the old one.</summary>
    public static LayoutChange Classify(double oldWidth, double oldHeight, double newWidth, double newHeight)
    {
        if (oldWidth <= 0 || oldHeight <= 0 || newWidth <= 0 || newHeight <= 0)
        {
            return LayoutChange.Far;
        }

        if (oldWidth == newWidth && oldHeight == newHeight)
        {
            return LayoutChange.Same;
        }

        bool close = Math.Abs(newWidth - oldWidth) <= oldWidth / 4 && Math.Abs(newHeight - oldHeight) <= oldHeight / 4;
        return close ? LayoutChange.Close : LayoutChange.Far;
    }

    /// <summary>
    /// Starts a turn to <paramref name="page"/>, or a redraw of the page on screen after a size change. True: keep the old page until <see cref="OnPicture"/> (the last picture loaded), <see cref="EndAdd"/> (every picture loaded inside the add), <see cref="OnTick"/> or
    /// <see cref="Expire"/> (the limit) ends it (only from a page with a picture to a page with one, and only when the card did not change a lot; the same page again only after a small size change).
    /// False: the old page goes at once. Either way the swap of any earlier turn is over. A kept redraw of the page whose turn is still pending
    /// keeps that turn's start time, so the hold never adds up.
    /// </summary>
    public bool Begin(int page, bool hasPicture, LayoutChange change, long nowMilliseconds, bool oldOnScreen = true)
    {
        Generation++;
        // A mode change holds until the layout it started is adopted (EndModeChange), not for any draw: the old renderer may still draw while the new one composes.
        bool near = change == LayoutChange.Close || (change == LayoutChange.Same && page != _shownPage) || _modeChanged;
        bool keep = near && hasPicture && _shownHasPicture && oldOnScreen;
        bool sameTurn = keep && _pending && page == _shownPage;
        _shownPage = page;
        _shownHasPicture = hasPicture;
        _pending = keep;
        _started = false;
        _adding = false;
        _loadedInAdd = false;
        if (!sameTurn)
        {
            _beganAt = nowMilliseconds;
        }

        return keep;
    }

    /// <summary>
    /// The reading mode changed (Slice 822): the draw of the new layout keeps the old page until the new picture is there, although the picture card changes size a lot.
    /// It holds until <see cref="EndModeChange"/> (the layout was adopted), so a relayout that is superseded or skipped, or a draw by the old renderer meanwhile, loses nothing.
    /// </summary>
    public void MarkModeChange() => _modeChanged = true;

    /// <summary>The layout that followed a mode change was adopted (or drew nothing to keep): the mark is spent, so a later rotation swaps at once again.</summary>
    public void EndModeChange() => _modeChanged = false;

    /// <summary>A new book: no page shown is remembered, so the next page is drawn at once and a book never keeps a page of the book before.</summary>
    public void Forget()
    {
        _shownPage = -1;
        _shownHasPicture = false;
        _pending = false;
        _modeChanged = false;
        Generation++;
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

        if (_started && _adding)
        {
            _loadedInAdd = true; // the answer waits for EndAdd: the old view is never removed from inside the add
            return null;
        }

        return _started ? End(PageSwapReason.Loaded) : null;
    }

    /// <summary>
    /// The new page's view, with <paramref name="pictures"/> pictures, is about to be added to the layer (Slice 755 9c). A picture may load inside the add
    /// (a file picture on iOS does); until <see cref="EndAdd"/> nothing ends the swap as loaded.
    /// </summary>
    public void StartAdd(int pictures)
    {
        _pictures = pictures;
        _startedPictures.Clear();
        _donePictures.Clear();
        _adding = true;
        _loadedInAdd = false;
    }

    /// <summary>The add has returned: <see cref="PageSwapReason.Loaded"/> when every picture went from loading to done during it, else null and the swap goes on waiting.</summary>
    public PageSwapReason? EndAdd(int generation)
    {
        if (!_pending || generation != Generation)
        {
            return null;
        }

        _adding = false;
        return _loadedInAdd ? End(PageSwapReason.Loaded) : null;
    }

    /// <summary>The <c>IsLoading</c> of picture number <paramref name="picture"/> of the new page changed. The page counts as loaded when each of its pictures was seen loading and then done.</summary>
    public PageSwapReason? OnPicture(int generation, int picture, bool isLoading)
    {
        if (!_pending || generation != Generation)
        {
            return null;
        }

        if (isLoading)
        {
            _startedPictures.Add(picture);
            return OnLoading(generation, true);
        }

        bool last = _startedPictures.Contains(picture) && _donePictures.Add(picture) && _donePictures.Count == _pictures;
        return last ? OnLoading(generation, false) : null;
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

    /// <summary>What is left of the limit for the turn on screen, never below 0: a timer armed with this ends the swap at the turn's own deadline, also after a relayout kept its start time.</summary>
    public long RemainingMilliseconds(long nowMilliseconds) => Math.Max(0, LimitMilliseconds - (nowMilliseconds - _beganAt));

    /// <summary>Whole milliseconds since the turn began.</summary>
    public long ElapsedMilliseconds(long nowMilliseconds) => nowMilliseconds - _beganAt;

    private PageSwapReason End(PageSwapReason reason)
    {
        _pending = false;
        return reason;
    }
}
