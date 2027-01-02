namespace DinoReader;

/// <summary>
/// Slice 831 item 4: a tap on a label or a border is not reached by the Windows keyboard. <see cref="Make"/> makes its native view a tab stop that Enter (and Space) presses, as a
/// button is, and draws a ring while it holds the focus. Other platforms have no keyboard focus to give: nothing changes there.
/// </summary>
internal static class KeyboardTap
{
	/// <summary>The control the tap is on; <paramref name="press"/> is the one handler the tap recogniser runs too.</summary>
	public static void Make(View view, Action press)
	{
#if WINDOWS
		void Wire()
		{
			if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement element)
			{
				return;
			}

			element.IsTabStop = true;
			element.AddHandler(Microsoft.UI.Xaml.UIElement.KeyDownEvent, new Microsoft.UI.Xaml.Input.KeyEventHandler((_, e) => OnKey(e, press)), true);
			element.GotFocus += (_, _) => Ring(view, true);
			element.LostFocus += (_, _) => Ring(view, false);
		}

		view.HandlerChanged += (_, _) => Wire();
		Wire();
#endif
	}

#if WINDOWS
	private static void OnKey(Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e, Action press)
	{
		if (e.KeyStatus.WasKeyDown || (e.Key != Windows.System.VirtualKey.Enter && e.Key != Windows.System.VirtualKey.Space))
		{
			return; // a held key presses once
		}

		e.Handled = true;
		press();
	}

	private static readonly Color RingColor = Color.FromArgb("#5B57E8");

	// A border shows the ring as its own stroke (as RecordFocus does); a label as a background tint, so neither moves.
	private static void Ring(View view, bool on)
	{
		if (view is Border border)
		{
			border.Stroke = new SolidColorBrush(on ? RingColor : Color.FromArgb("#e6dcc8"));
			border.StrokeThickness = on ? 3 : 1.5;
		}
		else if (view is Label label)
		{
			label.BackgroundColor = on ? RingColor.WithAlpha(0.15f) : Colors.Transparent;
		}
	}
#endif
}
