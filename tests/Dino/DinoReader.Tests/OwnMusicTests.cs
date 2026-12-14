using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 619: the rules of the parent's own music and how it shares the playlist with Dino's.</summary>
public class OwnMusicTests
{
	private static readonly string[] Dino = ["a", "b", "c"];
	private static readonly string[] Own = ["own:new", "own:old"];

	private static MusicPlaylist New(IEnumerable<string>? order = null, IEnumerable<string>? off = null, string? repeat = null, MusicMode mode = MusicMode.PlayNext, MusicChoice choice = MusicChoice.DinoAndMine, string[]? own = null, string[]? dino = null) =>
		new(dino ?? Dino, order, off, repeat, mode, own ?? Own, choice);

	[Fact]
	public void Own_tracks_are_at_the_top_newest_first_and_ticked()
	{
		MusicPlaylist list = New(order: ["b", "a", "c"]);

		Assert.Equal(["own:new", "own:old", "b", "a", "c"], list.Order);
		Assert.True(list.IsOn("own:new"));
		Assert.Equal("own:new", list.First());
	}

	[Fact]
	public void A_track_added_later_goes_to_the_top_of_a_saved_order()
	{
		MusicPlaylist list = New(order: ["a", "own:old", "b", "c"]);

		Assert.Equal(["own:new", "a", "own:old", "b", "c"], list.Order);
	}

	[Fact]
	public void Dinos_and_mine_play_in_one_order()
	{
		MusicPlaylist list = New(order: ["a", "own:old", "b", "own:new", "c"]);

		Assert.Equal("own:old", list.NextAfter("a"));
		Assert.Equal("own:new", list.NextAfter("b"));
		Assert.Equal("a", list.NextAfter("c"));
	}

	[Fact]
	public void Only_mine_shows_counts_and_plays_only_own_tracks_and_loops()
	{
		MusicPlaylist list = New(order: ["a", "own:old", "b", "own:new", "c"], choice: MusicChoice.OnlyMine);

		Assert.Equal(["own:old", "own:new"], list.Order);
		Assert.Equal(2, list.OnCount);
		Assert.Equal("own:old", list.First());
		Assert.Equal("own:new", list.NextAfter("own:old"));
		Assert.Equal("own:old", list.NextAfter("own:new"));
		Assert.False(list.IsOn("a"));
		Assert.False(list.TrySetOn("a", false));
		Assert.False(list.TrySetRepeatTrack("a"));
	}

	[Fact]
	public void Only_mine_keeps_one_own_track_ticked_even_when_dinos_are_ticked()
	{
		MusicPlaylist list = New(off: ["own:new"], choice: MusicChoice.OnlyMine);

		Assert.False(list.TrySetOn("own:old", false));
	}

	[Fact]
	public void Only_mine_with_every_own_track_off_ticks_them_again_and_leaves_dinos_ticks_alone()
	{
		MusicPlaylist list = New(off: ["own:new", "own:old", "b"], choice: MusicChoice.OnlyMine);

		Assert.Equal(2, list.OnCount);
		Assert.Equal(["b"], list.OffTracks);
	}

	[Fact]
	public void Moving_under_only_mine_keeps_dinos_places()
	{
		MusicPlaylist list = New(order: ["own:old", "a", "b", "own:new", "c"], choice: MusicChoice.OnlyMine);

		Assert.True(list.Move(1, 0));

		Assert.Equal(["own:new", "own:old"], list.Order);
		Assert.Equal(["own:new", "own:old", "a", "b", "c"], list.SavedOrder);
	}

	[Fact]
	public void Repeat_the_same_works_with_only_mine_and_keeps_dinos_choice_for_later()
	{
		MusicPlaylist list = New(repeat: "b", mode: MusicMode.RepeatSame, choice: MusicChoice.OnlyMine);

		Assert.Equal("own:new", list.First());
		Assert.Equal("own:new", list.NextAfter("own:new"));
		Assert.Equal("b", list.SavedRepeatTrack);
	}

	[Fact]
	public void Removing_the_repeat_track_lets_the_first_ticked_one_take_over()
	{
		MusicPlaylist list = New(off: ["own:old"], repeat: "own:new", mode: MusicMode.RepeatSame, own: ["own:old"]);

		Assert.Equal("a", list.First());
		Assert.Equal("a", list.SavedRepeatTrack);
	}

