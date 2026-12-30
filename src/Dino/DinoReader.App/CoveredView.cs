namespace DinoReader;

/// <summary>Slice 769 B1: hides a covered view, with its children, from TalkBack and VoiceOver, and brings it back. On Windows MAUI ignores the property, so Narrator and UI Automation still read a covered page (Slice 780: known, not fixed here).</summary>
internal static class CoveredView
{
	public static void SetHidden(View view, bool hidden)
	{
		AutomationProperties.SetExcludedWithChildren(view, hidden);
#if ANDROID
		// MAUI writes NoHideDescendants for true but nothing for false (its AutomationPropertiesProvider, on the handler's PlatformView), so Android is put back by hand. Without a native view yet, the native default stays.
		if (!hidden && view.Handler?.PlatformView is global::Android.Views.View { ImportantForAccessibility: global::Android.Views.ImportantForAccessibility.NoHideDescendants } native)
		{
			native.ImportantForAccessibility = global::Android.Views.ImportantForAccessibility.Auto;
		}
#endif
	}
}
