using DinoReader.Core;
using DinoReader.Resources.Strings;
using Microsoft.Maui.Controls.Shapes;

namespace DinoReader;

/// <summary>
/// Slice 826 D3: the lock's "Enter your passcode", the board PassEnter: four dots, one line of message and the number pad. It draws a <see cref="PasscodeTyping"/>, which the lock page keeps, so a turned phone keeps what was typed.
/// A screen reader hears how many numbers are typed, never which. The short card has the pad beside the words, as its sum does.
/// </summary>
internal sealed class PasscodeEnterView : ContentView
{
	public const string DotsId = "GatePasscodeDots";
	public const string MessageId = "GatePasscodeMessage";
	private const double DotSize = 20;
	private const double DotGap = 16;
	private const double DotBorder = 3;
	private const double ResumeOpacity = 1;
	private const double WaitOpacity = 0.4;
	private const double TextSize = 16;
	private const double MessageHeight = 22;
	private const string MessageColour = "#8A5A00";

	private readonly PasscodeTyping _typing;
	private readonly PasscodePad _pad = new();
	private readonly HorizontalStackLayout _dots = new() { Spacing = DotGap, Padding = new Thickness(0, 6), AutomationId = DotsId };
	private readonly Label _message = new() { FontSize = TextSize, MinimumHeightRequest = MessageHeight, Margin = new Thickness(0, -6, 0, 0), AutomationId = MessageId, TextColor = Color.FromArgb(MessageColour) };

	public PasscodeEnterView(PasscodeTyping typing, LockLook look, Action<char> digit, Action delete)
	{
		_typing = typing;
		_pad.DigitPressed += digit;
		_pad.DeletePressed += delete;
		bool beside = look.Shape.Short;
		_dots.HorizontalOptions = beside ? LayoutOptions.Start : LayoutOptions.Center;
		_message.HorizontalTextAlignment = beside ? TextAlignment.Start : TextAlignment.Center;
		for (int i = 0; i < Passcode.Length; i++)
		{
			_dots.Children.Add(new Border { WidthRequest = DotSize, HeightRequest = DotSize, StrokeThickness = DotBorder, Stroke = DinoTokens.Get(DinoTokens.Brand), StrokeShape = new RoundRectangle { CornerRadius = DotSize / 2 } });
		}

		_pad.Arrange(look.KeyColumns, look.KeyGap, beside ? GateLayout.ShortKeyHeight : GateLayout.KeyHeight);
		_pad.TranslationX = look.KeyShift;
		Label title = LockWayViews.Title(AppResources.Gate_EnterPasscode, look.Shape);
		Content = beside ? Beside(title) : Stacked(title, look.Shape.Card ? 0 : -8);
		Refresh();
	}

	/// <summary>The pad's keys, so the lock page can keep them off the Tab order as it does the sum's.</summary>
	public IEnumerable<Button> Keys => _pad.Children.OfType<Button>();

	/// <summary>Draws the typing as it is now.</summary>
	public void Refresh()
	{
		for (int i = 0; i < _dots.Children.Count; i++)
		{
			((Border)_dots.Children[i]).BackgroundColor = i < _typing.Typed ? DinoTokens.Get(DinoTokens.Brand) : Colors.Transparent;
		}

		SemanticProperties.SetDescription(_dots, AppResources.PasscodeTypedSaid(_typing.Typed));
		_message.Text = Words(_typing);
		_message.FlowDirection = UiFlow.ForText(_message.Text);
		_pad.IsEnabled = _typing.SecondsLeft == 0; // the wait stops only the keys; a try being checked ignores them without a flash
		_pad.Opacity = _typing.SecondsLeft == 0 ? ResumeOpacity : WaitOpacity;
	}

	/// <summary>The line under the dots: nothing, "Not the right passcode", or the seconds to wait.</summary>
	public static string Words(PasscodeTyping typing) => typing.Line switch
	{
		PasscodeLine.Wrong => AppResources.Gate_WrongPasscode,
		PasscodeLine.Wait => AppResources.GatePasscodeWait(typing.SecondsLeft),
		_ => string.Empty,
	};

	private View Stacked(Label title, double top)
	{
		title.Margin = new Thickness(0, top, 0, 0);
		return new VerticalStackLayout { Spacing = 14, Children = { title, _dots, _message, _pad } };
	}

	private Grid Beside(Label title)
	{
		double padWidth = (GateLayout.PadColumns * GateLayout.ShortKeyWidth) + ((GateLayout.PadColumns - 1) * GateLayout.ShortKeyGap);
		var grid = new Grid { FlowDirection = UiFlow.Screen, ColumnSpacing = GateLayout.ShortColumnGap, ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(padWidth))] };
		grid.Add(new VerticalStackLayout { Spacing = 14, VerticalOptions = LayoutOptions.Center, Children = { title, _dots, _message } }, 0, 0);
		grid.Add(_pad, 1, 0);
		return grid;
	}
}
