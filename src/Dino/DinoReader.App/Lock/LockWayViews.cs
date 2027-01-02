using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>How much room the lock's way screens have and where the crease of an open foldable falls; a change rebuilds the screen.</summary>
/// <param name="Shape">The sheet, the card or the short card (<see cref="OnboardingLayout.Gate"/>).</param>
/// <param name="Width">The width inside the padding.</param>
/// <param name="KeyColumns">Columns of the passcode's keys: 3, or 4 on an open book.</param>
/// <param name="KeyGap">The gap between the keys; on an open book the crease lies in it.</param>
/// <param name="KeyShift">How far the keys and the buttons move so that the gap lies on the crease.</param>
/// <param name="DiscShift">How far the round button moves off the crease.</param>
internal readonly record struct LockLook(GateShape Shape, double Width, int KeyColumns, double KeyGap, double KeyShift, double DiscShift)
{
	/// <summary>An open foldable: the buttons keep to one page each.</summary>
	public bool OnBook => KeyColumns != GateLayout.PadColumns;
}

/// <summary>Slice 826 D3: the parts of the boards LockFace, LockFaceNo and PassEnter. Every button is a real <see cref="Button"/> named by its words, with the icon and the words drawn over it, so a screen reader, a switch and the Tab key reach it.</summary>
internal static class LockWayViews
{
	public const string TitleId = "GateWayTitle";
	public const string DiscId = "GateWayAsk"; // the round button: face or fingerprint, or the phone's own code
	public const string AgainId = "GateFaceAgain";
	public const string ForgotId = "GateForgot";
	private const string WayIdPrefix = "GateWay_"; // GateWay_face, GateWay_passcode, GateWay_sum, GateWay_phone_code
	private const double TitleSize = 25;
	private const double ShortTitleSize = 24;
	private const double DiscSize = 132;
	private const double DiscRing = 10;
	private const double ShortDiscShare = 110.0 / (DiscSize + (2 * DiscRing)); // the short card's hold ring is 110 across
	private const double DiscIcon = 62;
	private const double PairGap = 10;
	private const double WayHeight = 52;
	private const double WayIcon = 20;
	private const double WayIconGap = 8;
	private const double WaySidePadding = 10;
	private const double WayText = 16;
	private const double AgainHeight = 56;
	private const double AgainIconGap = 10;
	private const double AgainSidePadding = 20;
	private const double AgainText = 18;
	private const double ForgotHeight = 48;
	private const string WayFill = "#ECE7FF";
	private const string RingColour = "#e6e0d4";

	/// <summary>The room the round button takes, its ring included.</summary>
	public static double DiscRoom(GateShape shape) => (DiscSize + (2 * DiscRing)) * (shape.Short ? ShortDiscShare : 1);

	public static Label Title(string text, GateShape shape)
	{
		var title = new Label
		{
			AutomationId = TitleId,
			Text = text,
			FontSize = shape.Short ? ShortTitleSize : TitleSize,
			FontAttributes = FontAttributes.Bold,
			TextColor = DinoTokens.Get(DinoTokens.Ink),
			HorizontalTextAlignment = shape.Short ? TextAlignment.Start : TextAlignment.Center,
			FlowDirection = UiFlow.ForText(text),
		};
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		return title;
	}

	public static Label Sub(string text, GateShape shape) => new()
	{
		Text = text,
		FontSize = WayText,
		TextColor = DinoTokens.Get(DinoTokens.Body),
		HorizontalTextAlignment = shape.Short ? TextAlignment.Start : TextAlignment.Center,
		FlowDirection = UiFlow.ForText(text),
	};

