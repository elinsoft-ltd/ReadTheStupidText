using System.Diagnostics;
using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;
using Sirous.Reading.Mobile.Shared.Waiting;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>
/// The reading screen (Slice 62): the story in picture or text mode, the spoken sentence marked,
/// the page turning by itself as reading reaches it (Decision 80) until the child swipes away, and
/// a tap on a sentence reading from there. <see cref="ReadingSession"/> does the reading; the
/// <see cref="PageFollower"/> decides which page is shown.
/// </summary>
public partial class ReadingPage : ContentPage, IDinoKeyTarget
{
	private const double LanguageButtonHeight = 46;
	private const double MenuGap = 6;
	private const double CompactTitleSize = 17;
	private const double PreviewHeaderTitleSize = 18; // Slice 648 F1 (WinPreview): the title in the Windows preview's header row
	private static readonly Thickness PreviewHeaderPadding = new(8, 12, 24, 4);
	private static readonly Thickness DefaultHeaderPadding = new(8, 8, 12, 4); // ReadingPage.xaml's Header padding
	private const double FullTitleSize = 20;
	private const double BackChipSize = 44;
	private const float ChipAlpha = 0.92f;
	private static readonly Thickness CardHeaderMargin = new(22, 14, 0, 0); // Text only held sideways: the header sits in the card's top corner
	private const double SidewaysTextSize = 26; // mock frame 93
	private const double SidewaysTextTopInset = 40; // room under the corner header before the first line
	private static readonly Thickness RailMargin = new(0, 0, 26, 0); // Slice 232: the phone's right-hand rail keeps the screen's right inset
	private static readonly Thickness SurfaceMargin = new(14, 6, 14, 0);

	private readonly ReadingSession _session;
	private readonly IStoryLibrary _library;
	private readonly IServiceProvider _services;
	private readonly UsageCounter _usage;
	private HeadingLabel? _headingLabel; // last heading choice logged (Slice 441)
	private readonly PageFollower _follower = new();
	private readonly BusyGuard _busy = new();
	private readonly SemaphoreSlim _saveLock = new(1, 1); // the mode save read-modify-writes _story: one at a time
	private Story? _story;
	private readonly TaskCompletionSource _appeared = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private Task _languageReady = Task.CompletedTask; // the first work-out of the book's story languages (Slice 173)
	private IReadOnlyList<SentenceSpan> _sentences = [];
	private ReadingTheme _theme = ReadingTheme.For(false);
	private bool _visible;
	private bool _onStack;
	private const double FullHeaderRowSpacing = 2;
	private ReadingLayout _layoutKind;
	private DeviceSize _sizeApplied; // the device size class the margins were last applied for
	private bool _railApplied; // the controls placement the layout was last applied for (height-dependent, so it can change while the kind stays)
	private IReadOnlyList<StoryPage> _shownPages = [];
	private bool _surfaceShown;
	private static readonly Dictionary<string, string> DrawnBackCovers = []; // Slice 359: story id to its drawn back-cover path once found; UI thread only
	private static readonly HashSet<string> MissingBackCoversReported = []; // Slice 359: books whose back_cover_missing fallback was already recorded this run
	private bool _storyHasPictures; // the view switch is offered (Slice 359 item 6 hides it on the back cover)
	private bool _hasBackCover; // the book shows the silent back cover as its last page (Slice 237)
	private bool _translatedDisplay; // the page shows the translation (Slice 110): its offsets are not the story's, so the spoken position is not used
	private int _displayVersion;
	private string? _translationShownFor; // the reading language whose translation the screen shows now (Slice 286): a refresh in that language keeps the recordings playing
	private string? _translationFailedFor; // the reading language whose translation could not be made: the next Play tries it again, so its recordings are not off for good
	private CancellationTokenSource? _displayCancellation; // the screen's translation: stopped when a newer one starts or the page goes away
	private ReadingMode _mode = ReadingMode.Text; // the mode on screen now, which a translation that arrives late must not undo

	public ReadingPage(ReadingSession session, IStoryLibrary library, IServiceProvider services, UsageCounter usage)
	{
		InitializeComponent();
		DesktopTips.Set(BackButton, AppResources.Common_Back, DinoKey.Escape); // Slice 235 part B: the tooltip names the key (a no-op off Windows)
		DesktopTips.Hover(BackButton); // Slice 235 part C: hand and one-step darker fill under the mouse
		_usage = usage;
		_session = session;
		_library = library;
		_services = services;
		_session.SentenceChanged += OnSentenceChanged;
		_session.StateChanged += OnSessionStateChanged;
		_session.PieceAudio += OnPieceAudio;
		_wait = BuildWait();
		_packWaiter = new PackWaiter(LookForPack, stop => Task.Delay(PackLookEvery, stop), ShowPackWait, MayStartWaitingRead);
		_playNotes = NewPlayNotes(usage);
		WireCounts();
		WireMusic(); // Slice 484
		_session.Failed += OnReadFailed;
		_languageButton = new StoryLanguageButton(LanguageButtonHeight, OnLanguageTappedAsync) { IsVisible = false, AutomationId = "ReadingLanguage" };
		HeaderControls.Children.Insert(0, _languageButton);
		_soundCard = AddSoundCard();
	}

	private AutoPlayRules _autoPlay = new(); // Slice 482: replaced in Load, one claim per open
	private readonly LeftStepBack _leftStepBack = new(); // Slice 769 A7
	private int _readRequests; // Slice 482: counts StartReadAtAsync calls, so the auto-start can tell a tap got in first
#if DEBUG
	// Slice 482: the open-book test hook sets this so a plain hook open stays idle (existing flows tap Play themselves); play=auto opts in.
	// Slice 593 (item 9): per page, set by the hook through StoryActions.ReadAsync's beforeLoad on the one page it opens, so an overlapping real open is never held back.
	internal bool SuppressAutoPlay { get; set; }
#endif
	private bool _introRead; // Slice 228: opened by the intro's read step, which plays at once and goes back to the intro when the book ends
	private bool _demoRead; // Slice 228: never cleared, so the demo read counts no book open or finish even after the page started leaving
	private bool _introPopQueued; // Slice 228: the one pop back to the intro; consumed by the first Finished, cancelled by any touch or by leaving the page

