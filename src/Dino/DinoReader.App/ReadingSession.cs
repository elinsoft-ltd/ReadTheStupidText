using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

public enum SessionState
{
	Idle,
	Loading,
	Playing,
	Paused,
}

/// <summary>
/// One story being read: starts a read at a sentence, follows the pre-made clips and recordings to say which sentence is being heard, and keeps the loading state straight.
/// The page only draws what this reports. Events are raised on the main thread. A page with a parent's recording (Slice 111, Decision 115) plays its file, then the read goes on
/// with the next page. Slice 278 part B: nothing here asks for a speech engine. A piece with no clip and no recording is not spoken: it is shown and highlighted for a short fixed beat
/// (<see cref="PlaybackSteps.BeatMilliseconds"/>), one fallback is reported for it, and the read goes on to the next piece as if it had played.
/// Slice 552: this file holds the session's state, events and the verbs the page calls (Open, Pause, Resume, Stop, StartAtAsync); each cluster of the read is its own partial file under <c>Reading/</c>.
/// </summary>
public sealed partial class ReadingSession
{
	private enum RecordedPlay
	{
		None,
		Playing,
		Paused,
	}

	private readonly StoryVoicing _voicing;
	private readonly IRecordingPlayer _player;
	private readonly IStoryLibrary _library;
	private Story? _story;
	private string _reading = UiLanguage.English; // the language this screen reads in (the child's pick, Slice 173): passed to everything the read uses, never stored
	private bool _screenTextMatches = true; // false while the screen shows the story as written because the translation to the reading language failed (Slice 286)
	private IReadOnlyList<int> _pageStarts = [];
	private (int First, int Last)[] _pageSentences = [];
	private RecordedPlay _recordedPlay;
	private volatile bool _windowStopped; // Slice 383: set by the page while its window is stopped (lock, screen off, Home); the beat ignores it. Slice 477: the page reads it when it leaves (window_stopped); needed in Release
	private readonly LockedPageTally _lockedPages = new(); // Slice 477: pages moved to while the window was stopped
#if DEBUG
	private readonly HashSet<int> _pagesReached = []; // Slice 383: the pages the read has shown a sentence of; cleared when a read starts; only the Debug finish line reads it
#endif

	// Slice 288: every change to a field IsAudible reads goes through a setter that runs UpdateAudible, so no transition can skip it.
	private RecordedPlay _recorded
	{
		get => _recordedPlay;
		set
		{
			_recordedPlay = value;
			UpdateAudible();
		}
	}
	private bool _pendingAdvance; // a step ended while the user had paused: Resume takes the next one
	private readonly ReadingPauseState _pauseState = new(); // a recorded page that ended while the user had paused: Resume goes on from it (Slice 271)
	private IReadOnlyList<SentenceSpan> _sentences = [];
	private int _readSequence;
	private int _pendingReadId;

	// The read whose steps count: set when a read starts, cleared when it is stopped, fails or completes. A callback tagged with another id is dropped.
	private int _activeReadId;

	// Slice 250: true between a counted read_started and its read_stopped, so every start gets exactly one stop.
	private bool _countedOpen;

	// Slice 259 item 1 (Debug trace): the time from a read's start to its first sound, once per read.
	private ReadStartTrace? _startTrace;

	// Cancelled when the read is stopped or superseded, so a translation still running for it is abandoned.
	private CancellationTokenSource? _readCancellation;

	private readonly Sirous.Reading.Application.Usage.IFallbackSink _fallbacks; // Slice 273 part B

	private readonly UsageCounter? _usage; // Slice 351 B: a fallback in a read names the book it happened in

	public ReadingSession(StoryVoicing voicing, IRecordingPlayer player, IStoryLibrary library, Sirous.Reading.Application.Usage.IFallbackSink? fallbacks = null, UsageCounter? usage = null)
	{
		_usage = usage;
		_fallbacks = fallbacks ?? Sirous.Reading.Application.Usage.NoFallbackSink.Instance;
		_voicing = voicing;
		_player = player;
		_library = library;
	}

	/// <summary>The language this screen reads in (Slice 173). It belongs to this session alone: the stored app language is never changed or shadowed by it.</summary>
	public string ReadingLanguage => _reading;

	/// <summary>Reads in <paramref name="language"/> from the next read on.</summary>
	public void SetReadingLanguage(string language)
	{
		string resolved = UiLanguage.Resolve(language);
		if (resolved != _reading)
		{
			_screenTextMatches = false; // until the page works out what to show (it always does next), the screen still holds the old language's words: no clip of the new language plays beside them
		}

		_reading = resolved;
	}

	/// <summary>The sentence being heard, or the last one; -1 before the first.</summary>
	public int CurrentSentence { get; private set; } = -1;

