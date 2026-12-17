using DinoReader.Core;
using DinoReader.Core.MusicDownloads;

namespace DinoReader.Tests;

/// <summary>Slice 656b: the pure rules of the music download queue: track states, the plan, the retry rule and the playlist of ready tracks.</summary>
public class MusicDownloadRulesTests
{
	private static readonly string[] NineIds = ["dunes", "t2", "t3", "t4", "t5", "t6", "t7", "t8", "t9"];

	private static MusicListedTrack Track(string id, int order, string? sha = null) =>
		new(id, id, "author", $"dino-music-{id}.m4a", 60, sha ?? $"sha-{id}", 1000, order, $"https://example.test/{id}.m4a");

	private static List<MusicListedTrack> Nine() => [.. NineIds.Select((id, i) => Track(id, i))];

	private static List<PhoneMusicFile> Packs13Folder() => [.. NineIds.Select(id => new PhoneMusicFile($"{id}.mp3", $"sha-{id}"))];

	[Theory]
	[InlineData(0, 0)]
	[InlineData(4, 0)]
	[InlineData(5, 5)]
	[InlineData(99, 95)]
	[InlineData(100, 100)]
	public void Downloading_percent_rounds_down_to_five_percent_steps(int percent, int shown)
	{
		TrackDownloadState state = TrackDownloadState.Downloading(percent);

		Assert.Equal(TrackDownloadKind.Downloading, state.Kind);
		Assert.Equal(shown, state.Percent);
	}

	[Fact]
	public void The_other_states_carry_what_the_row_needs()
	{
		DateTimeOffset next = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

		Assert.Equal(TrackDownloadKind.Waiting, TrackDownloadState.Waiting.Kind);
		Assert.True(TrackDownloadState.Ready.IsReady);
		Assert.Equal(next, TrackDownloadState.RetryLater(next).NextTry);
		Assert.Equal(TrackDownloadKind.RetryLater, TrackDownloadState.RetryLater(next).Kind);
		Assert.Equal(0, TrackDownloadState.Downloading(-7).Percent);
		Assert.Equal(100, TrackDownloadState.Downloading(250).Percent);
	}

	[Fact]
	public void A_fresh_phone_fetches_every_track_in_list_order_and_deletes_nothing()
	{
		MusicDownloadPlan plan = MusicDownloadPlan.Build(Nine(), []);

		Assert.Equal(NineIds, plan.Fetch.Select(t => t.Id));
		Assert.Empty(plan.Delete);
		Assert.Empty(plan.Ready);
	}

	[Fact]
	public void The_packs_13_folder_with_nine_matching_shas_is_all_ready_and_fetches_nothing()
	{
		MusicDownloadPlan plan = MusicDownloadPlan.Build(Nine(), Packs13Folder());

		Assert.Empty(plan.Fetch);
		Assert.Empty(plan.Delete);
		Assert.Equal(NineIds, plan.Ready.Select(t => t.Id));
	}

	[Fact]
	public void One_changed_track_is_fetched_and_its_old_file_deleted()
	{
		List<MusicListedTrack> tracks = Nine();
		tracks[3] = Track("t4", 3, "sha-t4-new");

		MusicDownloadPlan plan = MusicDownloadPlan.Build(tracks, Packs13Folder());

		Assert.Equal(["t4"], plan.Fetch.Select(t => t.Id));
		Assert.Equal(["t4.mp3"], plan.Delete);
		Assert.Equal(8, plan.Ready.Count);
	}

	[Fact]
	public void One_removed_track_has_its_file_deleted_and_nothing_fetched()
	{
		List<MusicListedTrack> tracks = Nine();
		tracks.RemoveAt(8);

		MusicDownloadPlan plan = MusicDownloadPlan.Build(tracks, Packs13Folder());

		Assert.Empty(plan.Fetch);
		Assert.Equal(["t9.mp3"], plan.Delete);
		Assert.Equal(8, plan.Ready.Count);
	}

	[Fact]
	public void Hex_case_of_the_sha_does_not_matter()
	{
		List<PhoneMusicFile> files = [new("a.m4a", "SHA-DUNES")];

		MusicDownloadPlan plan = MusicDownloadPlan.Build([Track("dunes", 0, "sha-dunes")], files);

		Assert.Empty(plan.Fetch);
		Assert.Empty(plan.Delete);
		Assert.Equal(["dunes"], plan.Ready.Select(t => t.Id));
	}

	[Fact]
	public void A_duplicate_keeps_the_copy_the_track_file_names()
	{
		List<PhoneMusicFile> files = [new("other.m4a", "sha-dunes"), new("dino-music-dunes.m4a", "sha-dunes")];

		MusicDownloadPlan plan = MusicDownloadPlan.Build([Track("dunes", 0)], files);

		Assert.Equal(["other.m4a"], plan.Delete);
	}

