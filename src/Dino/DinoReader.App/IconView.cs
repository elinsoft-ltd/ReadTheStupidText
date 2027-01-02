using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>The line icons of the Dino Reader v2 mock (24-unit grid, round caps and joins).</summary>
public enum IconKind
{
	Lock,
	Plus,
	Trash,
	Chevron,
	ChevronDown,
	Back,
	Check,
	File,
	Type,
	Camera,
	Photos,
	Book,
	Picture,
	SkipBack,
	SkipForward,
	Play,
	Pause,
	AddBook,
	Globe,
	Narrator,
	Mic,
	Download,
	BookPlus,
	MoreDots,
	MoreDotsVertical,
	Speech,
	Page,
	ReadAloud,
	SkipNext,
	Phone,
	Wifi,
	SoundOff,
	TabBooks,
	TabStore,
	TabSettings,
	TabPlaylists,
	CloudOff,
	Retry,
	Alert,
	TwoBooks,
	PlainLock,
	Bag,
	Paperback,
	OpensOutside,
	FaceId,
	Fingerprint,
	Passcode,
	Sum,
}

/// <summary>Draws one <see cref="IconKind"/> as a stroked path, so colour and size follow the design tokens.</summary>
public sealed class IconView : ContentView
{
	private const double DefaultSize = 20;
	private const double DefaultStroke = 2;

	public static readonly BindableProperty KindProperty = BindableProperty.Create(
		nameof(Kind), typeof(IconKind), typeof(IconView), IconKind.Lock, propertyChanged: OnChanged);

	public static readonly BindableProperty ColorProperty = BindableProperty.Create(
		nameof(Color), typeof(Color), typeof(IconView), Colors.Black, propertyChanged: OnChanged);

	public static readonly BindableProperty SizeProperty = BindableProperty.Create(
		nameof(Size), typeof(double), typeof(IconView), DefaultSize, propertyChanged: OnChanged);

	public static readonly BindableProperty StrokeWidthProperty = BindableProperty.Create(
		nameof(StrokeWidth), typeof(double), typeof(IconView), DefaultStroke, propertyChanged: OnChanged);

	public static readonly BindableProperty FilledProperty = BindableProperty.Create(
		nameof(Filled), typeof(bool), typeof(IconView), false, propertyChanged: OnChanged);

	public static readonly BindableProperty BadgeColorProperty = BindableProperty.Create(
		nameof(BadgeColor), typeof(Color), typeof(IconView), null, propertyChanged: OnChanged);

	public static readonly BindableProperty PlusColorProperty = BindableProperty.Create(
		nameof(PlusColor), typeof(Color), typeof(IconView), null, propertyChanged: OnChanged);

	private static readonly PathGeometryConverter Converter = new();

	// The add-book icon (Slice 97) is a currentColor book plus a badge in the brand colour that never follows Color.
	// All three layers are drawn unstretched in the one 24-unit grid, then the whole grid is scaled uniformly to Size.
	private const double GridSize = 24;
	private const string AddBookBody = "M5 18V5.5A2.5 2.5 0 0 1 7.5 3H17v12.5 M5 18a2.5 2.5 0 0 1 2.5-2.5H12 M5 18a2.5 2.5 0 0 0 2.5 2.5H12";
	private const string AddBookBadge = "M13.4 18a4.6 4.6 0 1 0 9.2 0a4.6 4.6 0 1 0-9.2 0";
	private const string AddBookPlus = "M18 15.9v4.2M15.9 18h4.2";

	// Slice 189: the grown-ups button (a book with a plus at its lower right) and the cover's "⋯" dots are drawn on the exact 24-unit grid of the mock, not stretched to their own bounds.
	private static readonly HashSet<IconKind> ExactGridKinds = [IconKind.BookPlus, IconKind.MoreDots, IconKind.MoreDotsVertical, IconKind.Speech, IconKind.Page, IconKind.ReadAloud, IconKind.SkipNext, IconKind.Phone, IconKind.Wifi, IconKind.SoundOff, IconKind.TabBooks, IconKind.TabStore, IconKind.TabSettings, IconKind.TabPlaylists, IconKind.CloudOff, IconKind.Retry, IconKind.Alert, IconKind.TwoBooks, IconKind.PlainLock, IconKind.Bag, IconKind.Paperback, IconKind.OpensOutside, IconKind.FaceId, IconKind.Fingerprint, IconKind.Passcode, IconKind.Sum];

