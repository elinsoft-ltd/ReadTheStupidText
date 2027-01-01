using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using DinoReader.Core;

namespace DinoReader.BookBuilder;

/// <summary>What the book remembers about one published audio pack: its version, the hash of its content and its size. Lives in the book's <c>audio-cast.json</c> under <c>audioPacks</c>.</summary>
/// <remarks>Slice 281: <paramref name="ListenSeconds"/> is the length of the book's listening track (<c>listen-&lt;lang&gt;-v&lt;n&gt;.m4a</c>, <see cref="ListenTrack"/>) of this pack version; null until it was built.
/// Slice 641: <paramref name="Schema"/> is what the pack's manifest says about its readers; null for a pack built before the fields existed (its manifest has none).
/// Slice 771 E3: <paramref name="ListenTake"/> is the take of that track (a rebuild of the same pack version is the next take, file <c>listen-&lt;lang&gt;-v&lt;n&gt;-t&lt;k&gt;.m4a</c>); null for a track made before takes, which keeps today's name. A new pack version resets it.</remarks>
/// <remarks>Slice 800 A1: <paramref name="Schema"/> is what the store listing says (the reader fields); <paramref name="ZipSchema"/> is what the pack's zip manifest carries, written only when it differs from <c>Schema</c>
/// (a raised reader number changes the listing, never a published zip). A record with no <c>Schema</c> has a zip with no fields; <see cref="AudioPacks.NoFields"/> says that once <c>Schema</c> is filled in.</remarks>
internal sealed record AudioPackRecord(int Version, string Hash, long Bytes, int? ListenSeconds = null, BookSchema? Schema = null, int? ListenTake = null, BookSchema? ZipSchema = null)
{
    /// <summary>The fields written into this pack's zip manifest; null when the zip has none (handled in this one place).</summary>
    public BookSchema? ZipFields => ZipSchema is not null ? (ZipSchema.Equals(AudioPacks.NoFields) ? null : ZipSchema) : Schema;

    /// <summary>The same pack listed with <paramref name="listed"/>: its zip keeps the fields it was written with.</summary>
    public AudioPackRecord Listed(BookSchema listed)
    {
        BookSchema? zip = ZipFields;
        return this with { Schema = listed, ZipSchema = zip is not null && zip.Equals(listed) ? null : zip ?? AudioPacks.NoFields };
    }
}

/// <summary>
/// Slice 246 B2: the per-language audio pack of a store book or a starter (Slice 258). One zip per book language, <c>audio-&lt;lang&gt;-v&lt;n&gt;.zip</c>, holding the generator's <c>manifest.json</c> (version 3) and the
/// clips it names at the zip's root, written beside the book in <c>artifacts/store/&lt;id&gt;/</c>. The clips live outside git, so the pack's version and content hash are kept in the book's
/// <c>audio-cast.json</c> (<c>audioPacks</c>): the version goes up only when the content hash changes, and <see cref="StoreBuilder"/> copies the records into <c>meta.json</c> (<c>audio</c>), so a
/// later <c>build</c> (and publish-store's meta refresh) keeps the field. The zip is deterministic (sorted entries, fixed time, stored), so the same clips always give the same bytes.
/// </summary>
internal static class AudioPacks
{
    public const string CastFile = "audio-cast.json";
    public const string ManifestFile = "manifest.json";
    public const string RecordsKey = "audioPacks";
    public const string SchemaKey = "schema";

    /// <summary>Slice 800: the record key of the fields the zip carries; its value is written as a schema object, and version 0 (<see cref="NoFields"/>) means the zip has none. Never read it with <c>BookSchema.Read</c>, which clamps 0 to 1.</summary>
    public const string ZipSchemaKey = "zipSchema";
    public const int ManifestVersion = 3;
    public const string EntriesKey = "entries";
    public const string IndexKey = "index";
    public const string ClipKey = "clip";

