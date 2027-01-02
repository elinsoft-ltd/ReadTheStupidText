using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;

namespace DinoReader;

/// <summary>
/// Slice 826 E1: the choose-your-ways control of the board LockSettings, built once and used by Settings now, and by setup (part F) and the update page (part G) later. Three cards (face or fingerprint, passcode, hold and a sum), each with
/// its icon, name, line, switch and "Make default" / "Default" / "Turned off"; the warning line under the cards. Every view is made once in the constructor and <see cref="Refresh"/> only sets properties, so nothing is added or removed
/// while a layout pass runs. The state and what a switch does are <see cref="LockWaysSession"/>; the decisions are <see cref="LockWaysPlan"/>.
/// The last switch left on is disabled; the face card is hidden when no face or finger is saved; while the session works (a phone box, Make a passcode, a store) every switch and button is disabled, and after 500 ms a line says so.
/// A screen reader hears each switch's name and state (Allow Face ID, on or off, or disabled) and each default button as pressed ("Face ID is the default") or not ("Make Face ID the default").
/// </summary>
internal sealed class LockWaysControl : VerticalStackLayout
{
	public const string WorkingId = "LockWaysWorking";
	public const string WarningId = "LockWaysWarning";
	private const string CardIdPrefix = "LockWaysCard_";
	private const string SwitchIdPrefix = "LockWaysSwitch_";
	private const string DefaultIdPrefix = "LockWaysDefault_";
	private const int WorkingDelayMilliseconds = 500;
	private const double CardRadius = 24;
	private const double WarningRadius = 18;
	private const double TileSize = 52;
	private const double TileRadius = 16;
	private const double TileIcon = 30;
	private const double NameSize = 19;
	private const double SubSize = 15;
	private const double PillHeight = 44;
	private const double PillDot = 20;
	private const double PillLeft = 58; // under the text, past the tile and its gap
	private const double DisabledOpacity = 0.45;
	private const string CardFill = "#FFFFFF";
	private const string CardEdge = "#e6e0d4";
	private const string TileFill = "#ECE7FF";
	private const string PurpleStroke = "#5B57E8";
	private const string DefaultInk = "#3f3bc4";
	private const string QuietInk = "#5a5470";
	private const string OffDot = "#8a8399";
	private const string WarningFill = "#FFF0C2";
	private const string WarningInk = "#6b4500";
	private static readonly LockWay[] Ways = [LockWay.Face, LockWay.Passcode, LockWay.Sum];

	private readonly LockWaysSession _session;
	private readonly Dictionary<LockWay, Card> _cards = [];
	private readonly Label _working;
	private readonly Label _warning;
	private readonly Border _warningFrame; // the board's rounded box behind the warning line
	private bool _syncing; // a property set from the state is not a press
	private bool _wasWorking;
	private int _workingRun;

	/// <param name="session">The state behind the cards.</param>
	/// <param name="belowCards">A view that goes between the cards and the warning line (Settings puts "Change passcode" there, as the board does); null for none.</param>
	public LockWaysControl(LockWaysSession session, View? belowCards = null)
	{
		_session = session;
		Spacing = 14;
		FlowDirection = UiFlow.Screen;
		_working = Line(WorkingId, AppResources.LockWays_Working, WarningInk);
		_working.IsVisible = false;
		_warning = Line(WarningId, string.Empty, WarningInk);
		_warningFrame = new Border { StrokeThickness = 0, BackgroundColor = Color.FromArgb(WarningFill), StrokeShape = new RoundRectangle { CornerRadius = WarningRadius }, Content = _warning };
		var column = new VerticalStackLayout { Spacing = 12 };
		foreach (LockWay way in Ways)
		{
			_cards[way] = BuildCard(way);
			column.Children.Add(_cards[way].Frame);
		}

		Children.Add(_working);
		Children.Add(column);
		if (belowCards is not null)
		{
			Children.Add(belowCards);
		}

		Children.Add(_warningFrame);
		session.Changed += Refresh;
		Refresh();
	}

	/// <summary>Sets every view from the session: the ways, what the phone offers and whether it is working. Adds and removes nothing.</summary>
	public void Refresh()
	{
		_syncing = true;
		try
		{
			IReadOnlyList<LockWayCard> cards = LockWaysPlan.Cards(_session.Ways, _session.FaceOffered);
			BiometricName name = _session.Phone.Name;
			foreach (LockWay way in Ways)
			{
				Show(_cards[way], cards.FirstOrDefault(card => card.Way == way), name);
			}

			_warning.Text = AppResources.LockWaysWarning(name);
			_warning.FlowDirection = UiFlow.ForText(_warning.Text);
			_warningFrame.IsVisible = _session.FaceOffered;
		}
		finally
		{
			_syncing = false;
		}

		ShowWorking();
	}

