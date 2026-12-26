namespace DinoReader;

/// <summary>
/// Slice 470 P3 and P4: what the phone's push service does, one file per platform in <c>Platforms/</c> (Android: Firebase Messaging; iOS: Firebase over Apple's push service; Windows: nothing, the Windows head gets the takeover only).
/// <see cref="Available"/> is false when the build carries no Firebase config (<c>google-services.json</c> or <c>GoogleService-Info.plist</c> not added yet) or the head has no push: every other call is then never made.
/// Nothing here runs before a grown-up said yes on the ask page or the Settings switch, except <see cref="Install"/> (which sets up and asks for nothing).
/// </summary>
internal static partial class NewBooksPushPlatform
{
	/// <summary>The id of the Android channel "New books" (the manifest names it as FCM's default channel).</summary>
	internal const string ChannelId = "new_books";

	/// <summary>Start-up set-up that never prompts: Android's channel, iOS's Firebase configuration and notification delegate. Safe to call when <see cref="Available"/> is false.</summary>
	public static partial void Install();

	public static partial bool Available();

	/// <summary>True when the phone lets the app show notifications right now.</summary>
	public static partial Task<bool> PhoneAllowsAsync();

	/// <summary>Asks the phone for permission (its own pop-up, only ever from a grown-up's yes); true when allowed.</summary>
	public static partial Task<bool> RequestPermissionAsync();

	/// <summary>How long one call to the push service is awaited; a call that is not done by then counts as failed and is retried at the next start.</summary>
	internal static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(15);

	/// <summary>After a yes, and at every start with a yes: Firebase's auto-init on (the manifest and Info.plist switch it off, so no token exists before a yes) and, on iOS, the registration for remote notifications.</summary>
	public static partial Task EnableAsync();

	/// <summary>Firebase's auto-init off again, so a no leaves no new token behind.</summary>
	public static partial void Disable();

	/// <summary>Joins <paramref name="topic"/>; completes when the service accepted it and throws when it did not (no network, a timeout), so the caller keeps the topic "not joined" and tries again at the next start.</summary>
	public static partial Task SubscribeAsync(string topic);

	/// <summary>Leaves <paramref name="topic"/>; completes only when the service did it.</summary>
	public static partial Task UnsubscribeAsync(string topic);

	/// <summary>Deletes the phone's Firebase token and installation (and, on iOS, its messaging data) when the switch goes off; completes only when it was done.</summary>
	public static partial Task DeleteTokenAsync();

	/// <summary>Slice 744, iOS only: deletes the Firebase installation an older version made on a "no"; makes none, and completes when there was none. Android never made one on a no.</summary>
	public static partial Task DeleteLeftoverInstallationAsync();
}
