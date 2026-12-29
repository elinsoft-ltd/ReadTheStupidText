using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application.Settings;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

/// <summary>What a new install still owes the grown-up (Slice 93, Decision 98).</summary>
public static class FirstRunState
{
	/// <summary>A fresh install has no language yet: Dino no longer picks English by itself. Every install made
	/// before this slice stored one at launch, so none of them sees the first run.</summary>
	public static bool IsNeeded(ISettingsStore settings) => settings.Language is null;
}

/// <summary>The coral call-to-action of the first-run screens (onboarding mock): 56 high by default (50 or 52 beside the panes, see <see cref="SetSize"/>), fully rounded, a 5 px darker edge underneath (<see cref="EdgeDepth"/> where a mock asks for another).</summary>
public sealed class CoralButton : Border
{
	private const double DefaultFaceHeight = 56;
	private const double DefaultEdgeDepth = 5;
	private const string DisabledFill = "#e6dfd0";
	private double _edgeDepth = DefaultEdgeDepth;
	private readonly Border _face;
	private readonly Label _label = new()
	{
		FontSize = 17,
		FontAttributes = FontAttributes.Bold,
		TextColor = Colors.White,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
	};

	private readonly HorizontalStackLayout _content = new() { Spacing = 10, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
	private bool _active = true;

	public CoralButton()
	{
		StrokeThickness = 0;
		Padding = new Thickness(0, 0, 0, _edgeDepth);
		_face = new Border
		{
			StrokeThickness = 0,
			Content = _content,
		};
		_content.Children.Add(_label);
		Content = _face;
		SetSize(double.NaN, DefaultFaceHeight);
		Look();
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => Clicked?.Invoke(this, EventArgs.Empty); // no-tap-count: the page that owns this button counts it with UiUsage.Press
		GestureRecognizers.Add(tap);
		SemanticProperties.SetHint(this, string.Empty);
	}

	public event EventHandler? Clicked;

	public string Text
	{
		get => _label.Text;
		set
		{
			_label.Text = value;
			SemanticProperties.SetDescription(this, value);
		}
	}

	/// <summary>The label's size where a mock asks for another than the usual 17.</summary>
	public double TextSize
	{
		set => _label.FontSize = value;
	}

	/// <summary>The darker edge under the face where a mock asks for another than the usual 5 (the setup steps of Slice 701: 4).</summary>
	public double EdgeDepth
	{
		set
		{
			_edgeDepth = value;
			Padding = new Thickness(0, 0, 0, value);
			SetSize(double.NaN, _face.HeightRequest);
		}
	}

	/// <summary>Puts an icon before the text (the open book of "Ready for my child").</summary>
	public IconKind Icon
	{
		set
		{
			_content.Children.Clear();
			_content.Children.Add(new IconView { Kind = value, Color = Colors.White, Size = 22, StrokeWidth = 2.2, VerticalOptions = LayoutOptions.Center });
			_content.Children.Add(_label);
		}
	}

	/// <summary>False draws the button as the picker's dead Continue (pale fill, no edge, muted text); it still receives taps, the page decides what they do.</summary>
	public bool Active
	{
		get => _active;
		set
		{
			_active = value;
			Look();
		}
	}

	/// <summary>The face's height and the button's width (NaN fills the column): 56 high stacked, 50 (52 on Windows) beside the panes.</summary>
	public void SetSize(double width, double height)
	{
		StrokeShape = new RoundRectangle { CornerRadius = (height + _edgeDepth) / 2 };
		_face.StrokeShape = new RoundRectangle { CornerRadius = height / 2 };
		_face.HeightRequest = height;
		WidthRequest = double.IsNaN(width) ? -1 : width;
	}

	private void Look()
	{
		BackgroundColor = _active ? DinoTokens.Get(DinoTokens.CoralEdge) : Colors.Transparent;
		_face.BackgroundColor = _active ? DinoTokens.Get(DinoTokens.Coral) : Color.FromArgb(DisabledFill);
		_label.TextColor = _active ? Colors.White : DinoTokens.Get(DinoTokens.Muted);
	}
}

/// <summary>
/// The first run (Slice 93, Decision 98; Slice 701, board Main): step 1, the grown-up taps a language. The tap is the whole step: it stores the language and moves on, there is no Continue and no way back. Then come the
/// story languages (<see cref="OnboardingLanguagesPage"/>), the listen, voice and notification steps (<see cref="OnboardingRoute"/>). A kill on the next page reopens it (<see cref="FirstBooksGate"/>), a kill after
/// resumes at the saved step (<see cref="OnboardingState"/>). The page sits on <see cref="OnboardingShell"/>.
/// </summary>
public partial class FirstRunPage : ContentPage
{
	private const string LanguageIdPrefix = "FirstRunLanguage-"; // every language button has its own fixed id, set once where it is made; the pick shows by colour only
	private const double HeadingGap = 12;

