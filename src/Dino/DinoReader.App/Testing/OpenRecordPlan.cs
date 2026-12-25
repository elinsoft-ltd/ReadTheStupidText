#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>
/// Pure part of the Debug <c>open-record id=&lt;book&gt;</c> hook (Slice 444 B2): which book it opens, and the log lines .github/scripts/ios-sim-duo-inner-shots.sh waits for
/// (<c>HOOK open-record opened &lt;id&gt;</c>, <c>HOOK open-record failed &lt;reason&gt;</c>).
/// </summary>
internal static class OpenRecordPlan
{
	internal const string Name = "open-record";

	/// <summary>Reads the <c>id</c> word: false (with the reason) when it is missing or blank.</summary>
	internal static bool TryReadId(string text, out string id, out string error)
	{
		id = text.Trim();
		error = id.Length == 0 ? "no id" : string.Empty;
		return id.Length > 0;
	}

	internal static string Opened(string id) => $"{Name} opened {id}";

	internal static string Failed(string reason) => $"{Name} failed {reason}";
}
#endif