	/// <summary>Slice 228: marks this page as the intro's demo read, whichever way it opens (even when the voice is not ready and nothing plays), so it counts no book open or finish. Call before the page shows.</summary>
	public void MarkDemoRead() => _demoRead = true;

	/// <summary>Slice 352: where this read was started from (a <see cref="ReadOrigins"/> name); the book shelf unless the opener says otherwise. It is the detail of <c>book_opened</c> and <c>read_started</c>.</summary>
	public string ReadOrigin { get; set; } = ReadOrigins.Shelf;

	/// <summary>Slice 228 (mock Batch 43 frame 101b): the intro's read step. Starts the book playing as soon as the page shows, and pops back to the intro when the read reaches its end. Call after <see cref="Load"/>.</summary>
	public void PlayForIntro()
	{
		_introRead = true;
		MarkDemoRead();
		_ = PlayWhenShownAsync();
	}

	// The grown-up took over (a tap, a skip) or the page is leaving: the intro read neither pops back now nor later.
	private void CancelIntroRead()
	{
		_introRead = false;
		_introPopQueued = false;
	}

	private async Task PlayWhenShownAsync()
	{
		try
		{
			await _appeared.Task;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[GrownUps] intro read starts playing");
#endif
			await StartFromPlayAsync();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the intro read does not start
			Debug.WriteLine($"Dino Reader could not start the intro read: {ex}");
		}
	}

	private void LeaveWhenIntroReadEnds()
	{
		if (!_introRead || !_session.Finished)
		{
			return;
		}

		_introRead = false; // one-shot: the first Finished consumes it, whether or not the page can pop now
		if (_onStack)
		{
			_introPopQueued = true;
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[GrownUps] intro read finished, back to the intro");
#endif
			_ = _busy.RunWhenFreeAsync(PopIntroReadAsync); // waits for a running Play/Back handler instead of being dropped
		}
	}

	private Task PopIntroReadAsync()
	{
		bool stillOurs = _introPopQueued && _onStack && Navigation.NavigationStack.LastOrDefault() == this;
		_introPopQueued = false;
		return stillOurs ? Navigation.PopAsync() : Task.CompletedTask;
	}

	/// <summary>The id of the book this page was loaded for (null before Load); the debug test hook compares it.</summary>
	public string? LoadedStoryId => _story?.Id;

	/// <summary>Opens the page on <paramref name="story"/>. Called once, right after the page is created.</summary>
	public void Load(Story story)
	{
		_story = story;
		_session.SetReadingLanguage(StoryLanguages.Current().Main); // the app language until the book says it can be read in the child's pick (OpenWithLanguagesAsync)
		TitleLabel.Text = story.Title;
		SideTitle.Text = story.Title;
		_sentences = RecordSplitBook.SentencesOf(story); // the same cut the Record screen makes, so a clip's sentence numbers match
		_session.Open(story, _sentences);
		ApplyPlaylistOpening(); // Slice 598
		_theme = CurrentTheme();
		_mode = story.Mode;
		_shownPages = story.Pages;
		SyncModeSwitch();
		_storyHasPictures = story.HasPictures;
		Modes.IsVisible = _storyHasPictures; // a book without pictures has only the text view
		ApplyTheme();
		ApplyPlaylistScreen(); // Slice 598 item 10: after the theme, which the lock row's colours read
		_ = OpenWithLanguagesAsync();
		if (_sentences.Count > 0)
		{
			_session.MoveTo(0);
		}

		_autoPlay = new AutoPlayRules(); // Slice 482: one auto-start per open, never per OnAppearing
		StartPreviewWhenShown(); // Slice 648 E3: a free preview starts at page 1 by itself (nothing for a shelf book)
#if DEBUG
		if (SuppressAutoPlay)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[Reading] autoplay suppressed by the test hook");
			return;
		}
#endif
		BackgroundWork.Run(FallbackArea.Ui, AutoPlayWhenShownAsync, FallbackReason.TapFailed);
	}

	// Slice 482: a plain open reads by itself once the page shows, the same path a Play tap takes (loading state, missing pack and all). The intro, demo and onboarding reads keep their own start.
	private async Task AutoPlayWhenShownAsync()
	{
		AutoPlayRules rules = _autoPlay;
		await _appeared.Task;
		if (!_onStack)
		{
			return; // left again before the first read could start: the claim stays unspent, and a read must not start behind a closed page (the next open is a new Load with its own claim)
		}

		bool started = _session.State != SessionState.Idle;
		bool go = rules.TryClaim(_introRead, _demoRead, onboarding: false, started); // Slice 593 (item 10): sentences are cut once in Load, before this runs, so a late split cannot happen here
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] autoplay {(go ? "start" : "skip")}");
#endif
		if (go)
		{
			await StartAutoPlayAsync();
		}
	}

	// Slice 173: which story languages this book can be read in is settled first, so the screen and the voice start in the right one and the count names it.
	private async Task OpenWithLanguagesAsync()
	{
		_languageReady = SettleLanguagesAsync();
		await _languageReady;
		_ = CountOpenWhenShownAsync();
		await ShowStoryAsync();
	}

	private async Task SettleLanguagesAsync()
	{
		try
		{
			await RefreshLanguageButtonAsync();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the language button keeps its last value
			Debug.WriteLine($"Dino Reader could not work out the story languages: {ex}");
		}
	}

	// A read never starts before the book's reading language is settled: Play tapped at once would otherwise read in the app language while the button shows the pick.
	private async Task StartReadAtAsync(int sentence)
	{
		_readRequests++; // Slice 780: the skip path (`_leftStepBack.Landed(..., _readRequests + 1)`) relies on this being the one and only increment before the first await; add none above this line
		_previewRestartsAtTop = false; // any start uses up the restart a free preview's "next" asked for
		await _languageReady;
		if (await WaitForPackAsync(sentence) is not { } start) // Slice 720 C1: a pack that is on its way is waited for, instead of a silent read
		{
			return;
		}

		RetryFailedTranslation();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] read starts story={DinoReader.Core.BookMatch.Slug(_story?.Title ?? string.Empty)}");
