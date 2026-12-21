#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>
/// Slice 690 item 1 (pure part of the Debug layout trace): which element raised the layout events of a burst. Each element is counted under a key (type, AutomationId, depth in the page's tree) for
/// its measure invalidations and its size changes; <see cref="TakeTop"/> returns the busiest keys as one text and starts the next count. A measure invalidation also reaches the ancestors, so among
/// equal counts the deepest key is the one that started it; a size change that repeats means a parent keeps giving the element another size.
/// </summary>
internal sealed class LayoutSourceTally
{
	internal const int TopCount = 5;

	private readonly Dictionary<string, (int Measure, int Size, int Depth)> _counts = [];

	/// <summary>One more measure invalidation (<paramref name="measure"/>) or size change of the element under <paramref name="key"/>.</summary>
	internal void Record(string key, int depth, bool measure)
	{
		_counts.TryGetValue(key, out var seen);
		_counts[key] = measure ? seen with { Measure = seen.Measure + 1, Depth = depth } : seen with { Size = seen.Size + 1, Depth = depth };
	}

	/// <summary>Key: <c>Type#AutomationId@depth</c> (no id: <c>Type@depth</c>).</summary>
	internal static string KeyOf(string typeName, string? automationId, int depth) =>
		string.IsNullOrEmpty(automationId) ? $"{typeName}@{depth}" : $"{typeName}#{automationId}@{depth}";

	/// <summary>The busiest keys, most measure invalidations first, the deeper one first among equals, as <c>Key m=12 s=3; ...</c>; empty when nothing was counted. The counts start again from zero.</summary>
	internal string TakeTop()
	{
		string top = string.Join("; ", _counts
			.OrderByDescending(pair => pair.Value.Measure)
			.ThenByDescending(pair => pair.Value.Size)
			.ThenByDescending(pair => pair.Value.Depth)
			.Take(TopCount)
			.Select(pair => $"{pair.Key} m={pair.Value.Measure} s={pair.Value.Size}"));
		_counts.Clear();
		return top;
	}

	/// <summary>The log line: <c>[Layout] source page=GalleryPage passes=640 top=...</c>.</summary>
	internal static string Format(string pageName, int passes, string top) => $"[Layout] source page={pageName} passes={passes} top={top}";
}
#endif
