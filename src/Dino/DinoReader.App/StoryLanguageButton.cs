using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;

namespace DinoReader;

/// <summary>
/// A country flag in a circle (Slice 173, mock frames 79 and 88): drawn, not a picture, so nothing is bundled and it is sharp at any size. One flag per
/// language, named by <see cref="StoryLanguages.FlagOf"/>. The flags are simplified (stripes, crosses, discs); an unknown country draws a plain grey disc.
/// </summary>
public sealed class FlagView : GraphicsView
{
	private readonly FlagDrawable _drawable = new();

	public FlagView()
	{
		Drawable = _drawable;
		InputTransparent = true;
	}

	/// <summary>The flag's country code ("GB", "IR", ...).</summary>
	public string Country
	{
		get => _drawable.Country;
		set
		{
			_drawable.Country = value;
			Invalidate();
		}
	}
}

/// <summary>
/// A <see cref="FlagView"/> in a round ring, the one drawing every flag on screen shares (Slice 286): the language button, the language menu rows, the record page's header and the
/// "Record in" cards. The ring is drawn inside <paramref name="size"/>.
/// </summary>
public sealed class FlagRing : Border
{
	private readonly FlagView _flag;

	public FlagRing(string language, double size, double ringThickness, Color ring)
	{
		WidthRequest = size;
		HeightRequest = size;
		Stroke = ring;
		StrokeThickness = ringThickness;
		StrokeShape = new Ellipse();
		BackgroundColor = Colors.Transparent;
		VerticalOptions = LayoutOptions.Center;
		HorizontalOptions = LayoutOptions.Start;
		Content = _flag = new FlagView { Country = StoryLanguages.FlagOf(language), WidthRequest = size, HeightRequest = size };
	}

	/// <summary>Shows another language's flag in the same ring (a ring that stays on screen is never replaced: a late-added one can stay unmeasured).</summary>
	public void SetLanguage(string language) => _flag.Country = StoryLanguages.FlagOf(language);
}

internal sealed class FlagDrawable : IDrawable
{
	public string Country { get; set; } = string.Empty;

	public void Draw(ICanvas canvas, RectF rect)
	{
		float size = Math.Min(rect.Width, rect.Height);
		var disc = new PathF();
		disc.AppendCircle(rect.Center.X, rect.Center.Y, size / 2);
		canvas.ClipPath(disc);
		var square = new RectF(rect.Center.X - size / 2, rect.Center.Y - size / 2, size, size);
		DrawCountry(canvas, square);
	}

	private void DrawCountry(ICanvas canvas, RectF r)
	{
		switch (Country)
		{
			case "GB": UnionJack(canvas, r); break;
			case "IR": Stripes(canvas, r, true, "#239F40", "#FFFFFF", "#DA0000"); break;
			case "DE": Stripes(canvas, r, true, "#000000", "#DD0000", "#FFCE00"); break;
			case "ES": Spain(canvas, r); break;
			case "FR": Stripes(canvas, r, false, "#0055A4", "#FFFFFF", "#EF4135"); break;
			case "PT": Portugal(canvas, r); break;
			case "CN": China(canvas, r); break;
			case "SA": Saudi(canvas, r); break;
			case "RU": Stripes(canvas, r, true, "#FFFFFF", "#0039A6", "#D52B1E"); break;
			case "JP": Japan(canvas, r); break;
			case "DK": NordicCross(canvas, r, "#C8102E", "#FFFFFF", null); break;
			case "FI": NordicCross(canvas, r, "#FFFFFF", "#003580", null); break;
			case "SE": NordicCross(canvas, r, "#006AA7", "#FECC00", null); break;
			case "NO": NordicCross(canvas, r, "#BA0C2F", "#FFFFFF", "#00205B"); break;
			case "IT": Stripes(canvas, r, false, "#009246", "#FFFFFF", "#CE2B37"); break;
			case "PL": Poland(canvas, r); break;
			case "RO": Stripes(canvas, r, false, "#002B7F", "#FCD116", "#CE1126"); break;
			case "NL": Stripes(canvas, r, true, "#AE1C28", "#FFFFFF", "#21468B"); break;
			case "UA": Part(canvas, r, "#0057B7", 0, 0, 1, 0.5f); Part(canvas, r, "#FFD700", 0, 0.5f, 1, 0.5f); break;
			case "KR": Korea(canvas, r); break;
			case "TR": Turkey(canvas, r); break;
			case "IN": India(canvas, r); break;
			default: Fill(canvas, r, "#C9C3D6"); break;
		}
	}

