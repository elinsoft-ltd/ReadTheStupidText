using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// The rate card (Slice 503, Batch 51 mock frames 205-208): a card over the dimmed page the parent just unlocked. A plain request with no question and no tappable stars (the star on Rate Dino is a drawn glyph).
/// Phones show the card full width with Rate Dino over two small buttons; Windows (frame 208) a 380 wide card with one row of three. By night (<see cref="SystemTheme.IsDark"/>) the Night tokens are used.
/// A tap outside the card, Android back and the Windows Esc key all mean Not now. <see cref="Result"/> completes once the card has been popped, or at once when another modal covers it (it is hidden and pops when that modal closes).
/// The whole life of the card is <see cref="RateCardLifecycle"/>; this class only carries out its effects.
/// </summary>
public sealed class RatePopupPage : ContentPage, IDinoKeyTarget
{
	private const double PhoneMargin = 18;
	private const double DesktopCardWidth = 380;
	private const double PhoneStarSize = 20;
	private const double StarGap = 8;

	private readonly TaskCompletionSource<RateChoice> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly bool _night = SystemTheme.IsDark;
	private readonly bool _desktop = DesktopTips.IsWindows;
	private static readonly TimeSpan BusyDelay = TimeSpan.FromMilliseconds(500);

	private readonly CancellationTokenSource _gone = new(); // disposed once the card is Closed (Settle); the token is kept so reading Gone later never touches the disposed source
	private readonly CancellationToken _goneToken;

	private readonly RateCardLifecycle _life = new(); // the one state machine; every close goes through RunAsync
	private bool _dismissRequested;
	private bool _pushed; // set by AfterPushAsync, once the host's push has returned
	private bool _popping;
	private Window? _watched; // while the card waits under another modal: its ModalPopped event brings the pop
	private Border? _rateButton;

	public RatePopupPage(string storeName)
	{
		_goneToken = _gone.Token;
		// Removed by anything but this page's own close (the update page pops every modal): the awaiting host must not wait for ever.
		Unloaded += (_, _) =>
		{
			// The native view can detach while the page is still on the modal stack (rotation, activity recreation, a window change): that is not a removal, and the close paths must keep working.
			if (!Navigation.ModalStack.Contains(this))
			{
				_ = RunAsync(_life.Removed());
			}
		};
		BackgroundColor = Colors.Transparent;
		NavigationPage.SetHasNavigationBar(this, false);
		SafeAreaEdges = SafeAreaEdges.None;
		FlowDirection = UiFlow.Screen;
		var scrim = new Grid { BackgroundColor = Token(DinoTokens.SheetScrim, DinoTokens.NightScrim), Padding = _desktop ? 24 : PhoneMargin };
		Taps.AddTap(scrim, () => PressAsync(RateChoice.NotNow)); // no-tap-count: the reminder has no usage event (closed list); a tap outside is Not now
		scrim.Add(Card(storeName));
		Content = scrim;
	}

	public Task<RateChoice> Result => _result.Task;

	/// <summary>Cancelled when the card leaves while the Windows hold is on (Not now, Back, a lock, removal): the wait for the Store's dialog stops then, and nothing it answers later may open a page. Never cancelled by a normal Rate close.</summary>
	public CancellationToken Gone => _goneToken;

	protected override bool OnBackButtonPressed()
	{
		_ = PressAsync(RateChoice.NotNow);
		return true;
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_ = TryPopAsync(); // the modal above this card closed: a pending pop can run now
	}

	// Windows Esc is Not now too: the keyboard hook asks the top page, which is this modal. Any other key goes on to the focused control.
	DinoScreen IDinoKeyTarget.Screen => DinoScreen.Other;

	bool IDinoKeyTarget.Handle(DinoKeyAction action, DinoKey key)
	{
		if (action != DinoKeyAction.Back)
		{
			return false;
		}

		_ = PressAsync(RateChoice.NotNow);
		return true;
	}

	private Color Token(string day, string night) => DinoTokens.Get(_night ? night : day);