	/// <summary>The round dark button with its pale ring; <paramref name="said"/> is what a screen reader says.</summary>
	public static View Disc(IconKind icon, string said, LockLook look, Action pressed)
	{
		double share = look.Shape.Short ? ShortDiscShare : 1;
		double size = DiscSize * share;
		double ring = DiscRoom(look.Shape);
		var button = new Button { AutomationId = DiscId, WidthRequest = size, HeightRequest = size, CornerRadius = (int)(size / 2), Padding = 0, BorderWidth = 0, BackgroundColor = DinoTokens.Get(DinoTokens.Ink), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		SemanticProperties.SetDescription(button, said);
		UiUsage.Press(button, UiControls.Retry, pressed);
		return new Grid
		{
			WidthRequest = ring,
			HeightRequest = ring,
			HorizontalOptions = LayoutOptions.Center,
			TranslationX = look.DiscShift,
			Children =
			{
				new Border { StrokeThickness = 0, BackgroundColor = Color.FromArgb(RingColour), StrokeShape = new RoundRectangle { CornerRadius = ring / 2 }, InputTransparent = true },
				button,
				Silent(new IconView { Kind = icon, Color = DinoTokens.Get(DinoTokens.Amber), Size = DiscIcon * share, StrokeWidth = 1.8, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }),
			},
		};
	}

	/// <summary>"Try Face ID again": the one filled button of LockFaceNo.</summary>
	public static View Again(string text, IconKind icon, LockLook look, Action pressed)
	{
		var button = new Button { AutomationId = AgainId, MinimumHeightRequest = AgainHeight, CornerRadius = (int)(AgainHeight / 2), BorderWidth = 0, BackgroundColor = DinoTokens.Get(DinoTokens.Brand) };
		button.Shadow = new Shadow { Brush = new SolidColorBrush(DinoTokens.Get(DinoTokens.BrandEdge)), Offset = new Point(0, 4), Radius = 0, Opacity = 1 };
		UiUsage.Press(button, UiControls.Retry, pressed);
		double width = look.OnBook ? (look.Width - look.KeyGap) / 2 : look.Width;
		View face = Face(button, text, new WordLook(icon, Colors.White, 2.4, AgainText, AgainIconGap, AgainSidePadding), width);
		return Pair([face], look);
	}

	/// <summary>The other ways that are on, two in a row; one alone takes the whole row.</summary>
	public static View Others(IReadOnlyList<LockDoor> doors, BiometricName name, LockLook look, Action<LockDoor> pressed)
	{
		bool half = doors.Count > 1 || look.OnBook;
		double gap = look.OnBook ? look.KeyGap : PairGap;
		double width = half ? (look.Width - gap) / 2 : look.Width;
		// Slice 830 part B batch 3 (H2): a word never breaks inside itself. When the longest word does not fit half the width, the buttons stand one above the other, each the full width (not on an open book: its crease keeps two pages).
		bool stacked = half && !look.OnBook && GateLayout.WordBreaks(doors.Select(door => NameOf(door, name)), WayText, WordRoom(width), GatePage.TextScale());
		if (stacked)
		{
			width = look.Width;
		}

		return Pair([.. doors.Select(door => Way(door, name, width, pressed))], look, stacked);
	}

	// The room a button's words have: its width less the side padding, the icon and the gap between them.
	private static double WordRoom(double width) => width - (2 * WaySidePadding) - WayIcon - WayIconGap;

	public static Button Forgot(Action pressed)
	{
		var forgot = new Button
		{
			AutomationId = ForgotId,
			Text = AppResources.Gate_Forgot,
			MinimumHeightRequest = ForgotHeight,
			Padding = new Thickness(16, 6),
			BorderWidth = 0,
			BackgroundColor = Colors.Transparent,
			TextColor = DinoTokens.Get(DinoTokens.Body),
			FontSize = WayText,
			FontAttributes = FontAttributes.Bold,
			LineBreakMode = LineBreakMode.WordWrap,
			HorizontalOptions = LayoutOptions.Center,
			FlowDirection = UiFlow.ForText(AppResources.Gate_Forgot),
		};
		forgot.Clicked += (_, _) => pressed(); // no-tap-count: counted as passcode_forgot with how it ended
		return forgot;
	}

	public static IconKind IconOf(LockDoor door, BiometricName name) => door switch
	{
		LockDoor.Face => name is BiometricName.FaceId or BiometricName.OpticId ? IconKind.FaceId : IconKind.Fingerprint,
		LockDoor.Passcode => IconKind.Passcode,
		LockDoor.PhoneCode => IconKind.Phone,
		_ => IconKind.Sum,
	};

	private static string NameOf(LockDoor door, BiometricName name) => door switch
	{
		LockDoor.Face => AppResources.GateFaceName(name),
		LockDoor.Passcode => AppResources.Gate_Passcode,
		LockDoor.PhoneCode => AppResources.Gate_PhoneCode,
		_ => AppResources.Gate_Sum,
	};

	private static View Way(LockDoor door, BiometricName name, double width, Action<LockDoor> pressed)
	{
		var button = new Button { AutomationId = WayIdPrefix + LockDoors.NameOf(door), MinimumHeightRequest = WayHeight, CornerRadius = (int)(WayHeight / 2), BorderWidth = 0, BackgroundColor = Color.FromArgb(WayFill) };
		UiUsage.Press(button, UiControls.Pick, () => pressed(door));
		return Face(button, NameOf(door, name), new WordLook(IconOf(door, name), DinoTokens.Get(DinoTokens.BrandEdge), 2.2, WayText, WayIconGap, WaySidePadding), width);
	}

	// Two equal columns. On an open book the gap is the crease's, and a lone button keeps to the right page.
	private static Grid Pair(IReadOnlyList<View> cells, LockLook look, bool stacked = false)
	{
		var grid = new Grid { FlowDirection = UiFlow.Screen, ColumnSpacing = look.OnBook ? look.KeyGap : PairGap, RowSpacing = PairGap, TranslationX = look.OnBook ? look.KeyShift : 0, ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)] };
		if (stacked)
		{
			grid.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
			for (int i = 0; i < cells.Count; i++)
			{
				grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
				grid.Add(cells[i], 0, i);
			}

			return grid;
		}

