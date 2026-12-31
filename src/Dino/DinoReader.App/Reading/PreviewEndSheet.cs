using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Images;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>What the end sheet of a free preview shows: the book's title and cover. Nothing else: no price, plan name or outside link ever reaches it (Slice 775 C3).</summary>
public sealed record PreviewEndInfo(string Title, string? CoverFile);

/// <summary>
/// Slice 648 E4, redrawn in Slice 775 C3 (board PreviewEnd): what opens when the last page of a free preview has been read out. It has four shapes, chosen by <see cref="StoreLayout.EndShapeOf"/>: the board's full page on a phone held upright,
/// a bottom sheet on a scrim (at most <see cref="SheetMaxWidth"/> wide) on a phone held sideways, a centred pop-up on a tablet and Windows, and the two panes of a fold-out phone. A turn of the device re-shapes it where it stands.
/// "To be continued…", "That was a peek at …", the main "Back to my books" and the quiet "For grown-ups". It only draws and raises <see cref="Chosen"/> and <see cref="Dismissed"/>; what each choice does is the page's.
/// </summary>
internal sealed class PreviewEndSheet : Grid
{
	private const double SheetMaxWidth = 520;
	private const double SheetRadius = 28;
	private const double CoverWidth = 150;
	private const double CoverHeight = 200; // 3:4
	private const double CoverRadius = 16;
	private const double ButtonHeight = 56;
	private const double ButtonRadius = 28;
	private const double ShadowDrop = 4;
	private const double LinkHeight = 48;
	private const double BookIconSize = 20; // board PreviewEnd: the book icon of the big button, gap 10
	private const double BookIconGap = 10;
	private const double LockIconSize = 18; // and the lock of the quiet link, gap 8
	private const double LockIconGap = 8;
	private const double IconStroke = 2.4;
	private const double PagePictureRadius = 40; // only the two bottom corners
	private const double PageTextTop = 30;
	private const double PageSide = 24;
	private const double ButtonGap = 12;
	private const double SheetTitleSize = 28;
	private const double SheetBodySize = 16;
	private const double PageTitleSize = 32;
	private const double PageBodySize = 18;
	private const int TopPixelsMaxSide = 160; // enough of the picture to tell light from dark behind the status bar
	private static readonly Color Scrim = Color.FromArgb("#80140E28");
	private static readonly Color SheetFill = Color.FromArgb("#FFF6E6");
	private static readonly Color Grabber = Color.FromArgb("#d9d2c4");
	private static readonly Color Ink = Color.FromArgb("#2b2540");
	private static readonly Color Quiet = Color.FromArgb("#5a5470");
	private static readonly Color Plus = Color.FromArgb("#5B57E8");
	private static readonly Color PlusEdge = Color.FromArgb("#3f3bc4");
	private static readonly Color CoverFill = Color.FromArgb("#F0E8D8");

	private readonly Border _card;
	private VerticalStackLayout _content = null!; // set by NewCard, which the constructor runs first
	private readonly List<Border> _faces = []; // the drawn face of the big button: in two panes its sides are narrower (D7, board DuoPreviewEnd)
	private Border _grabber = null!;
	private RoundRectangle _cardShape = null!;
	private PreviewEndShape _shape = PreviewEndShape.Sheet;
	private BoxView _scrim = null!; // set by the constructor
	private ScrollView _scroll = null!; // set by NewCard: the scrolling card of every shape but the page
	private bool _twoPane;
	private bool _pageLayout; // the views are now laid out as the board's page (see UsePage)
	private bool _markDue; // this opening's shape is not in the Debug log yet (see ShowOnceSized)
	private Image _image = null!; // the book's picture in the small cover; the page has its own (see NewPageCover)
	private Border _cover = null!;
	private Border _pagePicture = null!;
	private VerticalStackLayout _header = null!; // the cover and the words
	private VerticalStackLayout _text = null!; // the title and the body
	private VerticalStackLayout _buttons = null!; // the big button and the quiet link
	private Label _title = null!;
	private Label _body = null!;
	private Grid _pageGrid = null!; // the page: picture, the scrolling words, the pinned buttons
	private ScrollView _pageScroll = null!;
	private readonly IPixelImageLoader? _pixelLoader; // null on Windows, which never shows the page
	private readonly string? _coverFile;
	private Thickness _insets; // the window's, as the shape on screen used them
	private double _coverAspect; // width over height of the page's picture; 0 while unknown
	private PixelImage? _coverPixels; // a small copy of the picture, for the status bar's icons
	private bool _coverPixelsAsked;

