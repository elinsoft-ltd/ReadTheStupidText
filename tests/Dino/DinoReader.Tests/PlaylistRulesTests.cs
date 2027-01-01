using DinoReader.Core.Playlists;

namespace DinoReader.Tests;

// Slice 598 item 1 (and the pure parts of 5 and 9): playlist rules, the saved file, the play queue, the spoken order and the fade.
public class PlaylistRulesTests
{
    private static readonly IReadOnlyList<ShelfEntry> Shelf = [new("a", false), new("b", false), new("c", true), new("d", false)];

    private static Playlist Mine(params string[] books) => new("p1", "Bedtime", true, books, 1);

    [Fact]
    public void Counts_skip_books_off_the_shelf_and_lapsed_books()
    {
        PlaylistCounts counts = PlaylistRules.Counts(Mine("a", "b", "c", "gone", "d"), Shelf);

        Assert.Equal(5, counts.Total);
        Assert.Equal(3, counts.Playable);
        Assert.Equal(2, counts.Skipped);
        Assert.Equal(["a", "b", "d"], PlaylistRules.PlayableIds(Mine("a", "b", "c", "gone", "d"), Shelf));
    }

    [Fact]
    public void A_books_new_copy_takes_its_old_ones_place_in_every_playlist()
    {
        var state = new PlaylistState([Mine("a", "old", "b"), Mine("b") with { Id = "p2" }], AllBooksMusicOn: false);

        PlaylistState moved = PlaylistRules.ReplaceBook(state, "old", "new");

        Assert.Equal(["a", "new", "b"], moved.Playlists[0].BookIds);
        Assert.Equal(["b"], moved.Playlists[1].BookIds);
        Assert.False(moved.AllBooksMusicOn);
        Assert.Equal(["a", "new"], PlaylistRules.ReplaceBook(new PlaylistState([Mine("a", "old", "new")], true), "old", "new").Playlists[0].BookIds.Order());
        Assert.Same(state, PlaylistRules.ReplaceBook(state, "gone", "new")); // no playlist holds it: nothing to save
    }

    [Fact]
    public void A_playlist_with_only_skipped_books_has_nothing_to_play()
    {
        Assert.True(PlaylistRules.Counts(Mine("c", "gone"), Shelf).NothingToPlay);
        Assert.True(PlaylistRules.Counts(Mine(), Shelf).NothingToPlay);
    }

    [Fact]
    public void A_closed_book_is_not_counted_as_playable_but_can_still_be_added_Slice801()
    {
        IReadOnlyList<ShelfEntry> shelf = [new("a", false), new("b", false, Closed: true)];

        Assert.Equal(new PlaylistCounts(2, 1), PlaylistRules.Counts(Mine("a", "b"), shelf));
        Assert.Equal(["a"], PlaylistRules.PlayableIds(Mine("a", "b"), shelf));
        Assert.True(PlaylistRules.Counts(Mine("b"), shelf).NothingToPlay);
        Assert.Equal(BookPlayState.Closed, PlaylistRules.Rows(Mine("b"), shelf)[0].State);
        Assert.Equal(["b"], PlaylistRules.Addable(Mine("a"), shelf));
    }

    [Fact]
    public void Built_in_follows_the_shelf_and_cannot_be_changed_except_its_music()
    {
        Playlist all = PlaylistRules.BuiltIn("All books on the shelf", Shelf, musicOn: true);

        Assert.Equal(["a", "b", "c", "d"], all.BookIds);
        Assert.Same(all, PlaylistRules.AddBooks(all, ["x"]));
        Assert.Same(all, PlaylistRules.RemoveBook(all, "a"));
        Assert.Same(all, PlaylistRules.MoveBook(all, "a", 3));
        Assert.Same(all, PlaylistRules.Rename(all, "Other"));
        Assert.False(PlaylistRules.SetMusic(all, false).MusicOn);
        Assert.Single(PlaylistRules.Delete([all], Playlist.AllBooksId));
    }

    [Fact]
    public void Add_remove_and_move_books_keep_order_and_never_double_a_book()
    {
        Playlist list = PlaylistRules.AddBooks(Mine("a"), ["b", "a", "d", ""]);
        Assert.Equal(["a", "b", "d"], list.BookIds);

        list = PlaylistRules.MoveBook(list, "d", 0);
        Assert.Equal(["d", "a", "b"], list.BookIds);

        list = PlaylistRules.RemoveBook(list, "a");
        Assert.Equal(["d", "b"], list.BookIds);

        Assert.Equal(["d", "b"], PlaylistRules.MoveBook(list, "zzz", 1).BookIds);
    }

    [Fact]
    public void A_skipped_book_can_still_be_moved_and_removed()
    {
        Playlist list = Mine("a", "gone", "b");

        Assert.Equal(["gone", "a", "b"], PlaylistRules.MoveBook(list, "gone", 0).BookIds);
        Assert.Equal(["a", "b"], PlaylistRules.RemoveBook(list, "gone").BookIds);
    }

