using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader;

// Slice 814: the two covers of the book on the reading page, and Next and Previous by whole pages. The front cover is shown while the title is said, the back cover while the ending is; the session says when each line starts and
// stops (LineStarted, LineEnded), PageFollower keeps the cover on screen without a page number, SkipPlanner says where a press lands and CoverCounts what is counted.
public partial class ReadingPage
{
	private readonly OpeningTitle _opening = new();
	private readonly CoverCounts _coverCounts; // set by the page's constructor (WireCovers), which needs the session
	private bool _hasFrontCover;
	private bool _endsOnBackCover; // the back cover is a drawn picture, so the story ends on it; Good Enough's live credits page is reached by a swipe only
	private bool _endingDue; // the child went to the back cover by Next with nothing playing: Play says the ending line there
	private bool _endTurnDone; // the turn to the back cover at the end of this read was decided
	private bool _backShownForEnd; // the book ended with no ending line and turned to its back cover: a playlist holds it for a beat
	private CoverPlace _place = CoverPlace.StoryPage;
	private string _turnedBy = UsageDetail.CoverItself;

	private bool OnFrontCoverPage => _hasFrontCover && Surface.CurrentPage == FrontCoverPages.FrontPage;

	private int StoryPageCount => Surface.PageCount - (_hasBackCover ? 1 : 0);

	// A free preview ends on its own page (the end sheet), never on the back cover.
	private bool TurnsToBackCover => _endsOnBackCover && _preview is null && Surface.PageCount > 0;

	// The title is said over the cover: sentence 1 is already the current one, but its page waits behind the cover.
	private bool OpeningOverCover => _hasFrontCover && ReadingSession.IsOpening(_session.LineNow);

	// "Read again" is what Play means on the back cover, except while its ending line is said, paused or still to come.
	private bool ReadAgainOffered => OnBackCoverPage && _session.LineNow != SpokenLine.Ending && !_endingDue;

	private CoverCounts WireCovers()
	{
		_session.LineStarted += OnLineStarted;
		_session.LineEnded += OnLineEnded;
		_session.LineSpoken += OnEndingHeard;
		_moments.Subscribe(ReadingMoment.BookOpened, NotePlace); // the cover was laid out before the page was seen; after the count of the open itself
		_moments.Subscribe(ReadingMoment.PageLeft, () => _coverCounts.Closed());
		return new CoverCounts(CountCover, () => _session.HasOpening);
	}

	private void CountCover(string name, string detail)
	{
		if (_story is { } story)
		{
			RecordBookCount(name, story, detail);
		}
	}

	// The cover picture the shelf shows; null for a book without one (some family-made books): its title is said over page 1.
	private FrontCoverView? FrontCoverOf(Story story)
	{
		string? file = story.CoverImageFile is { } name ? _library.TryResolveFile(story.Id, name) : null;
		return file is not null && File.Exists(file) ? new FrontCoverView(file, Color.FromArgb(CoverPalette.ColourAt(story.CoverColourIndex)), TitleLabel.Text ?? story.Title) : null;
	}

	// A new content is about to be shown. True when it opens on the front cover: the first time when the title will be said there, later (the translation arrived, the language changed) when the child is on it.
	private bool TakeCovers(FrontCoverView? front, BackCoverView? back)
	{
		_hasFrontCover = front is not null;
		_endsOnBackCover = back?.BackPicture is not null;
		if (_surfaceShown || !_hasFrontCover)
		{
			return _hasFrontCover && _follower.ShownPage == FrontCoverPages.FrontPage;
		}

		bool opens = _session.CurrentSentence <= 0 && _session.HasOpening;
		if (opens)
		{
			_follower.ReadCover(FrontCoverPages.FrontPage, 0, asked: true);
		}

		return opens;
	}

	// A move of the mark before the first layout (the open-book test hook opens on page 1): the book does not open on its cover then.
	private void LeaveCoverBeforeLayout()
	{
		if (Surface.PageCount == 0 && _follower.ShownPage == FrontCoverPages.FrontPage)
		{
			_follower.ResumeAt(0);
			Surface.ShowPage(0);
		}
	}

	private void OnLineStarted(SpokenLine line)
	{
		_recordedPager?.Stop(); // a recorded last page must not turn the back cover away
		if (ReadingSession.IsOpening(line))
		{
			if (_hasFrontCover)
			{
				ShowFrontCover(UsageDetail.CoverItself);
			}
		}
		else if (TurnsToBackCover)
		{
			ShowBackCover(UsageDetail.CoverItself); // a child who looks at another page is left alone
		}

		RenderChrome();
	}