	// The Wi-Fi icon's dot: a filled circle of r 1 at (12, 19.5), unstroked, as the mock draws it.
	private const string WifiDot = "M11 19.5a1 1 0 1 0 2 0a1 1 0 1 0-2 0z";

	// The passcode icon's three dots: the mock draws them with a stroke of 3, so they are filled circles of r 1.5.
	private const string PasscodeIconDots = "M6 12a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0-3 0z M10.5 12a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0-3 0z M15 12a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0-3 0z";

	// Path data copied from the mock's inline SVGs (rects and circles rewritten as arcs).
	private static readonly Dictionary<IconKind, string> Paths = new()
	{
		// Slice 228: the padlock with a keyhole from the mock (docs/design/dino-reader/icons/grownups-lock.svg), the rect rewritten as arcs.
		[IconKind.Lock] = "M7.5 10.5h9A2.5 2.5 0 0 1 19 13v5a2.5 2.5 0 0 1-2.5 2.5h-9A2.5 2.5 0 0 1 5 18v-5a2.5 2.5 0 0 1 2.5-2.5z M8.5 10.5V8a3.5 3.5 0 0 1 7 0v2.5 M12 14.6v2",
		[IconKind.Plus] = "M12 5v14M5 12h14",
		[IconKind.Trash] = "M4 7h16 M9 7V4.5h6V7 M6.5 7l1 13h9l1-13",
		[IconKind.Chevron] = "M4.5 2.5L8 6L4.5 9.5",
		[IconKind.ChevronDown] = "M2.5 4.5L6 8L9.5 4.5",
		[IconKind.Back] = "M15 5l-7 7 7 7",
		[IconKind.Check] = "M4 12.5l5 5L20 6.5",
		[IconKind.File] = "M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8l-5-5z M14 3v5h5",
		[IconKind.Type] = "M4 7V5h16v2 M12 5v14 M9 19h6",
		[IconKind.Camera] = "M4 8a2 2 0 0 1 2-2h1.5l1.2-2h6.6l1.2 2H20a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V8z M9.6 12.5a3.4 3.4 0 1 0 6.8 0a3.4 3.4 0 1 0-6.8 0",
		[IconKind.Globe] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0 M3 12h18 M12 3c2.5 2.7 3.8 5.7 3.8 9s-1.3 6.3-3.8 9c-2.5-2.7-3.8-5.7-3.8-9S9.5 5.7 12 3z",
		[IconKind.Narrator] = "M5.5 8a3.5 3.5 0 1 0 7 0a3.5 3.5 0 1 0-7 0 M3 20c.6-3.6 3-5.5 6-5.5s5.4 1.9 6 5.5 M17 8.5c1 .8 1.5 1.8 1.5 3s-.5 2.2-1.5 3 M19.5 6c1.6 1.4 2.5 3.4 2.5 5.5s-.9 4.1-2.5 5.5",
		[IconKind.BookPlus] = "M12 20H6.5A2.5 2.5 0 0 1 4 17.5v-11A2.5 2.5 0 0 1 6.5 4H17a1 1 0 0 1 1 1v6 M4 17.5A2.5 2.5 0 0 1 6.5 15H12 M18 14.5v7M14.5 18h7",
		[IconKind.MoreDots] = "M3.5 12a2 2 0 1 0 4 0a2 2 0 1 0-4 0 M10 12a2 2 0 1 0 4 0a2 2 0 1 0-4 0 M16.5 12a2 2 0 1 0 4 0a2 2 0 1 0-4 0",
		// Slice 618: the cover's menu button, the same three dots stood upright (mock screen 11: centres at y 5, 12 and 19; radius 2.2).
		[IconKind.MoreDotsVertical] = "M9.8 5a2.2 2.2 0 1 0 4.4 0a2.2 2.2 0 1 0-4.4 0 M9.8 12a2.2 2.2 0 1 0 4.4 0a2.2 2.2 0 1 0-4.4 0 M9.8 19a2.2 2.2 0 1 0 4.4 0a2.2 2.2 0 1 0-4.4 0",
		// Slice 286 (Batch 49 frames 192-193): the record intro's mode icons and notes, copied from the mock's inline SVGs on its 24-unit grid (rects rewritten as arcs).
		[IconKind.Speech] = "M4 5.5h16v10H10l-4 3.5v-3.5H4z",
		[IconKind.Page] = "M7.5 3h9A2.5 2.5 0 0 1 19 5.5v13a2.5 2.5 0 0 1-2.5 2.5h-9A2.5 2.5 0 0 1 5 18.5v-13A2.5 2.5 0 0 1 7.5 3z M8.5 8h7M8.5 12h7M8.5 16h4",
		[IconKind.ReadAloud] = "M3 5.5h7a2 2 0 0 1 2 2V20a2 2 0 0 0-2-2H3z M21 5.5h-7a2 2 0 0 0-2 2V20a2 2 0 0 1 2-2h7z",
		[IconKind.SkipNext] = "M5 5l9 7-9 7z M18 5v14",
		[IconKind.Phone] = "M8.5 2.5h7A2.5 2.5 0 0 1 18 5v14a2.5 2.5 0 0 1-2.5 2.5h-7A2.5 2.5 0 0 1 6 19V5a2.5 2.5 0 0 1 2.5-2.5z M11 18.5h2",
		// Slice 290: the sound pill's icons (Batch 50 frames 198-199); the Wi-Fi dot is its own filled r 1 circle (WifiDot), as in the mock.
		[IconKind.Wifi] = "M2.5 9 a14 14 0 0 1 19 0 M5.8 12.6 a9 9 0 0 1 12.4 0 M9 16.1 a4.4 4.4 0 0 1 6 0",
		[IconKind.SoundOff] = "M4 9.5h3.5L12 5.5v13l-4.5-4H4z M16 9.5l5 5 M21 9.5l-5 5",
		// Slice 325 part A: the corner's tab icons, copied from the 2026-11-08 grown-up mock (frames P1, L1; rect and circle rewritten as arcs).
		[IconKind.TabBooks] = "M5 4.5h4v15H5z M10.5 4.5h4v15h-4z M16 5.5l3.5-.8 3 14.3-3.5.8z",
		[IconKind.TabStore] = "M4 9.5L5.5 4h13L20 9.5 M4 9.5a2.7 2.7 0 0 0 5.3 0 2.7 2.7 0 0 0 5.4 0 2.7 2.7 0 0 0 5.3 0 M5.5 11.5V20h13v-8.5 M10 20v-5h4v5",
		[IconKind.TabPlaylists] = "M4 6h11M4 12h11M4 18h7 M18 14v6l3-2 M15.5 19a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0-3 0",
		[IconKind.TabSettings] = "M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0 M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1",
		// Slice 398 (mock SB7): the offline notice's crossed-out cloud.
		[IconKind.CloudOff] = "M3 3l18 18 M8.5 6.3A6 6 0 0 1 17.6 10H18a4 4 0 0 1 2.3 7.3 M16.5 19H7a5 5 0 0 1-1.6-9.7",
		// Slice 596 (mock SD4): the round arrow of a failed download and the exclamation circle of its banner.
		[IconKind.Retry] = "M20 11a8 8 0 1 0-2.3 5.7 M20 4.5V11h-6.5",
		[IconKind.Alert] = "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0 M12 7.5v5.5 M12 16.5v.01",
		// Slice 775 C (board PreviewEnd): the two books of "Back to my books", on the exact 24 grid.
		[IconKind.TwoBooks] = "M4 5h6v14H4z M14 5h6v14h-6z",
		// Slice 775 D (mock Thanks): the lock with no keyhole (rect rewritten as arcs) and the shopping bag of the two buttons.
		[IconKind.PlainLock] = "M7 11h10a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-6a2 2 0 0 1 2-2z M8 11V8a4 4 0 0 1 8 0v3",
		[IconKind.Bag] = "M4 9h16l-1 11H5zM8 9V7a4 4 0 0 1 8 0v2",
		// Slice 775 E (mock Paper): the paperback row's book and its box-and-arrow ("opens outside Dino").
		[IconKind.Paperback] = "M5 4h10a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3z M5 17a3 3 0 0 1 3-3h10",
		[IconKind.OpensOutside] = "M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5",
		// Slice 826 part D: the lock's ways (2026-12-30-store-plus-lock: LockFace, PassEnter, SetupFinger)
		[IconKind.FaceId] = "M4 8V6a2 2 0 0 1 2-2h2 M16 4h2a2 2 0 0 1 2 2v2 M20 16v2a2 2 0 0 1-2 2h-2 M8 20H6a2 2 0 0 1-2-2v-2 M9 9.5v1 M15 9.5v1 M9 15c1.8 1.4 4.2 1.4 6 0",
		[IconKind.Fingerprint] = "M12 12c0 3.2-.5 5.8-1.7 8 M4 13.5V12a8 8 0 0 1 13.3-6 M19.7 9.7c.2.7.3 1.5.3 2.3 0 1.5-.1 2.9-.3 4.2 M6.5 17.5c.8-1.7 1-3.5 1-5.5a4.5 4.5 0 0 1 9 0c0 2.2-.2 4.3-.9 6.3",
		[IconKind.Passcode] = "M6 7h12a3 3 0 0 1 3 3v4a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3v-4a3 3 0 0 1 3-3z",
		[IconKind.Sum] = "M8 3h8a3 3 0 0 1 3 3v12a3 3 0 0 1-3 3H8a3 3 0 0 1-3-3V6a3 3 0 0 1 3-3z M8.5 8h7 M9 12.5h.01 M12 12.5h.01 M15 12.5h.01 M9 16.5h.01 M12 16.5h.01 M15 16.5h.01",
		[IconKind.Download] ="M12 4v11M7 10l5 5 5-5 M5 20h14",
		[IconKind.Mic] = "M12 3a3 3 0 0 1 3 3v5a3 3 0 0 1-6 0V6a3 3 0 0 1 3-3z M5.5 11a6.5 6.5 0 0 0 13 0 M12 17.5V21",
		[IconKind.Book] = "M12 6.5C10 5 7 4.5 3.5 5v13c3.5-.5 6.5 0 8.5 1.5 2-1.5 5-2 8.5-1.5V5C17 4.5 14 5 12 6.5z M12 6.5v13",
		[IconKind.Picture] = "M6 4.5h12A2.5 2.5 0 0 1 20.5 7v10a2.5 2.5 0 0 1-2.5 2.5H6A2.5 2.5 0 0 1 3.5 17V7A2.5 2.5 0 0 1 6 4.5z M7.2 10a1.8 1.8 0 1 0 3.6 0a1.8 1.8 0 1 0-3.6 0 M4.5 17.5l5-5 4 4 2.5-2.5 3.5 3.5",
		[IconKind.SkipBack] = "M11 5L4 12l7 7 M19 5l-7 7 7 7",
		[IconKind.SkipForward] = "M13 5l7 7-7 7 M5 5l7 7-7 7",
		[IconKind.Play] = "M5 3.4c0-.6.7-1 1.2-.6l5.4 4.1c.4.3.4 1 0 1.3l-5.4 4.1c-.5.4-1.2 0-1.2-.6z",
		[IconKind.Pause] = "M4.7 2.5h.6a1.4 1.4 0 0 1 1.4 1.4v8.2a1.4 1.4 0 0 1-1.4 1.4h-.6a1.4 1.4 0 0 1-1.4-1.4V3.9a1.4 1.4 0 0 1 1.4-1.4z M10.7 2.5h.6a1.4 1.4 0 0 1 1.4 1.4v8.2a1.4 1.4 0 0 1-1.4 1.4h-.6a1.4 1.4 0 0 1-1.4-1.4V3.9a1.4 1.4 0 0 1 1.4-1.4z",
		[IconKind.Photos] = "M6 4.5h12A2.5 2.5 0 0 1 20.5 7v10a2.5 2.5 0 0 1-2.5 2.5H6A2.5 2.5 0 0 1 3.5 17V7A2.5 2.5 0 0 1 6 4.5z M7.2 10a1.8 1.8 0 1 0 3.6 0a1.8 1.8 0 1 0-3.6 0 M4.5 17.5l5-5 4 4 2.5-2.5 3.5 3.5",
	};

