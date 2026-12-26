using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>
/// The rows of the tour's card on an open foldable (Slice 701 part E, boards duo_T2 to duo_T4): what the ⋮ menu, Playlists and Settings hold, each an icon in a tinted square beside a title and one line. The other steps have none.
/// The icon stays at the left in every language (the layout never mirrors, Slice 96); each text takes its own direction.
/// </summary>
internal sealed class TourCardRows : VerticalStackLayout
{
	private const double RowGap = 10;
	private const double RowsTop = 2;
	private const double IconGap = 12;
	private const double SquareSize = 36;
	private const double SquareCorner = 12;
	private const double IconGrid = 24;
	private const double IconSize = 20;
	private const double IconStroke = 2.2;
	private const double HeadingSize = 15;
	private const double LineSize = 13.5;
	private const double LineHeightOfLines = 1.35;

	// The boards' icons on their 24-unit grid, rects and circles written as arcs.
	private const string MicIcon = "M12 3a3 3 0 0 1 3 3v5a3 3 0 0 1-6 0V6a3 3 0 0 1 3-3z M5 11a7 7 0 0 0 14 0 M12 18v3";
	private const string MoveIcon = "M5 9h14 M5 15h14 M9 5l-4 4 4 4";
	private const string RemoveIcon = "M4 7h16 M9 7V4.5h6V7 M6.5 7l1 13h9l1-13";
	private const string MoonIcon = "M20 14A8 8 0 1 1 10 4a6 6 0 0 0 10 10z";
	private const string CarIcon = "M5 16V11l2-5h10l2 5v5 M3 16h18 M7 19v-3 M17 19v-3";
	private const string ListIcon = "M4 6h11 M4 12h11 M4 18h7 M18 14v6l3-2 M15.5 19a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0-3 0";
	private const string GlobeIcon = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0 M3 12h18 M12 3a14 14 0 0 1 0 18 M12 3a14 14 0 0 0 0 18";
	private const string StarIcon = "M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z";

	private readonly List<Label> _lines = [];
	private TourStep? _shown;
	private string? _words;

	public TourCardRows()
	{
		Spacing = RowGap;
		Padding = new Thickness(0, RowsTop, 0, 0);
	}

	/// <summary>The rows of <paramref name="step"/>, built again only when the step or the app language changed.</summary>
	public void Show(TourStep step)
	{
		IReadOnlyList<TourCardRow> rows = RowsOf(step);
		string words = string.Join('|', rows.Select(row => row.Heading));
		if (_shown == step && _words == words)
		{
			return;
		}

		_shown = step;
		_words = words;
		_lines.Clear();
		Children.Clear();
		foreach (TourCardRow row in rows)
		{
			Children.Add(NewRow(row));
		}

		IsVisible = rows.Count > 0;
	}

	/// <summary>With or without the second lines (a card taller than its screen leaves them out).</summary>
	public void ShowLines(bool shown)
	{
		foreach (Label line in _lines)
		{
			line.IsVisible = shown;
		}
	}

	private static IReadOnlyList<TourCardRow> RowsOf(TourStep step) => step switch
	{
		TourStep.BookMenu =>
		[
			new(MicIcon, AppResources.TourWide_RecordTitle, AppResources.TourWide_RecordLine),
			new(MoveIcon, AppResources.TourWide_MoveTitle, AppResources.TourWide_MoveLine),
			new(RemoveIcon, AppResources.TourWide_RemoveTitle, AppResources.TourWide_RemoveLine),
		],
		TourStep.Playlists =>
		[
			new(MoonIcon, AppResources.TourWide_BedtimeTitle, AppResources.TourWide_BedtimeLine),
			new(CarIcon, AppResources.TourWide_CarTitle, AppResources.TourWide_CarLine),
			new(ListIcon, AppResources.TourWide_InTurnTitle, AppResources.TourWide_InTurnLine),
		],
		TourStep.Settings =>
		[
			new(MicIcon, AppResources.TourWide_VoicesTitle, AppResources.TourWide_VoicesLine),
			new(GlobeIcon, AppResources.TourWide_LanguagesTitle, AppResources.TourWide_LanguagesLine),
			new(StarIcon, AppResources.TourWide_PlanTitle, AppResources.TourWide_PlanLine),
		],
		_ => [],
	};

	private Grid NewRow(TourCardRow row)
	{
		Label heading = NewText(row.Heading, HeadingSize, DinoTokens.Ink);
		heading.FontAttributes = FontAttributes.Bold;
		Label line = NewText(row.Line, LineSize, DinoTokens.Body);
		line.LineHeight = LineHeightOfLines;
		_lines.Add(line);
		var grid = new Grid { ColumnSpacing = IconGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
		grid.Add(NewSquare(row.Icon), 0);
		grid.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { heading, line } }, 1);
		return grid;
	}

	private static Label NewText(string text, double size, string colour) => new() { Text = text, FontSize = size, TextColor = DinoTokens.Get(colour), FlowDirection = UiFlow.ForText(text) };

	private static Border NewSquare(string icon) => new()
	{
		WidthRequest = SquareSize,
		HeightRequest = SquareSize,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = SquareCorner },
		BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint),
		VerticalOptions = LayoutOptions.Start,
		Content = NewIcon(icon),
	};

	// Drawn on its own grid and scaled as a whole (as the setup rows' icons are), so it keeps its place and margins.
	private static AbsoluteLayout NewIcon(string data)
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

/// <summary>One row of the card: its icon's path, a short title and one line.</summary>
internal sealed record TourCardRow(string Icon, string Heading, string Line);
