using DinoReader.BookBuilder;

namespace DinoReader.Tests;

// Slice 801: every way into a read asks the one door. The app heads are not built in the unit tests, so the wiring is pinned by the source (as the other wiring tests do).
public sealed class BookDoorWiringTests
{
    private static string App(params string[] path) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path])).ReplaceLineEndings("\n");

    [Fact]
    public void The_common_funnel_asks_the_door_before_it_locks_the_shelf_or_pushes_the_page()
    {
        string source = App("StoryActions.cs");
        int read = source.IndexOf("public async Task<bool> ReadAsync", StringComparison.Ordinal);

        int door = source.IndexOf("ClosedDoorOf(story) is not null", read, StringComparison.Ordinal);
        Assert.True(door > read, "ReadAsync asks the door");
        Assert.True(door < source.IndexOf("mode.Lock(LockCloseDetail.Story)", read, StringComparison.Ordinal));
        Assert.True(door < source.IndexOf("PushAsync(reading)", read, StringComparison.Ordinal));
    }

    [Fact]
    public void A_playlist_start_passes_over_the_closed_books_without_asking_for_their_sound()
    {
        const string closed = "new ShelfEntry(story.Id, sales.IsLocked(story), packs.IsClosed(story))";

        Assert.Contains(closed, App("GalleryPage.xaml.cs"));
        string ask = App("ShelfAudioPacks.cs");
        Assert.Contains("public bool IsClosed(Story book) => DoorOf(book, OpeningLanguage(book)).Reason is not null;", ask);
    }

    [Fact]
    public void The_playlists_tab_counts_closed_books_out_and_counts_again_when_a_door_moves()
    {
        string tab = App("Playlists", "PlaylistsTab.cs");

        Assert.Contains("_packs.IsClosed(story)", tab);
        Assert.Contains("_packs.Changed += OnDoorsChanged", tab);
        Assert.Contains("_packs.Changed -= OnDoorsChanged", tab);
    }

    [Fact]
    public void A_closed_shelf_book_opens_and_is_read_only_through_its_door()
    {
        string page = App("GalleryPage.xaml.cs");

        Assert.Contains("if (!tile.IsReady || tile.IsClosed)", page);
        int sheet = page.IndexOf("private Task ReadSheetBookAsync()", StringComparison.Ordinal);
        int door = page.IndexOf(".IsClosed(story)", sheet, StringComparison.Ordinal);
        Assert.True(door > sheet && door < page.IndexOf("LeaveAndReadAsync(story)", sheet, StringComparison.Ordinal), "Read now asks the door before it leaves grown-up mode");
        Assert.Contains("books.Select(MarkClosed)", page);
        Assert.Contains("MarkClosed(tile)", App("GalleryPage.ShelfPreview.cs"));
        Assert.Contains("IsVisible=\"{Binding IsDarkCover}\"", App("GalleryPage.xaml"));
        Assert.Contains("StoryTile { IsDarkCover: true", App("ArrivingCover.cs"));
    }

    [Fact]
    public void A_saved_list_that_failed_to_load_still_draws_the_closed_covers_and_is_read_again_in_the_background()
    {
        Assert.Contains("public bool ListReadyNow => _liveListingRead || _savedList.IsSettled;", App("StoreClient.cs"));
        Assert.Contains("GetRequiredService<ShelfAudioPacks>().ListStillToRead", App("GalleryPage.Arrivals.cs"));
    }

    [Fact]
    public void A_persons_ask_for_a_books_sound_is_never_held_back() =>
        Assert.Contains("Repair.OnBookOpened(id, [language], byPerson: true)", App("ShelfAudioPacks.cs"));

    [Fact]
    public void A_wait_that_ends_closed_starts_no_read_and_a_free_preview_keeps_skipping_the_wait()
    {
        string source = App("Reading", "ReadWaitOverlay.cs");

        Assert.Contains("if (result.Closed is not null)", source);
        Assert.Contains("_preview is not null || _story?.SourceId is null", source);
    }

    [Fact]
    public void A_language_change_inside_a_book_asks_the_door_before_it_changes_the_reading_language()
    {
        string source = App("Reading", "StoryLanguageChoice.cs");
        int switchLanguage = source.IndexOf("private async Task SwitchLanguageAsync", StringComparison.Ordinal);

        Assert.True(source.IndexOf("ClosedInLanguage(story, language)", switchLanguage, StringComparison.Ordinal) is > 0 and var ask
            && ask < source.IndexOf("_session.SetReadingLanguage(language)", switchLanguage, StringComparison.Ordinal));
    }

    [Fact]
    public void The_update_tap_of_a_closed_cover_goes_through_the_grown_up_gate_first()
    {
        string cover = App("GalleryPage.Arrivals.cs");
        Assert.Contains("UpdatePage.GatedUpdateAsync(_gate, Navigation)", cover);
        Assert.DoesNotContain("StoreUpdater.StartUpdateAsync", cover); // the cover never reaches the updater by itself

        string page = App("UpdatePage.cs");
        int helper = page.IndexOf("public static async Task GatedUpdateAsync", StringComparison.Ordinal);
        int gate = page.IndexOf("gate.RequestAsync(navigation, GateOrigin.Other)", helper, StringComparison.Ordinal);
        Assert.True(gate > helper);
        Assert.True(gate < page.IndexOf("StoreUpdater.StartUpdateAsync()", helper, StringComparison.Ordinal));
    }

    [Fact]
    public void The_shelf_looks_at_the_closed_books_when_a_sound_lands_or_fails() =>
        Assert.Contains("RefreshClosedCovers();", App("GalleryPage.xaml.cs"));

    [Fact]
    public void A_sounds_progress_reaches_the_shelf_and_only_redraws_the_dark_covers()
    {
        string page = App("GalleryPage.xaml.cs");
        Assert.Contains("shelfAudio.Repair.Changed += OnShelfSoundProgress;", page);
        int gone = page.IndexOf("protected override void OnDisappearing()", StringComparison.Ordinal);
        Assert.Contains("Repair.Changed -= OnShelfSoundProgress;", page[gone..page.IndexOf("\n\t}\n", gone, StringComparison.Ordinal)]);

        string shelf = App("GalleryPage.Arrivals.cs");
        int handler = shelf.IndexOf("private void OnShelfSoundProgress()", StringComparison.Ordinal);
        Assert.True(handler >= 0, "the gallery handles the sound's progress");
        string body = shelf[handler..shelf.IndexOf("\n\t}\n", handler, StringComparison.Ordinal)];
        Assert.Contains("Interlocked.Exchange(ref _soundRedrawPosted, 1)", body); // a burst posts one redraw
        Assert.Contains("RedrawDarkCovers();", body);
        Assert.DoesNotContain("RefreshClosedCovers", body); // it counts the whole shelf and may build it again: not up to 100 times a pack
        Assert.DoesNotContain("RequestShelf", body);
    }

    [Fact]
    public void A_retry_of_a_closed_cover_shows_at_once_and_a_landed_sound_never_goes_dark_again()
    {
        string cover = App("ArrivingCover.cs");
        int hidden = cover.IndexOf("ShowOnly(_badge!, false);", StringComparison.Ordinal);
        Assert.True(hidden >= 0 && hidden < cover.IndexOf("packs.AskForSound(", StringComparison.Ordinal), "the tap hides the badge before it asks");
        Assert.Contains("ShowOnly(_badge!, failed);", cover); // on iOS a hidden badge stays in the accessibility tree, so a cover that did not fail must not hold one
        Assert.DoesNotContain("_badge!.IsVisible", cover);
        Assert.DoesNotContain("Children.Add(_badge", cover);

        string packs = App("ShelfAudioPacks.cs");
        Assert.Contains("BookDoor.Drawn(reason, Repair.PercentOf(id, language) is not null, RunBrings(language, id, ExpectationFor(id, language) == PackExpectationKind.Expected), HasNetwork(id, language))", packs);
        Assert.Contains("PercentOnItsWay(id, BundledTranslations.Key(language)) ?? Repair.PercentOf(id, language) ?? 0;", packs); // no 0% flash between the install and the rescan
        int retire = packs.IndexOf("run.Cts.Cancel(); // outside the lock; safe on a finished run", StringComparison.Ordinal);
        Assert.Matches(@"^[^\n]*\n\s*RaiseChanged\(\);", packs[retire..]); // every run's end redraws, so a cover asked for and never tried gets its badge back
        int conclude = packs.IndexOf("private async Task<ShelfAudioInstall> ConcludeAsync", StringComparison.Ordinal);
        int scanned = packs.IndexOf("await RescanAsync();", conclude, StringComparison.Ordinal);
        Assert.True(scanned > conclude && scanned < packs.IndexOf("Repair.End(id, code, PackOutcome.Ok", conclude, StringComparison.Ordinal), "the snapshot holds the pack before the cover redraws");
    }

    [Fact]
    public void The_shelf_never_waits_for_the_saved_list_and_a_tap_lifts_a_remembered_cancel()
    {
        string packs = App("ShelfAudioPacks.cs");
        int cover = packs.IndexOf("public (BookDoorReason Reason, ArrivingBook Cover)? ClosedCoverOf(string id)", StringComparison.Ordinal);
        Assert.True(packs.IndexOf("!_store.ListReadyNow", cover, StringComparison.Ordinal) is > 0 and var ready && ready < packs.IndexOf("DoorOfBook(", cover, StringComparison.Ordinal));
        Assert.Contains("!packs.ListReadyNow", App("GalleryPage.Arrivals.cs"));

        // every ask for a closed book's sound goes through AskForSound, which starts the language again when the grown-up had cancelled it
        Assert.Contains("Start(language);", packs[packs.IndexOf("public void AskForSound", StringComparison.Ordinal)..]);
        foreach (string file in new[] { "StoryActions.cs", "GalleryPage.Arrivals.cs", "ArrivingCover.cs", "Reading/StoryLanguageChoice.cs" })
        {
            string source = App(file);
            Assert.Contains("AskForSound(", source);
            Assert.DoesNotContain("Repair.OnBookOpened(", source);
        }
    }

    [Fact]
    public void An_offline_launch_looks_at_the_closed_covers_again_once_the_saved_list_was_read()
    {
        string shelf = App("GalleryPage.Arrivals.cs");
        int again = shelf.IndexOf("private async Task LookAgainWhenListIsReadAsync", StringComparison.Ordinal);

        Assert.True(shelf.IndexOf("LookAgainWhenListIsReadAsync, FallbackReason", StringComparison.Ordinal) > shelf.IndexOf("private void WatchArrivals()", StringComparison.Ordinal));
        Assert.True(shelf.IndexOf("SavedListReadAsync()", again, StringComparison.Ordinal) is > 0 and var read && read < shelf.IndexOf("RefreshClosedCovers();", again, StringComparison.Ordinal));
        Assert.Contains("ShelfArrivals.StandIn(book)", App("ShelfAudioPacks.cs")); // a book no list names still gets its dark cover
    }

    [Fact]
    public void A_read_without_a_pack_asks_the_known_list_why_and_the_door_knows_the_family_recordings()
    {
        string voicing = App("StoryVoicing.cs");
        Assert.Contains("why.Reason = WhyNoPack(bookId, language);", voicing);
        Assert.Contains("AudioPackUsage.WhyNoPack(_store.ListedItem(bookId), _store.HasKnownListing, language)", voicing);

        string packs = App("ShelfAudioPacks.cs");
        Assert.Contains("_recorded.IsWhole(book, language)", packs);
        Assert.DoesNotContain("WhollyFamilyRecorded: false", packs);
    }

    [Fact]
    public void A_cover_of_a_book_whose_sound_needs_a_newer_app_says_so()
    {
        string source = App("ArrivingCover.cs");

        Assert.Contains("closed?.Reason == BookDoorReason.NewerApp", source);
        Assert.Contains("AppResources.Update_Title", source);
    }

    [Fact]
    public void The_door_rule_does_no_file_or_network_work_on_the_shelf_path()
    {
        string source = App("ShelfAudioPacks.cs");
        int door = source.IndexOf("private BookDoorAnswer DoorOfBook", StringComparison.Ordinal);
        string body = source[door..source.IndexOf("\n\t}\n", door, StringComparison.Ordinal)]; // the method's own closing brace

        Assert.DoesNotContain("InstalledVersion(", body);
        Assert.DoesNotContain("File.", body);
        Assert.DoesNotContain("await ", body);
    }
}
