namespace DinoReader;

/// <summary>
/// Slice 481 (review 1 #4): while a recording runs only Stop works, so the iOS edge swipe that pops the page is switched off for that time; Android's system back and Windows' Esc are refused in RecordPage.
/// Other platforms have no such gesture and do nothing. Slice 598 item 10: a locked playlist reading screen switches it off the same way (the page that did gives it back).
/// </summary>
internal static partial class RecordSwipeBack
{
	/// <summary>False turns the edge swipe off (a recording is running), true gives it back.</summary>
	public static void Allow(bool allowed) => ApplyPlatform(allowed);

	/// <summary>Slice 741: an ordinary reading page switches off only the swipe from anywhere (iOS 26), never the screen edge; it gives it back when it is covered or left. Never frees what <see cref="Allow"/> holds.</summary>
	public static void HoldContent(object page, bool held) => ApplyContentPlatform(page, held);

	static partial void ApplyPlatform(bool allowed);

	static partial void ApplyContentPlatform(object page, bool held);
}
