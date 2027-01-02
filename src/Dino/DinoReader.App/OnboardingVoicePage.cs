using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;

namespace DinoReader;

/// <summary>
/// Step 4 of the first run, "Read Pip's line" (Slice 701 part B, board i8_O5): the grown-up may read one line of the bundled page and sees that the voice stays on this device.
/// Record, Stop and the step is over; Skip and a refused microphone go on too. The try is one file in the cache, never part of a book, and is deleted when the step ends (<see cref="OnboardingRoute.VoiceDoneAsync"/>) and before the page is ever shown again.
/// On Windows and an open foldable the picture is on the left and all the rest on the right (Slice 701 part E). Android and iOS ask for the microphone on the first press; Windows asks by itself when the recorder opens the device.
/// </summary>
internal sealed class OnboardingVoicePage : OnboardingSamplePage
{
	private const string TryName = "onboarding-try.m4a";
	private const double Gap = 12;
	private const double PairedGap = 10;
	private const double CardCorner = 16;
	private const double LineSize = 18;
	private const double LineWideSize = 20;
	private const double RecordSize = 72;
	private const double RecordWideSize = 84;
	private const double RecordEdge = 4;
	private const double MicSize = 30;
	private const double MicWideSize = 35;
	private const double StopSize = 24;
	private const double StopCorner = 5;
	private const double PrivacySize = 14;
	private const double PrivacyWideSize = 15;
	private const string PrivacyInk = "#5a5470";
	private static readonly TimeSpan FinishWait = TimeSpan.FromSeconds(10);

	private readonly IMicRecorder _recorder;
	private readonly Func<bool, Task> _done;
	private readonly BusyGuard _busy = new();
	private readonly WaitOverlay _waitOverlay = DinoWait.OverPage();
	private readonly WaitController _wait;
	private readonly Label _line;
	private readonly Border _face;
	private readonly Button _record = new() { AutomationId = "OnboardingRecord", BackgroundColor = Colors.Transparent, BorderWidth = 0, Padding = 0 };
	private readonly IconView _mic = new() { Kind = IconKind.Mic, Color = Colors.White, StrokeWidth = 2.4, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
	private readonly Border _stop = new() { WidthRequest = StopSize, HeightRequest = StopSize, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = StopCorner }, BackgroundColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, IsVisible = false };
	private readonly Button _skip;
	private readonly Label _privacy;
	private readonly IconView _lock;
	private readonly VerticalStackLayout _recordBlock = new();
	private readonly Grid _foot = new() { FlowDirection = FlowDirection.LeftToRight };
	private RecorderState _state = RecorderState.Idle;
	private bool _left;

	/// <summary><paramref name="language"/> is the main story language; <paramref name="done"/> runs once, with true when a take was recorded.</summary>
	public OnboardingVoicePage(OnboardingSample sample, string picturePath, IMicRecorder recorder, string language, Func<bool, Task> done)
		: base("OnboardingVoice", "voice", AppResources.Format(AppResources.Onboarding_VoiceTitle, sample.Character))
	{
		_recorder = recorder;
		_done = done;
		string held = sample.Held(language);
		_line = new Label { Text = sample.CharacterLine(held), FontFamily = DinoFonts.ReadingFor(held), TextColor = DinoTokens.Get(DinoTokens.Ink), FlowDirection = DinoFonts.IsRightToLeft(held) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight, AutomationId = "OnboardingLine" };
		_face = new Border { StrokeThickness = 0, Content = new Grid { Children = { _mic, _stop } } };
		_skip = OnboardingText.SkipStepButton(() => BackgroundWork.Run(FallbackArea.Ui, SkipAsync, FallbackReason.TapFailed));
		_lock = new IconView { Kind = IconKind.Lock, Color = Color.FromArgb(PrivacyInk), StrokeWidth = 2, VerticalOptions = LayoutOptions.Center };
		_privacy = new Label { Text = OnboardingText.StaysTitle(), TextColor = Color.FromArgb(PrivacyInk), FontFamily = DinoFonts.ForText(OnboardingText.StaysTitle(), DinoFonts.Ui), VerticalOptions = LayoutOptions.Center };
		_record.Clicked += (_, _) => PressRecord(); // no-tap-count: PressRecord counts Record or Stop through UiUsage.CountThenRun
		_wait = new WaitController(_waitOverlay);
		Content = new Grid { Children = { Build(new OnboardingPicture(picturePath), BuildFoot(), OnboardingStep.Voice, footFills: true), _waitOverlay } };
		ShowState(RecorderState.Idle);
	}

