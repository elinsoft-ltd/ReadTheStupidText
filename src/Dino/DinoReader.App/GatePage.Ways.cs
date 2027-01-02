using System.Globalization;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Waiting;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>
/// Slice 826 part D: the lock opens by the ways the family chose (the boards LockFace, LockFaceNo, PassEnter and PassForgot). <see cref="LockFlow"/> decides which way is asked and what is left when one fails; this part draws it and asks the phone.
/// With nothing saved none of this runs: the gate is the hold and the sum, as before. The hold and the sum is a way too, and its own step stays in the other files.
/// </summary>
public partial class GatePage
{
	private const double WaySheetTop = 22; // the boards with no step bars start lower than the hold (18)
	private const double SheetTop = 18;
	private const double SheetBottom = 26;
	private const double WayTitleLift = -8;
	private static readonly TimeSpan WaitTick = TimeSpan.FromSeconds(1);
	private static readonly TimeSpan BoxLimit = TimeSpan.FromSeconds(5);

	private readonly LockWayCounts _wayCounts = UiUsage.LockWayCounts();
	private readonly PasscodeTyping _typing = new();
	private readonly List<Button> _wayButtons = [];
	private LockWays? _ways; // null: nothing was chosen, the gate is the hold and the sum
	private LockFlow? _flow; // null until the phone answered what it can do
	private BiometricName _faceName = BiometricName.None;
	private IDeviceUnlock? _unlock;
	private WaitController? _lockWait;
	private PasscodeEnterView? _passcode;
	private PasscodeMakePage? _making; // open over the gate after "Forgot the passcode?"
	private IDispatcherTimer? _waitClock;
	private LockLook? _look;
	private bool _wayScreen; // face, passcode or the phone's code shows instead of the hold and the sum
	private bool _prepared;
	private bool _asking; // one box of the phone at a time
	private int _ask; // the newest ask: an older one that answers late no longer frees the box
	private TimeSpan _askedAt;

	/// <summary>The family's ways, before the gate is shown. Null keeps the hold and the sum. The gate then stays out of sight until the phone said what it can do (usually at once; over half a second the wait shows).</summary>
	public void UseWays(LockWays? ways)
	{
		_ways = ways;
		if (ways is null)
		{
			return;
		}

		_unlock = IPlatformApplication.Current!.Services.GetRequiredService<IDeviceUnlock>();
		_faceName = BiometricName.None;
		WaitOverlay overlay = DinoWait.OverPage();
		ScrimLayer.Add(overlay);
		_lockWait = new WaitController(overlay);
		_lockWait.CancelRequested += Leave;
		ShowGate(false);
	}

	private bool PasscodeShown => _wayScreen && _flow is { Door: LockDoor.Passcode };

	private void ShowGate(bool shown) => Card.Opacity = Sheet.Opacity = shown ? 1 : 0;

