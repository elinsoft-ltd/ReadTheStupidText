using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 484 item 1: the parents' playlist rules for the background music.</summary>
public class MusicPlaylistTests
{
	private static readonly string[] Ids = ["a", "b", "c", "d"];

	private static MusicPlaylist New(IEnumerable<string>? order = null, IEnumerable<string>? off = null, string? repeat = null, MusicMode mode = MusicMode.PlayNext) =>
		new(Ids, order, off, repeat, mode);

	[Fact]
	public void A_new_playlist_is_the_owners_order_with_every_track_on_and_plays_the_next_one()
	{
		MusicPlaylist list = New();

		Assert.Equal(Ids, list.Order);
		Assert.Empty(list.OffTracks);
		Assert.Equal(MusicMode.PlayNext, list.Mode);
		Assert.Equal("a", list.First());
	}

	[Fact]
	public void A_tick_press_counts_as_a_change_only_when_the_tick_really_moves()
	{
		MusicPlaylist list = New();

		Assert.False(list.TryChangeOn("a", true)); // already on: asking for the state it has changes nothing
		Assert.True(list.TryChangeOn("a", false));
		Assert.False(list.TryChangeOn("a", false)); // already off
		Assert.True(list.TryChangeOn("a", true));
		Assert.False(list.TryChangeOn("nope", true)); // not a shown track

		MusicPlaylist last = New(off: ["a", "b", "c"]);
		Assert.False(last.TryChangeOn("d", false)); // the last ticked track cannot be switched off
	}

	[Fact]
	public void The_next_track_follows_the_order_and_wraps_to_the_first()
	{
		MusicPlaylist list = New();

		Assert.Equal("b", list.NextAfter("a"));
		Assert.Equal("a", list.NextAfter("d"));
	}

	[Fact]
	public void A_track_that_is_off_is_skipped_and_the_wrap_skips_it_too()
	{
		MusicPlaylist list = New(off: ["b", "a"]);

		Assert.Equal("c", list.First());
		Assert.Equal("c", list.NextAfter("a"));
		Assert.Equal("d", list.NextAfter("c"));
		Assert.Equal("c", list.NextAfter("d"));
	}

	[Fact]
	public void The_last_track_that_is_on_cannot_be_switched_off()
	{
		MusicPlaylist list = New(off: ["a", "b", "c"]);

		Assert.False(list.TrySetOn("d", false));
		Assert.True(list.IsOn("d"));
		Assert.True(list.TrySetOn("a", true));
		Assert.True(list.TrySetOn("d", false));
		Assert.Equal(1, list.OnCount);
	}

	[Fact]
	public void Switching_a_track_off_twice_or_on_twice_is_harmless()
	{
		MusicPlaylist list = New();

		Assert.True(list.TrySetOn("b", false));
		Assert.True(list.TrySetOn("b", false));
		Assert.Equal(3, list.OnCount);
		Assert.True(list.TrySetOn("b", true));
		Assert.True(list.TrySetOn("b", true));
		Assert.Equal(4, list.OnCount);
	}

	[Fact]
	public void A_track_the_pack_does_not_have_is_refused()
	{
		MusicPlaylist list = New();

		Assert.False(list.TrySetOn("zzz", false));
		Assert.False(list.TrySetRepeatTrack("zzz"));
		Assert.False(list.IsOn("zzz"));
	}

	[Fact]
	public void Moving_a_track_changes_the_order_and_the_next_track_follows_it()
	{
		MusicPlaylist list = New();

		Assert.True(list.Move(3, 0));

		Assert.Equal(["d", "a", "b", "c"], list.Order);
		Assert.Equal("d", list.First());
		Assert.Equal("a", list.NextAfter("d"));
	}

	[Theory]
	[InlineData(-1, 1)]
	[InlineData(1, 9)]
	[InlineData(2, 2)]
	public void A_move_out_of_range_or_to_the_same_place_changes_nothing(int from, int to)
	{
		MusicPlaylist list = New();

		Assert.False(list.Move(from, to));

		Assert.Equal(Ids, list.Order);
	}

