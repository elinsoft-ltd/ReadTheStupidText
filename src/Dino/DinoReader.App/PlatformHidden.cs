namespace DinoReader;

/// <summary>
/// Slice 601: hides or shows a view on its native side only. Setting a CollectionView's <c>IsVisible</c> made MAUI relist its cells on iOS (557 to 671 ms for the set, then a 1.2 to 1.7 s relayout that built every tile view again).
/// iOS and MacCatalyst: <c>UIView.Hidden</c> (no touch, not read by VoiceOver). Android: <c>Invisible</c>, not <c>Gone</c>, so the layout slot stays (no touch, no accessibility).
/// Other heads (Windows desktop) keep <c>IsVisible</c>. The caller keeps the state in its own field and calls <see cref="Apply"/> again when the view's handler changes, because a new native view starts shown.
/// </summary>
internal static class PlatformHidden
{
	/// <summary>Sets the hidden state of <paramref name="element"/>'s native view; nothing when it has no handler yet (the handler-changed re-apply covers that).</summary>
	internal static void Apply(VisualElement element, bool hidden)
	{
#if IOS || MACCATALYST
		if (element.Handler?.PlatformView is UIKit.UIView view && view.Hidden != hidden)
		{
			view.Hidden = hidden;
		}
#elif ANDROID
		if (element.Handler?.PlatformView is Android.Views.View view)
		{
			Android.Views.ViewStates state = hidden ? Android.Views.ViewStates.Invisible : Android.Views.ViewStates.Visible;
			if (view.Visibility != state)
			{
				view.Visibility = state;
			}
		}
#else
		if (element.IsVisible == hidden)
		{
			element.IsVisible = !hidden;
		}
#endif
	}
}
