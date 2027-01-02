using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The one <see cref="UnlockQueue"/> of the app (Slice 826 part C) and what makes each step ready. <see cref="GrownUpMode.Enter"/> begins a new unlock; the gallery takes <see cref="UnlockQueueStep.NotifyAsk"/>,
/// and <see cref="UnlockQueueStep.Message"/>, the rate card takes <see cref="UnlockQueueStep.RateCard"/>. To add a step (the choose-your-ways page): return its readiness from <see cref="IsReady"/>, and let its host call <see cref="TryTake"/>.
/// </summary>
internal static class UnlockQueueHost
{
	public static UnlockQueue Queue { get; } = new();

	/// <summary>True for the one step that may show after this unlock; false for every other step, and for every later ask after the unlock's place was taken.</summary>
	public static bool TryTake(UnlockQueueStep step) => Queue.TryTake(step, IsReady);

	// A step with nothing to show yet (the choose-your-ways page has no place filled) is not ready, so it holds nothing back.
	private static bool IsReady(UnlockQueueStep step) => step switch
	{
		UnlockQueueStep.NotifyAsk => NotifyAskReady(),
		UnlockQueueStep.Message => GalleryShowing && ChangesMessageHost.IsReady(), // Slice 828: waits for the new free list
		UnlockQueueStep.RateCard => RateReminderHost.IsScheduleDue(),
		_ => false,
	};

	/// <summary>True while the gallery is the page on screen: only then does it hear an unlock, so only then can it run its steps (an unlock from the reading page or a playlist must not hold the rate card back for a step that never starts).</summary>
	public static bool GalleryShowing =>
		Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page is NavigationPage nav && nav.Navigation.NavigationStack.LastOrDefault() is GalleryPage;

	private static bool NotifyAskReady() =>
		GalleryShowing && NewBooksPushRules.UnlockSteps(NewBooksPushController.Available, NewBooksPushController.Prefs.Choice, NewBooksPushController.Prefs.OldPlayAsked, TourSession.NeverStarted).Count > 0;
}
