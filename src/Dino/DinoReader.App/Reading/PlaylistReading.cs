using DinoReader.Core;
using DinoReader.Core.Playlists;
using Microsoft.Extensions.DependencyInjection;
using Sirous.Reading.Application;
using FallbackArea = Sirous.Reading.Application.Usage.FallbackArea;
using FallbackReason = Sirous.Reading.Application.Usage.FallbackReason;

namespace DinoReader;

/// <summary>
/// Slice 598: one playlist being read. It holds the queue (the playable books in order, item 1) and the playlist's name for the reading page's line; the reading page is "in playlist mode" while it holds one.
/// A book opened from the shelf has none, so it reads as it always did.
/// </summary>
public sealed class PlaylistReading
{
	public PlaylistReading(Playlist playlist, IEnumerable<string> playableIds)
	{
		Playlist = playlist;
		Queue = new PlayQueue(playableIds);
	}

	public Playlist Playlist { get; }

	public PlayQueue Queue { get; }

	/// <summary>The "{playlist} · story n of m" line's numbers.</summary>
	public int Position => Queue.Position;

	public int Count => Queue.Count;
}

public partial class ReadingPage
{
	private bool _playlistMoving; // one move per book: the end of the read and a tap on "Next story" never both open the next one

	/// <summary>Slice 598: set (before <see cref="Load"/>) when this book was opened by a playlist's Play; null for a book opened from the shelf.</summary>
	internal PlaylistReading? PlaylistMode { get; set; }

	// Decisions 8 and 14: the first book of a playlist and every shelf book say their name; a later book of a playlist says "Now, the story of ..." (the previous book's ending already played over its back cover).
	private void ApplyPlaylistOpening()
	{
		BookStartKind kind = PlaylistSpeech.KindOf(PlaylistMode is not null, PlaylistMode?.Position ?? 0);
		_session.OpeningLine = kind == BookStartKind.LaterInPlaylist ? SpokenLine.NowStory : SpokenLine.Title;
		if (PlaylistMode is not null)
		{
			PlaylistLog.Write($"book {PlaylistMode.Position} of {PlaylistMode.Count} opens with {_session.OpeningLine} music-at {(long)_services.GetRequiredService<BackgroundMusic>().Position.TotalMilliseconds}ms");
		}
	}

	// Decision 15: the book's read reached its end (the ending line included): the next playable book opens by itself, no wait. After the last one the page stays on its back cover (decision 17).
	// Slice 814: a book with no ending line has only just turned to its back cover, so that is shown for the silent beat first.
	private void MoveOnWhenPlaylistBookEnds()
	{
		if (PlaylistMode is not { } playlist || !_session.Finished || !_onStack || !playlist.Queue.HasNext || _playlistHoldsCover)
		{
			return;
		}

		PlaylistLog.Write($"book ended, queue has next={playlist.Queue.HasNext} holds back cover={_backShownForEnd}");
		if (_backShownForEnd)
		{
			_playlistHoldsCover = true;
			BackgroundWork.Run(FallbackArea.Ui, () => HoldBackCoverThenMoveAsync(playlist), FallbackReason.TapFailed);
			return;
		}

		MoveInPlaylist(playlist, forward: true);
	}

	private bool _playlistHoldsCover;

	// Read again, a swipe or "Previous story" during the beat owns what happens next.
	private async Task HoldBackCoverThenMoveAsync(PlaylistReading playlist)
	{
		await Task.Delay(PlaybackSteps.BeatMilliseconds);
		_playlistHoldsCover = false;
		if (_session.Finished && _onStack)
		{
			MoveInPlaylist(playlist, forward: true);
		}
	}

	/// <summary>"Previous story" (-1) and "Next story" (+1): jumps in the queue. At either end nothing moves.</summary>
	internal void JumpInPlaylist(int step)
	{
		if (PlaylistMode is { } playlist)
		{
			MoveInPlaylist(playlist, forward: step >= 0);
		}
	}

	private void MoveInPlaylist(PlaylistReading playlist, bool forward)
	{
		if (_playlistMoving)
		{
			return;
		}

		_playlistMoving = true;
		BackgroundWork.Run(FallbackArea.Ui, () => MoveAndOpenAsync(playlist, forward), FallbackReason.TapFailed);
	}

	// The flag stays set only while this page is being replaced; a throw (an unreadable story file) clears it so Prev/Next and the music stop still work.
	private async Task MoveAndOpenAsync(PlaylistReading playlist, bool forward)
	{
		bool replaced = false;
		try
		{
			replaced = await OpenQueueBookAsync(playlist, forward);
		}
		finally
		{
			if (!replaced)
			{
				_playlistMoving = false;
				// Books skipped on the way may have made this the last one, and no session event follows: decide the music (the fade) again, now that the page is not moving on.
				MainThread.BeginInvokeOnMainThread(StopOrFollowMusicAfterMove);
			}
		}
	}

	// The page left while the move ran: the music stop that came then was ignored (the page was moving on), so it stops now; otherwise the fade is decided again.
	private void StopOrFollowMusicAfterMove()
	{
		if (_onStack)
		{
			FollowReadWithMusic();
			return;
		}

		_services.GetRequiredService<BackgroundMusic>().Stop();
	}

	// Moves in the direction pressed; a book that cannot open (it lapsed meanwhile) is skipped and the move goes on the same way. When nothing is left, the queue goes back to the book on screen.
	private async Task<bool> OpenQueueBookAsync(PlaylistReading playlist, bool forward)
	{
		string? stay = playlist.Queue.Current;
		var actions = _services.GetRequiredService<StoryActions>();
		bool opened = false;
		try
		{
			while (true)
			{
				string? id = forward ? playlist.Queue.Next() : playlist.Queue.Previous();
				Story? next = id is null ? null : await _library.GetAsync(id);
				if (id is null || !_onStack)
				{
					return false; // the end of the playlist (or the page already left): this book stays
				}

				ReadingPage? pushed = null;
				if (next is not null && await actions.ReadAsync(Navigation, next, ReadOrigin, page => { page.PlaylistMode = playlist; pushed = page; }))
				{
					if (!_onStack || !Navigation.NavigationStack.Contains(this))
					{
						// The page was left while the next book was being opened: that book is not wanted, and this page is no longer there to replace.
						if (pushed is not null && Navigation.NavigationStack.Contains(pushed))
						{
							Navigation.RemovePage(pushed);
						}

						return false;
					}

					opened = true;
					Navigation.RemovePage(this);
					LeavePageIfOffStack(); // the removed page stops its read and its music now, not when the app next looks
					return true;
				}

				playlist.Queue.Skip(id);
			}
		}
		finally
		{
			if (!opened)
			{
				RestoreQueue(playlist, stay); // this page stays (nothing left, or a throw), so the queue goes back to its book
			}
		}
	}

	private static void RestoreQueue(PlaylistReading playlist, string? stay)
	{
		if (stay is not null)
		{
			playlist.Queue.GoTo(stay);
		}
	}

	// A book of a playlist that fails to read is skipped and the next one opens; the last one failing shows the usual message.
	private bool SkipFailedPlaylistBook()
	{
		if (PlaylistMode is not { } playlist || _story is null || !playlist.Queue.HasNext)
		{
			return false;
		}

		PlaylistLog.Write($"'{_story.Id}' failed to read, skipped");
		playlist.Queue.Skip(_story.Id);
		MoveInPlaylist(playlist, forward: true);
		return true;
	}
}
