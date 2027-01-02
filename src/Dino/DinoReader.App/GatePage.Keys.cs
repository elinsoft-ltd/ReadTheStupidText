using DinoReader.Core;

#if ANDROID
using Android.Views;
using NativeView = Android.Views.View;
#elif IOS
using CoreGraphics;
using Foundation;
using UIKit;
#endif

namespace DinoReader;

/// <summary>
/// Slice 774 part B: a keyboard fitted to a tablet types the answer, deletes and confirms, as the Windows window's keys do (<c>Platforms/Windows/DinoKeyboard.cs</c>). The digits come from the typed character, so 0-9 and the
/// language's own digits both work; the key then takes the same way as on Windows (<see cref="DinoKeyMap"/>, then <see cref="IDinoKeyTarget.Handle"/>). Also here: the text size the question is fitted to.
/// </summary>
public partial class GatePage
{
#if ANDROID || IOS
	// Only the answer's keys: the Space bar's hold and Esc stay the Windows window's.
	private bool HandleTypedKey(DinoKey key)
	{
		DinoKeyAction action = DinoKeyMap.Resolve(key, DinoScreen.Gate, textFieldFocused: false, keyDown: true);
		return action is DinoKeyAction.GateDigit or DinoKeyAction.GateErase or DinoKeyAction.GateSubmit && ((IDinoKeyTarget)this).Handle(action, key);
	}
#endif

#if ANDROID
	private UnhandledKeys? _unhandledKeys;
	private NativeView? _keyRoot;

	/// <summary>The system's font size, as MAUI draws the words.</summary>
	internal static double TextScale() => Platform.AppContext.Resources?.Configuration?.FontScale ?? 1;

	// The first key press gives the focus to the page's one focusable button, Back, so its keys are read there; a key no view took is read on the page.
	private void TakeKeyboard()
	{
		ReleaseKeyboard();
		foreach (Button back in new[] { BackButton, CardBack })
		{
			if (back.Handler?.PlatformView is NativeView native)
			{
				native.KeyPress += OnKeyPress;
			}
		}

		if (Handler?.PlatformView is NativeView root)
		{
			_keyRoot = root;
			_unhandledKeys = new UnhandledKeys(this);
			root.AddOnUnhandledKeyEventListener(_unhandledKeys);
		}
	}

	private void ReleaseKeyboard()
	{
		foreach (Button back in new[] { BackButton, CardBack })
		{
			if (back.Handler?.PlatformView is NativeView native)
			{
				native.KeyPress -= OnKeyPress;
			}
		}

		if (_keyRoot is not null && _unhandledKeys is not null)
		{
			_keyRoot.RemoveOnUnhandledKeyEventListener(_unhandledKeys);
		}

		_keyRoot = null;
		_unhandledKeys = null;
	}

	private void OnKeyPress(object? sender, NativeView.KeyEventArgs e) => e.Handled = OnNativeKey(e.Event);

	private bool OnNativeKey(KeyEvent? pressed)
	{
		if (pressed is not { Action: KeyEventActions.Down })
		{
			return false;
		}

		if (pressed.KeyCode is Keycode.Tab or Keycode.DpadUp or Keycode.DpadDown or Keycode.DpadLeft or Keycode.DpadRight)
		{
			_focusMovedByUser = _focusWalked = true; // Enter now belongs to the button the user went to
			return false;
		}

		DinoKey key = pressed.KeyCode switch
		{
			Keycode.Del => DinoKey.Backspace,
			Keycode.Enter or Keycode.NumpadEnter => DinoKey.Enter,
			_ => DinoKeyMap.DigitKeyOf((char)pressed.UnicodeChar),
		};
		return (key == DinoKey.Enter && pressed.RepeatCount > 0) || HandleTypedKey(key); // a held Enter answers once
	}

	// The pad is for fingers and for screen readers and switches (which need no keyboard focus); without this the first key press would put the focus, and then Enter, on a pad key.
	private static void KeepOffTheTabOrder(Button button) => button.HandlerChanged += (_, _) =>
	{
		if (button.Handler?.PlatformView is NativeView native)
		{
			native.Focusable = false;
		}
	};

	private sealed class UnhandledKeys(GatePage gate) : Java.Lang.Object, NativeView.IOnUnhandledKeyEventListener
	{
		public bool OnUnhandledKeyEvent(NativeView? v, KeyEvent? e) => gate.OnNativeKey(e);
	}
#elif IOS
	private KeyCatcher? _keyCatcher;

	/// <summary>The system's text size, as MAUI draws the words.</summary>
	internal static double TextScale()
	{
		const int Sample = 100;
		return UIFontMetrics.DefaultMetrics.GetScaledValue(Sample) / Sample;
	}

	// An empty view that takes the keyboard while the question shows. It is no text input, so no on-screen keyboard comes up.
	private void TakeKeyboard()
	{
		ReleaseKeyboard();
		if (Handler?.PlatformView is UIView page)
		{
			_keyCatcher = new KeyCatcher(this);
			page.AddSubview(_keyCatcher);
			_keyCatcher.BecomeFirstResponder();
		}
	}

	private void ReleaseKeyboard()
	{
		_keyCatcher?.ResignFirstResponder();
		_keyCatcher?.RemoveFromSuperview();
		_keyCatcher = null;
	}

	private bool OnNativeKey(UIKey? pressed)
	{
		if (pressed is null)
		{
			return false;
		}

		DinoKey key = pressed.KeyCode switch
		{
			UIKeyboardHidUsage.KeyboardDeleteOrBackspace => DinoKey.Backspace,
			UIKeyboardHidUsage.KeyboardReturnOrEnter or UIKeyboardHidUsage.KeypadEnter => DinoKey.Enter,
			_ => pressed.Characters is { Length: 1 } typed ? DinoKeyMap.DigitKeyOf(typed[0]) : DinoKey.Other,
		};
		return HandleTypedKey(key);
	}

	private static void KeepOffTheTabOrder(Button button)
	{
		// no-fallback: a pad key takes no keyboard focus on iPhone and iPad unless the user turned on Full Keyboard Access, which needs it
	}

	private sealed class KeyCatcher : UIView
	{
		private readonly WeakReference<GatePage> _gate; // the page owns this view: a strong way back would keep both alive

		public KeyCatcher(GatePage gate)
			: base(CGRect.Empty)
		{
			_gate = new WeakReference<GatePage>(gate);
			AccessibilityElementsHidden = true;
		}

		public override bool CanBecomeFirstResponder => true;

		public override void PressesBegan(NSSet<UIPress> presses, UIPressesEvent evt)
		{
			bool used = false;
			if (_gate.TryGetTarget(out GatePage? gate))
			{
				foreach (UIPress press in presses)
				{
					used |= gate.OnNativeKey(press.Key);
				}
			}

			if (!used)
			{
				base.PressesBegan(presses, evt);
			}
		}
	}
#else
	internal static double TextScale() => DesktopTips.TextScale;

	private void TakeKeyboard()
	{
		// no-fallback: the window's one keyboard hook (DinoKeyboard) already sends the gate its keys
	}

	private void ReleaseKeyboard()
	{
		// no-fallback: see TakeKeyboard
	}

	// Slice 235 part B: the keyboard types the digits, so Tab skips the pad; it stays a mouse and touch target. MAUI has no IsTabStop, so this is the native WinUI control's.
	private static void KeepOffTheTabOrder(Button button)
	{
#if WINDOWS
		button.HandlerChanged += (_, _) =>
		{
			if (button.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.Control native)
			{
				native.IsTabStop = false;
			}
		};
#endif
	}
#endif
}