	[Fact]
	public void Removing_the_last_own_track_goes_back_to_dinos_and_mine()
	{
		Assert.Equal(MusicChoice.DinoAndMine, OwnMusic.Effective(MusicChoice.OnlyMine, 0));
		Assert.Equal(MusicChoice.OnlyMine, OwnMusic.Effective(MusicChoice.OnlyMine, 1));
		Assert.Equal(MusicChoice.DinoAndMine, OwnMusic.Effective(MusicChoice.DinoAndMine, 3));
	}

	[Fact]
	public void Reset_leaves_own_tracks_at_the_top_in_their_order_and_puts_dinos_back_in_dinos_order()
	{
		MusicPlaylist list = New(order: ["c", "own:old", "a", "own:new", "b"], off: ["a", "own:old"]);

		list.Reset();

		Assert.Equal(["own:old", "own:new", "a", "b", "c"], list.Order);
		Assert.Empty(list.OffTracks);
	}

	[Fact]
	public void Without_the_music_pack_own_tracks_play_and_dinos_saved_order_survives()
	{
		MusicPlaylist list = New(order: ["c", "own:old", "a", "own:gone"], off: ["a"], dino: []);

		Assert.Equal(["own:new", "own:old"], list.Order);
		Assert.Equal("own:new", list.First());
		Assert.Equal(["own:new", "c", "own:old", "a"], list.SavedOrder);
		Assert.Equal(["a"], list.OffTracks);
	}

	[Fact]
	public void The_preview_bar_names_the_previewed_track_only_while_the_list_shows_it()
	{
		MusicPlaylist mine = New(order: ["a", "own:old", "b", "own:new", "c"], choice: MusicChoice.OnlyMine);

		Assert.Equal("own:new", mine.PreviewTrack("own:new"));
		Assert.Equal("own:old", mine.PreviewTrack("a")); // Dino's track is hidden: the first ticked own one
		Assert.Equal("own:old", mine.PreviewTrack(null));
		Assert.Equal("own:old", mine.PreviewTrack("own:removed"));
		Assert.Null(New(own: [], dino: []).PreviewTrack("a"));
	}

	[Fact]
	public void No_tracks_at_all_plays_nothing()
	{
		MusicPlaylist list = New(own: [], dino: []);

		Assert.Null(list.First());
		Assert.Null(list.NextAfter(null));
	}

	[Theory]
	[InlineData(0, "song.mp3", null)]
	[InlineData(4, "Song.M4A", null)]
	[InlineData(0, "voice memo.WAV", null)]
	[InlineData(5, "song.mp3", OwnMusicRefusal.Full)]
	[InlineData(0, "song.ogg", OwnMusicRefusal.WrongKind)]
	[InlineData(0, "song", OwnMusicRefusal.WrongKind)]
	public void A_new_file_is_refused_for_a_full_list_or_a_wrong_ending(int count, string fileName, OwnMusicRefusal? refusal) =>
		Assert.Equal(refusal, OwnMusic.CheckNew(count, fileName));

	[Fact]
	public void The_cap_is_20_megabytes()
	{
		Assert.Equal(20 * 1024 * 1024, OwnMusic.MaxBytes);
		Assert.Equal(5, OwnMusic.MaxTracks);
	}

	[Theory]
	[InlineData("Our bedtime song.mp3", "Our bedtime song")]
	[InlineData("a.b.m4a", "a.b")]
	[InlineData(".mp3", ".mp3")]
	public void The_row_name_is_the_file_name_without_its_ending(string fileName, string name) => Assert.Equal(name, OwnMusic.NameFrom(fileName));

	[Fact]
	public void A_new_id_is_an_own_id_without_a_comma()
	{
		string id = OwnMusic.NewId();

		Assert.True(OwnMusic.IsOwn(id));
		Assert.DoesNotContain(",", id);
		Assert.NotEqual(id, OwnMusic.NewId());
	}

	[Fact]
	public void The_saved_list_round_trips_names_with_commas()
	{
		OwnTrack track = new("own:1", "Rain, on the window", "1.wav", 400);

		Assert.Equal([track], OwnMusic.Decode(OwnMusic.Encode([track])));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("garbage")]
	[InlineData("[null]")]
	[InlineData("[{\"Id\":\"a\",\"Name\":\"x\",\"File\":\"x.mp3\",\"Seconds\":1}]")]
	[InlineData("[{\"Id\":\"own:1\",\"Name\":\"x\",\"File\":\"../x.mp3\",\"Seconds\":1}]")]
	[InlineData("[{\"Id\":\"own:1\",\"Name\":\"x\"}]")]
	public void A_damaged_or_unsafe_saved_list_reads_as_nothing(string? saved) => Assert.Empty(OwnMusic.Decode(saved));
}