	[Fact]
	public void Repeat_the_same_plays_the_chosen_track_again_even_when_the_playlist_has_it_off()
	{
		MusicPlaylist list = New(off: ["c"], repeat: "c", mode: MusicMode.RepeatSame);

		Assert.Equal("c", list.First());
		Assert.Equal("c", list.NextAfter("c"));
		Assert.Equal("c", list.NextAfter("a"));
	}

	[Fact]
	public void The_repeat_track_defaults_to_the_first_track_and_can_be_chosen()
	{
		MusicPlaylist list = New(mode: MusicMode.RepeatSame);

		Assert.Equal("a", list.RepeatTrack);
		Assert.True(list.TrySetRepeatTrack("d"));
		Assert.Equal("d", list.NextAfter("a"));
	}

	[Fact]
	public void A_track_not_on_the_phone_cannot_be_the_repeat_track()
	{
		MusicPlaylist list = New(mode: MusicMode.RepeatSame);
		list.SetReady(["a"]);

		Assert.False(list.TrySetRepeatTrack("d"));
		Assert.Equal("a", list.RepeatTrack);
		list.SetReady(["a", "d"]);
		Assert.True(list.TrySetRepeatTrack("d"));
	}

	[Fact]
	public void Switching_the_mode_keeps_the_order_the_ticks_and_the_repeat_track_so_switching_back_restores_the_playlist()
	{
		MusicPlaylist list = New();
		list.Move(2, 0);
		list.TrySetOn("b", false);

		list.SetMode(MusicMode.RepeatSame);
		list.TrySetRepeatTrack("d");
		list.SetMode(MusicMode.PlayNext);

		Assert.Equal(["c", "a", "b", "d"], list.Order);
		Assert.False(list.IsOn("b"));
		Assert.Equal("d", list.RepeatTrack);
		Assert.Equal("c", list.First());
		Assert.Equal("d", list.NextAfter("a"));
	}

	[Fact]
	public void Reset_brings_back_the_owners_order_with_every_track_on_and_keeps_the_mode_and_repeat_track()
	{
		MusicPlaylist list = New(mode: MusicMode.RepeatSame);
		list.Move(0, 3);
		list.TrySetOn("a", false);
		list.TrySetRepeatTrack("c");

		list.Reset();

		Assert.Equal(Ids, list.Order);
		Assert.Empty(list.OffTracks);
		Assert.Equal(MusicMode.RepeatSame, list.Mode);
		Assert.Equal("c", list.RepeatTrack);
	}

	[Fact]
	public void Reset_drops_a_duplicate_id_the_manifest_repeats_like_the_constructor_does()
	{
		var list = new MusicPlaylist(["a", "b", "a"]);

		list.Reset();

		Assert.Equal(["a", "b"], list.Order);
	}

	[Theory]
	[InlineData("../../x")]
	[InlineData("1/2")]
	[InlineData("1\\2")]
	[InlineData("1.0")]
	[InlineData("")]
	public void A_catalog_version_that_is_not_plain_digits_is_not_a_music_entry(string version) =>
		Assert.Null(MusicPackEntry.Find($$"""[{"id":"dino-music","kind":"music","version":"{{version.Replace("\\", "\\\\")}}","sha256":"abc","url":"https://h/m.zip"}]"""));

	[Fact]
	public void A_saved_order_is_reconciled_with_the_pack_unknown_tracks_dropped_and_new_ones_added_at_the_end()
	{
		MusicPlaylist list = New(order: ["c", "gone", "a", "c"]);

		Assert.Equal(["c", "a", "b", "d"], list.Order);
	}

	[Fact]
	public void Slice_655_a_saved_order_holding_a_removed_first_track_plays_without_it_and_a_fresh_order_starts_with_the_pack_first_track()
	{
		string[] pack = ["dunes", "dust", "piano"];

		Assert.Equal("dust", new MusicPlaylist(pack, ["esta-tarde", "dust", "dunes", "piano"], null, null, MusicMode.PlayNext).First());
		Assert.Equal("dunes", new MusicPlaylist(pack, null, null, null, MusicMode.PlayNext).First());
	}

