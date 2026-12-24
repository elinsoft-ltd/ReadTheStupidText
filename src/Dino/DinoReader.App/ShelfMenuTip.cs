using System.Diagnostics;
using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// The one-time tip over the unlocked shelf (Slice 618, decisions 2 to 6): the shelf is dimmed, the first book's menu button is ringed in amber and a pop-up with a pointer says
/// "See what you can do on a story". "Got it", a tap on the dimmed shelf, Back and Escape all close it and all count as shown. It is an overlay on the page's own root grid (like
/// <see cref="StoryLanguageMenu"/>), so its ring and pointer share the page's coordinates on every platform. While it is open the lock's clock is held.
/// </summary>
internal sealed class ShelfMenuTip : Grid, IPageOverlay
{
	private const int OverlayZ = 55;
	private const double TapArea = 48;
	// Sizes and colours are the mock's (docs/design/dino-reader/2026-12-10-playlists/project/ShelfTip.dc.html, screen 12, drawn at 390 x 844). The button's own sizes come from the shelf (ShelfTileSizes, Slice 714).
	private const double RingThickness = 4; // the amber band hugs the circle: 42 round the 34 one
	private const double CardMargin = 24;
	private const double WideHostWidth = 600; // the app's bar-to-rail width; under it the card fills the shelf less the side margins
	private const double WideCardWidth = 342; // the mock's card width, kept on wider windows (the mock draws only the phone)
	private const double CardGap = 14; // under the ring, so the card starts 35 dp below the button's centre
	private const double PointerSize = 24;
	private const double PointerCorner = 4;
	private const double PointerFromCardLeft = 138; // the pointer's centre, from the card's left edge
	private const double CardCorner = 22;
	private const double CardPadding = 20;
	private const double CardSpacing = 10;
	private const double TitleSize = 21;
	private const double BodySize = 15;
	private const double BodyLineHeight = 1.45;
	private const double GotItSize = 16;
	private const double GotItHeight = 48;
	private const double GotItPadding = 26;
	private const double CardEdge = 12; // the least room kept between the card and the host's top and bottom
	private const double MinTextHeight = 60; // the least height of the scrolling words before the card moves up instead
	private const double CardChromeHeight = 2 * CardPadding + CardSpacing + GotItHeight; // the card without its words
	private const string MenuGlyph = "⋮"; // drawn bold in Brand inside the body, as in the mock
	private const string ScrimFill = "#80140E28"; // rgba(20,14,40,.5)
	private const string CardShadowFill = "#140E28";
	private const float CardShadowOpacity = 0.3f;
	private const float CardShadowRadius = 30;
	private const double CardShadowOffset = 10;

	private const int FollowIntervalMilliseconds = 150;
	private const int ReplaceDelayMilliseconds = 250; // the list lays out after the host's size changed; the ring follows once it has

	private readonly Button _gotIt;
	private readonly Action _closed;
	private readonly Grid _host;
	private readonly string _storyId;
	private readonly Func<ShelfTileSizes> _tileSizes; // the shelf's now: a fold or unfold under the open tip changes the button
	private View _anchor;
	private readonly Border _ring;
	private readonly Border _copy;
	private readonly IconView _copyGlyph = new() { Kind = IconKind.MoreDotsVertical, Color = DinoTokens.Get(DinoTokens.Ink), Filled = true };
	private double _sizedCircle; // the circle the ring and the copy are drawn for
	private readonly BoxView _pointer;
	private readonly Border _card;
	private readonly ScrollView _words = new(); // the title and body; scrolls when the card is capped, so "Got it" under it stays on screen
	private IDisposable? _hold;
	private bool _closing;
	private bool _replacePending;
	private const int MaxFailedTicks = 3; // consecutive failed re-placements (about 0.5 s) before the tip ends unread
	private int _failedTicks;

	private ShelfMenuTip(Grid host, string storyId, View anchor, Func<ShelfTileSizes> tileSizes, Action closed)
	{
		_host = host;
		_storyId = storyId;
		_tileSizes = tileSizes;
		_anchor = anchor;
		_closed = closed;
		BackgroundColor = Color.FromArgb(ScrimFill);
		ZIndex = OverlayZ;
		FlowDirection = UiFlow.Screen; // never mirrored for Farsi and Arabic (decision 6)
		Taps.AddLanguageTap(this, () => { Close("scrim"); return Task.CompletedTask; }, UiControls.Dismiss); // a tap on the dimmed shelf; never a grown-up tap (Slice 418 decision 13)
		_gotIt = GotItButton();
		_ring = Ring();
		_copy = ButtonCopy();
		_pointer = Pointer();
		_card = Card(WideCardWidth);
		Add(_ring);
		Add(_copy);
		Add(_pointer);
		Add(_card);
	}

