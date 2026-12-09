using System.Text.Json;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 546 item 1: every clip file under <c>content/dino/&lt;book&gt;/audio/&lt;lang&gt;/</c> is named by an entry of that folder's manifest. The premade-audio tool drops a manifest entry when a line is
/// re-worded (<c>drop_stale</c>) but never deletes the old clip file, so orphans pile up. A manifest that is still a Git LFS pointer (a checkout without the audio) cannot be read: that folder is skipped.
/// </summary>
public sealed class AudioClipManifestTests
{
    private const string ManifestFile = "manifest.json";
    private const string ListenPrefix = "listen-";
    private const string LfsPointerStart = "version https://git-lfs";
    private const string LfsHint = "git lfs pull --include \"content/dino/*/audio/*/manifest.json\" --exclude \"\"";

    /// <summary>Books that still hold orphan clips (found by Slice 546; goldilocks and tortoise-and-hare are clean). Clean a book, then remove it here: the list may only shrink.</summary>
    private static readonly string[] BooksStillWithOrphans =
    [
        "billy-goats-gruff", "freddy-and-the-slipper", "gingerbread-man", "gol-baghali-cat", "good-enough", "happy-birthday-seagull", "jack-and-the-beanstalk",
        "lion-and-mouse", "little-red-hen", "love-from-seagull-island", "red-riding-hood", "town-mouse-country-mouse", "ugly-duckling", "x-marks-the-treasure",
    ];

    private static string ContentFolder => Path.Combine(StarterBuilder.RepoRoot(), "content", "dino");

    private static IEnumerable<string> ClipFolders(string book) =>
        Directory.Exists(Path.Combine(ContentFolder, book, "audio")) ? Directory.GetDirectories(Path.Combine(ContentFolder, book, "audio")) : [];

    private static string[]? ManifestClips(string folder)
    {
        string path = Path.Combine(folder, ManifestFile);
        if (!File.Exists(path) || File.ReadAllText(path).StartsWith(LfsPointerStart, StringComparison.Ordinal))
        {
            return null;
        }

        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(path));
        return manifest.RootElement.GetProperty("entries").EnumerateArray().Select(e => e.GetProperty("clip").GetString()!).Distinct(StringComparer.Ordinal).ToArray();
    }

    private static IEnumerable<string> Orphans(string folder, string[] named) =>
        Directory.GetFiles(folder).Select(Path.GetFileName).Cast<string>()
            .Where(n => n != ManifestFile && !n.StartsWith(ListenPrefix, StringComparison.Ordinal) && !named.Contains(n, StringComparer.Ordinal))
            .Order(StringComparer.Ordinal);

    private static IEnumerable<string> BooksIn() =>
        Directory.GetDirectories(ContentFolder).Select(Path.GetFileName).Cast<string>().Order(StringComparer.Ordinal);

    private static List<string> OrphanReport(IEnumerable<string> books)
    {
        var report = new List<string>();
        foreach (string book in books)
        {
            foreach (string folder in ClipFolders(book))
            {
                string[]? named = ManifestClips(folder);
                string[] orphans = named is null ? [] : Orphans(folder, named).ToArray();
                if (orphans.Length > 0)
                {
                    report.Add($"{book}/audio/{Path.GetFileName(folder)}: {orphans.Length} clip file(s) no manifest entry names, e.g. {orphans[0]}");
                }
            }
        }

        return report;
    }

    [Fact]
    public void EveryClipFile_HasAManifestEntry_ExceptInTheBooksStillToClean()
    {
        List<string> report = OrphanReport(BooksIn().Where(b => !BooksStillWithOrphans.Contains(b)));

        Assert.True(report.Count == 0, "Orphan clips (delete them; the manifest names every clip a pack holds):\n" + string.Join('\n', report));
    }

    [Fact]
    public void ABookInTheStillToCleanList_StillHasAnOrphan_SoTheListOnlyShrinks()
    {
        var unverifiable = new List<string>();
        foreach (string book in BooksStillWithOrphans)
        {
            if (ClipFolders(book).Any(f => ManifestClips(f) is null))
            {
                unverifiable.Add(book);
                continue;
            }

            Assert.True(OrphanReport([book]).Count > 0, $"{book} has no orphan clip any more: remove it from BooksStillWithOrphans.");
        }

        Assert.SkipWhen(unverifiable.Count > 0, $"Not verified (a manifest is a Git LFS pointer here: {LfsHint}): {string.Join(", ", unverifiable)}");
    }

    [Fact]
    public void AtLeastOneManifestIsReadable_OrTheOrphanChecksDidNotRun()
    {
        bool anyReadable = BooksIn().SelectMany(ClipFolders).Any(f => ManifestClips(f) is not null);

        Assert.SkipUnless(anyReadable, $"No audio manifest is readable, so the orphan checks above verified nothing ({LfsHint})");
    }

    [Theory]
    [InlineData("goldilocks")]
    [InlineData("tortoise-and-hare")]
    public void TheCleanedFarsiBooks_HoldExactlyTheClipsTheirManifestNames(string book)
    {
        string folder = Path.Combine(ContentFolder, book, "audio", "fa");
        string[]? named = ManifestClips(folder);
        Assert.SkipWhen(named is null, $"{book}/audio/fa manifest is a Git LFS pointer here ({LfsHint})");

        string[] files = Directory.GetFiles(folder, "*.m4a").Select(Path.GetFileName).Cast<string>()
            .Where(n => !n.StartsWith(ListenPrefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(named!.Order(StringComparer.Ordinal), files);
    }
}
