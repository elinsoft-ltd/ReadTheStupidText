using System.Text.Json;
using System.Text.Json.Serialization;

namespace DinoReader.Core.Playlists;

/// <summary>What is saved: the grown-up's own playlists in order, and the built-in one's music switch.</summary>
public sealed record PlaylistState(IReadOnlyList<Playlist> Playlists, bool AllBooksMusicOn)
{
    public static PlaylistState Empty { get; } = new([], true);

    /// <summary>The built-in playlist first, then the grown-up's own.</summary>
    public IReadOnlyList<Playlist> WithBuiltIn(string builtInName, IReadOnlyList<ShelfEntry> shelf) =>
        [PlaylistRules.BuiltIn(builtInName, shelf, AllBooksMusicOn), .. Playlists];
}

/// <summary>
/// Slice 598 item 1: the playlists as one JSON file (<c>playlists.json</c>), written to a temp file then moved over the old one, the way <see cref="ShelfOrder"/> is. Pure: the App reads and writes the text.
/// Text that does not parse reads as no playlists (the built-in one still works); a damaged entry is dropped, not the file.
/// </summary>
public static class PlaylistFile
{
    public const string FileName = "playlists.json";
    public const int Version = 1;

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, WriteIndented = false,DefaultIgnoreCondition = JsonIgnoreCondition.Never };

    private sealed class Dto
    {
        public int Version { get; set; } = PlaylistFile.Version;
        public bool AllBooksMusicOn { get; set; } = true;
        public List<Entry?>? Playlists { get; set; }
    }

    private sealed class Entry
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public bool MusicOn { get; set; } = true;
        public List<string?>? Books { get; set; }
        public int Icon { get; set; }
    }

    public static string Serialize(PlaylistState state) => JsonSerializer.Serialize(
        new Dto
        {
            AllBooksMusicOn = state.AllBooksMusicOn,
            Playlists = [.. state.Playlists.Where(playlist => !playlist.IsBuiltIn).Select(playlist => new Entry { Id = playlist.Id, Name = playlist.Name, MusicOn = playlist.MusicOn, Books = [.. playlist.BookIds], Icon = playlist.IconIndex })],
        },
        Options);

    public static PlaylistState Parse(string? json) => Read(json).State;

    /// <summary>
    /// The state plus whether the text lost anything: <c>Damaged</c> is true when the text does not parse, is not a playlists file, or an entry was unreadable or invalid.
    /// The caller keeps a copy of a damaged file before it saves over it. Each entry is read on its own, so one wrong-typed entry drops only itself.
    /// </summary>
    public static PlaylistRead Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new PlaylistRead(PlaylistState.Empty, Damaged: false);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object ? ReadRoot(document.RootElement) : new PlaylistRead(PlaylistState.Empty, Damaged: true);
        }
        catch (JsonException)
        {
            // no-fallback: a pure parser with no sink; the caller treats unreadable text as no playlists (keeping a copy), and the built-in playlist still works
            return new PlaylistRead(PlaylistState.Empty, Damaged: true);
        }
    }

    private static PlaylistRead ReadRoot(JsonElement root)
    {
        bool damaged = false;
        bool musicOn = true;
        if (TryGetProperty(root, nameof(Dto.AllBooksMusicOn), out JsonElement switchElement))
        {
            if (switchElement.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                musicOn = switchElement.GetBoolean();
            }
            else
            {
                damaged = true;
            }
        }

        var seen = new HashSet<string> { Playlist.AllBooksId };
        List<Playlist> playlists = [];
        if (TryGetProperty(root, nameof(Dto.Playlists), out JsonElement list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement element in list.EnumerateArray())
            {
                Playlist? playlist = ReadEntry(element, seen);
                if (playlist is null)
                {
                    damaged = true;
                }
                else
                {
                    playlists.Add(playlist);
                }
            }
        }
        else if (list.ValueKind != JsonValueKind.Undefined)
        {
            damaged = true;
        }

        return new PlaylistRead(new PlaylistState(playlists, musicOn), damaged);
    }

    private static Playlist? ReadEntry(JsonElement element, HashSet<string> seen)
    {
        Entry? entry;
        try
        {
            entry = element.Deserialize<Entry>(Options);
        }
        catch (JsonException)
        {
            // no-fallback: a pure parser with no sink; this one wrong-typed entry is dropped, the others stay, and the caller keeps a copy of the file
            return null;
        }

        if (entry is null || string.IsNullOrWhiteSpace(entry.Id) || !PlaylistRules.IsNameValid(entry.Name) || !seen.Add(entry.Id))
        {
            return null;
        }

        List<string> books = [.. (entry.Books ?? []).Where(id => !string.IsNullOrEmpty(id)).Select(id => id!).Distinct()];
        return new Playlist(entry.Id, PlaylistRules.CleanName(entry.Name), entry.MusicOn, books, ((entry.Icon % Playlist.IconCount) + Playlist.IconCount) % Playlist.IconCount);
    }

    // Property names match the way the Dto does: ignoring case.
    private static bool TryGetProperty(JsonElement root, string name, out JsonElement value)
    {
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}

/// <summary>What <see cref="PlaylistFile.Read"/> found: the playlists, and whether the text lost anything on the way.</summary>
public sealed record PlaylistRead(PlaylistState State, bool Damaged);
