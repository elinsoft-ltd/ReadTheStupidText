using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>
/// Slice 826 F2 (boards SetupLock, SetupFinger and PassMake): the setup step "How do you want to unlock Dino?", between the voice step and the notifications question. The shared choose-your-ways control (<see cref="LockWaysControl"/>) over a
/// <see cref="LockWaysSession"/> that saves only at Continue: the switches only flip, and Continue asks the phone's own box (on an iPhone, the hold and the sum first), then Make a passcode with the step bar, then saves the ways.
/// There is no Back and no skip. Continue waits until the session has loaded (a wait over 500 ms shows the control's own line). It lays out like the other setup pages: one column on a phone, a centred column on a tablet, the heading beside
/// the control on a phone held sideways, the logo pane on Windows and an open foldable; large text scrolls and Continue stays pinned. Counts <c>lock_ways_page</c> <c>setup:shown</c> and <c>setup:continue</c>; the ways are counted by the session
/// (<c>lock_method_set</c>, once, at the save) and the step by the route (<c>intro_step</c> <c>lock</c>).
/// </summary>
internal sealed class OnboardingLockPage : ContentPage, IDinoKeyTarget
{
	private const double BodySize = 14.5;
	private const double BodyWideSize = 15.5;
	private const double HeadGap = 6;
	private const double ListGap = 10;
	private const double HeadPairedGap = 18;
	private const double ListPairedGap = 4; // the shell adds its own space under the words
	private const double ContinueTextSize = 18;
	private const double ContinueEdge = 4;
	private const double ScrollFoot = 8;
	private static readonly TimeSpan LoadLimit = TimeSpan.FromSeconds(5);

	private readonly IServiceProvider _services;
	private readonly Func<Task> _done;
	private readonly LockWaysEvents _events = UiUsage.LockWaysEvents();
	private readonly LockWaysSession _session;
	private readonly LockWaysControl _control;
	private readonly Label _heading = LanguageButtonGrid.Heading(AppResources.LockWays_SetupTitle);
	private readonly Label _body = new() { Text = AppResources.LockWays_SetupSub, LineHeight = 1.4, TextColor = DinoTokens.Get(DinoTokens.Body), FlowDirection = UiFlow.ForText(AppResources.LockWays_SetupSub) };
	private readonly CoralButton _continue = new() { Text = AppResources.Common_Continue, AutomationId = "OnboardingLockContinue", TextSize = ContinueTextSize, EdgeDepth = ContinueEdge, IsEnabled = false };
	private readonly VerticalStackLayout _head;
	private readonly OnboardingShell _shell;
	private readonly FirstFrameWatch _firstFrame = new("lock");
	private Size _windowSize;
	private OnboardingShape? _shape;
	private bool _shown;
	private bool _left;
	private bool _loaded; // false while the load runs: after LoadLimit, Continue goes on without the session

	/// <param name="services">Where the phone's box, the lock and the mode come from.</param>
	/// <param name="done">Runs once, after Continue has saved the ways: the route goes on to the next step.</param>
	public OnboardingLockPage(IServiceProvider services, Func<Task> done)
	{
		_services = services;
		_done = done;
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		FlowDirection = UiFlow.Screen;
		AutomationId = "OnboardingLock";
		GrownUpMode mode = services.GetRequiredService<GrownUpMode>();
		int step = OnboardingFlow.NumberOf(OnboardingStep.Lock);
		int steps = OnboardingFlow.Count(NewBooksPushController.Available);
		_session = new LockWaysSession(services.GetRequiredService<IDeviceUnlock>(), LockWaysWhere.Setup, saveAtOnce: false, firstShown: true, how => PasscodeMaker.MakeAsync(Navigation, mode, how, PasscodeWhere.Setup, step, steps), _events);
		_control = new LockWaysControl(_session, belowCards: null, extraWarning: AppResources.LockWays_ChangeAnyTime);
		_body.FontFamily = DinoFonts.ForText(_body.Text, DinoFonts.Ui);
		_heading.FlowDirection = UiFlow.ForText(_heading.Text); // a wrapped Persian title ends on the side its words start, as the line under it
		_heading.LineHeight = DesktopTips.LineHeight(_heading.LineHeight); // grows with the text size set in Windows (Slice 746)
		_body.LineHeight = DesktopTips.LineHeight(_body.LineHeight);
		UiUsage.Press(_continue, UiControls.Continue, () => BackgroundWork.Run(FallbackArea.Ui, ContinueAsync));
		_head = new VerticalStackLayout { Children = { _heading, _body } };
		var scroll = new ScrollView { Content = new VerticalStackLayout { Padding = new Thickness(0, 0, 0, ScrollFoot), Children = { _control } } };
		_shell = new OnboardingShell(_head, scroll, _continue, stepBar: new OnboardingStepBar(OnboardingStep.Lock));
		Content = _shell;
	}

