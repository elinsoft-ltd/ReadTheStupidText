using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 596 (mock SD5): the slow-internet pop-up over the grown-ups' shelf on a tablet or a PC, once per install: books come in lower quality for now. OK leaves it so (Back and Esc too); "Only download high quality" is kept on this device.
/// </summary>
internal sealed class SlowInternetCard : Grid, IPageOverlay
{
	private const double CardWidth = 440;
	private const double SideRoom = 20; // a narrower window keeps the card off its edges
	private const double TileSize = 52;
	private const double OkHeight = 56;
	private const double SecondHeight = 52;

	private readonly Label _body = new() { FontSize = 18, LineHeight = 1.5, TextColor = DinoTokens.Get(DinoTokens.Ink) };
	private readonly CoralButton _ok = new() { AutomationId = "SlowInternetOk" };
	private readonly Button _onlyHigh = new()
	{
		AutomationId = "SlowInternetOnlyHigh",
		HeightRequest = SecondHeight,
		CornerRadius = (int)(SecondHeight / 2),
		BorderWidth = 2,
		BorderColor = Color.FromArgb("#d9d2c4"),
		BackgroundColor = Colors.Transparent,
		TextColor = DinoTokens.Get(DinoTokens.Ink),
		FontSize = 16,
		FontAttributes = FontAttributes.Bold,
		LineBreakMode = LineBreakMode.WordWrap,
	};

	public SlowInternetCard()
	{
		AutomationId = "SlowInternetPopup";
		IsVisible = false;
		BackgroundColor = Color.FromArgb("#80140E28"); // rgba(20,14,40,.5)
		_ok.SetSize(double.NaN, OkHeight);
		UiUsage.Press(_ok, UiControls.Ok, () => Close(onlyHigh: false));
		UiUsage.Press(_onlyHigh, UiControls.HighOnly, () => Close(onlyHigh: true));
		Taps.AddTap(this, () => Task.CompletedTask); // no-tap-count: a tap on the scrim answers nothing, it only stops the shelf under it
		Children.Add(Card());
	}

	/// <summary>Raised once when the pop-up closed; true for "Only download high quality".</summary>
	public event Action<bool>? Answered;

	public void Show()
	{
		_body.Text = AppResources.SlowInternet_Body;
		_ok.Text = AppResources.Common_Ok;
		_onlyHigh.Text = AppResources.SlowInternet_OnlyHigh;
		IsVisible = true;
		Log("shown");
	}

	/// <summary>Back and Esc: the same as OK.</summary>
	public void Dismiss() => Close(onlyHigh: false);

	private void Close(bool onlyHigh)
	{
		if (!IsVisible)
		{
			return;
		}

		IsVisible = false;
		Log(onlyHigh ? "answer only-high" : "answer ok");
		Answered?.Invoke(onlyHigh);
	}

	private Border Card() => new()
	{
		BackgroundColor = DinoTokens.Get(DinoTokens.Cream),
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = 28 },
		MaximumWidthRequest = CardWidth,
		Margin = new Thickness(SideRoom, 0),
		Padding = new Thickness(28, 26, 28, 24),
		VerticalOptions = LayoutOptions.Center,
		Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb("#140E28")), Opacity = 0.45f, Radius = 60, Offset = new Point(0, 24) },
		Content = new VerticalStackLayout
		{
			Spacing = 16,
			Children =
			{
				WifiTile(),
				_body,
				new VerticalStackLayout { Spacing = 10, Margin = new Thickness(0, 4, 0, 0), Children = { _ok, _onlyHigh } },
			},
		},
	};

	private static Border WifiTile() => new()
	{
		WidthRequest = TileSize,
		HeightRequest = TileSize,
		HorizontalOptions = LayoutOptions.Start,
		BackgroundColor = DinoTokens.Get(DinoTokens.BrandTint),
		StrokeThickness = 0,
		StrokeShape = new RoundRectangle { CornerRadius = 16 },
		Content = new IconView { Kind = IconKind.Wifi, Color = DinoTokens.Get(DinoTokens.Brand), Size = 28, StrokeWidth = 2.2, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
	};

	private static void Log(string what)
	{
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[SlowInternet] popup {what}");
#endif
	}
}
