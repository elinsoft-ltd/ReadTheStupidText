using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

// Slice 486: the title and the ending of ReadingSession in the family's own voice: which clip a read plays for them, saying them around a page that is a whole recording (such a page is never voiced, so nothing else would), and what
// happens when the family's clip will not play.
public sealed partial class ReadingSession
{
	private const double FamilyRate = 1; // a family's clip plays as it was said, like its recorded pages: the reading speed is the book's own clips' only

	/// <summary>A title or ending clip started playing: the book, the line, whether it is the family's own clip, and the reading language. Raised on the main thread.</summary>
	public event Action<Story, SpokenLine, bool, string>? LineSpoken;

	// The family's own clip of a line for a read in this language, or null for the narrator's. A clip whose file is gone is reported once and left out for the session, like a page's.
	private SpokenTitleAndEnding.FamilyClip? FamilyLineOf(Story story, string reading, SpokenLine line)
	{
		if (StoryRecordings.PlayingLine(story, line, reading) is not { } key || !ClipStands(key))
		{
			return null;
		}

		string? path = _library.TryResolveFile(story.Id, StoryRecordings.FileOf(story, key, name => FileExists(story.Id, name)));
		if (path is not null && File.Exists(path))
		{
			return new SpokenTitleAndEnding.FamilyClip(key, path);
		}

		NoteLineUnplayable(key, "missing");
		return null;
	}

	private bool HasFamilyLine(Story story) =>
		StoryRecordings.PlayingLine(story, SpokenLine.Title, _reading) is not null || StoryRecordings.PlayingLine(story, SpokenLine.Ending, _reading) is not null;

	private void NoteLineUnplayable(StoryClipKey key, string how)
	{
		_unplayable.Add(key);
		RecordedClipLog($"[RecordedClip] {how} line {key.Line}");
		ReportRecordingUnplayable();
	}

	// What a voiced read needs to know about its two lines. Worked out on the main thread, before the voicing goes to a worker.
	private StoryVoicing.VoiceWhy LinesOf(Story story, string reading, int fromPosition, bool openingSaid)
	{
		bool opens = fromPosition == 0 && !openingSaid;
		return new StoryVoicing.VoiceWhy
		{
			OpeningLine = OpeningLine,
			OpeningSaid = openingSaid,
			FamilyTitle = opens ? FamilyLineOf(story, reading, SpokenLine.Title) : null,
			FamilyEnding = FamilyLineOf(story, reading, SpokenLine.Ending),
		};
	}

	// A read from the first word whose first page is a recording says the title first, then goes on with that recording. False when page 1 is no recording (its voiced read says the title) or there is no title to say.
	private bool TrySayTitleFirst(Story story, int sentence, int id, CancellationToken cancellation)
	{
		if (_sentences[sentence].Start != 0 || ClipAt(story, sentence) is null
			|| _voicing.LineOf(story, _reading, OpeningLine, FamilyLineOf(story, _reading, SpokenLine.Title)) is not { } title)
		{
			return false;
		}

		_continueRead = (id, sentence, OpeningSaid: true);
		BeginSteps([title], [], id, cancellation, silentReason: null, story, _reading);
		return true;
	}

	// The last page was a recording that played to its end: the ending is said before the story is finished. False when there is no ending to say.
	private bool TrySayEnding(int id)
	{
		if (_story is not { } story || _readCancellation is not { } reading
			|| _voicing.LineOf(story, _reading, SpokenLine.Ending, FamilyLineOf(story, _reading, SpokenLine.Ending)) is not { } ending)
		{
			return false;
		}

		BeginSteps([ending], [], id, reading.Token, silentReason: null, story, _reading);
		return true;
	}

	// A family clip that will not play gives its place to the narrator's clip of the same line. False when the step is no family clip, or the narrator has none (the line is then left out).
	private bool ReplaceWithNarrator(StepRead read)
	{
		if (read.Steps[read.Index].Premade is not { } segment || SpokenTitleAndEnding.TagOf(segment) is not { Family: { } family } tag)
		{
			return false;
		}

		NoteLineUnplayable(family, "unplayable");
		if (tag.Narrator is not { } narrator)
		{
			return false;
		}

		read.Reported.Remove(read.Index); // the narrator's clip is a new showing of the line: counted, and reported if it fails too
		read.Steps[read.Index] = read.Steps[read.Index] with { Premade = narrator };
		return true;
	}

	// Slice 814: which line is being said, from the moment the read expects it (its sound may still load) until the story goes on, the read stops or the book ends; a pause keeps it.
	private bool _openingOver; // the title of the running read was said, or was not to be said: a read started again at the same place leaves it out
	private bool _lineBroke; // the line's clip did not play to its end

	/// <summary>The title (or "Now, the story of ...") or the ending, while it is said, paused or loading; null in the story and when nothing is read.</summary>
	public SpokenLine? LineNow { get; private set; }

	public static bool IsOpening(SpokenLine? line) => line is SpokenLine.Title or SpokenLine.NowStory;

