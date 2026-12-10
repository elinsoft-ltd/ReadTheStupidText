namespace DinoReader.Core;

/// <summary>
/// Slice 482: opening a book starts the read by itself, once per book open. One instance belongs to one open of the reading page (a new one per
/// <c>Load</c>), so a page kept alive between visits, a closed sheet, a lock or a return from the background never starts the read again.
/// The intro, demo and onboarding reads have their own start and are excluded, as is a read the grown-up already started.
/// </summary>
public sealed class AutoPlayRules
{
    private bool _claimed;

    /// <summary>True exactly once per open, when nothing else owns the start: the page just appeared, no intro, demo or onboarding read, and nothing is playing yet. Later calls are false.</summary>
    public bool TryClaim(bool introRead, bool demoRead, bool onboarding, bool alreadyStarted)
    {
        if (_claimed)
        {
            return false;
        }

        _claimed = true;
        return !introRead && !demoRead && !onboarding && !alreadyStarted;
    }
}
