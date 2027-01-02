using System.ComponentModel;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 648 D1, D2 (boards Main, AllBooksNone, MemberMain): one book card of the store home and of the All books grid. A cover (3:4, radius 12, soft shadow), the title and the pill under it. It follows the one
/// <see cref="StoreRow"/> it shows (cover, pill, gold edge, spoken name), so a price, a ring or a shelf state changes on the home, in All books and on the book page at once; it is never rebuilt for a price read.
/// A tap anywhere raises <see cref="Opened"/>; the page opens the book page.
/// </summary>
public sealed class StoreCardView : ContentView
{
	public static readonly BindableProperty RowProperty = BindableProperty.Create(nameof(Row), typeof(StoreRow), typeof(StoreCardView), null,
		propertyChanged: (bindable, old, now) => ((StoreCardView)bindable).Rebind(old as StoreRow, now as StoreRow));

	public static readonly BindableProperty CardWidthProperty = BindableProperty.Create(nameof(CardWidth), typeof(double), typeof(StoreCardView), 0.0,
		propertyChanged: (bindable, _, _) => ((StoreCardView)bindable).ApplyWidth());

	/// <summary>Slice 648 F2: the cover's corner radius (12 in a sideways row and on the phone's grid, 14 on the wide grids); the All books cell binds it to the page's resource.</summary>
	public static readonly BindableProperty CoverRadiusProperty = BindableProperty.Create(nameof(CoverRadius), typeof(double), typeof(StoreCardView), DefaultCoverRadius,
		propertyChanged: (bindable, _, now) => ((StoreCardView)bindable).ApplyRadius((double)now));

	/// <summary>Slice 648 F2: the title's size (13.5, 14 on the wide grids).</summary>
	public static readonly BindableProperty TitleSizeProperty = BindableProperty.Create(nameof(TitleSize), typeof(double), typeof(StoreCardView), DefaultTitleSize,
		propertyChanged: (bindable, _, now) => ((StoreCardView)bindable).ApplyTitleSize((double)now));

	private const double WordsGap = 5;
	private const double CoverAspect = 4.0 / 3.0; // 3:4 covers
	private const double DefaultCoverRadius = 12;
	private const double DefaultTitleSize = 13.5;
	private const double PillHeight = 22;
	private const double PillRadius = 11;
	private const double PillBorder = 1.5;
	private const double StrikeBarHeight = 1; // Windows only (WithStrikeBar): one whole pixel; 1.5 made a struck "3" read as "8"
	private const double ProgressSize = 13;
	private const double StarSize = 12;
	private const string StarGlyph = "M12 2.5l2.9 6.2 6.8.8-5 4.7 1.3 6.7L12 17.5 6 20.9l1.3-6.7-5-4.7 6.8-.8z"; // the Dino Plus star on its 24-unit grid (StorePage.xaml's StarGlyph)
	private static readonly Color CoverFill = Color.FromArgb("#efe6d2");
	private static readonly Color Ink = Color.FromArgb("#2b2540");
	private static readonly Color ProgressInk = Color.FromArgb("#3f3bc4");
	private static readonly Color CrossedInk = Color.FromArgb("#C62828");
	private static readonly Color OfferEdge = Color.FromArgb("#f3c7c7"); // board Main: the offer card's pill has a pink edge

	private readonly Border _coverBox;
	private readonly Image _cover = new() { Aspect = Aspect.AspectFill };
	private readonly Grid _coverLayers = new(); // Slice 806 D3: the cover, and over it the shelf's dark layer with the update words while only a newer app reads the book
	private View? _updateWords;
	private bool _onScreen; // between Loaded and Unloaded
	private StoreRow? _wordsRow; // the book those words were said up for, so their going is told for the same one
	private readonly Label _title;
	private readonly VerticalStackLayout _words = new() { Spacing = WordsGap }; // the title and the pill under the cover
	private readonly ContentView _pillHost = new() { HorizontalOptions = LayoutOptions.Start };
	private StoreRow? _attached;
	private Label? _progressLabel; // Slice 739 A3: the progress label the pill host shows while the row downloads, null otherwise

