using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;

namespace DinoReader;

/// <summary>
/// The tour's layer (Slice 701 part D1, boards i8_T1 to i8_T5, px_T*, pad_T*): the screen dimmed in four rectangles round a hole, an amber ring on the hole's edge, a white pop-up with a pointer and, at T5, the 0:30 chip.
/// The hole is empty on purpose: a tap there reaches the real control under the layer; every other tap is swallowed by the four dim rectangles and the pop-up. Nothing here is sized by a constant of its own: the hole is
/// the target's measured bounds converted into this layer's own coordinates (<see cref="ViewPlace.Of"/>, both views read from their native screen positions), the pop-up's place is <see cref="TourGeometry.Layout"/>.
/// The layer is built down (every part hidden, no input of its own) and shows only after <see cref="Place"/> measured a target, so it can never stand over the screen with no tappable target. It is never hidden
/// as a whole: a hidden view is not laid out, so it would have no size to measure a target into.
/// </summary>
internal sealed partial class TourOverlay : AbsoluteLayout
{
	private const int OverlayZ = 55;
	private const string ScrimFill = "#8C140E28"; // rgba(20,14,40,.55), the boards' dim
	private const string CardShadowFill = "#140E28";
	private const double RingThickness = TourGeometry.HoleGrow;
	private const double CardCorner = 20;
	private const double CardSidePadding = 18;
	private const double CardTopPadding = 16;
	private const double CardSpacing = 6;
	private const double TitleSize = 20;
	private const double BodySize = 15;
	private const double BodyLineHeight = 1.4;
	private const double PointerCorner = 3;

	private readonly BoxView[] _dim = [NewDim(), NewDim(), NewDim(), NewDim()];
	private readonly HoleCorners _corners = new();
	private readonly GraphicsView _cornerView;
	private readonly Border _ring;
	private readonly Border _card;
	private readonly Label _title;
	private readonly Label _body;
	private readonly Label _hint;
	private readonly BoxView _pointer;
	private readonly Border _chip;
	private readonly Label _chipLabel;
	private readonly View[] _parts; // what shows while the layer is up; the chip is T5's own
	private TourStep? _words;
	private string? _announcement; // the words set for the pop-up but not yet read out: a screen reader hears them when the pop-up shows, never before