	private Border Card(string storeName)
	{
		double gap = _desktop ? 12 : 14;
		var column = new VerticalStackLayout { Spacing = gap, HorizontalOptions = LayoutOptions.Fill };
		column.Children.Add(Icon());
		column.Children.Add(Title());
		column.Children.Add(Body(storeName));
		column.Children.Add(_desktop ? DesktopButtons() : PhoneButtons());
		var card = new Border
		{
			BackgroundColor = _night ? DinoTokens.Get(DinoTokens.NightCard) : Colors.White,
			StrokeThickness = 0,
			Padding = _desktop ? new Thickness(22, 22, 22, 16) : new Thickness(20, 26, 20, 18),
			VerticalOptions = LayoutOptions.Center,
			HorizontalOptions = _desktop ? LayoutOptions.Center : LayoutOptions.Fill,
			WidthRequest = _desktop ? DesktopCardWidth : -1,
			StrokeShape = new RoundRectangle { CornerRadius = _desktop ? 24 : 28 },
			Shadow = CardShadow(),
			Content = column,
		};
		SemanticProperties.SetDescription(card, AppResources.RateReminder_Title);
		Taps.AddTap(card, () => Task.CompletedTask); // no-tap-count: swallows the tap so the scrim under the card does not read it as "outside"
		return card;
	}

	// The shadow's colour is the night black or the day ink, each at its own opacity (mock: 0 24 60 rgba(0,0,0,.45) by night, rgba(43,37,64,.35) by day).
	private Shadow CardShadow() => new()
	{
		Brush = new SolidColorBrush(_night ? Colors.Black : DinoTokens.Get(DinoTokens.Ink)),
		Offset = new Point(0, 24),
		Radius = 30,
		Opacity = _night ? 0.45f : 0.35f,
	};

	private Border Icon()
	{
		double size = _desktop ? 68 : 84;
		double corner = _desktop ? 18 : 22;
		var icon = new Border
		{
			WidthRequest = size,
			HeightRequest = size,
			StrokeThickness = 0,
			HorizontalOptions = LayoutOptions.Center,
			StrokeShape = new RoundRectangle { CornerRadius = corner },
			Content = new Image { Source = "dino_wait", Aspect = Aspect.AspectFill },
		};
		if (!_night)
		{
			icon.Shadow = new Shadow { Brush = new SolidColorBrush(DinoTokens.Get(DinoTokens.Ink)), Offset = new Point(0, 6), Radius = 8, Opacity = 0.2f };
		}

		return icon;
	}

	private Label Title()
	{
		var title = new Label
		{
			Text = AppResources.RateReminder_Title,
			FontSize = _desktop ? 21 : 23,
			FontAttributes = FontAttributes.Bold,
			LineHeight = 1.2,
			HorizontalTextAlignment = TextAlignment.Center,
			FlowDirection = UiFlow.ForText(AppResources.RateReminder_Title),
			TextColor = Token(DinoTokens.Ink, DinoTokens.NightInk),
		};
		SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
		return title;
	}

	private Label Body(string storeName)
	{
		string text = string.Format(AppResources.Culture, AppResources.RateReminder_Body, storeName);
		return new Label
		{
			Text = text,
			FontSize = _desktop ? 14.5 : 15.5,
			LineHeight = 1.45,
			HorizontalTextAlignment = TextAlignment.Center,
			FlowDirection = UiFlow.ForText(text),
			TextColor = Token(DinoTokens.Body, DinoTokens.NightSoft),
		};
	}