    internal static readonly DateTimeOffset ZipTime =new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true };

    public static string PackFileName(string language, int version) => $"audio-{language}-v{version}.zip";

    /// <summary>Slice 265: where a book keeps its clips, <c>content/dino/&lt;book&gt;/audio/&lt;language&gt;</c> (files of the private content store; a pull with an include that skips them leaves pointer files).</summary>
    public const string ClipsFolderName = "audio";

    /// <summary>The first bytes of a Git LFS pointer file, which a <c>content.mjs pull --from-bucket</c> stub (or a checkout of an old branch) holds instead of a clip until <c>content.mjs pull</c> fetched it.</summary>
    private const string LfsPointerPrefix = "version https://git-lfs";

    public static string ClipsFolderOf(BookFolder book, string language) => Path.Combine(book.Dir, ClipsFolderName, language);

    /// <summary>True for a Git LFS pointer file (a clip or manifest that was never downloaded).</summary>
    public static bool IsLfsPointer(string path)
    {
        using FileStream stream = File.OpenRead(path);
        Span<byte> head = stackalloc byte[LfsPointerPrefix.Length];
        return stream.Read(head) == head.Length && Encoding.ASCII.GetString(head) == LfsPointerPrefix;
    }

    private static void RejectLfsPointer(string path)
    {
        if (IsLfsPointer(path))
        {
            throw new InvalidOperationException($"{path} is a pointer, not the file: run {ContentHints.Pull("content/dino/<book>/audio/**")} first.");
        }
    }

    /// <summary>The version a pack is built as: 1 for the first, the recorded one when the content hash is unchanged, else one above it.</summary>
    public static int Decide(AudioPackRecord? recorded, string contentHash) =>
        recorded is null ? 1 : SoundOf(recorded.Hash) == SoundOf(contentHash) ? recorded.Version : recorded.Version + 1;

    /// <summary>Slice 800 A1: the sound part of a pack hash, before the <c>+</c> that names the reader fields: a pack's version follows its sound only.</summary>
    internal static string SoundOf(string hash) => hash.Split('+')[0];

    /// <summary>Slice 800 A1: the zip fields of a pack whose zip has none (version 0 is no reader; never listed, never written).</summary>
    internal static BookSchema NoFields { get; } = new(0, []);

    /// <summary>The records of a book folder's <c>audio-cast.json</c>, language to record (empty when the file or the key is missing).</summary>
    public static IReadOnlyDictionary<string, AudioPackRecord> RecordsIn(string bookDir)
    {
        string path = Path.Combine(bookDir, CastFile);
        if (!File.Exists(path))
        {
            return new Dictionary<string, AudioPackRecord>();
        }

        JsonNode? node = JsonNode.Parse(File.ReadAllText(path))?[RecordsKey];
        return node?.Deserialize<Dictionary<string, AudioPackRecord>>(ReadOptions) ?? [];
    }

    /// <summary>The <c>audio</c> object of a book's <c>meta.json</c>: language to {version, bytes}, sorted; null when the book has no pack.</summary>
    public static SortedDictionary<string, object>? MetaOf(BookFolder? book)
    {
        IReadOnlyDictionary<string, AudioPackRecord> records = book is null ? new Dictionary<string, AudioPackRecord>() : RecordsIn(book.Dir);
        return records.Count == 0
            ? null
            : new SortedDictionary<string, object>(records.ToDictionary(r => r.Key, r => MetaEntryOf(r.Value)), StringComparer.Ordinal);
    }

    // Slice 281: listenSeconds is listed only once the track was built. Slice 641: the two schema fields follow, always (a record with none is version 1 with no older reader).
    private static object MetaEntryOf(AudioPackRecord record)
    {
        var entry = new Dictionary<string, object> { ["version"] = record.Version, ["bytes"] = record.Bytes };
        if (record.ListenSeconds is { } seconds)
        {
            entry["listenSeconds"] = seconds;
            if (record.ListenTake is { } take)
            {
                entry["listenTake"] = take;
            }
        }

        BookSchema schema = record.Schema ?? BookSchema.Original;
        entry[ReaderSchema.VersionField] = schema.SchemaVersion;
        entry[ReaderSchema.CompatibilityField] = schema.CompatibleVersions;
        return entry;
    }

    /// <summary>The files a pack holds, in zip order: <c>manifest.json</c> first, then each clip the manifest names, once, by ordinal name. Fails on a manifest of another version or language, or a missing clip.</summary>
    public static IReadOnlyList<string> PackFiles(string clipsFolder, string language, bool allowPointers = false)
    {
        using JsonDocument manifest = OpenManifest(clipsFolder, language);
        IEnumerable<JsonElement> named = manifest.RootElement.GetProperty(EntriesKey).EnumerateArray().Concat(SpokenEntries(manifest.RootElement));
        List<string> clips = named.Select(e => ClipName(e, clipsFolder, allowPointers)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        RejectClashingNames(clips, clipsFolder);
        return [ManifestFile, .. clips];
    }

    /// <summary>Slice 485: the entries of the manifest's <c>spoken</c> section (title, ending, now-story), none when it has no such section (the manifest stays version 3, so shipped apps keep reading it); their clips go in the pack like any other.</summary>
    private static IEnumerable<JsonElement> SpokenEntries(JsonElement root) =>
        root.TryGetProperty(PremadeAudio.SpokenKey, out JsonElement section) && section.ValueKind == JsonValueKind.Object ? section.EnumerateObject().Select(p => p.Value).ToList() : [];

    /// <summary>Slice 281: the clip file name of each manifest entry by its <c>index</c>, under the same checks as <see cref="PackFiles"/> (manifest present, not an LFS pointer, version and language, plain existing clip names that are no LFS pointers).</summary>
    public static IReadOnlyDictionary<int, string> ClipsByIndex(string clipsFolder, string language)
    {
        using JsonDocument manifest = OpenManifest(clipsFolder, language);
        var byIndex = new Dictionary<int, string>();
        foreach (JsonElement entry in manifest.RootElement.GetProperty(EntriesKey).EnumerateArray())
        {
            string clip = ClipName(entry, clipsFolder);
            if (entry.TryGetProperty(IndexKey, out JsonElement value) && value.TryGetInt32(out int index))
            {
                byIndex[index] = clip;
            }
        }

        return byIndex;
    }

    /// <summary>Slice 771 E1: the clip file of one line of the manifest's <c>spoken</c> section (<c>title</c>, <c>ending</c>). A pack without it fails by name, never a silent gap.</summary>
    public static string SpokenClip(string clipsFolder, string language, string key)
    {
        using JsonDocument manifest = OpenManifest(clipsFolder, language);
        if (!manifest.RootElement.TryGetProperty(PremadeAudio.SpokenKey, out JsonElement section) || section.ValueKind != JsonValueKind.Object || !section.TryGetProperty(key, out JsonElement entry))
        {
            throw new InvalidOperationException($"{clipsFolder} [{language}]: the manifest has no spoken '{key}' clip; the listening track is not built.");
        }

        return ClipName(entry, clipsFolder);
    }

    private static JsonDocument OpenManifest(string clipsFolder, string language)
    {
        string manifestPath = Path.Combine(clipsFolder, ManifestFile);
        if (!File.Exists(manifestPath))
        {
            throw new InvalidOperationException($"{clipsFolder} has no {ManifestFile}; point --clips at a generator folder (tools/dino/premade-audio).");
        }

        RejectLfsPointer(manifestPath);
        JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        CheckManifest(manifest.RootElement, language, manifestPath);
        return manifest;
    }

    private static void RejectClashingNames(IReadOnlyList<string> clips, string clipsFolder)
    {
        var seen = new HashSet<string>([ManifestFile], StringComparer.OrdinalIgnoreCase);
        foreach (string clip in clips)
        {
            if (!seen.Add(clip))
            {
                throw new InvalidOperationException($"The clip {clip} in {clipsFolder} clashes with {ManifestFile} or another clip whose name differs only in case.");
            }
        }
    }

    private static void CheckManifest(JsonElement root, string language, string path)
    {
        bool versionOk = root.TryGetProperty("version", out JsonElement version) && version.ValueKind == JsonValueKind.Number && version.GetInt32() == ManifestVersion;
        bool languageOk = root.TryGetProperty("language", out JsonElement lang) && lang.ValueKind == JsonValueKind.String && lang.GetString() == language;
        if (!versionOk || !languageOk || !root.TryGetProperty(EntriesKey, out JsonElement entries) || entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() == 0)
        {
            throw new InvalidOperationException($"{path} is not a version {ManifestVersion} manifest of language '{language}' with at least one entry.");
        }
    }

    private static string ClipName(JsonElement entry, string clipsFolder, bool allowPointers = false)
    {
        string? clip = entry.TryGetProperty(ClipKey, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (string.IsNullOrEmpty(clip) || clip != Path.GetFileName(clip))
        {
            throw new InvalidOperationException($"A manifest entry in {clipsFolder} has no plain clip file name.");
        }

        string path = Path.Combine(clipsFolder, clip);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"The manifest names {clip} but {clipsFolder} has no such file.");
        }

        if (!allowPointers)
        {
            RejectLfsPointer(path);
        }

        return clip;
    }

    /// <summary>Slice 800 A2: the bytes of the deterministic stored zip of <paramref name="files"/> (manifest first) without writing it: each entry is a 30-byte local header, its name and its data, then a 46-byte central header and the name, and a 22-byte end record.</summary>
    internal static long ZipSize(IReadOnlyList<string> files, Func<string, long> dataSize)
    {
        long size = 22;
        foreach (string name in files)
        {
            int nameBytes = Encoding.UTF8.GetByteCount(name);
            size += 30 + nameBytes + dataSize(name) + 46 + nameBytes;
        }

        return size;
    }

    /// <summary>Slice 800 A2: the manifest's bytes as the zip holds them (with <paramref name="fields"/> when it has any).</summary>
    internal static byte[] ManifestInZip(string clipsFolder, BookSchema? fields)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(clipsFolder, ManifestFile));
        return fields is null ? bytes : ManifestWithSchema(bytes, fields);
    }

    /// <summary>The SHA-256 (lower-case hex) over each file's name, length and bytes, in the given order.</summary>
    public static string ContentHash(string clipsFolder, IReadOnlyList<string> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (string name in files)
        {
            byte[] bytes = File.ReadAllBytes(Path.Combine(clipsFolder, name));
            hash.AppendData(Encoding.UTF8.GetBytes($"{name}\0{bytes.Length}\0"));
            hash.AppendData(bytes);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>Writes the zip: stored entries (clips are already compressed) with a fixed time, so equal content is equal bytes. With <paramref name="schema"/> the manifest in the zip says its readers (Slice 641).</summary>
    public static void WriteZip(string zipPath, string clipsFolder, IReadOnlyList<string> files, BookSchema? schema = null)
    {
        using FileStream output = File.Create(zipPath);
        using var zip = new ZipArchive(output, ZipArchiveMode.Create);
        foreach (string name in files)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
            entry.LastWriteTime = ZipTime;
            using Stream target = entry.Open();
            if (name == ManifestFile && schema is not null)
            {
                target.Write(ManifestWithSchema(File.ReadAllBytes(Path.Combine(clipsFolder, name)), schema));
                continue;
            }

            using FileStream source = File.OpenRead(Path.Combine(clipsFolder, name));
            source.CopyTo(target);
        }
    }

    // The two fields go first in the manifest's object, the rest of its bytes untouched (CheckManifest proved it is a non-empty object, so the comma after them is right).
    internal static byte[] ManifestWithSchema(byte[] manifest, BookSchema schema)
    {
        string fields = JsonSerializer.Serialize(schema)[1..^1] + ",";
        int open = Array.IndexOf(manifest, (byte)'{') + 1;
        return [.. manifest.AsSpan(0, open), .. Encoding.UTF8.GetBytes(fields), .. manifest.AsSpan(open)];
    }

    // Slice 641: a pack with other schema fields is another pack (another manifest in the zip), so it gets the next version. Version 1 with no older reader adds nothing: today's packs keep theirs.
    private static string PackHash(string contentHash, BookSchema schema) =>
        schema.IsOriginal ? contentHash : $"{contentHash}+{schema.SchemaVersion}-{string.Join('.', schema.CompatibleVersions)}";

    /// <summary>True when clips that hash to <paramref name="contentHash"/> are the ones <paramref name="record"/> was packed from: a record's hash also names its schema (Slice 641).</summary>
    internal static bool Matches(AudioPackRecord record, string contentHash) => SoundOf(record.Hash) == SoundOf(contentHash);

    /// <summary>Builds one pack into <paramref name="storeFolder"/><c>/&lt;id&gt;/</c> and records it in the book's <c>audio-cast.json</c>. Returns the record, whose version is the pack's.</summary>
    public static AudioPackRecord Build(BookFolder book, string language, string clipsFolder, string storeFolder, BookSchema? schema = null)
    {
        schema ??= new BookSchema(ReaderSchema.Version, []);
        if (!DinoReader.Core.UiLanguage.Supported.Contains(language, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"'{language}' is not one of the app's book languages ({string.Join(", ", DinoReader.Core.UiLanguage.Supported)}); use the lower-case code, e.g. fa.");
        }

        if (!File.Exists(Path.Combine(book.Dir, CastFile)))
        {
            throw new InvalidOperationException($"{book.Stem} has no {CastFile}; a book gets audio packs only after a cast was written for it.");
        }

        IReadOnlyList<string> files = PackFiles(clipsFolder, language);
        string hash = PackHash(ContentHash(clipsFolder, files), schema);
        AudioPackRecord? recorded = RecordsIn(book.Dir).GetValueOrDefault(language);
        int version = Decide(recorded, hash);
        bool same = recorded?.Version == version;
        BookSchema? written = same ? recorded!.ZipFields : schema; // a rebuild of a published pack gives the published bytes (the app checks the listed size); Slice 800: the listing may say more
        string folder = Path.Combine(storeFolder, book.Info.Id);
        Directory.CreateDirectory(folder);
        string zipPath = Path.Combine(folder, PackFileName(language, version));
        WriteZip(zipPath, clipsFolder, files, written);
        var packed = new AudioPackRecord(version, same ? recorded!.Hash : hash, new FileInfo(zipPath).Length, same ? recorded!.ListenSeconds : null, written, same ? recorded!.ListenTake : null); // a new pack version resets the take
        AudioPackRecord record = packed.Listed(schema);
        SaveRecord(book.Dir, language, record);
        return record;
    }

    internal static void SaveRecord(string bookDir, string language, AudioPackRecord record)
    {
        string path = Path.Combine(bookDir, CastFile);
        JsonObject cast = JsonNode.Parse(File.ReadAllText(path))?.AsObject() ?? throw new InvalidOperationException($"{path} is not a JSON object.");
        JsonObject packs = cast[RecordsKey]?.AsObject() ?? [];
        var entry = new Dictionary<string, object> { ["version"] = record.Version, ["hash"] = record.Hash, ["bytes"] = record.Bytes };
        if (record.ListenSeconds is { } seconds)
        {
            entry["listenSeconds"] = seconds;
        }

        if (record.ListenTake is { } take)
        {
            entry["listenTake"] = take;
        }

        if (record.Schema is { } schema)
        {
            entry[SchemaKey] = schema;
        }

        if (record.ZipSchema is { } zipSchema)
        {
            entry[ZipSchemaKey] = zipSchema;
        }

        packs[language] = JsonSerializer.SerializeToNode(entry);
        cast[RecordsKey] = new JsonObject(packs.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => KeyValuePair.Create(p.Key, p.Value?.DeepClone())));
        File.WriteAllText(path, cast.ToJsonString(WriteOptions).ReplaceLineEndings("\n") + "\n");
    }
}