#endif
		await _session.StartAtAsync(start);
	}

	// Slice 482: the auto-start waits for the language like a Play tap, then starts only if the page is still shown and nobody asked for a read meanwhile (a tap in that gap owns the start).
	private async Task StartAutoPlayAsync()
	{
		int requests = _readRequests;
		int sessionStarts = _session.StartRequests; // Slice 593 (item 8): a start the language switch made straight on the session counts too
		await _languageReady;
		if (!_onStack || requests != _readRequests || sessionStarts != _session.StartRequests || _session.State != SessionState.Idle)
		{
			return;
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.NoteReadRequested();
#endif
		// Counted like a Play tap's read: StartFromPlayAsync records read_started with ReadOrigin, the same detail either way. No UiUsage Play tap is recorded on purpose (nobody tapped).
		await StartFromPlayAsync();
	}

	// Slice 286: a translation that failed leaves that language's recordings off (the screen shows the story as written). Every Play tries it again in the background, once at a time, and the session
	// starts the read again with the recording when it succeeds, so the recordings are never off for good.
	private void RetryFailedTranslation()
	{
		if (_translationFailedFor is { } failed && failed == _session.ReadingLanguage)
		{
			_translationFailedFor = null;
			_ = ShowStoryAsync();
		}
	}

	private async Task CountOpenWhenShownAsync()
	{
		await _appeared.Task;
		_moments.Raise(ReadingMoment.BookOpened);
	}

	// Slice 552: the story-language button and switch are in Reading/StoryLanguageChoice.cs.

	// Slice 110, Decision 112: while the story is read in the grown-up's language the page shows the translation too. The source shows at once and the translation replaces it when ready (one rebuild); it stays when
	// there is nothing to translate or a language model is missing. A newer call supersedes an older one.
	private async Task ShowStoryAsync()
	{
		try
		{
			await ShowStoryCoreAsync();
		}
		catch (OperationCanceledException)
		{
			// no-fallback: cancellation, a newer call or the page leaving superseded this one
			// A newer call, or the page leaving, superseded this one.
		}
		catch (Exception ex)
		{
			// no-fallback: logged only; the screen keeps what it showed (the translation case reports in TranslateForScreenAsync)
			Debug.WriteLine($"Dino Reader could not show the story: {ex}");
		}
	}

	private async Task ShowStoryCoreAsync()
	{
		if (_story is not { } story)
		{
			return;
		}

		int version = ++_displayVersion;
		CancellationToken cancellation = RestartDisplayCancellation();
		var translator = _services.GetRequiredService<StoryTranslator>();
		string reading = _session.ReadingLanguage;
		if (!translator.Applies(story, reading))
		{
			_translationShownFor = null;
			_translationFailedFor = null;
			_session.SetScreenTextMatchesReading(true);
			ShowSource(story);
			return;
		}

		// Slice 286: the reading language's recordings play only while the screen shows that language's words; until the translation is in they do not, and the session starts the running read again
		// when it arrives. A refresh in the language already on screen leaves the flag alone, so a running read is never cut by it.
		if (_translationShownFor != reading)
		{
			_translationShownFor = null;
			_session.SetScreenTextMatchesReading(false);
		}

		if (!_surfaceShown)
		{
			ShowSource(story);
		}

		(TranslatedStory? translated, string title) = await TranslateForScreenAsync(story, translator, reading, cancellation);
		if (version != _displayVersion || cancellation.IsCancellationRequested)
		{
			return;
		}

		if (translated is null)
		{
			_translationFailedFor = reading; // the page shows the story as written; Play tries the translation again (StartReadAtAsync)
			return;
		}

		_translationFailedFor = null;
		_translationShownFor = reading;
		_session.SetScreenTextMatchesReading(true);
		ShowTranslation(story, translated, title);
	}

	private CancellationToken RestartDisplayCancellation()
	{
		CancelDisplay();
		_displayCancellation = new CancellationTokenSource();
		return _displayCancellation.Token;
	}

	private IDispatcherTimer? _recordedPager;
	private ((int First, int Last) Range, int First, int Count) _recordedSpan;
	private int _recordedTurned;
	private TimeSpan _recordedPlayed;
	private TimeSpan _recordedPerPage;
	private static readonly TimeSpan RecordedPagerTick = TimeSpan.FromMilliseconds(250);

	private void CancelDisplay()
	{
		_recordedPager?.Stop();
		_displayCancellation?.Cancel();
		_displayCancellation?.Dispose();
		_displayCancellation = null;
	}

	// The title and the text translate side by side; the voice shares the engine's pieces with the text (StoryTranslator), so none is translated twice.
	private async Task<(TranslatedStory? Translated, string Title)> TranslateForScreenAsync(
		Story story, StoryTranslator translator, string reading, CancellationToken cancellation)
	{
		try
		{
			var voicing = _services.GetRequiredService<StoryVoicing>();
			Task<string> title = TitleOrSourceAsync(story, translator, reading, cancellation);
			TranslatedStory? translated = await voicing.TranslatedDisplayAsync(story, _sentences, reading, cancellation);
			return (translated, translated is null ? story.Title : await title);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			Debug.WriteLine($"Dino Reader could not translate the page: {ex}");
			_usage.RecordFallback(story, FallbackArea.Translation, FallbackReason.TranslationError, reading); // Slice 273 part D: the page shows the story as written
			return (null, story.Title);
		}
	}

	// The title is cosmetic: any failure of its own leaves the source title and never costs the translated text.
	private async Task<string> TitleOrSourceAsync(Story story, StoryTranslator translator, string reading, CancellationToken cancellation)
	{
		try
		{
			return await translator.TitleAsync(story, reading, cancellation);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			Debug.WriteLine($"Dino Reader could not translate the title: {ex}");
			_usage.RecordFallback(story, FallbackArea.Translation, FallbackReason.TranslationError, reading); // Slice 273 part D: the title shows as written
			return story.Title;
		}
	}

	private void ShowSource(Story story)
	{
		_translatedDisplay = false;
		_shownPages = story.Pages;
		ApplyTitle(story.Title, story.Language);
		var content = new ReadingContent(story.Text, _sentences, DinoFonts.ReadingFor(story.Language),
			DinoFonts.IsRightToLeft(story.Language), ScansOf(story));
		ShowContent(content, story);
	}

	private void ShowTranslation(Story story, TranslatedStory translated, string title)
	{
		string mine = _session.ReadingLanguage;
		_translatedDisplay = true;
		_shownPages = translated.Pages;
		ApplyTitle(title, mine);
		var scans = story.HasPictures ? new ScanSource(translated.Pages, file => _library.TryResolveFile(story.Id, file), story.TextInPictures) : null;
		var content = new ReadingContent(translated.Text, translated.Sentences, DinoFonts.ReadingFor(mine), DinoFonts.IsRightToLeft(mine), scans);
		ShowContent(content, story);
	}

	// The switch offers picture + text only when the pages on screen differ with the words (the original or the translation); a mode the switch cannot offer is folded to picture only here, so the screen and the switch agree.
	private void SyncModeSwitch()
	{
		bool offers = PictureTextBook.IsPictureTextBook(_shownPages);
		Modes.OffersPictureAndText = offers;
		_mode = ReadingLayoutRules.Offered(_mode, offers);
		Modes.Set(_mode, _theme);
	}

	// The title is set in the language it is shown in: right to left for Farsi and Arabic, with the page itself not mirrored (Slice 96).
	private void ApplyTitle(string title, string language)
	{
		TitleLabel.Text = title;
		SideTitle.Text = title;
		BookEndTitle.Text = title; // the back cover's own copy follows a title that changes while it shows

		TitleLabel.FlowDirection = DinoFonts.IsRightToLeft(language) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
		SideTitle.FlowDirection = TitleLabel.FlowDirection;
		ApplySideTitleFont(title);
		ApplyPreviewTitleFont(); // Slice 698 B4: a phone preview's header layout never changes, so the title's face follows its text here
		FitOverlayTransport(); // the tablet title and the card's lowering follow the new title at once
#if WINDOWS
		DinoTitleBar.Refresh(this); // Slice 235 part B: the window title names the book
#endif
	}

	// Slice 750 S1: the tablet's title above the card takes the face of its own script like a preview's header title (Vazirmatn, Noto); a Latin title gets the app style's Fredoka back. The XAML's Bold goes through the one bold rule (Slice 750 S, batches 3 and 4): Vazirmatn ExtraBold, Fredoka SemiBold or the Bold attribute.
	private void ApplySideTitleFont(string title)
	{
		string family = DinoFonts.ForText(title, DinoFonts.Ui);
		if (family == DinoFonts.Ui)
		{
			SideTitle.ClearValue(Label.FontFamilyProperty);
		}
		else
		{
			SideTitle.FontFamily = family;
		}

		DinoFonts.ApplyBold(SideTitle);
	}

	/// <summary>The title on screen (the translated one when the book is shown translated); the Windows window title names the book with it.</summary>
	internal string? BookTitle => TitleLabel.Text;

	// Slice 235 part B (mock Batch 46 frame 160): the reading screen answers the Windows window's keyboard. The back cover is the silent last page, where Space reads the book again.
	DinoScreen IDinoKeyTarget.Screen => DinoKeyMap.ReadingScreenOf(PreviewRailShown, OnBackCoverPage);
	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		if (!_onStack || !_visible)
		{
			return false;
		}

		// Esc goes back even while the book is still loading or failed to load; only the playback keys wait for the pages to be on screen.
		if (!_surfaceShown && action != DinoKeyAction.Back)
		{
			return false;
		}

		// While the page is leaving (LeaveBookAsync holds the guard) every key does nothing: no new read may start on the page being popped.
		// Slice 598 item 10: a locked playlist screen answers no key either (Esc included).
		if (_busy.IsBusy || PlaylistLocked)
		{
			return true;
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Keyboard] reading {action}");
#endif
		switch (action)
		{
			case DinoKeyAction.PlayPause:
				OnPlayTapped(this, EventArgs.Empty);
				return true;
			case DinoKeyAction.ReadAgain:
				ReadAgainFromKey();
				return true;
			case DinoKeyAction.PreviousPage:
				OnPreviousTapped(this, EventArgs.Empty);
				return true;
			case DinoKeyAction.NextPage:
				OnNextTapped(this, EventArgs.Empty);
				return true;
			case DinoKeyAction.Back:
				return BackFromKey();
			case DinoKeyAction.CornerBooks or DinoKeyAction.CornerPlaylists or DinoKeyAction.CornerStore or DinoKeyAction.CornerSettings when PreviewRailShown:
				OnPreviewRailPressed(PreviewRailTabOf(action)); // Slice 648 F1 (W3): Ctrl+1..4 act as a press on that rail row
				return true;
			default:
				return false;
		}
	}

	// The back cover has no sentence, so Play would only start over by accident of the finished flag; the key says what it means: from the top, on the first page.
	// Like the Play handler (async void, so an exception surfaces there too instead of dying in a dropped task); a read still running is stopped first, never run beside the new one.
	private async void ReadAgainFromKey()
	{
		CancelIntroRead();
		if (_session.State is SessionState.Loading or SessionState.Playing or SessionState.Paused)
		{
			_session.Stop(ReadStopReason.Restarted);
		}

		_follower.ResumeAt(Math.Max(0, Surface.PageOfSentence(0)));
		await StartReadAtAsync(0);
	}

	// Esc does what the Back button does, except that it first closes an open story-language list, as the phone's back button does.
	private bool BackFromKey()
	{
		if (StoryLanguageMenu.DismissOpen(Root) || DismissPreviewEnd())
		{
			return true; // the end-of-preview pop-up closes first, as the phone's back button does (W9)
		}

		_ = LeaveBookAsync();
		return true;
	}

	// The one way out of the book: the on-screen Back button and the Esc key both call it, so they can never behave differently.
	// Slice 248: after the pop has finished the page is off the stack; clean up here too in case no lifecycle event saw it leave (idempotent through _onStack).
	private async Task LeaveBookAsync()
	{
		try
		{
			await _busy.RunAsync(() => Navigation.PopAsync());
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// no-fallback: logged only; the page stays open
			Debug.WriteLine($"Dino Reader could not leave the page: {ex}"); // fire-and-forget from Esc and async void from Back: a throw here would crash the app
		}
		finally
		{
			LeavePageIfOffStack();
		}
	}

	private void ShowContent(ReadingContent content, Story story)
	{
		SyncModeSwitch();
		BackCoverView? backCover = BackCoverOf(story);
		_hasBackCover = backCover is not null;
		_content = content;
		BookWords.SetContent(content, _theme);
		Surface.Show(content with { Back = backCover }, SurfaceModeOf(_mode), _theme);
		_surfaceShown = true;
		if (_session.CurrentSentence >= 0)
		{
			MarkSentence(_session.CurrentSentence);
		}

		UpdateHeaderLayout(ReadingWidthOf(Width), Height);
		RenderChrome();
	}

	// Slice 237: the silent back cover, worded in the language the text is shown in; the picture is the book's cover (null for a colour cover), used by the live page of a book with no drawn back cover (Slice 359).
	private BackCoverView? BackCoverOf(Story story)
	{
		if (story.BackCover is not { } cover)
		{
			return null;
		}

		string language = _translatedDisplay ? _session.ReadingLanguage : story.Language;
		string? picture = story.CoverImageFile is { } file ? _library.TryResolveFile(story.Id, file) : null;
		return new BackCoverView(BackCoverText.Lines(cover, language), Color.FromArgb(CoverPalette.ColourAt(story.CoverColourIndex)), picture, DrawnBackCover(story, cover), TitleLabel.Text ?? story.Title); // ApplyTitle ran first: the title is the one shown, in the reading language
	}

	// Slice 359: the drawn picture's path; a book that names one whose file is missing shows the live page and reports the fallback (a book that names none, Good Enough, is not one).
	private string? DrawnBackCover(Story story, BackCover cover)
	{
		if (cover.PictureFile is not { } name)
		{
			return null;
		}

		if (DrawnBackCovers.TryGetValue(story.Id, out string? known))
		{
			return known; // a found picture is not looked for again on a re-render (mode or language switch)
		}

		string? path = _library.TryResolveFile(story.Id, name);
		if (path is not null && File.Exists(path))
		{
			DrawnBackCovers[story.Id] = path;
			return path;
		}

		if (MissingBackCoversReported.Add(story.Id)) // once per book per app run, so a broken book does not inflate the Slice 273 counts
		{
			_usage.RecordFallback(story, FallbackArea.Library, FallbackReason.BackCoverMissing);
		}

		return null;
	}

	// A page that plays a parent's recording has no sentence timings, so the whole page gets one soft highlight (Slice 111, mock frame 46).
	private void MarkSentence(int sentence)
	{
		if (_session.RecordedRangeOf(sentence) is { } range)
		{
			Surface.MarkPage(range.First, range.Last, DisplayedPosition);
			return;
		}

		Surface.Mark(sentence, DisplayedPosition);
	}

	// A translated page has its own text offsets, so only the sentence (never the story index inside it) is followed.
	private int DisplayedPosition => _translatedDisplay ? -1 : _session.CurrentPosition;

	// A story with pictures draws its real pages in picture mode; one without keeps the generated pages.
	private ScanSource? ScansOf(Story story) =>
		story.HasPictures ? new ScanSource(story.Pages, file => _library.TryResolveFile(story.Id, file), story.TextInPictures) : null;

	// Slice 552: the layout shapes, header, transport and chip placement are in Reading/ReadingScreenLayout.cs.

	// Back closes the language list first; only then does it leave the book.
	// Slice 598 item 10: a locked playlist screen holds the Android back button too.
	protected override bool OnBackButtonPressed() => StoryLanguageMenu.DismissOpen(Root) || DismissPreviewEnd() || PlaylistLocked || base.OnBackButtonPressed();

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_appeared.TrySetResult();
		_visible = true;
		_onStack = true;
		RecordSwipeBack.HoldContent(this, true); // Slice 741: on iOS the swipe from anywhere pops the book; a swipe on the picture turns a page instead
		SubscribeLock(); // Slice 598: a playlist page hears the lock again after the gate (or another page) was over it
		RefreshPlaylistLock();
		_missingOnPlayReported.Clear(); // once per book and language per visit, so a page kept alive between visits counts each one
		_beatCover.Appeared();
		ApplyScreenAwake(); // (re)subscribes to the window; a new subscription reads its real state once
		PublishBeatCover();
		Unsubscribe();
		SubscribePlayback();
		HookReadAloud();
		SystemTheme.Changed += OnThemeChanged;
		SubscribeFold();
		var shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
		shelfAudio.Changed += OnShelfAudioChanged;
		shelfAudio.Repair.Changed += OnRepairChanged;
		_ = shelfAudio.RescanAsync(); // a book opened: its language choices follow the packs on the phone
		RepairMissingSound(); // Slice 360, Decision 2: the book's missing packs are tried now, on any network
		if (CurrentTheme() != _theme)
		{
			_theme = CurrentTheme();
			ApplyTheme();
		}
	}

	// Disappearing also fires for a locked screen, another app or the gate over this page; the read
	// carries on then (it is audio). Only a page that has left the navigation stack stops it. The
	// check runs one tick later so it doesn't depend on whether the pop has already removed the page.
	protected override void OnDisappearing()
	{
		base.OnDisappearing();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Reading] page disappeared state={_session.State}"); // Slice 477 item 3: a device check reads whether a lock raises OnDisappearing (the read must go on either way)
