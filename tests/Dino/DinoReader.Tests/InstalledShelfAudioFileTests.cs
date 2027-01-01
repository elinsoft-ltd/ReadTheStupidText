using System.Text;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 797: the Windows file that keeps the shelf's list of installed audio, on real files in a temporary folder, and the keeper's order of steps.</summary>
public sealed class InstalledShelfAudioFileTests : IDisposable
{
    private const int WindowsPreferenceLimitBytes = 8 * 1024; // ApplicationData.LocalSettings: "Each setting can be up to 8K bytes in size"

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "installed-audio-" + Guid.NewGuid().ToString("N"));
    private string? _old;

    private string FilePath => Path.Combine(_folder, "dino.shelfaudio.installed.txt");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private InstalledShelfAudioFile Launch() => new(FilePath, () => _old, () => _old = null);

    private static InstalledShelfAudio Pairs(int count) =>
        new(Enumerable.Range(0, count).Select(i => (i % 4 == 0 ? "en" : i % 4 == 1 ? "nb" : i % 4 == 2 ? "fa" : "de", "captain-kathryn-and-the-seagull-" + (i / 4).ToString("D3"))));

    [Fact]
    public void A_list_of_200_pairs_over_8_KB_comes_back_the_same()
    {
        InstalledShelfAudio list = Pairs(200);
        Assert.True(Encoding.Unicode.GetByteCount(list.Serialize()) > WindowsPreferenceLimitBytes);

        Launch().Write(list);

        Assert.True(Launch().Read().SameAs(list));
        Assert.Equal(list.Serialize().Length, Launch().Read().Serialize().Length);
    }

    [Fact]
    public void The_old_preference_value_is_taken_over_once_and_deleted_after_the_first_save()
    {
        InstalledShelfAudio old = Pairs(8);
        _old = old.Serialize();
        InstalledShelfAudioFile file = Launch();

        Assert.True(file.Read().SameAs(old));

        InstalledShelfAudio saved = Pairs(5);
        file.Write(saved);

        Assert.Null(_old);
        Assert.True(Launch().Read().SameAs(saved));
    }

    [Fact]
    public void An_empty_saved_list_beats_the_old_value()
    {
        _old = Pairs(8).Serialize();

        Launch().Write(InstalledShelfAudio.Empty);
        _old = Pairs(8).Serialize(); // a value that came back in spite of the delete

        Assert.True(Launch().Read().SameAs(InstalledShelfAudio.Empty));
    }

    [Fact]
    public void An_unreadable_file_does_not_become_an_empty_list()
    {
        InstalledShelfAudio list = Pairs(6);
        Launch().Write(list);

        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.ThrowsAny<IOException>(() => Launch().Read());
        }

        Assert.True(Launch().Read().SameAs(list));
    }

    [Fact]
    public void A_list_that_cannot_be_read_at_start_is_unknown_and_the_first_scan_saves_it_and_tells_the_pages()
    {
        var saved = new List<InstalledShelfAudio>();
        int raised = 0;
        Exception? reported = null;
        InstalledShelfAudio? loaded = InstalledShelfAudioKeeper.TryRead(() => throw new IOException("held"), ex => reported = ex);
        var keeper = new InstalledShelfAudioKeeper(loaded, saved.Add, () => raised++, new object());

        Assert.Null(loaded);
        Assert.NotNull(reported);
        Assert.Empty(saved); // nothing written at start

        keeper.Apply(InstalledShelfAudio.Empty); // the scan finds the same as what is in memory

        Assert.Single(saved);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void A_save_that_throws_still_raises_the_change_and_throws_once_and_the_next_scan_saves_again()
    {
        int saves = 0;
        int raised = 0;
        bool failing = true;
        var keeper = new InstalledShelfAudioKeeper(InstalledShelfAudio.Empty, _ =>
        {
            saves++;
            if (failing)
            {
                throw new IOException("disk full");
            }
        }, () => raised++, new object());
        InstalledShelfAudio found = Pairs(3);

        Assert.Throws<IOException>(() => keeper.Apply(found));

        Assert.Equal(1, raised);
        Assert.True(keeper.Current.SameAs(found));

        failing = false;
        keeper.Apply(Pairs(3)); // the same packs again: saved again, and the pages told

        Assert.Equal(2, saves);
        Assert.Equal(2, raised);

        keeper.Apply(Pairs(3));

        Assert.Equal(3, saves);
        Assert.Equal(2, raised); // nothing changed and the list is saved: quiet
    }
}