    [Fact]
    public void Addable_lists_readable_shelf_books_not_in_the_playlist_in_shelf_order()
    {
        Assert.Equal(["b", "d"], PlaylistRules.Addable(Mine("a", "c"), Shelf));
    }

    [Fact]
    public void Create_gives_the_next_icon_in_turn_and_a_clean_name()
    {
        Playlist first = PlaylistRules.Create("  Car ride  ", [], () => "n1");
        Playlist seventh = PlaylistRules.Create("x", [.. Enumerable.Repeat(Mine(), Playlist.IconCount + 1)], () => "n2");

        Assert.Equal("Car ride", first.Name);
        Assert.Equal(0, first.IconIndex);
        Assert.Equal(1, seventh.IconIndex);
        Assert.True(first.MusicOn);
        Assert.False(PlaylistRules.IsNameValid("   "));
        Assert.Equal(PlaylistRules.MaxNameLength, PlaylistRules.CleanName(new string('x', 90)).Length);
    }

    [Fact]
    public void Delete_and_reorder_playlists()
    {
        Playlist p1 = Mine("a") with { Id = "1" };
        Playlist p2 = Mine("b") with { Id = "2" };
        Playlist p3 = Mine("d") with { Id = "3" };

        Assert.Equal(["1", "3"], PlaylistRules.Delete([p1, p2, p3], "2").Select(p => p.Id));
        Assert.Equal(["3", "1", "2"], PlaylistRules.MovePlaylist([p1, p2, p3], "3", 0).Select(p => p.Id));
        Assert.Equal(["1", "2", "3"], PlaylistRules.MovePlaylist([p1, p2, p3], "nope", 0).Select(p => p.Id));
    }

    [Fact]
    public void Length_sums_known_lengths_of_playable_books_only()
    {
        Func<string, double?> lengthOf = id => id switch { "a" => 600, "b" => null, "c" => 1000, "d" => 300, _ => null };

        Assert.Equal(900, PlaylistRules.LengthSeconds(Mine("a", "b", "c", "d"), Shelf, lengthOf));
        Assert.Null(PlaylistRules.LengthSeconds(Mine("b", "c"), Shelf, lengthOf));
    }

    [Fact]
    public void Minutes_round_and_split_into_hours()
    {
        Assert.Equal(30, PlaylistMusicFade.Minutes(1790));
        Assert.Equal(1, PlaylistMusicFade.Minutes(10));
        Assert.Equal(0, PlaylistMusicFade.Minutes(0));
        Assert.Equal((1, 5), PlaylistMusicFade.HoursAndMinutes(65 * 60));
    }

