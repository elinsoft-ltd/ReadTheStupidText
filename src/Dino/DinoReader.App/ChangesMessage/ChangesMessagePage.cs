using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace DinoReader;

/// <summary>One cover of the message: the book's picture, or (as on the shelf) its flat colour with the title when it has none.</summary>
internal sealed record ChangesMessageCover(string Title, string Colour, string? ImagePath);

/// <summary>What the message shows: its version, 1 to 3 covers, the store's price of one book (null leaves it out) and whether the backup part is there.</summary>
internal sealed record ChangesMessageContent(ChangesMessageVersion Version, IReadOnlyList<ChangesMessageCover> Covers, string? Price, bool HasBackup);

/// <summary>
/// Slice 828 (boards <c>NewsBooks</c> and <c>NewsPlus</c>): the one-time message for people who already have the app. A phone and a tablet held either way have it in one column, as drawn; a window split in two (a phone held
/// sideways, Windows, an open foldable) has the covers on the left and the words with the buttons on the right, as today's setup pages do. <c>closed</c> gets how it ended; the host closes the page.
/// </summary>
internal sealed class ChangesMessagePage : ContentPage
{
	private const string TagIcon = "M4 5v6l9 9 7-7-9-9H5z M8 8.5h.01";
	private const string BackupIcon = "M12 4v10 M8 10l4 4 4-4 M5 15v4h14v-4";
	private const string BooksIcon = "M4 5h6v14H4z M14 5h6v14h-6z";
	private const string CoverShadowInk = "#2b2540";

	private const double Side = 24;
	private const double Gap = 20;
	private const double PhoneTop = 16; // the board's 44 counts from the top of the glass; the phone's own bar takes the rest
	private const double PanelCorner = 28;
	private const double PanelVertical = 24;
	private const double PanelSide = 16;
	private const double CoverGap = 12;
	private const double CoverWidth = 88;
	private const double CoverHeight = 117;
	private const double CoverCorner = 13;
	private const double CoverTitleSize = 12;
	private const double BigCoverWidth = 132; // a tablet and the wide panes have room for the same covers one and a half times as large
	private const double SmallCoverWidth = 66;
	private const double BodyGap = 8;
	private const double BodySize = 17;
	private const double RowsGap = 16;
	private const double RowGap = 14;
	private const double RowTextGap = 2;
	private const double RowBodySize = 15;
	private const double TileSize = 44;
	private const double TileCorner = 14;
	private const double IconSize = 24;
	private const double IconStroke = 2.2;
	private const double FootGap = 6;
	private const double FootTop = 12;
	private const double FootBottom = 28;
	private const double OkHeight = 56;
	private const double OkEdge = 4;
	private const double OkTextSize = 18;
	private const double BackupHeight = 48;
	private const double BackupTextSize = 16;

	private readonly ChangesMessageContent _content;
	private readonly Action<ChangesMessageEnd> _closed;
	private readonly List<Border> _covers = [];
	private readonly Border _panel;
	private readonly Label _heading;
	private readonly VerticalStackLayout _column = new() { Spacing = Gap };
	private readonly ScrollView _scroll = new();
	private readonly VerticalStackLayout _foot = new() { Spacing = FootGap };
	private readonly Grid _root = new();
	private readonly FirstFrameWatch _firstFrame = new("changes-message");
	private Size _windowSize;
	private OnboardingShape? _shape;

