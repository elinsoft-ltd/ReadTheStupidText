using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 596 (mock SD3): under the cover of a book that is being fetched again (a new version, a better copy): a 3 px bar and "Updating… 60%" right under it, both above the title. The cover and the book are untouched. Hidden, with no child
/// views, on every other tile. It fills from the left in every language.
/// </summary>
internal sealed class UpdatingBar : VerticalStackLayout
{
	private const double BarHeight = 3;
	private const double BarCorner = 2;
	private const double TextSize = 12.5;
	private static readonly Color Track = Color.FromArgb("#ECE7FF");
	private static readonly Color Fill = Color.FromArgb("#5B57E8");
	private static readonly LiveTileViews<UpdatingBar> Live = new(bar => bar.Refresh());

	private Grid? _bar;
	private Label? _text;

	public UpdatingBar()
	{
		AutomationId = "TileUpdating";
		Spacing = 4;
		Margin = new Thickness(0, -2, 0, 0);
		IsVisible = false;
		Live.Watch(this);
		BindingContextChanged += (_, _) => Refresh();
	}

	/// <summary>The bar of the book <paramref name="bookId"/> appeared, moved a step or goes.</summary>
	public static void RefreshBook(string bookId)
	{
		foreach (UpdatingBar bar in Live.Of(bookId))
		{
			bar.Refresh();
		}
	}

	/// <summary>The shelf is watched again: a bar whose fetch ended or moved while nobody listened is put right.</summary>
	public static void RefreshAll() => Live.RedrawAll();

	private void Refresh()
	{
		var tile = BindingContext as StoryTile;
		int? percent = tile is { IsArriving: false } ? BookUpdating.PercentOf(tile.Story.SourceId) : null;
		if (percent is { } step)
		{
			Build();
			_bar!.ColumnDefinitions = [new ColumnDefinition(new GridLength(step, GridUnitType.Star)), new ColumnDefinition(new GridLength(CoverProgress.Full - step, GridUnitType.Star))];
			_text!.Text = AppResources.Format(AppResources.Shelf_Updating, step);
			SemanticProperties.SetDescription(this, AppResources.Format(AppResources.Shelf_Updating_A11y, tile!.Title));
		}

		IsVisible = percent is not null;
	}

	private void Build()
	{
		if (_bar is not null)
		{
			return;
		}

		_bar = new Grid { HeightRequest = BarHeight, ColumnSpacing = 0 };
		Border track = Strip(Track);
		Grid.SetColumnSpan(track, 2);
		_bar.Children.Add(track);
		_bar.Children.Add(Strip(Fill)); // the first column: as wide as the percent
		_text = new Label { FontSize = TextSize, FontFamily = DinoFonts.UiMediumForText(AppResources.Shelf_Updating), TextColor = DinoTokens.Get(DinoTokens.Body), MaxLines = 1, LineBreakMode = LineBreakMode.TailTruncation };
		Children.Add(_bar);
		Children.Add(_text);
	}

	private static Border Strip(Color colour) => new()
	{
		HeightRequest = BarHeight,
		BackgroundColor = colour,
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = BarCorner },
	};
}
