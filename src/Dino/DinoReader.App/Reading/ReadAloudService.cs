using DinoReader.Core;
using DinoReader.Core.Playlists;
using DinoReader.Playlists;
using DinoReader.Resources.Strings;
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
		UnsubscribeRemote();
		ReadAloudHost.PauseRequested += OnRemotePause;
		ReadAloudHost.PlayRequested += OnRemotePlay;
		ReadAloudHost.PreviousRequested += OnRemotePrevious;
		ReadAloudHost.NextRequested += OnRemoteNext;
		ReadAloudHost.SettingChanged += RefreshReadAloudDetails;
		_readAloudGeneration = ReadAloudHost.NextGeneration(); // this visit now owns the card: an older page's late Off is dropped
		ApplyReadAloud();
	}

	private void UnhookReadAloud()
	{
		UnsubscribeRemote();
		ApplyReadAloud(); // the page is off the stack: an immediate Off (dropped if a newer page already owns the card)
	}

	private void UnsubscribeRemote()
	{
		ReadAloudHost.PauseRequested -= OnRemotePause;
		ReadAloudHost.PlayRequested -= OnRemotePlay;
		ReadAloudHost.PreviousRequested -= OnRemotePrevious;
		ReadAloudHost.NextRequested -= OnRemoteNext;
		ReadAloudHost.SettingChanged -= RefreshReadAloudDetails;
	}

	/// <summary>Slice 598 item 11: what the lock screen shows beyond the title. A shelf book keeps the old card; a playlist shows the card (previous, play or pause, next, cover, line, position) or, with the switch off, nothing a person can tap.</summary>
	private ReadAloudDetails BuildReadAloudDetails(string? cover)
	{
		if (PlaylistMode is not { } playlist)
		{
			return ReadAloudDetails.ShelfBook with { CoverFile = cover };
		}

		LockScreenMode mode = LockScreenCardRules.ModeFor(inPlaylist: true, Preferences.Default.Get(PlaylistsTab.LockScreenCardKey, true));
		string line = AppResources.Format(AppResources.Playlists_StoryOf, playlist.Playlist.Name, playlist.Position, playlist.Count);
		return new ReadAloudDetails(mode, line, playlist.Queue.HasPrevious, playlist.Queue.HasNext, LockScreenCardRules.PositionMs(Surface.CurrentPage, Surface.PageCount), LockScreenCardRules.DurationMs(Surface.PageCount), cover);
	}

	/// <summary>The page turned or the switch flipped while a card shows: the lock screen redraws at once, no new card.</summary>
	private void RefreshReadAloudDetails()
	{
		if (!_onStack || _readAloudGeneration == 0 || _story is null)
		{
			return;
		}

		ReadAloudHost.Refresh(BuildReadAloudDetails(ReadAloudCoverFile()), _readAloudGeneration);
	}

	private string? ReadAloudCoverFile() => _story?.CoverImageFile is { } file && _story is { } book ? _library.TryResolveFile(book.Id, file) : null;

	/// <summary>Sends the card (Playing, Paused or Off) with this visit's generation; the service's state holder keeps what is shown and ignores a repeat. An Off the page sees while still live (an idle between two reads) is not immediate: the service waits a grace before stopping.</summary>
	private void ApplyReadAloud()
	{
		SessionState state = _session.State;
		bool live = _onStack && _onboarding is null && _story is not null && _preview is null; // Slice 648 E3: a free preview shows no lock-screen card
		ReadAloudCard card = live ? ReadAloudRules.CardFor(state == SessionState.Loading, state == SessionState.Playing, state == SessionState.Paused) : ReadAloudCard.Off;
		ReadAloudDetails details = BuildReadAloudDetails(ReadAloudCoverFile());
		ReadAloudHost.Show(card, _story?.Title ?? string.Empty, details, _readAloudGeneration, immediate: !_onStack); // only leaving the page is a real stop; an overlay or a story switch gets the grace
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

	// Slice 598 item 11: the lock screen's previous and next story, the same jump as the on-screen skip buttons. At either end nothing moves.
	private void OnRemotePrevious() => JumpFromLockScreen(-1);

	private void OnRemoteNext() => JumpFromLockScreen(1);

	private void JumpFromLockScreen(int step)
	{
		if (PlaylistMode is null)
		{
			return;
		}

		JumpInPlaylist(step);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] lock-screen {(step < 0 ? "previous" : "next")} story");
#endif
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