	private static void Fill(ICanvas canvas, RectF r, string color)
	{
		canvas.FillColor = Color.FromArgb(color);
		canvas.FillRectangle(r);
	}

	private static void Part(ICanvas canvas, RectF r, string color, float x, float y, float w, float h)
	{
		canvas.FillColor = Color.FromArgb(color);
		canvas.FillRectangle(r.X + x * r.Width, r.Y + y * r.Height, w * r.Width, h * r.Height);
	}

	private static void Disc(ICanvas canvas, RectF r, string color, float x, float y, float radius)
	{
		canvas.FillColor = Color.FromArgb(color);
		canvas.FillCircle(r.X + x * r.Width, r.Y + y * r.Height, radius * r.Width);
	}

	private static void Stripes(ICanvas canvas, RectF r, bool horizontal, string a, string b, string c)
	{
		string[] colors = [a, b, c];
		for (int i = 0; i < colors.Length; i++)
		{
			float at = i / 3f;
			Part(canvas, r, colors[i], horizontal ? 0 : at, horizontal ? at : 0, horizontal ? 1 : 1 / 3f, horizontal ? 1 / 3f : 1);
		}
	}

	private static void Poland(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#FFFFFF");
		Part(canvas, r, "#DC143C", 0, 0.5f, 1, 0.5f);
	}

	// The taegeuk (red over blue, its S made of two small discs) and the four corner trigrams as three bars each.
	private static void Korea(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#FFFFFF");
		const float Radius = 0.2f;
		Disc(canvas, r, "#CD2E3A", 0.5f, 0.5f, Radius);
		var lower = new PathF();
		float cx = r.X + 0.5f * r.Width;
		float cy = r.Y + 0.5f * r.Height;
		lower.MoveTo(cx + Radius * r.Width, cy);
		const int Steps = 24;
		for (int i = 1; i <= Steps; i++)
		{
			double angle = i * Math.PI / Steps;
			lower.LineTo(cx + (float)Math.Cos(angle) * Radius * r.Width, cy + (float)Math.Sin(angle) * Radius * r.Width);
		}

		lower.Close();
		canvas.FillColor = Color.FromArgb("#0047A0");
		canvas.FillPath(lower);
		Disc(canvas, r, "#CD2E3A", 0.5f - Radius / 2, 0.5f, Radius / 2);
		Disc(canvas, r, "#0047A0", 0.5f + Radius / 2, 0.5f, Radius / 2);
		foreach ((float x, float y) in new[] { (0.08f, 0.14f), (0.74f, 0.14f), (0.08f, 0.68f), (0.74f, 0.68f) })
		{
			for (int bar = 0; bar < 3; bar++)
			{
				Part(canvas, r, "#000000", x, y + bar * 0.07f, 0.18f, 0.04f);
			}
		}
	}

	private static void Turkey(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#E30A17");
		Disc(canvas, r, "#FFFFFF", 0.38f, 0.5f, 0.24f);
		Disc(canvas, r, "#E30A17", 0.44f, 0.5f, 0.19f);
		canvas.FillColor = Colors.White;
		canvas.FillPath(Star(r, 0.68f, 0.5f, 0.13f));
	}

	// Saffron, white and green, with the blue wheel as a ring and eight spokes (the real one has 24, too fine at this size).
	private static void India(ICanvas canvas, RectF r)
	{
		Stripes(canvas, r, true, "#FF9933", "#FFFFFF", "#138808");
		float cx = r.X + 0.5f * r.Width;
		float cy = r.Y + 0.5f * r.Height;
		float radius = 0.13f * r.Width;
		canvas.StrokeColor = Color.FromArgb("#000080");
		canvas.StrokeSize = 0.025f * r.Width;
		canvas.DrawCircle(cx, cy, radius);
		const int Lines = 4;
		for (int i = 0; i < Lines; i++)
		{
			double angle = i * Math.PI / Lines;
			float dx = (float)Math.Cos(angle) * radius;
			float dy = (float)Math.Sin(angle) * radius;
			canvas.DrawLine(cx - dx, cy - dy, cx + dx, cy + dy);
		}
	}

	private static void Spain(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#AA151B");
		Part(canvas, r, "#F1BF00", 0, 0.25f, 1, 0.5f);
	}

