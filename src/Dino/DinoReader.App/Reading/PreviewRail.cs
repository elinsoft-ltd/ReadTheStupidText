using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 648 F1 (boards WinPreview, WinPreviewEnd, W3): the grown-ups' corner's rail beside the free preview on Windows, Store selected. The same white 210 wide rail as the gallery's (the Dino icon and "Dino" over the four tabs and the lock row), built from
/// the same <see cref="CornerTabs"/> and the same <see cref="CornerLayout"/> sizes; it only reports a press. The reading page closes the preview first (its voice stops, the preview state is cleared), then acts on the press. An ordinary book being read never has it.
/// </summary>
internal sealed class PreviewRail : Grid
{
	private const string BrandName = "Dino"; // the product's own name, never translated (as in the gallery's rail)
	private const double NameSpacing = 10;
	private static readonly Color EdgeLine = Color.FromArgb("#ece4d4");

	private readonly CornerTabs _tabs = new();

	public PreviewRail()
	{
		AutomationId = "PreviewRail";
		FlowDirection = FlowDirection.LeftToRight; // never mirrored (Slice 96)
		BackgroundColor = Colors.White;
		WidthRequest = CornerLayout.WindowsCornerRail;
		ChromeShape chrome = CornerLayout.CornerChromeOf(CornerLayout.WindowsCornerRail * 4, 800, windows: true, foldable: false);
		CornerSizes tabs = CornerLayout.SizesOf(chrome);
		ShelfSizes name = ShelfTitleRules.SizesOf(chrome);
		_tabs.Apply(rail: true, tabs);
		_tabs.Selected = CornerTab.Store;
		_tabs.Locked = false; // a preview opens only for a grown-up
		_tabs.ShowsLockTip = false; // the rail here has no countdown of its own
		_tabs.RebuildIfNeeded(); // built before it has a native side, which is safe: nothing is attached yet
		_tabs.TabRequested += tab => TabChosen?.Invoke(tab);
		_tabs.LockRequested += () => LockChosen?.Invoke();
		var column = new Grid
		{
			Padding = new Thickness(name.RailPadding.Left, name.RailPadding.Top, name.RailPadding.Right, name.RailPadding.Bottom),
			RowSpacing = name.RailGap,
			RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
		};
		column.Add(NewNameRow(name), 0, 0);
		column.Add(_tabs, 0, 1);
		Children.Add(column);
		Children.Add(new BoxView { Color = EdgeLine, WidthRequest = 1, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Fill, InputTransparent = true });
	}

	/// <summary>A tab of the rail was pressed (the preview is Store, so any press leaves it).</summary>
	public event Action<CornerTab>? TabChosen;

	/// <summary>The lock row was pressed.</summary>
	public event Action? LockChosen;

	private static Grid NewNameRow(ShelfSizes name)
	{
		var icon = new Border
		{
			WidthRequest = name.Icon,
			HeightRequest = name.Icon,
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = name.IconRadius },
			VerticalOptions = LayoutOptions.Center,
			Content = new Image { Source = "dino_icon.png", Aspect = Aspect.AspectFill },
		};
		var title = new Label { Text = BrandName, FontSize = name.Title, TextColor = DinoTokens.Get(DinoTokens.Ink), VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
		DinoFonts.ApplyBold(title);
		var row = new Grid { ColumnSpacing = NameSpacing, Padding = new Thickness(6, 0, 6, 14), ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
		row.Add(icon, 0, 0);
		row.Add(title, 1, 0);
		return row;
	}
}