	public PreviewEndSheet(PreviewEndInfo info, IPixelImageLoader? pixelLoader)
	{
		_pixelLoader = pixelLoader;
		_coverFile = info.CoverFile;
		AutomationId = "PreviewEnd";
		IsVisible = false;
		ZIndex = 10;
		var scrim = new BoxView { Color = Scrim, AutomationId = "PreviewEndClose" };
		_scrim = scrim;
		SemanticProperties.SetDescription(scrim, AppResources.Preview_Close);
		var dismiss = new TapGestureRecognizer();
		dismiss.Tapped += (_, _) => // no-tap-count: closing the sheet is navigation; the choices are counted as preview_end_choice
		{
			if (_shape != PreviewEndShape.Page)
			{
				Dismissed?.Invoke(); // on the page the scrim only keeps the reading page under it out of reach; Android back closes
			}
		};
		scrim.GestureRecognizers.Add(dismiss);
		_card = NewCard(info);
		Children.Add(scrim);
		Children.Add(_card);
		SizeChanged += (_, _) => Shape();
		DinoFonts.ApplyBoldTree(this);
	}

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

	/// <summary>The size of the whole reading page, bars included (Slice 794). The shape is chosen from it less the window's insets, so it is the same before and after the page goes edge to edge. Null: the sheet's own size is used (Windows).</summary>
	public Func<Size>? PageSize { get; init; }

	private void Shape()
	{
		_insets = WindowInsets.Of(this);
		ApplyShape();
		ShowOnceSized();
		TellPage();
		if (PageShown)
		{
			Dispatcher.Dispatch(ShapeWhenInsetsMoved);
		}
	}

	// After a turn the window's insets can follow the new size by a moment.
	private void ShapeWhenInsetsMoved()
	{
		if (PageShown && WindowInsets.Of(this) != _insets)
		{
			Shape();
		}
	}

	// The whole page while its size is known, else the sheet's own (which keeps clear of the bars until the page goes edge to edge).
	private Size FullSize() => PageSize?.Invoke() is { Width: > 0, Height: > 0 } page ? page : new Size(Width + _insets.HorizontalThickness, Height + _insets.VerticalThickness);

	// Before the view has a size the shape is only a guess (the sheet), so the card is not drawn yet. The Debug line is written once per opening, with the shape then shown: a flow proves the shape from it (page, sheet, popup, twopane).
	private void ShowOnceSized()
	{
		bool sized = Width > 0 && Height > 0;
		_card.Opacity = sized ? 1 : 0;
		if (sized && IsVisible && _markDue)
		{
			_markDue = false;
			PreviewStore.Mark($"end sheet shape={_shape.ToString().ToLowerInvariant()} width={_card.WidthRequest:0}");
		}
	}

