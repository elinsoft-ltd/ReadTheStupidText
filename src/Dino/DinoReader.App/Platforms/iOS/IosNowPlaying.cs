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

		HoldSession();
		HookCommands();
		MPNowPlayingInfoCenter.DefaultCenter.NowPlaying = BuildInfo(card, title, coverFile);
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[ReadAloud] ios now-playing {card}");
#endif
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

	private static MPNowPlayingInfo BuildInfo(ReadAloudCard card, string title, string? coverFile)
	{
		var info = new MPNowPlayingInfo
		{
			Title = title,
			PlaybackRate = ReadAloudRules.HoldsForeground(card) ? 1.0 : 0.0,
		};
		MPMediaItemArtwork? artwork = LoadArtwork(coverFile);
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
		commands.PlayCommand.Enabled = true;
		commands.PauseCommand.Enabled = true;
		commands.PlayCommand.AddTarget(_ => Raise(ReadAloudHost.RaisePlayOnMain));
		commands.PauseCommand.AddTarget(_ => Raise(ReadAloudHost.RaisePauseOnMain));
	}

	private static MPRemoteCommandHandlerStatus Raise(Action raise)
	{
		raise();
		return MPRemoteCommandHandlerStatus.Success;
	}
}
