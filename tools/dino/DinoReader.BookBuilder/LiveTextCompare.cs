using System.IO.Compression;
using System.Text;
using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>One place where the live text and the live pack disagree: the piece's position (or the spoken line's name), the hash of the live text (null: the text has no such piece) and the hash the pack holds (null: the pack has none).</summary>
internal sealed record TextMismatch(string Piece, string? TextHash, string? PackHash);

/// <summary>The live text of one book in one language against its live pack. <see cref="NotCompared"/> says why nothing was compared; <see cref="RepoDiffers"/> lists the pieces whose repo text is not the text the store serves.</summary>
internal sealed record LiveTextResult(string Language, int Compared, IReadOnlyList<TextMismatch> Mismatched, IReadOnlyList<string> RepoDiffers, string? NotCompared = null)
{
    public int Matching => Compared - Mismatched.Count;

    public static LiveTextResult Skipped(string language, string why) => new(language, 0, [], [], why);
}

/// <summary>
/// <c>check-audio --live</c>, the text half (Slice 622 item 3): the text package the store serves NOW against the pack it serves NOW, by position and hash as the app matches a clip. The repo text can be newer than the
/// store's, so it is only compared to say where the two differ. Its lines name positions and hashes, never book text.
/// </summary>
internal static class LiveTextCompare
{
    private const int HashShown = 12;

    /// <summary>The live text package as the story the app installs from it.</summary>
    public static Story ReadStory(byte[] package)
    {
        Story? story = null;
        StarterBuilder.InScratchAsync(async library => story = await StoryPackageReader.ImportAsync(new MemoryStream(package), library)).GetAwaiter().GetResult();
        return story!;
    }

    public static LiveTextResult ComparePack(ZipArchive zip, SentenceListing live, SentenceListing repo)
    {
        if (zip.GetEntry(PremadeAudio.ManifestFile) is not { } manifest)
        {
            return LiveTextResult.Skipped(live.Language, $"the live pack has no {PremadeAudio.ManifestFile}");
        }

        using var reader = new StreamReader(manifest.Open(), Encoding.UTF8);
        string json = reader.ReadToEnd();
        return AudioAlignment.ParseProblem(json, live.Language) is { } rejected
            ? LiveTextResult.Skipped(live.Language, rejected)
            : Compare(AudioAlignment.ReadEntries(json), AudioAlignment.ReadSpoken(json), live, repo);
    }

    /// <summary>Compares every piece the live text or the pack has. A pack with no <c>spoken</c> section (an older one) is compared on its pieces only.</summary>
    internal static LiveTextResult Compare(IReadOnlyList<ManifestEntry> entries, IReadOnlyDictionary<string, ManifestSpoken>? spoken, SentenceListing live, SentenceListing repo)
    {
        Dictionary<string, string> text = HashesOf(live, spoken is not null);
        Dictionary<string, string> pack = entries.GroupBy(e => e.Index).ToDictionary(g => $"{g.Key}", g => g.First().Hash);
        foreach (ManifestSpoken line in spoken?.Values ?? [])
        {
            pack[line.Kind] = line.Hash;
        }

        List<string> pieces = text.Keys.Union(pack.Keys).ToList();
        List<TextMismatch> wrong = Different(pieces, text, pack);
        Dictionary<string, string> liveAll = HashesOf(live, withSpoken: true);
        Dictionary<string, string> repoAll = HashesOf(repo, withSpoken: true);
        return new LiveTextResult(live.Language, pieces.Count, wrong, Different(liveAll.Keys.Union(repoAll.Keys), liveAll, repoAll).Select(d => d.Piece).ToList());
    }

    private static Dictionary<string, string> HashesOf(SentenceListing listing, bool withSpoken)
    {
        Dictionary<string, string> hashes = listing.Sentences.ToDictionary(s => $"{s.Index}", s => PremadeAudio.HashOf(s.Text));
        foreach (SpokenBookLine line in withSpoken ? listing.Spoken ?? [] : [])
        {
            hashes[line.Kind] = PremadeAudio.HashOf(line.Text);
        }

        return hashes;
    }

    private static List<TextMismatch> Different(IEnumerable<string> pieces, Dictionary<string, string> text, Dictionary<string, string> other) =>
        pieces.Select(p => new TextMismatch(p, text.GetValueOrDefault(p), other.GetValueOrDefault(p))).Where(m => m.TextHash != m.PackHash).ToList();

    /// <summary>One report line: versions, counts, each mismatch by position and hash, and the pieces where the repo text differs.</summary>
    public static string LineOf(string stem, LiveStory live, LiveTextResult result)
    {
        string pack = live.PackVersions is { } versions && versions.TryGetValue(result.Language, out int version) ? $"v{version}" : "none";
        string head = $"LIVE TEXT {stem} {result.Language}: text v{live.Version}, pack {pack}";
        if (result.NotCompared is { } why)
        {
            return $"{head}: not compared: {why}";
        }

        string wrong = string.Concat(result.Mismatched.Select(m => $"; piece {m.Piece} text {Short(m.TextHash)} pack {Short(m.PackHash)}"));
        string repo = result.RepoDiffers.Count == 0 ? string.Empty : $"; repo text differs from the live text at {string.Join(',', result.RepoDiffers)}";
        return $"{head}: compared {result.Compared}, matching {result.Matching}, mismatched {result.Mismatched.Count}{wrong}{repo}";
    }

    private static string Short(string? hash) => hash is null ? "none" : hash[..Math.Min(HashShown, hash.Length)];

    public static string TotalsOf(IReadOnlyList<LiveTextResult> results)
    {
        int skipped = results.Count(r => r.NotCompared is not null);
        return $"LIVE TEXT total: {results.Count - skipped} book languages compared, {skipped} not compared; pieces compared {results.Sum(r => r.Compared)}, matching {results.Sum(r => r.Matching)}, mismatched {results.Sum(r => r.Mismatched.Count)}; repo text differs in {results.Count(r => r.RepoDiffers.Count > 0)}";
    }
}
