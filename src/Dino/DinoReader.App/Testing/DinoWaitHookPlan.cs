#if DEBUG || DINO_TEST_BOOKS
namespace DinoReader.Testing;

/// <summary>What the <c>dino-wait</c> Debug hook (Slice 498) is asked to do.</summary>
public enum DinoWaitAction
{
	Show,
	Hide,
}

/// <summary>Slice 498: the arguments of the Debug hook <c>dino-wait [mode=show|off]</c>, apart from the app's controls so it is unit tested.</summary>
public static class DinoWaitHookPlan
{
	public const string Name = "dino-wait";
	private const string ShowMode = "show";
	private const string OffMode = "off";

	/// <summary>No mode means show; an unknown mode is null.</summary>
	public static DinoWaitAction? ActionOf(string mode) => mode switch
	{
		"" or ShowMode => DinoWaitAction.Show,
		OffMode => DinoWaitAction.Hide,
		_ => null,
	};
}
#endif
