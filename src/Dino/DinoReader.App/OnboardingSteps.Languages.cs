using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Step 2 of the first run (Slice 362; Slice 701, board i8_O2): which languages the family reads in. The app language is ticked and fixed; up to two more can be ticked (<see cref="StoryLanguageSet"/>). Continue is live from the
/// start, there is no Skip and no way back; it saves the sides and goes on to the listen step. The words come from the language just applied.
/// </summary>
public sealed class OnboardingLanguagesPage : ContentPage, IDinoKeyTarget
{
	private const string RowIdPrefix = "StoryLanguageRow-";
	private const double BodySize = 14.5;
	private const double BodyWideSize = 15.5;
	private const double HeadGap = 6;
	private const double ListGap = 10;
	private const double HeadPairedGap = 18;
	private const double ListPairedGap = 4; // the shell adds its own space under the words
	private const double ContinueTextSize = 18;
	private const double ContinueEdge = 4;

	private readonly UsageCounter _usage;
	private readonly IServiceProvider _services;
	private readonly BusyGuard _busy = new();
	private readonly LanguageButtonGrid _languages;
	private StoryLanguageSet _set;
	private readonly Label _heading = LanguageButtonGrid.Heading(AppResources.Onboarding_LanguagesTitle);
	private readonly Label _body = new() { LineHeight = 1.4, TextColor = DinoTokens.Get(DinoTokens.Body) };
	private readonly CoralButton _continue = new() { Text = AppResources.Common_Continue, AutomationId = "OnboardingLanguagesContinue", TextSize = ContinueTextSize, EdgeDepth = ContinueEdge };
	private readonly VerticalStackLayout _head;
	private readonly OnboardingShell _shell;
	private Size _windowSize;
	private OnboardingShape? _shape;
	private readonly FirstFrameWatch _firstFrame = new("story-languages");

	public OnboardingLanguagesPage(UsageCounter usage, IServiceProvider services)
	{
		_usage = usage;
		_services = services;
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		AutomationId = "OnboardingLanguages";
		_set = StoryLanguages.Current();
		_body.Text = AppResources.Format(AppResources.Onboarding_LanguagesBody, StoryLanguages.NameInAppLanguage(_set.Main));
		_body.FontFamily = DinoFonts.ForText(_body.Text, DinoFonts.Ui);
		_languages = new LanguageButtonGrid(LanguageNames.All.OrderBy(l => l.Code == _set.Main ? 0 : 1), RowIdPrefix, UiControls.Pick, Toggle, fixedCode: _set.Main);
		UiUsage.Press(_continue, UiControls.Continue, () => _ = _busy.RunAsync(ContinueAsync));
		_head = new VerticalStackLayout { Children = { _heading, _body } };
		_shell = new OnboardingShell(_head, new ScrollView { Content = _languages }, _continue, stepBar: new OnboardingStepBar(OnboardingStep.StoryLanguages)) { Stories = true };
		_shell.SizeChanged += (_, _) => Dispatcher.Dispatch(OnShellSized);
		Content = _shell;
		ShowTicks();
	}

	// A tap ticks a language or unticks it; with two more ticked the others wait until one goes (StoryLanguageSet).
	private void Toggle(string code)
	{
		_set = _set.Contains(code) ? _set.WithoutSide(code) : _set.WithSide(code);
		ShowTicks();
	}

	private void ShowTicks() => _languages.Show(_set.Contains, code => _set.Contains(code) || _set.CanAdd(code));

	protected override void OnAppearing()
	{
		base.OnAppearing();
		UiScreen.Show(UiScreens.StoryLanguages, this);
		LogShape();
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		FoldState.Changed -= OnFoldChanged;
	}

