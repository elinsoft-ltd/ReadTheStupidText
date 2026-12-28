using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared.Waiting;
using UsageEventName = DinoReader.Core.UsageEventName;

namespace DinoReader;

/// <summary>
/// The first run's own page of The Three Little Pigs (Slice 701 part B): the one book page that ships in the app (<c>Resources/Raw/onboarding-sample</c>), so the listen and voice steps need no internet and no book on the shelf.
/// The files are copied to the cache once per process, as the reading page's clip cache does, since the player and the picture want a real path.
/// </summary>
internal static class OnboardingSampleFiles
{
	private static readonly SemaphoreSlim Gate = new(1, 1);
	private static readonly HashSet<string> Copied = new(StringComparer.Ordinal);
	private static OnboardingSample? _sample;

	private static string Folder => System.IO.Path.Combine(FileSystem.CacheDirectory, "onboarding-sample-" + AppInfo.VersionString);

	public static async Task<OnboardingSample> LoadAsync()
	{
		if (_sample is null)
		{
			using var reader = new StreamReader(await FileSystem.OpenAppPackageFileAsync(OnboardingDemo.SampleAsset));
			_sample = OnboardingSample.Parse(await reader.ReadToEndAsync());
		}

		return _sample;
	}

	public static Task<string> PictureAsync() => PathAsync(OnboardingDemo.PictureAsset);

	public static Task<string> ClipAsync(string clip) => PathAsync(OnboardingDemo.AssetPrefix + clip);

	private static async Task<string> PathAsync(string asset)
	{
		string path = System.IO.Path.Combine(Folder, asset);
		await Gate.WaitAsync();
		try
		{
			if (!Copied.Contains(asset) || !File.Exists(path))
			{
				await CopyAsync(asset, path);
				Copied.Add(asset);
			}

			return path;
		}
		finally
		{
			Gate.Release();
		}
	}

	private static async Task CopyAsync(string asset, string path)
	{
		string partial = path + ".part";
		Directory.CreateDirectory(Folder);
		await using (Stream from = await FileSystem.OpenAppPackageFileAsync(asset))
		await using (FileStream to = File.Create(partial))
		{
			await from.CopyToAsync(to);
		}

		File.Move(partial, path, overwrite: true);
	}
}

/// <summary>What the listen and voice pages share: the onboarding shell with its step bar and heading, laid out as the two language steps are, no way back, and the app going to the background and coming back.</summary>
internal abstract class OnboardingSamplePage : ContentPage, IDinoKeyTarget
{
	private const double HeadGap = 12;
	private const double PicturePaneMargin = 16;

	private readonly Label _heading;
	private readonly string _name;
	private OnboardingShell _shell = null!;
	private Size _windowSize;
	private OnboardingShape? _shape;
	private readonly FirstFrameWatch _firstFrame = new("listen");

	protected OnboardingSamplePage(string automationId, string name, string heading)
	{
		_name = name;
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		AutomationId = automationId;
		_heading = LanguageButtonGrid.Heading(heading);
		_heading.Margin = new Thickness(0, 0, 0, HeadGap);
	}

	/// <summary>True while the page is on screen and the app is in front.</summary>
	protected bool InFront { get; private set; }

	/// <summary>
	/// Builds the shell around the page's own picture and foot; called once, at the end of the page's constructor. <paramref name="middle"/> is what only a paired page says between the heading and the foot, and
	/// <paramref name="footFills"/> gives the foot all that room there.
	/// </summary>
	protected OnboardingShell Build(View picture, View foot, OnboardingStep step, View? middle = null, bool footFills = false) =>
		_shell = new OnboardingShell(_heading, picture, foot, stepBar: new OnboardingStepBar(step)) { RightIsPicture = true, PictureMargin = PicturePaneMargin, Middle = middle, FootFills = footFills };

	/// <summary>The page's own sizes for <paramref name="shape"/>.</summary>
	protected abstract void Place(OnboardingShape shape);

	/// <summary>The app went to the background, or the page is going.</summary>
	protected abstract void OnHidden();

