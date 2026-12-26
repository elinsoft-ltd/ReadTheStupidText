namespace DinoReader;

// Slice 470: the Windows head gets the takeover only, no push (owner, RefineScope Q1): Available() is false, so the offer and the Settings switch never show and nothing below is called.
internal static partial class NewBooksPushPlatform
{
	public static partial void Install()
	{
		// no push on this head
	}

	public static partial bool Available() => false;

	public static partial Task<bool> PhoneAllowsAsync() => Task.FromResult(false);

	public static partial Task<bool> RequestPermissionAsync() => Task.FromResult(false);

	public static partial Task EnableAsync() => Task.CompletedTask;

	public static partial void Disable()
	{
		// no push on this head
	}

	public static partial Task SubscribeAsync(string topic) => Task.CompletedTask;

	public static partial Task UnsubscribeAsync(string topic) => Task.CompletedTask;

	public static partial Task DeleteTokenAsync() => Task.CompletedTask;

	public static partial Task DeleteLeftoverInstallationAsync() => Task.CompletedTask;
}