	// Review 2 #2: a fold state that arrives after the window size (or the Debug hook, at an unchanged size) lays the page out again.
	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		_windowSize = default;
		LayOut(Width, Height);
	});

	// Slice 750 P2: placed once before the first draw, like the other setup pages; the real size from OnSizeAllocated still wins.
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
		Arrange(LanguageButtonGrid.ShapeIn(_windowSize, _shell));
	}

	// The shell gets its own width after the page's: the columns of a phone held sideways, first taken from the window's width, then follow the shell's.
	private void OnShellSized()
	{
		if (!_windowSize.IsZero && LanguageButtonGrid.ShapeIn(_windowSize, _shell) is var shape && shape != _shape)
		{
			Arrange(shape);
		}
	}

	private void Arrange(OnboardingShape shape)
	{
		_shell.PlaceLanguages(shape, OnboardingLayout.LanguagesFit(_windowSize.Height, shape, LanguageNames.All.Count, foot: true));
		if (shape != _shape)
		{
			_shape = shape;
			Place(shape);
		}
	}

	// One column: the heading and line on top, the list scrolling, Continue pinned; the same column beside the logo on Windows and an open foldable (win_O2, duo_O2); two panes on a phone held sideways: the heading and line left, the list and Continue right.
	private void Place(OnboardingShape shape)
	{
		_head.Spacing = shape.Paired ? HeadPairedGap : HeadGap;
		_head.Margin = new Thickness(0, 0, 0, shape.Paired ? ListPairedGap : ListGap);
		(double width, double height) = OnboardingLayout.ContinueSize(shape);
		_continue.SetSize(width, height);
		_continue.HorizontalOptions = shape.Split ? LayoutOptions.End : LayoutOptions.Fill; // WN2: Continue sits right-aligned under the list
		_heading.FontSize = OnboardingLayout.LanguagesHeading(shape);
		_body.FontSize = shape.Split ? BodyWideSize : BodySize;
		_languages.Place(shape);
		LogShape();
	}

	private void LogShape()
	{
#if DEBUG
		if (_shape is { } shape && OnboardingLayout.LanguageRoomKnown(shape))
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] onboarding page=languages shape={LanguageButtonGrid.NameOf(shape)}");
		}
#endif
	}

	private bool _left;

	private Task ContinueAsync()
	{
		if (_left)
		{
			return Task.CompletedTask; // a second press while the next page comes in
		}

		_left = true;
		StoryLanguageSet before = StoryLanguages.Current();
		StoryLanguageSet set = _set;
		StoryLanguages.SaveSides(set);
		if (!set.Sides.SequenceEqual(before.Sides))
		{
			StoryLanguageCounts.RecordSet(_usage, set, UsageDetail.LanguagesFromIntro, set.Sides.Except(before.Sides)); // only languages new to this phone count as added
		}

		OnboardingState.Begin(OnboardingStep.Listen); // the pick and the next step are saved before the gates go, so a kill from here resumes at the listen step
		FirstBooksGate.StoryLanguagesPending = false;
		FirstBooksGate.Pending = false; // an install that updated on the old path
		OnboardingUsage.StepDone(_usage, OnboardingStep.StoryLanguages, tried: set.Sides.Count > 0);
		OnboardingRoute.AfterLanguages(_services);
		return Task.CompletedTask;
	}

	/// <summary>Slice 701: no setup page goes back (Android Back and Esc do nothing; the page is a root, so iOS has no edge swipe).</summary>
	protected override bool OnBackButtonPressed() => true;

	// Windows (mock WN2): Enter is Continue, Space ticks the row that has the focus, Esc does nothing. Nothing reaches this page off Windows.
	DinoScreen IDinoKeyTarget.Screen => DinoScreen.FirstBooks;

	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		switch (action)
		{
			case DinoKeyAction.PickToggle:
				return _languages.PressFocused();
			case DinoKeyAction.PickContinue when !_continue.IsFocused:
				_ = _busy.RunAsync(ContinueAsync);
				return true;
			case DinoKeyAction.Back:
				return true; // swallowed: no setup page goes back
			default:
				return false;
		}
	}
}

/// <summary>
/// The language buttons of the first run's two language steps (Slice 701, boards O1 and O2): a round flag and the language's own name, in two columns (three on a phone held sideways that has the room). A picked one is filled brand blue; the story
/// languages step also ticks it. The same buttons stay for the page's life and are only re-placed and re-coloured, so the keyboard focus never jumps.
/// </summary>
internal sealed class LanguageButtonGrid : Grid
{
	private const double Corner = 14;
	private const double Line = OnboardingLayout.LanguageTileBorder;
	private const double FlagRingThickness = 1.5;
	private const double TickSize = OnboardingLayout.LanguageTickSize;
	private const double EdgeDepth = 3;
	private const double WaitingOpacity = 0.45;
	private const string LineColour = "#e6dcc8";
	private static readonly Color FlagRingColour = Color.FromRgba(43 / 255.0, 37 / 255.0, 64 / 255.0, 0.12);

