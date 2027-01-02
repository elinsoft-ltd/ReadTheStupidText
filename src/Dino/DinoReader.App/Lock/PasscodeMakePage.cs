using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>How the Make a passcode page ended.</summary>
internal enum PasscodeMakeResult
{
	/// <summary>Typed twice, Continue pressed, saved.</summary>
	Made,

	/// <summary>"Skip the passcode".</summary>
	Skipped,

	/// <summary>Left with the system's Back (never in setup, which has no way back).</summary>
	Left,
}

/// <summary>
/// Slice 826 B4: "Make a passcode", the board PassMake. 4 numbers typed twice on <see cref="PasscodePad"/>; a mismatch says so and starts again; Continue saves, "Skip the passcode" saves nothing. Inside setup the step bar shows
/// (<c>steps</c> above 0); after the update and in Settings it does not. The screen reader hears how many numbers are typed ("1 of 4 numbers typed"), never which. Counts <c>passcode_set</c> once, on Continue or Skip.
/// </summary>
internal sealed class PasscodeMakePage : ContentPage
{
	private const double DotSize = 20;
	private const double DotGap = 16;
	private const double DotBorder = 3;
	private const double PadMaxWidth = 420;
	private const double FootMinHeight = 110;
	private const string BarLater = "#e0d9ca";
	private const string SubColour = "#5a5470";
	private const string MessageColour = "#8A5A00";
	private const string SkipColour = "#3f3bc4";

	private readonly PasscodeEntry _entry = new();
	private readonly TaskCompletionSource<PasscodeMakeResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly PasscodeHow _how;
	private readonly PasscodeWhere _where;
	private readonly int _steps;
	private readonly Label _title = new() { FontSize = 28, FontAttributes = FontAttributes.Bold, AutomationId = "PasscodeTitle", Padding = new Thickness(20, 14, 20, 6) };
	private readonly Label _sub = new() { FontSize = 16, AutomationId = "PasscodeSub", Padding = new Thickness(20, 0), TextColor = Color.FromArgb(SubColour) };
	private readonly Label _message = new() { FontSize = 16, AutomationId = "PasscodeMessage", MinimumHeightRequest = 22, HorizontalTextAlignment = TextAlignment.Center, TextColor = Color.FromArgb(MessageColour) };
	private readonly HorizontalStackLayout _dots = new() { Spacing = DotGap, HorizontalOptions = LayoutOptions.Center, AutomationId = "PasscodeDots" };
	private readonly CoralButton _continue = new() { AutomationId = "PasscodeContinue", Text = AppResources.Common_Continue };
	private readonly Label _skip = new() { AutomationId = "PasscodeSkip", Text = AppResources.Passcode_Skip, FontSize = 17, FontAttributes = FontAttributes.Bold, MinimumHeightRequest = 52, LineBreakMode = LineBreakMode.WordWrap, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center, TextColor = Color.FromArgb(SkipColour) };
	private const double KeyGap = 9;
	private readonly ScrollView _page = new(); // Slice 830 part B batch 3 (H1): the one scroll view of the page; nothing inside it scrolls by itself
	private readonly VerticalStackLayout _leftStack = new();
	private View? _centre;
	private Grid? _root;
	private View? _stepBar;
	private View? _foot;
	private bool _sideways;
	private string _announced = string.Empty;
	private int _claimed; // set before any await by the first of Continue, Skip or Back, so a second tap or a Back during the save does nothing
	private bool _shown;

	// One of Continue, Skip and Back wins; the rest do nothing.
	private bool Claim() => Interlocked.Exchange(ref _claimed, 1) == 0;

	protected override void OnAppearing()
	{
		base.OnAppearing();
		if (!_shown)
		{
			_shown = true;
			PasscodeUsageCounter.Events.Shown(_where); // the page was shown, once
		}
	}

	/// <param name="how">What this page makes of the passcode if it is saved: made, changed or reset (a skip counts as skipped).</param>
	/// <param name="where">Where the page was opened: setup, update or settings.</param>
	/// <param name="step">The setup step this is (1-based); 0 outside setup.</param>
	/// <param name="steps">How many setup steps there are; 0 outside setup, where there is no step bar.</param>
	public PasscodeMakePage(PasscodeHow how, PasscodeWhere where, int step = 0, int steps = 0)
	{
		_how = how;
		_where = where;
		_steps = steps;
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		NavigationPage.SetHasNavigationBar(this, false);
		FlowDirection = UiFlow.Screen;
		SafeAreaEdges = SafeAreaEdges.Container;
		Content = Layout(step);
		var pad = _pad;
		pad.DigitPressed += OnDigit;
		pad.DeletePressed += OnDelete;
		_continue.Clicked += (_, _) => BackgroundWork.Run(FallbackArea.Ui, ContinueAsync); // no-tap-count: counted as passcode_set (made, changed or reset)
		var skip = new TapGestureRecognizer(); // no-tap-count: counted as passcode_set (skipped)
		skip.Tapped += (_, _) => BackgroundWork.Run(FallbackArea.Ui, SkipAsync);
		_skip.GestureRecognizers.Add(skip);
		SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
		Refresh();
		DinoFonts.ApplyBoldTree(this); // the board draws the title, pad keys and Skip in the SemiBold face (Android showed them regular); the subtitle is not bold there, so it stays as built
	}

