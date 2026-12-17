using UIKit;

namespace DinoReader;

/// <summary>
/// Slice 646 item 7 (and the night page of item 1): MAUI sets the window's interface style from the pinned Light <c>UserAppTheme</c>, so the window's traits (and so
/// <c>PlatformAppTheme</c>) stay Light on iOS whatever the phone says. The window scene itself carries the phone's real style, so it is read from there, and
/// <see cref="SystemTheme.Raise"/> is called when that style changes (mirrors MainActivity.OnConfigurationChanged on Android and the UISettings event on Windows).
/// </summary>
internal static class IosSystemTheme
{
	private static bool _lastDark;

	/// <summary>Registers the reader; called once at launch.</summary>
	public static void Install()
	{
		SystemTheme.RegisterReader(ReadIsDark);
		_lastDark = ReadIsDark();
	}

	/// <summary>True when the phone is in dark mode: the connected scene's own style, else the main screen's; neither is touched by MAUI's window override.</summary>
	public static bool ReadIsDark()
	{
		UIWindowScene? scene = UIApplication.SharedApplication.ConnectedScenes.OfType<UIWindowScene>().FirstOrDefault();
		UIUserInterfaceStyle style = scene?.TraitCollection.UserInterfaceStyle ?? UIScreen.MainScreen.TraitCollection.UserInterfaceStyle;
		return style == UIUserInterfaceStyle.Dark;
	}

	/// <summary>Raises <see cref="SystemTheme.Raise"/> when the style differs from the last one seen; the scene callbacks call it on every trait, size and activation change.</summary>
	public static void Check()
	{
		bool dark = ReadIsDark();
		if (dark == _lastDark)
		{
			return;
		}

		_lastDark = dark;
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Theme] iOS system style changed, dark={dark}");
#endif
		SystemTheme.Raise();
	}
}
