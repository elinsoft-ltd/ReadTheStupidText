namespace DinoReader.Testing;

/// <summary>
/// Slice 629: the device flows' stand-in for the push service. A test install is never <see cref="NewBooksPushController.Available"/> (production only), so the ask page could not be driven at all;
/// with this on, the page, the step and the switch behave as on a real phone whose answer is fixed, and nothing ever reaches Firebase. Release builds have no way to turn it on.
/// </summary>
internal static class NewBooksPushFake
{
#if DEBUG
	private const string ModeKey = "dino.test.push";
	public const string Allow = "allow";
	public const string Deny = "deny";

	/// <summary>Slice 709: the phone allows notifications and joining the topic never ends, as on a dead connection.</summary>
	public const string Stall = "stall";

	/// <summary>"allow", "deny" or "stall" while the fake is on, empty when it is off.</summary>
	public static string Mode => Preferences.Default.Get(ModeKey, string.Empty);

	public static bool On => Mode.Length > 0;

	public static bool Allows => Mode is Allow or Stall;

	public static Task SubscribeAsync() => Mode == Stall ? new TaskCompletionSource().Task : Task.CompletedTask;

	public static void Set(string mode) => Preferences.Default.Set(ModeKey, mode);

	public static void Off() => Preferences.Default.Remove(ModeKey);
#else
	public static bool On => false;

	public static bool Allows => false;

	public static Task SubscribeAsync() => Task.CompletedTask;
#endif
}