	private readonly PasscodePad _pad = new() { MaximumWidthRequest = PadMaxWidth, HorizontalOptions = LayoutOptions.Fill };

	public Task<PasscodeMakeResult> Result => _result.Task;

	protected override bool OnBackButtonPressed()
	{
		if (_steps == 0 && Claim())
		{
			PasscodeUsageCounter.Events.Set(PasscodeHow.Left, _where);
			BackgroundWork.Run(FallbackArea.Ui, () => CloseAsync(PasscodeMakeResult.Left));
		}

		return true; // setup has no way back
	}

	private View Layout(int step)
	{
		var grid = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
		if (_steps > 0)
		{
			_stepBar = StepBar(step);
			grid.Add(_stepBar, 0, 0);
		}

		grid.Add(_title, 0, 1);
		grid.Add(_sub, 0, 2);
		_centre = Centre();
		grid.Add(_centre, 0, 3);
		_foot = Foot();
		grid.Add(_foot, 0, 4);
		grid.Add(_leftStack, 0, 0); // only filled held sideways, when it holds the bar, title, subtitle and foot
		Grid.SetRowSpan(_leftStack, 5);
		_root = grid;
		_page.Content = grid;
		_page.SizeChanged += (_, _) => FillRoom();
		return _page;
	}

	// The grid is at least as tall as the scroll view, so the foot stays at the bottom when everything fits; when it does not fit, the one scroll view scrolls the whole page.
	private void FillRoom()
	{
		if (_root is { } root && _page.Height > 0 && Math.Abs(root.MinimumHeightRequest - _page.Height) > 0.5)
		{
			root.MinimumHeightRequest = _page.Height;
		}
	}

	protected override void OnSizeAllocated(double width, double height)
	{
		base.OnSizeAllocated(width, height);
		bool sideways = GateLayout.PasscodeSideways(width, height);
		if (sideways != _sideways)
		{
			_sideways = sideways;
			Dispatcher.Dispatch(ArrangeForCurrent); // after this layout pass: parts are moved between parents, never inside it
		}
	}

	private void ArrangeForCurrent() => ArrangeFor(_sideways);

	// Slice 830 part B batch 2: held sideways the words and the foot stand in the left column and the dots and the pad in the right one, so the pad is never squeezed by the bars above and the foot below.
	// Slice 830 part B batch 3: both columns are in the page's one scroll view (no scroll view inside it), so a large text size or a long translation is reached by one swipe anywhere.
	// Review #4: the parts are moved between the grid and the left stack only from a Dispatcher turn after the layout pass (see OnSizeAllocated).
	private void ArrangeFor(bool sideways)
	{
		if (_root is not { } root || _foot is null)
		{
			return;
		}

		List<View> left = [.. new View?[] { _stepBar, _title, _sub, _foot }.OfType<View>()];
		foreach (View part in left)
		{
			(part.Parent as Layout)?.Remove(part);
		}

		root.ColumnDefinitions = sideways ? [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)] : [new ColumnDefinition(GridLength.Star)];
		_leftStack.IsVisible = sideways;
		foreach (View part in left)
		{
			if (sideways)
			{
				_leftStack.Children.Add(part);
			}
			else
			{
				root.Add(part, 0, part == _stepBar ? 0 : part == _title ? 1 : part == _sub ? 2 : 4);
			}
		}

		if (_centre is { } centre)
		{
			Grid.SetColumn(centre, sideways ? 1 : 0);
			Grid.SetRow(centre, sideways ? 0 : 3);
			Grid.SetRowSpan(centre, sideways ? 5 : 1);
		}