	public ChangesMessagePage(ChangesMessageContent content, Action<ChangesMessageEnd> closed)
	{
		_content = content;
		_closed = closed;
		_panel = BuildPanel();
		_heading = LanguageButtonGrid.Heading(IsPlus ? AppResources.ChangesMessage_PlusTitle : AppResources.ChangesMessage_Title);
		_heading.AutomationId = "ChangesMessageTitle";
		_heading.LineHeight = DesktopTips.LineHeight(_heading.LineHeight); // grows with the text size set in Windows (Slice 746)
		_heading.FlowDirection = UiFlow.ForText(_heading.Text); // the page never mirrors; its words follow their language, as in Words
		DinoFonts.ApplyBold(_heading);
		BuildFoot();
		_column.Children.Add(BuildWords());
		_column.Children.Add(BuildRows());
		_scroll.Content = _column;
		_root.Children.Add(_scroll);
		_root.Children.Add(_foot);
		_root.SizeChanged += (_, _) => SizePictureColumn();
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream);
		FlowDirection = UiFlow.Screen;
		AutomationId = "ChangesMessagePage";
		Content = _root;
	}

	private bool IsPlus => _content.Version == ChangesMessageVersion.Plus;

	protected override bool OnBackButtonPressed()
	{
		_closed(ChangesMessageEnd.Left);
		return true;
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		FoldState.Changed -= OnFoldChanged; // -= first: a second OnAppearing never leaves a duplicate
		FoldState.Changed += OnFoldChanged;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		FoldState.Changed -= OnFoldChanged;
	}

	// A fold state that arrives after the window size lays the page out again.
	private void OnFoldChanged() => Dispatcher.Dispatch(() =>
	{
		_windowSize = default;
		LayOut(Width, Height);
	});

	protected override void OnHandlerChanged()
	{
		base.OnHandlerChanged();
		FirstFrameWatch.PlaceFirst(this, _shape is not null, LayOut);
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
		_shape = shape;
		_heading.FontSize = OnboardingLayout.LanguagesHeading(shape);
		_heading.Handler?.UpdateValue(nameof(Label.LineHeight)); // Windows keeps the line height of the size before, so a wrapped title drew over itself
		if (shape.Split || shape.Paired)
		{
			PlaceTwoPanes(shape);
		}
		else
		{
			PlaceColumn(shape);
		}

		ChangesMessageHost.Log($"layout shape={LanguageButtonGrid.NameOf(shape)}");
	}

	// As drawn: the covers, the words and the rows in one column that scrolls when the text is too large, the buttons at the bottom.
	private void PlaceColumn(OnboardingShape shape)
	{
		bool tablet = shape.Mode == OnboardingMode.Centred;
		_root.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
		_root.RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)];
		_root.Padding = tablet ? new Thickness(0, OnboardingLayout.LanguagesColumnTop, 0, OnboardingLayout.LanguagesColumnBottom - FootBottom) : new Thickness(0);
		_root.MaximumWidthRequest = tablet ? OnboardingLayout.LanguagesColumn + (2 * Side) : double.PositiveInfinity;
		_column.Padding = new Thickness(Side, tablet ? 0 : PhoneTop, Side, 0);
		_foot.Padding = new Thickness(Side, FootTop, Side, FootBottom);
		MovePanel(toColumn: true);
		SetCell(_scroll, row: 0, column: 0, rows: 1);
		SetCell(_foot, row: 1, column: 0, rows: 1);
		_panel.StrokeShape = Rounded(PanelCorner);
		_panel.Margin = new Thickness(0);
		double room = Math.Min(_windowSize.Width, _root.MaximumWidthRequest) - (2 * Side);
		SizeCovers(tablet ? BigCoverWidth : shape.Compact ? SmallCoverWidth : CoverWidth, room);
	}

	// Two panes: the covers on the left (filling the whole page of an open foldable, as the setup pages' picture does), the words and the buttons on the right.
	private void PlaceTwoPanes(OnboardingShape shape)
	{
		PairedSizes sizes = OnboardingLayout.PairedSizesOf(shape);
		double margin = shape.Paired ? 0 : Side;
		_root.ColumnDefinitions = [new ColumnDefinition(new GridLength(shape.LeftPane)), new ColumnDefinition(new GridLength(shape.Gap)), new ColumnDefinition(GridLength.Star)];
		_root.RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)];
		_root.Padding = new Thickness(0);
		_root.MaximumWidthRequest = double.PositiveInfinity;
		double side = shape.Paired ? sizes.Side : Side;
		_column.Padding = new Thickness(side, shape.Paired ? sizes.Top : Side, side, 0);
		_foot.Padding = new Thickness(side, FootTop, side, shape.Paired ? sizes.Bottom : Side);
		MovePanel(toColumn: false);
		SetCell(_panel, row: 0, column: 0, rows: 2);
		SetCell(_scroll, row: 0, column: 2, rows: 1);
		SetCell(_foot, row: 1, column: 2, rows: 1);
		_panel.StrokeShape = Rounded(shape.Paired ? 0 : PanelCorner);
		_panel.Margin = new Thickness(margin);
		SizeCovers(shape.Family == OnboardingFamily.PhoneLandscape ? CoverWidth : BigCoverWidth, shape.LeftPane - (2 * margin));
		SizePictureColumn();
	}

	// The fold counts from the window's left edge; the page's content starts after a side safe area, known once it is laid out.
	private void SizePictureColumn()
	{
		if (_shape is not { Paired: true } shape || _root.ColumnDefinitions.Count < 2)
		{
			return;
		}

		double width = OnboardingLayout.PairedPictureColumn(shape, _root.X);
		if (_root.ColumnDefinitions[0].Width.Value != width)
		{
			_root.ColumnDefinitions[0].Width = new GridLength(width);
		}
	}

	private void MovePanel(bool toColumn)
	{
		Layout home = toColumn ? _column : _root;
		if (ReferenceEquals(_panel.Parent, home))
		{
			return;
		}

		(_panel.Parent as Layout)?.Children.Remove(_panel);
		home.Children.Insert(0, _panel);
	}

	private static void SetCell(View view, int row, int column, int rows)
	{
		Grid.SetRow(view, row);
		Grid.SetColumn(view, column);
		Grid.SetRowSpan(view, rows);
	}

	// All the covers stay on one line: they shrink together when the panel is narrower than the drawn ones need.
	private void SizeCovers(double wanted, double panelWidth)
	{
		double room = (panelWidth - (2 * PanelSide) - ((ChangesMessage.MaxCovers - 1) * CoverGap)) / ChangesMessage.MaxCovers;
		double width = Math.Max(1, Math.Min(wanted, Math.Floor(room)));
		double scale = width / CoverWidth;
		foreach (Border cover in _covers)
		{
			cover.WidthRequest = width;
			cover.HeightRequest = Math.Round(CoverHeight * scale);
			cover.StrokeShape = Rounded(CoverCorner * scale);
		}
	}

	private Border BuildPanel()
	{
		var line = new HorizontalStackLayout { Spacing = CoverGap, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		foreach (ChangesMessageCover cover in _content.Covers)
		{
			Border drawn = BuildCover(cover);
			drawn.AutomationId = $"ChangesMessageCover{_covers.Count + 1}";
			_covers.Add(drawn);
			line.Children.Add(drawn);
		}

		return new Border { StrokeThickness = 0, StrokeShape = Rounded(PanelCorner), BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint), Padding = new Thickness(PanelSide, PanelVertical), Content = line };
	}

	private static Border BuildCover(ChangesMessageCover cover)
	{
		var border = new Border
		{
			StrokeThickness = 0,
			BackgroundColor = Color.FromArgb(cover.Colour),
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(CoverShadowInk)), Opacity = 0.12f, Offset = new Point(0, 3), Radius = 0 },
			Content = cover.ImagePath is { } path ? new Image { Source = ImageSource.FromFile(path), Aspect = Aspect.AspectFill } : CoverTitle(cover.Title),
		};
		SemanticProperties.SetDescription(border, cover.Title);
		return border;
	}

	private static Label CoverTitle(string title)
	{
		Label label = Words(title, CoverTitleSize, Colors.White);
		label.LineBreakMode = LineBreakMode.TailTruncation;
		label.MaxLines = 4;
		label.HorizontalTextAlignment = TextAlignment.Center;
		label.VerticalOptions = LayoutOptions.Center;
		label.Margin = new Thickness(6);
		DinoFonts.ApplyBold(label);
		return label;
	}

	private VerticalStackLayout BuildWords()
	{
		Label body = Words(IsPlus ? AppResources.ChangesMessage_PlusBody : AppResources.ChangesMessage_Body, BodySize, DinoTokens.Get(DinoTokens.Body));
		body.LineHeight = DesktopTips.LineHeight(1.4);
		return new VerticalStackLayout { Spacing = BodyGap, Children = { _heading, body } };
	}

	private VerticalStackLayout BuildRows()
	{
		var rows = new VerticalStackLayout { Spacing = RowsGap };
		rows.Children.Add(IsPlus
			? BuildRow(BooksIcon, AppResources.ChangesMessage_PlusNewTitle, AppResources.ChangesMessage_PlusNewBody, "ChangesMessageNewBooks")
			: BuildRow(TagIcon, AppResources.ChangesMessage_NewTitle, NewBooksWords(), "ChangesMessageNewBooks"));
		if (_content.HasBackup)
		{
			rows.Children.Add(BuildRow(BackupIcon, AppResources.ChangesMessage_BackupTitle, BackupWords(), "ChangesMessageBackupPart"));
		}

		return rows;
	}

	private string NewBooksWords() =>
		_content.Price is { } price ? AppResources.Format(AppResources.ChangesMessage_NewBody, price) : AppResources.ChangesMessage_NewBodyNoPrice;

	// The Windows words say "this computer", as the Settings list does.
	private string BackupWords() => (IsPlus, DesktopTips.IsWindows) switch
	{
		(true, true) => AppResources.ChangesMessage_PlusBackupBodyComputer,
		(true, false) => AppResources.ChangesMessage_PlusBackupBody,
		(false, true) => AppResources.ChangesMessage_BackupBodyComputer,
		_ => AppResources.ChangesMessage_BackupBody,
	};

	private static Grid BuildRow(string icon, string title, string body, string bodyId)
	{
		Label heading = Words(title, BodySize, DinoTokens.Get(DinoTokens.Ink));
		DinoFonts.ApplyBold(heading);
		Label line = Words(body, RowBodySize, DinoTokens.Get(DinoTokens.Body));
		line.LineHeight = DesktopTips.LineHeight(1.38);
		line.AutomationId = bodyId;
		var row = new Grid { ColumnSpacing = RowGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)] };
		row.Add(BuildTile(icon), 0);
		row.Add(new VerticalStackLayout { Spacing = RowTextGap, Children = { heading, line } }, 1);
		return row;
	}

	private static Border BuildTile(string icon)
	{
		var path = new Path
		{
			Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(icon)!,
			Stroke = new SolidColorBrush(DinoTokens.Get(DinoTokens.Brand)),
			StrokeThickness = IconStroke,
			StrokeLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round,
		};
		AbsoluteLayout.SetLayoutBounds(path, new Rect(0, 0, IconSize, IconSize)); // drawn on its own 24-unit grid, so it keeps its place and margins
		return new Border
		{
			WidthRequest = TileSize,
			HeightRequest = TileSize,
			StrokeThickness = 0,
			StrokeShape = Rounded(TileCorner),
			BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint),
			VerticalOptions = LayoutOptions.Start,
			Content = new AbsoluteLayout { WidthRequest = IconSize, HeightRequest = IconSize, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { path } },
		};
	}

	private void BuildFoot()
	{
		Button ok = TextButton("ChangesMessageOk", AppResources.Common_Ok, OkTextSize, OkHeight, Colors.White, DinoTokens.Get(DinoTokens.Brand));
		ok.CornerRadius = (int)(OkHeight / 2);
		ok.Margin = new Thickness(0, 0, 0, OkEdge);
		ok.Clicked += (_, _) => _closed(ChangesMessageEnd.Ok); // no-tap-count: counted as changes_message when the page closes
		var edge = new Border { StrokeThickness = 0, StrokeShape = Rounded(OkHeight / 2), BackgroundColor = DinoTokens.Get(DinoTokens.BrandEdge), Margin = new Thickness(0, OkEdge, 0, 0), InputTransparent = true };
		AutomationProperties.SetIsInAccessibleTree(edge, false);
		_foot.Children.Add(new Grid { Children = { edge, ok } });
		if (!_content.HasBackup)
		{
			return;
		}

		Button backup = TextButton("ChangesMessageBackup", AppResources.ChangesMessage_BackupTitle, BackupTextSize, BackupHeight, DinoTokens.Get(DinoTokens.BrandEdge), Colors.Transparent);
		backup.Clicked += (_, _) => _closed(ChangesMessageEnd.Backup); // no-tap-count: as above
		_foot.Children.Add(backup);
	}

	private static Button TextButton(string automationId, string text, double size, double height, Color ink, Color fill)
	{
		var button = new Button
		{
			AutomationId = automationId,
			Text = text,
			FontSize = size,
			FontAttributes = FontAttributes.Bold,
			FontFamily = DinoFonts.ForText(text, DinoFonts.Ui),
			TextColor = ink,
			BackgroundColor = fill,
			BorderWidth = 0,
			MinimumHeightRequest = height, // a minimum: the button grows with the phone's text size
			Padding = new Thickness(0),
		};
		DinoFonts.ApplyBold(button);
		return button;
	}

	private static Label Words(string text, double size, Color ink) =>
		new() { Text = text, FontSize = size, FontFamily = DinoFonts.ForText(text, DinoFonts.Ui), TextColor = ink, FlowDirection = UiFlow.ForText(text) };

	private static RoundRectangle Rounded(double corner) => new() { CornerRadius = corner };
}