	private void Show(Card views, LockWayCard? card, BiometricName name)
	{
		views.Frame.IsVisible = card is not null;
		if (card is null)
		{
			return;
		}

		bool working = _session.Working;
		string title = AppResources.LockWayName(card.Way, name);
		views.Name.Text = LockWaysPlan.NameShown(title, UiCulture.IsRightToLeft); // a Latin name reads left to right but sits where the card's other text does
		views.Name.FlowDirection = UiCulture.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
		ShowSub(views.Sub, card.Way, name);
		views.Icon.Kind = LockWayViews.IconOf(DoorOf(card.Way), name);
		ShowSwitch(views.Switch, card, title, working);
		views.Switch.Opacity = card.On && !card.SwitchEnabled ? DisabledOpacity : 1; // the last way left on: dimmed, as on the board
		ShowPill(views, card, title, working);
	}

	// The line under the name: the face card speaks of a computer under Windows Hello, of a phone otherwise; set again on every refresh, since the name is known only once the phone has been asked.
	private static void ShowSub(Label line, LockWay way, BiometricName name)
	{
		string sub = AppResources.LockWaySub(way, name);
		if (line.Text != sub)
		{
			line.Text = sub;
			line.FlowDirection = UiFlow.ForText(sub);
		}
	}

	// A property is set only when it differs: the switch's name, and each set of its state, end in an accessibility event on Android and iOS, and a refresh runs on every press (review s826e-1 #3).
	// Windows reads on or off and enabled or not from the switch's toggle peer (ToggleSwitchHandler.windows.cs), so the name says neither.
	private static void ShowSwitch(ToggleSwitch toggle, LockWayCard card, string title, bool working)
	{
		string name = AppResources.Format(AppResources.LockWays_Allow, title);
		if (toggle.AccessibleName != name)
		{
			toggle.AccessibleName = name;
		}

		toggle.IsOn = card.On; // the setter already ignores the same value
		bool enabled = card.SwitchEnabled && !working;
		if (toggle.IsEnabled != enabled)
		{
			toggle.IsEnabled = enabled;
		}
	}

	private static void ShowPill(Card views, LockWayCard card, string title, bool working)
	{
		string words = AppResources.LockDefaultWords(card.Label);
		views.Pill.Words.Text = words;
		views.Pill.Words.FlowDirection = UiFlow.ForText(words);
		views.Pill.Words.TextColor = Color.FromArgb(card.IsDefault ? DefaultInk : QuietInk);
		views.Pill.Button.IsEnabled = card.On && !working;
		views.Pill.Fill.BackgroundColor = card.IsDefault ? Color.FromArgb(TileFill) : Colors.Transparent;
		views.Pill.Dot.Stroke = Color.FromArgb(card.IsDefault ? PurpleStroke : OffDot);
		views.Pill.Dot.StrokeThickness = card.IsDefault ? 6 : 2;
		string said = card.IsDefault ? AppResources.Format(AppResources.LockWays_DefaultFor, title) : AppResources.Format(AppResources.LockWays_MakeDefaultFor, title);
		SemanticProperties.SetDescription(views.Pill.Button, card.On ? said : $"{said}, {AppResources.LockWays_TurnedOff}");
	}