#endif
		_visible = false;
		RecordSwipeBack.HoldContent(this, false);
		UnsubscribeFold();
		_introPopQueued = false; // a pop that has not run yet must not fire once the page is covered or leaving
		_beatCover.Disappeared();
		PublishBeatCover(); // a piece shown for a beat has no sound, so it must not run on unseen
		Dispatcher.Dispatch(LeavePageIfOffStack);
	}

	// Slice 248: on iOS a PopAsync raises OnDisappearing before the page leaves the stack, so the check above still sees it there.
	// OnNavigatedFrom comes after the removal on both platforms; whichever of the two sees the page off the stack first cleans up.
	protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
	{
		base.OnNavigatedFrom(args);
		LeavePageIfOffStack();
	}

	private void LeavePageIfOffStack()
	{
		if (_onStack && !Navigation.NavigationStack.Contains(this))
		{
			LeavePage();
		}
	}

	// Runs once per visit: _onStack is set only by OnAppearing and cleared here.
	private void LeavePage()
	{
		_onStack = false;
		RecordSwipeBack.HoldContent(this, false); // review 4 #1: a page replaced as the root never reaches OnDisappearing
		UnsubscribePreviewLock(); // Slice 648 F1: the preview's rail stops watching the corner's lock with the page
		SetEndPageEdges(edgeToEdge: false); // Slice 794: a page that leaves with its end page open keeps nothing of it
		ReleasePlaylistScreen(); // Slice 598
		_moments.Raise(ReadingMoment.PageLeft); // Slice 484: the background music stops with the page
		DropLanguageWait(); // Slice 801: a language change that still waits for its sound is dropped
		_packWaiter.Leave(); // Slice 720 C1: a read that still waits for its pack is dropped
		EndOwnedWait();
		ApplyScreenAwake();
		CancelDisplay();
		Unsubscribe();
		_session.Detach();
		if (_story is { } leftBook)
		{
			RecordBookCount(UsageEventName.BookLeft, leftBook); // Slice 250: before the stop, so a session reads "book left, read stopped (left_book)"
		}

		_session.Stop(ReadAloudRules.StopReasonFor(ReadStopReason.LeftBook, _session.WindowStopped)); // Slice 477: a page taken off the stack while the window is stopped was taken by the OS (window_stopped); only this path, so every other LeftBook stop keeps its reason
		UnhookReadAloud(); // Slice 477: the card and the service go with the book
		UnsubscribePlayback(); // after the stop, so "read stopped (left_book)" is still counted; a late callback after the page left counts nothing
		_usage.EndReading(); // Slice 288: the one place that closes a reading on leaving: a still-open one gets its read_stopped with the seconds, then audio is no longer heard
		_ = _usage.FlushAsync();
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[Reading] left the page, read stopped");
#endif
		RaisePreviewLeft(); // Slice 648 E4: the store behind a free preview stops keeping its book page for it
	}

	private void Unsubscribe()
	{
		SystemTheme.Changed -= OnThemeChanged;
		var shelfAudio = _services.GetRequiredService<ShelfAudioPacks>();
		shelfAudio.Changed -= OnShelfAudioChanged;
		shelfAudio.Repair.Changed -= OnRepairChanged;
	}

	// The app pins UserAppTheme to Light (kids' palette), so RequestedTheme is always Light and MAUI raises no
	// theme event; the night colours follow the system's own theme through SystemTheme.IsDark
	// (PlatformAppTheme on Android, UISettings on Windows), signalled by SystemTheme.
	private static ReadingTheme CurrentTheme() =>
		ReadingTheme.For(SystemTheme.IsDark);

	private void OnThemeChanged()
	{
		_theme = CurrentTheme();
		ApplyTheme();
	}

	private void ApplyTheme()
	{
		BackgroundColor = _theme.Page;
		if (_visible)
		{
			SystemBarIcons.ForPage(this);
		}

		TitleLabel.TextColor = _theme.Ink;
		SideTitle.TextColor = _theme.Ink;
		BackIcon.Color = _theme.BackIcon;
		RefreshPlaylistLock(); // Slice 598: the playlist lock row and line follow the theme (nothing on a shelf book)
		ApplyBackChip();
		WanderPill.BackgroundColor = _theme.PillFill;
		PillLabel.TextColor = _theme.PillText;
		Modes.Set(Modes.Mode, _theme);
		Surface.SetTheme(_theme);
		BookWords.SetTheme(_theme);
		BookEndLabel.TextColor = _theme.Ink;
		BookEndTitle.TextColor = _theme.Ink;
		BookEndAgain.TextColor = _theme.Ink;
		RenderChrome();
	}

	// Slice 552: the open book of a foldable (Slice 403) is arranged in Reading/OpenBookLayout.cs.

	private void OnSentenceChanged(object? sender, int sentence)
	{
		MarkSentence(sentence);
		FollowRecordedPages(sentence);
		int page = Surface.PageOfSentence(sentence, DisplayedPosition);
		if (page >= 0)
		{
			// While a layout is pending there is no page to follow; OnLaidOut catches up once it is adopted.
			_follower.Read(page);
			ShowFollowedPage();
		}

		RenderChrome();
	}

	// A recorded page has no sentence timings, so a page that wraps onto several display pages turns them evenly across the recording's length.
	private void FollowRecordedPages(int sentence)
	{
		_recordedPager?.Stop();
		if (_session.RecordedRangeOf(sentence) is not { } range || _session.RecordedSecondsOf(sentence) is not { } seconds)
		{
			return;
		}

		int first = Surface.PageOfSentence(range.First);
		int count = Surface.PageOfSentence(range.Last) - first + 1;
		if (first < 0 || count < 2)
		{
			return;
		}

		_recordedSpan = (range, first, count);
		_recordedTurned = 0;
		_recordedPlayed = TimeSpan.Zero;
		_recordedPerPage = TimeSpan.FromSeconds(Math.Max(1, seconds) / (double)count);
		_recordedPager ??= CreateRecordedPager();
		_recordedPager.Interval = RecordedPagerTick;
		_recordedPager.Start();
	}

	private IDispatcherTimer CreateRecordedPager()
	{
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Tick += (_, _) => TurnRecordedPage();
		return timer;
	}

	private void TurnRecordedPage()
	{
		bool stillThere = _session.RecordedRangeOf(_session.CurrentSentence) is { } now && now == _recordedSpan.Range;
		if (!stillThere || _recordedTurned >= _recordedSpan.Count - 1)
		{
			_recordedPager?.Stop();
			return;
		}

		if (_session.State != SessionState.Playing)
		{
			return; // paused or loading: the recording's clock stands still, so a resume carries on in step
		}

		_recordedPlayed += RecordedPagerTick;
		if (_recordedPlayed >= _recordedPerPage * (_recordedTurned + 1))
		{
			_recordedTurned++;
			_follower.Read(_recordedSpan.First + _recordedTurned);
			ShowFollowedPage();
			RenderChrome();
		}
	}

	private void ShowFollowedPage()
	{
		if (_follower.ShownPage != Surface.CurrentPage)
		{
			Surface.ShowPage(_follower.ShownPage);
			FitOverlayTransport();
		}

		RenderPreviewChip(); // Slice 648 E3: the chip's page number follows the page shown
	}

	private void OnSessionStateChanged(object? sender, EventArgs e)
	{
		CountFinish();
		LeaveWhenIntroReadEnds();
		OpenPreviewEndWhenFinished(); // Slice 648 E4
		RenderChrome();
		ApplyScreenAwake();
		ApplyReadAloud();
		ApplyWait();
		ShowAudioStatus();
		FollowReadWithMusic(); // Slice 484
		MoveOnWhenPlaylistBookEnds(); // Slice 598
	}

	// Slice 552: the lock-screen card is in Reading/ReadAloudService.cs, the sound-pack status and repair in Reading/SoundPackStatus.cs.
	// The wait overlay is in Reading/ReadWaitOverlay.cs, the counts in Reading/ReadingCounts.cs, the screen-awake and window handling in Reading/ScreenAwakeAndWindow.cs.

	// The pages were laid out again (a new size or mode). A follower goes with the reading; a child who
	// had wandered keeps the page that now holds what they were looking at (the surface remapped it).
	private void OnLaidOut(object? sender, EventArgs e)
	{
		int reading = Math.Max(0, Surface.PageOfSentence(_session.CurrentSentence, DisplayedPosition));
		_follower.Relaid(reading, Surface.CurrentPage);
		ShowFollowedPage();
		FitOverlayTransport();
		RenderChrome();
#if DEBUG
		// Slice 232: a rotation re-lays the surface out; this line proves which page was held and which way up the screen was.
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] reading laid out landscape={LandscapeLayout.IsLandscape(Width, Height)} page={Surface.CurrentPage} layout={_layoutKind}");
#endif
	}