	// Called each time the page appears; the ways are read once.
	private void StartWays()
	{
		if (_ways is { } ways && !_prepared)
		{
			_prepared = true;
			BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(() => PrepareAsync(ways)));
		}
		else if (PasscodeShown)
		{
			TakeKeyboard(); // back from under the Make a passcode page
		}
	}

	private async Task PrepareAsync(LockWays ways)
	{
		_lockWait!.Begin(WaitStage.GettingFile, AppResources.Gate_GettingReady, canCancel: true);
		LockPhone phone = await LockPhoneReader.ReadAsync(ways, _unlock!, PasscodeStore.ExistsAsync, LockPhoneReader.Limit);
		_lockWait.End();
		if (_closing)
		{
			return;
		}

		_faceName = phone.State.Name;
		_flow = new LockFlow(ways, phone);
		TraceWays($"opens on {LockDoors.NameOf(_flow.Door)}, others {string.Join(',', _flow.Others.Select(LockDoors.NameOf))}, new face waits {_flow.FaceWaitsForAnotherWay}");
		ShowGate(true);
		ShowDoor(ask: true);
	}

	// Shows what the flow asks for now. With ask, the phone's own box opens by itself.
	private void ShowDoor(bool ask)
	{
		LockDoor door = _flow!.Door;
		_wayScreen = door != LockDoor.Sum;
		_typing.Clear();
		ReleaseKeyboard();
		ResetHold();
		ShowHoldStep();
		SheetScroll.Orientation = _wayScreen ? ScrollOrientation.Vertical : ScrollOrientation.Neither;
		Sheet.Padding = new Thickness(GateLayout.SheetSidePadding, _wayScreen ? WaySheetTop : SheetTop, GateLayout.SheetSidePadding, SheetBottom);
		StepBars.IsVisible = CardBars.IsVisible = !_wayScreen;
		HoldStep.IsVisible = CardBody.IsVisible = !_wayScreen;
		_look = null; // another screen: built again below
		ShowCardStep();
		ApplyCrease();
		ClearStaleFocus();
		ReadOut(SpokenTitle(door));
		DoorShown();
		StartDoor(door, ask);
	}

	private void StartDoor(LockDoor door, bool ask)
	{
		TraceWays($"shows {LockDoors.NameOf(door)}{(_flow!.FaceFailed ? " failed" : string.Empty)}");
		if (door == LockDoor.Passcode)
		{
			TakeKeyboard();
			BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(ReadWaitAsync));
		}
		else if (ask)
		{
			Ask();
		}
	}

	// The hold step as it is when the gate opens: the grown-up may come to it, or back to it, from another way.
	private void ShowHoldStep()
	{
		if (!_questionStep)
		{
			return;
		}

		_questionStep = false;
		QuestionStep.IsVisible = false;
		StepBarTwo.Color = BarIdle;
		_answer = string.Empty;
		ShowMessage(string.Empty);
		ShowQuestion();
	}

	private string SpokenTitle(LockDoor door) => door switch
	{
		LockDoor.Face => _flow!.FaceFailed ? $"{AppResources.GateFaceFailed(_faceName)}. {AppResources.Gate_FailedSub}" : AppResources.GateFaceTitle(_faceName),
		LockDoor.Passcode => AppResources.Gate_EnterPasscode,
		LockDoor.PhoneCode => PhoneCodeTitle(),
		_ => AppResources.Gate_HoldDescription,
	};

	// On Windows the phone's own code is the Windows Hello box, which takes the PIN.
	private string PhoneCodeTitle() => _faceName == BiometricName.WindowsHello ? AppResources.GateFaceUnlock(_faceName) : AppResources.Gate_PhoneCodeAsk;

	// Builds the way's parts for the room there is: on every size, fold and door change, never when nothing changed. Called at the end of ApplyCrease.
	private void PlaceWay(FoldLayout.GatePlacement plan)
	{
		if (_flow is null || _windowSize.Width <= 0)
		{
			return;
		}

		GateShape shape = _shape ?? new GateShape(GateMode.Sheet);
		double width = shape.Card ? CardGrid.WidthRequest : _windowSize.Width - (2 * GateLayout.SheetSidePadding);
		var look = new LockLook(shape, width, plan.KeyColumns, plan.KeyGap, plan.KeyShift, plan.RingShift);
		if (_look == look)
		{
			return;
		}

		_look = look;
		_wayButtons.Clear();
		_passcode = null;
		Fill(CardWay, shape.Card && _wayScreen ? CardWayScreen(look) : null);
		Fill(SheetWay, !shape.Card && _wayScreen ? WayScreen(look) : null);
		Fill(CardOthers, shape.Card && !_questionStep ? Buttons(look) : null);
		Fill(SheetOthers, !shape.Card && !_questionStep ? Buttons(look) : null);
	}

	private void Fill(ContentView host, View? content)
	{
		host.Content = content;
		host.IsVisible = content is not null;
		if (content is null)
		{
			return;
		}

		DinoFonts.ApplyBoldTree(host);
		_wayButtons.AddRange(host.GetVisualTreeDescendants().OfType<Button>());
	}

	// The card has its heading inside the way, as its two other steps do; the sheet keeps its own.
	private View CardWayScreen(LockLook look)
	{
		var eyebrow = new Label { Text = CardEyebrow.Text, CharacterSpacing = CardEyebrow.CharacterSpacing, FontSize = CardEyebrow.FontSize, FontAttributes = FontAttributes.Bold, TextColor = CardEyebrow.TextColor, HorizontalTextAlignment = CardEyebrow.HorizontalTextAlignment };
		SemanticProperties.SetDescription(eyebrow, AppResources.Gallery_ForGrownUps);
		return new VerticalStackLayout { Spacing = 4, Children = { eyebrow, WayScreen(look) } };
	}

	private View WayScreen(LockLook look) => _flow!.Door switch
	{
		LockDoor.Passcode => PasscodeScreen(look),
		LockDoor.Face when _flow.FaceFailed => FaceFailedScreen(look),
		LockDoor.Face => AskScreen(AppResources.GateFaceTitle(_faceName), LockWayViews.IconOf(LockDoor.Face, _faceName), AppResources.GateFaceUnlock(_faceName), look),
		_ => AskScreen(PhoneCodeTitle(), LockWayViews.IconOf(_faceName == BiometricName.WindowsHello ? LockDoor.Face : LockDoor.PhoneCode, _faceName), PhoneCodeTitle(), look),
	};

	// LockFace: the heading and the round button, which asks again.
	private View AskScreen(string title, IconKind icon, string said, LockLook look)
	{
		Label heading = Heading(title, look);
		View disc = LockWayViews.Disc(icon, said, look, OnDiscPressed);
		if (!look.Shape.Short)
		{
			return new VerticalStackLayout { Spacing = 14, Children = { heading, disc } };
		}

		var beside = new Grid { FlowDirection = UiFlow.Screen, ColumnSpacing = GateLayout.ShortColumnGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
		heading.VerticalOptions = LayoutOptions.Center;
		beside.Add(disc, 0, 0);
		beside.Add(heading, 1, 0);
		return beside;
	}

	// LockFaceNo.
	private View FaceFailedScreen(LockLook look)
	{
		Label sub = LockWayViews.Sub(AppResources.Gate_FailedSub, look.Shape);
		sub.Margin = new Thickness(0, -6, 0, 4);
		View again = LockWayViews.Again(AppResources.GateFaceAgain(_faceName), LockWayViews.IconOf(LockDoor.Face, _faceName), look, () => OpenDoor(LockDoor.Face));
		return new VerticalStackLayout { Spacing = 14, Children = { Heading(AppResources.GateFaceFailed(_faceName), look), sub, again } };
	}

	private View PasscodeScreen(LockLook look)
	{
		_passcode = new PasscodeEnterView(_typing, look, digit => PressPasscodeKey(digit.ToString()), () => PressPasscodeKey(BackspaceKey));
		foreach (Button key in _passcode.Keys)
		{
			KeepOffTheTabOrder(key);
		}

		return _passcode;
	}

	private static Label Heading(string text, LockLook look)
	{
		Label heading = LockWayViews.Title(text, look.Shape);
		heading.Margin = new Thickness(0, look.Shape.Card ? 0 : WayTitleLift, 0, 0);
		return heading;
	}

	// The other ways that are on, then "Forgot the passcode?" on the passcode screen. Nothing at all when there is neither.
	private View? Buttons(LockLook look)
	{
		IReadOnlyList<LockDoor> others = _flow!.Others;
		if (others.Count == 0 && !PasscodeShown)
		{
			return null;
		}

		var buttons = new VerticalStackLayout { Spacing = 14 };
		if (others.Count > 0)
		{
			buttons.Add(LockWayViews.Others(others, _faceName, look, OpenDoor));
		}

		if (PasscodeShown)
		{
			Button forgot = LockWayViews.Forgot(ForgotPasscode);
			forgot.Margin = new Thickness(0, 0, 0, -10);
			buttons.Add(forgot);
		}

		return buttons;
	}

	// "Passcode", "A sum", "Face ID", "Your phone's own code" and "Try Face ID again".
	private void OpenDoor(LockDoor door)
	{
		if (_closing || _flow is null)
		{
			return;
		}

		_wayCounts.Chose(door);
		_flow.Open(door);
		ShowDoor(ask: true);
	}

	private void Ask() => BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(AskPhoneAsync));

	// The phone's box covers the lock, so a press that reaches the lock this long after an ask means that no box came: the ask counts as failed and the way out shows. Without this a silent box would lock out a family whose only way is face or fingerprint.
	private bool BoxIsLost => _asking && _clock.Elapsed - _askedAt > BoxLimit;

	private void OnDiscPressed()
	{
		if (BoxIsLost)
		{
			GiveUpTheBox();
		}
		else
		{
			Ask();
		}
	}

	private void GiveUpTheBox()
	{
		_asking = false;
		_ask++;
		TraceWays("no box came");
		if (_flow is { Door: LockDoor.Face })
		{
			FaceAnswered(DeviceUnlockResult.Error);
		}
		else
		{
			PhoneCodeAnswered(DeviceUnlockResult.Error);
		}
	}

	// Null for a box that was given up on and then failed: that failure was already shown and counted. A late yes still counts.
	private async Task<DeviceUnlockResult?> AskOnceAsync(Func<Task<DeviceUnlockResult>> box)
	{
		int ask = ++_ask;
		_asking = true;
		_askedAt = _clock.Elapsed;
		DeviceUnlockResult result = await LockPhoneReader.AskAsync(box);
		if (ask == _ask)
		{
			_asking = false;
			return result;
		}

		return result == DeviceUnlockResult.Matched ? result : null;
	}

	// Opens the phone's own box for the door shown, one at a time. The answer counts only for the door that asked it.
	private async Task AskPhoneAsync()
	{
		if (_asking || _closing || _flow is not { Door: LockDoor.Face or LockDoor.PhoneCode } flow)
		{
			return;
		}

		LockDoor asked = flow.Door;
		DeviceUnlockResult? answer = await AskOnceAsync(asked == LockDoor.Face ? _unlock!.AskBiometricAsync : () => _unlock!.AskPhoneCodeAsync());
		TraceWays($"{LockDoors.NameOf(asked)} answered {answer?.ToString() ?? "too late"}");
		if (_closing || answer is not { } result)
		{
			return;
		}

		if (flow.Door != asked)
		{
			Ask(); // another way was chosen while the box was open: if that one needs the phone, it is asked now
		}
		else if (asked == LockDoor.Face)
		{
			FaceAnswered(result);
		}
		else
		{
			PhoneCodeAnswered(result);
		}
	}

	private void FaceAnswered(DeviceUnlockResult result)
	{
		if (_flow!.FaceAnswered(result))
		{
			Opened(LockDoor.Face);
			return;
		}

		_wayCounts.FaceFailed();
		ShowDoor(ask: false);
	}

	private void PhoneCodeAnswered(DeviceUnlockResult result)
	{
		if (_flow!.PhoneCodeAnswered(result))
		{
			Proven(LockDoor.PhoneCode);
		}
		else if (_flow.Door == LockDoor.Sum)
		{
			ShowDoor(ask: false); // the box could not be shown: the hold and the sum is the way out
		}
	}

	// "Forgot the passcode?": the phone's own code over this screen, or the hold and the sum on a phone with no code.
	private void ForgotPasscode()
	{
		if (_closing || _flow is null || (_asking && !BoxIsLost))
		{
			return;
		}

		if (_asking && _flow.Forgot)
		{
			GiveUpTheBox();
			return;
		}

		_wayCounts.ForgotPressed();
		LockDoor proof = _flow.ForgotPasscode();
		TraceWays($"forgot, proof {LockDoors.NameOf(proof)}");
		if (proof == LockDoor.PhoneCode)
		{
			BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(ProveByPhoneAsync));
		}
		else
		{
			ShowDoor(ask: false);
		}
	}

	private async Task ProveByPhoneAsync()
	{
		DeviceUnlockResult? answer = await AskOnceAsync(() => _unlock!.AskPhoneCodeAsync(newPasscode: true));
		TraceWays($"forgot answered {answer?.ToString() ?? "too late"}");
		if (_closing || answer is not { } result || !_flow!.Forgot)
		{
			return; // the gate closed, or another way was chosen meanwhile
		}

		PhoneCodeAnswered(result);
		if (!_flow.Forgot)
		{
			_wayCounts.ForgotCancelled();
		}
	}

	// A right sum, or the phone's own code. After "Forgot the passcode?" a new passcode is made first.
	private void Proven(LockDoor method)
	{
		if (_flow is not { Forgot: true })
		{
			Opened(method);
			return;
		}

		_wayCounts.ForgotProven(method);
		BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(() => MakeNewPasscodeAsync(method)));
	}

	// Made and Skipped open the lock; the system's Back on the page leaves the lock as it was, closed.
	private async Task MakeNewPasscodeAsync(LockDoor method)
	{
		if (_closing || _making is not null)
		{
			return;
		}

		_making = new PasscodeMakePage(PasscodeHow.Reset, PasscodeWhere.Lock);
		await Navigation.PushModalAsync(_making, false);
		PasscodeMakeResult? end = await EndOfAsync(_making);
		_making = null;
		TraceWays($"new passcode {end?.ToString() ?? "not saved"}");
		if (_closing)
		{
			return; // the app closed the lock while the page was open: it stays locked
		}

		if (end == PasscodeMakeResult.Left)
		{
			_flow!.Open(LockDoor.Passcode);
			ShowDoor(ask: false);
			return;
		}

		if (end == PasscodeMakeResult.Skipped)
		{
			await TurnPasscodeOffAsync();
		}

		Opened(method);
	}

	private static async Task<PasscodeMakeResult?> EndOfAsync(PasscodeMakePage page)
	{
		try
		{
			return await page.Result;
		}
		catch (Exception)
		{
			// no-fallback: the new passcode could not be saved and the old one is kept; the grown-up has proven who they are, so the lock opens
			return null;
		}
	}

	private async Task TurnPasscodeOffAsync()
	{
		LockWaysStore.Save(LockFlow.AfterReset(_ways, made: false)); // first: with the way off, a passcode that could not be removed opens nothing
		try
		{
			await PasscodeStore.ClearAsync();
		}
		catch (Exception)
		{
			// no-fallback: see above
			TraceWays("passcode not removed");
		}
	}

	// The lock opens: one count, and a new face or finger that waited for another way is trusted from now on.
	private void Opened(LockDoor method)
	{
		_counts.Passed(method);
		if (_flow is { FaceWaitsForAnotherWay: true } && method != LockDoor.Face)
		{
			BackgroundWork.Run(FallbackArea.Ui, _unlock!.TrustCurrentAsync);
		}

		_ = CloseAsync(true);
	}

	// A number or Delete, from the pad or a keyboard. Enter has nothing to send here (the fourth number sends by itself), and it must not press "Back to my books" by accident.
	private bool PressPasscodeKey(string key)
	{
		if (_closing || !PasscodeShown)
		{
			return false;
		}

		if (key == BackspaceKey)
		{
			_typing.Delete();
		}
		else if (NativeDigits.ValueOf(key[0]) is { } digit && _typing.Press((char)('0' + digit)) is { } ready)
		{
			BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(() => CheckPasscodeAsync(ready)));
		}

		_passcode?.Refresh();
		if (key != OkKey && _typing.KeysWork)
		{
			SemanticScreenReader.Announce(AppResources.PasscodeTypedSaid(_typing.Typed));
		}

		return true;
	}

	private async Task CheckPasscodeAsync(string numbers)
	{
		_lockWait!.Begin(WaitStage.GettingFile, AppResources.Gate_CheckingPasscode, canCancel: false);
		PasscodeCheck check = await JudgeAsync(numbers);
		_lockWait.End();
		_typing.Answered(check);
		TraceWays($"passcode {check.Outcome}");
		if (_closing || _flow is not { Door: LockDoor.Passcode })
		{
			return;
		}

		ShowPasscodeAnswer(check);
	}

	// The slow hash runs off the screen's thread. A store that throws is "no passcode": it can open nothing, and the lock asks another way.
	private static async Task<PasscodeCheck> JudgeAsync(string numbers)
	{
		try
		{
			return await Task.Run(() => PasscodeStore.CheckAsync(numbers));
		}
		catch (Exception)
		{
			// no-fallback: the lock goes to its next way, so nobody is locked out
			return new PasscodeCheck(PasscodeOutcome.NoPasscode, 0, 0);
		}
	}

	private void ShowPasscodeAnswer(PasscodeCheck check)
	{
		switch (check.Outcome)
		{
			case PasscodeOutcome.Right:
				Opened(LockDoor.Passcode);
				return;
			case PasscodeOutcome.NoPasscode:
				_flow!.PasscodeGone();
				ShowDoor(ask: true);
				return;
			case PasscodeOutcome.Wrong or PasscodeOutcome.WaitStarted:
				_counts.WrongAnswer(LockDoor.Passcode);
				break;
		}

		ShowPasscodeLine();
	}

	// A wait that began before (also before a restart of the app) shows as soon as the screen does.
	private async Task ReadWaitAsync()
	{
		int seconds = await SecondsLeftAsync();
		if (!_closing && PasscodeShown && seconds != _typing.SecondsLeft && !_typing.Checking)
		{
			_typing.Wait(seconds);
			ShowPasscodeLine();
		}
	}

	private static async Task<int> SecondsLeftAsync()
	{
		try
		{
			return await PasscodeStore.WaitLeftAsync();
		}
		catch (Exception)
		{
			// no-fallback: no wait is shown; the next try is judged by the store itself
			return 0;
		}
	}

	private void ShowPasscodeLine()
	{
		_passcode?.Refresh();
		if (_typing.Line != PasscodeLine.Empty)
		{
			ReadOut(PasscodeEnterView.Words(_typing));
		}

		if (_typing.SecondsLeft > 0)
		{
			StartWaitClock();
		}
	}

	private void StartWaitClock()
	{
		if (_waitClock is null)
		{
			_waitClock = Dispatcher.CreateTimer();
			_waitClock.Interval = WaitTick;
			_waitClock.Tick += OnWaitTick;
		}

		_waitClock.Start();
	}

	// Once a second. At the end the store has the last word: it knows a clock that was changed.
	private void OnWaitTick(object? sender, EventArgs e)
	{
		_typing.Wait(_typing.SecondsLeft - 1);
		_passcode?.Refresh();
		if (_typing.SecondsLeft == 0 || _closing)
		{
			_waitClock?.Stop();
			BackgroundWork.Run(FallbackArea.Ui, () => MainThread.InvokeOnMainThreadAsync(ReadWaitAsync));
		}
	}

	// The question step has the pad and no other ways (the board Lock).
	private void HideOtherWays()
	{
		SheetOthers.IsVisible = CardOthers.IsVisible = false;
	}

	// The app closes the gate while "Make a passcode" is open over it: that page goes first, or it would be popped in the gate's place.
	private Task CloseMakingAsync() => _making is { } page ? page.DismissAsync() : Task.CompletedTask;

	private void StopWays()
	{
		_waitClock?.Stop();
		_lockWait?.End();
	}

	/// <summary>A test build's hook (Testing/GatePage.GateSolve.cs): a way is on the screen; with no implementation the call is dropped.</summary>
	partial void DoorShown();

	// Closed words only: never a number of the passcode or of the sum.
	private static void TraceWays(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write(string.Create(CultureInfo.InvariantCulture, $"[Lock] {line}"));
#elif WINDOWS
		WindowTrace.Write($"[Lock] {line}");
#endif
	}
}