	public StoreCardView()
	{
		_coverBox = new Border
		{
			BackgroundColor = CoverFill,
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = DefaultCoverRadius },
			Shadow = new Shadow { Brush = Ink, Offset = new Point(0, 3), Radius = 8, Opacity = 0.15f },
			Content = _coverLayers,
		};
		_coverLayers.Children.Add(_cover);
		_title = new Label { FontSize = DefaultTitleSize, FontAttributes = FontAttributes.Bold, LineHeight = 1.2, TextColor = Ink, MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation };
		// The height comes from the width in the measure pass, never from SizeChanged: Android's grid hands a cell widths one pixel apart (164.19, 164.57 dp), and a HeightRequest written for each of them laid the page out without end.
		var cover = new AspectRatioView { HeightPerWidth = CoverAspect, Content = _coverBox };
		_words.Children.Add(_title);
		_words.Children.Add(_pillHost);
		Content = new VerticalStackLayout { Spacing = WordsGap, Children = { cover, _words } };
		AutomationId = "StoreCard";
		AutomationProperties.SetIsInAccessibleTree(this, true);
		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => Opened?.Invoke(this, EventArgs.Empty); // no-tap-count: opening a book is navigation, see StorePage.BookPage.cs
		GestureRecognizers.Add(tap);
		Loaded += (_, _) =>
		{
			_onScreen = true;
			Attach(Row);
			if (Row is { } shown)
			{
				DrawUpdateWords(shown); // a card given its book before it came on screen is attached already
			}
		};
		Unloaded += (_, _) =>
		{
			_onScreen = false;
			Detach();
		};
	}

	/// <summary>Raised when the card is tapped; the sender is the card, its <see cref="Row"/> the book.</summary>
	public event EventHandler? Opened;

	public StoreRow? Row
	{
		get => (StoreRow?)GetValue(RowProperty);
		set => SetValue(RowProperty, value);
	}

	/// <summary>A fixed card width (a sideways row); 0 lets the card fill its grid cell and the cover follows the width.</summary>
	public double CardWidth
	{
		get => (double)GetValue(CardWidthProperty);
		set => SetValue(CardWidthProperty, value);
	}

	public double CoverRadius
	{
		get => (double)GetValue(CoverRadiusProperty);
		set => SetValue(CoverRadiusProperty, value);
	}

	public double TitleSize
	{
		get => (double)GetValue(TitleSizeProperty);
		set => SetValue(TitleSizeProperty, value);
	}

	private void ApplyRadius(double radius) => _coverBox.StrokeShape = new RoundRectangle { CornerRadius = radius };

	private void ApplyTitleSize(double size)
	{
		_title.FontSize = size;
		ReserveWords();
	}

	private void ApplyWidth()
	{
		if (CardWidth > 0)
		{
			WidthRequest = CardWidth;
		}

		if (_attached is { } row && _progressLabel is null)
		{
			_pillHost.Content = NewPill(row, CardWidth); // the pill's size follows the card's width (a fold changes it)
		}

		ReserveWords();
	}

	// Windows gives every cell of a grid the first card's height, so a card whose title takes one line more lost its pill (Slice 648 F1, VM picture 02): there each grid card keeps room for two title lines and the tallest pill. A sideways row needs none.
	private void ReserveWords()
	{
		if (DesktopTips.IsWindows)
		{
			_words.MinimumHeightRequest = CardWidth > 0 ? -1 : StoreLayout.GridWordsHeight(_title.FontSize, LongestPill(), DesktopTips.TextScale);
		}
	}

	private static int LongestPill() => new[] { AppResources.Store_Free, AppResources.Store_Included, AppResources.BookPage_OnYourShelf }.Max(words => words.Length);

	private void Rebind(StoreRow? old, StoreRow? now)
	{
		if (old is not null)
		{
			old.PropertyChanged -= OnRowChanged;
		}

		_attached = null;
		TellUpdateWords(null);
		Attach(now);
	}

	private void Attach(StoreRow? row)
	{
		if (row is null || ReferenceEquals(_attached, row))
		{
			return;
		}

		Detach();
		_attached = row;
		row.PropertyChanged += OnRowChanged;
		Redraw(row);
	}

	private void Detach()
	{
		if (_attached is { } row)
		{
			row.PropertyChanged -= OnRowChanged;
			_attached = null;
		}

		TellUpdateWords(null);
	}

	// Slice 806 D3: the look Slice 801 gave the shelf's cover (ArrivingCover): the same dark layer and label, saying "Update the app". In the card only while it shows, as there.
	private void DrawUpdateWords(StoreRow row)
	{
		if (row.NeedsNewerApp && _updateWords is null)
		{
			// The dark colour is a BoxView's, not the Grid's: MAUI on Windows drops the background of an input-transparent layout.
			var dark = new BoxView { Color = ArrivingCover.DarkLayer, InputTransparent = true };
			_updateWords = new Grid { AutomationId = "StoreCardNeedsUpdate", InputTransparent = true, Children = { dark, ArrivingCover.NewUpdateWords(AppResources.BookPage_UpdateApp) } };
			_coverLayers.Children.Add(_updateWords);
		}
		else if (!row.NeedsNewerApp && _updateWords is { } words)
		{
			_coverLayers.Children.Remove(words);
			_updateWords = null;
		}

		TellUpdateWords(row.NeedsNewerApp && _onScreen ? row : null);
	}

	// Slice 806 D5: the page counts a card's words, once for each book and visit; a redraw says nothing again.
	private void TellUpdateWords(StoreRow? now)
	{
		if (ReferenceEquals(_wordsRow, now))
		{
			return;
		}

		_wordsRow?.UpdateWordsOnCard?.Invoke(_wordsRow, false);
		_wordsRow = now;
		now?.UpdateWordsOnCard?.Invoke(now, true);
	}

	private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName is nameof(StoreRow.Cover) or nameof(StoreRow.CardDescription) or nameof(StoreRow.EdgeBrush) && sender is StoreRow row)
		{
			string? name = e.PropertyName;
			Dispatcher.Dispatch(() => RedrawOrStep(row, name));
		}
	}

	// Slice 739 A3: while the card shows its progress label for a row that is still downloading, a step only sets that label's text and the spoken description; every other change redraws the card as before.
	private void RedrawOrStep(StoreRow row, string? changed)
	{
		if (!StoreRowChange.IsProgressOnly(changed) || StoreRowChange.CardNeedsFullRedraw(row.IsDownloading, _progressLabel is not null && ReferenceEquals(_pillHost.Content, _progressLabel)) || !ReferenceEquals(row, Row))
		{
			Redraw(row);
			return;
		}

		_progressLabel!.Text = row.ProgressText;
		SemanticProperties.SetDescription(this, row.CardDescription);
	}

	private void Redraw(StoreRow row)
	{
		if (!ReferenceEquals(row, Row))
		{
			return; // the card was handed another book while this redraw waited
		}

		_cover.Source = row.Cover;
		_title.Text = row.Title;
		// Slice 698 A3: a right-to-left title and its pill sit at the right edge; the card keeps its left-to-right layout. The title takes its direction from its own text and keeps Start, which is the right edge there.
		_title.FlowDirection = UiFlow.ForText(row.Title);
		_pillHost.HorizontalOptions = row.TitleAlignsEnd ? LayoutOptions.End : LayoutOptions.Start;
		_title.FontFamily = row.TitleFont; // Fredoka or Vazirmatn for this title, then the one bold rule (Slice 648 D item 3): Latin words take the SemiBold face
		DinoFonts.ApplyBold(_title);
		_coverBox.Stroke = row.EdgeBrush; // the warm gold edge of a just-arrived book (Slice 470)
		_coverBox.StrokeThickness = row.EdgeThickness;
		DrawUpdateWords(row);
		ReserveWords();
		_progressLabel = row.IsDownloading ? NewProgress(row) : null;
		_pillHost.Content = (View?)_progressLabel ?? NewPill(row, CardWidth);
		SemanticProperties.SetDescription(this, row.CardDescription);
	}

	/// <summary>Slice 776 part A: the card's pill (or its progress while the book downloads) on its own, for a search result: the same views as under a card, following the row while on screen, so a price, an offer or an owned state changes here at once.</summary>
	public sealed class Pill : ContentView
	{
		private readonly StoreRow _row;

		public Pill(StoreRow row)
		{
			_row = row;
			Draw();
			Loaded += (_, _) =>
			{
				_row.PropertyChanged += OnRowChanged;
				Draw(); // the row may have changed before the view came on screen
			};
			Unloaded += (_, _) => _row.PropertyChanged -= OnRowChanged;
		}

		private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName is nameof(StoreRow.CardDescription))
			{
				Dispatcher.Dispatch(Draw);
			}
		}

		private void Draw() => Content = _row.IsDownloading ? NewProgress(_row) : NewPill(_row, 0);
	}

	private static Label NewProgress(StoreRow row)
	{
		var label = new Label { Text = row.ProgressText, FontSize = ProgressSize, FontAttributes = FontAttributes.Bold, TextColor = ProgressInk, MinimumHeightRequest = PillHeight, VerticalTextAlignment = TextAlignment.Center };
		DinoFonts.ApplyBold(label);
		return label;
	}

	// The pill under a card (boards Main, AllBooksNone, MemberMain): the same rule as the book page's rows (StorePills); a paid book with no price has none.
	private static Border? NewPill(StoreRow row, double cardWidth)
	{
		if (row.Pill == StorePill.None)
		{
			return null;
		}

		(Color fill, Color ink, Color? edge) = row.Pill switch
		{
			StorePill.Free => (Color.FromArgb("#DFF0DA"), Color.FromArgb("#2E7D32"), (Color?)null),
			StorePill.Included => (Color.FromArgb("#FFF0C2"), Color.FromArgb("#6b4a00"), null),
			StorePill.OnYourShelf => (Color.FromArgb("#ECE7FF"), Color.FromArgb("#3f3bc4"), null),
			StorePill.Price when row.PriceLook is { IsOffer: true } => (Colors.White, Ink, OfferEdge),
			_ => (Colors.White, Ink, Color.FromArgb("#e6dcc8")),
		};
		// Review s648d 5: the pill is 22 high at least and grows with its words: a long translation (uk "Входить у підписку", de, ru, fi, fa) wraps to a second line inside the 118 wide card, never cut and never truncated, a price included.
		(double font, double side) = DuoShopRules.PillOf(cardWidth);
		var label = new Label { Text = row.PillText, FontSize = font,FontAttributes = FontAttributes.Bold, TextColor = ink, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap };
		DinoFonts.ApplyBold(label); // boards: pills are 700; SemiBold is the heaviest Fredoka face the app carries
		bool star = row.Pill == StorePill.Included; // the gold star of the Included pill (board MemberMain): 12 px, 7 px in from the edge, 4 px before the word
		View content = row.Pill == StorePill.Price && row.PriceLook is { IsOffer: true } look ? NewOfferPrices(look, font, ink) : label;
		if (star)
		{
			var inside = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 4 }; // a Grid, not a stack: the word gets the width left and wraps
			inside.Add(NewStar(), 0);
			inside.Add(label, 1);
			content = inside;
		}

		return new Border
		{
			MinimumHeightRequest = PillHeight,
			Padding = star ? new Thickness(Math.Min(7, side), 2, side, 2) : new Thickness(side, 2),
			BackgroundColor = fill,
			Stroke = edge ?? Colors.Transparent,
			StrokeThickness = edge is null ? 0 : PillBorder,
			StrokeShape = new RoundRectangle { CornerRadius = PillRadius },
			HorizontalOptions = LayoutOptions.Start,
			Content = content,
			AutomationId = PillId(row.Pill), // the ids the flows have always looked for on a card's pill
		};
	}

	// Board Main, the offer card: the normal price struck through in red, then the price; the "Offer" tag is on the book page only. One label of spans, so the pill measures the whole line (BookPriceView's
	// wrapping FlexLayout measured too narrow inside this pill and cut "$1.99" to "$1.9"). No price breaks inside itself: only the gap may wrap, so a narrow card or large text puts the price on a second line.
	private static View NewOfferPrices(BookPriceLook look, double font, Color ink)
	{
		// Windows draws a span's strike-through as the font's hairline (about 0.6 px at a pill's size), a pale pink row nobody sees (s776c VM check): a bar of our own is drawn there.
		bool drawnByBar = OperatingSystem.IsWindows();
		var text = new FormattedString();
		text.Spans.Add(NewPriceSpan(Unbroken(look.CrossedOut!), font, CrossedInk, drawnByBar ? TextDecorations.None : TextDecorations.Strikethrough));
		text.Spans.Add(NewPriceSpan(" ", font, ink, TextDecorations.None));
		text.Spans.Add(NewPriceSpan(Unbroken(look.Current), font, ink, TextDecorations.None));
		var label = new Label { FormattedText = text, FontSize = font, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap };
		SemanticProperties.SetDescription(label, BookPriceView.SpokenText(look));
		return drawnByBar ? WithStrikeBar(label, look.CrossedOut!, font) : label;
	}

	// A layer over the start of the first line, where the crossed price always is (the label only wraps between the prices). An unseen copy of that price gives the layer its width and height.
	private static Grid WithStrikeBar(Label prices, string crossedOut, double font)
	{
		string words = Unbroken(crossedOut);
		var size = new Label { Text = words, FontFamily = DinoFonts.ForText(words, DinoFonts.Ui), FontSize = font, FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.NoWrap, Opacity = 0 };
		DinoFonts.ApplyBold(size);
		var bar = new ContentView { BackgroundColor = CrossedInk, HeightRequest = StrikeBarHeight, VerticalOptions = LayoutOptions.Center };
		var layer = new Grid { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, InputTransparent = true, Children = { size, bar } };
		AutomationProperties.SetIsInAccessibleTree(size, false); // on the label itself: Windows ignores ExcludedWithChildren (CoveredView)
		return new Grid { VerticalOptions = LayoutOptions.Center, Children = { prices, layer } };
	}

	private static string Unbroken(string price) => price.Replace(' ', '\u00A0');

	// A span does not take the label's font, so each one names its own.
	private static Span NewPriceSpan(string words, double font, Color ink, TextDecorations decorations)
	{
		var span = new Span { Text = words, FontFamily = DinoFonts.ForText(words, DinoFonts.Ui), FontSize = font, FontAttributes = FontAttributes.Bold, TextColor = ink, TextDecorations = decorations };
		DinoFonts.ApplyBold(span);
		return span;
	}

	private static string PillId(StorePill pill) => pill switch
	{
		StorePill.Free => "StoreRowFree",
		StorePill.Included => "StoreRowIncluded",
		StorePill.OnYourShelf => "StoreRowOnShelf",
		_ => "StoreRowPrice",
	};

	private static Microsoft.Maui.Controls.Shapes.Path NewStar() => new()
	{
		Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(StarGlyph)!,
		Fill = new SolidColorBrush(Color.FromArgb("#b37a00")),
		Aspect = Stretch.Uniform,
		WidthRequest = StarSize,
		HeightRequest = StarSize,
		VerticalOptions = LayoutOptions.Center,
	};
}
