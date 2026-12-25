using DinoReader.Core;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application.Reading;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

// Slice 552: the usage counts of the reading page (book opened, finished, left; a read's start, pause, resume, stop and voice; the listening time), moved out of ReadingPage.xaml.cs.
// The page raises ReadingMoments; the counts listen to BookOpened and BookFinished (Slice 552), so a new feature listens to a moment instead of adding a branch to the page.
public partial class ReadingPage
{
	private readonly ReadingMoments _moments = new(); // Slice 552: what happens at a moment of the reading is subscribed to, not called from the page's handlers
	// Slice 643: the phone's note per store book behind the three one-time play counts, kept in the app's local settings.
	private readonly BookPlayNotes _playNotes; // set by the page's constructor (NewPlayNotes), which needs the counter
	private bool _finishCounted;
	private bool _openCounted;
	private Action<bool>? _audibleHandler; // Slice 288: the same lifetime, for the listening-time tally
	private Action<Story, ReadVoiceUse, string>? _voiceUsedHandler; // Slice 267: the same lifetime, for the voice-used count
	private Action<Story, SpokenLine, bool, string>? _lineSpokenHandler; // Slice 486: the same lifetime, for whose voice said the title and the ending
	private Action<ReadingEventKind, ReadStopReason?>? _playbackHandler; // Slice 250: subscribed while the page is on the stack, bound to the book shown then

	private static BookPlayNotes NewPlayNotes(UsageCounter usage) =>
		new(key => Preferences.Default.Get<string?>(key, null), (key, value) => Preferences.Default.Set(key, value), () => usage.ConfigKnown);

	// Called once by the constructor: the counts that listen to a moment.
	private void WireCounts()
	{
		_moments.Subscribe(ReadingMoment.BookOpened, CountOpen);
		_moments.Subscribe(ReadingMoment.BookFinished, CountFinishedBook);
	}

	// Slice 133: a book counts as opened once, when its page first shows (not when it is built, so a push that fails counts nothing).
	private void CountOpen()
	{
		if (_openCounted || _story is not { } story)
		{
			return;
		}

		_openCounted = true;
		RecordBookCount(UsageEventName.BookOpened, story, ReadOrigin); // Slice 352: the open says where it was started from
	}

	// Slice 173: a book counts in the language it was read in (the child's pick), not the book's own.
	private string ReadIn(Story story) => _services.GetRequiredService<StoryTranslator>().SpokenLanguage(story, _session.ReadingLanguage);

	// Slice 133: a book counts as finished once per read to its end; reading on from a swipe or a new Play starts a new count.
	private void CountFinish()
	{
		if (_session.Finished == _finishCounted)
		{
			return;
		}

		_finishCounted = _session.Finished;
		if (_finishCounted)
		{
			_moments.Raise(ReadingMoment.BookFinished);
		}
	}

	private void CountFinishedBook()
	{
		if (_story is { } story)
		{
			RecordBookCount(UsageEventName.BookFinished, story);
			CountFirstFinish(story);
		}
	}

	// Slice 643: the three one-time counts of a store book (Decision 2). A demo read is skipped before the note is asked, so it uses none of them up.
	private void CountFirstFinish(Story story)
	{
		if (DemoReadCounting.Counts(UsageEventName.BookFirstFinish, _demoRead) && _playNotes.Finish(StoreBookId(story), Today()) is { } name)
		{
			RecordBookCount(name, story);
		}
	}

	private void CountPlayStart(Story story)
	{
		foreach (string name in _playNotes.Start(StoreBookId(story), Today()))
		{
			RecordBookCount(name, story);
		}
	}

	// The same rule the counter uses for "a store book": anything else is the grown-up's own and keeps no note.
	private static string? StoreBookId(Story story) =>
		UsageEvent.ShelfId(story.SourceId) is { } id && StarterStories.IsCatalogueId(id) ? id : null;

	private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

	// Slice 250: each playback verb the session raises is one count about this book; a stop's detail is its closed reason.
	private void SubscribePlayback()
	{
		UnsubscribePlayback();
		if (_story is not { } book || _preview is not null) // Slice 648 E3: a free preview is no listening of the book: no read, voice or listening-time count
		{
			return;
		}

		_playbackHandler = (kind, reason) => OnPlayback(book, kind, reason);
		_session.Playback += _playbackHandler;
		_voiceUsedHandler = (voiced, use, reading) => OnVoiceUsed(book, voiced, use, reading);
		_session.VoiceUsed += _voiceUsedHandler;
		_lineSpokenHandler = (said, line, family, reading) => OnLineSpoken(book, said, line, family, reading);
		_session.LineSpoken += _lineSpokenHandler;
		_audibleHandler = _usage.SetAudible; // Slice 288: the listening-time tally runs on the session's audio output alone
		_session.Audible += _audibleHandler;
		_usage.SetAudible(_session.AudibleNow); // a flip while unsubscribed raised nothing here: read the current state once
	}