	// The board's page on a phone held upright, a bottom sheet (at most 520 wide, centred) held sideways, a centred 460 pop-up with all four corners round on a tablet (Slice 648 F2, board PadPreviewEnd). A turn of the device re-shapes it where it stands.
	private void ApplyShape()
	{
		if (_twoPane)
		{
			_shape = PreviewEndShape.TwoPane;
			ShapeTwoPane();
			return;
		}

		bool popupSheets = false;
		double popupWidth = SheetMaxWidth;
		Size room = Width > 0 && Height > 0 ? FullSize() - new Size(_insets.HorizontalThickness, _insets.VerticalThickness) : Size.Zero;
		if (!room.IsZero)
		{
			StoreSizes sizes = StoreLayout.SizesOf(room.Width, room.Height, DesktopTips.IsWindows, FoldState.Screen);
			popupSheets = sizes.PopupSheets;
			popupWidth = popupSheets ? sizes.EndPopupWidth : SheetMaxWidth;
		}

		_shape = StoreLayout.EndShapeOf(twoPane: false, popupSheets, room.Width, room.Height);
		if (_shape == PreviewEndShape.Page)
		{
			ShapePage();
			return;
		}

		ShapeSheet(_shape == PreviewEndShape.Popup, popupWidth);
	}

	private void ShapeSheet(bool popup, double popupWidth)
	{
		UsePage(false);
		SetTextSizes(page: false);
		SetScrimTouchable(true);
		_scroll.VerticalOptions = LayoutOptions.Start;
		ShapeButtonFaces(StoreLayout.SheetButtonPadX);
		_card.HorizontalOptions = LayoutOptions.Center; // two panes and the page made it Fill
		_card.WidthRequest = Width > 0 ? StoreLayout.SheetWidth(Width, popupWidth) : -1;
		_card.VerticalOptions = popup ? LayoutOptions.Center : LayoutOptions.End;
		_cardShape.CornerRadius = popup ? new CornerRadius(SheetRadius) : new CornerRadius(SheetRadius, SheetRadius, 0, 0);
		_grabber.IsVisible = !popup;
		_content.Padding = popup ? new Thickness(22, 18, 22, 26) : new Thickness(22, 10, 22, 24);
		_card.MaximumHeightRequest = Height > 0 ? Height : double.PositiveInfinity; // the card never outgrows the page, so its ScrollView has a height to scroll in
	}

	// Board PreviewEnd (390 x 844): the picture on top over the full width (440 high, gives way on a small phone), the centred words, the two buttons at the bottom. It covers the whole reading page, header and player bar included.
	// The reading page goes edge to edge for it (PageChanged, Slice 794): the picture starts at the very top, behind the status bar; the words and buttons keep clear of the bars here, and the sheet's cream lies behind the home bar.
	private void ShapePage()
	{
		UsePage(true);
		SetTextSizes(page: true);
		SetScrimTouchable(false);
		ShapeButtonFaces(StoreLayout.SheetButtonPadX);
		_card.WidthRequest = -1;
		_card.HorizontalOptions = LayoutOptions.Fill;
		_card.VerticalOptions = LayoutOptions.Fill;
		_cardShape.CornerRadius = new CornerRadius(0);
		_card.MaximumHeightRequest = double.PositiveInfinity;
		_grabber.IsVisible = false;
		_pagePicture.HeightRequest = StoreLayout.EndPageImageHeight(FullSize().Height, _insets.Top, _insets.Bottom);
		_text.Padding = new Thickness(PageSide + _insets.Left, PageTextTop, PageSide + _insets.Right, 0);
		_buttons.Padding = new Thickness(PageSide + _insets.Left, ButtonGap, PageSide + _insets.Right, StoreLayout.EndPageButtonsBottom(_insets.Bottom));
		ReadCoverPixelsOnce();
	}

	// The status bar's icons follow the picture behind them: a small copy is read off the main thread the first time the page shows. Until it is there (or when it cannot be read) the picture counts as light.
	private void ReadCoverPixelsOnce()
	{
		if (_coverPixelsAsked || !IsVisible || _pixelLoader is not { } loader || _coverFile is not { } file)
		{
			return;
		}

		_coverPixelsAsked = true;
		_ = BackgroundWork.Run(FallbackArea.Ui, async () =>
		{
			_coverPixels = await Task.Run(() =>
			{
				using IOcrPage page = loader.Open(file, TopPixelsMaxSide);
				return page.Detection;
			});
			TellPage();
		});
	}

