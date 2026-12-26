using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// What the end sheet of a free preview shows: the book's title and cover, the price of the book page's main button (null while it has none) and the Dino Plus button's words.
/// For a Dino Plus <paramref name="Member"/> (Slice 693 B4) the first button reads "Get for free" (the book page's own words; it still raises <see cref="PreviewEndChoice.Buy"/>, which runs the page's main button) and there is no Dino Plus button or price.
/// </summary>
public sealed record PreviewEndInfo(string Title, string? CoverFile, string? BuyPrice, string PlusLabel, bool Member = false);

/// <summary>
/// Slice 648 E4 (mock board 4, phone): the sheet that opens when the last page of a free preview has been read out. A bottom sheet on a scrim, centred and at most <see cref="SheetMaxWidth"/> wide in a wide window (Windows, iPad and Duo layouts are part F).
/// It only draws and raises <see cref="Chosen"/> and <see cref="Dismissed"/>; what each choice does is the page's and the book page's.
/// </summary>
internal sealed class PreviewEndSheet : Grid
{
	private const double SheetMaxWidth = 520;
	private const double SheetRadius = 28;
	private const double CoverWidth = 64;
	private const double CoverHeight = 85; // 3:4
	private const double CoverRadius = 10;
	private const double ButtonHeight = 56;
	private const double ButtonRadius = 28;
	private const double ShadowDrop = 4;
	private const double LinkHeight = 44;
	private const string StarGlyph = "M12 2.5l2.9 6.2 6.8.8-5 4.7 1.3 6.7L12 17.5 6 20.9l1.3-6.7-5-4.7 6.8-.8z";
	private static readonly Color Scrim = Color.FromArgb("#80140E28");
	private static readonly Color SheetFill = Color.FromArgb("#FFF6E6");
	private static readonly Color Grabber = Color.FromArgb("#d9d2c4");
	private static readonly Color Ink = Color.FromArgb("#2b2540");
	private static readonly Color Quiet = Color.FromArgb("#5a5470");
	private static readonly Color Coral = Color.FromArgb("#FF7A59");
	private static readonly Color CoralEdge = Color.FromArgb("#E2583A");
	private static readonly Color Plus = Color.FromArgb("#5B57E8");
	private static readonly Color PlusEdge = Color.FromArgb("#3f3bc4");
	private static readonly Color Gold = Color.FromArgb("#FFE27A");
	private static readonly Color CoverFill = Color.FromArgb("#F0E8D8");

	private readonly Border _card;
	private VerticalStackLayout _content = null!; // set by NewCard, which the constructor runs first
	private readonly List<Border> _faces = []; // the drawn faces of the big buttons: in two panes their sides are narrower so the Dino Plus line keeps the star beside its words on one line (D7, board DuoPreviewEnd)
	private Border _grabber = null!;
	private Grid _mainButton = null!; // set by NewCard
	private Grid? _plusButton; // a member's sheet has none
	private bool _popup;
	private RoundRectangle _cardShape = null!;

	public PreviewEndSheet(PreviewEndInfo info)
	{
		AutomationId = "PreviewEnd";
		IsVisible = false;
		ZIndex = 10;
		var scrim = new BoxView { Color = Scrim, AutomationId = "PreviewEndClose" };
		_scrim = scrim;
		SemanticProperties.SetDescription(scrim, AppResources.Preview_Close);
		var dismiss = new TapGestureRecognizer();
		dismiss.Tapped += (_, _) => Dismissed?.Invoke(); // no-tap-count: closing the sheet is navigation; the choices are counted as preview_end_choice
		scrim.GestureRecognizers.Add(dismiss);
		_card = NewCard(info);
		Children.Add(scrim);
		Children.Add(_card);
		SizeChanged += (_, _) => Shape();
		DinoFonts.ApplyBoldTree(this);
	}

	private BoxView _scrim = null!; // set by the constructor
	private ScrollView _scroll = null!; // set by NewCard
	private bool _twoPane;

	/// <summary>
	/// Slice 648 F3 (D7, board DuoPreviewEnd): on two panes the picture stays in the left pane, darkened (the scrim covers the left pane only, 45 % black), and the choices replace the right pane's content: no pop-up and no sheet, padding 22 and 24, centred in height.
	/// The sheet then spans the page's two columns (the left <paramref name="leftWidth"/> wide); Back and a tap on the dark picture close it as the phone's scrim does.
	/// </summary>
	public void SetTwoPane(bool two, double leftWidth)
	{
		_twoPane = two;
		ColumnDefinitions = two ? [new ColumnDefinition(new GridLength(Math.Max(1, leftWidth))), new ColumnDefinition(GridLength.Star)] : [];
		Grid.SetColumn(_scrim, 0);
		Grid.SetColumnSpan(_scrim, two ? 1 : 2);
		Grid.SetColumn(_card, two ? 1 : 0);
		Grid.SetColumnSpan(_card, two ? 1 : 2);
		_scrim.Color = two ? Color.FromRgba(0, 0, 0, StoreLayout.DuoEndPictureDim) : Scrim;
		Shape();
	}