	/// <summary>The story index being heard, inside <see cref="CurrentSentence"/>; -1 before the first.</summary>
	public int CurrentPosition { get; private set; } = -1;

	/// <summary>True once a read reached its natural end, so Play starts the story again from the top.
	/// Moving the mark or swiping to another page (<see cref="ClearFinished"/>) means Play starts there instead.</summary>
	public bool Finished { get; private set; }

	/// <summary>Slice 598: the line that opens a read from page 1: the book's name, or "Now, the story of ..." when a playlist moved on to this book. Set by the reading page before it plays.</summary>
	public SpokenLine OpeningLine { get; set; } = SpokenLine.Title;

	public void ClearFinished() => Finished = false;

	public event EventHandler<int>? SentenceChanged;

	public event EventHandler? StateChanged;

	/// <summary>Slice 288: audio started or stopped being heard (see <see cref="IsAudible"/>); raised on a change only, before the pause or stop count it belongs to. The listening-time tally runs on this alone.</summary>
	public event Action<bool>? Audible;

	/// <summary>Slice 288: the last value <see cref="Audible"/> raised (false before any); a page that subscribes later reads it once to start in step.</summary>
	public bool AudibleNow => _audible;

	private bool _audible;

	/// <summary>Slice 250: a read started, paused, resumed or stopped (with the closed reason for a stop; null for the other verbs). The page turns each into a usage count.</summary>
	public event Action<ReadingEventKind, ReadStopReason?>? Playback;

	/// <summary>Slice 267: this session's read really started; the story and the voice detail (<c>premade</c>, or <c>device:&lt;reason&gt;</c>, the reason the pieces without a clip had none). Raised on the session itself, so only the page that owns it counts the read.</summary>
	public event Action<Story, ReadVoiceUse, string>? VoiceUsed; // the string is the reading language the read started with (Slice 297: not the one set by the time the first clip plays)

	/// <summary>The piece now shown has (true) or lacks (false) a clip. Raised on the main thread; the page shows the book's audio state while pieces lack one, so a read with no audio is never a silent slideshow with no word about it.</summary>
	public event Action<bool>? PieceAudio;

	public event EventHandler? Failed;

	public SessionState State
	{
		get
		{
			if (_recorded != RecordedPlay.None)
			{
				return _recorded == RecordedPlay.Playing ? SessionState.Playing : SessionState.Paused;
			}

			if (_restartStep is not null || (_silent.Active && _silent.HeldByPerson))
			{
				return SessionState.Paused;
			}

			if (_silent.Active)
			{
				return SessionState.Playing; // running, or only covered: the pending marker is already cleared, so never Loading
			}

			return _pendingReadId != 0 ? SessionState.Loading : SessionState.Idle;
		}
	}

	public void Open(Story story, IReadOnlyList<SentenceSpan> sentences)
	{
		_story = story;
		_sentences = sentences;
		_pageStarts = StoryRecordings.PageStarts(story.Pages);
		_pageSentences = SentencesOfPages(story.Pages.Count);
		_unplayable.Clear();
		_takes = [];
#if DEBUG
		_pagesReached.Clear();
#endif
	}

	/// <summary>Slice 383: the page tells the session its window is stopped or back. It sets the window-stopped flag (the WindowStopped stop reason) and feeds the locked-page count on the read_stopped row in every build, and in Debug it also logs a line so a device check can tell a piece shown while the screen slept.</summary>
	public void SetWindowStopped(bool stopped)
	{
		_windowStopped = stopped;
		_lockedPages.SetLocked(stopped); // Slice 477: the count of pages moved to while locked (read_stopped) and the WindowStopped stop reason need it in Release too
	}

	/// <summary>Slice 477: the pages this read moved to while the window was stopped (the phone locked or the screen off); the page sends it on the read_stopped count.</summary>
	public int PagesWhileLocked => _lockedPages.Count;

	/// <summary>Slice 477: true while the page's window is stopped (lock, screen off, Home); the page uses it to count a page taken off the stack then as <see cref="ReadStopReason.WindowStopped"/>.</summary>
	public bool WindowStopped => _windowStopped;

	/// <summary>Whether the screen shows the text in the reading language. False after the screen's translation failed (it shows the story as written): no recording of the reading language plays then,
	/// so the words on the screen never disagree with the voice. The page sets it each time it works out what to show.</summary>
	public void SetScreenTextMatchesReading(bool matches)
	{
		bool turnedOn = matches && !_screenTextMatches;
		_screenTextMatches = matches;
		if (turnedOn)
		{
			ReplanVoicedRead();
		}
	}