		_pad.Arrange(3, KeyGap, GateLayout.PasscodeKeyHeight(sideways));
	}

	private View StepBar(int step)
	{
		var bar = new Grid { ColumnSpacing = 5, Padding = new Thickness(20, 16, 20, 0), FlowDirection = FlowDirection.LeftToRight };
		for (int i = 0; i < _steps; i++)
		{
			bar.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
			bar.Add(new Border { HeightRequest = 5, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 3 }, BackgroundColor = i < step ? DinoTokens.Get(DinoTokens.Brand) : Color.FromArgb(BarLater) }, i, 0);
		}

		SemanticProperties.SetDescription(bar, AppResources.Format(AppResources.Onboarding_StepOf, AppResources.PasscodeDigit(step), AppResources.PasscodeDigit(_steps)));
		return bar;
	}

	private View Centre()
	{
		for (int i = 0; i < Passcode.Length; i++)
		{
			_dots.Children.Add(new Border { WidthRequest = DotSize, HeightRequest = DotSize, StrokeThickness = DotBorder, Stroke = DinoTokens.Get(DinoTokens.Brand), StrokeShape = new RoundRectangle { CornerRadius = DotSize / 2 } });
		}

		var column = new VerticalStackLayout { Spacing = 16, VerticalOptions = LayoutOptions.Center, Padding = new Thickness(24, 0), Children = { _dots, _message, _pad } };
		return column;
	}

	private View Foot() => new Grid { MinimumHeightRequest = FootMinHeight, Padding = new Thickness(20, 0, 20, 36), VerticalOptions = LayoutOptions.End, Children = { _continue, _skip } };

	private void OnDigit(char digit)
	{
		_entry.Press(digit);
		Refresh();
	}

	private void OnDelete()
	{
		_entry.Delete();
		Refresh();
	}

	private void Refresh()
	{
		bool saved = _entry.Step == PasscodeStep.Saved;
		string title = saved ? AppResources.Passcode_TitleSaved : _entry.Step == PasscodeStep.Again ? AppResources.Passcode_TitleAgain : AppResources.Passcode_Title;
		_title.Text = title;
		_sub.Text = AppResources.Format(saved ? AppResources.Passcode_SubSaved : _entry.Step == PasscodeStep.Again ? AppResources.Passcode_SubAgain : AppResources.Passcode_Sub, AppResources.PasscodeLengthShown);
		_message.Text = _entry.Mismatched ? AppResources.Passcode_Mismatch : string.Empty;
		_title.FlowDirection = UiFlow.ForText(_title.Text);
		_sub.FlowDirection = UiFlow.ForText(_sub.Text);
		_message.FlowDirection = UiFlow.ForText(AppResources.Passcode_Mismatch);
		for (int i = 0; i < _dots.Children.Count; i++)
		{
			((Border)_dots.Children[i]).BackgroundColor = i < _entry.Typed ? DinoTokens.Get(DinoTokens.Brand) : Colors.Transparent;
		}

		SemanticProperties.SetDescription(_dots, AppResources.PasscodeTypedSaid(_entry.Typed));
		_continue.IsVisible = saved;
		_skip.IsVisible = !saved;
		Announce(_entry.Mismatched ? AppResources.Passcode_Mismatch : title);
	}

	private void Announce(string text)
	{
		if (text != _announced)
		{
			_announced = text;
			SemanticScreenReader.Announce(text);
		}
	}

	private async Task ContinueAsync()
	{
		if (_entry.Value is not { } digits || !Claim())
		{
			return;
		}

		try
		{
			await PasscodeStore.SaveAsync(digits);
		}
		catch (Exception ex)
		{
			// no-fallback: the page closes and the caller, which owns the reporting, gets the failure through Result (nothing was saved, so nothing is counted)
			await CloseAsync(ex);
			return;
		}

		PasscodeUsageCounter.Events.Set(_how, _where);
		await CloseAsync(PasscodeMakeResult.Made);
	}

	private async Task SkipAsync()
	{
		if (!Claim())
		{
			return;
		}

		PasscodeUsageCounter.Events.Set(PasscodeHow.Skipped, _where);
		await CloseAsync(PasscodeMakeResult.Skipped);
	}

	/// <summary>Slice 826 D4: the app closes the page by itself (it left the foreground while the page was open over the lock): nothing is counted, and it ends as left. A save that is already running ends by itself.</summary>
	public async Task DismissAsync()
	{
		bool idle = Claim();
		if (Navigation.ModalStack.Contains(this))
		{
			await Navigation.PopModalAsync(false);
		}

		if (idle)
		{
			_result.TrySetResult(PasscodeMakeResult.Left);
		}
	}

	private Task CloseAsync(PasscodeMakeResult result) => CloseAsync(() => _result.TrySetResult(result));

	private Task CloseAsync(Exception failure) => CloseAsync(() => _result.TrySetException(failure));

	private async Task CloseAsync(Func<bool> complete)
	{
		if (Navigation.ModalStack.Contains(this))
		{
			await Navigation.PopModalAsync(false);
		}

		complete();
	}
}
