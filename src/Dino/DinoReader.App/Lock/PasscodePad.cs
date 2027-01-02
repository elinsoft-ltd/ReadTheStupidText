using DinoReader.Core;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>
/// Slice 826 B4: the number pad of the board PassMake: 3 columns, keys 1-9, then 0 in the middle and Delete on the right, 54 high, gap 9. Keys show the language's own digits (Slice 803) and hand over 0-9 only.
/// It never mirrors (Decision 100). A key press is never counted: it would be a digit of the passcode. Key ids: <c>PasscodeKey0</c> to <c>PasscodeKey9</c> and <c>PasscodeDelete</c>.
/// </summary>
internal sealed class PasscodePad : Grid
{
	private const double KeyHeight = 54;
	private const double KeyGap = 9;
	private const int Columns = 3;
	private const int DigitsBeforeZero = 9;
	private const double KeyCorner = 16;
	private const double KeyEdge = 2;
	private const string EdgeColour = "#e6e0d4";

	public PasscodePad()
	{
		FlowDirection = UiFlow.Screen;
		ColumnSpacing = KeyGap;
		RowSpacing = KeyGap;
		for (int n = 1; n <= 9; n++)
		{
			this.Add(DigitKey(n));
		}

		this.Add(DigitKey(0));
		this.Add(DeleteKey());
		Arrange(Columns, KeyGap, KeyHeight);
	}

	/// <summary>Slice 826 D5: the keys in this many columns, so the lock can keep an open foldable's crease in a gap and fit a phone held sideways. In three columns 0 stands in the middle, as the board draws it.</summary>
	public void Arrange(int columns, double gap, double keyHeight)
	{
		ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
		ColumnSpacing = gap;
		RowSpacing = Math.Min(gap, KeyGap);
		int skipped = columns == Columns ? 1 : 0; // the empty cell before 0
		RowDefinitions = [.. Enumerable.Range(0, OnboardingLayout.RowsFor(Children.Count + skipped, columns)).Select(_ => new RowDefinition(GridLength.Auto))];
		for (int i = 0; i < Children.Count; i++)
		{
			var key = (Button)Children[i];
			GridCell cell = OnboardingLayout.CellOf(i < DigitsBeforeZero ? i : i + skipped, columns);
			SetRow((BindableObject)key, cell.Row);
			SetColumn((BindableObject)key, cell.Column);
			key.HeightRequest = keyHeight;
			key.MinimumHeightRequest = keyHeight;
		}
	}

	/// <summary>A digit key was pressed: '0' to '9', never the language's own shape.</summary>
	public event Action<char>? DigitPressed;

	public event Action? DeletePressed;

	// Each key is a real Button (every platform exposes it as a pressable button, named by its face), styled like the flat key of the design.
	private Button DigitKey(int number)
	{
		Button key = Face(AppResources.PasscodeDigit(number), 24, white: true);
		key.AutomationId = $"PasscodeKey{number}";
		key.Clicked += (_, _) => DigitPressed?.Invoke((char)('0' + number)); // no-tap-count: a key press is a digit of the passcode and is never counted
		return key;
	}

	private Button DeleteKey()
	{
		Button key = Face(AppResources.Common_Delete, 16, white: false);
		key.AutomationId = "PasscodeDelete"; // a key reads its own face (its text) when focused, as a key does; what is typed is never said
		key.Clicked += (_, _) => DeletePressed?.Invoke(); // no-tap-count: Delete takes back a digit of the passcode and is never counted
		return key;
	}

	private static Button Face(string text, double fontSize, bool white)
	{
		var face = new Button
		{
			Text = text,
			FontSize = fontSize,
			FontAttributes = FontAttributes.Bold,
			TextColor = DinoTokens.Get(DinoTokens.Ink),
			HeightRequest = KeyHeight,
			MinimumHeightRequest = KeyHeight,
			Padding = 0,
			BorderWidth = 0,
			CornerRadius = (int)KeyCorner,
			BackgroundColor = white ? Colors.White : Colors.Transparent,
			FlowDirection = UiFlow.ForText(text),
		};
		if (white)
		{
			face.Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(EdgeColour)), Offset = new Point(0, KeyEdge), Radius = 0, Opacity = 1 };
		}

		return face;
	}
}