	/// <summary>The app is in front again.</summary>
	protected virtual void OnBackInFront()
	{
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		InFront = true;
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
		if (Window is { } window)
		{
			window.Stopped -= OnWindowStopped;
			window.Stopped += OnWindowStopped;
			window.Resumed -= OnWindowResumed;
			window.Resumed += OnWindowResumed;
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		FoldState.Changed -= OnFoldChanged;
		if (Window is { } window)
		{
			window.Stopped -= OnWindowStopped;
			window.Resumed -= OnWindowResumed;
		}

		InFront = false;
		OnHidden();
	}

	private void OnWindowStopped(object? sender, EventArgs e)
	{
		InFront = false;
		OnHidden();
	}

	private void OnWindowResumed(object? sender, EventArgs e)
	{
		InFront = true;
		OnBackInFront();
	}

	// A fold state that arrives after the window size (or the Debug hook, at an unchanged size) lays the page out again.
	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		_windowSize = default;
		LayOut(Width, Height);
	});

	// Slice 750 P2: the shell is placed once, from the display's size, as soon as the page has a handler and before its first draw; the real size from OnSizeAllocated still wins.
	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		if (Handler is not null && _shape is null)
		{
			Size guess = FirstFrameWatch.Guess();
			LayOut(guess.Width, guess.Height);
		}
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
		if (shape == _shape)
		{
			return;
		}

		_shape = shape;
		_shell.PlaceLanguages(shape, fits: false);
		_heading.FontSize = OnboardingLayout.LanguagesHeading(shape);
		Place(shape);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Redesign] onboarding page={_name} shape={LanguageButtonGrid.NameOf(shape)}");
#endif
	}

	protected void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Onboarding] {_name} {line}"); // the onboarding flows' expect-log markers (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader onboarding {_name} {line}");
	}

	/// <summary>Slice 701: no setup page goes back (Android Back and Esc do nothing; the page is a root, so iOS has no edge swipe).</summary>
	protected override bool OnBackButtonPressed() => true;

	DinoScreen IDinoKeyTarget.Screen => DinoScreen.FirstBooks;

	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key) => action == DinoKeyAction.Back || OnKey(action);

	/// <summary>Windows: Enter (<see cref="DinoKeyAction.PickContinue"/>) and Space (<see cref="DinoKeyAction.PickToggle"/>); false leaves the key to the control that has the focus.</summary>
	protected abstract bool OnKey(DinoKeyAction action);
}

/// <summary>The bundled page's picture (boards i8_O3 and i8_O5): rounded, always filled, its middle 38% down as in the boards. What the page lays over it goes in <see cref="Over"/>.</summary>
internal sealed class OnboardingPicture : Border
{
	private const double Corner = 18;
	private const string EmptyFill = "#F0E8D8";

	private readonly AbsoluteLayout _frame = new() { IsClippedToBounds = true, InputTransparent = true };
	private readonly Image _image = new() { Aspect = Aspect.Fill };

	public OnboardingPicture(string path)
	{
		StrokeThickness = 0;
		StrokeShape = new RoundRectangle { CornerRadius = Corner };
		BackgroundColor = Color.FromArgb(EmptyFill);
		_image.Source = ImageSource.FromFile(path);
		_frame.Children.Add(_image);
		Over = new Grid { IsClippedToBounds = true, FlowDirection = FlowDirection.LeftToRight, Children = { _frame } };
		Content = Over;
		SizeChanged += (_, _) => Dispatcher.Dispatch(CoverFrame); // after the layout pass that gave the picture its size
	}

	public Grid Over { get; }

	private void CoverFrame()
	{
		if (Width > 0 && Height > 0)
		{
			(double x, double y, double width, double height) = OnboardingDemo.Cover(Width, Height);
			AbsoluteLayout.SetLayoutBounds(_image, new Rect(x, y, width, height));
		}
	}
}

/// <summary>
/// The language switch on the listen step's picture (Slice 701 B3, board i8_O3): one flag button per story language, the one being read filled brand blue. Two languages stand side by side as in the board; three stand under each other, so they never cover the speaker's name.
/// </summary>
internal sealed class OnboardingLanguageSwitch : StackLayout
{
	private const double ButtonHeight = 44;
	private const double ButtonGap = 6;
	private const double Corner = 14;
	private const double SidePadding = 12;
	private const double InnerGap = 8;
	private const double FlagSize = 24;
	private const double FlagRingThickness = 1.5;
	private const double NameSize = 15;
	private const double Line = 2;
	private const double EdgeDepth = 3;
	private const int MostInARow = 2;
	private const string LineColour = "#e6dcc8";
	private static readonly Color FlagRingColour = Color.FromRgba(43 / 255.0, 37 / 255.0, 64 / 255.0, 0.12);

	private readonly Action<string> _pressed;
	private readonly List<(string Code, Border Face, Label Name, Button Hit)> _buttons = [];

