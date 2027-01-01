using DinoReader.BookBuilder;

namespace DinoReader.Tests;

// Slice 801: every way into a read asks the one door. The app heads are not built in the unit tests, so the wiring is pinned by the source (as the other wiring tests do).
public sealed class BookDoorWiringTests
{
    private static string App(params string[] path) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path]));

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
    public void A_playlist_start_passes_over_the_closed_books_like_the_locked_ones() =>
        Assert.Contains("sales.IsLocked(story) || _actions.ClosedDoorOf(story) is not null", App("GalleryPage.xaml.cs"));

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
    public void The_shelf_never_waits_for_the_saved_list_and_a_tap_lifts_a_remembered_cancel()
    {
        string packs = App("ShelfAudioPacks.cs");
        int cover = packs.IndexOf("public (BookDoorReason Reason, ArrivingBook Cover)? ClosedCoverOf", StringComparison.Ordinal);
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
