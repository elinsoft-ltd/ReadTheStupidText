namespace DinoReader.Core;

/// <summary>
/// Slice 601: when a view's arranged width differs from the width it measured, it must be measured again, but never from inside the arrange pass (that restarts the layout from within a layout, once per tile:
/// the phone's watchdog logs show 10 s of it). The arrange only asks here; the answer is true at most once per arranged width and while no request is waiting, and the caller then posts the invalidation to the
/// dispatcher. Not thread-safe: the view calls it on the UI thread.
/// </summary>
public sealed class DeferredRemeasure
{
    private bool _waiting;
    private double _askedFor = double.NaN;
    private double _measuredAtAsk = double.NaN;

    /// <summary>True when the caller must post one measure invalidation now; false when none is needed, one is already waiting, or this width was already asked for.</summary>
    public bool ShouldPost(double arrangedWidth, double measuredWidth, bool isWindows)
    {
        if (_waiting || !ShelfOrderLayoutRules.NeedsRemeasure(arrangedWidth, measuredWidth, isWindows))
        {
            return false;
        }

        if (!double.IsNaN(_askedFor) && !ShelfOrderLayoutRules.NeedsRemeasure(arrangedWidth, _askedFor, isWindows))
        {
            return false; // the same width was already asked for and the measure did not follow it: asking again would loop
        }

        _askedFor = arrangedWidth;
        _measuredAtAsk = measuredWidth;
        _waiting = true;
        return true;
    }

    /// <summary>
    /// The view was measured at <paramref name="width"/>. A measure at the same width as when the request was made is the loop the guard stops (it stays), but a measure at another width (a recycled cell
    /// given a new size) means the earlier request no longer applies, so a later arrange at the same width may ask again.
    /// </summary>
    public void Measured(double width)
    {
        if (width != _measuredAtAsk)
        {
            _askedFor = double.NaN;
        }
    }

    /// <summary>The view was detached or reused: nothing is waiting and nothing was asked for.</summary>
    public void Reset()
    {
        _waiting = false;
        _askedFor = double.NaN;
        _measuredAtAsk = double.NaN;
    }

    /// <summary>The posted invalidation ran (or was dropped): the next arrange may ask again for another width.</summary>
    public void Posted() => _waiting = false;
}
