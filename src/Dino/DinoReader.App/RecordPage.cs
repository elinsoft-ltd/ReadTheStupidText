using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>The keys the Record screen answers on the Windows head (mock frame 184): R records and stops, Space plays, S skips, Right goes on.</summary>
internal interface IRecordKeys
{
	/// <summary>Handles <paramref name="key"/> (one of R, S, Space, Right); true when it did something.</summary>
	bool HandleRecordKey(RecordKey key);
}

/// <summary>The keys <see cref="IRecordKeys"/> is given.</summary>
internal enum RecordKey
{
	Record,
	Skip,
	Play,
	Next,
	Leave,
}

/// <summary>
/// The grown-up Record screen (Slice 111, Decision 115; redrawn by Slice 279 from the Batch 48 mock, frames 180 to 184 and 190 to 191): one piece at a time in the reading page's picture-and-text layout, with
/// only Skip, Record and Next (Re-record, Play and Next once recorded). A new take is kept in a temp file and replaces the kept clip only on Next, Finish, Done or Back. The microphone is asked for only
/// here, the first time a recording starts, and a recording never outlives the screen: leaving stops it and keeps what was said.
/// </summary>
public sealed class RecordPage : ContentPage, IGrownUpPage, IRecordKeys
{
	private static readonly TimeSpan ClockTick = TimeSpan.FromMilliseconds(250);
	private static readonly TimeSpan UndoWindow = TimeSpan.FromSeconds(4);
	private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);
	private const double ColumnMaxWidth = RecordCard.ColumnMaxWidth;
	private const double ButtonRowSpace = 14;
	private const double SwipeThreshold = 40;
	private const string HeaderSeparator = " · ";

	private readonly IStoryLibrary _library;
	private readonly IMicRecorder _recorder;
	private readonly IRecordingPlayer _player;
	private readonly UsageCounter _usage;
	private readonly StoryTranslator _translator; // Slice 486: the book's name in the language being recorded
	private readonly BusyGuard _busy = new();
	private readonly WaitOverlay _waitOverlay = DinoWait.OverPage();
	private readonly WaitController _wait;
	private readonly GrownUpHeader _header = new("RecordDone");
	private readonly Grid _column = new() { RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)], MaximumWidthRequest = ColumnMaxWidth, HorizontalOptions = LayoutOptions.Center };
	private readonly Grid _toastHost = new() { VerticalOptions = LayoutOptions.End, InputTransparent = false };
	private Grid _waveHost = new();
	private Size _windowSize;
	private bool _playOnAppear;

	private Label _clock = RecordViews.ClockLabel();
	private RecordSetup? _setup;
	private List<RecordPiece> _pieces = [];
	private Story? _story;
	private int _index;
	private RecorderState _state;
	private Task _stopTask = Task.CompletedTask;
	private ActiveTake? _active;
	private bool _visible;
	private bool _left;
	private Task? _finishUp;
	private Task? _leave; // the one leave of this page (LeaveOnceAsync): every way out shares it
	private int _alerts; // alerts showing now: the Windows record keys stay quiet behind one (Esc would pop the page behind the dialog)
	private bool _appeared; // the page has been on screen since Load: a page that was never pushed has nothing to finish up
	private bool _popped; //the page has been popped (by us, or by the system's own back); nothing pops again
	private Task? _settle; // the removal commit in flight or done, so a second settle waits for it
	private long _recordingStart;
	private IDispatcherTimer? _timer;
	private readonly RecordTakeSlot<Take> _slot = new(); // Slice 735: the waiting take, and whether it did not save

	private Take? _take
	{
		get => _slot.Take;
		set
		{
			if (value is null)
			{
				_slot.Drop();
			}
			else
			{
				_slot.Hold(value);
			}
		}
	}

	private bool Unsaved => _slot.Unsaved;
	private RecordSaveWhere _lastSaveWhere; // Slice 735: the place the last save failed, for the left_unsaved count of "Keep the old one"

	private Playing _playing = Playing.None;
	private double _playedSeconds;
	private Undo? _undo;
	private string? _pictureKey;
	private string? _picturePath;

	private enum Playing
	{
		None,
		Clip,
		Take,
		OldClip,
	}

	/// <summary>A recording in progress, bound to the piece shown when Record was pressed: the page's index may move on, the take stays that piece's.</summary>
	private sealed record ActiveTake(RecordPiece Piece, string Path);

	/// <summary>A new take of <see cref="Piece"/>, kept in a temp file until Next, Finish, Done or Back commits it over the clips it replaces (Slice 279).</summary>
	private sealed record Take(RecordPiece Piece, string Path, TimeSpan Length);

	/// <summary>A clip the grown-up gave back to Dino's voice: the model no longer has it, the file goes when the 4 second window ends (Undo puts the entry back).</summary>
	private sealed record Undo(StoryClipKey Key, PageRecording Recording, RecordPiece Piece, int Index, CancellationTokenSource Window);

	public RecordPage(IStoryLibrary library, IMicRecorder recorder, IRecordingPlayer player, UsageCounter usage, StoryTranslator translator)
	{
		_usage = usage;
		_translator = translator;
		_library = library;
		_recorder = recorder;
		_player = player;
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Sand);
		_wait = new WaitController(_waitOverlay);
		_header.BackRequested += async (_, _) => await RunHandlerAsync(() => LeaveByButtonAsync(toCaller: false));
		_header.DoneRequested += async (_, _) => await RunHandlerAsync(() => LeaveByButtonAsync(toCaller: true)); // leaving stops and keeps a recording in progress, as Back does
		_root = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
		_root.Add(_header, 0, 0);
		_root.Add(_column, 0, 1);
		_toastHost.Margin = new Thickness(0, 0, 0, 0);
		Content = new Grid { Children = { _root, _toastHost, _waitOverlay } };
	}

	private readonly Grid _root;
	private OnboardingStepBar? _onboardingBar;
	private Button? _onboardingSkip;

	/// <summary>Set by the intro wizard when it pushes the pages: the header button then reads "Continue" (Slice 229).</summary>
	public bool LaunchedFromIntro { get; set; }

	/// <summary>
	/// Set by the onboarding's voice step (Slice 362, mock N6a and N6b) before <see cref="Load"/>: the page walks only the demo character's lines, shows the step bar and "{name}'s lines" in its header, has no Skip and no Done, and a refused
	/// microphone leaves the page (see <see cref="MicRefused"/>) instead of raising an alert.
	/// </summary>
	internal OnboardingRecordMode? Onboarding { get; set; }

	/// <summary>True when the microphone was refused while <see cref="Onboarding"/> was set: the page left itself, and the voice step shows its "Microphone is off" state.</summary>
	internal bool MicRefused { get; private set; }

	/// <summary>Opens the screen on the pieces of <paramref name="setup"/> at <paramref name="start"/>; a take file a killed app left in the cache is deleted first.</summary>
	internal void Load(RecordSetup setup, int start)
	{
		_setup = setup;
		_story = setup.Story;
		_pieces = StepsOf(setup);
		_index = Math.Clamp(Onboarding is null && !setup.Listening ? RecordLines.StartIndex(start) : start, 0, Math.Max(0, _pieces.Count - 1));
		_lineCounted = null;
		_left = false;
		_finishUp = null;
		_appeared = false;
		_leave = null;
		_popped = false;
		_take = null;
		_header.Continue = LaunchedFromIntro;
		_header.Title = Onboarding is { } step ? AppResources.Format(AppResources.Onboarding_LinesTitle, step.CharacterName) : setup.Story.Title;
		_header.ButtonVisible = Onboarding is null; // Slice 362: no Done in the onboarding's recording; Finish is the way on
		MicRefused = false;
		ShowOnboardingStepBar();
		DeleteStrayTakes();
		Log($"[Record] open mode={setup.Choice.Mode} pieces={_pieces.Count} start={_index} listening={setup.Listening}");
		_playOnAppear = setup.Listening; // each recording plays by itself on open (frame 190), once the screen is up
		Render();
	}

	// Slice 486: the book's name goes before the pieces and its ending line after them (mock RC2 and RC3); "Listen and change" has only the ones the family recorded, and the onboarding walks its one character's lines alone.
	private List<RecordPiece> StepsOf(RecordSetup setup)
	{
		if (Onboarding is not null)
		{
			return [.. setup.Pieces];
		}

		string title = _translator.ShelfTitle(setup.Story, setup.Language);
		return [.. setup.Listening ? RecordLines.AroundRecorded(setup.Story, setup.Pieces, title, setup.Language) : RecordLines.Around(setup.Pieces, title, setup.Language)];
	}

	// ---- counting the title and ending steps (Slice 486) ----

	private StoryClipKey? _lineCounted; // the step whose "shown" was counted last: once per showing, not on every redraw

	// The page's shown step; nothing is counted for a piece of the book, which has its own counts.
	private void CountLine(string action)
	{
		if (Piece is { } piece)
		{
			CountLine(piece.Key, action);
		}
	}

	private void CountLine(StoryClipKey key, string action)
	{
		if (key.Line is { } line && _story is { } story)
		{
			_usage.Record(UsageEventName.RecordLine, story, UsageDetail.RecordLine(line, action), key.Language);
		}
	}

	private void CountLineShown()
	{
		if (_visible && Piece is { } piece && _lineCounted != piece.Key)
		{
			_lineCounted = piece.Key;
			CountLine(UsageDetail.LineShown);
		}
	}

	private Task LeaveByButtonAsync(bool toCaller)
	{
		if (!_left) // a second tap while the page is leaving is not a second Done or Back
		{
			CountLine(toCaller ? UsageDetail.LineDone : UsageDetail.LineBack);
		}

		return LeaveOnceAsync(toCaller);
	}

	private Task StopByButtonAsync()
	{
		if (Recording)
		{
			CountLine(UsageDetail.LineStop);
		}

		return StopRecordingAsync();
	}

	// Slice 362: the step bar goes above the header once, in the onboarding's recording (mock N6a).
	private void ShowOnboardingStepBar()
	{
		if (Onboarding is null || _onboardingBar is not null)
		{
			return;
		}

		_onboardingBar = new OnboardingStepBar(OnboardingStep.Voice) { Margin = new Thickness(20, 6, 20, 0) };
		_root.RowDefinitions.Insert(0, new RowDefinition(GridLength.Auto));
		Grid.SetRow(_header, 1);
		Grid.SetRow(_column, 2);
		_root.Add(_onboardingBar, 0, 0);
		AddOnboardingSkip();
	}

	/// <summary>True when "Skip this step" ended the onboarding's recording: the voice step under this page must not show "That's you" for a clip it deleted.</summary>
	internal bool OnboardingSkipped { get; private set; }

	// Slice 418 decision 2 (mock NO6): the same "Skip this step" link as the voice intro, at the bottom of the recording page for someone who started and changed their mind. It stops a recording in progress, leaves,
	// and ends setup: whatever was recorded so far is deleted with the try.
	private void AddOnboardingSkip()
	{
		Button skip = OnboardingText.SkipStepLink(() => InBackground(() => RunHandlerAsync(SkipOnboardingAsync)));
		_onboardingSkip = skip;
		skip.Margin = new Thickness(20, 0, 20, 30);
		_root.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
		_root.Add(skip, 0, 3);
	}

	private async Task SkipOnboardingAsync()
	{
		OnboardingSkipped = true; // set first: the voice step reads it when this page is popped
		Log("[Record] onboarding skipped");
		await LeaveOnceAsync(toCaller: false); // stops and keeps a recording in progress (it joins the try), then pops
		await OnboardingRoute.VoiceDoneAsync(IPlatformApplication.Current!.Services, tried: false);
	}

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(line);
#endif
#if WINDOWS
		WindowTrace.Write($"Dino Record: {line}"); // the Release build on the VM shows no Debug.WriteLine; the VM check reads this back