	private static void Portugal(ICanvas canvas, RectF r)
	{
		Part(canvas, r, "#006600", 0, 0, 0.4f, 1);
		Part(canvas, r, "#FF0000", 0.4f, 0, 0.6f, 1);
		Disc(canvas, r, "#FFE000", 0.4f, 0.5f, 0.14f);
	}

	private static void Japan(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#FFFFFF");
		Disc(canvas, r, "#BC002D", 0.5f, 0.5f, 0.3f);
	}

	private static void Saudi(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#006C35");
		Part(canvas, r, "#FFFFFF", 0.2f, 0.62f, 0.6f, 0.07f);
		Part(canvas, r, "#FFFFFF", 0.3f, 0.38f, 0.4f, 0.1f);
	}

	private static void China(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#DE2910");
		canvas.FillColor = Color.FromArgb("#FFDE00");
		canvas.FillPath(Star(r, 0.3f, 0.3f, 0.2f));
	}

	/// <summary>A five-pointed star pointing up; centre and outer radius are fractions of <paramref name="r"/>.</summary>
	private static PathF Star(RectF r, float x, float y, float outer)
	{
		var star = new PathF();
		const int Points = 5;
		const float InnerRatio = 0.4f;
		float cx = r.X + x * r.Width;
		float cy = r.Y + y * r.Height;
		for (int i = 0; i < Points * 2; i++)
		{
			double angle = -Math.PI / 2 + i * Math.PI / Points;
			float radius = (i % 2 == 0 ? outer : outer * InnerRatio) * r.Width;
			var point = new PointF(cx + (float)Math.Cos(angle) * radius, cy + (float)Math.Sin(angle) * radius);
			if (i == 0)
			{
				star.MoveTo(point);
			}
			else
			{
				star.LineTo(point);
			}
		}

		star.Close();
		return star;
	}

	private static void NordicCross(ICanvas canvas, RectF r, string ground, string cross, string? inner)
	{
		Fill(canvas, r, ground);
		Part(canvas, r, cross, 0.28f, 0, inner is null ? 0.16f : 0.24f, 1);
		Part(canvas, r, cross, 0, 0.42f, 1, inner is null ? 0.16f : 0.24f);
		if (inner is not null)
		{
			Part(canvas, r, inner, 0.325f, 0, 0.12f, 1);
			Part(canvas, r, inner, 0, 0.48f, 1, 0.12f);
		}
	}

	private static void UnionJack(ICanvas canvas, RectF r)
	{
		Fill(canvas, r, "#012169");
		canvas.StrokeLineCap = LineCap.Butt;
		canvas.StrokeColor = Colors.White;
		canvas.StrokeSize = r.Width * 0.2f;
		Diagonals(canvas, r);
		canvas.StrokeColor = Color.FromArgb("#C8102E");
		canvas.StrokeSize = r.Width * 0.07f;
		Diagonals(canvas, r);
		Part(canvas, r, "#FFFFFF", 0.38f, 0, 0.24f, 1);
		Part(canvas, r, "#FFFFFF", 0, 0.38f, 1, 0.24f);
		Part(canvas, r, "#C8102E", 0.44f, 0, 0.12f, 1);
		Part(canvas, r, "#C8102E", 0, 0.44f, 1, 0.12f);
	}

	private static void Diagonals(ICanvas canvas, RectF r)
	{
		canvas.DrawLine(r.Left, r.Top, r.Right, r.Bottom);
		canvas.DrawLine(r.Right, r.Top, r.Left, r.Bottom);
	}
}

/// <summary>
/// The kid's story-language button (Slice 173, mock frames 79 and 88): the current language's flag and a small chevron on a quiet fill, 46 to 48 dp high.
/// It shows only when there are two or three story languages. Screen readers say "Story language: English".
/// </summary>
public sealed class StoryLanguageButton : Border
{
	private const double FlagSize = 34;
	private const double ChevronSize = 12;
	private const double PillChevronSize = 14;
	private const double Corner = 16;
	private const float ChipAlpha = 0.92f;
	private const double RoundRingWidth = 1.5;
	private const double RoundRingAlpha = 0.15;
	private const double ChevronStroke = 1.8;
	// Slice 750 S2: mock F (2026-12-25 Duo outer shelf, OptF.dc.html) draws the closed Duo's pill with a ring of rgba(43,37,64,.12) and a chevron stroked 2.4 on its 24 grid; the other buttons keep their own.
	private const double PillRingAlpha = 0.12;
	private const double PillChevronStroke = 2.4;
	private const double ShopHeight = 44;
	private const double ShopFlag = 30;
	private const double ShopFillAlpha = 0.07;