	// Phones (frames 205-207): Rate Dino full width, then Not now and Don't ask again in two equal columns. A long label wraps inside its button; the row is one grid row, so both buttons are as tall as the taller one.
	private View PhoneButtons()
	{
		var column = new VerticalStackLayout { Spacing = 8 };
		var rate = RateButton(54, 18, 17, withStar: true);
		rate.Margin = new Thickness(0, 4, 0, 0);
		column.Children.Add(rate);
		var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)), ColumnSpacing = 8 };
		row.Add(NotNowButton(48, 16, 15.5), 0);
		row.Add(NeverButton(48, 16, 15.5), 1);
		column.Children.Add(row);
		return column;
	}

	// Windows (frame 208): one row of three, 4 px below the text, Rate Dino last and a fifth wider, without the star.
	private View DesktopButtons()
	{
		var row = new Grid
		{
			ColumnDefinitions = new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(1.2, GridUnitType.Star))),
			ColumnSpacing = 8,
			Margin = new Thickness(0, 4, 0, 0),
		};
		row.Add(NeverButton(44, 14, 14.5), 0);
		row.Add(NotNowButton(44, 14, 14.5), 1);
		row.Add(RateButton(44, 14, 15, withStar: false), 2);
		return row;
	}

	private Border RateButton(double height, double corner, double font, bool withStar)
	{
		Color ink = _night ? DinoTokens.Get(DinoTokens.NightPage) : Colors.White;
		var content = new HorizontalStackLayout { Spacing = StarGap, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		if (withStar)
		{
			content.Children.Add(Star(Token(DinoTokens.Amber, DinoTokens.NightPage)));
		}

		content.Children.Add(ButtonLabel(AppResources.RateReminder_Rate, ink, font, FontAttributes.Bold));
		_rateButton = Button(content, height, corner, Token(DinoTokens.Brand, DinoTokens.NightBrand), AppResources.RateReminder_Rate, RateChoice.Rate);
		return _rateButton;
	}

	private Border NotNowButton(double height, double corner, double font) =>
		Button(ButtonLabel(AppResources.RateReminder_NotNow, Token(DinoTokens.Ink, DinoTokens.NightInk), font, FontAttributes.None), height, corner,
			Token(DinoTokens.ControlFill, DinoTokens.NightControlFill), AppResources.RateReminder_NotNow, RateChoice.NotNow);

	private Border NeverButton(double height, double corner, double font) =>
		Button(ButtonLabel(AppResources.RateReminder_Never, Token(DinoTokens.Body, DinoTokens.NightSoft), font, FontAttributes.None), height, corner,
			Colors.Transparent, AppResources.RateReminder_Never, RateChoice.Never);

	private Border Button(View content, double minHeight, double corner, Color fill, string description, RateChoice choice)
	{
		var button = new Border
		{
			MinimumHeightRequest = minHeight,
			BackgroundColor = fill,
			StrokeThickness = 0,
			Padding = new Thickness(8, 6),
			StrokeShape = new RoundRectangle { CornerRadius = corner },
			Content = content,
		};
		SemanticProperties.SetDescription(button, description);
		Taps.AddTap(button, () => PressAsync(choice)); // no-tap-count: the reminder has no usage event (closed list); the choice is kept in the schedule only
		return button;
	}

	private static Label ButtonLabel(string text, Color color, double size, FontAttributes weight) => new()
	{
		Text = text,
		TextColor = color,
		FontSize = size,
		FontAttributes = weight,
		LineBreakMode = LineBreakMode.WordWrap,
		HorizontalTextAlignment = TextAlignment.Center,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
		FlowDirection = UiFlow.ForText(text),
	};

	// A drawn five-point star, never a control: store policy forbids tappable stars before the store's own rating.
	private static Polygon Star(Color fill)
	{
		var points = new PointCollection();
		for (int i = 0; i < 10; i++)
		{
			double radius = i % 2 == 0 ? PhoneStarSize / 2 : PhoneStarSize / 4.2;
			double angle = (Math.PI / 5 * i) - (Math.PI / 2);
			points.Add(new Point((PhoneStarSize / 2) + (radius * Math.Cos(angle)), (PhoneStarSize / 2) + (radius * Math.Sin(angle))));
		}

		return new Polygon { Points = points, Fill = new SolidColorBrush(fill), WidthRequest = PhoneStarSize, HeightRequest = PhoneStarSize, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
	}

	/// <summary>Removes the card without a choice (grown-up mode locked): the result is <see cref="RateChoice.Dismissed"/>, also while the Windows wait is on.</summary>
	public Task DismissAsync()
	{
		if (!_pushed)
		{
			_dismissRequested = true; // asked before the push finished: AfterPushAsync removes the card once it is on the stack
			return Task.CompletedTask;
		}

		return PressAsync(RateChoice.Dismissed);
	}

	/// <summary>Called by the host once the push returned: honours a <see cref="DismissAsync"/> that came too early.</summary>
	public Task AfterPushAsync()
	{
		_pushed = true;
		return _dismissRequested ? PressAsync(RateChoice.Dismissed) : Task.CompletedTask;
	}

	/// <summary>
	/// Every request to leave or to choose goes through here (<see cref="RateCardLifecycle"/> decides). Windows: Rate Dino records Rate at once but the card stays up while the Store's dialog is pending;
	/// Rate Dino taps are ignored meanwhile and any other way out pops the card and stops the wait, while the recorded Rate stays. The buttons stay visible under the spinner, so Not now is the visible Cancel.
	/// </summary>
	private Task PressAsync(RateChoice choice) => RunAsync(_life.Press(choice, _desktop));

	// The one place the lifecycle's effects happen, in the order the machine documents. The result is set even if the pop fails.
	private async Task RunAsync(RateCardEffects effects)
	{
		if (effects.HasFlag(RateCardEffects.CancelWait))
		{
			_gone.Cancel(); // only ever before Closed, so before Settle disposes the source
		}

		try
		{
			if (effects.HasFlag(RateCardEffects.Pop))
			{
				if (Content is { } content)
				{
					content.IsVisible = false; // gone for the eye and the finger at once, also while another modal still covers the pop
				}

				await TryPopAsync();
			}
		}
		finally
		{
			if (effects.HasFlag(RateCardEffects.Record))
			{
				_result.TrySetResult(_life.Outcome ?? RateChoice.Dismissed);
			}

			Settle();
		}
	}

	// Once the card is Closed (popped, or removed by something else) nothing is left to watch or cancel.
	private void Settle()
	{
		if (_life.Phase == RateCardPhase.Closed)
		{
			Unwatch();
			_gone.Dispose();
		}
	}

	// Pops this card when it is the top modal. Under another modal (the Sonos link, the update page) MAUI cannot remove it from beneath, so it waits for that modal to close (OnAppearing, ModalPopped) while hidden;
	// the result is already recorded, so the host never waits on it.
	private async Task TryPopAsync()
	{
		if (_life.Phase != RateCardPhase.Closing || _popping)
		{
			return;
		}

		_popping = true;
		try
		{
			IReadOnlyList<Page> stack = Navigation.ModalStack;
			if (stack.LastOrDefault() == this)
			{
				await Navigation.PopModalAsync(animated: false);
				_life.Popped();
			}
			else if (!stack.Contains(this))
			{
				_life.Popped(); // already off the stack
			}
			else
			{
				Watch();
			}
		}
		catch (Exception)
		{
			// The pop failed: close the card for the machine too, so the host is never stuck on a hidden card (the result is already recorded).
			DinoFallbacks.Report(FallbackArea.Ui, FallbackReason.TapFailed);
			_life.Popped();
		}
		finally
		{
			_popping = false;
			Settle();
		}
	}

	private void Watch()
	{
		if (_watched is null && Window is { } window)
		{
			_watched = window;
			window.ModalPopped += OnModalPopped;
		}
	}

	private void Unwatch()
	{
		if (_watched is { } window)
		{
			window.ModalPopped -= OnModalPopped;
			_watched = null;
		}
	}

	private void OnModalPopped(object? sender, ModalPoppedEventArgs e) => _ = TryPopAsync();

	/// <summary>Windows wait over 500 ms: a spinner replaces the Rate Dino label. Nothing happens when the wait ended sooner or the card is not holding.</summary>
	public async Task ShowBusyAsync()
	{
		try
		{
			await Task.Delay(BusyDelay);
			await Dispatcher.DispatchAsync(ShowSpinner);
		}
		catch (Exception ex)
		{
			// no-fallback: the spinner is cosmetic; the wait itself is unaffected
			System.Diagnostics.Debug.WriteLine($"Dino Reader rate spinner failed: {ex.Message}");
		}
	}

	private void ShowSpinner()
	{
		if (_life.Phase == RateCardPhase.Holding && _rateButton is not null)
		{
			Color ink = _night ? DinoTokens.Get(DinoTokens.NightPage) : Colors.White;
			_rateButton.Content = new ActivityIndicator { IsRunning = true, Color = ink, WidthRequest = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		}
	}

	/// <summary>Ends the Windows wait: pops the card. Nothing to do when the card was not holding or is already gone.</summary>
	public Task FinishAsync() => RunAsync(_life.Finish());
}