    [Fact]
    public void File_round_trips_and_drops_damaged_entries()
    {
        var state = new PlaylistState([Mine("a", "b"), Mine("d") with { Id = "p2", Name = "Road", MusicOn = false, IconIndex = 3 }], AllBooksMusicOn: false);

        PlaylistState back = PlaylistFile.Parse(PlaylistFile.Serialize(state));

        Assert.False(back.AllBooksMusicOn);
        Assert.Equal(["p1", "p2"], back.Playlists.Select(p => p.Id));
        Assert.Equal(["a", "b"], back.Playlists[0].BookIds);
        Assert.False(back.Playlists[1].MusicOn);
        Assert.Equal(3, back.Playlists[1].IconIndex);

        const string Damaged = """{"playlists":[{"id":"x","name":"  "},{"id":"all-books","name":"Hijack"},{"id":"ok","name":"Fine","books":["a",null,"a"],"icon":-1}]}""";
        PlaylistState partial = PlaylistFile.Parse(Damaged);
        Playlist only = Assert.Single(partial.Playlists);
        Assert.Equal("ok", only.Id);
        Assert.Equal(["a"], only.BookIds);
        Assert.InRange(only.IconIndex, 0, Playlist.IconCount - 1);
        Assert.True(partial.AllBooksMusicOn);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    public void Unreadable_file_reads_as_no_playlists(string? text)
    {
        Assert.Empty(PlaylistFile.Parse(text).Playlists);
    }

    [Fact]
    public void A_null_entry_in_the_file_is_dropped_and_the_rest_is_kept()
    {
        PlaylistState state = PlaylistFile.Parse("{\"Playlists\":[null,{\"Id\":\"p9\",\"Name\":\"Night\",\"Books\":[\"a\"]}]}");

        Assert.Equal(["p9"], state.Playlists.Select(p => p.Id));
    }

    [Fact]
    public void One_wrong_typed_entry_drops_only_itself_and_marks_the_file_damaged()
    {
        const string Json = """{"AllBooksMusicOn":false,"Playlists":[{"Id":"p1","Name":"Bad","Books":[1]},{"Id":"p2","Name":"Good","Books":["a"]},{"Id":"p3","Name":"Icon","Icon":"x"},{"Id":"p4","Name":"Also good"},7]}""";

        PlaylistRead read = PlaylistFile.Read(Json);

        Assert.Equal(["p2", "p4"], read.State.Playlists.Select(p => p.Id));
        Assert.False(read.State.AllBooksMusicOn);
        Assert.True(read.Damaged);
    }

    [Theory]
    [InlineData("not json", true)]
    [InlineData("[1,2]", true)]
    [InlineData("{\"Playlists\":5}", true)]
    [InlineData("{\"AllBooksMusicOn\":\"yes\"}", true)]
    [InlineData("", false)]
    [InlineData("{\"Playlists\":[{\"Id\":\"p1\",\"Name\":\"Fine\"}]}", false)]
    public void Damaged_is_set_only_when_something_could_not_be_read(string text, bool damaged)
    {
        Assert.Equal(damaged, PlaylistFile.Read(text).Damaged);
    }

    [Fact]
    public void Built_in_playlist_is_first_in_the_state()
    {
        var state = new PlaylistState([Mine("a")], true);

        Assert.Equal([Playlist.AllBooksId, "p1"], state.WithBuiltIn("All", Shelf).Select(p => p.Id));
    }

    [Fact]
    public void Queue_walks_playable_books_and_ends_without_wrapping()
    {
        var queue = new PlayQueue(["a", "b", "d"]);

        Assert.Equal("a", queue.Start());
        Assert.Equal(1, queue.Position);
        Assert.Null(queue.Previous());
        Assert.Equal("b", queue.Next());
        Assert.Equal("d", queue.Next());
        Assert.Equal(3, queue.Position);
        Assert.Null(queue.Next());
        Assert.True(queue.IsOver);
        Assert.Equal("d", queue.Current);
        Assert.Equal("b", queue.Previous());
    }

    [Fact]
    public void Queue_skips_a_book_that_failed_and_stops_after_a_round_with_nothing_playable()
    {
        var queue = new PlayQueue(["a", "b", "d"]);
        queue.Start();
        queue.Skip("b");

        Assert.True(queue.HasNext);
        Assert.Equal("d", queue.Next());
        Assert.Equal("a", queue.Previous());
        Assert.False(queue.AllFailed);

        queue.Skip("a");
        queue.Skip("d");
        Assert.True(queue.AllFailed);
        Assert.Null(new PlayQueue([]).Start());
        Assert.True(new PlayQueue([]).NothingToPlay);
    }

    [Fact]
    public void A_failed_previous_keeps_going_back_and_a_dead_end_goes_back_to_the_book_on_screen()
    {
        var queue = new PlayQueue(["a", "b", "d"]);
        queue.Start();
        queue.Next();
        queue.Next();
        string? stay = queue.Current;

        Assert.Equal("b", queue.Previous());
        queue.Skip("b");
        Assert.Equal("a", queue.Previous());
        queue.Skip("a");
        Assert.Null(queue.Previous());
        queue.GoTo(stay!);

        Assert.Equal("d", queue.Current);
        Assert.Equal(3, queue.Position);
        Assert.False(queue.HasPrevious);
    }

    [Fact]
    public void Spoken_lines_come_in_the_decided_order_and_missing_clips_are_left_out()
    {
        Assert.Equal([SpokenStep.Name], PlaylistSpeech.Before(PlaylistSpeech.KindOf(inPlaylist: false, position: 0)));
        Assert.Equal([SpokenStep.Name], PlaylistSpeech.Before(PlaylistSpeech.KindOf(inPlaylist: true, position: 1)));
        IReadOnlyList<SpokenStep> later = PlaylistSpeech.Before(PlaylistSpeech.KindOf(inPlaylist: true, position: 2));
        Assert.Equal([SpokenStep.Ending, SpokenStep.NowStory], later);
        Assert.Equal([SpokenStep.NowStory], PlaylistSpeech.WithClips(later, step => step == SpokenStep.NowStory));
        Assert.Empty(PlaylistSpeech.WithClips(later, _ => false));
    }

    [Fact]
    public void Fade_goes_straight_down_over_sixty_seconds()
    {
        Assert.Equal(1, PlaylistMusicFade.Gain(-5));
        Assert.Equal(1, PlaylistMusicFade.Gain(0));
        Assert.Equal(0.5, PlaylistMusicFade.Gain(30), 6);
        Assert.Equal(0, PlaylistMusicFade.Gain(60));
        Assert.Equal(0, PlaylistMusicFade.Gain(500));
        Assert.False(PlaylistMusicFade.IsDone(59.9));
        Assert.True(PlaylistMusicFade.IsDone(60));
    }
}