	[Fact]
	public void A_second_copy_of_the_same_sha_is_deleted_once()
	{
		List<PhoneMusicFile> files = [new("a.m4a", "sha-dunes"), new("b.m4a", "sha-dunes")];

		MusicDownloadPlan plan = MusicDownloadPlan.Build(Nine(), files);

		Assert.Equal(["b.m4a"], plan.Delete);
		Assert.Equal(["dunes"], plan.Ready.Select(t => t.Id));
	}

	[Fact]
	public void The_saved_order_decides_the_fetch_order_so_dunes_moved_down_comes_later()
	{
		string[] saved = ["t2", "t3", "dunes"];

		MusicDownloadPlan plan = MusicDownloadPlan.Build(Nine(), [], saved);

		Assert.Equal(["t2", "t3", "dunes", "t4", "t5", "t6", "t7", "t8", "t9"], plan.Fetch.Select(t => t.Id));
	}

	[Fact]
	public void A_saved_order_with_unknown_ids_ignores_them()
	{
		MusicDownloadPlan plan = MusicDownloadPlan.Build(Nine(), [], ["gone", "t3"]);

		Assert.Equal("t3", plan.Fetch[0].Id);
		Assert.Equal(9, plan.Fetch.Count);
	}

	[Fact]
	public void A_failed_track_is_due_at_once_when_the_app_opens_or_the_network_returns()
	{
		DateTimeOffset now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
		DateTimeOffset failed = now.AddMinutes(-5);

		Assert.False(MusicRetryRule.IsDue(failed, now));
		Assert.True(MusicRetryRule.IsDue(failed, now, appOpened: true));
		Assert.True(MusicRetryRule.IsDue(failed, now, networkBack: true));
		Assert.True(MusicRetryRule.IsDue(null, now));
	}

	[Fact]
	public void A_failed_track_is_due_again_an_hour_after_the_last_try_and_never_gives_up()
	{
		DateTimeOffset failed = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

		Assert.False(MusicRetryRule.IsDue(failed, failed.AddMinutes(59)));

		DateTimeOffset clock = failed.AddMinutes(60);
		Assert.True(MusicRetryRule.IsDue(failed, clock));
		Assert.Equal(failed.AddHours(1), MusicRetryRule.NextTry(failed));

		// the try fails again: another hour, and so on with no count
		DateTimeOffset again = clock;
		for (int attempt = 0; attempt < 50; attempt++)
		{
			Assert.False(MusicRetryRule.IsDue(again, again.AddMinutes(30)));
			again = MusicRetryRule.NextTry(again);
			Assert.True(MusicRetryRule.IsDue(again.AddHours(-1), again));
		}
	}

	[Fact]
	public void A_playlist_with_only_dunes_ready_plays_dunes_and_skips_the_rest()
	{
		MusicPlaylist list = new(NineIds, readyTracks: ["dunes"]);

		Assert.Equal("dunes", list.First());
		Assert.Equal("dunes", list.NextAfter("dunes"));
		Assert.Equal(NineIds, list.Order);
		Assert.Equal(9, list.OnCount);
	}

	[Fact]
	public void A_track_that_arrives_later_joins_at_its_saved_place()
	{
		string[] saved = ["t2", "dunes", "t3"];
		MusicPlaylist list = new(NineIds, saved, readyTracks: ["dunes", "t4"]);
		Assert.Equal("dunes", list.First());
		Assert.Equal("t4", list.NextAfter("dunes"));

		list.SetReady(["dunes", "t3", "t4"]);

		Assert.Equal("t3", list.NextAfter("dunes"));
		list.SetReady(["dunes", "t2", "t3", "t4"]);
		Assert.Equal("t2", list.First());
		Assert.Equal("dunes", list.NextAfter("t2"));
	}

	[Fact]
	public void No_ready_track_plays_nothing_and_the_ticks_still_work()
	{
		MusicPlaylist list = new(NineIds, readyTracks: []);

		Assert.Null(list.First());
		Assert.Null(list.NextAfter(null));
		Assert.True(list.TrySetOn("t2", false));
		Assert.False(list.IsOn("t2"));
	}

	[Fact]
	public void Repeat_the_same_gives_way_to_a_ready_track_while_the_chosen_one_downloads()
	{
		MusicPlaylist list = new(NineIds, repeatTrack: "t5", mode: MusicMode.RepeatSame, readyTracks: ["dunes"]);

		Assert.Equal("dunes", list.First());
		list.SetReady(["dunes", "t5"]);
		Assert.Equal("t5", list.NextAfter("dunes"));
	}

	[Fact]
	public void The_parents_own_tracks_always_play()
	{
		MusicPlaylist list = new(NineIds, ownTracks: ["own-1"], readyTracks: []);

		Assert.Equal("own-1", list.First());
	}
}
