using DinoReader.Core;
using DinoReader.Core;
using DinoReader.Resources.Strings;

namespace DinoReader;

/// <summary>A Button whose platform minimum height is removed (Android keeps 48 dp however small <c>MinimumHeightRequest</c> is), so a key or pill is as tall as it is asked to be. Slice 830 part B.</summary>
public sealed class TightButton : Button;

/// <summary>Slice 830 part B: drops the Android minimum height and vertical insets (and the Windows minimum height) of a <see cref="TightButton"/>, as <c>RowButtonChrome</c> does for a settings row.</summary>
internal static class TightButtonChrome
{
	private static bool _registered;

	public static void EnsureRegistered()
	{
		if (_registered)
		{
			return;
		}

		_registered = true;
		Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(nameof(TightButtonChrome), (handler, view) =>
		{
			if (view is TightButton)
			{
				Reset(handler);
			}
		});
	}

	private static void Reset(Microsoft.Maui.Handlers.IButtonHandler handler)
	{
#if ANDROID
		if (handler.PlatformView is Google.Android.Material.Button.MaterialButton button)
		{
			button.InsetTop = 0;
			button.InsetBottom = 0;
			button.SetMinimumHeight(0);
			button.SetMinHeight(0);
		}
#elif WINDOWS
		if (handler.PlatformView is Microsoft.UI.Xaml.Controls.Button button)
		{
			button.MinHeight = 0;
		}
#endif
	}
}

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
	private const double DeleteSize = 16;
	private const double DeleteSpare = 4;
	private Button? _delete;
	private const string EdgeColour = "#e6e0d4";

	public PasscodePad()
	{
		TightButtonChrome.EnsureRegistered();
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
		Button key = Face(AppResources.Common_Delete, DeleteSize, white: false);
		_delete = key;
		SizeChanged += (_, _) => FitDelete(); // Slice 830 part B batch 3 (H3): the word shrinks to its key, never loses letters
		key.AutomationId = "PasscodeDelete"; // a key reads its own face (its text) when focused, as a key does; what is typed is never said
		key.Clicked += (_, _) => DeletePressed?.Invoke(); // no-tap-count: Delete takes back a digit of the passcode and is never counted
		return key;
	}

	private void FitDelete()
	{
		if (_delete is null || Width <= 0 || Children.Count == 0)
		{
			return;
		}

		int columns = Math.Max(1, ColumnDefinitions.Count);
		double room = ((Width - ((columns - 1) * ColumnSpacing)) / columns) - DeleteSpare;
		double size = GateLayout.LineSize(_delete.Text, DeleteSize, room, GatePage.TextScale());
		if (Math.Abs(_delete.FontSize - size) > 0.05)
		{
			_delete.FontSize = size;
		}
	}

	private static Button Face(string text, double fontSize, bool white)
	{
		var face = new TightButton
		{
			Text = text,
			FontSize = fontSize,
			FontAttributes = FontAttributes.Bold,
			TextColor = DinoTokens.Get(DinoTokens.Ink),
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
