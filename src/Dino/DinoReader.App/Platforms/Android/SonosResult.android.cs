using Android.App;
using Android.Content;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The link's activity result for the Sonos app (Slice 766 item 4): Sonos starts Dino for a result, inside its own task, and reads three extras from it instead of a callback address.
/// </summary>
internal static class SonosResult
{
	/// <summary>The activity that shows <paramref name="page"/> when a Sonos app waits for its result, else null. Not the current activity: a second Dino activity can be alive in the same process.</summary>
	public static Activity? WaitingHostOf(Page page) =>
		page.Window?.Handler?.PlatformView is Activity host && SonosLink.IsSonosApp(host.CallingActivity?.PackageName) ? host : null;

	/// <summary>Sets the result on <paramref name="host"/>; Sonos gets it when the activity finishes.</summary>
	public static void Set(Activity host, SonosHandBack handBack)
	{
		var result = new Intent();
		result.PutExtra(SonosLink.CallbackPathExtra, handBack.CallbackPath);
		result.PutExtra(SonosLink.CodeExtra, handBack.Code);
		result.PutExtra(SonosLink.StateExtra, handBack.State);
		host.SetResult(Result.Ok, result);
	}
}