#endif
		Debug.WriteLine($"Dino Reader {line}");
	}

	// ---- the page's life ----

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_visible = true;
		bool returning = _appeared;
		_appeared = true;
		if (returning && _setup is not null && Idle)
		{
			Render(); // review 1 #2: a take stopped while another page was on top skipped its Render, so the row and the header buttons are refreshed on return
		}

		CountLineShown();

		if (!Idle)
		{
			ShowHeaderButtons(); // review 3 #3: OnDisappearing gave the edge swipe back; a recording still running switches it off again
		}

		FoldState.Changed -= OnFoldChanged;
		FoldState.Changed += OnFoldChanged; // a fold or unfold keeps the line (the page is not rebuilt, only laid out again)
		if (Window is { } window)
		{
			window.Stopped += OnWindowStopped;
		}

		if (_playOnAppear)
		{
			_playOnAppear = false;
			PlayKept();
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_visible = false;
		RecordSwipeBack.Allow(true); // the edge swipe is only ever off for this page while it records
		FoldState.Changed -= OnFoldChanged;
		if (Window is { } window)
		{
			window.Stopped -= OnWindowStopped;
		}

		StopPlayback();
		if (Navigation.NavigationStack.Contains(this))
		{
			// Still on the stack: a page pushed over it, or the app going to the background. Not a leave; a running recording is stopped and kept, nothing more.
			KeepRunningRecording();
			return;
		}

		_popped = true; // really gone (our Back, a swipe, the system's back): a later leave must not pop the page beneath
		InBackground(FinishUpAsync); // a swipe back or a system back leaves the same way Back does: the take stays
	}

	private void KeepRunningRecording()
	{
		if (Recording)
		{
			InBackground(StopRecordingAsync);
		}
	}

	// Slice 557 (Slice 554): the one way this page starts work nobody awaits; a failure is reported once as a fallback, never thrown.
	private static void InBackground(Func<Task> work) => BackgroundWork.Run(FallbackArea.Ui, work, FallbackReason.TapFailed);

	protected override bool OnBackButtonPressed()
	{
		if (Onboarding is not null)
		{
			return true; // Slice 701: no setup page goes back; "Skip this step" is the way out
		}

		if (!Idle) // Starting, Recording and Stopping all count (review 2 #1)
		{
			Log("[Record] back ignored while recording"); // Slice 481: Back is hidden while recording; the system back does nothing either
			return true;
		}

		InBackground(() => LeaveByButtonAsync(toCaller: false)); // never throws; the one leave, queued behind a running action
		return true;
	}

	// The app going to the background does not disappear this page, so a running recording is stopped here: the microphone is never open out of sight. What was said is kept as the take.
	private void OnWindowStopped(object? sender, EventArgs e)
	{
		StopPlayback();
		KeepRunningRecording();
	}

	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		Padding = new Thickness(FoldLayout.ContentLeftInset(FoldState.Screen), 0, 0, 0); // review 2 #3: the Duo's inset follows the fold state before the columns that read it live
		if (_setup is not null && !Recording)
		{
			Render(); // a running recording is never rebuilt under the child's voice; it follows at the next render
		}
	});

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		Padding = new Thickness(FoldLayout.ContentLeftInset(FoldState.Screen), 0, 0, 0); // item 10 (review 1 #7): content clears the Duo's island strip, the page colour runs under it
		if (width > 0 && height > 0 && _setup is not null && (width != _windowSize.Width || height != _windowSize.Height))
		{
			_windowSize = new Size(width, height);
			Render();
		}
	}

	// ---- leaving ----

	// Stops a running recording (keeping it), puts a pending take in place, settles the Undo window, then pops: Back goes to the intro page, Done and Finish go on to where the intro was opened from.
	// The one owner of leaving (Back, Done, Finish, Esc, hardware back, the empty page closing): the first call starts it, every later call gets the same task. It waits for a running action instead of being dropped, and never throws.
	private Task LeaveOnceAsync(bool toCaller) => _leave ??= LeaveQueuedAsync(toCaller);

	private async Task LeaveQueuedAsync(bool toCaller)
	{
		await Task.Yield(); // the caller has stored this task in _leave before the code below can finish and clear it
		try
		{
			await _busy.RunWhenFreeAsync(() => LeaveCoreAsync(toCaller));
		}
		catch (Exception ex)
		{
			// no-fallback: leaving failed after the take was kept or the old clip stayed; the page stays (_popped is still false) and the next Back tries again
			Debug.WriteLine($"Dino Reader record page could not leave: {ex}");
		}
		finally
		{
			_leave = null; // a finished or failed leave is never cached: a later Back leaves again (or finds the page already popped)
		}
	}

	private async Task LeaveCoreAsync(bool toCaller)
	{
		await FinishUpAsync();
		if (_popped || !Navigation.NavigationStack.Contains(this))
		{
			return; // already gone (the system's own back): never pop the page beneath
		}

		await Navigation.PopAsync();
		_popped = true; // only after the pop returned: a pop that threw leaves the page up and the next Back retries
		if (toCaller && Navigation.NavigationStack.LastOrDefault() is RecordIntroPage)
		{
			await Navigation.PopAsync();
		}
	}

	/// <summary>Completes when the screen has put a pending take in place and settled the Undo window after it was left; the intro waits for it before it reads the book again (Slice 279).</summary>
	// Finishing up runs only when the page is really gone from the navigation stack (the same test as OnDisappearing), so a page shown over it or a cancelled swipe back changes nothing;
	// if the intro asks before OnDisappearing has run, the finish-up starts here.
	// A page that never appeared (the intro asked before the push finished, or the push never happened) has nothing to finish and must stay usable once it is pushed.
	internal Task FinishedAsync => _finishUp ?? (_appeared && (_popped || !Navigation.NavigationStack.Contains(this)) ? FinishUpAsync() : Task.CompletedTask);

	private async Task AlertAsync(string title, string message, string ok)
	{
		_alerts++;
		try
		{
			await LockHolds.WhileAsync("alert", () => DisplayAlertAsync(title, message, ok));
		}
		finally
		{
			_alerts--;
		}
	}

	// Every caller gets the one run, so a second caller (the swipe back after Back) waits for the first one's save instead of returning at once.
	private Task FinishUpAsync() => _finishUp ??= FinishUpCoreAsync();

	// Never faulted (the intro and every leave await it): a step that fails is logged, the old clip stays, and the page still leaves.
	private async Task FinishUpCoreAsync()
	{
		_left = true;
		StopPlayback();
		try
		{
			await StopRecordingAsync(); // a running recording is stopped and kept as its piece's take; a stop already under way is waited for
			await CommitTakeAsync(RecordSaveWhere.Leave, leaving: true);
			await SettleUndoAsync();
		}
		catch (Exception ex)
		{
			// no-fallback: saving on the way out failed (disk full, a locked file); the earlier clip stays and the page still leaves
			Debug.WriteLine($"Dino Reader record page could not finish up: {ex}");
		}
	}

	// ---- drawing ----

	private RecordPiece? Piece => _index >= 0 && _index < _pieces.Count ? _pieces[_index] : null;

	private bool Listening => _setup?.Listening == true;

	private StoryClipKey? KeptClip() => Piece is { } piece && _story is { } story ? RecordSplitWalk.ClipOf(story, piece, PartListOf(story)) : null;

	// Slice 395: the book's part list is cut once for the story on show (and only when a part clip needs it), not on every render, chip and log line.
	private (Story Story, Lazy<IReadOnlyList<RecordPart>> Parts)? _partList;

	private Lazy<IReadOnlyList<RecordPart>> PartListOf(Story story)
	{
		if (_partList is not { } cached || !ReferenceEquals(cached.Story, story))
		{
			_partList = cached = (story, new Lazy<IReadOnlyList<RecordPart>>(() => RecordSplitBook.PartListOf(story)));
		}

		return cached.Parts;
	}

	private bool Idle => _state == RecorderState.Idle;

	private bool Recording => _state == RecorderState.Recording;

	private RecordStep Step => _state is RecorderState.Recording or RecorderState.Stopping ? RecordStep.Recording : _take is not null || KeptClip() is not null ? RecordStep.Recorded : RecordStep.Ready;

	private void Render()
	{
		if (_setup is not { } setup || _story is not { } story || Piece is not { } piece)
		{
			return;
		}

		ShowHeaderLine(setup, story, piece);
		_column.Children.Clear();
		BookPages? book = FoldLayout.OpenBookOf(FoldState.Screen, Width, Height, FoldState.Gutter);
		ArrangeBook(book, PicturePathOf(story, piece));
		var stage = RecordViews.Stage(book is null ? PicturePathOf(story, piece) : null, WordsCardFor(setup, piece), RecordCard.MaxCardHeight(Height > 0 ? Height : 667));
		AttachSwipe(stage);
		if (book is not null && stage.Children.FirstOrDefault() is View bookCard)
		{
			bookCard.VerticalOptions = LayoutOptions.Center; // the line card sits in the middle of the right page (DI6)
		}

		_column.Add(stage, 0, 0);
		_column.Add(Bottom(), 0, 1);
		ShowHeaderButtons();
		FocusRecordButton();
		CountLineShown();
	}

	private Border? _bookPicture;

	// Slice 403 item 4 (DI6, FI6, UI6): on a foldable's inner screen the picture fills the left page and the title, line card, timer and Skip / Record / Next sit on the right. Slice 395's card text is unchanged (only its place moves).
	private void ArrangeBook(BookPages? book, string? picture)
	{
		if (_bookPicture is not null)
		{
			_root.Children.Remove(_bookPicture);
			_bookPicture = null;
		}

		_root.ColumnDefinitions = book is { } pages ? [new ColumnDefinition(new GridLength(Math.Max(1, pages.Right.X - FoldLayout.ContentLeftInset(FoldState.Screen)))), new ColumnDefinition(GridLength.Star)] : [];
		int right = book is null ? 0 : 1;
		Grid.SetColumn(_header, right);
		Grid.SetColumn(_column, right);
		if (_onboardingBar is not null)
		{
			Grid.SetColumn(_onboardingBar, right);
		}

		if (_onboardingSkip is not null)
		{
			Grid.SetColumn(_onboardingSkip, right); // on the open book the picture covers the left page, so the Skip link goes to the right page with the rest
		}

		Log($"[Fold] record book={(book is null ? "closed" : "open")} line={_index + 1}");
		if (book is null || picture is null)
		{
			return;
		}

		_bookPicture = new Border
		{
			StrokeThickness = 0,
			BackgroundColor = Colors.Transparent,
			Margin = new Thickness(RecordCard.PictureSideMargin),
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
			Content = new Image { Source = ImageSource.FromFile(picture), Aspect = Aspect.AspectFit },
			AutomationId = "RecordBookPicture",
			InputTransparent = true, // a picture never takes a tap meant for a control under it
		};
		_root.Add(_bookPicture, 0, 0);
		Grid.SetRowSpan(_bookPicture, _root.RowDefinitions.Count);
	}

	// Frame 184 (Windows head): the keyboard lands on the Record button, with a focus ring, whenever a piece waiting to be recorded opens. Nothing happens elsewhere.
	private void FocusRecordButton()
	{
#if WINDOWS
		if (Step == RecordStep.Ready && !Listening && FindById(_column, RecordViews.RecordButtonId) is Border button)
		{
			RecordFocus.Land(button);
		}
#endif
	}

