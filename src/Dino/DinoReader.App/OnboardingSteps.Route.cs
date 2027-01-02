using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>
/// A blank cream page that stands in as the root while the listen or voice step is made ready, also after a restart (Slice 362): the step's page and picture are copied out of the app first (Slice 701), so this page appears
/// first and the route replaces it as soon as it is on screen.
/// </summary>
internal sealed class OnboardingResumePage : ContentPage
{
	private readonly IServiceProvider _services;
	private readonly OnboardingStep _step;
	private readonly WaitOverlay _waitOverlay = DinoWait.OverPage();
	private readonly WaitController _wait;
	private bool _started;

	public OnboardingResumePage(IServiceProvider services, OnboardingStep step)
	{
		_services = services;
		_step = step;
		NavigationPage.SetHasNavigationBar(this, false);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		AutomationId = "OnboardingResume";
		_wait = new WaitController(_waitOverlay);
		Content = new Grid { Children = { _waitOverlay } };
	}

	/// <summary>Slice 701: no setup page goes back.</summary>
	protected override bool OnBackButtonPressed() => true;

	// The step is made ready first; behind the shared wait overlay (shown only after 500 ms) so a slow disk never leaves a bare page.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (!_started)
		{
			_started = true;
			_ = _wait.RunAsync(WaitStage.GettingFile, AppResources.Wait_GettingBook, canCancel: false, async _ =>
			{
				await OnboardingRoute.ShowStepAsync(_services, _step);
				return true;
			});
		}
	}
}

/// <summary>
/// The path from the languages to the shelf (Slice 362, Slice 701): which screen follows which, each one a root of its own so nothing can return to an earlier step. Listen and voice always show: they play the one page that ships in the app.
/// Setup ends in the Store, unlocked, where the five-step tour begins (Slice 701 part D); only when the tour is already done does it end as before: the locked shelf, or the Store when the shelf holds no book. A step that throws is reported and passed over too: onboarding never traps a person on a broken screen.
/// </summary>
internal static class OnboardingRoute
{
	/// <summary>The story languages are saved: starts the pre-made audio of every added one, then shows the listen step.</summary>
	public static void AfterLanguages(IServiceProvider services)
	{
		StartShelfAudio(services);
		// The bundled page is copied out of the app behind the resume page's wait overlay (shown only after 500 ms).
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(new OnboardingResumePage(services, OnboardingStep.Listen));
	}

	// Every added language starts its book audio at once, on any network (Slice 360, Decision 3: no question).
	private static void StartShelfAudio(IServiceProvider services)
	{
		ShelfAudioPacks shelf = services.GetRequiredService<ShelfAudioPacks>();
		foreach (string language in StoryLanguages.Current().Sides)
		{
			shelf.Start(language);
		}
	}

	/// <summary>Shows <paramref name="step"/> as the window's root, or the next one when it has nothing to show.</summary>
	public static async Task ShowStepAsync(IServiceProvider services, OnboardingStep step)
	{
		OnboardingState.Begin(step); // saved before any async read, so a kill while the library loads still resumes at this step
		try
		{
			await DeleteAbandonedTryAsync(services);
			await ShowCoreAsync(services, step);
		}
		catch (Exception ex)
		{
			// no-fallback: a step that cannot be built is passed over so the grown-up is never stuck; the failure is logged
			Debug.WriteLine($"Dino Reader could not show onboarding step {step}: {ex}");
			await MoveOnAsync(services, step);
		}
	}

	private static async Task ShowCoreAsync(IServiceProvider services, OnboardingStep step)
	{
		switch (step)
		{
			case OnboardingStep.Listen:
				ShowListen(services, await OnboardingSampleFiles.LoadAsync(), await OnboardingSampleFiles.PictureAsync());
				return;
			case OnboardingStep.Voice:
				ShowVoice(services, await OnboardingSampleFiles.LoadAsync(), await OnboardingSampleFiles.PictureAsync());
				return;
			case OnboardingStep.Lock:
				ShowLock(services);
				return;
			case OnboardingStep.Notifications when NewBooksPushController.AskDue:
				ShowNotifications(services);
				return;
			default:
				await MoveOnAsync(services, step);
				return;
		}
	}

	// A step with nothing to show, or one that failed: the next one still comes (the lock step, Slice 826, then the notification question, Slice 629), then setup ends and onboarding is saved as done, so a restart never lands on a blank resume page.
	// A lock step that cannot be built is passed over like the others: the lock then stays the hold and the sum, and nothing is saved.
	private static Task MoveOnAsync(IServiceProvider services, OnboardingStep from)
	{
		OnboardingLog($"step {from} passed over");
		return from switch
		{
			OnboardingStep.Notifications => FinishSetupAsync(services),
			OnboardingStep.Lock => NotificationsOrShelfAsync(services),
			_ => ShowStepAsync(services, OnboardingStep.Lock),
		};
	}

	// Slice 629: the last step, only where push works and nothing was answered yet (after the lock step, Slice 826).
	private static Task NotificationsOrShelfAsync(IServiceProvider services)
	{
		bool due = NewBooksPushController.AskDue;
		OnboardingLog($"notifications due={due}");
		return due ? ShowStepAsync(services, OnboardingStep.Notifications) : FinishSetupAsync(services);
	}

