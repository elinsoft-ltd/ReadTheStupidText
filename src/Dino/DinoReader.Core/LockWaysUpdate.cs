namespace DinoReader.Core;

/// <summary>What the app knows when it asks whether the page after the update is due (Slice 826 part G).</summary>
/// <param name="FirstRunNeeded">The first-run page is still to be shown (no language chosen yet).</param>
/// <param name="SetupPending">A setup step is saved part way, or an older picker step is still pending: setup is not finished.</param>
/// <param name="TourRunning">The tour is saved part way and not done.</param>
/// <param name="WaysSaved">The family has saved its ways at least once (<c>LockWaysStore.Read()</c> is not null): a new install does this at the setup step (part F), an old install on this page or in Settings.</param>
public readonly record struct LockWaysUpdateFacts(bool FirstRunNeeded, bool SetupPending, bool TourRunning, bool WaysSaved);

/// <summary>
/// When the choose-your-ways page shows for people who already have the app (Slice 826 part G, decision "the after-update page shows when setup is finished and no ways were ever saved"). It has no "old install" mark of its own:
/// a new install that passed the setup step has saved ways, so it never meets the page; leaving the page without Continue saves nothing, so it is due again at the next unlock. Pure, so it is tested in Core.
/// </summary>
public static class LockWaysUpdateRule
{
    /// <summary>True when the page may take this unlock's place in the queue.</summary>
    public static bool IsDue(LockWaysUpdateFacts facts) => !facts.FirstRunNeeded && !facts.SetupPending && !facts.TourRunning && !facts.WaysSaved;
}