#if WINDOWS
	private static View? FindById(IVisualTreeElement parent, string automationId)
	{
		foreach (IVisualTreeElement child in parent.GetVisualChildren())
		{
			if (child is View view && view.AutomationId == automationId)
			{
				return view;
			}

			if (FindById(child, automationId) is { } found)
			{
				return found;
			}
		}

		return null;
	}
#endif

	// Frame 194: with more than one story language the small line starts with the picked language's round flag and its name (in the app language): "Farsi · Line 4 of 41".
	private void ShowHeaderLine(RecordSetup setup, Story story, RecordPiece piece)
	{
		string line = HeaderLine(setup, story, piece);
		bool named = StoryLanguages.Current().HasChoice;
		_header.SetSubtitleFlag(named ? setup.Language : null);
		_header.Subtitle = named ? $"{StoryLanguages.NameInAppLanguage(setup.Language)}{HeaderSeparator}{line}" : line;
	}

	private string HeaderLine(RecordSetup setup, Story story, RecordPiece piece)
	{
		if (setup.Listening)
		{
			return AppResources.Format(AppResources.Record_YourRecordings, _index + 1, _pieces.Count);
		}

		if (piece.Key.Line is { } around)
		{
			return around == SpokenLine.Ending ? AppResources.RecordLines_EndingStep : AppResources.RecordLines_TitleStep;
		}

		List<RecordPiece> own = RecordLines.OwnOf(_pieces); // Slice 486: the title and ending steps are no line and no page of the book
		if (setup.Choice.Mode == RecordMode.PerCharacter)
		{
			return AppResources.Format(AppResources.Record_LineOf, own.IndexOf(piece) + 1, own.Count);
		}

		int parts = RecordSplit.PartsOf(own, piece.Key.Page);
		return parts <= 1
			? AppResources.Format(AppResources.Record_PageOf, piece.Key.Page + 1, story.Pages.Count)
			: AppResources.Format(AppResources.Record_PagePart, piece.Key.Page + 1, story.Pages.Count, RecordSplit.PartNumber(own, piece), parts);
	}

	private Border WordsCardFor(RecordSetup setup, RecordPiece piece)
	{
		if (piece.Key.Line is { } around)
		{
			return LineCardFor(setup, piece, around);
		}

		bool whole = setup.Choice.Mode == RecordMode.WholePage;
		string? says = whole ? null : RecordCard.SaysOf(setup.Book, piece.Speaker);
		RecordChip chip = _take is not null ? RecordChip.NewTake : KeptClip() is not null ? RecordChip.Recorded : RecordChip.None;
		double font = RecordCard.FittedFontSize(whole, Width > 0 ? Width : RecordCardFit.ReferenceWindowWidth, Height > 0 ? Height : RecordCardFit.ReferenceWindowHeight); // the pieces are cut once for the reference card; a smaller card shows them smaller
		bool replacesRest = _take is { } take && StoryRecordings.ReplacesBeyond(_story!, take.Piece.Key, take.Piece.Cover);
		bool widerPlays = StoryRecordings.WiderSentenceClipsOver(_story!, piece.Key, piece.Cover).Count > 0; // a kept whole-sentence clip covers this part's words: the take is not heard until it is removed
		var view = new RecordCardView(says, piece.Text, setup.Language, font, chip, Recording, replacesRest, widerPlays);
		return RecordViews.WordsCard(view, PlayOldTakeAsync, KeepOldAsync);
	}

	// Slice 486 (mock RC2 and RC3): the words to say centred under their prompt, with the take's length in its green tag.
	private Border LineCardFor(RecordSetup setup, RecordPiece piece, SpokenLine line)
	{
		RecordChip chip = _take is not null ? RecordChip.NewTake : KeptClip() is not null ? RecordChip.Recorded : RecordChip.None;
		int seconds = _story is { } story ? StoryRecordings.ClipOf(story, piece.Key)?.Seconds ?? 0 : 0;
		return RecordViews.LineCard(new RecordLineView(line, piece.Text, setup.Language, chip, TimeSpan.FromSeconds(seconds), Recording), PlayOldTakeAsync, KeepOldAsync);
	}

	// The picture over the words: the piece's page; for the title (Slice 486) the book's cover, else its first page; for the ending the last page.
	private string? PicturePathOf(Story story, RecordPiece piece)
	{
		string? file = piece.Key.Line switch
		{
			SpokenLine.Ending => story.Pages[^1].ImageFile,
			SpokenLine.Title => story.CoverImageFile ?? story.Pages[0].ImageFile,
			_ => story.Pages[piece.Key.Page].ImageFile,
		};
		string key = $"{story.Id}/{file}";
		if (_pictureKey != key)
		{
			string? picture = file is null ? null : _library.TryResolveFile(story.Id, file);
			_picturePath = picture is not null && File.Exists(picture) ? picture : null;
			_pictureKey = key;
		}

		return _picturePath;
	}

	private View Bottom()
	{
		var stack = new VerticalStackLayout { Spacing = 4, Padding = new Thickness(0, ButtonRowSpace, 0, ButtonRowSpace) };
		if (Listening)
		{
			_waveHost = new Grid(); // a fresh host each time: the old one is still a child of the stack that was cleared
			stack.Add(_waveHost);
			UpdateWave();
		}

		stack.Add(RecordViews.Controls(ButtonsFor()));
		if (Listening && KeptClip() is not null && RecordSaveRules.MayReplaceTake(Unsaved)) // Slice 735: refused while a take is unsaved, so not shown
		{
			stack.Add(RecordViews.UseDinoLink(UseDinoVoiceAsync));
		}

		return stack;
	}

	private RecordButtons ButtonsFor()
	{
		bool running = _state is RecorderState.Recording or RecorderState.Stopping;
		if (running)
		{
			_clock = RecordViews.ClockLabel();
			_clock.Text = StoryRecordings.Clock(Elapsed());
		}

		return new RecordButtons(
			Step, _playing != Playing.None, IsLast: _index >= _pieces.Count - 1, Listening, DesktopTips.IsWindows, running ? _clock : null,
			SkipAsync, StartRecordingAsync, StopByButtonAsync, RecordAgainAsync, TogglePlaybackAsync, NextAsync, Shown());
	}

	// Slice 481 (mock RC1): what shows follows the step; Starting counts as recording. Back and Done keep their space while hidden.
	private RecordRowShown Shown()
	{
		RecordRowState state = RecordStepRules.StateOf(_state, Step == RecordStep.Recorded);
		RecordRowShown shown = RecordStepRules.ShownFor(state, Onboarding is not null, Listening, Piece?.Key.Line, newTake: _take is not null);
		return Onboarding is null ? shown : shown with { Back = false }; // Slice 701: no setup page goes back (this also turns the iOS edge swipe off)
	}

	private void ShowHeaderButtons()
	{
		RecordRowShown shown = Shown();
		_header.BackHidden = !shown.Back;
		RecordSwipeBack.Allow(RecordSaveRules.EdgeSwipeAllowed(shown.Back, Unsaved)); // Slice 735: also off while a take is unsaved. review 1 #4: the iOS edge swipe pops the page like Back, so it is off while only Stop works
		_header.ButtonHidden = Onboarding is null && !shown.Done; // the onboarding has no Done at all (ButtonVisible), so there is no space to keep
		Log($"[Record] buttons skip={shown.Skip} record={shown.Record} stop={shown.Stop} redo={shown.Redo} next={shown.Next} back={shown.Back} done={shown.Done}");
	}

	private TimeSpan Elapsed() => Stopwatch.GetElapsedTime(_recordingStart);

	// ---- moving on ----

	private Task SkipAsync()
	{
		if (!Idle || Listening || Onboarding is not null || !RecordSaveRules.MayReplaceTake(Unsaved)) // Slice 362: the onboarding's recording cannot be skipped
		{
			return Task.CompletedTask;
		}

		CountLine(UsageDetail.LineSkip);
		Log($"[Record] skipped piece={_index + 1} key={Piece?.Key}");
		return GoToAsync(_index + 1);
	}

	private Task NextAsync() => _busy.RunAsync(async () =>
	{
		NextStep next = RecordStepRules.AfterNext(Idle, Step == RecordStep.Recorded, _index, _pieces.Count); // Slice 557: the decision lives in Core so a test runs it
		if (next == NextStep.Stay)
		{
			return;
		}

		CountLine(UsageDetail.LineNext);
		if (!await CommitTakeAsync(RecordSaveWhere.Next))
		{
			return; // Slice 735: the take did not save: the page stays on this line with it
		}

		await SettleUndoAsync();
		if (next == NextStep.Finish)
		{
			Log("[Record] finish");
			await FinishAsync();
			return;
		}

		await GoToAsync(_index + 1);
	});

	// Runs inside the guard (Next), so it uses the guard-free core; a Back queued meanwhile finds _popped set and does not pop again.
	private Task FinishAsync() => LeaveCoreAsync(toCaller: true); // Finish returns to where the intro was opened from

	private async Task GoToAsync(int index)
	{
		StopPlayback();
		if (index >= _pieces.Count)
		{
			await FinishAsync();
			return;
		}

		_index = Math.Clamp(index, 0, _pieces.Count - 1);
		_take = null;
		Render();
		Log($"[Record] piece={_index + 1} of {_pieces.Count} key={Piece?.Key} speaker={Piece?.Speaker} recorded={KeptClip() is not null}");
		if (Listening)
		{
			PlayKept();
		}
	}

	private Task SwipeBackAsync()
	{
		if (_index <= 0 || !Idle) // Slice 481: while recording (or starting or stopping) only Stop works, so a swipe does nothing
		{
			return Task.CompletedTask;
		}

		return _busy.RunAsync(async () =>
		{
			CountLine(UsageDetail.LineBack); // Slice 486: a swipe leaves the title or ending step the way Back does
			if (await CommitTakeAsync(RecordSaveWhere.BackSwipe))
			{
				await GoToAsync(_index - 1);
			}
		});
	}

	private void AttachSwipe(View stage)
	{
		if (!Listening)
		{
			return;
		}

		var swipe = new SwipeGestureRecognizer { Direction = SwipeDirection.Right, Threshold = (uint)SwipeThreshold };
		swipe.Swiped += async (_, _) => await RunHandlerAsync(SwipeBackAsync);
		stage.GestureRecognizers.Add(swipe);
	}

	// ---- recording ----

	private async Task RecordAgainAsync()
	{
		StopPlayback();
		await StartRecordingAsync();
	}

	private async Task StartRecordingAsync()
	{
		if (!Idle || _story is null || Piece is not { } piece)
		{
			return;
		}

		CountLine(Step == RecordStep.Recorded ? UsageDetail.LineRecordAgain : UsageDetail.LineRecord); // the button and the R key both come here
		_state = RecorderState.Starting;
		ShowHeaderButtons(); // review 2 #1: Starting counts as recording, so Back and Done go at once, not at the next Render
		try
		{
			StopPlayback();
			await BeginRecordingAsync(piece);
		}
		finally
		{
			if (_state == RecorderState.Starting)
			{
				_state = RecorderState.Idle;
				ShowHeaderButtons(); // a start that fell back (permission refused, recorder failed) gives Back and Done back
			}
		}
	}

	private async Task BeginRecordingAsync(RecordPiece piece)
	{
		if (!await EnsureMicrophoneAsync() || !_visible || _left)
		{
			return;
		}

		string temp = Path.Combine(FileSystem.CacheDirectory, StoryRecordings.NewTakeFileName());
		if (!await TryStartRecorderAsync(temp))
		{
			return;
		}

		if (!_visible || _left)
		{
			await _recorder.CancelAsync(); // the page was left while the recorder opened: the microphone does not stay open
			TryDelete(temp);
			return;
		}

		_active = new ActiveTake(piece, temp); // the take belongs to this piece from here on, whatever the page shows later
		_state = RecorderState.Recording;
		_recordingStart = Stopwatch.GetTimestamp();
		StartTimer();
		Log($"[Record] recording piece={_index + 1} key={piece.Key}");
		Render();
	}

	private async Task<bool> TryStartRecorderAsync(string temp)
	{
		RecorderStart start = await RecordRecorderRun.StartAsync(_recorder.StartAsync, temp); // Slice 557: how a start ends lives in Core so a test runs it against a fake recorder
		switch (start.Kind)
		{
			case RecorderStartKind.Started:
				return true;
			case RecorderStartKind.MicRefused:
				// no-fallback: the person is told the microphone was refused; nothing is recorded
				Debug.WriteLine($"Dino Reader was refused the microphone: {start.Error!.Message}");
				TryDelete(temp);
				await RefusedAsync();
				return false;
			default:
				// no-fallback: the person is told the recording failed; nothing is recorded
				Debug.WriteLine($"Dino Reader could not start recording: {start.Error}");
				TryDelete(temp);
				await AlertAsync(AppResources.Record_Title, AppResources.Rec_Failed, AppResources.Common_Ok);
				return false;
		}
	}

	// The microphone is asked for here and nowhere else (Slice 111); Windows asks when the recorder opens the device, so it has no request of its own.
	private async Task<bool> EnsureMicrophoneAsync()
	{
#if WINDOWS
		return true;
#else
		PermissionStatus status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
		if (status != PermissionStatus.Granted)
		{
			status = await Permissions.RequestAsync<Permissions.Microphone>();
		}

		if (status == PermissionStatus.Granted)
		{
			return true;
		}

		await RefusedAsync();
		return false;
#endif
	}

	// The microphone was refused: an alert, except in the onboarding (Slice 362, Decision 4), where the page leaves and the voice step shows its own "Microphone is off" state with Open settings.
	private async Task RefusedAsync()
	{
		if (Onboarding is not null)
		{
			MicRefused = true;
			Log("[Record] microphone refused in onboarding");
			InBackground(() => LeaveOnceAsync(toCaller: false));
			return;
		}

		await AlertAsync(AppResources.Rec_NoMicTitle, AppResources.Rec_NoMic, AppResources.Common_Ok);
	}

	private void StartTimer()
	{
		_timer ??= CreateTimer();
		_timer.Start();
	}

	private IDispatcherTimer CreateTimer()
	{
		IDispatcherTimer timer = Dispatcher.CreateTimer();
		timer.Interval = ClockTick;
		timer.Tick += (_, _) => OnTick();
		return timer;
	}

	private void OnTick()
	{
		switch (RecordRecorderRun.Tick(Recording, _playing != Playing.None))
		{
			case RecordTickAction.ShowElapsed:
				_clock.Text = StoryRecordings.Clock(Elapsed());
				break;
			case RecordTickAction.AdvancePlayback:
				_playedSeconds += ClockTick.TotalSeconds;
				UpdateWave();
				break;
		}
	}

	// Stops the recorder. A piece that has no kept clip saves the take at once; a piece that has one keeps the take as "New take" until Next, Finish, Done or Back (or "Keep the old one" drops it).
	// Returns the stop in progress, so a caller that must not go on before the recorder has stopped and the take is kept (leaving, a swipe) waits for it; with nothing recording it returns at once.
	private Task StopRecordingAsync()
	{
		if (_state == RecorderState.Recording)
		{
			_state = RecorderState.Stopping;
			ShowHeaderButtons(); // review 2 #1: Back and Done stay gone while the stop runs
			_stopTask = StopAndKeepAsync();
		}

		return _state == RecorderState.Stopping ? _stopTask : Task.CompletedTask;
	}

	// Stopping ends only after StopAsync has returned and the take is kept; the take is the piece Record was pressed on, read from the active take and never from the page's current index.
	private async Task StopAndKeepAsync()
	{
		_timer?.Stop();
		ActiveTake active = _active!;
		_active = null;
		try
		{
			TimeSpan length = await RecordRecorderRun.StopAsync(_recorder.StopAsync, StopTimeout); // review 2 #3: a recorder that never returns ends as a failed recording, so the page can be left
			await KeepTakeAsync(new Take(active.Piece, active.Path, length));
		}
		catch (Exception ex)
		{
			// no-fallback: the person is told the recording failed; nothing is saved
			Debug.WriteLine($"Dino Reader could not save the recording: {ex}");
			await CancelRecorderAsync(); // review 3 #1: a recorder that did not stop is cancelled before its file is deleted, so no native session stays open on it
			if (_take?.Path != active.Path)
			{
				TryDelete(active.Path); // a take that failed to save stays as the New take
				if (_visible)
				{
					await AlertAsync(AppResources.Record_Title, AppResources.Rec_Failed, AppResources.Common_Ok); // the recorder itself failed: there is no take
				}
			}
			else if (_visible && !_left)
			{
				await ResolveUnsavedAsync(RecordSaveWhere.First, leaving: false); // Slice 735: a take that did not save is told, with Try again; leaving asks for itself
			}
		}
		finally
		{
			_state = RecorderState.Idle;
			if (_visible)
			{
				Render();
			}
		}
	}

	private async Task CancelRecorderAsync()
	{
		await RecordRecorderRun.CancelAsync(_recorder.CancelAsync, StopTimeout, ex => Debug.WriteLine($"Dino Reader could not cancel the recorder: {ex}"));
	}

	// Clips already in the book that share a sentence with a piece: a clip of exactly that piece, or a legacy whole-page one, a part or a line cut differently (Slice 279). They are the "old take"
	// of a new recording and go only when it is committed.
	// Slice 395: a part piece's old take is a part clip that shares one of its parts; an older sentence clip over the same words stays (it and a part clip never replace each other).
	private IReadOnlyList<StoryClipKey> OldClipsOf(StoryClipKey key) =>
		_story is { } story ? StoryRecordings.Clips(story).Select(c => c.Key).Where(k => k.Overlaps(key)).ToList() : [];

	private async Task KeepTakeAsync(Take take)
	{
		if (OldClipsOf(take.Piece.Key).Count == 0)
		{
			await SaveFirstTakeAsync(take);
			return;
		}

		if (Unsaved)
		{
			await SaveFirstTakeAsync(take); // Slice 735: a take recorded over one that did not save is saved at once too, so the failed one goes with it (Decision 3)
			return;
		}

		TryDelete(_slot.Hold(take)?.Path); // one take back only: the earlier new take goes, the kept clip stays the "Old take"
		Log($"[Record] new-take piece={_index + 1} key={take.Piece.Key} seconds={StoryRecordings.WholeSeconds(take.Length)}");
	}

	// A piece with no clip yet saves its take at once; a failed save keeps the take as the unsaved New take (Slice 735), so the person is told and can save it again.
	private async Task SaveFirstTakeAsync(Take take)
	{
		try
		{
			await SaveTakeAsync(take);
		}
		catch
		{
			// no-fallback: the take is kept as the unsaved New take and the failure is rethrown, so the person is told the recording was not saved
			TryDelete(_slot.HoldUnsaved(take)?.Path);
			throw;
		}

		TryDelete(_slot.Saved(take)?.Path); // Slice 735: a take that did not save earlier is not the clip any more: it and its file go
	}

	// Commits the waiting take (Next, Finish, the swipe back, leaving). True when nothing unsaved is left, so the page may go on; a take that did not save keeps the page where it is (Slice 735, Decisions 1 and 2).
	private async Task<bool> CommitTakeAsync(RecordSaveWhere where, bool leaving = false)
	{
		if (_slot.TakeForSave() is not { } take)
		{
			return true;
		}

		try
		{
			await SaveTakeAsync(take);
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: the person is told the recording was not saved; the old clips and their files stay, and the take file stays as the unsaved New take (Try again can save it)
			Debug.WriteLine($"Dino Reader could not keep the new take: {ex}");
			_slot.HoldUnsaved(take);
		}

		return await ResolveUnsavedAsync(where, leaving);
	}

	// Tells the person the take was not saved (Slice 735): Try again saves it again, Not now stays on the line with the take; when leaving the other choice is Leave without saving, the only way a take is dropped.
	// True when no unsaved take is left. A page the system popped (not visible) cannot ask: the take file stays where it is, never deleted here.
	private async Task<bool> ResolveUnsavedAsync(RecordSaveWhere where, bool leaving)
	{
		if (_visible)
		{
			Render(); // the take shows as the New take, so it can be played, and the edge swipe goes off
		}

		_lastSaveWhere = where;
		CountSave(where, RecordSaveOutcome.Shown);
		while (_slot.Take is { } take && Unsaved)
		{
			if (!_visible)
			{
				Log($"[Record] unsaved take kept, page not visible key={take.Piece.Key}");
				return false;
			}

			string message = RecordSaveRules.LeaveAsks(leaving) ? AppResources.Rec_NotSavedLeave : AppResources.Rec_NotSaved;
			string accept = leaving ? AppResources.Rec_LeaveWithoutSaving : AppResources.Rec_TryAgain; // leaving: only the pressed accept button drops the take, a dismissal (back, tap outside) answers false and tries again
			string cancel = leaving ? AppResources.Rec_TryAgain : AppResources.Rec_NotNow;
			bool answer = await ConfirmAsync(AppResources.Record_Title, message, accept, cancel);
			if (RecordSaveRules.DropsTake(leaving, answer))
			{
				return LeaveUnsaved(where);
			}

			if (!RecordSaveRules.TriesAgain(leaving, answer))
			{
				return false;
			}

			bool saved = await TryAgainAsync();
			CountSave(where, saved ? RecordSaveOutcome.RetrySaved : RecordSaveOutcome.RetryFailed);
		}

		return RecordSaveRules.MayMoveOn(Unsaved);
	}

	private async Task<bool> TryAgainAsync()
	{
		if (_slot.TakeForSave() is not { } take)
		{
			return true;
		}

		try
		{
			await SaveTakeAsync(take);
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: still not saved; the take stays unsaved and the person is asked again
			Debug.WriteLine($"Dino Reader could not keep the new take again: {ex}");
			_slot.HoldUnsaved(take);
			return false;
		}
	}

	// The person chose Leave without saving: the take and its file go.
	private bool LeaveUnsaved(RecordSaveWhere where)
	{
		TryDelete(_slot.Drop()?.Path);
		CountSave(where, RecordSaveOutcome.LeftUnsaved);
		Log("[Record] left unsaved by choice");
		return true;
	}

	private void CountSave(RecordSaveWhere where, RecordSaveOutcome outcome)
	{
		if (_story is { } story && _setup is { } setup)
		{
			_usage.Record(UsageEventName.RecordSaveFailed, story, RecordSaveRules.Detail(where, outcome), setup.Language);
		}
	}

	private async Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
	{
		_alerts++;
		try
		{
			return await LockHolds.WhileAsync("alert", () => DisplayAlertAsync(title, message, accept, cancel));
		}
		finally
		{
			_alerts--;
		}
	}