	private static void ShowLock(IServiceProvider services)
	{
		var page = new OnboardingLockPage(services, () => LockDoneAsync(services));
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(page);
	}

	// Slice 826 F: Continue saved the ways; the step is counted and the notification question follows where it is due.
	private static Task LockDoneAsync(IServiceProvider services)
	{
		OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Lock);
		OnboardingLog("lock done");
		return NotificationsOrShelfAsync(services);
	}

	private static void ShowNotifications(IServiceProvider services)
	{
		var page = new OnboardingNotifyPage(services.GetRequiredService<StoreClient>(), services.GetRequiredService<ExternalActivityGuard>(), services.GetRequiredService<UsageCounter>(), onboarding: true, _ =>
		{
			OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Notifications);
			return FinishSetupAsync(services);
		});
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(page);
	}

	/// <summary>
	/// Setup is over: onboarding is saved as finished and the tour begins (Slice 701 part D1): the Store is open as a grown-up, with T1 on the "Free books" row. A tour that is already done (a test build, or a saved tour that
	/// ended) ends setup as before: the locked shelf with a book on it, the Store with none.
	/// </summary>
	private static async Task FinishSetupAsync(IServiceProvider services)
	{
		bool hasBooks = await ShelfHasBooksAsync(services);
		Finish(services);
		bool tour = TourSession.BeginAfterSetup();
		if (tour || !hasBooks)
		{
			GrownUpMode mode = services.GetRequiredService<GrownUpMode>();
			mode.Enter();
			mode.SelectTab(CornerTab.Store);
		}

		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(services.GetRequiredService<GalleryPage>());
		OnboardingLog($"finish {(tour ? "tour" : hasBooks ? "shelf" : "store")}");
	}

	private static async Task<bool> ShelfHasBooksAsync(IServiceProvider services)
	{
		try
		{
			return (await services.GetRequiredService<IStoryLibrary>().ListAsync()).Count > 0;
		}
		catch (Exception ex)
		{
			// no-fallback: an unreadable shelf opens as the locked shelf, which reports the failed read itself; setup still ends
			Debug.WriteLine($"Dino Reader could not read the shelf at the end of setup: {ex}");
			return true;
		}
	}

	private static void OnboardingLog(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Onboarding] route {line}"); // the onboarding flows' expect-log markers (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader onboarding route {line}");
	}

	private static void ShowListen(IServiceProvider services, OnboardingSample sample, string picturePath)
	{
		var page = new OnboardingListenPage(sample, picturePath, services.GetRequiredService<IRecordingPlayer>(), services.GetRequiredService<UsageCounter>(), [.. StoryLanguages.Current().All], () => ListenDoneAsync(services));
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(page);
	}

	private static void ShowVoice(IServiceProvider services, OnboardingSample sample, string picturePath)
	{
		OnboardingVoicePage.DeleteTry(); // a try a killed app left here
		var page = new OnboardingVoicePage(sample, picturePath, services.GetRequiredService<IMicRecorder>(), StoryLanguages.Current().Main, tried => VoiceDoneAsync(services, tried));
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(page);
	}

	private static Task ListenDoneAsync(IServiceProvider services)
	{
		OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Listen);
		return ShowStepAsync(services, OnboardingStep.Voice);
	}

	/// <summary>
	/// The voice step is over (Stop after a recording, Skip, or a refused microphone): the try is deleted, the lock step follows (Slice 826), then the notification step where it is due, and setup ends. <paramref name="tried"/>
	/// is false when nothing was recorded, so the step counts as passed over.
	/// </summary>
	public static async Task VoiceDoneAsync(IServiceProvider services, bool tried)
	{
		OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Voice, tried);
		OnboardingState.Begin(OnboardingStep.Lock); // saved as the lock step before the try is deleted: a kill in between resumes at the lock step (it used to open the shelf), which deletes the leftover try
		OnboardingVoicePage.DeleteTry(); // the recording goes now; a failure is reported and the lock step tries again
		await OnboardingTryStore.DeleteAsync(services.GetRequiredService<IStoryLibrary>());
		OnboardingLog($"voice done tried={tried}");
		await ShowStepAsync(services, OnboardingStep.Lock);
	}

	/// <summary>An abandoned try (the setup was left on the voice step or killed, or an earlier delete failed) is deleted at every onboarding step and every gallery appearing, unless onboarding is on the voice step. Nothing happens without a try.</summary>
	public static Task DeleteAbandonedTryAsync(IServiceProvider services)
	{
		if (OnboardingState.Step != OnboardingStep.Voice)
		{
			OnboardingVoicePage.DeleteTry();
		}

		return OnboardingTryStore.DeleteAbandonedAsync(services.GetRequiredService<IStoryLibrary>());
	}

	/// <summary>Setup is over (Slice 418): onboarding is finished, later launches open on the shelf.</summary>
	public static void Finish(IServiceProvider services)
	{
		OnboardingState.Clear();
		OnboardingUsage.Finished(services.GetRequiredService<UsageCounter>());
	}
}