#if DEBUG
	/// <summary>Slice 433, the turn-page hook: turns one page the way a swipe does (the surface's own turn, so OnPageSwiped runs after it). Returns the 1-based page shown, or 0 at the first or last page.</summary>
	internal int DebugTurnPage(bool next) => Surface.TurnPage(next) ? Surface.CurrentPage + 1 : 0;
#endif

	// After a finished read a swipe also means "from here": Play then starts at the shown page.
	private void OnPageSwiped(object? sender, int page)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"{Sirous.Reading.Mobile.Shared.Testing.TestHookLog.PagePrefix} {page}");
#endif
		_session.ClearFinished();
		_follower.Swiped(page);
		FitOverlayTransport();
		RenderChrome();
	}

	// The wander pill and the transport row follow the same three facts: the page shown,
	// whether the child has wandered from the page being read, and whether anything is reading.
	private void RenderChrome()
	{
		SessionState state = _session.State;
		bool wandering = _follower.IsWandering && state != SessionState.Idle;
		bool onBackCover = ((IDinoKeyTarget)this).Screen is DinoScreen.ReadingBackCover or DinoScreen.ReadingPreviewBackCover;
		Transport.Apply(state, _theme, onBackCover);
		Modes.IsVisible = _storyHasPictures && !onBackCover; // Slice 359 item 6: the back cover is one picture page in every view, so the view switch hides
#if DEBUG
		if (onBackCover)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"BACKCOVER modes visible={(Modes.IsVisible ? "yes" : "no")}");
		}