	public OnboardingLanguageSwitch(IReadOnlyList<string> languages, Action<string> pressed)
	{
		_pressed = pressed;
		Orientation = languages.Count > MostInARow ? StackOrientation.Vertical : StackOrientation.Horizontal;
		Spacing = ButtonGap;
		HorizontalOptions = LayoutOptions.End;
		VerticalOptions = LayoutOptions.Start;
		AutomationId = "OnboardingLanguageSwitch";
		SemanticProperties.SetDescription(this, AppResources.Story_Language);
		foreach ((string code, string name) in LanguageNames.All.Where(l => languages.Contains(l.Code)).OrderBy(l => languages.ToList().IndexOf(l.Code)))
		{
			Children.Add(BuildButton(code, name));
		}

		TallestHeight = Orientation == StackOrientation.Horizontal ? ButtonHeight : (_buttons.Count * (ButtonHeight + ButtonGap)) - ButtonGap;
	}

	/// <summary>The switch's height, which the words under it leave free.</summary>
	public double TallestHeight { get; }

	private Grid BuildButton(string code, string name)
	{
		var label = new Label { Text = name, FontSize = NameSize, FontAttributes = FontAttributes.Bold, FontFamily = DinoFonts.ForText(name, DinoFonts.Ui), VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap };
		var row = new HorizontalStackLayout { Spacing = InnerGap, Children = { new FlagRing(code, FlagSize, FlagRingThickness, FlagRingColour) { VerticalOptions = LayoutOptions.Center }, label } };
		var face = new Border { StrokeThickness = Line, StrokeShape = new RoundRectangle { CornerRadius = Corner }, Padding = new Thickness(SidePadding - Line, 0), Content = row };
		var hit = new Button { AutomationId = "OnboardingLanguage-" + code, Text = name, BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, CornerRadius = (int)Corner };
		UiUsage.Press(hit, UiControls.Language, () => _pressed(code)); // the transparent button gives the keyboard focus and one element for a screen reader, as on the language steps
		_buttons.Add((code, face, label, hit));
		return new Grid { HeightRequest = ButtonHeight, Children = { face, hit } };
	}

	/// <summary>Fills the button of the language being read.</summary>
	public void Show(string language)
	{
		foreach ((string code, Border face, Label name, Button hit) in _buttons)
		{
			bool on = code == language;
			face.BackgroundColor = on ? DinoTokens.Get(DinoTokens.Brand) : Colors.White;
			face.Stroke = on ? DinoTokens.Get(DinoTokens.Brand) : Color.FromArgb(LineColour);
			face.Shadow = on ? new Shadow { Brush = DinoTokens.Get(DinoTokens.BrandEdge), Offset = new Point(0, EdgeDepth), Radius = 0, Opacity = 1 } : null!;
			name.TextColor = on ? Colors.White : DinoTokens.Get(DinoTokens.Ink);
			SemanticProperties.SetDescription(hit, on ? AppResources.Format(AppResources.Store_ChipSelected, name.Text) : name.Text);
		}
	}

	/// <summary>Windows, Space: presses the button that has the focus; false when none has.</summary>
	public bool PressFocused()
	{
		if (_buttons.FirstOrDefault(b => b.Hit.IsFocused) is not { Hit: { } hit } focused)
		{
			return false;
		}

		UiUsage.CountThenRun(hit, UiControls.Language, () => _pressed(focused.Code));
		return true;
	}
}

/// <summary>
/// Step 3 of the first run, "Hear Dino read" (Slice 701 part B, board i8_O3): the bundled page reads by itself, the sentence being read is highlighted, the tag shows who speaks and the switch reads the page again in another of the family's languages.
/// Continue is live from the start. It is not the reading page and counts no book open or finish.
/// </summary>
internal sealed class OnboardingListenPage : OnboardingSamplePage
{
	private const double Inset = 10;
	private const double PanelInset = 8;
	private const double PanelCorner = 14;
	private const double PanelHeightStep = 0.5;
	private const double TagHeight = 30;
	private const double TagSize = 13;
	private const double TextSize = 17;
	private const double TextWideSize = 21;
	private const double TextPairedSize = 20;
	private const double ContinueTextSize = 18;
	private const double ContinueEdge = 4;
	private const string TagInk = "#3f3bc4";
	private const string OtherInk = "#6f6884";
	private const string Highlight = "#FFE27A";

