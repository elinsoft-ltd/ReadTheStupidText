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
		_lastDark = ReadIsDark(); // no scene yet at launch: false; WillConnect's Check() raises Changed when the phone is dark
	}

	/// <summary>
	/// True when the phone is in dark mode: the connected scene's own style (not touched by MAUI's window override). Before a scene is connected (only at launch, before
	/// <c>SceneDelegate.WillConnect</c>, which then calls <see cref="Check"/>) it is the last style seen, false until a scene was read; the main screen is not used (obsoleted on iOS 26, CA1422).
	/// </summary>
	public static bool ReadIsDark()
	{
		UIWindowScene? scene = UIApplication.SharedApplication.ConnectedScenes.OfType<UIWindowScene>().FirstOrDefault();
		return scene is null ? _lastDark : scene.TraitCollection.UserInterfaceStyle == UIUserInterfaceStyle.Dark;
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