	// A read voiced while the screen's words were not in place read the sentences of a clip too. Now that the words are in place the read starts again at the sentence being heard, so that clip (or the
	// next one) plays; with no clip ahead, or while paused or playing a clip, nothing changes. It runs only when the flag really flips, so a screen refresh in the same language never restarts a read.
	private void ReplanVoicedRead()
	{
		bool voiced = LineNow != SpokenLine.Ending && _recorded == RecordedPlay.None && _activeReadId != 0 && State is SessionState.Playing or SessionState.Loading;
		if (_story is not { } story || !voiced || CurrentSentence < 0 || CurrentSentence >= _sentences.Count)
		{
			return;
		}

		if (ClipAt(story, CurrentSentence) is not null || NextClipAfter(story, CurrentPosition) is not null || PartTakes.HasPlayableTakes(story, _reading) || HasFamilyLine(story))
		{
			_ = ContinueAtAsync(CurrentSentence, openingSaid: _openingOver); // Slice 814: a title already said is not said again
		}
	}

	/// <summary>Takes the story as it is now (the grown-up turned "Read with my voice" on or off); the next read follows it.</summary>
	public void UpdateStory(Story story)
	{
		_story = story;
		_takes = []; // worked out again by the next read, from the story as it is now
	}

	/// <summary>Turns "Read with my voice" on or off on the session's own story, leaving the rest of it as it is.</summary>
	public void SetUseRecordings(bool useRecordings)
	{
		if (_story is { } story)
		{
			_story = story with { UseRecordings = useRecordings };
		}
	}

	public void Detach() => AppTrace.Reading(TraceLines.ReadingEvent.Detached, TraceLines.ReadingReason.PageLeft); // Slice 243 item 5

	/// <summary>Moves the current sentence without reading (a skip while nothing plays).</summary>
	public void MoveTo(int sentence) => MoveTo(sentence, _sentences[sentence].Start);

	private void MoveTo(int sentence, int position)
	{
		Finished = false;
		CurrentSentence = sentence;
		CurrentPosition = position;
#if DEBUG
		_pagesReached.Add(PageOf(sentence));
#endif
		_lockedPages.NotePage(PageOf(sentence)); // Slice 477
		SentenceChanged?.Invoke(this, sentence);
	}

	/// <param name="reason">Why, one of <see cref="TraceLines.ReadingReason"/>; logged only when a read was playing.</param>
	/// <param name="counted">False for a pause the app makes itself (the language menu), which is not a count (Slice 250).</param>
	public void Pause(string reason, bool counted = true)
	{
		if (_recorded == RecordedPlay.Playing)
		{
			AppTrace.Reading(TraceLines.ReadingEvent.Paused, reason);
			_player.Pause();
			_recorded = RecordedPlay.Paused;
			UpdateAudible(); // before the count, so the pause's seconds include what played up to now
			RaiseIf(counted, ReadingEventKind.Paused);
			RaiseStateChanged();
			return;
		}

		if (_silent.Active && !_silent.HeldByPerson)
		{
			AppTrace.Reading(TraceLines.ReadingEvent.Paused, reason);
			if (_silent.Pause())
			{
				StopBeat();
			}

			UpdateAudible(); // before the count, as for a clip
			RaiseIf(counted, ReadingEventKind.Paused);

			AudioPackLog.Write("silent piece paused, it is shown again on resume");
			RaiseStateChanged();
		}
	}

	/// <param name="counted">False for a resume of a pause the app made itself (the language menu), which is not a count (Slice 250).</param>
	public void Resume(bool counted = true)
	{
		if (_silent.Active && _silent.HeldByPerson)
		{
			ResumeBeat(counted);
			return;
		}

		if (_restartStep is { } restart)
		{
			_restartStep = null;
			AppTrace.Reading(TraceLines.ReadingEvent.Resumed, TraceLines.ReadingReason.User);
			RaiseIf(counted, ReadingEventKind.Resumed);
			RunStep(restart);
			return;
		}

		if (_pendingAdvance)
		{
			RaiseIf(counted, ReadingEventKind.Resumed);
			ResumePendingAdvance();
			return;
		}

		if (_recorded == RecordedPlay.Paused)
		{
			AppTrace.Reading(TraceLines.ReadingEvent.Resumed, TraceLines.ReadingReason.User);
			RaiseIf(counted, ReadingEventKind.Resumed);
			_recorded = RecordedPlay.Playing;
			if (_pauseState.TakeHeld() is { } ended)
			{
				ApplyRecordingEnded(ended.Id, ended.Page, ended.Last); // (Page here is the clip's first sentence, Slice 279) the clip had already ended: go on instead of resuming a finished player
				return;
			}

			_player.Resume();
			RaiseStateChanged();
		}
	}

	private void RaiseIf(bool counted, ReadingEventKind kind)
	{
		if (counted)
		{
			Playback?.Invoke(kind, null);
		}
	}

	// Slice 250: closes the counted read if one is open, so a start never gets a second stop.
	private void RaiseStopped(ReadStopReason reason)
	{
		if (_countedOpen)
		{
			_countedOpen = false;
			Playback?.Invoke(ReadingEventKind.Stopped, reason);
			_lockedPages.Reset(); // Slice 477: the stop has read the count; the next read, however it starts, counts its own pages
		}
	}