	private void OnLineEnded(SpokenLine line, bool whole)
	{
		if (line == SpokenLine.Ending)
		{
			_coverCounts.EndingStopped(whole);
		}
		else if (whole)
		{
			_opening.Over(); // the page turns with the first sentence (OnSentenceChanged)
		}
	}

	private void OnEndingHeard(Story story, SpokenLine line, bool family, string reading)
	{
		if (line == SpokenLine.Ending)
		{
			_coverCounts.EndingStarted();
		}
	}

	// The story is finished and no ending line turned the page: the back cover comes now.
	private void TurnToBackCoverWhenFinished()
	{
		if (!_session.Finished)
		{
			_endTurnDone = false;
			_backShownForEnd = false;
			return;
		}

		if (!_endTurnDone)
		{
			_endTurnDone = true;
			_backShownForEnd = TurnsToBackCover && ShowBackCover(UsageDetail.CoverItself);
		}
	}

	private void ShowFrontCover(string how)
	{
		_endingDue = false;
		_follower.ReadCover(FrontCoverPages.FrontPage, Math.Max(0, Surface.PageOfSentence(0)), asked: true);
		ShowTurnedPage(how);
	}

	private bool ShowBackCover(string how, bool asked = false)
	{
		bool turned = _follower.ReadCover(Surface.PageCount - 1, Math.Max(0, StoryPageCount - 1), asked);
		ShowTurnedPage(how);
		return turned;
	}

	private void ShowTurnedPage(string how)
	{
		_turnedBy = how;
		ShowFollowedPage();
		_turnedBy = UsageDetail.CoverItself;
	}

	// Called after every turn: leaving the front cover settles the title, and the counts learn which cover is on screen (only once the open is counted, so nothing is counted before the page is seen).
	private void NotePlace()
	{
		if (Surface.PageCount == 0)
		{
			return;
		}

		CoverPlace place = OnFrontCoverPage ? CoverPlace.FrontCover : OnBackCoverPage ? CoverPlace.BackCover : CoverPlace.StoryPage;
		if (_place == CoverPlace.FrontCover && place != CoverPlace.FrontCover)
		{
			_opening.Over();
		}

		_place = place;
		if (_openCounted)
		{
			_coverCounts.Shown(place, _turnedBy);
		}
	}

	private void NoteSwipe()
	{
		_endingDue = false;
		_leftStepBack.Clear();
		_turnedBy = UsageDetail.CoverSwipe;
		NotePlace();
		_turnedBy = UsageDetail.CoverItself;
	}

	// Whether a read from the first sentence, started now, leaves the title out.
	private bool OpeningSaid => !_opening.IsDue(OnFrontCoverPage);

	// Play on the back cover, and Space: from the front cover with the title, as when the book was opened.
	private async Task StartFromTopAsync()
	{
		_endingDue = false;
		_opening.Renew();
		if (_hasFrontCover && _session.HasOpening)
		{
			ShowFrontCover(UsageDetail.CoverItself);
		}
		else
		{
			_follower.ResumeAt(Math.Max(0, Surface.PageOfSentence(0)));
		}

		await StartReadAtAsync(0);
	}

	private void StartEndingNow(string how)
	{
		_endingDue = false;
		_readRequests++; // an auto-start or a read still waiting for its pack does not start behind the ending
		if (TurnsToBackCover)
		{
			ShowBackCover(how, asked: true);
		}

		_session.StartEnding();
	}

	private int FirstSentenceFrom(int page)
	{
		for (; page < Surface.PageCount; page++)
		{
			int first = Surface.FirstSentenceOnPage(page);
			if (first >= 0)
			{
				return first;
			}
		}

		return -1;
	}