	[Fact]
	public void A_saved_state_with_every_track_off_is_not_kept()
	{
		MusicPlaylist list = New(off: Ids);

		Assert.Equal(4, list.OnCount);
	}

	[Fact]
	public void A_saved_off_track_or_repeat_track_the_pack_no_longer_has_is_dropped()
	{
		MusicPlaylist list = New(off: ["gone", "b"], repeat: "gone");

		Assert.Equal(["b"], list.OffTracks);
		Assert.Equal("a", list.RepeatTrack);
	}

	[Fact]
	public void A_pack_with_no_tracks_plays_nothing()
	{
		var list = new MusicPlaylist([]);

		Assert.Null(list.First());
		Assert.Null(list.NextAfter(null));
		list.SetMode(MusicMode.RepeatSame);
		Assert.Null(list.First());
	}

	[Fact]
	public void An_ended_track_not_in_the_list_starts_from_the_beginning()
	{
		MusicPlaylist list = New(off: ["a"]);

		Assert.Equal("b", list.NextAfter("not-there"));
		Assert.Equal("b", list.NextAfter(null));
	}

	[Fact]
	public void The_pack_manifest_gives_the_tracks_in_the_owners_order_the_loudness_and_the_credits()
	{
		const string json = """
			{"id":"dino-music","kind":"music","version":"1","defaultLoudness":0.45,
			 "tracks":[{"id":"b","title":"Bee","author":"X","file":"b.m4a","seconds":61,"sha256":"h","order":1},{"id":"a","title":"Ay","author":"Y","file":"a.m4a","seconds":120,"sha256":"h2","order":0}],
			 "credits":["\"Ay\" by Y, CC BY 4.0"]}
			""";

		MusicPackManifest? manifest = MusicPackManifest.Parse(json);

		Assert.NotNull(manifest);
		Assert.Equal(["a", "b"], manifest.DefaultOrder);
		Assert.Equal(0.45, manifest.DefaultLoudness);
		Assert.Equal("Bee", manifest.Tracks[0].Title);
		Assert.Single(manifest.Credits);
	}

	[Theory]
	[InlineData("")]
	[InlineData("not json")]
	[InlineData("{}")]
	[InlineData("{\"tracks\":[]}")]
	[InlineData("{\"tracks\":[{\"title\":\"no id\"}]}")]
	public void A_file_that_is_not_a_music_manifest_reads_as_none(string json) => Assert.Null(MusicPackManifest.Parse(json));

	[Fact]
	public void The_music_entry_is_found_in_a_catalog_that_also_lists_other_kinds()
	{
		const string catalog = """
			[{"id":"supertonic-3","kind":"voice","version":"2","sizeBytes":5,"sha256":"x","url":"https://h/s.zip"},
			 {"id":"dino-music","kind":"music","version":"1","sizeBytes":28255791,"sha256":"abc","url":"https://h/dino-music-1.zip"}]
			""";

		MusicPackEntry? entry = MusicPackEntry.Find(catalog);

		Assert.NotNull(entry);
		Assert.Equal("https://h/dino-music-1.zip", entry.Url);
		Assert.Equal("abc", entry.Sha256);
		Assert.Equal(28255791, entry.SizeBytes);
		Assert.Null(MusicPackEntry.Find("[{\"id\":\"supertonic-3\"}]"));
		Assert.Null(MusicPackEntry.Find("garbage"));
	}

	[Theory]
	[InlineData(0.0, 0.0)]
	[InlineData(0.25, 0.225)]
	[InlineData(0.5, 0.45)]
	[InlineData(1.0, MusicLoudness.MaxVolume)]
	public void The_loudness_slider_puts_dinos_level_at_the_middle_mark_and_never_reaches_full_volume(double position, double volume) =>
		Assert.Equal(volume, MusicLoudness.VolumeFor(position, 0.45), 6);