	private readonly FlagView _flag = new() { WidthRequest = FlagSize, HeightRequest = FlagSize };
	private readonly IconView _chevron = new() { Kind = IconKind.ChevronDown, Size = ChevronSize, StrokeWidth = ChevronStroke, VerticalOptions = LayoutOptions.Center };
	private string _language = UiLanguage.English;
	private Color _idle = Colors.Transparent;
	private Color _idleChevron = Colors.Gray;
	private bool _open;

	public StoryLanguageButton(double height, Func<Task> tapped)
	{
		HeightRequest = height;
		StrokeThickness = 0;
		Padding = new Thickness(6, 0, 10, 0);
		VerticalOptions = LayoutOptions.Center;
		StrokeShape = new RoundRectangle { CornerRadius = Corner };
		_ring = new Border
		{
			WidthRequest = FlagSize,
			HeightRequest = FlagSize,
			Stroke = Colors.White,
			StrokeThickness = 2,
			StrokeShape = new Ellipse(),
			Content = _flag,
			VerticalOptions = LayoutOptions.Center,
		};
		Content = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { _ring, _chevron } };
		Taps.AddLanguageTap(this, tapped); // the owner's handler counts it (ReadingPage.OnLanguageTappedAsync); never a grown-up tap (Slice 418 decision 13)
		Colour(DinoTokens.Get(DinoTokens.ControlFill), DinoTokens.Get(DinoTokens.Muted));
	}

	private readonly Border _ring;

	/// <summary>
	/// The kids' shelf's button of the 2026-11-08 design (Slice 325 part C, frames K1-K4, KL1, KT1, KW1): a flag on a round 7% ink fill, <paramref name="diameter"/> across, the flag
	/// <paramref name="flag"/> wide in a 1.5 dp ring, no chevron. The ring is 15% ink. The list it opens is unchanged.
	/// </summary>
	public void SetRound(double diameter, double flag)
	{
		WidthRequest = diameter;
		HeightRequest = diameter;
		Padding = new Thickness(0);
		HorizontalOptions = LayoutOptions.Center;
		StrokeShape = new Ellipse();
		_chevron.IsVisible = false;
		SetShelfRing(flag);
	}

	/// <summary>
	/// The closed iPhone Duo's shelf button (Slice 714, mock F): a pill <paramref name="width"/> wide and <paramref name="height"/> tall on the same quiet fill, the flag <paramref name="flag"/> wide
	/// in its 1.5 dp ring, then the chevron. The list it opens is unchanged.
	/// </summary>
	public void SetPill(double width, double height, double flag)
	{
		WidthRequest = width;
		HeightRequest = height;
		Padding = new Thickness(6, 0, 10, 0);
		HorizontalOptions = LayoutOptions.Center;
		StrokeShape = new RoundRectangle { CornerRadius = height / 2 };
		_chevron.IsVisible = true;
		_chevron.Size = PillChevronSize;
		_chevron.StrokeWidth = PillChevronStroke;
		SetShelfRing(flag, PillRingAlpha);
	}

	/// <summary>
	/// The shop's button (Slice 698 B1, boards 1 and 5): 44 high, radius 22, padding 0 10 0 6, a 30 dp flag in its 1.5 dp ring, a 14 dp chevron, on a 7% ink fill, as wide as its content, at the right of the header.
	/// </summary>
	public void SetShop()
	{
		HeightRequest = ShopHeight;
		WidthRequest = -1; // as wide as its content: the shelf's round or pill width must not stay
		Padding = new Thickness(6, 0, 10, 0);
		HorizontalOptions = LayoutOptions.End;
		StrokeShape = new RoundRectangle { CornerRadius = ShopHeight / 2 };
		_chevron.IsVisible = true;
		_chevron.Size = PillChevronSize;
		_chevron.StrokeWidth = ChevronStroke;
		SetShelfRing(ShopFlag, RoundRingAlpha);
		Colour(Color.FromRgba(43 / 255.0, 37 / 255.0, 64 / 255.0, ShopFillAlpha), DinoTokens.Get(DinoTokens.Muted));
	}

	private void SetShelfRing(double flag, double ringAlpha = RoundRingAlpha)
	{
		_ring.WidthRequest = flag;
		_ring.HeightRequest = flag;
		_ring.StrokeThickness = RoundRingWidth;
		_ring.Stroke = Color.FromRgba(43 / 255.0, 37 / 255.0, 64 / 255.0, ringAlpha);
		_ring.HorizontalOptions = LayoutOptions.Center;
		_flag.WidthRequest = flag;
		_flag.HeightRequest = flag;
	}

	/// <summary>Shows <paramref name="language"/>'s flag and names it for screen readers.</summary>
	public void SetLanguage(string language)
	{
		_language = UiLanguage.Resolve(language);
		_flag.Country = StoryLanguages.FlagOf(_language);
		string label = AppResources.Format(AppResources.StoryLanguages_ButtonLabel, LanguageNames.NativeName(_language));
		SemanticProperties.SetDescription(this, label);
		ToolTipProperties.SetText(this, label);
	}

	/// <summary>The quiet fill and chevron colour; the brand colour shows while the list is open.</summary>
	public void Colour(Color fill, Color chevron)
	{
		_idle = fill;
		_idleChevron = chevron;
		SetOpen(_open);
	}

	/// <summary>Brand-coloured while the list is open (mock 88).</summary>
	public void SetOpen(bool open)
	{
		_open = open;
		BackgroundColor = open ? DinoTokens.Get(DinoTokens.Brand) : _idle;
		_chevron.Color = open ? Colors.White : _idleChevron;
	}

	/// <summary>On a picture (the sideways layouts) the button sits on the same white chip as the back button.</summary>
	public void SetOnPicture(bool onPicture, Color chip)
	{
		Shadow = onPicture ? new Shadow { Brush = Brush.Black, Opacity = 0.18f, Radius = 6, Offset = new Point(0, 2) } : null!;
		if (onPicture)
		{
			_idle = chip.WithAlpha(ChipAlpha);
			SetOpen(_open);
		}
	}
}

