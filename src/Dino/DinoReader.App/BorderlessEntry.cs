using Microsoft.Maui.Handlers;

namespace DinoReader;

/// <summary>
/// Slice 776 part A: a text field with no platform frame or underline, for a field that sits in a frame the page draws itself (the search pill).
/// A type of its own so the chrome reset touches no other Entry; all its colours are set where it is used (the implicit Entry style does not reach it).
/// </summary>
public sealed class BorderlessEntry : Entry
{
	static BorderlessEntry() => EntryHandler.Mapper.AppendToMapping(nameof(BorderlessEntry), (handler, view) =>
	{
		if (view is BorderlessEntry)
		{
			RemoveFrame(handler);
		}
	});

	private static void RemoveFrame(IEntryHandler handler)
	{
#if ANDROID
		handler.PlatformView.Background = null;
#elif IOS
		handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
		Microsoft.UI.Xaml.Thickness none = new(0);
		handler.PlatformView.BorderThickness = none;
		// The focused state takes its thickness from these theme resources, not from the property above.
		handler.PlatformView.Resources["TextControlBorderThemeThickness"] = none;
		handler.PlatformView.Resources["TextControlBorderThemeThicknessFocused"] = none;
#endif
	}
}