	private readonly OnboardingSample _sample;
	private readonly IRecordingPlayer _player;
	private readonly Func<Task> _continued;
	private readonly OnboardingReadAlong _read = new();
	private readonly BusyGuard _busy = new();
	private readonly OnboardingPicture _picture;
	private readonly OnboardingLanguageSwitch? _switch;
	private readonly Label _speaker = new() { FontSize = TagSize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(TagInk), VerticalOptions = LayoutOptions.Center };
	private readonly Border _tag;
	private readonly Label _text = new() { LineHeight = 1.5, FontSize = TextSize, AutomationId = "OnboardingPageText", Margin = new Thickness(SentenceMarker.Halo), VerticalOptions = LayoutOptions.Start };
	private readonly SentenceMarkerView _marker;
	private readonly UsageCounter _usage;
	private readonly ScrollView _textScroll;
	private readonly Border _panel;
	private readonly OnboardingExplainer _explainer;
	private readonly CoralButton _continue = new() { Text = AppResources.Common_Continue, AutomationId = "OnboardingContinue", TextSize = ContinueTextSize, EdgeDepth = ContinueEdge };
	private string _language;
	private bool _started;
	private bool _left;

	/// <summary><paramref name="languages"/> are the family's story languages, the first one read first; <paramref name="continued"/> runs once, when the grown-up presses Continue.</summary>
	public OnboardingListenPage(OnboardingSample sample, string picturePath, IRecordingPlayer player, UsageCounter usage, IReadOnlyList<string> languages, Func<Task> continued)
		: base("OnboardingListen", "listen", AppResources.Onboarding_ListenTitle)
	{
		_sample = sample;
		_player = player;
		_usage = usage;
		_continued = continued;
		_language = sample.Held(languages[0]);
		_picture = new OnboardingPicture(picturePath);
		_tag = BuildTag(_speaker);
		_marker = new SentenceMarkerView(_text, Color.FromArgb(Highlight));
		_textScroll = new ScrollView { Content = new Grid { Children = { _marker, _text } } }; // the marker lies under the words
		_panel = BuildPanel(_textScroll);
		_picture.Over.Children.Add(_tag);
		_picture.Over.Children.Add(_panel);
		if (languages.Count > 1)
		{
			_switch = new OnboardingLanguageSwitch(languages, ReadIn) { Margin = new Thickness(Inset) };
			_picture.Over.Children.Add(_switch);
		}

		_picture.SizeChanged += (_, _) => Dispatcher.Dispatch(FitPanel);
		UiUsage.Press(_continue, UiControls.Continue, () => BackgroundWork.Run(FallbackArea.Ui, ContinueAsync, FallbackReason.TapFailed));
		_explainer = BuildExplainer(languages.Count > 1);
		Content = Build(_picture, _continue, OnboardingStep.Listen, _explainer);
		ShowLanguage();
		ShowLine();
	}

	// Boards win_O3 and duo_O3. The language row speaks of the flags on the picture, so it shows only with them.
	private static OnboardingExplainer BuildExplainer(bool flags)
	{
		OnboardingRow follow = new(OnboardingExplainer.PencilIcon, AppResources.OnboardingWide_FollowTitle, AppResources.OnboardingWide_FollowBody);
		OnboardingRow speaker = new(OnboardingExplainer.SpeechIcon, AppResources.OnboardingWide_SpeakerTitle, AppResources.OnboardingWide_SpeakerBody);
		OnboardingRow change = new(OnboardingExplainer.GlobeIcon, AppResources.OnboardingWide_SwitchTitle, AppResources.OnboardingWide_SwitchBody);
		return new OnboardingExplainer(AppResources.OnboardingWide_ListenLead, flags ? [follow, speaker, change] : [follow, speaker]);
	}

