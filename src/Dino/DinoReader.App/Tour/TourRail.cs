using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// The narrow white rail that carries the menu while the tour runs on an open foldable (Slice 701 part E, boards duo_T1 to duo_T5): the Dino icon and the one <see cref="CornerTabs"/> under it, in place of the bottom bar.
/// Its white runs to the screen's edge; its contents keep clear of the system's insets.
/// </summary>
internal sealed class TourRail : Grid
{
	private const string Icon = "dino_icon.png";
	private const string EdgeColour = "#ece4d4";
	private const double IconCorner = 12;

	private readonly Grid _content;

	public TourRail(CornerSizes sizes)
	{
		BackgroundColor = Colors.White;
		FlowDirection = UiFlow.Screen; // never mirrored (Slice 96)
		SafeAreaEdges = SafeAreaEdges.None;
		_content = new Grid
		{
			SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container),
			Padding = new Thickness(sizes.RailPadding.Left, sizes.RailPadding.Top, sizes.RailPadding.Right, sizes.RailPadding.Bottom),
			RowSpacing = sizes.NamePadding.Bottom,
			RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
		};
		_content.Add(NewIcon(sizes.NameIcon), 0, 0);
		Children.Add(_content);
		Children.Add(new BoxView { Color = Color.FromArgb(EdgeColour), WidthRequest = 1, HorizontalOptions = LayoutOptions.End, InputTransparent = true });
	}

	private static Border NewIcon(double size)
	{
		var frame = new Border
		{
			StrokeThickness = 0,
			WidthRequest = size,
			HeightRequest = size,
			HorizontalOptions = LayoutOptions.Center,
			StrokeShape = new RoundRectangle { CornerRadius = IconCorner },
			Content = new Image { Source = Icon, Aspect = Aspect.AspectFill },
		};
		SemanticProperties.SetDescription(frame, AppResources.App_Name);
		return frame;
	}

	/// <summary>Takes the menu from wherever it is (the bar's row or the shelf's own rail); the page gives it back to those when the rail goes.</summary>
	public void Carry(CornerTabs tabs)
	{
		if (tabs.Parent != _content)
		{
			ShelfHeader.DetachTabs(tabs);
			_content.Add(tabs, 0, 1);
		}
	}
}