	/// <param name="reason">Why (Slice 250: a closed <see cref="ReadStopReason"/>, written to the log as its <see cref="ReadStopTrace"/> text and counted by its usage detail); logged and counted only when a read was playing, paused or loading (a stop of an idle session changes nothing).</param>
	public void Stop(ReadStopReason reason)
	{
		if (State != SessionState.Idle || _activeReadId != 0)
		{
			AppTrace.Reading(TraceLines.ReadingEvent.Stopped, ReadStopTrace.ReasonOf(reason));
		}

		SetLine(null);
		RaiseStopped(reason); // first: the read_stopped row carries the seconds heard up to now and closes the tally; only then does audio stop being heard
		CancelRead();
		StopRecording();
		_activeReadId = 0;
		_voiceCount.Clear();
		ClearPending();
	}

	/// <summary>Slice 593 (item 8): how many reads were asked for from outside; the page's auto-start compares it to see that nothing else started a read while it waited.</summary>
	public int StartRequests { get; private set; }

	/// <summary>Reads from the start of <paramref name="sentence"/> on. A start asked for from outside counts as a started read (Slice 250); the read's own continuations do not.</summary>
	/// <param name="openingSaid">Slice 814: true when the title is not to be said, though the read starts at the first sentence (<see cref="OpeningTitle"/>).</param>
	public Task StartAtAsync(int sentence, bool openingSaid = false)
	{
		StartRequests++;
		if (_story is not null && sentence >= 0 && sentence < _sentences.Count)
		{
			CountStart();
		}

		return ContinueAtAsync(sentence, openingSaid);
	}

	private void CountStart()
	{
		SetLine(null);
		RaiseStopped(ReadStopReason.Restarted); // a start that cuts a running read closes it first
		_countedOpen = true;
		_lockedPages.Reset(); // Slice 477: each counted read counts its own pages while locked
#if DEBUG
		_pagesReached.Clear(); // Slice 383: a read asked for from outside starts its own record, so "read all" never passes on an earlier read's pages
#endif
		Playback?.Invoke(ReadingEventKind.Started, null);
	}

	// openingSaid (Slice 486): the title was already said on its own, so this read starts with the page.
	private async Task ContinueAtAsync(int sentence, bool openingSaid = false)
	{
		if (_story is not { } story || sentence < 0 || sentence >= _sentences.Count)
		{
			return;
		}

		openingSaid = TakeOpeningSaid(sentence, openingSaid);
		StopRecording();
		AppTrace.Reading(TraceLines.ReadingEvent.Started);
		CancellationToken cancellation = BeginReadCancellation();
		Finished = false;
		ExpectOpening(story, sentence, openingSaid); // before the move: the page then knows the title comes first
		MoveTo(sentence);
		int id = ++_readSequence;
		_pendingReadId = id;
		_voiceCount.Clear(); // a new read starts with nothing to count; an earlier read's record never waits behind it
		Volatile.Write(ref _activeReadId, id);
		Volatile.Write(ref _startTrace, ReadStartTrace.Begin(id, _sentences[sentence].Start));
		if ((!openingSaid && TrySayTitleFirst(story, sentence, id, cancellation)) || TryPlayRecording(story, sentence, id))
		{
			return;
		}

		RaiseStateChanged();
		await TryStartReadAsync(story, _sentences[sentence].Start, id, cancellation, openingSaid);
	}

	private void StopRecording()
	{
		_continueRead = null;
		_stepRead = null;
		_restartStep = null;
		_silent.End();
		_pendingAdvance = false;
		StopBeat();
		_pauseState.Clear(); // a stale flag must not fire on a later Resume
		if (_recorded != RecordedPlay.None)
		{
			_player.Stop();
			_recorded = RecordedPlay.None;
		}

		UpdateAudible();
	}

	// Slice 288: audio is heard while a clip or recording plays, or a silent piece runs on a shown page; never while a piece loads, a person or a menu paused it, or a silent piece is covered.
	private bool IsAudible => !_playStarting && (_recorded == RecordedPlay.Playing || (_recorded == RecordedPlay.None && _restartStep is null && _silent.Running));

	private bool _playStarting; // a clip is marked playing but its Play call has not returned yet: not heard (Slice 288)

	// The one place the audible flag changes: raised only when it flips, before the state change that follows it.
	private void UpdateAudible()
	{
		bool audible = IsAudible;
		if (audible != _audible)
		{
			_audible = audible;
			Audible?.Invoke(audible);
		}
	}

	private void RaiseStateChanged()
	{
		UpdateAudible();
		StateChanged?.Invoke(this, EventArgs.Empty);
	}
}
