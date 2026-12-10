namespace DinoReader;

/// <summary>
/// The Windows head's sink for <see cref="PurchaseTrace"/> (Slice 567): a Store (Release) build has no rolling log, so the purchase lines go to
/// <c>purchase-trace.log</c> in the app data folder, next to <c>window-trace.log</c>, with the same cap of <see cref="MaxLines"/> lines. Plain .NET (the folder is passed in) so a unit test can run it. Never throws.
/// </summary>
internal static class PurchaseTraceFile
{
	internal const string FileName = "purchase-trace.log";

	internal const int MaxLines = 200;

	private static readonly object Gate = new();
	private static readonly HashSet<string> Trimmed = [];

	/// <summary>What <c>PurchaseTrace.Line</c> forwards on Windows (kept here, plain .NET, so a unit test reaches the real forwarding code).</summary>
	internal static void Line(Func<string> directory, string tag, string message) => Write(directory, $"{tag} {message}");

	// The folder is read through a provider inside the try, so a failed lookup (FileSystem.AppDataDirectory) can never break a purchase call.
	internal static void Write(Func<string> directory, string message)
	{
		try
		{
			string path = Path.Combine(directory(), FileName);
			string line = $"{DateTime.Now:HH:mm:ss.fff} {message}";
			lock (Gate)
			{
				TrimOnce(path);
				File.AppendAllText(path, line + Environment.NewLine);
			}
		}
		catch (Exception)
		{
			// no-fallback: the trace file is best effort and never breaks a purchase
		}
	}

	// Cut to the last MaxLines on the first write of a run only; purchase lines are few, so the file stays small within a run.
	private static void TrimOnce(string path)
	{
		if (!Trimmed.Add(path) || !File.Exists(path))
		{
			return;
		}

		string[] lines = File.ReadAllLines(path);
		File.WriteAllLines(path, lines.Skip(Math.Max(0, lines.Length - MaxLines)));
	}
}