/// <summary>
/// The list the language button opens (Slice 173, mock frame 88): one 56 px row per story language with its flag and its name in its own script, the current one
/// tinted. A tap outside, or back, closes it without a pick. It is an overlay on the host page's own root grid (not a modal), so its card shares the page's coordinates and sits right under the button on every platform.
/// </summary>
public sealed class StoryLanguageMenu : Grid, IPageOverlay
{
	private const int OverlayZ = 50;
	private const double CardWidth = 200;
	private const double ShopCardWidth = 230; // Slice 698 B1 (board 2): the shop's and the preview's list is wider, with a tick at the current row
	private const double TickSize = 18;
	private const double TickStroke = 3;
	private static readonly Color TickColour = Color.FromArgb("#5B57E8");
	private const double RowHeight = 56;
	private const double RowFlag = 38;
	private const double CardCorner = 20;

	private readonly TaskCompletionSource<string?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private bool _closing;

	private bool _shop;

	private StoryLanguageMenu(IReadOnlyList<string> languages, string current, Thickness anchor, bool shop)
	{
		_shop = shop;
		BackgroundColor = DinoTokens.Get(DinoTokens.Scrim);
		ZIndex = OverlayZ;
		FlowDirection = UiFlow.Screen;
		Taps.AddLanguageTap(this, () => CloseAsync(null), UiControls.Dismiss); // never a grown-up tap (Slice 418 decision 13)
		Add(Card(languages, current, anchor));
	}

	private Border Card(IReadOnlyList<string> languages, string current, Thickness anchor)
	{
		var rows = new VerticalStackLayout { Spacing = 4 };
		foreach (string language in languages)
		{
			rows.Children.Add(Row(language, language == current));
		}

		var card = new Border
		{
			WidthRequest = _shop ? ShopCardWidth : CardWidth,
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			Padding = 8,
			Margin = anchor,
			HorizontalOptions = LayoutOptions.End,
			VerticalOptions = LayoutOptions.Start,
			StrokeShape = new RoundRectangle { CornerRadius = CardCorner },
			Shadow = new Shadow { Brush = Brush.Black, Opacity = 0.28f, Radius = 18, Offset = new Point(0, 8) },
			Content = rows,
		};
		Taps.AddLanguageTap(card, () => Task.CompletedTask); // a tap on the card itself is not "outside"; swallows the tap so the scrim under it does not see it
		return card;
	}