	/// <summary>A line is next, before its sound. Raised on the main thread, before <see cref="SentenceChanged"/> of the same start.</summary>
	public event Action<SpokenLine>? LineStarted;

	/// <summary>A line is over: true when it was said to its end, false when it was stopped or its clip broke. Raised on the main thread.</summary>
	public event Action<SpokenLine, bool>? LineEnded;

	/// <summary>Whether this book has the line that opens a read in the reading language (the family's clip or the narrator's).</summary>
	public bool HasOpening => _story is { } story && LineOf(story, OpeningLine) is not null;

	/// <summary>Whether this book has its ending line in the reading language.</summary>
	public bool HasEnding => _story is { } story && LineOf(story, SpokenLine.Ending) is not null;

	private VoicedSegment? LineOf(Story story, SpokenLine line) =>
		_voicing.LineOf(story, _reading, line, FamilyLineOf(story, _reading, line == SpokenLine.Ending ? SpokenLine.Ending : SpokenLine.Title));

	private void SetLine(SpokenLine? line, bool whole = false)
	{
		SpokenLine? before = LineNow;
		LineNow = line;
		if (before == line || (IsOpening(before) && IsOpening(line)))
		{
			return;
		}

		bool heardWhole = whole && !_lineBroke;
		_lineBroke = false;
		if (before is { } over)
		{
			RunOnMain(() => LineEnded?.Invoke(over, heardWhole));
		}

		if (line is { } next)
		{
			RunOnMain(() => LineStarted?.Invoke(next));
		}
	}

	private void ExpectOpening(Story story, int sentence, bool openingSaid)
	{
		_openingOver = openingSaid;
		bool opens = !openingSaid && _sentences[sentence].Start == 0 && LineOf(story, OpeningLine) is not null;
		SetLine(opens ? OpeningLine : null);
	}

	private void NoteLineOf(StepRead read)
	{
		SpokenLine? line = !read.Takes.ContainsKey(read.Index) && read.Steps[read.Index].Premade is { } segment ? SpokenTitleAndEnding.TagOf(segment)?.Line : null;
		_openingOver |= IsOpening(LineNow) && !IsOpening(line);
		SetLine(line, whole: true);
	}

	/// <summary>Slice 814: Next from the last story page, or Play on the back cover it went to: the ending line alone, then the book is finished. With no ending line the book is finished at once.</summary>
	public void StartEnding()
	{
		if (_story is { } story)
		{
			RunOutsideRead(story, null, PlaybackSteps.Plan(LineOf(story, SpokenLine.Ending) is { } ending ? [ending] : []));
		}
	}

	/// <summary>Slice 814: a page with no words is shown for the silent beat, then the read goes on from <paramref name="sentence"/>, or to the ending when it is null.</summary>
	public void StartAfterBeat(int? sentence)
	{
		if (_story is not { } story)
		{
			return;
		}

		const int nowhere = SpokenTitleAndEnding.BeforeStory; // marks no sentence
		var steps = new List<PremadeAudioPlan.Step> { new([new VoicedSegment(string.Empty, string.Empty, nowhere, nowhere, nowhere)], null, null) };
		if (sentence is null && LineOf(story, SpokenLine.Ending) is { } ending)
		{
			steps.AddRange(PlaybackSteps.Plan([ending]));
		}

		RunOutsideRead(story, sentence, steps);
	}

	// A read asked for from outside that is made of the given steps alone (it is counted as any start is), and then goes on at a sentence, when there is one.
	private void RunOutsideRead(Story story, int? goOnAt, List<PremadeAudioPlan.Step> steps)
	{
		StartRequests++;
		CountStart();
		StopRecording();
		AppTrace.Reading(TraceLines.ReadingEvent.Started);
		CancellationToken cancellation = BeginReadCancellation();
		Finished = false;
		_openingOver = true;
		_voiceCount.Clear();
		int id = ++_readSequence;
		_pendingReadId = id;
		Volatile.Write(ref _activeReadId, id);
		if (goOnAt is { } sentence)
		{
			_continueRead = (id, sentence, OpeningSaid: true);
		}

		if (steps.Count == 0)
		{
			ClearPending();
			EndRead(id);
			return;
		}

		var read = new StepRead(id, steps, cancellation) { SilentReason = null, Story = story, Language = _reading };
		_stepRead = read;
		RunStep(read);
	}

	private void NoteLineSpoken(StepRead read, SpokenTitleAndEnding.LineTag tag)
	{
		RecordedClipLog($"[Reading] line={tag.Line} voice={(tag.Family is null ? "narrator" : "family")}"); // the line a device check reads to tell whose voice said it
		if (read.Story is { } story && read.Language is { } language && read.Reported.Add(read.Index)) // once per showing: a step started again after a pause is the same one
		{
			RunOnMain(() => LineSpoken?.Invoke(story, tag.Line, tag.Family is not null, language));
		}
	}
}
