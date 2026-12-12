#if DEBUG
using Sirous.Reading.Mobile.Shared.Testing;

namespace DinoReader.Testing;

/// <summary>
/// Slice 538 item 23 (the Slice 528 follow-up): <c>open-link url=&lt;link&gt;</c> opens a link in this app only. Maestro's <c>openLink</c> has no package option, so with the store build and the Debug
/// build both installed Android asks "Open with"; this starts the VIEW intent with <c>SetPackage(own package)</c>, so no chooser can appear. Android only; iOS and Windows log <c>failed unsupported</c>
/// (iOS keeps <c>openLink</c>). Only <c>OpenLinkPlan</c>'s links are accepted. Outcome: <c>HOOK open-link ok</c> or <c>HOOK open-link failed &lt;reason&gt;</c>.
/// </summary>
internal static partial class DinoTestCommands
{
	private const string OpenLinkName = "open-link";
	private const string OpenLinkUrlKey = "url";

	private static string OpenLinkHook(TestHookCommand command)
	{
		string url = command.Get(OpenLinkUrlKey, string.Empty);
		if (!OpenLinkPlan.TryAccept(url, out string error))
		{
			Log($"{OpenLinkName} failed {error}");
			return StartedOutcome;
		}

#if ANDROID
		StartOwnViewIntent(url);
#else
		Log($"{OpenLinkName} failed unsupported");
#endif
		return StartedOutcome;
	}

#if ANDROID
	private static void StartOwnViewIntent(string url)
	{
		try
		{
			Android.Content.Context context = Platform.CurrentActivity ?? Android.App.Application.Context;
			var intent = new Android.Content.Intent(Android.Content.Intent.ActionView, Android.Net.Uri.Parse(url));
			intent.SetPackage(context.PackageName);
			intent.AddFlags(Android.Content.ActivityFlags.NewTask);
			context.StartActivity(intent);
			Log($"{OpenLinkName} ok");
		}
		catch (Exception ex)
		{
			// no-fallback: Debug test hook, logs the fault
			Log($"{OpenLinkName} failed {TestHookLog.FaultSummary(ex)}");
		}
	}
#endif
}
#endif
