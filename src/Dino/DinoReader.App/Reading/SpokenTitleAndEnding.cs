using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader;

/// <summary>
/// Slice 485: the narrator's title and ending lines as pieces of a read. The title clip plays before the first page only when the read starts from page 1 (over the cover page); the ending clip plays
/// after the last story page, before the back cover. A read from the middle plays no title, and a line with no clip is skipped, so a book or language without the clips reads as it always did. The two
/// lines sit outside the story's text (before its first character and after its last) so no highlight, take or recorded page ever claims them. Plain .NET, so the order is unit-tested.
/// </summary>
public static class SpokenTitleAndEnding
{
	/// <summary>The title's place: before every character of the story.</summary>
	public const int BeforeStory = -1;

	/// <summary>The ending's place: after every character of the story.</summary>
	public const int AfterStory = int.MaxValue;

	private const string NoVoiceId = "";

	/// <summary>Marks a segment as the title or ending line (carried inside the clip marker), so the session plays it without moving the highlight.</summary>
	public sealed record LineTag(SpokenLine Line) : IVoicedAudioTransform
	{
		public string CacheTag => $"spoken-{Line}";

		public float Pace => VoicedAudio.DefaultPace;

		public TimeSpan SentenceGap => VoicedAudio.DefaultSentenceGap;

		public float[] Apply(float[] samples, int sampleRate) => samples;
	}

	/// <summary>The segment that plays <paramref name="clipPath"/> as the title or ending line; null when the pack has no clip for it (the line is skipped).</summary>
	public static VoicedSegment? SegmentOf(SpokenLine line, string text, string? clipPath)
	{
		if (clipPath is null || line == SpokenLine.NowStory)
		{
			return null; // the now-story line is Slice 598's: this slice only makes the clip findable
		}

		int at = line == SpokenLine.Title ? BeforeStory : AfterStory;
		return new VoicedSegment(text, NoVoiceId, at, at, at, new PremadeClipMarker(new LineTag(line), clipPath));
	}

	/// <summary>True for the title or ending segment of a read.</summary>
	public static bool IsSpokenLine(VoicedSegment segment) => (segment.Transform as PremadeClipMarker)?.Inner is LineTag;

	/// <summary>The pieces of a read in order: the title (only when the read <paramref name="fromFirstPage"/>), the story's pieces, then the ending. A missing line is left out.</summary>
	public static IReadOnlyList<VoicedSegment> Surround(IReadOnlyList<VoicedSegment> pieces, bool fromFirstPage, VoicedSegment? title, VoicedSegment? ending)
	{
		var read = new List<VoicedSegment>(pieces.Count + 2);
		if (fromFirstPage && title is { } opening)
		{
			read.Add(opening);
		}

		read.AddRange(pieces);
		if (ending is { } closing)
		{
			read.Add(closing);
		}

		return read;
	}
}