#endif
		WanderPill.IsVisible = wandering;
		PillLabel.Text = ReadingText.ReadingPage(_book is null ? _follower.ReadingPage + 1 : FoldLayout.PageNumberShown(_follower.ReadingPage, _mode, Surface.PageCount - (_hasBackCover ? 1 : 0))); // Slice 542 item 2: a spread of the text-only open book is two pages
		RefreshOpenBook();
		RefreshReadAloudDetails(); // Slice 598 item 11: the lock screen's position in the book follows the page
		RenderPreviewChip();
	}

	private void OnModeChanged(object? sender, ReadingMode mode)
	{
		_mode = mode;
		(double size, double topInset) = TextStyleOf(LayoutFor(ReadingWidthOf(Width), Height, mode), mode);
		Surface.SetMode(SurfaceModeOf(mode), size, topInset);
		_bookArranged = null;
		UpdateHeaderLayout(ReadingWidthOf(Width), Height);
		RefreshOpenBook();
		_ = SaveModeAsync(mode);
	}

	// The choice is remembered per story in story.json. A failed save only loses the preference.
	private async Task SaveModeAsync(ReadingMode mode)
	{
		await _saveLock.WaitAsync();
		try
		{
			if (_story is { } story)
			{
				Story updated = story with { PreferredMode = mode };
				await _library.UpdateAsync(updated);
				_story = updated;
			}
		}
		catch (Exception ex)
		{
			// no-fallback: logged only; the mode applies for this visit and is not stored
			Debug.WriteLine($"Dino Reader could not save the reading mode: {ex}");
		}
		finally
		{
			_saveLock.Release();
		}
	}

	private void OnSentenceTapped(object? sender, int sentence)
	{
		UiUsage.Tap(UiControls.Sentence); // Slice 352: a tap on a sentence starts the read there

		CancelIntroRead(); // the grown-up took over: no auto-leave
		_follower.ResumeAt(Surface.CurrentPage);
		_ = StartReadAtAsync(sentence);
	}

	private async void OnPlayTapped(object? sender, EventArgs e)
	{
		UiUsage.Tap(_session.State == SessionState.Playing ? UiControls.Pause : UiControls.Play); // Slice 352: what the press asks for, from the state it found
		CancelIntroRead();
		switch (_session.State)
		{
			case SessionState.Loading:
				_session.Stop(ReadStopReason.Cancelled);
				break;
			case SessionState.Playing when _follower.IsWandering:
				JumpBackToReading();
				break;
			case SessionState.Playing:
				_session.Pause(TraceLines.ReadingReason.User);
				break;
			case SessionState.Paused:
				JumpBackToReading();
				_session.Resume();
				break;
			default:
				await StartFromPlayAsync();
				break;
		}
	}

	private void JumpBackToReading()
	{
		_follower.Resume();
		ShowFollowedPage();
		RenderChrome();
	}

	// Slice 237: a page with no sentence (the silent back cover, a text-in-picture page) starts the read at the next page that has one;
	// with none ahead (the back cover) the book starts again from sentence 0, as a finished book does.
	private int SentenceToPlayFromShownPage()
	{
		for (int page = _follower.ShownPage; page < Surface.PageCount; page++)
		{
			int first = Surface.FirstSentenceOnPage(page);
			if (first >= 0)
			{
				return first;
			}
		}

		return 0;
	}

	// Play from nothing reads from the top after a finished read, from the page the child swiped to,
	// else from the sentence the highlight is on.
	private async Task StartFromPlayAsync()
	{
		int sentence = _session.Finished | TakePreviewRestart() ? 0
			: _follower.IsWandering ? SentenceToPlayFromShownPage()
			: Math.Max(0, _session.CurrentSentence);
		_follower.ResumeAt(Math.Max(0, Surface.PageOfSentence(sentence)));
		await StartReadAtAsync(sentence);
	}

	private async void OnPreviousTapped(object? sender, EventArgs e)
	{
		UiUsage.Tap(UiControls.PreviousPage); // Slice 352
		if (PlaylistMode is not null)
		{
			JumpInPlaylist(-1); // Slice 598 item 10: in a playlist the skip buttons move between stories
			return;
		}

		await SkipAsync(-1);
	}

	private async void OnNextTapped(object? sender, EventArgs e)
	{
		UiUsage.Tap(UiControls.NextPage); // Slice 352
		if (PlaylistMode is not null)
		{
			JumpInPlaylist(1);
			return;
		}

		await SkipAsync(1);
	}

	// Skip moves by one sentence, the highlight unit. While nothing plays (idle or paused) it only
	// moves the mark and starts no audio; a paused read is dropped so Play starts at the mark.
	private async Task SkipAsync(int delta)
	{
		CancelIntroRead();
		if (PreviewNextOpensEnd(delta))
		{
			return; // Slice 648 E4: next on the last page of a free preview opens its end sheet
		}

		SessionState state = _session.State;
		bool playing = state is SessionState.Playing or SessionState.Loading;
		SkipPlan plan = SkipPlanner.Plan(SkipFrom(delta, playing), delta, _sentences.Count, playing);
		if (plan.Target < 0)
		{
			return;
		}

		if (delta < 0 && plan.StartsAudio)
		{
			_leftStepBack.Landed(plan.Target, Environment.TickCount64, _readRequests + 1); // Slice 769 A7: the read StartReadAtAsync starts below carries that token
		}

		_follower.ResumeAt(Math.Max(0, Surface.PageOfSentence(plan.Target)));
		if (plan.StartsAudio)
		{
			await StartReadAtAsync(plan.Target);
			return;
		}

		if (state == SessionState.Paused)
		{
			_session.Stop(ReadStopReason.Skipped);
		}

		bool moved = _session.CurrentSentence != plan.Target;
		_session.MoveTo(plan.Target);
		bool joined = _packWaiter.TryJoin(plan.Target); // Slice 720 C1: a read waiting for its pack stays pending and starts at the new mark
		if (!joined && moved)
		{
			_readRequests++; // Slice 593 (item 11): only a skip that moved the mark is a grown-up's touch: an auto-start waiting for the language does not read from the skipped-to sentence
		}
	}

	// A recorded page is one unit: skipping forward leaves from its last sentence, skipping back from its first (Slice 111). A part take's sentences are one unit too (Slice 443 review): Next never replays the take.
	private int SkipFrom(int delta, bool playing)
	{
		int current = _packWaiter.MarkFrom(_session.CurrentSentence);
		if (delta < 0)
		{
			current = _leftStepBack.StartFrom(current, Environment.TickCount64, playing, _readRequests); // Slice 769 A7: repeated Lefts keep going back while the read creeps on
		}
		else
		{
			_leftStepBack.Clear();
		}

		return _session.SkipRangeOf(current) is { } range ? (delta > 0 ? range.Last : range.First) : current;
	}

	private async void OnBackTapped(object? sender, TappedEventArgs e)
	{
		UiUsage.Tap(UiControls.Back); // Slice 352
		await LeaveBookAsync();
	}

	private async void OnReadFailed(object? sender, EventArgs e)
	{
		if (!SkipFailedPlaylistBook())
		{
			await DisplayAlertAsync(ReadingText.CouldntRead, ReadingText.ReadFailed, ReadingText.Ok);
		}
	}
}
