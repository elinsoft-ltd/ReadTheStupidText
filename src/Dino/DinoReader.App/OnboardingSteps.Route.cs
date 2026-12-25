using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>
/// A blank cream page that stands in as the root while a restart resumes the onboarding at its listen or voice step (Slice 362): the step needs the demo book from the library, which is read asynchronously, so the page appears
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

	// The book is read from the library first; behind the shared wait overlay (shown only after 500 ms) so a slow disk never leaves a bare page.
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
/// Slice 461: whether the shelf still highlights its first book with a large Play button because the intro just ended. In memory only (never saved): a restart is an ordinary shelf. Armed by
/// <see cref="OnboardingRoute"/> when setup ends on the shelf, cleared by <see cref="GalleryPage"/> when any book is opened.
/// </summary>
internal static class OnboardingShelfHighlight
{
	public static bool Pending { get; private set; }

	public static void Arm() => Pending = true;

	/// <summary>Raised when the highlight ends (any book opened, from the shelf or not), so a shelf that is still alive hides its banner without waiting for its next Appearing.</summary>
	public static event Action? Ended;

	public static void Clear()
	{
		bool wasPending = Pending;
		Pending = false;
		if (wasPending)
		{
			Ended?.Invoke();
		}
	}
}

/// <summary>
/// The path from the languages to the shelf (Slice 362, Slice 701): which screen follows which, each one a root of its own so nothing can return to an earlier step. Listen and voice need a book on the shelf; with none they are
/// passed over and setup ends in the Store, so the grown-up can choose the first book. With a book it ends on the locked shelf (Slice 418: there is no tour any more). A step that throws is reported and passed over too: onboarding never traps a person on a broken screen.
/// </summary>
internal static class OnboardingRoute
{
	/// <summary>The story languages are saved: starts the pre-made audio of every added one, then shows the listen step.</summary>
	public static void AfterLanguages(IServiceProvider services)
	{
		StartShelfAudio(services);
		_otherBookChoice = null; // a fresh run picks its book anew; listen and voice then share that one choice
		// Slice 617: the listen step may fetch or build a translation to pick its page, so it is built behind the resume page's wait overlay (shown only after 500 ms).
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
			case OnboardingStep.Listen when await DemoAsync(services) is { } found:
				ShowListen(services, found.Demo, found.Story, OnboardingListenKind.Listen);
				return;
			case OnboardingStep.Voice when await DemoAsync(services) is { } found:
				ShowVoice(services, found.Demo, found.Story);
				return;
			case OnboardingStep.Notifications when NewBooksPushController.AskDue:
				ShowNotifications(services);
				return;
			default:
				await MoveOnAsync(services, step); // no demo book on the shelf: this step and its pair have nothing to play
				return;
		}
	}

	// A step with nothing to show, or one that failed: the notification question still comes (Slice 629), then setup ends and onboarding is saved as done, so a restart never lands on a blank resume page.
	private static Task MoveOnAsync(IServiceProvider services, OnboardingStep from)
	{
		OnboardingLog($"step {from} passed over");
		return from == OnboardingStep.Notifications ? FinishSetupAsync(services) : NotificationsOrShelfAsync(services);
	}

	// Slice 629: the last step, only where push works and nothing was answered yet.
	private static Task NotificationsOrShelfAsync(IServiceProvider services)
	{
		bool due = NewBooksPushController.AskDue;
		OnboardingLog($"notifications due={due}");
		return due ? ShowStepAsync(services, OnboardingStep.Notifications) : FinishSetupAsync(services);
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
	/// Setup is over: onboarding is saved as finished. With a book on the shelf the locked shelf is the root, with no card (Slice 418, mock NO8); with none the Store is open as a grown-up, since a child's empty shelf offers nothing (Slice 701).
	/// </summary>
	private static async Task FinishSetupAsync(IServiceProvider services)
	{
		bool hasBooks = await ShelfHasBooksAsync(services);
		Finish(services);
		if (hasBooks)
		{
			OnboardingShelfHighlight.Arm(); // Slice 461: the shelf offers the first book with a large Play button until a book is opened
		}
		else
		{
			GrownUpMode mode = services.GetRequiredService<GrownUpMode>();
			mode.Enter();
			mode.SelectTab(CornerTab.Store);
		}

		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(services.GetRequiredService<GalleryPage>());
		OnboardingLog($"finish {(hasBooks ? "shelf" : "store")}");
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

	private static void ShowListen(IServiceProvider services, OnboardingDemoPage demo, Story story, OnboardingListenKind kind)
	{
		OnboardingState.Begin(kind == OnboardingListenKind.Listen ? OnboardingStep.Listen : OnboardingStep.Voice); // a restart during "That's you" resumes the voice step from its start
		var page = services.GetRequiredService<ReadingPage>();
		Func<Task> continued = kind == OnboardingListenKind.Listen ? () => ListenDoneAsync(services) : () => VoiceDoneAsync(services, tried: true);
		page.EnterOnboarding(new OnboardingListenPlan(demo, story, kind), continued);
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(page);
	}

	private static void ShowVoice(IServiceProvider services, OnboardingDemoPage demo, Story story)
	{
		OnboardingState.Begin(OnboardingStep.Voice);
		var page = new OnboardingVoicePage(services, services.GetRequiredService<IStoryLibrary>(), services.GetRequiredService<UsageCounter>());
		page.Load(demo, story);
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(page);
	}

	/// <summary>The recording is in: "That's you" (mock N7) plays the demo page with the grown-up's clips, in the same step.</summary>
	public static async Task ShowHearYourselfAsync(IServiceProvider services, OnboardingDemoPage demo)
	{
		IStoryLibrary library = services.GetRequiredService<IStoryLibrary>();
		Story? fresh = (await library.ListAsync()).FirstOrDefault(s => string.Equals(s.SourceId, demo.StoreId, StringComparison.OrdinalIgnoreCase));
		if (fresh is null)
		{
			await VoiceDoneAsync(services, tried: true);
			return;
		}

		ShowListen(services, demo, fresh, OnboardingListenKind.HearYourself);
	}

	private static Task ListenDoneAsync(IServiceProvider services)
	{
		OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Listen);
		return ShowStepAsync(services, OnboardingStep.Voice);
	}

	/// <summary>
	/// The voice step is over (Start reading on NO7, Skip this step on NO5 or NO6, or Continue without recording when the microphone is off): the try is deleted, the notification step follows where it is due, and setup ends on the locked shelf (NO8). <paramref name="tried"/>
	/// is false for a skip, so the step counts as passed over.
	/// </summary>
	public static async Task VoiceDoneAsync(IServiceProvider services, bool tried)
	{
		OnboardingUsage.StepDone(services.GetRequiredService<UsageCounter>(), OnboardingStep.Voice, tried);
		OnboardingState.Clear(); // saved as finished before the try is deleted: a kill in between opens the shelf, and the gallery deletes the leftover try
		// The grown-up leaves the voice step: exactly the clips recorded in it go now (a failure keeps the record, reports the fallback, and the gallery retries). One book's delete, well under 500 ms, so no wait overlay.
		await OnboardingTryStore.DeleteAsync(services.GetRequiredService<IStoryLibrary>());
		OnboardingLog($"voice done tried={tried}");
		await NotificationsOrShelfAsync(services);
	}

	/// <summary>An abandoned try (the setup was left on the voice step or killed, or an earlier delete failed) is deleted at every onboarding step and every gallery appearing, unless onboarding is on the voice step. Nothing happens without a record.</summary>
	public static Task DeleteAbandonedTryAsync(IServiceProvider services) =>
		OnboardingTryStore.DeleteAbandonedAsync(services.GetRequiredService<IStoryLibrary>());

	/// <summary>Setup is over (Slice 418): onboarding is finished, later launches open on the shelf.</summary>
	public static void Finish(IServiceProvider services)
	{
		OnboardingState.Clear();
		_otherBookChoice = null;
		OnboardingUsage.Finished(services.GetRequiredService<UsageCounter>());
	}

	private static async Task<(OnboardingDemoPage Demo, Story Story)?> DemoAsync(IServiceProvider services)
	{
		IReadOnlyList<Story> shelf = await services.GetRequiredService<IStoryLibrary>().ListAsync();
		// Slice 617: a choice the listen step kept stays the choice, so a free book that lands on the shelf later never switches the voice step to another book.
		OnboardingDemoPage? demo = _otherBookChoice is null ? OnboardingDemo.Pick(shelf.Select(s => s.SourceId)) : null;
		Story? story = demo is null ? null : shelf.FirstOrDefault(s => string.Equals(s.SourceId, demo.StoreId, StringComparison.OrdinalIgnoreCase));
		if (demo is null)
		{
			(demo, story) = await OtherBookDemoAsync(services, shelf); // Slice 617: none of the four free books is on the shelf, so another shelf book supplies the page
			OnboardingLog(demo is null ? "demo none" : $"demo other book page {demo.Page} speaker {demo.Character}");
		}

		return demo is null || story is null || story.Pages.Count <= demo.PageIndex ? null : (demo, story);
	}

	// The choice made by the listen step, kept so the voice step records the same book, page and character (the shelf or the first pick may change in between). Cleared when onboarding ends.
	private static OnboardingDemoPage? _otherBookChoice;

	// The grown-up's first ticked book (else the first book on the shelf with a store id) when it is not a demo book: its first page with speaking characters is the demo page.
	// The page is chosen on the book as the voice step records it (the main language's words), and only when that step finds a line to record there; the work runs off the UI thread.
	private static async Task<(OnboardingDemoPage? Demo, Story? Story)> OtherBookDemoAsync(IServiceProvider services, IReadOnlyList<Story> shelf)
	{
		OnboardingDemoPage? kept = _otherBookChoice;
		Story? story = kept is not null
			? shelf.FirstOrDefault(s => string.Equals(s.SourceId, kept.StoreId, StringComparison.OrdinalIgnoreCase))
			: PickOtherBook(shelf);
		if (story is null)
		{
			return (null, null);
		}

		OnboardingDemoPage? demo = kept ?? await Task.Run(() => RecordableDemoAsync(services, story));
		_otherBookChoice = demo;
		return (demo, story);
	}

	private static Story? PickOtherBook(IReadOnlyList<Story> shelf)
	{
		string? firstPick = FirstBooksGate.FirstPick;
		return shelf.FirstOrDefault(s => s.SourceId is not null && string.Equals(s.SourceId, firstPick, StringComparison.OrdinalIgnoreCase))
			?? shelf.FirstOrDefault(s => s.SourceId is not null);
	}

	private static async Task<OnboardingDemoPage?> RecordableDemoAsync(IServiceProvider services, Story story)
	{
		string language = StoryLanguages.Current().Main;
		RecordBook source = RecordSplitBook.Of(story);
		RecordBook book = await RecordBooks.InAsync(services, story, source, language, CancellationToken.None) ?? source;
		OnboardingDemoPage? demo = FirstBooksDemo.PageFor(story.SourceId!, book);
		if (demo is null)
		{
			return null;
		}

		RecordBook page = book with { Sentences = [.. book.Sentences.Where(s => s.Page == demo.PageIndex).Select(s => s with { Parts = null })] };
		var choice = new RecordChoice(RecordMode.PerCharacter, new HashSet<string> { demo.Character });
		return OnboardingDemo.LinesOf(RecordCard.Pieces(story, page, choice, language), demo).Count == 0 ? null : demo;
	}
}
