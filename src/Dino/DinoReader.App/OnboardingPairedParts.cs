using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>The left pane beside the two language steps on Windows and an open foldable (Slice 701 part E, boards win_O1, win_O2, duo_O1 and duo_O2): the app's icon and its name on the brand tint.</summary>
internal sealed class OnboardingLogoPane : Grid
{
	private const string Icon = "dino_wait.png"; // the largest copy of the app icon in the package

	private readonly Border _frame = new() { StrokeThickness = 0, HorizontalOptions = LayoutOptions.Center, Content = new Image { Source = Icon, Aspect = Aspect.AspectFill } };
	private readonly Label _name = new() { Text = AppResources.NewBooksPush_AskApp, FontFamily = DinoFonts.Ui, TextColor = DinoTokens.Get(DinoTokens.Ink), HorizontalOptions = LayoutOptions.Center };
	private readonly VerticalStackLayout _stack;

	public OnboardingLogoPane()
	{
		BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint);
		_name.FontFamily = DinoFonts.ForText(_name.Text, DinoFonts.Ui);
		DinoFonts.ApplyBold(_name);
		_stack = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _frame, _name } };
		Children.Add(_stack);
	}

	public void Place(LogoSizes sizes)
	{
		_frame.WidthRequest = _frame.HeightRequest = sizes.Icon;
		_frame.StrokeShape = new RoundRectangle { CornerRadius = sizes.Corner };
		_name.FontSize = sizes.Name;
		_stack.Spacing = sizes.Gap;
	}
}

/// <summary>One explaining row of a paired page: its icon on the boards' 24-unit grid, a short title and one line.</summary>
internal sealed record OnboardingRow(string Icon, string Heading, string Line);

/// <summary>
/// What a paired setup page says between its heading and its buttons (Slice 701 part E, boards win_O3, duo_O3 and duo_O6): one sentence and up to three rows, an icon in a tinted circle beside a title and a line.
/// It scrolls, so a long language or large text is never cut off.
/// </summary>
internal sealed class OnboardingExplainer : ScrollView
{
	public const string PencilIcon = "M4 20h16 M14 4l6 6-8 8H6v-6z";
	public const string SpeechIcon = "M4 5h16v11H9l-5 4z";
	public const string GlobeIcon = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0 M3 12h18 M12 3a14 14 0 0 1 0 18 M12 3a14 14 0 0 0 0 18";
	public const string PagesIcon = "M4 5h6v14H4z M14 5h6v14h-6z";
	public const string SettingsIcon = "M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0 M12 2v3 M12 19v3 M2 12h3 M19 12h3 M5 5l2 2 M17 17l2 2 M5 19l2-2 M17 7l2-2";

	private const double LeadSize = 16;
	private const double HeadingSize = 16;
	private const double LineSize = 14;
	private const double TextLineHeight = 1.4;
	private const double CircleSize = 40;
	private const double RowGap = 14;
	private const double BlockGap = 10;
	private const double IconGrid = 24;
	private const double IconSize = 20;
	private const double IconStroke = 2.2;

	private readonly Label _lead;
	private readonly VerticalStackLayout _rows = new();

	public OnboardingExplainer(string lead, params OnboardingRow[] rows)
	{
		_lead = Words(lead, LeadSize, DinoTokens.Body);
		_lead.LineHeight = TextLineHeight;
		foreach (OnboardingRow row in rows)
		{
			_rows.Children.Add(BuildRow(row));
		}

		Content = new VerticalStackLayout { Spacing = BlockGap, Children = { _lead, _rows } };
	}

	/// <summary>Other words than the page was built with (the blocked state of the notifications page), with or without the rows.</summary>
	public void Say(string lead, bool rows)
	{
		_lead.Text = lead;
		_lead.FlowDirection = UiFlow.ForText(lead);
		_rows.IsVisible = rows;
	}

	public void Place(PairedSizes sizes)
	{
		_rows.Spacing = sizes.RowsGap;
		_rows.Padding = new Thickness(0, sizes.RowsTop, 0, 0);
	}

	private static Grid BuildRow(OnboardingRow row)
	{
		Label heading = Words(row.Heading, HeadingSize, DinoTokens.Ink);
		DinoFonts.ApplyBold(heading);
		Label line = Words(row.Line, LineSize, DinoTokens.Body);
		line.LineHeight = TextLineHeight;
		var grid = new Grid { ColumnSpacing = RowGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
		grid.Add(BuildCircle(row.Icon), 0);
		grid.Add(new VerticalStackLayout { Children = { heading, line } }, 1);
		return grid;
	}

	private static Label Words(string text, double size, string colour) =>
		new() { Text = text, FontSize = size, FontFamily = DinoFonts.ForText(text, DinoFonts.Ui), TextColor = DinoTokens.Get(colour), FlowDirection = UiFlow.ForText(text) };

	private static Border BuildCircle(string icon) => new()
	{
		WidthRequest = CircleSize,
		HeightRequest = CircleSize,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = CircleSize / 2 },
		BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint),
		VerticalOptions = LayoutOptions.Start,
		Content = BuildIcon(icon),
	};

	// Drawn on its own grid and scaled as a whole, as IconView does, so the icon keeps its place and margins.
	private static AbsoluteLayout BuildIcon(string data)
	{
		var path = new Path
		{
			Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(data)!,
			Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.Brand)),
			StrokeThickness = IconStroke,
			StrokeLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round,
			AnchorX = 0,
			AnchorY = 0,
			Scale = IconSize / IconGrid,
		};
		AbsoluteLayout.SetLayoutBounds(path, new Rect(0, 0, IconGrid, IconGrid));
		return new AbsoluteLayout { WidthRequest = IconSize, HeightRequest = IconSize, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { path } };
	}
}