		for (int i = 0; i < cells.Count; i++)
		{
			bool alone = i == cells.Count - 1 && i % 2 == 0;
			if (i % 2 == 0)
			{
				grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
			}

			grid.Add(cells[i], alone && look.OnBook ? 1 : i % 2, i / 2);
			Grid.SetColumnSpan(cells[i], alone && !look.OnBook ? 2 : 1);
		}

		return grid;
	}

	private readonly record struct WordLook(IconKind Icon, Color Colour, double Stroke, double TextSize, double Gap, double Side);

	// The icon and the words, together in the button's middle. The words are as wide as they are drawn, up to the button's room, and then wrap beside the icon instead of getting tiny.
	// The platform measures them: a guess from the letters' count was too wide and pushed the icon to the button's left edge.
	private static View Face(Button button, string text, WordLook look, double width)
	{
		SemanticProperties.SetDescription(button, text);
		double room = width - (2 * look.Side) - WayIcon - look.Gap;
		var icon = new IconView { Kind = look.Icon, Color = look.Colour, Size = WayIcon, StrokeWidth = look.Stroke, VerticalOptions = LayoutOptions.Center };
		var words = new Label { Text = text, MaximumWidthRequest = room, FontSize = look.TextSize, FontAttributes = FontAttributes.Bold, TextColor = look.Colour, VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.WordWrap, FlowDirection = UiFlow.ForText(text) };
		var row = new Grid { ColumnSpacing = look.Gap, Padding = new Thickness(look.Side, 6), VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto)] };
		row.Add(Silent(icon), 0, 0);
		row.Add(Silent(words), 1, 0);
		row.InputTransparent = true;
		return new Grid { Children = { button, row } };
	}

	// Drawn over a button that already says the words.
	private static View Silent(View view)
	{
		AutomationProperties.SetIsInAccessibleTree(view, false);
		view.InputTransparent = true;
		return view;
	}
}
