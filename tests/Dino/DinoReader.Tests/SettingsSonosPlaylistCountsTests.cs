using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 724 part D: the Settings, Sonos link, music and playlist presses are counted with closed-list values, and the two voice names no Dino build fires are gone from both lists.</summary>
public sealed class SettingsSonosPlaylistCountsTests
{
    private static string App(params string[] path) => File.ReadAllText(Path.Combine([StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", .. path]));

    [Fact]
    public void The_Sonos_link_is_a_screen_and_its_Connect_press_is_counted()
    {
        Assert.Contains("SonosLinkPage => UiScreens.SonosLink", App("UiUsage.cs"));
        string handler = App("SonosLinkPage.xaml.cs");
        string connect = handler[handler.IndexOf("OnConnectClicked", StringComparison.Ordinal)..];
        Assert.Contains("UiUsage.Tap(UiControls.Connect)", connect);
        Assert.True(connect.IndexOf("_done || _code.Length == 0", StringComparison.Ordinal) < connect.IndexOf("UiUsage.Tap(UiControls.Connect)", StringComparison.Ordinal)); // counted only after the guard: MAUI page, read from the source
        Assert.DoesNotContain("no-tap-count", App("SonosLinkPage.xaml"));
        Assert.Contains(UiScreens.SonosLink, UiScreens.All);
        Assert.Contains(UiControls.Connect, UiControls.All);
    }

    [Fact]
    public void The_new_books_switch_counts_the_choice_on_or_off()
    {
        string card = App("NewBooks", "NewBooksPushCard.cs");

        Assert.Contains("UiUsage.Setting(UiSettings.NewBooksNotification, UiSettings.OnOff(toggle.IsOn))", card);
        Assert.DoesNotContain("no-tap-count: flipping", card);
        Assert.Equal(["on", "off"], UiSettings.Values[UiSettings.NewBooksNotification].Order().Reverse());
    }

    [Fact]
    public void Every_music_setting_counts_a_closed_value_and_never_a_track_or_file_name()
    {
        string page = App("MusicSettingsPage.cs");

        foreach (string setting in new[] { "MusicChoice", "MusicMode", "MusicTrack", "MusicRepeatTrack", "MusicPlaylist", "MusicOwn" })
        {
            Assert.Contains($"UiSettings.{setting}", page);
        }

        Assert.Contains("ToggleTrack(track.Id, !on, out bool changed) && changed", page); // a tick already in the asked state sends nothing; MusicPlaylist.TryChangeOn is run in MusicPlaylistTests

        Assert.Equal(["dino_and_mine", "only_mine"], UiSettings.Values[UiSettings.MusicChoice]);
        Assert.Equal(["play_next", "repeat_same"], UiSettings.Values[UiSettings.MusicMode]);
        Assert.Equal(["added", "removed"], UiSettings.Values[UiSettings.MusicOwn]);
        Assert.Equal(["picked"], UiSettings.Values[UiSettings.MusicRepeatTrack]);
        Assert.Equal("only_mine", UiSettings.MusicChoiceOf(true));
        Assert.Equal("play_next", UiSettings.MusicModeOf(false));
        Assert.DoesNotContain("track.Title)", string.Join('\n', page.Split('\n').Where(line => line.Contains("UiUsage.Setting"))));
    }

    [Fact]
    public void The_playlist_lock_screen_switch_and_a_finished_drag_are_counted()
    {
        string tab = App("Playlists", "PlaylistsTab.cs");

        Assert.Contains("UiUsage.Setting(UiSettings.PlaylistLockScreen, UiSettings.OnOff(e.Value))", tab);
        string drop = tab[tab.IndexOf("private async Task DropOnAsync", StringComparison.Ordinal)..];
        Assert.Contains("UiUsage.Tap(UiControls.Reorder)", drop); // counted in DropOnAsync, after the drop is known to move a card (MAUI page: read from the source)
        Assert.True(drop.IndexOf("moved == targetId", StringComparison.Ordinal) < drop.IndexOf("UiUsage.Tap(UiControls.Reorder)", StringComparison.Ordinal));
        Assert.Contains("DropCompleted", tab); // a drag that ended outside any card forgets its card
        Assert.Contains("token == _dragToken", tab); // a timer of an earlier drag never clears a newer one (reviews/s750j-high.md #1; MAUI page, source check)
        Assert.DoesNotContain("no-tap-count", tab.Split('\n').Where(l => l.Contains("DragStarting") || l.Contains("Toggled")).Aggregate("", (a, b) => a + b));
    }

    [Fact]
    public void The_music_pages_leave_no_uncounted_setting_marker_on_the_Slice_724_presses()
    {
        string[] left = App("MusicSettingsPage.cs").Split('\n').Where(l => l.Contains("no-tap-count")).ToArray();

        Assert.Single(left);
        Assert.Contains("previews a track", left[0]);
    }

    [Fact]
    public void Dino_fires_no_voice_changed_or_voice_pack_download_so_neither_name_is_listed()
    {
        string worker = WorkerEventsSource.Read(StarterBuilder.RepoRoot());

        Assert.DoesNotContain("  voice_changed: { sources", worker); // RTST keeps its own voice_changed rule (rtst.ts)
        Assert.DoesNotContain("voice_pack_download", worker);
        Assert.DoesNotContain("VOICE_CHANGES", worker);
    }
}