	/// <summary>Slice 701: no setup page goes back (Android Back and Esc do nothing; the page is a root, so iOS has no edge swipe).</summary>
	protected override bool OnBackButtonPressed() => true;

	protected override void OnAppearing()
	{
		base.OnAppearing();
		UiScreen.Show(UiScreens.GrownUpLock, this); // the presses on this step are counted on the lock's own screen name
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
		if (!_shown)
		{
			_shown = true;
			_events.Page(LockWaysWhere.Setup, LockWaysEnd.Shown);
			BackgroundWork.Run(FallbackArea.Ui, LoadAsync);
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		FoldState.Changed -= OnFoldChanged;
	}

	// The phone's faces and the passcode store are read once; Continue is live when that has ended, also when it failed, and after LoadLimit when neither answers (nobody is stuck in the first setup).
	// A Continue pressed before the load ended saves no ways: the lock stays the hold and the sum, and the after-update page offers the choice later.
	private async Task LoadAsync()
	{
		Task load = _session.LoadAsync();
		try
		{
			_loaded = await LockWaysPlan.EndsWithinAsync(load, LoadLimit);
			if (!_loaded)
			{
				await EnableContinueAsync();
			}

			await load;
		}
		finally
		{
			_loaded = load.IsCompleted;
			await EnableContinueAsync();
		}
	}

	private Task EnableContinueAsync() => MainThread.InvokeOnMainThreadAsync(() =>
	{
		_continue.IsEnabled = true;
	});

	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		_windowSize = default;
		LayOut(Width, Height);
	});

	// Placed once before the first draw, like the other setup pages; the real size from OnSizeAllocated still wins.
	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		FirstFrameWatch.PlaceFirst(this, _shape is not null, LayOut);
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		_firstFrame.Seen(width, height, _shape is not null);
		LayOut(width, height);
	}

	private void LayOut(double width, double height)
	{
		(width, height) = WindowShapeSeam.Effective(DesktopTips.IsWindows, width, height);
		if (width <= 0 || height <= 0 || (width == _windowSize.Width && height == _windowSize.Height))
		{
			return;
		}

		_windowSize = new Size(width, height);
		OnboardingShape shape = OnboardingLayout.LanguagesShape(width, height, DesktopTips.IsWindows, FoldState.Screen, FoldState.Gutter);
		_shell.PlaceLanguages(shape, fits: false); // the control scrolls inside the page; Continue stays pinned
		if (shape != _shape)
		{
			_shape = shape;
			Place(shape);
		}
	}

	// Only properties are set here, never a child added or removed.
	private void Place(OnboardingShape shape)
	{
		_head.Spacing = shape.Paired ? HeadPairedGap : HeadGap;
		_head.Margin = new Thickness(0, 0, 0, shape.Paired ? ListPairedGap : ListGap);
		(double width, double height) = OnboardingLayout.ContinueSize(shape);
		_continue.SetSize(width, height);
		_continue.HorizontalOptions = shape.Split ? LayoutOptions.End : LayoutOptions.Fill;
		_heading.FontSize = OnboardingLayout.LanguagesHeading(shape);
		_body.FontSize = shape.Split ? BodyWideSize : BodySize;
		// Windows keeps the line height of the size before, so the wrapped title drew over itself.
		_heading.Handler?.UpdateValue(nameof(Label.LineHeight));
		_body.Handler?.UpdateValue(nameof(Label.LineHeight));
	}

	// Continue: the session asks the phone's box and Make a passcode and saves; only when it says so does the step end. A second press while it runs does nothing.
	private async Task ContinueAsync()
	{
		if (_left || !_continue.IsEnabled)
		{
			return;
		}

		bool mayGoOn = !_loaded || await _session.ContinueAsync(OperatingSystem.IsIOS() ? SumFirstAsync : null);
		if (!mayGoOn || _left)
		{
			return;
		}

		_left = true;
		_events.Page(LockWaysWhere.Setup, LockWaysEnd.Continue);
		await _done();
	}

	// iPhone only (Slice 826 F3, the owner's own exception): with face on, today's hold and sum come before Apple's box. Leaving the sum keeps the page with face still on and asks no box.
	private Task<bool> SumFirstAsync() => _services.GetRequiredService<GrownUpGate>().RequestSumOnlyAsync(Navigation);

	// Windows: Enter is Continue, Esc does nothing (no setup page goes back).
	DinoScreen IDinoKeyTarget.Screen => DinoScreen.FirstBooks;

	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		switch (action)
		{
			case DinoKeyAction.PickContinue when !_continue.IsFocused:
				UiUsage.Tap(UiControls.Continue); // Enter as Continue counts like the press (the focused button counts itself)
				BackgroundWork.Run(FallbackArea.Ui, ContinueAsync);
				return true;
			case DinoKeyAction.Back:
				return true;
			default:
				return false;
		}
	}
}
