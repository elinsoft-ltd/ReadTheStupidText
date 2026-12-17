namespace DinoReader.Core.MusicDownloads;

/// <summary>Slice 656d: what a row of the music page shows for one track, pure. A track on the phone is Ready whatever the queue says; any other track shows the queue's state (a queue that says Ready with no file on the phone is Waiting again).</summary>
public static class MusicRowRules
{
	/// <summary>The state a row shows: Ready when the file is on the phone, else the queue's state (never Ready).</summary>
	public static TrackDownloadState Shown(bool onPhone, TrackDownloadState queueState)
	{
		if (onPhone)
		{
			return TrackDownloadState.Ready;
		}

		return queueState.IsReady ? TrackDownloadState.Waiting : queueState;
	}

	/// <summary>Whether the row's play button works: only a track on the phone plays (the owner's words: a greyed row's play does nothing).</summary>
	public static bool CanPlay(TrackDownloadState shown) => shown.IsReady;
}