	public IconView()
	{
		InputTransparent = true;
		Render();
	}

	public IconKind Kind
	{
		get => (IconKind)GetValue(KindProperty);
		set => SetValue(KindProperty, value);
	}

	public Color Color
	{
		get => (Color)GetValue(ColorProperty);
		set => SetValue(ColorProperty, value);
	}

	/// <summary>Fills the glyph with <see cref="Color"/> instead of stroking it (the play and pause glyphs).</summary>
	public bool Filled
	{
		get => (bool)GetValue(FilledProperty);
		set => SetValue(FilledProperty, value);
	}

	/// <summary>Badge of the add-book icon; null means the Brand token.</summary>
	public Color? BadgeColor
	{
		get => (Color?)GetValue(BadgeColorProperty);
		set => SetValue(BadgeColorProperty, value);
	}

	/// <summary>Plus glyph of the add-book icon; null means the OnBrand token.</summary>
	public Color? PlusColor
	{
		get => (Color?)GetValue(PlusColorProperty);
		set => SetValue(PlusColorProperty, value);
	}

	public double Size
	{
		get => (double)GetValue(SizeProperty);
		set => SetValue(SizeProperty, value);
	}

	public double StrokeWidth
	{
		get => (double)GetValue(StrokeWidthProperty);
		set => SetValue(StrokeWidthProperty, value);
	}

