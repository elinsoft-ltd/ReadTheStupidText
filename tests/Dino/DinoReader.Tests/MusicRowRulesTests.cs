using DinoReader.Core.MusicDownloads;

namespace DinoReader.Tests;

/// <summary>Slice 656d D1: what a music row shows, and which rows play.</summary>
public sealed class MusicRowRulesTests
{
	private static readonly DateTimeOffset Later = new(2026, 12, 17, 9, 5, 0, TimeSpan.Zero);

	[Fact]
	public void A_track_on_the_phone_is_ready_whatever_the_queue_says()
	{
		Assert.True(MusicRowRules.Shown(true, TrackDownloadState.Waiting).IsReady);
		Assert.True(MusicRowRules.Shown(true, TrackDownloadState.Downloading(35)).IsReady);
	}

	[Fact]
	public void A_queue_ready_track_with_no_file_shows_waiting()
	{
		Assert.Equal(TrackDownloadKind.Waiting, MusicRowRules.Shown(false, TrackDownloadState.Ready).Kind);
	}

	[Fact]
	public void Other_queue_states_pass_through()
	{
		TrackDownloadState downloading = MusicRowRules.Shown(false, TrackDownloadState.Downloading(35));
		Assert.Equal(TrackDownloadKind.Downloading, downloading.Kind);
		Assert.Equal(35, downloading.Percent);
		Assert.Equal(TrackDownloadKind.RetryLater, MusicRowRules.Shown(false, TrackDownloadState.RetryLater(Later)).Kind);
		Assert.Equal(TrackDownloadKind.Waiting, MusicRowRules.Shown(false, TrackDownloadState.Waiting).Kind);
	}

	[Fact]
	public void Only_a_ready_row_plays()
	{
		Assert.True(MusicRowRules.CanPlay(TrackDownloadState.Ready));
		Assert.False(MusicRowRules.CanPlay(TrackDownloadState.Waiting));
		Assert.False(MusicRowRules.CanPlay(TrackDownloadState.Downloading(50)));
		Assert.False(MusicRowRules.CanPlay(TrackDownloadState.RetryLater(Later)));
	}
}