	// A bottom sheet (at most 520 wide, centred) on a phone; a centred 460 pop-up with all four corners round on a tablet (Slice 648 F2, board PadPreviewEnd). A turn of the device re-shapes it where it stands.
	private void Shape()
	{
		if (_twoPane)
		{
			ShapeTwoPane();
			return;
		}

		_scroll.VerticalOptions = LayoutOptions.Start;
		ShapeButtonFaces(StoreLayout.SheetButtonPadX);
		_card.HorizontalOptions = LayoutOptions.Center; // two panes made it Fill
		bool popup = false;
		double popupWidth = SheetMaxWidth;
		if (Width > 0 && Height > 0)
		{
			StoreSizes sizes = StoreLayout.SizesOf(Width, Height, DesktopTips.IsWindows, FoldState.Screen);
			popup = sizes.PopupSheets;
			popupWidth = popup ? sizes.EndPopupWidth : SheetMaxWidth;
		}

		_popup = popup;
		_card.WidthRequest = Width > 0 ? StoreLayout.SheetWidth(Width, popupWidth) : -1;
		_card.VerticalOptions = popup ? LayoutOptions.Center : LayoutOptions.End;
		_cardShape.CornerRadius = popup ? new CornerRadius(SheetRadius) : new CornerRadius(SheetRadius, SheetRadius, 0, 0);
		_grabber.IsVisible = !popup;
		_content.Padding = popup ? new Thickness(22, 18, 22, 26) : new Thickness(22, 10, 22, 24);
		_card.MaximumHeightRequest = Height > 0 ? Height : double.PositiveInfinity; // the card never outgrows the page, so its ScrollView has a height to scroll in
	}

	private void ShapeTwoPane()
	{
		_popup = false;
		_card.WidthRequest = -1;
		_card.HorizontalOptions = LayoutOptions.Fill;
		_card.VerticalOptions = LayoutOptions.Fill;
		_cardShape.CornerRadius = new CornerRadius(0);
		_grabber.IsVisible = false;
		_scroll.VerticalOptions = LayoutOptions.Center; // centred in the pane's height; a short window still scrolls
		_content.Padding = new Thickness(StoreLayout.DuoEndPadX, StoreLayout.DuoEndPadY);
		_card.MaximumHeightRequest = double.PositiveInfinity;
		ShapeButtonFaces(StoreLayout.DuoEndButtonPadX);
	}

	private void ShapeButtonFaces(double sides)
	{
		Thickness padding = new(sides, 8);
		foreach (Border face in _faces.Where(f => f.Padding != padding))
		{
			face.Padding = padding;
		}
	}

	/// <summary>The grown-up chose one of the three ways on; the page closes the preview and acts.</summary>
	public event Action<PreviewEndChoice>? Chosen;

	/// <summary>The scrim was tapped (the page also calls <see cref="Close"/> for Android back): the sheet closes and the preview stays on its last page.</summary>
	public event Action? Dismissed;

	public bool IsOpen => IsVisible;

	/// <summary>Slice 754 part D: which buttons the plan allows now (<see cref="BookPagePlan.EndSheetMainButton"/>); the way back to the store always stays.</summary>
	public void Offer(BookPagePlan plan)
	{
		_mainButton.IsVisible = plan.EndSheetMainButton;
		if (_plusButton is not null)
		{
			_plusButton.IsVisible = plan.EndSheetPlusButton;
		}

		PreviewStore.Mark($"end sheet buttons main={plan.EndSheetMainButton} plus={_plusButton is { IsVisible: true }}"); // Debug-visible branch marker
	}

	public void Open()
	{
		Shape(); // the size may have changed while the sheet was hidden
		IsVisible = true;
		PreviewStore.Mark($"end sheet shape={(_twoPane ? "twopane" : _popup ? "popup" : "sheet")} width={_card.WidthRequest:0}"); // Debug: a tablet's flow proves the centred pop-up from this
	}

	public void Close() => IsVisible = false;