	private readonly ISettingsStore _settings;
	private readonly UsageCounter _usage;
	private readonly IServiceProvider _services;
	private readonly Label _question = LanguageButtonGrid.Heading(AppResources.FirstRun_Hello);
	private readonly LanguageButtonGrid _languages;
	private OnboardingShell _languageShell = null!;
	private string _selected;
	private bool _picked;
	private Size _windowSize;
	private OnboardingShape? _shape;
	private readonly FirstFrameWatch _firstFrame = new("language");

	public FirstRunPage(ISettingsStore settings, UsageCounter usage, IServiceProvider services)
	{
		InitializeComponent();
		_selected = LanguageChoice.Current(settings);
		_settings = settings;
		_usage = usage;
		_services = services;
		_languages = new LanguageButtonGrid(LanguageNames.All.Select(l => (l.Code, l.NativeName)), LanguageIdPrefix, UiControls.Language, Pick);
		BuildLanguagePanel();
	}

	private void BuildLanguagePanel()
	{
		_question.Margin = new Thickness(0, 0, 0, HeadingGap);
		_languageShell = new OnboardingShell(_question, new ScrollView { Content = _languages }, foot: null, stepBar: new OnboardingStepBar(OnboardingStep.Language));
		_languageShell.SizeChanged += (_, _) => Dispatcher.Dispatch(OnShellSized);
		LanguagePanel.Children.Add(_languageShell);
		ShowSelection();
	}

	private void ShowSelection() => _languages.Show(code => code == _selected, _ => true);

	/// <summary>Slice 701: no setup page goes back (Android Back and Esc do nothing; the page is a root, so iOS has no edge swipe).</summary>
	protected override bool OnBackButtonPressed() => true;

	// One skeleton for every size, the step bar on top. Rotating only re-places views, so the page shown stays.
	protected override void OnAppearing()
	{
		base.OnAppearing();
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
		LayOut(Width, Height); // Slice 750 P2: a size that arrived before the page was on screen lays the shell out now, not at the next size change (a repeat at the same size does nothing)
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

	// Slice 750 P2: the shell and the grid are placed once, from the display's size, as soon as the page has a handler and before its first draw (a phone started sideways showed bare stacked views for about 2.8 s); the real size from OnSizeAllocated still wins.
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
		Arrange(LanguageButtonGrid.ShapeIn(_windowSize, _languageShell));
	}

	// The shell gets its own width after the page's: the columns of a phone held sideways, first taken from the window's width, then follow the shell's.
	private void OnShellSized()
	{
		if (!_windowSize.IsZero && LanguageButtonGrid.ShapeIn(_windowSize, _languageShell) is var shape && shape != _shape)
		{
			Arrange(shape);
		}
	}

	private void Arrange(OnboardingShape shape)
	{
		_languageShell.PlaceLanguages(shape, OnboardingLayout.LanguagesFit(_windowSize.Height, shape, LanguageNames.All.Count, foot: false));
		if (shape != _shape)
		{
			_shape = shape;
			_question.FontSize = OnboardingLayout.LanguagesHeading(shape);
			_languages.Place(shape);
			LogLayout();
		}
	}

	// Debug-only marker the landscape flow reads: the layout, the page shown and the picked language (selected=<code>); [Redesign] names the page and shape for the onboarding flow.
	private void LogLayout()
	{
#if DEBUG
		if (_shape is { } shape && OnboardingLayout.LanguageRoomKnown(shape))
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Landscape] firstrun split={shape.Split} columns={OnboardingLayout.LanguageColumns(shape)} page=language selected={_selected}");
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] onboarding page=language shape={LanguageButtonGrid.NameOf(shape)}");
		}
#endif
	}

	// The tap saves the language and opens step 2 as a root of its own, in the words of the language just applied. A second tap while the page changes does nothing.
	private void Pick(string code)
	{
		if (_picked)
		{
			return;
		}

		_picked = true;
		_selected = code;
		ShowSelection();
		LogLayout();
		FirstBooksGate.StoryLanguagesPending = true; // before the language is stored: a kill in between reopens this page (no language yet) or step 2, never the shelf
		LanguageChoice.Apply(code, _settings);
		OnboardingUsage.Started(_usage); // Slice 362
		OnboardingUsage.StepDone(_usage, OnboardingStep.Language);
		((DinoApp)Microsoft.Maui.Controls.Application.Current!).ReplaceRoot(ActivatorUtilities.CreateInstance<OnboardingLanguagesPage>(_services));
	}
}