	private void UnsubscribePlayback()
	{
		if (_playbackHandler is not null)
		{
			_session.Playback -= _playbackHandler;
			_playbackHandler = null;
		}

		if (_voiceUsedHandler is not null)
		{
			_session.VoiceUsed -= _voiceUsedHandler;
			_voiceUsedHandler = null;
		}

		if (_lineSpokenHandler is not null)
		{
			_session.LineSpoken -= _lineSpokenHandler;
			_lineSpokenHandler = null;
		}

		if (_audibleHandler is not null)
		{
			_session.Audible -= _audibleHandler;
			_audibleHandler = null;
			_usage.SetAudible(false); // no flip reaches the tally while unsubscribed; the next subscribe reads the session's state again
		}
	}

	// Slice 267: one count per read, naming the voice it used (a book's own reads only; the intro's demo read counts no book event).
	// Slice 273: it names the pieces read by clips and by the device voice (never "premade" for a read that fell back part-way, Slice 272), and a read that fell back also sends the fallback count.
	// Slice 297: the language is the one the read started with (the session carries it to the first clip), not whatever the reading language is when the count is made.
	private void OnVoiceUsed(Story book, Story voiced, ReadVoiceUse use, string reading)
	{
		if ((ReferenceEquals(book, voiced) || book.Id == voiced.Id) && DemoReadCounting.Counts(UsageEventName.ReadVoice, _demoRead))
		{
			string language = _services.GetRequiredService<StoryTranslator>().SpokenLanguage(book, reading);
			_usage.Record(UsageEventName.ReadVoice, book, use.Detail, language, use.ClipPieces, use.DevicePieces);
			if (use.FallbackReason is { } reason)
			{
				string? shelfId = UsageEvent.ShelfId(book.SourceId); // Slice 622: the installed text and pack versions, so analytics can tell a stale text from a stale pack
				int? textVersion = shelfId is null ? null : StarterStories.RecordedVersion(shelfId);
				int? packVersion = shelfId is null ? null : _services.GetRequiredService<AudioPackStore>().InstalledVersion(shelfId, BundledTranslations.Key(language));
				_usage.RecordFallback(book, FallbackArea.PremadeAudio, reason, language, textVersion: textVersion, packVersion: packVersion, missedPosition: use.MissedPosition); // Slice 572: which piece missed
			}
		}
	}

	// Slice 486: the title or the ending of this book started playing, in the family's own voice or the narrator's.
	private void OnLineSpoken(Story book, Story said, SpokenLine line, bool family, string reading)
	{
		if ((ReferenceEquals(book, said) || book.Id == said.Id) && DemoReadCounting.Counts(UsageEventName.SpokenLine, _demoRead))
		{
			_usage.Record(UsageEventName.SpokenLine, book, UsageDetail.SpokenLine(line, family), _services.GetRequiredService<StoryTranslator>().SpokenLanguage(book, reading));
		}
	}

	private void OnPlayback(Story story, ReadingEventKind kind, ReadStopReason? reason)
	{
		string name = ReadPlaybackNames.EventOf(kind);
		if (DemoReadCounting.Counts(name, _demoRead))
		{
			int? pagesWhileLocked = kind == ReadingEventKind.Stopped ? _session.PagesWhileLocked : null; // Slice 477: the pages this read moved to with the phone locked
			_usage.Record(name, story, reason is { } why ? ReadPlaybackNames.DetailOf(why) : name == UsageEventName.ReadStarted ? ReadOrigin : string.Empty, ReadIn(story), pagesWhileLocked); // Slice 352: a start says where the read began
			if (kind == ReadingEventKind.Started)
			{
				CountPlayStart(story);
			}
		}
	}

	// Slice 228: the intro's demo read is not a real reading of the book, so it counts no open or finish (the one rule is DemoReadCounting).
	private void RecordBookCount(string name, Story story, string detail = "")
	{
		if (DemoReadCounting.Counts(name, _demoRead))
		{
			_usage.Record(name, story, detail, ReadIn(story));
		}
	}
}