	private View Row(string language, bool selected)
	{
		bool rtl = DinoFonts.IsRightToLeft(language);
		var flag = new Border
		{
			WidthRequest = RowFlag,
			HeightRequest = RowFlag,
			Stroke = Colors.White,
			StrokeThickness = 2,
			StrokeShape = new Ellipse(),
			VerticalOptions = LayoutOptions.Center,
			Content = new FlagView { Country = StoryLanguages.FlagOf(language), WidthRequest = RowFlag, HeightRequest = RowFlag },
		};
		var name = new Label
		{
			Text = LanguageNames.NativeName(language),
			FontSize = 16,
			FontAttributes = FontAttributes.Bold,
			FontFamily = DinoFonts.ForText(LanguageNames.NativeName(language), DinoFonts.Ui),
			TextColor = DinoTokens.Get(DinoTokens.Ink),
			VerticalOptions = LayoutOptions.Center,
			FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
		};
		var row = new Border
		{
			HeightRequest = RowHeight,
			Padding = new Thickness(10, 0),
			StrokeThickness = 0,
			BackgroundColor = selected ? DinoTokens.Get(DinoTokens.SelectedRow) : Colors.Transparent,
			StrokeShape = new RoundRectangle { CornerRadius = 14 },
			Content = RowContent(flag, name, _shop && selected),
		};
		SemanticProperties.SetDescription(row, AppResources.Format(AppResources.StoryLanguages_ButtonLabel, LanguageNames.NativeName(language)));
		Taps.AddLanguageTap(row, () => CloseAsync(language), UiControls.Pick); // never a grown-up tap (Slice 418 decision 13)
		return row;
	}

	// The shop's current row ends with the board's tick; the shelf's and the reading page's rows stay as they were.
	private static View RowContent(View flag, View name, bool tick)
	{
		var content = new HorizontalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center, Children = { flag, name } };
		if (!tick)
		{
			return content;
		}

		var mark = new IconView { Kind = IconKind.Check, Size = TickSize, StrokeWidth = TickStroke, Color = TickColour, VerticalOptions = LayoutOptions.Center };
		var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, VerticalOptions = LayoutOptions.Center };
		grid.Add(content, 0, 0);
		grid.Add(mark, 1, 0);
		return grid;
	}

	private Task CloseAsync(string? language)
	{
		if (!_closing)
		{
			_closing = true;
			(Parent as Grid)?.Children.Remove(this);
			_result.TrySetResult(language);
		}

		return Task.CompletedTask;
	}

	/// <summary>True while a reading-language list is open over <paramref name="host"/>.</summary>
	public static bool IsOpenIn(Grid host) => host.Children.OfType<StoryLanguageMenu>().Any();

	/// <summary>Closes the list open over <paramref name="host"/> without a pick (hardware Back); false when none is open.</summary>
	public static bool DismissOpen(Grid host)
	{
		if (host.Children.OfType<StoryLanguageMenu>().FirstOrDefault() is not { } menu)
		{
			return false;
		}

		_ = menu.CloseAsync(null);
		return true;
	}

	/// <summary>The card's margin that puts its top right corner just under <paramref name="button"/>, <paramref name="gap"/> below it, in <paramref name="host"/>'s coordinates.</summary>
	public static Thickness BelowButton(Grid host, VisualElement button, double gap)
	{
		double x = 0;
		double y = 0;
		for (Element? element = button; element is VisualElement view && !ReferenceEquals(view, host); element = element.Parent)
		{
			x += view.X;
			y += view.Y;
		}

		double right = Math.Max(0, host.Width - (x + button.Width));
		return new Thickness(0, y + button.Height + gap, right, 0);
	}

	/// <summary>
	/// Shows the list over <paramref name="host"/> (the page's root grid) under <paramref name="button"/> and returns the language the child tapped, or null when it was
	/// closed without a pick.
	/// </summary>
	public static Task<string?> PickAsync(Grid host, VisualElement button, IReadOnlyList<string> languages, string current, double gap, bool shop = false)
	{
		var menu = new StoryLanguageMenu(languages, current, BelowButton(host, button, gap), shop);
		SetRowSpan(menu, Math.Max(1, host.RowDefinitions.Count));
		SetColumnSpan(menu, Math.Max(1, host.ColumnDefinitions.Count));
		host.Children.Add(menu);
		return menu._result.Task;
	}
}