	private Border NewCard(PreviewEndInfo info)
	{
		var content = new VerticalStackLayout { Spacing = 12, Padding = new Thickness(22, 10, 22, 24) };
		_content = content;
		_grabber = new Border { WidthRequest = 40, HeightRequest = 5, BackgroundColor = Grabber, StrokeThickness = 0, HorizontalOptions = LayoutOptions.Center, StrokeShape = new RoundRectangle { CornerRadius = 3 } };
		content.Add(_grabber);
		content.Add(NewHeader(info));
		_mainButton = NewBigButton(PreviewEndChoice.Buy, "PreviewEndBuy", info.Member ? AppResources.BookPage_GetForFree : BuyText(info.BuyPrice), Coral, CoralEdge, star: false);
		content.Add(_mainButton);
		if (!info.Member)
		{
			_plusButton = NewBigButton(PreviewEndChoice.DinoPlus, "PreviewEndPlus", info.PlusLabel, Plus, PlusEdge, star: true);
			content.Add(_plusButton);
		}

		content.Add(NewBackLink());
		_cardShape = new RoundRectangle { CornerRadius = new CornerRadius(SheetRadius, SheetRadius, 0, 0) };
		return new Border
		{
			BackgroundColor = SheetFill,
			StrokeThickness = 0,
			StrokeShape = _cardShape,
			VerticalOptions = LayoutOptions.End,
			HorizontalOptions = LayoutOptions.Center,
			Content = _scroll = new ScrollView { Content = content, Orientation = ScrollOrientation.Vertical, VerticalOptions = LayoutOptions.Start }, // Start, not Fill: a Fill ScrollView takes the whole height it is offered (the card filled the page, no scrim to tap); Start sizes it to its content, capped by the card's MaximumHeightRequest, so a landscape phone or large text still scrolls and Buy stays reachable
		};
	}

	private static string BuyText(string? price) =>
		string.IsNullOrWhiteSpace(price) ? AppResources.Preview_BuyNoPrice : AppResources.Format(AppResources.Preview_Buy, price);

	private static Grid NewHeader(PreviewEndInfo info)
	{
		var image = new Image { Aspect = Aspect.AspectFill };
		if (info.CoverFile is { } file)
		{
			image.Source = ImageSource.FromFile(file);
		}

		var cover = new Border { WidthRequest = CoverWidth, HeightRequest = CoverHeight, BackgroundColor = CoverFill, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = CoverRadius }, Content = image, VerticalOptions = LayoutOptions.Start };
		var words = new VerticalStackLayout
		{
			Spacing = 4,
			VerticalOptions = LayoutOptions.Center,
			Children =
			{
				new Label { Text = AppResources.Preview_EndTitle, FontSize = 21, FontAttributes = FontAttributes.Bold, TextColor = Ink },
				new Label { Text = AppResources.Format(AppResources.Preview_EndBody, info.Title), FontSize = 14, TextColor = Quiet },
			},
		};
		SemanticProperties.SetHeadingLevel((Label)words.Children[0], SemanticHeadingLevel.Level1);
		var header = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 14 };
		header.Add(cover);
		header.Add(words, 1);
		return header;
	}

	// A big round button: the drawn face (input transparent) with a transparent real Button over it, the way the book page's buttons are made.
	private Grid NewBigButton(PreviewEndChoice choice, string automationId, string text, Color fill, Color edge, bool star)
	{
		var label = new Label { Text = text, FontSize = star ? 16 : 18, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
		View inner = star ? NewStarRow(label) : label;
		var face = new Border
		{
			MinimumHeightRequest = ButtonHeight,
			Padding = new Thickness(StoreLayout.SheetButtonPadX, 8),
			BackgroundColor = fill,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = ButtonRadius },
			Shadow = new Shadow { Brush = new SolidColorBrush(edge), Offset = new Point(0, ShadowDrop), Radius = 0, Opacity = 1 },
			Content = inner,
			InputTransparent = true,
		};
		AutomationProperties.SetIsInAccessibleTree(face, false);
		_faces.Add(face);
		var press = new Button { AutomationId = automationId, BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, CornerRadius = (int)ButtonRadius };
		SemanticProperties.SetDescription(press, text);
		press.Clicked += (_, _) => Chosen?.Invoke(choice); // no-tap-count: counted as preview_end_choice by the page
		return new Grid { Children = { face, press } };
	}

	private static Grid NewStarRow(Label label)
	{
		var star = new Microsoft.Maui.Controls.Shapes.Path
		{
			Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(StarGlyph)!,
			Fill = new SolidColorBrush(Gold),
			Aspect = Stretch.Uniform,
			WidthRequest = 18,
			HeightRequest = 18,
			VerticalOptions = LayoutOptions.Center,
		};
		var row = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 8, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }; // Auto,* so a long line wraps beside the star, never cut
		row.Add(star);
		row.Add(label, 1);
		return row;
	}

	private Button NewBackLink()
	{
		var link = new Button { Text = AppResources.Preview_Back, AutomationId = "PreviewEndBack", FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Plus, BackgroundColor = Colors.Transparent, HeightRequest = LinkHeight, BorderWidth = 0 };
		link.Clicked += (_, _) => Chosen?.Invoke(PreviewEndChoice.Back); // no-tap-count: counted as preview_end_choice by the page
		return link;
	}
}