	private double TopLuminance()
	{
		if (_coverPixels is not { } pixels)
		{
			return StatusBarIcons.RelativeLuminance(CoverFill.Red, CoverFill.Green, CoverFill.Blue);
		}

		double width = FullSize().Width;
		return StatusBarIcons.LuminanceUnderBar(pixels, StoreLayout.PreviewCoverFrame(width, _pagePicture.HeightRequest, _coverAspect, StoreLayout.EndPagePictureFocusY), width, _insets.Top);
	}

	private void ShapeTwoPane()
	{
		UsePage(false);
		SetTextSizes(page: false);
		SetScrimTouchable(true);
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

	// The page's scrim only keeps what lies under it out of reach (it is not offered to a screen reader and a tap on it closes nothing); in every other shape it is the invisible close button.
	private void SetScrimTouchable(bool closes) => CoveredView.SetHidden(_scrim, !closes);

	private void SetTextSizes(bool page)
	{
		_title.FontSize = page ? PageTitleSize : SheetTitleSize;
		_body.FontSize = page ? PageBodySize : SheetBodySize;
	}

	// The same views, laid out as the board's page (the picture over the full width, the words in a scroll, the buttons pinned under it) or as the card of the other shapes. A view has one parent, so each is taken out of the old one first.
	private void UsePage(bool page)
	{
		if (_pageLayout == page)
		{
			return;
		}

		_pageLayout = page;
		if (page)
		{
			_header.Remove(_text);
			_pageScroll.Content = _text;
			_content.Remove(_buttons);
			_pageGrid.Add(_buttons, 0, 2);
			_text.Spacing = 8;
			_card.Content = _pageGrid;
			return; // ShapePage sets the paddings, which follow the window's insets
		}

		_card.Content = _scroll;
		_pageGrid.Remove(_buttons);
		_content.Add(_buttons);
		_buttons.Padding = new Thickness(0);
		_pageScroll.Content = null;
		_header.Add(_text);
		_text.Padding = new Thickness(0);
	}

	private void ShapeButtonFaces(double sides)
	{
		Thickness padding = new(sides, 8);
		foreach (Border face in _faces.Where(f => f.Padding != padding))
		{
			face.Padding = padding;
		}
	}

	/// <summary>One of the two ways on was chosen; the page closes the preview and acts.</summary>
	public event Action<PreviewEndChoice>? Chosen;

	/// <summary>The scrim was tapped (the page also calls <see cref="Close"/> for Android back; on the full page only Back closes): the sheet closes and the preview stays on its last page.</summary>
	public event Action? Dismissed;

	public bool IsOpen => IsVisible;

	public void Open()
	{
		_markDue = true;
		IsVisible = true;
		Shape(); // the size may have changed while the sheet was hidden; with no size yet SizeChanged shows and marks it
	}

	public void Close()
	{
		IsVisible = false;
		TellPage();
	}

	/// <summary>Slice 794: true while the sheet is open as the board's full page, which covers the reading page whole and wants it edge to edge. In every other shape the reading page still shows around the sheet and keeps clear of the bars.</summary>
	public bool PageShown => PictureLuminance is not null;

	/// <summary>How light the picture behind the status bar is while the full page shows; null in every other shape and while closed.</summary>
	public double? PictureLuminance { get; private set; }

	/// <summary><see cref="PageShown"/> or <see cref="PictureLuminance"/> changed: opened, closed, turned to or from the full page, or the picture's pixels were read.</summary>
	public event Action? PageChanged;

	private void TellPage()
	{
		double? luminance = IsVisible && _shape == PreviewEndShape.Page ? TopLuminance() : null;
		if (PictureLuminance != luminance)
		{
			PictureLuminance = luminance;
			PageChanged?.Invoke();
		}
	}

	private Border NewCard(PreviewEndInfo info)
	{
		var content = new VerticalStackLayout { Spacing = ButtonGap, Padding = new Thickness(22, 10, 22, 24) };
		_content = content;
		_grabber = new Border { WidthRequest = 40, HeightRequest = 5, BackgroundColor = Grabber, StrokeThickness = 0, HorizontalOptions = LayoutOptions.Center, StrokeShape = new RoundRectangle { CornerRadius = 3 } };
		content.Add(_grabber);
		content.Add(_header = NewHeader(info));
		_buttons = new VerticalStackLayout { Spacing = ButtonGap, Children = { NewBigButton(PreviewEndChoice.BackToBooks, "PreviewEndBackToBooks", AppResources.Preview_BackToBooks), NewQuietLink() } };
		content.Add(_buttons);
		NewPage(info.CoverFile);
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

	// The page's own frame (the words and buttons it will hold are moved in by UsePage): the picture row, the scrolling words row and the buttons row.
	private void NewPage(string? coverFile)
	{
		_pagePicture = new Border
		{
			BackgroundColor = CoverFill,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(0, 0, PagePictureRadius, PagePictureRadius) },
			HorizontalOptions = LayoutOptions.Fill,
			VerticalOptions = LayoutOptions.Start,
		};
		if (coverFile is { } file)
		{
			_pagePicture.Content = NewPageCover(file);
		}

		_pageScroll = new ScrollView { Orientation = ScrollOrientation.Vertical, VerticalOptions = LayoutOptions.Fill, SafeAreaEdges = SafeAreaEdges.None }; // the paddings of ShapePage keep the words clear of the bars
		_pageGrid = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)], BackgroundColor = SheetFill };
		_pageGrid.Add(_pagePicture, 0, 0);
		_pageGrid.Add(_pageScroll, 0, 1);
	}

	// The board's picture: object-fit cover, centred sideways, held 30 % down what overflows. MAUI has no object-position, so the image is sized to that frame and clipped by the picture's rounded border, as the split preview's picture is.
	private AbsoluteLayout NewPageCover(string file)
	{
		double aspect = _coverAspect = PageImageSize.Read(file) is { Height: > 0 } size ? size.Width / size.Height : 0; // 0: unknown, the picture fills the frame centred
		var image = new Image { Source = ImageSource.FromFile(file), Aspect = Aspect.AspectFill, InputTransparent = true };
		AbsoluteLayout.SetLayoutFlags(image, AbsoluteLayoutFlags.All);
		AbsoluteLayout.SetLayoutBounds(image, new Rect(0, 0, 1, 1));
		var host = new AbsoluteLayout { InputTransparent = true, Children = { image } };
		host.SizeChanged += (_, _) =>
		{
			AbsoluteLayout.SetLayoutFlags(image, AbsoluteLayoutFlags.None);
			var frame = StoreLayout.PreviewCoverFrame(host.Width, host.Height, aspect, StoreLayout.EndPagePictureFocusY);
			AbsoluteLayout.SetLayoutBounds(image, new Rect(frame.X, frame.Y, frame.Width, frame.Height));
			image.Aspect = aspect > 0 ? Aspect.Fill : Aspect.AspectFill;
		};
		return host;
	}

	// The board's end: the picture on top, then the centred title and body.
	private VerticalStackLayout NewHeader(PreviewEndInfo info)
	{
		_image = new Image { Aspect = Aspect.AspectFill };
		if (info.CoverFile is { } file)
		{
			_image.Source = ImageSource.FromFile(file);
		}

		_cover = new Border { WidthRequest = CoverWidth, HeightRequest = CoverHeight, BackgroundColor = CoverFill, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = CoverRadius }, Content = _image, HorizontalOptions = LayoutOptions.Center };
		_title = new Label { Text = AppResources.Preview_EndTitle, FontSize = SheetTitleSize, FontAttributes = FontAttributes.Bold, TextColor = Ink, HorizontalTextAlignment = TextAlignment.Center };
		_body = new Label { Text = AppResources.Format(AppResources.Preview_EndBody, info.Title), FontSize = SheetBodySize, TextColor = Quiet, HorizontalTextAlignment = TextAlignment.Center };
		SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
		_text = new VerticalStackLayout { Spacing = 8, Children = { _title, _body } };
		return _header = new VerticalStackLayout { Spacing = 8, Children = { _cover, _text } };
	}

	// An icon and its words side by side, centred; a long translation wraps (the words shrink) instead of being cut. The gap is a spacer, not a margin or padding, so it is the same on both sides in a right-to-left language.
	private static FlexLayout NewIconRow(View icon, Label label, double gap)
	{
		var spacer = new BoxView { WidthRequest = gap, HeightRequest = 1, Color = Colors.Transparent };
		FlexLayout.SetShrink(icon, 0);
		FlexLayout.SetShrink(spacer, 0);
		FlexLayout.SetShrink(label, 1);
		return new FlexLayout { Direction = FlexDirection.Row, JustifyContent = FlexJustify.Center, AlignItems = FlexAlignItems.Center, Children = { icon, spacer, label } };
	}

	// The one big round button: the drawn face (input transparent) with a transparent real Button over it, the way the book page's buttons are made. The white book icon goes before its words.
	private Grid NewBigButton(PreviewEndChoice choice, string automationId, string text)
	{
		var label = new Label { Text = text, FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
		var icon = new IconView { Kind = IconKind.TwoBooks, Color = Colors.White, Size = BookIconSize, StrokeWidth = IconStroke, VerticalOptions = LayoutOptions.Center };
		var face = new Border
		{
			MinimumHeightRequest = ButtonHeight,
			Padding = new Thickness(StoreLayout.SheetButtonPadX, 8),
			BackgroundColor = Plus,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = ButtonRadius },
			Shadow = new Shadow { Brush = new SolidColorBrush(PlusEdge), Offset = new Point(0, ShadowDrop), Radius = 0, Opacity = 1 },
			Content = NewIconRow(icon, label, BookIconGap),
			InputTransparent = true,
		};
		AutomationProperties.SetIsInAccessibleTree(face, false); // the icon is never read out
		_faces.Add(face);
		var press = new Button { AutomationId = automationId, BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, CornerRadius = (int)ButtonRadius };
		SemanticProperties.SetDescription(press, text);
		press.Clicked += (_, _) => Chosen?.Invoke(choice); // no-tap-count: counted as preview_end_choice by the page
		return new Grid { Children = { face, press } };
	}

	// "For grown-ups": the quiet link under the main button, made the same way (a drawn face that takes no touch, a transparent real press over it). It names no plan and no price; the grown-ups' lock does the rest.
	private Grid NewQuietLink()
	{
		var label = new Label { Text = AppResources.Preview_ForGrownUps, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Quiet, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
		var lockIcon = new LockGlyph(open: false, Quiet, LockIconSize, IconStroke);
		var face = NewIconRow(lockIcon, label, LockIconGap);
		face.MinimumHeightRequest = LinkHeight;
		face.Padding = new Thickness(16, 6);
		face.InputTransparent = true;
		AutomationProperties.SetIsInAccessibleTree(face, false); // the icon is never read out
		var press = new Button { AutomationId = "PreviewEndForGrownUps", BackgroundColor = Colors.Transparent, TextColor = Colors.Transparent, BorderWidth = 0, Padding = 0, HeightRequest = LinkHeight, VerticalOptions = LayoutOptions.Fill };
		SemanticProperties.SetDescription(press, AppResources.Preview_ForGrownUps);
		press.Clicked += (_, _) => Chosen?.Invoke(PreviewEndChoice.ForGrownUps); // no-tap-count: counted as preview_end_choice by the page
		return new Grid { MinimumHeightRequest = LinkHeight, Children = { face, press } };
	}
}