	/// <summary>The centre of the white circle in the host's coordinates, from the native screen positions (the circle sits its inset in from the top-right of the 48 dp tap area); null while the button has no native view.</summary>
	internal static Point? ButtonCenter(View host, View button, ShelfTileSizes sizes)
	{
		if (ViewPlace.Of(button, host) is not { } corner)
		{
			return null;
		}

		double edgeToCenter = sizes.MenuInset + sizes.MenuCircle / 2;
		return new Point(corner.X + TapArea - edgeToCenter, corner.Y + edgeToCenter);
	}

	/// <summary>The ring's width round the shelf's menu circle; the ringed button needs half of it on every side.</summary>
	internal static double RingSize(ShelfTileSizes sizes) => sizes.MenuCircle + 2 * RingThickness;

	// Draws the ring and the copy at the shelf's button size; only when it changed, the tip re-places itself several times a second.
	private void SizeButton(ShelfTileSizes sizes)
	{
		if (_sizedCircle == sizes.MenuCircle)
		{
			return;
		}

		_sizedCircle = sizes.MenuCircle;
		SizeCircle(_ring, RingSize(sizes));
		SizeCircle(_copy, sizes.MenuCircle);
		_copyGlyph.Size = sizes.MenuGlyph;
		Log($"button size={sizes.MenuCircle:0} inset={sizes.MenuInset:0}");
	}

	private static void SizeCircle(Border circle, double size)
	{
		circle.WidthRequest = size;
		circle.HeightRequest = size;
		circle.StrokeShape = new RoundRectangle { CornerRadius = size / 2 };
	}

	// Puts the ring, the button copy, the pointer and the card where the button is now; false (nothing moved) when the button cannot be located.
	private bool Place()
	{
		// Read the button against this overlay's own screen origin once it is attached (so a host padding, safe area or row offset cannot shift the ring); before that, against the host.
		View reference = IsLoaded() && ViewPlace.ScreenOrigin(this) is not null ? this : _host;
		ShelfTileSizes sizes = _tileSizes();
		if (ButtonCenter(reference, _anchor, sizes) is not { } center)
		{
			return false;
		}

		SizeButton(sizes);
		double ringRadius = RingSize(sizes) / 2;
		double cardWidth = _host.Width < WideHostWidth ? _host.Width - 2 * CardMargin : WideCardWidth;
		double cardLeft = Math.Clamp(center.X - PointerFromCardLeft, CardMargin, Math.Max(CardMargin, _host.Width - cardWidth - CardMargin));
		double pointedTop = center.Y + ringRadius + CardGap;
		(double cardTop, double maxCardHeight) = ShelfMenuTipRule.CardSpan(pointedTop, _host.Height, CardEdge, CardChromeHeight + MinTextHeight);
		_words.MaximumHeightRequest = Math.Max(0, maxCardHeight - CardChromeHeight);
		_pointer.IsVisible = cardTop >= pointedTop; // a card moved up over the ring has nothing to point from
		// Every piece sits at the overlay's top-left (Start / Start, no margin) and is moved with a translation, so the layout never adds an offset of its own.
		MoveTo(_ring, center.X - ringRadius, center.Y - ringRadius);
		MoveTo(_copy, center.X - sizes.MenuCircle / 2, center.Y - sizes.MenuCircle / 2);
		MoveTo(_pointer, center.X - PointerSize / 2, cardTop - PointerSize / 2);
		_card.WidthRequest = cardWidth;
		MoveTo(_card, cardLeft, cardTop);
		LogPlacement(reference, center);
		return true;
	}

	private static void MoveTo(View view, double x, double y)
	{
		view.Margin = new Thickness(0);
		view.TranslationX = x;
		view.TranslationY = y;
	}

	private bool IsLoaded() => Parent is not null && Handler is not null;

	private void LogPlacement(View reference, Point center)
	{
#if DEBUG
		Point? button = ViewPlace.Of(_anchor, reference);
		Point? overlay = ViewPlace.ScreenOrigin(this);
		Point? hostAt = ViewPlace.ScreenOrigin(_host);
		Point? buttonAt = ViewPlace.ScreenOrigin(_anchor);
		Log($"place ref={(ReferenceEquals(reference, this) ? "overlay" : "host")} buttonInRef={button} buttonScreenDp={buttonAt} centreDp={center} hostScreenDp={hostAt} overlayScreenDp={overlay} ring=({_ring.TranslationX:F1},{_ring.TranslationY:F1}) host={_host.Width:F1}x{_host.Height:F1}");
#endif
	}