	[Fact]
	public void The_loudness_follows_the_slider_up_and_stays_inside_zero_and_the_cap()
	{
		Assert.True(MusicLoudness.VolumeFor(0.75, 0.45) > 0.45);
		Assert.Equal(0, MusicLoudness.VolumeFor(-3, 0.45));
		Assert.Equal(MusicLoudness.MaxVolume, MusicLoudness.VolumeFor(7, 0.45), 6);
		Assert.Equal(MusicLoudness.MaxVolume, MusicLoudness.VolumeFor(0.5, 5), 6); // an owner's level above the cap is capped
	}

	[Fact]
	public void A_saved_order_holding_a_track_the_new_pack_dropped_is_rebuilt_without_it()
	{
		string[] newPack = ["b", "c", "d"]; // "a" was removed by a pack update
		MusicPlaylist list = new(newPack, ["c", "a", "b", "d"], ["a"], "a", MusicMode.PlayNext);

		Assert.Equal(["c", "b", "d"], list.Order);
		Assert.Equal("c", list.First());
		Assert.Equal("c", list.NextAfter("a")); // the removed id playing on: the next track starts, music does not stop
		Assert.Equal("c", list.NextAfter("d"));
		Assert.Equal("c", list.RepeatTrack); // the repeat track fell back to the first ticked one
	}

	[Fact]
	public void Repeat_the_same_with_a_removed_track_repeats_the_first_track_of_the_new_pack()
	{
		MusicPlaylist list = new(["b", "c"], ["a", "b", "c"], null, "a", MusicMode.RepeatSame);

		Assert.Equal("b", list.NextAfter("a"));
	}

	[Fact]
	public void The_saved_form_of_the_ids_round_trips()
	{
		string saved = MusicPlaylist.Encode(["c", "a"]);

		Assert.Equal(["c", "a"], MusicPlaylist.Decode(saved));
		Assert.Empty(MusicPlaylist.Decode(null));
		Assert.Empty(MusicPlaylist.Decode(""));
	}

	private static readonly string[] OldPack = ["esta-tarde", "a", "b", "c", "dunes"];
	private static readonly string[] NewPack = ["dunes", "a", "b", "c"];

	[Fact]
	public void A_saved_order_equal_to_the_old_default_follows_the_new_default_so_dunes_comes_first()
	{
		IReadOnlyList<string> saved = MusicPlaylist.RebaseOnNewPack(OldPack, OldPack, NewPack);
		var list = new MusicPlaylist(NewPack, saved);

		Assert.Equal(NewPack, saved);
		Assert.Equal("dunes", list.Order[0]);
		Assert.DoesNotContain("esta-tarde", list.Order);
	}

	[Fact]
	public void An_unticked_track_with_the_same_order_still_follows_the_new_default_and_the_ticks_stay()
	{
		IReadOnlyList<string> saved = MusicPlaylist.RebaseOnNewPack(OldPack, OldPack, NewPack);
		var list = new MusicPlaylist(NewPack, saved, offTracks: ["esta-tarde", "b"]);

		Assert.Equal(NewPack, list.Order);
		Assert.Equal(["b"], list.OffTracks);
	}

	[Fact]
	public void A_real_reorder_by_the_parent_is_kept()
	{
		string[] reordered = ["a", "esta-tarde", "b", "c", "dunes"];

		Assert.Equal(reordered, MusicPlaylist.RebaseOnNewPack(reordered, OldPack, NewPack));
	}

	[Fact]
	public void Own_tracks_keep_their_places_and_an_empty_saved_order_stays_empty()
	{
		string own = OwnMusic.IdPrefix + "x";

		Assert.Equal([own, .. NewPack], MusicPlaylist.RebaseOnNewPack([own, .. OldPack], OldPack, NewPack));
		Assert.Empty(MusicPlaylist.RebaseOnNewPack([], OldPack, NewPack));
	}

	[Fact]
	public void An_own_track_the_parent_moved_below_dino_tracks_stays_there_after_the_update()
	{
		string own = OwnMusic.IdPrefix + "x";
		var list = new MusicPlaylist(NewPack, MusicPlaylist.RebaseOnNewPack(["esta-tarde", "a", own, "b", "c", "dunes"], OldPack, NewPack), ownTracks: [own]);

		Assert.Equal(["dunes", "a", own, "b", "c"], list.Order);
	}
}