	private readonly Action<string> _pressed;
	private readonly bool _ticks;
	private readonly List<LanguageCell> _cells = [];
	private LanguageTile? _tile; // null until the buttons are placed

	/// <summary>Builds one button per language, in the given order. <paramref name="fixedCode"/> (the story languages step) is always ticked and cannot be pressed, and turns the ticks on.</summary>
	public LanguageButtonGrid(IEnumerable<(string Code, string Name)> languages, string idPrefix, string control, Action<string> pressed, string? fixedCode = null)
	{
		_pressed = pressed;
		_ticks = fixedCode is not null;
		FlowDirection = FlowDirection.LeftToRight;
		foreach ((string code, string name) in languages)
		{
			LanguageCell cell = Build(code, name, idPrefix + code, control, canPress: code != fixedCode);
			_cells.Add(cell);
			Children.Add(cell.Root);
		}
	}

	private sealed record LanguageCell(string Code, Grid Root, Border Face, Grid Row, Label Name, IconView Tick, Button? Hit)
	{
		public bool Picked { get; set; }
	}

	/// <summary>
	/// The shape of a language step in a window of this size, with the room <paramref name="shell"/> leaves its buttons. Before the shell is first sized the room comes from the window's width without its side insets; right after a turn the
	/// shell still has its upright width and gives no room yet (<see cref="OnboardingLayout.LanguageRoomWidth"/>).
	/// </summary>
	public static OnboardingShape ShapeIn(Size window, OnboardingShell shell)
	{
		OnboardingShape shape = OnboardingLayout.LanguagesShape(window.Width, window.Height, DesktopTips.IsWindows, FoldState.Screen, FoldState.Gutter);
		// Slice 838 part C: a shell that is not wider than tall is still upright after a turn, so it counts as not sized yet: 0, 0 and the window's insets (an unknown inset gives no room, as before).
		bool sized = shell.Width > 0 && shell.Width > shell.Height;
		double? sideInsets = sized ? null : WindowSideInsets(); // a sized shell has none of them
		double width = OnboardingLayout.LanguageRoomWidth(window.Width, window.Height, sized ? shell.Width : 0, sized ? shell.Height : 0, sideInsets);
		return OnboardingLayout.WithLanguageRoom(shape, OnboardingShell.RightWidth(width, shape));
	}

	// The window's left and right insets together, in dp; null while they cannot be read. Asked of the app's window, not the page's view: at the first placement the view is not in a window yet.
	private static double? WindowSideInsets()
	{
#if IOS
		UIKit.UIWindow[] windows = [.. UIKit.UIApplication.SharedApplication.ConnectedScenes.OfType<UIKit.UIWindowScene>().SelectMany(scene => scene.Windows)];
		UIKit.UIWindow? window = windows.FirstOrDefault(w => w.IsKeyWindow) ?? windows.FirstOrDefault();
		double sum = window is null ? 0 : (double)(window.SafeAreaInsets.Left + window.SafeAreaInsets.Right);
		return sum > 0 ? sum : null; // every iPhone wide enough for three columns has a notch: two empty sides mean "not known yet"
#elif ANDROID
		if (Platform.CurrentActivity is not { Window.DecorView: { } decor } activity)
		{
			return null;
		}

		// The root insets exist only once the window is attached; from Android 11 the window's metrics have them before that.
		AndroidX.Core.View.WindowInsetsCompat? insets = AndroidX.Core.View.ViewCompat.GetRootWindowInsets(decor)
			?? (OperatingSystem.IsAndroidVersionAtLeast(30) && activity.WindowManager?.CurrentWindowMetrics.WindowInsets is { } early ? AndroidX.Core.View.WindowInsetsCompat.ToWindowInsetsCompat(early) : null);
		int bars = AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars() | AndroidX.Core.View.WindowInsetsCompat.Type.DisplayCutout();
		double density = decor.Resources?.DisplayMetrics?.Density ?? 1;
		return insets?.GetInsets(bars) is { } sides ? (sides.Left + sides.Right) / density : null;
#else
		return 0; // Windows: no shape there takes its room from this
#endif
	}

	/// <summary>The heading above the buttons: semibold, left-aligned, a level 1 heading for screen readers.</summary>
	public static Label Heading(string text)
	{
		var label = new Label { Text = text, FontAttributes = FontAttributes.Bold, FontFamily = DinoFonts.ForText(text, DinoFonts.Ui), LineHeight = 1.2, TextColor = DinoTokens.Get(DinoTokens.Ink) };
		SemanticProperties.SetHeadingLevel(label, SemanticHeadingLevel.Level1);
		return label;
	}