	// The line's card, the record button with the privacy line under it, and Skip: beside the button in one column (i8_O5), under everything on a paired page (win_O5, duo_O5).
	private Grid BuildFoot()
	{
		var card = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = CardCorner }, BackgroundColor = Colors.White, Padding = new Thickness(14, 12), Content = _line };
		// The words take the rest of the row and are centred with the lock before them; a long language wraps instead of running off a small phone.
		var privacy = new FlexLayout { Direction = Microsoft.Maui.Layouts.FlexDirection.Row, JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Center, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center, Children = { _lock, _privacy } };
		_privacy.Padding = new Thickness(6, 0); // padding, never a margin: a FlexLayout counts an item's margin twice
		FlexLayout.SetShrink(_lock, 0);
		_recordBlock.Children.Add(new Grid { HorizontalOptions = LayoutOptions.Center, Children = { _face, _record } });
		_recordBlock.Children.Add(privacy);
		_foot.Children.Add(card);
		_foot.Children.Add(_recordBlock); // added before Skip: Windows gives the page's first focus to the first button added; the rows place them
		_foot.Children.Add(_skip);
		Grid.SetRow(_recordBlock, 1);
		_foot.SizeChanged += (_, _) => CapSkip();
		return _foot;
	}

	private void PlaceFoot(bool paired, PairedSizes sizes, double record)
	{
		_foot.RowDefinitions = paired
			? [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)]
			: [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)];
		_foot.RowSpacing = paired ? PairedGap : Gap;
		_recordBlock.Spacing = paired ? sizes.RecordGap : Gap;
		_recordBlock.VerticalOptions = paired ? LayoutOptions.Center : LayoutOptions.Start;
		OnboardingText.SizeSkip(_skip, wide: !paired && record > RecordSize, ownRow: paired);
		Grid.SetRow(_skip, paired ? 2 : 1);
		_skip.HorizontalOptions = paired ? LayoutOptions.Fill : LayoutOptions.Start;
		_skip.VerticalOptions = LayoutOptions.Start;
		_skip.Margin = new Thickness(0, paired ? 0 : (record - _skip.HeightRequest) / 2, 0, 0); // level with the middle of the record button beside it
		CapSkip();
	}

	// Beside the record button (not paired) Skip gets only the room left of the button's edge, so a long word in a large system font never reaches over it (Slice 750 P2).
	private void CapSkip()
	{
		bool beside = _foot.RowDefinitions.Count == 2 && _foot.Width > 0;
		_skip.MaximumWidthRequest = beside ? Math.Max(1, (_foot.Width - _record.WidthRequest) / 2 - Gap) : double.PositiveInfinity;
	}

	protected override void Place(OnboardingShape shape)
	{
		bool wide = shape.Mode == OnboardingMode.Centred;
		PairedSizes sizes = OnboardingLayout.PairedSizesOf(shape);
		double size = shape.Paired ? sizes.Record : wide ? RecordWideSize : RecordSize;
		_line.FontSize = wide ? LineWideSize : LineSize;
		_face.WidthRequest = _face.HeightRequest = _record.WidthRequest = _record.HeightRequest = size;
		_face.StrokeShape = new RoundRectangle { CornerRadius = size / 2 };
		_record.CornerRadius = (int)(size / 2);
		_mic.Size = shape.Paired ? sizes.Mic : wide ? MicWideSize : MicSize;
		_lock.Size = _privacy.FontSize = wide ? PrivacyWideSize : PrivacySize;
		_privacy.Text = OnboardingText.StaysTitle();
		_privacy.FontFamily = DinoFonts.ForText(_privacy.Text, DinoFonts.Ui); // a fold that is reported after the page was built makes the device a phone
		PlaceFoot(shape.Paired, sizes, size);
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		UiScreen.Show(UiScreens.RecordIntro, this);
		Log("enter");
	}

	private static string TryPath => System.IO.Path.Combine(FileSystem.CacheDirectory, TryName);

	/// <summary>Deletes the try's file; nothing happens when there is none.</summary>
	public static void DeleteTry()
	{
		try
		{
			File.Delete(TryPath);
		}
		catch (Exception ex)
		{
			DinoFallbacks.Report(FallbackArea.Library, FallbackReason.OnboardingTryNotDeleted); // the file stays in the cache; the next setup step or shelf visit tries again
			System.Diagnostics.Debug.WriteLine($"Dino Reader could not delete the onboarding try file: {ex}");
		}
	}

	// ---- Record and Stop ----

	private void PressRecord() => UiUsage.CountThenRun(_record, _state == RecorderState.Recording ? UiControls.Stop : UiControls.Record,
		() => BackgroundWork.Run(FallbackArea.Ui, RecordOrStopAsync, FallbackReason.TapFailed));

	private Task RecordOrStopAsync() => _busy.RunAsync(async () =>
	{
		if (_left)
		{
			return;
		}

		if (_state == RecorderState.Recording)
		{
			await StopAsync();
		}
		else if (_state == RecorderState.Idle)
		{
			await StartAsync();
		}
	});

	// Slice 834 B1: the Windows VM runs a Release package where Debug output is invisible, so the finish path also writes to window-trace.log (read back by dino-onboarding-keys.ps1).
	private static void Trace(string line)
	{
#if WINDOWS
		WindowTrace.Write($"Dino voice step: {line}");
#endif
	}

	private async Task StartAsync()
	{
		Trace("start begin");
		ShowState(RecorderState.Starting);
		if (!await EnsureMicrophoneAsync())
		{
			await RefusedAsync();
			return;
		}

		RecorderStart start = await RecordRecorderRun.StartAsync(_recorder.StartAsync, TryPath);
		Trace($"start result {start.Kind}");
		if (start.Kind == RecorderStartKind.MicRefused)
		{
			await RefusedAsync();
			return;
		}

		if (start.Kind != RecorderStartKind.Started)
		{
			ShowState(RecorderState.Idle);
			Log($"recorder failed {start.Error}");
			Trace("alert shown");
			await DisplayAlertAsync(AppResources.Record_Title, AppResources.Rec_Failed, AppResources.Common_Ok);
			Trace("alert closed");
			return;
		}

		ShowState(RecorderState.Recording);
		Log("recording");
		if (!InFront)
		{
			await DropTakeAsync(); // the app went to the background while the recorder was starting
		}
	}

	// A refused microphone never holds setup up: the step is passed over, as with Skip.
	private Task RefusedAsync()
	{
		Log("microphone refused");
		return LeaveAsync(tried: false);
	}

	private static async Task<bool> EnsureMicrophoneAsync()
	{
#if WINDOWS
		return await Task.FromResult(true);
#else
		return await Permissions.CheckStatusAsync<Permissions.Microphone>() == PermissionStatus.Granted
			|| await Permissions.RequestAsync<Permissions.Microphone>() == PermissionStatus.Granted;
#endif
	}

	private async Task StopAsync()
	{
		ShowState(RecorderState.Stopping);
		bool saved = await _wait.RunAsync(WaitStage.Saving, AppResources.Wait_Saving, canCancel: false, _ => FinishTakeAsync());
		Log(saved ? "recorded" : "not recorded");
		await LeaveAsync(saved);
	}

	private async Task<bool> FinishTakeAsync()
	{
		try
		{
			await RecordRecorderRun.StopAsync(_recorder.StopAsync, FinishWait);
			return true;
		}
		catch (Exception ex)
		{
			// no-fallback: a try that could not be finished is thrown away like any other, and setup goes on; the step counts as passed over
			Log($"stop failed: {ex.Message}");
			await CancelRecorderAsync();
			return false;
		}
	}

	private Task CancelRecorderAsync() => RecordRecorderRun.CancelAsync(_recorder.CancelAsync, FinishWait, ex => Log($"cancel failed: {ex.Message}"));

	private async Task DropTakeAsync()
	{
		ShowState(RecorderState.Stopping);
		await CancelRecorderAsync();
		DeleteTry();
		ShowState(RecorderState.Idle);
		Log("take dropped");
	}

	// In the background the microphone is let go: the take is thrown away and Record is offered again.
	protected override void OnHidden()
	{
		if (_state == RecorderState.Recording && !_left)
		{
			BackgroundWork.Run(FallbackArea.Ui, DropTakeAsync);
		}
	}

	private void ShowState(RecorderState state)
	{
		_state = state;
		bool recording = state is RecorderState.Recording or RecorderState.Stopping;
		_mic.IsVisible = !recording;
		_stop.IsVisible = recording;
		_face.BackgroundColor = DinoTokens.Get(recording ? DinoTokens.Danger : DinoTokens.Coral);
		_face.Shadow = recording ? null! : new Shadow { Brush = DinoTokens.Get(DinoTokens.CoralEdge), Offset = new Point(0, RecordEdge), Radius = 0, Opacity = 1 };
		SemanticProperties.SetDescription(_record, recording ? AppResources.Rec_Stop : AppResources.Rec_Start);
	}

	// ---- Skip, the end of the step and the keys ----

	private Task SkipAsync()
	{
		Trace("skip pressed");
		return _busy.RunWhenFreeAsync(async () =>
		{
			Trace("skip got the guard");
			await SkipWhenFreeAsync();
		});
	}

	private async Task SkipWhenFreeAsync()
	{
		if (_left)
		{
			return;
		}

		if (_state == RecorderState.Recording)
		{
			await DropTakeAsync();
		}

		Log("skip");
		await LeaveAsync(tried: false);
	}

	private async Task LeaveAsync(bool tried)
	{
		_left = true;
		Trace($"leave tried={tried}");
		try
		{
			await _done(tried);
			Trace("done returned");
		}
		catch (Exception ex)
		{
			Trace($"done threw {ex.GetType().Name}: {ex.Message}");
			throw;
		}
	}

	// Windows: Enter records and stops, with Record focused too: the keyboard hook sees the key first and marks it used, so the button does not act again. Skip, focused with Tab, takes Enter itself; Space is the focused button's.
	protected override bool OnKey(DinoKeyAction action)
	{
		if (action != DinoKeyAction.PickContinue || _skip.IsFocused)
		{
			return false;
		}

		PressRecord();
		return true;
	}
}
