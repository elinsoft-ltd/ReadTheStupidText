namespace DinoReader.Core;

/// <summary>
/// Slice 741: which iOS swipe-back gestures are off, given who holds what. Recording and a locked playlist screen hold both the edge swipe and the swipe from anywhere (iOS 26);
/// an ordinary reading page holds only the swipe from anywhere, so the edge swipe stays as the system does it. A holder giving back its hold never switches on a gesture another holder still holds.
/// </summary>
public sealed class SwipeBackHolds
{
    private bool _full;
    private object? _contentOwner;

    /// <summary>True while recording or a locked playlist screen holds both gestures.</summary>
    public void SetFull(bool held) => _full = held;

    /// <summary>The page <paramref name="owner"/> takes (or gives back) the swipe from anywhere. A page that was already replaced as holder cannot give back its successor's hold.</summary>
    public void SetContent(object owner, bool held)
    {
        if (held)
        {
            _contentOwner = owner;
        }
        else if (ReferenceEquals(_contentOwner, owner))
        {
            _contentOwner = null;
        }
    }

    /// <summary>True when the screen-edge swipe has to be off.</summary>
    public bool EdgeOff => _full;

    /// <summary>True when the swipe from anywhere has to be off.</summary>
    public bool ContentOff => _full || _contentOwner is not null;
}
