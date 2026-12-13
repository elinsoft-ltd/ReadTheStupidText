using DinoReader.Core.Playlists;
using Foundation;
using MediaPlayer;
using Sirous.Reading.Application;
using Sirous.Reading.Application.Usage;
using Sirous.Reading.Mobile.Shared;
using UIKit;

namespace DinoReader;

/// <summary>
/// Slice 477: iOS's side of a locked read. The Now Playing card (title, cover, 1 while playing and 0 while paused) and the lock screen's Play and Pause buttons, which call the same
/// handlers as the page's own button. The audio session stays active for as long as a card is shown (playing or paused), so a silent beat between two sentences does not let iOS
/// suspend the app (the <c>audio</c> background mode is already in Info.plist). <see cref="ReadAloudCard.Off"/> clears the card and releases the session.
/// </summary>
internal sealed class IosNowPlaying : IReadAloudPlatform
{
	private bool _commandsHooked;
	private bool _sessionHeld;

	public static void Install() => ReadAloudHost.Platform = new IosNowPlaying();

	public void Show(ReadAloudCard card, string title, string? coverFile, long generation, bool immediate)
	{
		long version = ++_version;
		if (card == ReadAloudCard.Off)
		{
			if (immediate)
			{
				Clear();
			}
			else
			{
				BackgroundWork.Run(FallbackArea.Ui, () => ClearAfterGraceAsync(version), FallbackReason.TapFailed); // an idle between two reads is not a stop: a Playing a tick later keeps the session
			}

			return;
		}

		HoldSession(); // the audio session stays held in every mode: it keeps the read alive, it is not the lock-screen card
		HookCommands();
		_card = card;
		_title = title;
		Redraw();
	}

	/// <summary>Slice 598 item 11: the details changed (the switch flipped, the page turned): draw the card again for the card last shown.</summary>
	public void Refresh()
	{
		if (_sessionHeld)
		{
			Redraw();
		}
	}

	private ReadAloudCard _card;
	private string _title = string.Empty;

	// Mock LockScreen (on) shows Now Playing with the playlist line, the position and the previous, play or pause and next commands; LockScreenHidden (off) has no Now Playing info and no remote commands at all.
	private void Redraw()
	{
		ReadAloudDetails details = ReadAloudHost.Details;
		bool media = LockScreenCardRules.HasMediaCard(details.Mode);
		MPNowPlayingInfoCenter.DefaultCenter.NowPlaying = media ? BuildInfo(_card, _title, details) : null!;
		ApplyCommands(details, media);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] ios now-playing {_card} mode {details.Mode}");
#endif
	}

	private void ApplyCommands(ReadAloudDetails details, bool media)
	{
		MPRemoteCommandCenter commands = MPRemoteCommandCenter.Shared;
		bool queue = media && LockScreenCardRules.ShowsQueueControls(details.Mode);
		commands.PlayCommand.Enabled = media;
		commands.PauseCommand.Enabled = media;
		commands.PreviousTrackCommand.Enabled = queue && details.HasPrevious;
		commands.NextTrackCommand.Enabled = queue && details.HasNext;
	}

	private long _version;

	private async Task ClearAfterGraceAsync(long version)
	{
		await Task.Delay(ReadAloudRules.OffGrace);
		await MainThread.InvokeOnMainThreadAsync(() =>
		{
			if (_version == version)
			{
				Clear();
			}
		});
	}

	private void Clear()
	{
		MPNowPlayingInfoCenter.DefaultCenter.NowPlaying = null!; // nil clears the card
		if (_sessionHeld)
		{
			_sessionHeld = false;
			IosAudioSession.Deactivate(this);
		}
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write("[ReadAloud] ios now-playing off");
#endif
	}

	private void HoldSession()
	{
		if (_sessionHeld)
		{
			return;
		}

		_sessionHeld = true;
		IosAudioSession.Activate(this);
	}

	private static MPNowPlayingInfo BuildInfo(ReadAloudCard card, string title, ReadAloudDetails details)
	{
		var info = new MPNowPlayingInfo
		{
			Title = title,
			PlaybackRate = LockScreenCardRules.NowPlayingRate(details.Mode, ReadAloudRules.HoldsForeground(card)),
		};
		if (LockScreenCardRules.ShowsQueueControls(details.Mode))
		{
			info.Artist = details.Line; // "{playlist} · story n of m"
			info.PlaybackDuration = details.DurationMs / 1000.0;
			info.ElapsedPlaybackTime = details.PositionMs / 1000.0;
		}

		MPMediaItemArtwork? artwork = LoadArtwork(details.CoverFile);
		if (artwork is not null)
		{
			info.Artwork = artwork;
		}

		return info;
	}

	private static MPMediaItemArtwork? LoadArtwork(string? coverFile)
	{
		if (string.IsNullOrEmpty(coverFile) || !File.Exists(coverFile))
		{
			return null;
		}

		UIImage? image = UIImage.FromFile(coverFile);
		// The UIImage-only constructor is obsolete since iOS 10; the size-and-handler one returns the same image for any size the lock screen asks for.
		return image is null ? null : new MPMediaItemArtwork(image.Size, _ => image);
	}

	private void HookCommands()
	{
		if (_commandsHooked)
		{
			return;
		}

		_commandsHooked = true;
		MPRemoteCommandCenter commands = MPRemoteCommandCenter.Shared;
		commands.PlayCommand.AddTarget(_ => Raise(ReadAloudHost.RaisePlayOnMain));
		commands.PauseCommand.AddTarget(_ => Raise(ReadAloudHost.RaisePauseOnMain));
		commands.PreviousTrackCommand.AddTarget(_ => Raise(ReadAloudHost.RaisePreviousOnMain));
		commands.NextTrackCommand.AddTarget(_ => Raise(ReadAloudHost.RaiseNextOnMain));
	}

	private static MPRemoteCommandHandlerStatus Raise(Action raise)
	{
		raise();
		return MPRemoteCommandHandlerStatus.Success;
	}
}