	private static Border BuildTag(Label speaker) => new()
	{
		HeightRequest = TagHeight,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = TagHeight / 2 },
		Padding = new Thickness(12, 0),
		Margin = new Thickness(Inset),
		BackgroundColor = Colors.White.WithAlpha(0.94f),
		HorizontalOptions = LayoutOptions.Start,
		VerticalOptions = LayoutOptions.Start,
		AutomationId = "OnboardingSpeaker",
		IsVisible = false,
		Content = speaker,
	};

	private static Border BuildPanel(View text) => new()
	{
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = PanelCorner },
		Padding = new Thickness(12 - SentenceMarker.Halo, 10 - SentenceMarker.Halo), // the words keep the marker's halo of room inside
		Margin = new Thickness(PanelInset),
		BackgroundColor = Colors.White.WithAlpha(0.95f),
		VerticalOptions = LayoutOptions.End,
		Content = text,
	};

	protected override void Place(OnboardingShape shape)
	{
		(double width, double height) = OnboardingLayout.ContinueSize(shape);
		_continue.SetSize(width, height);
		_continue.HorizontalOptions = shape.Split ? LayoutOptions.End : LayoutOptions.Fill;
		_text.FontSize = shape.Paired ? TextPairedSize : shape.Mode == OnboardingMode.Centred ? TextWideSize : TextSize;
		_explainer.Place(OnboardingLayout.PairedSizesOf(shape));
		Dispatcher.Dispatch(FitPanel); // after this layout pass, at the new text size
	}

	// The panel's height comes from measuring its words, never from layout (Android filled the picture up to the cap). Long words on a low picture scroll in it
	// instead of covering the speaker's name and the switch. Nothing is set before the page is on screen, nor when the height is unchanged.
	private void FitPanel()
	{
		double inner = _picture.Width - (2 * PanelInset) - _panel.Padding.HorizontalThickness;
		if (inner <= 0 || _picture.Height <= 0)
		{
			return;
		}

		double words = Math.Ceiling(_text.Measure(inner, double.PositiveInfinity).Height); // the label's margin, the marker's halo, is in it; rounded up so a fraction of a pixel never makes the text scroll (Slice 750 P2)
		if (words <= 0)
		{
			return;
		}

		double taken = Inset + Math.Max(TagHeight, _switch?.TallestHeight ?? 0) + (2 * PanelInset);
		double height = OnboardingLayout.ListenPanelHeight(words, _panel.Padding.VerticalThickness, _picture.Height, taken);
		if (Math.Abs(height - _panel.HeightRequest) > PanelHeightStep)
		{
			_panel.HeightRequest = height;
		}
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		UiScreen.Show(UiScreens.Reading, this);
		if (!_started)
		{
			_started = true;
			Log($"enter page={_sample.Page} language={_language}");
			StartRead();
		}
	}

	// ---- the read ----

	private void StartRead()
	{
		int run = _read.Start(_sample.ClipsOf(_language));
		Log("playing");
		ShowLine();
		PlayCurrent(run);
	}

	private void StopRead()
	{
		_read.Stop();
		_player.Stop();
		ShowLine();
	}

	private void PlayCurrent(int run) => BackgroundWork.Run(FallbackArea.Speech, () => PlayCurrentAsync(run));

	private async Task PlayCurrentAsync(int run)
	{
		if (_read.Current is not { } clip)
		{
			return;
		}

		string? path = await ClipPathAsync(clip.File);
		if (_read.Run != run || !InFront)
		{
			return; // another language, Continue, or the app went to the background while the file was fetched
		}

		if (path is null)
		{
			Next(run);
			return;
		}

		_player.Play(path, () => Next(run), () =>
		{
			Log($"clip failed {clip.File}");
			Next(run);
		});
	}

	private async Task<string?> ClipPathAsync(string file)
	{
		try
		{
			return await OnboardingSampleFiles.ClipAsync(file);
		}
		catch (Exception ex)
		{
			// no-fallback: a clip that could not be copied from the app is passed over; the words stay on the page and Continue is live
			Log($"clip not copied {file}: {ex.Message}");
			return null;
		}
	}

	// The clip is over: the next one plays, or the page is done. A finished player that belongs to an older read changes nothing.
	private void Next(int run)
	{
		if (_read.Run != run)
		{
			return;
		}

		int? before = _read.Line;
		bool more = _read.Next();
		if (_read.Line != before)
		{
			ShowLine();
		}

		if (more)
		{
			PlayCurrent(run);
			return;
		}

		Log("page-ended");
	}

	// In the background the read waits; back in front the clip it was on plays again.
	protected override void OnHidden() => _player.Stop();

	protected override void OnBackInFront() => PlayCurrent(_read.Run);

	private void ReadIn(string code)
	{
		if (_left)
		{
			return; // a flag tapped just after Continue must not restart the audio (Slice 750 P2)
		}

		string before = _language;
		_language = _sample.Held(code);
		if (_language != before)
		{
			_usage.RecordGeneral(UsageEventName.StoryLanguageSwitched, _language); // a tap or a Space press on another flag
		}

		Log($"language={_language}");
		_player.Stop();
		ShowLanguage();
		StartRead();
	}

	// ---- what shows ----

	private void ShowLanguage()
	{
		_switch?.Show(_language);
		_text.FontFamily = DinoFonts.ReadingFor(_language);
		_text.FlowDirection = DinoFonts.IsRightToLeft(_language) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
	}

	private void ShowLine()
	{
		IReadOnlyList<OnboardingSampleLine> lines = _sample.LinesOf(_language);
		int? now = _read.Line;
		var words = new FormattedString();
		(int markStart, int markLength, int length) = (0, 0, 0);
		for (int i = 0; i < lines.Count; i++)
		{
			if (i > 0)
			{
				words.Spans.Add(new Span { Text = " " });
				length++;
			}

			if (i == now)
			{
				(markStart, markLength) = (length, lines[i].Text.Length);
			}

			words.Spans.Add(LineSpan(lines[i].Text, i == now));
			length += lines[i].Text.Length;
		}

		_text.FormattedText = words;
		FitPanel();
		_marker.Mark(markStart, markLength);
		string? speaker = now is { } line ? lines[line].Speaker : null;
		_speaker.Text = speaker ?? string.Empty;
		_tag.IsVisible = speaker is not null; // the storyteller has no tag
		if (now is { } current)
		{
			Log($"line {current + 1} speaker={speaker ?? "storyteller"}");
			BackgroundWork.Run(FallbackArea.Ui, () => ShowInPanelAsync(lines, current), FallbackReason.LayoutFailed);
		}
	}

	private Span LineSpan(string text, bool now) =>
		new() { Text = text, FontFamily = DinoFonts.ReadingFor(_language), TextColor = now ? DinoTokens.Get(DinoTokens.Ink) : Color.FromArgb(OtherInk) };

	// Only when the words are taller than the panel: the line being read is brought up by its share of the text.
	private Task ShowInPanelAsync(IReadOnlyList<OnboardingSampleLine> lines, int line)
	{
		double spare = _text.Height + (2 * SentenceMarker.Halo) - _textScroll.Height; // the words and the marker's room round them
		if (spare <= 0 || _textScroll.Height <= 0)
		{
			return Task.CompletedTask;
		}

		double before = lines.Take(line).Sum(l => l.Text.Length);
		double all = lines.Sum(l => l.Text.Length);
		return _textScroll.ScrollToAsync(0, Math.Min(spare, _text.Height * before / all), animated: !ReduceMotion.IsOn);
	}

	// ---- Continue and the keys ----

	private Task ContinueAsync() => _busy.RunAsync(async () =>
	{
		if (_left)
		{
			return; // a second press while the next page comes in
		}

		_left = true;
		StopRead();
		Log("continue");
		await _continued();
	});

	// Windows: Enter is Continue; Space presses the language button that has the focus, else stops the read or starts it again.
	protected override bool OnKey(DinoKeyAction action)
	{
		switch (action)
		{
			case DinoKeyAction.PickContinue when !_continue.IsFocused:
				UiUsage.Tap(UiControls.Continue); // Enter as Continue counts like the press (the focused button counts itself); Slice 750 P2
				BackgroundWork.Run(FallbackArea.Ui, ContinueAsync, FallbackReason.TapFailed);
				return true;
			case DinoKeyAction.PickToggle when !_continue.IsFocused:
				if (_switch?.PressFocused() != true)
				{
					StopOrStart();
				}

				return true;
			default:
				return false;
		}
	}

	private void StopOrStart()
	{
		if (_left)
		{
			return;
		}

		bool reading = _read.Current is not null;
		UiUsage.Tap(reading ? UiControls.Stop : UiControls.Play);
		if (reading)
		{
			StopRead();
			Log("stopped");
			return;
		}

		StartRead();
	}
}

/// <summary>What is left of the reading page's part in the first run (Slice 701 took the demo read out of it).</summary>
public partial class ReadingPage
{
	private static readonly object? _onboarding = null; // Slice 701: the page is never part of the first run; the layout and the lock-screen card still ask

	private static int? DemoFirstSentence() => null; // Slice 701: no demo page any more; a language change goes on at the sentence being read

	/// <summary>Slice 362: the page is replaced as the window's root (never popped): the read stops and its handlers go, the same clean-up as leaving the stack. A page that never appeared has nothing to release.</summary>
	internal void ReleaseWhenReplaced()
	{
		if (_onStack)
		{
			LeavePage();
		}
	}
}