	/// <summary>The shape's word in the onboarding flows' log markers.</summary>
	public static string NameOf(OnboardingShape shape) => shape.Mode switch
	{
		OnboardingMode.Split => "split",
		OnboardingMode.Centred => "centred",
		OnboardingMode.Paired => "paired",
		_ => "stack",
	};

	private LanguageCell Build(string code, string name, string id, string control, bool canPress)
	{
		var label = new Label
		{
			Text = name,
			FontAttributes = FontAttributes.Bold,
			FontFamily = DinoFonts.ForText(name, DinoFonts.Ui),
			FlowDirection = DinoFonts.IsRightToLeft(code) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
			HorizontalTextAlignment = DinoFonts.IsRightToLeft(code) ? TextAlignment.End : TextAlignment.Start, // every name starts beside its flag
			VerticalOptions = LayoutOptions.Center,
			LineBreakMode = LineBreakMode.TailTruncation,
		};
		var tick = new IconView { Kind = IconKind.Check, Color = Colors.White, Size = TickSize, StrokeWidth = 3, VerticalOptions = LayoutOptions.Center, IsVisible = false };
		var row = new Grid { ColumnSpacing = 0, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
		row.Add(label, 1, 0);
		row.Add(tick, 2, 0);
		var face = new Border { StrokeThickness = Line, StrokeShape = new RoundRectangle { CornerRadius = Corner }, Content = row };
		var root = new Grid { Children = { face } };
		Button? hit = canPress ? AddHit(root, code, name, id, control) : null;
		var cell = new LanguageCell(code, root, face, row, label, tick, hit);
		root.SizeChanged += (_, _) => Dispatcher.Dispatch(() => FitName(cell)); // after the layout pass that gave the button its width
		return cell;
	}

	// What a screen reader says for a button: the platform's own "disabled" covers one that takes no press, so only the pick is added.
	private static void Describe(LanguageCell cell)
	{
		string name = cell.Name.Text;
		string spoken = cell.Hit is null ? OwnScript.Pair(name, AppResources.StoryLanguages_AppLanguage) : name;
		BindableObject target = cell.Hit is { } hit ? hit : cell.Face;
		SemanticProperties.SetDescription(target, cell.Picked ? AppResources.Format(AppResources.Store_ChipSelected, spoken) : spoken);
	}

	// The name takes the shape's size, or a little less when it would be cut.
	private void FitName(LanguageCell cell)
	{
		if (cell.Root.Width <= 0 || _tile is not { } tile || cell.Name.Handler is null)
		{
			return;
		}

		double room = OnboardingLayout.LanguageNameRoom(cell.Root.Width, tile, cell.Picked, cell.Tick.IsVisible);
		// Slice 750 J2: measure once at the base size and set the size once; one check measure may shrink again only when its width really fell (a width that did not fall is stale).
		double baseSize = tile.Name;
		cell.Name.FontSize = baseSize;
		double first = cell.Name.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
		double size = OnboardingLayout.FittedNameSize(baseSize, first, room);
		double check = 0;
		if (size < baseSize)
		{
			cell.Name.FontSize = size;
			check = cell.Name.Measure(double.PositiveInfinity, double.PositiveInfinity).Width;
			double final = OnboardingLayout.CheckedNameSize(size, first, check, room);
			if (final < size)
			{
				cell.Name.FontSize = size = final;
			}
		}

#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[LanguageFit] code={cell.Code} length={cell.Name.Text?.Length ?? 0} base={baseSize:0.##} first={first:0.#} check={check:0.#} room={room:0.#} final={size:0.##} width={cell.Root.Width:0.#} labelWidth={cell.Name.Width:0.#} flag={tile.Flag:0.#} padding={tile.Padding:0.#} gap={tile.Gap:0.#} picked={cell.Picked} ticked={cell.Tick.IsVisible}");
#endif
		cell.Name.InvalidateMeasure(); // the unbounded measures above must not be what the layout keeps
	}

	// A transparent Button over the whole cell gives it the keyboard focus, a ring, and Space or Enter on the Windows head, and one element for a screen reader.
	private Button AddHit(Grid root, string code, string name, string id, string control)
	{
		var hit = new Button { AutomationId = id, Text = name, BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, CornerRadius = (int)Corner };
		UiUsage.Press(hit, control, () => _pressed(code));
		root.Children.Add(hit);
		return hit;
	}

	/// <summary>Colours every button: <paramref name="picked"/> is filled, one that is not <paramref name="live"/> is dimmed and takes no press.</summary>
	public void Show(Func<string, bool> picked, Func<string, bool> live)
	{
		foreach (LanguageCell cell in _cells)
		{
			bool on = picked(cell.Code);
			bool canPress = live(cell.Code);
			cell.Face.BackgroundColor = on ? DinoTokens.Get(DinoTokens.Brand) : Colors.White;
			cell.Face.Stroke = on ? DinoTokens.Get(DinoTokens.Brand) : Color.FromArgb(LineColour);
			cell.Face.Shadow = on ? new Shadow { Brush = DinoTokens.Get(DinoTokens.BrandEdge), Offset = new Point(0, EdgeDepth), Radius = 0, Opacity = 1 } : null!;
			cell.Name.TextColor = on ? Colors.White : DinoTokens.Get(DinoTokens.Ink);
			cell.Tick.IsVisible = on && _ticks;
			cell.Root.Opacity = canPress ? 1 : WaitingOpacity;
			if (cell.Hit is { } hit)
			{
				hit.IsEnabled = canPress; // kept in place, so a screen reader still finds it and says it is off
			}

			cell.Picked = on;
			PadFace(cell);
			Describe(cell);
			FitName(cell); // the tick takes room from the name
		}
	}

	// A picked button has no border in the board, and its stroke is its own fill colour.
	private void PadFace(LanguageCell cell)
	{
		if (_tile is { } tile)
		{
			cell.Face.Padding = new Thickness(cell.Picked ? tile.Padding - Line : tile.Padding, 0);
		}
	}

	/// <summary>Re-places the same buttons in the shape's columns with its height, gap, flag and name size.</summary>
	public void Place(OnboardingShape shape)
	{
		int columns = OnboardingLayout.LanguageColumns(shape, stories: _ticks);
		ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
		RowDefinitions = [.. Enumerable.Range(0, OnboardingLayout.RowsFor(_cells.Count, columns)).Select(_ => new RowDefinition(GridLength.Auto))];
		ColumnSpacing = RowSpacing = OnboardingLayout.LanguageGap(shape);
		Padding = new Thickness(0, 0, 0, EdgeDepth); // the last row's edge is inside the scroll area
		LanguageTile tile = OnboardingLayout.LanguageTileOf(shape, stories: _ticks);
		_tile = tile;
		for (int i = 0; i < _cells.Count; i++)
		{
			GridCell place = OnboardingLayout.CellOf(i, columns);
			SetRow((BindableObject)_cells[i].Root, place.Row); // the cast picks the static setter over Grid's own IView one
			SetColumn((BindableObject)_cells[i].Root, place.Column);
			_cells[i].Root.HeightRequest = OnboardingLayout.LanguageButtonHeight(shape);
			_cells[i].Name.FontSize = tile.Name;
			_cells[i].Tick.Margin = new Thickness(tile.Gap, 0, 0, 0); // the gaps belong to the tick and the flag, so a tick that is not shown takes no width at all
			PadFace(_cells[i]);
			PlaceFlag(_cells[i], tile);
			FitName(_cells[i]); // a new shape of the same width raises no SizeChanged
		}
	}

	private static void PlaceFlag(LanguageCell cell, LanguageTile tile)
	{
		if (cell.Row.Children.OfType<FlagRing>().FirstOrDefault() is { } old)
		{
			if (old.WidthRequest == tile.Flag)
			{
				return; // every flag size has one gap (LanguageTileOf)
			}

			cell.Row.Children.Remove(old);
		}

		cell.Row.Add(new FlagRing(cell.Code, tile.Flag, FlagRingThickness, FlagRingColour) { Margin = new Thickness(0, 0, tile.Gap, 0) }, 0, 0);
	}

	/// <summary>Presses the button that has the keyboard focus (Space on the Windows head); false when none has it.</summary>
	public bool PressFocused()
	{
		if (_cells.FirstOrDefault(cell => cell.Hit is { IsFocused: true }) is not { } focused)
		{
			return false;
		}

		_pressed(focused.Code);
		return true;
	}
}