	// After 500 ms of work a line says so; a shorter wait shows nothing.
	private void ShowWorking()
	{
		bool working = _session.Working;
		if (working == _wasWorking)
		{
			return;
		}

		_wasWorking = working;
		int run = ++_workingRun;
		if (!working)
		{
			_working.IsVisible = false;
			return;
		}

		Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(WorkingDelayMilliseconds), () =>
		{
			if (run == _workingRun && _session.Working)
			{
				_working.IsVisible = true;
			}
		});
	}

	private Card BuildCard(LockWay way)
	{
		string id = LockWays_Name(way);
		var icon = new IconView { Kind = IconKind.Passcode, Color = Color.FromArgb(PurpleStroke), Size = TileIcon, StrokeWidth = 2, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		var tile = new Border { StrokeThickness = 0, BackgroundColor = Color.FromArgb(TileFill), StrokeShape = new RoundRectangle { CornerRadius = TileRadius }, WidthRequest = TileSize, HeightRequest = TileSize, VerticalOptions = LayoutOptions.Center, Content = Silent(icon) };
		var name = new Label { FontSize = NameSize, FontAttributes = FontAttributes.Bold, TextColor = DinoTokens.Get(DinoTokens.Ink), HorizontalTextAlignment = TextAlignment.Start };
		string sub = AppResources.LockWaySub(way, _session.Phone.Name);
		var line = new Label { Text = sub, FontSize = SubSize, TextColor = Color.FromArgb(QuietInk), FlowDirection = UiFlow.ForText(sub), HorizontalTextAlignment = TextAlignment.Start };
		var text = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, line } };
		var toggle = new ToggleSwitch { AutomationId = SwitchIdPrefix + id, VerticalOptions = LayoutOptions.Center };
		toggle.Toggled += (_, _) => OnToggled(way, toggle); // no-tap-count: OnToggled counts the press (UiUsage.Tap with UiControls.Toggle) unless the change came from the state
		var top = new Grid { ColumnSpacing = 14, ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
		top.Add(tile, 0, 0);
		top.Add(text, 1, 0);
		top.Add(toggle, 2, 0);
		PillParts pill = Pill(way, id);
		var column = new VerticalStackLayout { Spacing = 6, Children = { top, pill.Host } };
		var frame = new Border
		{
			AutomationId = CardIdPrefix + id,
			BackgroundColor = Color.FromArgb(CardFill),
			StrokeThickness = 0,
			StrokeShape = new RoundRectangle { CornerRadius = CardRadius },
			Padding = new Thickness(16, 14, 12, 8),
			Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(CardEdge)), Offset = new Point(0, 3), Radius = 0, Opacity = 1 },
			Content = column,
		};
		return new Card(frame, icon, name, line, toggle, pill);
	}

	// "Make default" / "Default" / "Turned off": a real button named by its words, with the dot and the words drawn over it.
	private PillParts Pill(LockWay way, string id)
	{
		var button = new Button { AutomationId = DefaultIdPrefix + id, HeightRequest = PillHeight, CornerRadius = (int)(PillHeight / 2), BorderWidth = 0, BackgroundColor = Colors.Transparent, Padding = 0 };
		UiUsage.Press(button, UiControls.Pick, () => BackgroundWork.Run(FallbackArea.Ui, () => MakeDefaultAsync(way)));
		var fill = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = PillHeight / 2 }, InputTransparent = true, BackgroundColor = Colors.Transparent };
		var dot = new Border { WidthRequest = PillDot, HeightRequest = PillDot, StrokeShape = new RoundRectangle { CornerRadius = PillDot / 2 }, StrokeThickness = 2, Stroke = Color.FromArgb(OffDot), BackgroundColor = Colors.Transparent, VerticalOptions = LayoutOptions.Center };
		var words = new Label { FontSize = SubSize, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
		var row = new HorizontalStackLayout { Spacing = 8, Padding = new Thickness(10, 0, 14, 0), VerticalOptions = LayoutOptions.Center, InputTransparent = true, Children = { Silent(dot), Silent(words) } };
		var host = new Grid { HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(PillLeft, 0, 0, 0), Children = { fill, button, row } };
		return new PillParts(button, fill, dot, words, host);
	}

	private async Task MakeDefaultAsync(LockWay way)
	{
		await _session.MakeDefaultAsync(way);
		Refresh();
	}

	private void OnToggled(LockWay way, ToggleSwitch toggle)
	{
		if (_syncing)
		{
			return;
		}

		UiUsage.Tap(UiControls.Toggle);
		bool on = toggle.IsOn;
		BackgroundWork.Run(FallbackArea.Ui, () => TurnAsync(way, on));
	}

	private async Task TurnAsync(LockWay way, bool on)
	{
		await _session.TurnAsync(way, on);
		Refresh(); // a switch pressed while the session was busy, or a box that said no, goes back to the truth
	}

	private static Label Line(string id, string text, string ink) =>
		new() { AutomationId = id, Text = text, FontSize = SubSize, TextColor = Color.FromArgb(ink), Padding = new Thickness(16, 14), HorizontalTextAlignment = TextAlignment.Start, LineBreakMode = LineBreakMode.WordWrap };

	private static string LockWays_Name(LockWay way) => LockWays.NameOf(way);

	private static LockDoor DoorOf(LockWay way) => way switch
	{
		LockWay.Face => LockDoor.Face,
		LockWay.Passcode => LockDoor.Passcode,
		_ => LockDoor.Sum,
	};

	// Drawn over a button that already says the words.
	private static T Silent<T>(T view)
		where T : View
	{
		AutomationProperties.SetIsInAccessibleTree(view, false);
		view.InputTransparent = true;
		return view;
	}

	private sealed record PillParts(Button Button, Border Fill, Border Dot, Label Words, Grid Host);

	private sealed record Card(Border Frame, IconView Icon, Label Name, Label Sub, ToggleSwitch Switch, PillParts Pill);
}