	// The window narrowed, the phone turned or the rail came or went: the grid reflowed, so the button moved. Re-place once the list has laid out; when the first book is no longer on screen the tip ends unread (not counted as shown).
	private void OnHostSizeChanged(object? sender, EventArgs e)
	{
		if (_replacePending || _closing)
		{
			return;
		}

		_replacePending = true;
		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(ReplaceDelayMilliseconds), Replace);
	}

	// The shelf can move under the open tip without the host's size changing (the unlock chip and the shelf banners come and go as the unlocked shelf finishes building, the list settles after a scroll),
	// and no event says the button moved, so the ring follows the real button on a short tick for as long as the tip is open (Slice 618 device test: the ring was drawn 48 dp below the button).
	private void Follow()
	{
		if (_closing)
		{
			return;
		}

		Replace();
		if (!_closing)
		{
			Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(FollowIntervalMilliseconds), Follow);
		}
	}

	private void Replace()
	{
		_replacePending = false;
		if (_closing)
		{
			return;
		}

		if (Parent is null)
		{
			Close("orphaned", markShown: false); // removed from the host by something else: unsubscribe and release the lock hold, never count it as shown
			return;
		}

		// A recycled cell may now belong to another book: follow the first book's own button, and end unread when it stays gone for several ticks in a row (one failed tick while the shelf settles keeps the last placement).
		if (TileOverlay.MoreButtonOf(_storyId) is { } button)
		{
			_anchor = button;
			if (Place() && ButtonInView(_host, _anchor, _tileSizes()))
			{
				_failedTicks = 0;
				return;
			}
		}

		if (++_failedTicks >= MaxFailedTicks)
		{
			Close("moved", markShown: false);
		}
	}

	/// <summary>True when the button's ring lies wholly inside the host (Slice 618 review: not off screen, not under the status bar).</summary>
	internal static bool ButtonInView(Grid host, View button, ShelfTileSizes sizes) =>
		ButtonCenter(host, button, sizes) is { } center
		&& center.X - RingSize(sizes) / 2 >= 0 && center.X + RingSize(sizes) / 2 <= host.Width
		&& ShelfMenuTipRule.ButtonInViewport(center.Y, RingSize(sizes) / 2, 0, host.Height);

	private static Border Ring() => new()
	{
		Stroke = DinoTokens.Get(DinoTokens.Amber),
		StrokeThickness = RingThickness,
		BackgroundColor = Colors.Transparent,
		HorizontalOptions = LayoutOptions.Start,
		VerticalOptions = LayoutOptions.Start,
		InputTransparent = true,
	};

	// The scrim also dims the real button under it; this copy, drawn above the scrim inside the ring, keeps it as bright as it is on the shelf.
	private Border ButtonCopy() => new()
	{
		BackgroundColor = Colors.White,
		StrokeThickness = 0,
		HorizontalOptions = LayoutOptions.Start,
		VerticalOptions = LayoutOptions.Start,
		InputTransparent = true,
		Content = _copyGlyph,
	};

	private static BoxView Pointer() => new()
	{
		WidthRequest = PointerSize,
		HeightRequest = PointerSize,
		Color = Colors.White,
		CornerRadius = PointerCorner,
		Rotation = 45,
		HorizontalOptions = LayoutOptions.Start,
		VerticalOptions = LayoutOptions.Start,
		InputTransparent = true,
	};

	private Border Card(double width)
	{
		var title = new Label
		{
			Text = AppResources.ShelfMenuTip_Title,
			FontSize = TitleSize,
			FontAttributes = FontAttributes.Bold,
			TextColor = DinoTokens.Get(DinoTokens.Ink),
			FlowDirection = UiFlow.ForText(AppResources.ShelfMenuTip_Title),
		};
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		var body = new Label
		{
			FormattedText = BodyText(AppResources.ShelfMenuTip_Body),
			FontSize = BodySize,
			LineHeight = BodyLineHeight,
			TextColor = DinoTokens.Get(DinoTokens.Body),
			FlowDirection = UiFlow.ForText(AppResources.ShelfMenuTip_Body),
		};
		_words.Content = new VerticalStackLayout { Spacing = CardSpacing, Children = { title, body } };
		var card = new Border
		{
			WidthRequest = width,
			BackgroundColor = Colors.White,
			StrokeThickness = 0,
			Padding = CardPadding,
			HorizontalOptions = LayoutOptions.Start,
			VerticalOptions = LayoutOptions.Start,
			StrokeShape = new RoundRectangle { CornerRadius = CardCorner },
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(CardShadowFill)), Opacity = CardShadowOpacity, Radius = CardShadowRadius, Offset = new Point(0, CardShadowOffset) },
			Content = new VerticalStackLayout { Spacing = CardSpacing, Children = { _words, _gotIt } },
		};
		Taps.AddLanguageTap(card, () => Task.CompletedTask); // a tap on the card itself is not "outside"; it swallows the tap so the scrim under it does not see it
		return card;
	}

	// The body with its menu glyph picked out, as the mock draws it; a translation without the glyph is one plain run.
	private static FormattedString BodyText(string body)
	{
		var text = new FormattedString();
		string[] parts = body.Split(MenuGlyph, 2);
		text.Spans.Add(new Span { Text = parts[0] });
		if (parts.Length > 1)
		{
			text.Spans.Add(new Span { Text = MenuGlyph, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Brand) });
			text.Spans.Add(new Span { Text = parts[1] });
		}

		return text;
	}

	private Button GotItButton()
	{
		var button = new Button
		{
			Text = AppResources.ShelfMenuTip_GotIt,
			FontSize = GotItSize,
			FontAttributes = FontAttributes.Bold,
			TextColor = Colors.White,
			BackgroundColor = DinoTokens.Get(DinoTokens.Brand),
			CornerRadius = (int)(GotItHeight / 2),
			HeightRequest = GotItHeight,
			Padding = new Thickness(GotItPadding, 0),
			HorizontalOptions = LayoutOptions.End,
			AutomationId = "ShelfMenuTipGotIt",
		};
		return UiUsage.Press(button, UiControls.Dismiss, () => Close("got-it"));
	}

	// Every way the person closes it counts as shown (decision 5); the tip ending without being read (the shelf locked, or the first book moved off screen) leaves the key unset, so it comes back at the next unlock.
	private void Close(string how, bool markShown = true)
	{
		if (_closing)
		{
			return;
		}

		_closing = true;
		if (markShown)
		{
			Preferences.Default.Set(ShelfMenuTipRule.ShownKey, true);
		}

		_host.SizeChanged -= OnHostSizeChanged;
		_hold?.Dispose();
		(Parent as Grid)?.Children.Remove(this);
		Log($"closed via={how}");
		if (markShown) // only a read close hands focus to the first book; an unread close (locked, moved) must not move focus onto the shelf
		{
			_closed();
		}
	}