#if DEBUG
	/// <summary>Debug test hook (<c>record-state clips=fail-next-save</c>): the next save of a take fails once, so a flow can see the unsaved take's message.</summary>
	internal static bool FailNextSave { get; set; }
#endif

	// Slice 143: saving shows the wait overlay if it takes over 500 ms; there is no Cancel, a half-saved recording is worse than waiting.
	private async Task SaveTakeAsync(Take take)
	{
		_wait.Begin(WaitStage.Saving, AppResources.Wait_Saving, canCancel: false);
		try
		{
#if DEBUG
			if (FailNextSave)
			{
				FailNextSave = false;
				throw new IOException("Debug test hook: this save fails");
			}
#endif
			await CommitAsync(take);
		}
		finally
		{
			_wait.End();
		}
	}

	// The one place a take becomes a clip (design 2). The take goes into a file with a fresh name (nothing is overwritten), the story is saved once with the new clip added and the replaced clips removed
	// (on top of the latest stored one: the reading page may have saved its own switches meanwhile), and only after that save are the replaced files deleted. If the save fails the new file goes and the old
	// clips and files are untouched.
	private async Task CommitAsync(Take take)
	{
		StoryClipKey key = take.Piece.Key;
		string storyId = _story!.Id;
		Func<string, Task>? afterPlaced = Onboarding is null ? null : file => OnboardingTryStore.AddAsync(_library, storyId, key, file); // Slice 362: the try is owned from this moment, before the story names the clip, so a kill in between still finds the file
		TakeCommitted committed = await RecordTakeCommit.CommitAsync(_library, storyId, _story!, key, take.Piece.Cover, take.Path, take.Length, afterPlaced); // Slice 557: the steps live in Core so a test runs them
		string fileName = committed.FileName;
		_story = committed.Story; // the story is saved: from here on nothing below can make this recording "fail"
		TryDelete(take.Path);
		await RecordTakeCommit.DeleteReplacedAsync(_library, storyId, committed.ReplacedFiles, (name, ex) => Debug.WriteLine($"Dino Reader could not delete a replaced recording file {name}: {ex.Message}")); // the recording is saved; an orphan a later read can adopt again is named in the log
		Log($"[Record] saved key={key} file={fileName} seconds={StoryRecordings.WholeSeconds(take.Length)} clips={StoryRecordings.Count(committed.Story)} replacedFiles={committed.ReplacedFiles.Count} replacesBeyond={committed.ReplacesBeyond}"); // the card's warning is from the page's earlier story; this is the commit-time answer, so a late orphan reaching past the key is on record
		CountLine(key, UsageDetail.LineRecorded);
		CountFirstRecording(committed.First && key.Line is null, committed.Story, key.Language); // Slice 486: the title and the ending are no pages of the book; record_line counts them
	}

	// Which kind of book and how many of its clips are recorded, as a bucket (Slice 134); a re-recorded piece is not counted again.
	private void CountFirstRecording(bool first, Story updated, string language)
	{
		if (first)
		{
			_usage.Record(UsageEventName.RecordingMade, updated, UsageDetail.PagesBucket(StoryRecordings.CountOfPages(updated, language))); // Slice 286: the progress in the language just recorded
		}
	}

	// "Keep the old one" (frame 191): the new take is dropped and the kept clip stays.
	private Task KeepOldAsync()
	{
		if (_take is { } take)
		{
			if (Unsaved)
			{
				CountSave(_lastSaveWhere, RecordSaveOutcome.LeftUnsaved); // Slice 735: the person chose to drop the take that did not save
			}

			CountLine(UsageDetail.LineKeepOld);
			StopPlayback();
			TryDelete(take.Path);
			_slot.Drop();
			Log($"[Record] kept-old piece={_index + 1} key={Piece?.Key}");
			Render();
		}

		return Task.CompletedTask;
	}

	// ---- playing ----

	private Task TogglePlaybackAsync()
	{
		if (_playing != Playing.None)
		{
			StopPlayback();
			Render();
			return Task.CompletedTask;
		}

		CountLine(UsageDetail.LinePlay);
		if (_take is { } take)
		{
			PlayFile(take.Path, Playing.Take);
		}
		else
		{
			PlayKept();
		}

		return Task.CompletedTask;
	}

	private Task PlayOldTakeAsync()
	{
		CountLine(UsageDetail.LinePlayOld);
		if (_playing != Playing.None)
		{
			StopPlayback();
		}

		if (PathOf(KeptClip() ?? (Piece is { } shown ? OldClipsOf(shown.Key).Select(k => (StoryClipKey?)k).FirstOrDefault() : null)) is { } path)
		{
			PlayFile(path, Playing.OldClip);
		}

		return Task.CompletedTask;
	}

	private void PlayKept()
	{
		if (KeptPath() is { } path)
		{
			PlayFile(path, Playing.Clip);
		}
	}

	private string? KeptPath() => PathOf(KeptClip());

	private string? PathOf(StoryClipKey? clip)
	{
		if (clip is not { } key || _story is null)
		{
			return null;
		}

		string storyId = _story.Id;
		string? path = _library.TryResolveFile(storyId, StoryRecordings.FileOf(_story, key, name => _library.TryResolveFile(storyId, name) is { } p && File.Exists(p)));
		return path is not null && File.Exists(path) ? path : null;
	}

	private void PlayFile(string path, Playing what)
	{
		try
		{
			_player.Play(path, () => MainThread.BeginInvokeOnMainThread(OnPlaybackEnded), () => MainThread.BeginInvokeOnMainThread(OnPlaybackEnded));
		}
		catch (Exception ex)
		{
			// no-fallback: the preview of a recording is not played; no other sound is used
			Debug.WriteLine($"Dino Reader could not play the recording: {ex}");
			return;
		}

		_playing = what;
		_playedSeconds = 0;
		StartTimer();
		Render();
	}

	private void OnPlaybackEnded()
	{
		_playing = Playing.None;
		_timer?.Stop();
		Render();
	}

	private void StopPlayback()
	{
		if (_playing != Playing.None)
		{
			_player.Stop();
			_playing = Playing.None;
			if (!Recording)
			{
				_timer?.Stop();
			}
		}
	}

	private void UpdateWave()
	{
		double seconds = KeptClip() is { } key && _story is not null ? Math.Max(1, StoryRecordings.ClipOf(_story, key)?.Seconds ?? 1) : 1;
		_waveHost.Children.Clear();
		_waveHost.Add(RecordViews.Wave(_playing == Playing.None ? 0 : _playedSeconds / seconds));
	}

	// ---- "Use Dino's voice" (frame 190) ----

	// The piece is only marked as Dino's voice (it leaves the walk, the Undo toast shows): nothing is saved or deleted until the 4 second window is over, so Undo has no IO and cannot race or fail.
	// The removal is committed once, by SettleUndoAsync: when the window ends, or on the next action or leaving the page.
	private Task UseDinoVoiceAsync() => RunHandlerAsync(() => _busy.RunAsync(GiveBackToDinoAsync)); // a second tap while the first is running is dropped

	// An async-void tap must never throw: whatever fails here is logged and the page carries on.
	private static async Task RunHandlerAsync(Func<Task> handler)
	{
		try
		{
			await handler();
		}
		catch (Exception ex)
		{
			// no-fallback: a tap on this page that fails changes nothing the person has recorded
			Debug.WriteLine($"Dino Reader record page action failed: {ex}");
		}
	}

	private async Task GiveBackToDinoAsync()
	{
		if (!Idle || Piece is not { } piece || KeptClip() is not { } key || !RecordSaveRules.MayReplaceTake(Unsaved)) // Slice 735: never over a take that did not save
		{
			return;
		}

		await SettleUndoAsync(); // a second Use Dino's voice commits the first one first
		StopPlayback();
		PageRecording? recording = _story is { } current ? StoryRecordings.ClipOf(current, key) : null; // the settle above may have saved the story
		if (recording is null)
		{
			return;
		}

		CountLine(UsageDetail.LineUseDino);
		var undo = new Undo(key, recording, piece, _index, new CancellationTokenSource());
		_undo = undo;
		_pieces.RemoveAt(_index);
		DropPendingTake();
		Log($"[Record] use-dino key={key}");
		_toastHost.Children.Clear();
		_toastHost.Add(RecordViews.UndoToast(AppResources.Record_UseDino, UndoAsync));
		InBackground(() => EndUndoWindowAsync(undo));
		if (_pieces.Count == 0)
		{
			return; // nothing recorded is left to walk: the screen closes when the window ends
		}

		_index = Math.Min(_index, _pieces.Count - 1);
		Render();
		PlayKept();
	}

	// The piece given back to Dino had a new take waiting: it goes with the clip, file and all.
	private void DropPendingTake()
	{
		if (_take is { } take)
		{
			TryDelete(take.Path);
			_take = null;
		}
	}

	private async Task EndUndoWindowAsync(Undo undo)
	{
		try
		{
			await Task.Delay(UndoWindow, undo.Window.Token);
		}
		catch (OperationCanceledException)
		{
			// no-fallback: the window was ended early (Undo, or leaving the page), which settles it itself
			return;
		}

		await MainThread.InvokeOnMainThreadAsync(() => RunHandlerAsync(() => CommitWhenWindowEndsAsync(undo)));
	}

	// Goes through the page's serialized path and waits for a running action instead of dropping: the removal is never lost.
	private async Task CommitWhenWindowEndsAsync(Undo undo)
	{
		await _busy.RunWhenFreeAsync(async () =>
		{
			if (_undo == undo) // Undo, the next action or leaving may have settled it meanwhile
			{
				await SettleUndoAsync();
			}
		});
		if (_pieces.Count == 0 && !_left)
		{
			await LeaveOnceAsync(toCaller: false); // the one leave: waits for a running action, and does nothing when the page is already leaving
		}
	}

	// Commits the removal: ends the window, saves the story without the clip, then deletes its file. Called when the window runs out, on the next action and on leaving.
	// A second caller while the commit runs waits for the same one, so the intro never reads the book before it is saved.
	private Task SettleUndoAsync()
	{
		if (_undo is not { } undo)
		{
			return _settle ?? Task.CompletedTask;
		}

		_undo = null;
		return _settle = CommitRemovalAsync(undo);
	}

	private async Task CommitRemovalAsync(Undo undo)
	{
		await undo.Window.CancelAsync();
		_toastHost.Children.Clear();
		if (_story is not { } shown)
		{
			return;
		}

		try
		{
			_story = await RecordTakeCommit.RemoveClipAsync(_library, shown, undo.Key); // Slice 557: the removal save lives in Core; only after the save: a failed save keeps the clip in the story and on disk
		}
		catch (Exception ex)
		{
			// no-fallback: any failure (a disk error, an unreadable story) keeps the clip in the story and its file on disk, nothing is lost; it shows again next time the book is opened.
			// The task must not fault: every later settle, Next and leaving awaits it, and the user could not leave the screen.
			Debug.WriteLine($"Dino Reader could not save the removal of a recording: {ex.Message}");
			Log($"[Record] use-dino-failed key={undo.Key}");
			return;
		}

		await DeleteGivenBackFileAsync(shown.Id, undo, _story!);
	}

	private async Task DeleteGivenBackFileAsync(string storyId, Undo undo, Story saved)
	{
		try
		{
			string name = StoryRecordings.FileOf(undo.Recording, undo.Key);
			if (StoryRecordings.IsReferenced(saved, name))
			{
				return; // another clip (any language) still names this file: it stays
			}

			await _library.DeleteFileAsync(storyId, name);
			Log($"[Record] use-dino-settled key={undo.Key}");
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: the clip is already out of the story; a file that cannot be deleted now is never read
			Debug.WriteLine($"Dino Reader could not delete a recording: {ex.Message}");
		}
	}

	// Undo inside the window only clears the mark: no IO. It waits for a running action instead of being dropped.
	private Task UndoAsync() => RunHandlerAsync(() => _busy.RunWhenFreeAsync(RestoreClipAsync));

	private async Task RestoreClipAsync()
	{
		if (_undo is not { } undo || !RecordSaveRules.MayReplaceTake(Unsaved)) // Slice 735: Undo moves to another piece, which would leave a take that did not save behind
		{
			return; // the removal was already committed
		}

		_undo = null;
		await undo.Window.CancelAsync();
		_toastHost.Children.Clear();
		_pieces.Insert(Math.Min(undo.Index, _pieces.Count), undo.Piece);
		_index = Math.Min(undo.Index, _pieces.Count - 1);
		CountLine(undo.Key, UsageDetail.LineUndo);
		_take = null;
		StopPlayback();
		Log($"[Record] undo key={undo.Key}");
		Render();
		PlayKept();
	}

	// ---- Windows keys (frame 184) ----

	bool IRecordKeys.HandleRecordKey(RecordKey key)
	{
		if (_alerts > 0 || _waitOverlay.IsVisible)
		{
			return key == RecordKey.Leave; // an alert or the wait overlay is up: the keys belong to it, and Esc is swallowed so it cannot pop the page behind the dialog
		}

		if (key == RecordKey.Leave)
		{
			if (Onboarding is not null)
			{
				return true; // Slice 701: no setup page goes back; "Skip this step" is the way out
			}

			if (!Idle)
			{
				Log("[Record] key Leave ignored while recording");// review 3 #2: also while starting or stopping, like the back button // Slice 481: only Stop works while recording
				return true;
			}

			InBackground(() => LeaveByButtonAsync(toCaller: false)); // Esc is Back; the one leave waits for a running action and never throws
			return true;
		}

		if (_busy.IsBusy || _setup is null)
		{
			return false;
		}

		switch (key)
		{
			case RecordKey.Record when Recording:
				InBackground(StopByButtonAsync);
				return true;
			case RecordKey.Record when Idle && !Listening && (Shown().Record || Shown().Redo): // review 3 #7: never while listening; review 1 #8: R follows the Record or Record again button that is drawn (also while listening)
				InBackground(StartRecordingAsync);
				return true;
			case RecordKey.Play when Shown().Play && Idle:
				InBackground(TogglePlaybackAsync);
				return true;
			case RecordKey.Skip when Shown().Skip && Idle: // Slice 481: a key whose button is hidden does nothing
				InBackground(SkipAsync);
				return true;
			case RecordKey.Next when Shown().Next && Idle:
				InBackground(NextAsync);
				return true;
			default:
				return false;
		}
	}

	// ---- files ----

	// A take left in the cache by an app that was killed mid-take is not a recording: it is deleted when the screen opens.
	private static void DeleteStrayTakes()
	{
		try
		{
			foreach (string path in Directory.GetFiles(FileSystem.CacheDirectory, $"{StoryRecordings.TakePrefix}-*").Where(p => StoryRecordings.IsTakeFileName(Path.GetFileName(p))))
			{
				TryDelete(path);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: cache cleanup, nothing the person gets changes
			Debug.WriteLine($"Dino Reader could not look for stray takes: {ex.Message}");
		}
	}

	private static void TryDelete(string? path)
	{
		try
		{
			if (path is not null)
			{
				File.Delete(path);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// no-fallback: temp file cleanup, nothing the person gets changes
			Debug.WriteLine($"Dino Reader could not remove a temporary recording: {ex.Message}");
		}
	}
}
