using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader;

/// <summary>
/// Slice 485: the narrator's title and ending lines as pieces of a read. The title clip plays before the first page only when the read starts from page 1 (over the front cover, or page 1 of a book without one); the ending clip plays
/// after the last story page, over the back cover (Slice 814). A read from the middle plays no title, and a line with no clip is skipped, so a book or language without the clips reads as it always did. The two
/// lines sit outside the story's text (before its first character and after its last) so no highlight, take or recorded page ever claims them. Plain .NET, so the order is unit-tested.
/// </summary>
public static class SpokenTitleAndEnding
{
	/// <summary>The title's place: before every character of the story.</summary>
	public const int BeforeStory = -1;

	/// <summary>The ending's place: after every character of the story.</summary>
	public const int AfterStory = int.MaxValue;

	private const string NoVoiceId = "";

	/// <summary>Slice 486: the family's own clip of a line: which one it is in the book and the file it plays.</summary>
	public sealed record FamilyClip(StoryClipKey Key, string Path);

	/// <summary>Marks a segment as the title or ending line (carried inside the clip marker), so the session plays it without moving the highlight.</summary>
	/// <remarks>Slice 486: <paramref name="Family"/> is set when the clip is the family's own, and <paramref name="Narrator"/> is then the narrator's segment of the line (null when there is none), played instead when the family's file will not play.</remarks>
	public sealed record LineTag(SpokenLine Line, StoryClipKey? Family = null, VoicedSegment? Narrator = null) : IVoicedAudioTransform
	{
		public string CacheTag => $"spoken-{Line}";

		public float Pace => VoicedAudio.DefaultPace;

		public TimeSpan SentenceGap => VoicedAudio.DefaultSentenceGap;

		public float[] Apply(float[] samples, int sampleRate) => samples;
	}

	/// <summary>The segment that plays <paramref name="clipPath"/> as the title or ending line; null when the pack has no clip for it (the line is skipped).</summary>
	public static VoicedSegment? SegmentOf(SpokenLine line, string text, string? clipPath)
	{
		if (clipPath is null)
		{
			return null;
		}

		int at = line == SpokenLine.Ending ? AfterStory : BeforeStory; // Slice 598: "Now, the story of ..." opens a later playlist book in the name's place
		return new VoicedSegment(text, NoVoiceId, at, at, at, new PremadeClipMarker(new LineTag(line), clipPath));
	}

	/// <summary>Slice 486: the segment a line of the read plays: the family's own clip when there is one, else the <paramref name="narrator"/>'s, else null (the line is left out).
	/// A family title is the book's name, so it also opens a later playlist book in place of the narrator's "Now, the story of ...".</summary>
	public static VoicedSegment? Choose(SpokenLine line, FamilyClip? family, VoicedSegment? narrator)
	{
		if (family is null)
		{
			return narrator;
		}

		SpokenLine said = line == SpokenLine.Ending ? SpokenLine.Ending : SpokenLine.Title;
		int at = said == SpokenLine.Ending ? AfterStory : BeforeStory;
		return new VoicedSegment(narrator?.Text ?? string.Empty, NoVoiceId, at, at, at, new PremadeClipMarker(new LineTag(said, family.Key, narrator), family.Path));
	}

	/// <summary>What the segment says and whose voice it is, or null for a piece of the story.</summary>
	public static LineTag? TagOf(VoicedSegment segment) => (segment.Transform as PremadeClipMarker)?.Inner as LineTag;

	/// <summary>True for the title or ending segment of a read.</summary>
	public static bool IsSpokenLine(VoicedSegment segment) => TagOf(segment) is not null;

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
