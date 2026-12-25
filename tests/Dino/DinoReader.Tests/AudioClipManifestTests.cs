using System.Text.Json;
using DinoReader.BookBuilder;

namespace DinoReader.Tests;

/// <summary>
/// Slice 546 item 1: every clip file under <c>content/dino/&lt;book&gt;/audio/&lt;lang&gt;/</c> is named by an entry of that folder's manifest. The premade-audio tool drops a manifest entry when a line is
/// re-worded (<c>drop_stale</c>) and deletes the old clip file with it. A manifest that is still a Git LFS pointer (a checkout without the audio) cannot be read: that folder is skipped.
/// </summary>
public sealed class AudioClipManifestTests
{
    private const string ManifestFile = "manifest.json";
    private const string ListenPrefix = "listen-";
    private const string LfsPointerStart = "version https://git-lfs";
    private static string LfsHint => DinoReader.BookBuilder.ContentHints.PullManifests;

    private static string ContentFolder => DinoReader.BookBuilder.Books.RequireContentRoot(); // Slice 675 part D: one line naming the pull command when the folder is missing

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
        IEnumerable<JsonElement> spoken = manifest.RootElement.TryGetProperty("spoken", out JsonElement section) ? section.EnumerateObject().Select(p => p.Value) : []; // Slice 485: the title, ending and now-story clips
        return manifest.RootElement.GetProperty("entries").EnumerateArray().Concat(spoken).Select(e => e.GetProperty("clip").GetString()!).Distinct(StringComparer.Ordinal).ToArray();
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
    public void EveryClipFile_HasAManifestEntry()
    {
        List<string> report = OrphanReport(BooksIn());

        Assert.True(report.Count == 0, "Orphan clips (delete them; the manifest names every clip a pack holds):\n" + string.Join('\n', report));
    }

    [Fact]
    public void AtLeastOneManifestIsReadable_OrTheOrphanChecksDidNotRun()
    {
        bool anyReadable = BooksIn().SelectMany(ClipFolders).Any(f => ManifestClips(f) is not null);

        Assert.SkipUnless(anyReadable, $"No audio manifest is readable, so the orphan checks above verified nothing ({LfsHint})");
    }
}