	// Next and Previous (and the arrow keys): one whole page from the page on screen. A read that plays goes on from that page's first sentence; with nothing playing only the page turns, and Play starts there.
	private async Task JumpPageAsync(int delta)
	{
		CancelIntroRead();
		if (!OnFrontCoverPage && PreviewNextOpensEnd(delta))
		{
			return; // Slice 648 E4: next on the last page of a free preview opens its end sheet
		}

		bool playing = _session.State is SessionState.Playing or SessionState.Loading;
		var book = new PageJumpBook(StoryPageCount, _hasFrontCover, TurnsToBackCover);
		PageJump jump = SkipPlanner.Plan(PageToJumpFrom(delta, playing), delta, book, Surface.FirstSentenceOnPage);
		switch (jump.Kind)
		{
			case PageJumpKind.FrontCover:
				await JumpToFrontCoverAsync(playing);
				break;
			case PageJumpKind.StoryPage:
				await JumpToStoryPageAsync(jump, delta, playing);
				break;
			case PageJumpKind.BackCover:
				JumpToBackCover(playing);
				break;
			default:
				return;
		}

		RenderChrome();
	}

	private int PageToJumpFrom(int delta, bool playing)
	{
		int shown = Surface.CurrentPage;
		if (delta < 0)
		{
			return _leftStepBack.StartFrom(shown, Environment.TickCount64, playing, _readRequests); // Slice 769 A7: repeated Lefts keep going back while the read creeps on
		}

		_leftStepBack.Clear();
		return shown;
	}

	// With no title sound the cover is shown silently, and Play there starts page 1.
	private async Task JumpToFrontCoverAsync(bool playing)
	{
		if (playing && _session.HasOpening)
		{
			ShowFrontCover(UsageDetail.CoverNext);
			await StartReadAtAsync(0);
			return;
		}

		DropRead();
		if (_sentences.Count > 0)
		{
			_session.MoveTo(0);
		}

		ShowFrontCover(UsageDetail.CoverNext);
		NoteIdleJump(0);
	}

	private void JumpToBackCover(bool playing)
	{
		_opening.Over();
		if (playing)
		{
			StartEndingNow(UsageDetail.CoverNext);
			return;
		}

		DropRead();
		_session.ClearFinished();
		_endingDue = _session.HasEnding;
		ShowBackCover(UsageDetail.CoverNext, asked: true);
		NoteIdleJump(-1);
	}

	private async Task JumpToStoryPageAsync(PageJump jump, int delta, bool playing)
	{
		_opening.Over();
		_endingDue = false;
		if (!playing)
		{
			TurnIdlePage(jump);
			return;
		}

		bool carriesOn = delta > 0 && _session.LineNow is null && SkipPlanner.CarriesOn(jump.Sentence, _session.CurrentSentence, _session.SkipRangeOf(_session.CurrentSentence));
		_follower.JumpTo(jump.Page);
		ShowTurnedPage(UsageDetail.CoverNext);
		if (carriesOn)
		{
			return; // the sentence or recording being heard runs on over this screen
		}

		if (delta < 0)
		{
			_leftStepBack.Landed(jump.Page, Environment.TickCount64, _readRequests + 1); // the read started below carries that token
		}

		if (jump.Sentence >= 0)
		{
			await StartReadAtAsync(jump.Sentence);
			return;
		}

		int next = FirstSentenceFrom(jump.Page);
		_readRequests++;
		_session.StartAfterBeat(next < 0 ? null : next); // a page with no words: shown for the silent beat
	}

	// Nothing plays: the page turns with no sound. A page with no words has no mark to move, so the child "looks at" it and Play goes on from the next words.
	private void TurnIdlePage(PageJump jump)
	{
		DropRead();
		if (jump.Sentence >= 0)
		{
			_follower.JumpTo(jump.Page);
			ShowTurnedPage(UsageDetail.CoverNext); // before the mark moves, which turns the page too
			_session.MoveTo(jump.Sentence);
		}
		else
		{
			_session.ClearFinished();
			_follower.Swiped(jump.Page);
			ShowTurnedPage(UsageDetail.CoverNext);
		}

		NoteIdleJump(jump.Sentence >= 0 ? jump.Sentence : FirstSentenceFrom(jump.Page));
	}

	// A paused or cut read is dropped, so Play starts at the page shown.
	private void DropRead()
	{
		if (_session.State != SessionState.Idle)
		{
			_session.Stop(ReadStopReason.Skipped);
		}
	}

	// A read waiting for its sound pack stays pending and starts at the new mark (Slice 720 C1); otherwise the jump is a grown-up's touch, so an auto-start waiting for the language does not read from it (Slice 593 item 11).
	private void NoteIdleJump(int mark)
	{
		if (mark < 0 || !_packWaiter.TryJoin(mark))
		{
			_readRequests++;
		}
	}
}
