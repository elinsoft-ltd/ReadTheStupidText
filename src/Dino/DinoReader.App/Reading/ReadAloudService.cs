using DinoReader.Core;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;
using Sirous.Reading.Mobile.Shared.Crashes;

namespace DinoReader;

// Slice 552: the reading page's lock-screen read-aloud card (Slice 477), moved out of ReadingPage.xaml.cs.
public partial class ReadingPage
{
	private ReadAloudCard _readAloudCard; // Slice 477: the lock-screen card last asked of the platform (Off at first), only for the Debug log line
	private long _readAloudGeneration; // Slice 477: this visit's generation, so an older page's card cannot stop a newer page's service

	// Slice 477: while a book plays the platform runs its media service (Android foreground service + MediaSession, iOS Now Playing), so a long lock on battery does not freeze the read; the lock screen's Pause and Play drive the session.
	private void HookReadAloud()
	{
		ReadAloudHost.PauseRequested -= OnRemotePause;
		ReadAloudHost.PlayRequested -= OnRemotePlay;
		ReadAloudHost.PauseRequested += OnRemotePause;
		ReadAloudHost.PlayRequested += OnRemotePlay;
		_readAloudGeneration = ReadAloudHost.NextGeneration(); // this visit now owns the card: an older page's late Off is dropped
		ApplyReadAloud();
	}

	private void UnhookReadAloud()
	{
		ReadAloudHost.PauseRequested -= OnRemotePause;
		ReadAloudHost.PlayRequested -= OnRemotePlay;
		ApplyReadAloud(); // the page is off the stack: an immediate Off (dropped if a newer page already owns the card)
	}

	/// <summary>Sends the card (Playing, Paused or Off) with this visit's generation; the service's state holder keeps what is shown and ignores a repeat. An Off the page sees while still live (an idle between two reads) is not immediate: the service waits a grace before stopping.</summary>
	private void ApplyReadAloud()
	{
		SessionState state = _session.State;
		bool live = _onStack && _onboarding is null && _story is not null;
		ReadAloudCard card = live ? ReadAloudRules.CardFor(state == SessionState.Loading, state == SessionState.Playing, state == SessionState.Paused) : ReadAloudCard.Off;
		string? cover = _story?.CoverImageFile is { } file && _story is { } book ? _library.TryResolveFile(book.Id, file) : null;
		ReadAloudHost.Show(card, _story?.Title ?? string.Empty, cover, _readAloudGeneration, immediate: !_onStack); // only leaving the page is a real stop; an overlay or a story switch gets the grace
#if DEBUG
		if (card != _readAloudCard)
		{
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] card {card}");
		}
#endif
		_readAloudCard = card;
	}

	private void OnRemotePause()
	{
		if (ReadAloudRules.PauseApplies(_session.State == SessionState.Playing))
		{
			_session.Pause(TraceLines.ReadingReason.User);
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[ReadAloud] lock-screen pause");
#endif
		}
		else
		{
			ApplyReadAloud(); // a stale Pause: put the service back in line with the session
		}
	}

	private void OnRemotePlay()
	{
		if (ReadAloudRules.PlayApplies(_session.State == SessionState.Paused))
		{
			_session.Resume();
#if DEBUG
			Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[ReadAloud] lock-screen play");
#endif
		}
		else
		{
			ApplyReadAloud(); // a stale Play (the read ended): the service was put into Playing before the session refused, so send the real card (Off stops it after the grace)
		}
	}
}