	private static void OnChanged(BindableObject bindable, object oldValue, object newValue) =>
		((IconView)bindable).Render();

	private void Render()
	{
		if (Kind == IconKind.AddBook)
		{
			Content = BuildAddBook();
			return;
		}

		if (ExactGridKinds.Contains(Kind))
		{
			Content = BuildExactGrid();
			return;
		}

		var path = StrokedPath(
			ParseGeometry(Paths[Kind]),
			Color,
			Filled ? new SolidColorBrush(Color) : Brush.Transparent,
			Filled ? 0 : StrokeWidth,
			Stretch.Uniform);
		path.WidthRequest = Size;
		path.HeightRequest = Size;
		path.HorizontalOptions = LayoutOptions.Center;
		path.VerticalOptions = LayoutOptions.Center;
		Content = path;
	}

	private static Geometry ParseGeometry(string data) => (Geometry)Converter.ConvertFromInvariantString(data)!;

	private static Path StrokedPath(Geometry data, Color stroke, Brush fill, double thickness, Stretch aspect) => new()
	{
		Data = data,
		Stroke = new SolidColorBrush(stroke),
		Fill = fill,
		StrokeThickness = thickness,
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		Aspect = aspect,
	};

	// AddBook is a layered kind with no entry in Paths and no Filled mode; Render() branches to it before the Paths lookup.
	private View BuildAddBook()
	{
		var brand = BadgeColor ?? DinoTokens.Get(DinoTokens.Brand);
		var plus = PlusColor ?? DinoTokens.Get(DinoTokens.OnBrand);
		var scale = Size / GridSize;
		var layout = new AbsoluteLayout
		{
			WidthRequest = Size,
			HeightRequest = Size,
			FlowDirection = FlowDirection.LeftToRight,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
		};
		layout.Add(GridLayer(AddBookBody, Color, Brush.Transparent, scale));
		layout.Add(GridLayer(AddBookBadge, brand, new SolidColorBrush(brand), scale));
		layout.Add(GridLayer(AddBookPlus, plus, Brush.Transparent, scale));
		return layout;
	}