	public TourOverlay()
	{
		ZIndex = OverlayZ;
		// The layer takes no input of its own, so a tap in the hole or on an empty area reaches the page under it (on iOS an input-taking layout swallows it); its parts keep their own (no cascade).
		CascadeInputTransparent = false;
		InputTransparent = true;
		SafeAreaEdges = SafeAreaEdges.None; // the layer spans the whole window, status bar and home bar included
		FlowDirection = UiFlow.Screen; // never mirrored for Farsi and Arabic (Slice 96)
		HorizontalOptions = LayoutOptions.Fill;
		VerticalOptions = LayoutOptions.Fill;
		_cornerView = new GraphicsView { Drawable = _corners, InputTransparent = true };
		_ring = new Border { AutomationId = "TourRing", Stroke = DinoTokens.Get(DinoTokens.Amber), StrokeThickness = RingThickness, BackgroundColor = Colors.Transparent, InputTransparent = true };
		_title = new Label { AutomationId = "TourTitle", FontSize = TitleSize, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink) };
		_body = new Label { FontSize = BodySize, LineHeight = BodyLineHeight, TextColor = Color.FromArgb("#5a5470") };
		_hint = new Label { FontSize = BodySize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#3f3bc4"), Margin = new Thickness(0, 4, 0, 0) };
		SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
		_card = NewCard();
		_pointer = new BoxView { Color = Colors.White, CornerRadius = PointerCorner, Rotation = 45, InputTransparent = true, WidthRequest = TourGeometry.PointerSize, HeightRequest = TourGeometry.PointerSize };
		_chipLabel = new Label { FontSize = BodySize, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5B57E8"), HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap, FontAutoScalingEnabled = false }; // a picture of the 0:30 on a chip as wide as the real one: a large system text size must not clip it (Slice 750 Q1)
		_chip = new Border { AutomationId = "TourChip", Stroke = DinoTokens.Get(DinoTokens.Amber), StrokeThickness = RingThickness, BackgroundColor = Colors.White, InputTransparent = true, IsVisible = false, Padding = 0, Content = _chipLabel };
		_parts = [.. _dim, _cornerView, _ring, _card, _pointer];
		foreach (View part in _parts)
		{
			Add(part);
		}

		Add(_chip);
		SetShown(false);
	}

	/// <summary>True when the layer is in a page and has a native side, so a measure of it means something.</summary>
	public bool IsReady => Parent is not null && Handler is not null && Width > 0 && Height > 0;

	/// <summary>True while the layer is on screen with a ring (placed once and not hidden since).</summary>
	public bool IsUp => _ring.IsVisible;

	private static BoxView NewDim()
	{
		var dim = new BoxView { Color = Color.FromArgb(ScrimFill) };
		AutomationProperties.SetIsInAccessibleTree(dim, false); // a screen reader goes to the pop-up and the real control, never to the dimming
		Taps.AddLanguageTap(dim, () => Task.CompletedTask); // swallows the tap: an unclickable view lets it through to the page under (and it is no grown-up tap, no count)
		return dim;
	}

	private Border NewCard()
	{
		var card = new Border
		{
			AutomationId = "TourCard",
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			Padding = new Thickness(CardSidePadding, CardTopPadding),
			StrokeShape = new RoundRectangle { CornerRadius = CardCorner },
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(CardShadowFill)), Opacity = 0.3f, Radius = 30, Offset = new Point(0, 10) },
			Content = new VerticalStackLayout { Spacing = CardSpacing, Children = { _title, _body, _hint } },
		};
		Taps.AddLanguageTap(card, () => Task.CompletedTask);
		return card;
	}

	/// <summary>
	/// Puts the layer where <paramref name="target"/> is now and shows it. False (the layer stays hidden, or is hidden now) when the target cannot be measured or the layer has no native side yet; the caller then leaves
	/// no layer up. <paramref name="chip"/> is the real lock chip, which T5 draws the 0:30 over.
	/// </summary>
	public bool Place(TourStep step, View target, View? chip)
	{
		if (!IsReady || ViewPlace.Of(target, this) is not { } corner || target.Width <= 0 || target.Height <= 0)
		{
			return Hide();
		}

		TourRect? visible = TourGeometry.Visible(new TourRect(corner.X, corner.Y, target.Width, target.Height), Width, Height);
		if (visible is not { } rect)
		{
			return Hide();
		}

		rect = step == TourStep.BookMenu ? RoundTheFace(rect, target) : rect;

		TourStage stage = Dress(step); // Slice 701 part E: Windows and an open foldable have their own card and places (TourOverlay.Wide.cs)
		SetWords(step);
		double cardWidth = TourWideLayout.CardWidth(stage, rect);
		_card.MaximumHeightRequest = double.PositiveInfinity;
		_card.WidthRequest = cardWidth;
		_card.IsVisible = true; // a hidden view measures 0; with no layout found below it is hidden again in this same pass
		double cardHeight = _card.Measure(cardWidth, double.PositiveInfinity).Height; // the words at this width and text size; re-measured at every placement, so a text size change follows
		TourLayout? layout = TourWideLayout.Layout(stage, rect, FitRows(stage, cardWidth, cardHeight));
		if (layout is null)
		{
			return Hide();
		}

		_hasPointer = layout.Side != TourSide.Across;
		SetShown(true);
		Apply(layout, cardWidth);
		PlaceChip(step, chip);
		AnnounceShown();
		LogPlaced(stage, layout);
		return true;
	}

	// T2's target is the ⋮'s white circle, which sits off-centre in its tap area (its parent): the ring is centred on the circle and fills the tap area around it.
	private TourRect RoundTheFace(TourRect face, View target) =>
		target.Parent is View area && ViewPlace.Of(area, this) is { } at ? TourGeometry.CentredWithin(face, new TourRect(at.X, at.Y, area.Width, area.Height)) : face;

	/// <summary>Takes the layer's parts off the screen (the layer stays laid out); always false, so a caller can <c>return Hide()</c>.</summary>
	public bool Hide()
	{
		if (IsUp || _announcement is not null)
		{
			_words = null; // the pop-up is read out again the next time it comes up
		}

		_announcement = null;

		SetShown(false);
		return false;
	}

	private void SetShown(bool shown)
	{
		foreach (View part in _parts)
		{
			part.IsVisible = shown && (_hasPointer || !ReferenceEquals(part, _pointer));
		}

		if (!shown)
		{
			_chip.IsVisible = false;
		}
	}

	private void Apply(TourLayout layout, double cardWidth)
	{
		TourRect hole = layout.Hole;
		SetBounds(_dim[0], 0, 0, Width, hole.Y);
		SetBounds(_dim[1], 0, hole.Bottom, Width, Height - hole.Bottom);
		SetBounds(_dim[2], 0, hole.Y, hole.X, hole.Height);
		SetBounds(_dim[3], hole.Right, hole.Y, Width - hole.Right, hole.Height);
		SetBounds(_cornerView, hole.X, hole.Y, hole.Width, hole.Height);
		_corners.Radius = (float)layout.HoleRadius;
		_cornerView.Invalidate();
		_ring.StrokeShape = new RoundRectangle { CornerRadius = layout.HoleRadius };
		SetBounds(_ring, hole.X, hole.Y, hole.Width, hole.Height);
		_card.MaximumHeightRequest = layout.CardMaxHeight;
		_card.WidthRequest = cardWidth;
		SetBounds(_card, layout.Card.X, layout.Card.Y, cardWidth, layout.Card.Height);
		double edgeY = layout.PointerY ?? (layout.Side == TourSide.Below ? layout.Card.Y : layout.Card.Bottom);
		SetBounds(_pointer, layout.PointerX - (TourGeometry.PointerSize / 2), edgeY - (TourGeometry.PointerSize / 2), TourGeometry.PointerSize, TourGeometry.PointerSize);
	}

	private static void SetBounds(View view, double x, double y, double width, double height) =>
		SetLayoutBounds(view, new Rect(x, y, Math.Max(0, width), Math.Max(0, height)));

	// T5 shows the 0:30 over the real chip, centred on it and as wide (TourGeometry.ChipOver); no chip on screen, none drawn.
	private void PlaceChip(TourStep step, View? chip)
	{
		_chip.IsVisible = false;
		if (step != TourStep.Lock || chip is not { IsVisible: true, Width: > 0, Height: > 0 } || ViewPlace.Of(chip, this) is not { } at)
		{
			return;
		}

		_chipLabel.Text = TextOfSeconds(LockClock.DefaultSeconds);
		TourRect over = TourGeometry.ChipOver(new TourRect(at.X, at.Y, chip.Width, chip.Height));
		SetBounds(_chip, over.X, over.Y, over.Width, over.Height);
		_chip.StrokeShape = new RoundRectangle { CornerRadius = over.Height / 2 };
		SemanticProperties.SetDescription(_chip, AppResources.Format(AppResources.Tour_ChipLocksIn, LockClock.DefaultSeconds));
		_chip.IsVisible = true;
	}

	/// <summary>The time as the chip draws it: 0:30.</summary>
	internal static string TextOfSeconds(int seconds) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");

	// The pop-up's words follow the step (and the app language); set only when the step changed or the language did.
	private void SetWords(TourStep step)
	{
		(string title, string body, string? hint) = _look == TourLook.Paired ? PairedWordsOf(step) : WordsOf(step);
		if (_words == step && _title.Text == title && _body.Text == body && _hint.Text == (hint ?? string.Empty)) // the hint too: at T1 only the wide card has one, so a fold or an unfold changes nothing else
		{
			return;
		}

		_words = step;
		_title.Text = title;
		_body.Text = body;
		_hint.Text = hint ?? string.Empty;
		_hint.IsVisible = hint is not null;
		_title.FlowDirection = UiFlow.ForText(title);
		_body.FlowDirection = UiFlow.ForText(body);
		_hint.FlowDirection = UiFlow.ForText(hint ?? string.Empty);
		_announcement = hint is null ? $"{title}. {body}" : $"{title}. {body}. {hint}"; // read out by Place once the pop-up is really shown (Slice 750 Q1)
	}

	private void AnnounceShown()
	{
		if (_announcement is { } words)
		{
			_announcement = null;
			SemanticScreenReader.Announce(words);
		}
	}

	internal static (string Title, string Body, string? Hint) WordsOf(TourStep step) => step switch
	{
		TourStep.FreeBook => (AppResources.Tour_T1_Title, AppResources.Tour_T1_Body, null),
		TourStep.BookMenu => (AppResources.Tour_T2_Title, AppResources.Tour_T2_Body, null),
		TourStep.Playlists => (AppResources.Playlists_Title, AppResources.Tour_T3_Body, AppResources.Tour_T3_Hint),
		TourStep.Settings => (AppResources.Settings_Title, AppResources.Tour_T4_Body, AppResources.Tour_T4_Hint),
		_ => (AppResources.Tour_T5_Title, AppResources.Tour_T5_Body, AppResources.Tour_T5_Hint),
	};

	// The dim that the four rectangles leave at the hole's rounded corners: the area between the hole's rectangle and its rounded shape.
	private sealed class HoleCorners : IDrawable
	{
		public float Radius { get; set; }

		public void Draw(ICanvas canvas, RectF dirtyRect)
		{
			var path = new PathF();
			path.AppendRectangle(0, 0, dirtyRect.Width, dirtyRect.Height);
			path.AppendRoundedRectangle(0, 0, dirtyRect.Width, dirtyRect.Height, Radius);
			canvas.FillColor = Color.FromArgb(ScrimFill);
			canvas.FillPath(path, WindingMode.EvenOdd);
		}
	}
}