#if DEBUG || DINO_TEST_BOOKS
	/// <summary>Test builds only (Slice 618 review): the tip is off until a flow turns it on (<c>shelf-tip mode=on</c>), because the existing flows and VM checks tap a book's dots button right after the first unlock.</summary>
	internal static bool Suppressed { get; set; } = true;
#else
	internal static bool Suppressed => false;
#endif

	/// <summary>True when the tip was already shown and closed once (the key is set).</summary>
	public static bool AlreadyShown => Preferences.Default.Get(ShelfMenuTipRule.ShownKey, false);

	/// <summary>True while the tip is open over <paramref name="host"/>.</summary>
	public static bool IsOpenIn(Grid host) => host.Children.OfType<ShelfMenuTip>().Any();

	/// <summary>Closes the tip open over <paramref name="host"/> (hardware Back, Escape); false when none is open.</summary>
	public static bool DismissOpen(Grid host, bool markShown = true)
	{
		if (host.Children.OfType<ShelfMenuTip>().FirstOrDefault() is not { } tip)
		{
			return false;
		}

		tip.Close(markShown ? "back" : "locked", markShown);
		return true;
	}

	/// <summary>Opens the tip over <paramref name="host"/> (the page's root grid), ringing <paramref name="button"/>, the dots button of book <paramref name="storyId"/>, sized by <paramref name="tileSizes"/> (the shelf's current tile); <paramref name="closed"/> runs once when it closes. False (nothing shown, nothing counted) when the button cannot be located right now.</summary>
	public static bool Open(Grid host, string storyId, View button, Func<ShelfTileSizes> tileSizes, Action closed)
	{
		var tip = new ShelfMenuTip(host, storyId, button, tileSizes, closed);
		if (!tip.Place())
		{
			return false;
		}

		host.SizeChanged += tip.OnHostSizeChanged;
		SetRowSpan(tip, Math.Max(1, host.RowDefinitions.Count));
		SetColumnSpan(tip, Math.Max(1, host.ColumnDefinitions.Count));
		host.Children.Add(tip);
		tip._hold = LockHolds.Begin("shelf-menu-tip"); // the 30-second lock clock stands still while the tip is open (decision 5)
		Log("shown");
		tip.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(FollowIntervalMilliseconds), tip.Follow);
		tip.AnnounceAndFocus();
		return true;
	}

	// A screen reader hears the pop-up, and "Got it" has the focus (Windows: Enter closes it; Escape goes through the page's key handler).
	private void AnnounceAndFocus() => Dispatcher.Dispatch(() =>
	{
		SemanticScreenReader.Announce($"{AppResources.ShelfMenuTip_Title}. {AppResources.ShelfMenuTip_Body}");
		_gotIt.Focus();
	});

	private static void Log(string line)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ShelfTip] {line}"); // a device flow's expect-log marker (RTST-TEST tag)
#endif
		Debug.WriteLine($"Dino Reader shelf menu tip {line}");
	}
}