	// One path drawn on the 24-unit grid and scaled uniformly to Size, so the glyph keeps its place and margins as in the mock.
	private View BuildExactGrid()
	{
		var layout = new AbsoluteLayout
		{
			WidthRequest = Size,
			HeightRequest = Size,
			FlowDirection = FlowDirection.LeftToRight,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
		};
		layout.Add(GridLayer(Paths[Kind], Color, Filled ? new SolidColorBrush(Color) : Brush.Transparent, Size / GridSize, Filled ? 0 : StrokeWidth));
		if (Kind == IconKind.Wifi)
		{
			layout.Add(GridLayer(WifiDot, Color, new SolidColorBrush(Color), Size / GridSize, 0));
		}
		else if (Kind == IconKind.Passcode)
		{
			layout.Add(GridLayer(PasscodeIconDots, Color, new SolidColorBrush(Color), Size / GridSize, 0));
		}

		return layout;
	}

	// Each layer is laid out on the 24-unit grid and scaled about the box origin into the Size x Size layout box (stroke too).
	private Path GridLayer(string data, Color stroke, Brush fill, double scale, double? thickness = null)
	{
		var path = StrokedPath(ParseGeometry(data), stroke, fill, thickness ?? StrokeWidth, Stretch.None);
		path.AnchorX = 0;
		path.AnchorY = 0;
		path.Scale = scale;
		AbsoluteLayout.SetLayoutBounds(path, new Rect(0, 0, GridSize, GridSize));
		return path;
	}
}
