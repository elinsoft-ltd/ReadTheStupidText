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

    public static PlaylistState Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return PlaylistState.Empty;
        }

        Dto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<Dto>(json, Options);
        }
        catch (JsonException)
        {
            // no-fallback: a pure parser with no sink; the caller treats unreadable text as no playlists, and the built-in playlist still works
            return PlaylistState.Empty;
        }

        if (dto is null)
        {
            return PlaylistState.Empty;
        }

        var seen = new HashSet<string> { Playlist.AllBooksId };
        List<Playlist> playlists = [];
        foreach (Entry? entry in dto.Playlists ?? [])
        {
            if (entry is not null && !string.IsNullOrWhiteSpace(entry.Id) && PlaylistRules.IsNameValid(entry.Name) && seen.Add(entry.Id))
            {
                List<string> books = [.. (entry.Books ?? []).Where(id => !string.IsNullOrEmpty(id)).Select(id => id!).Distinct()];
                playlists.Add(new Playlist(entry.Id, PlaylistRules.CleanName(entry.Name), entry.MusicOn, books, ((entry.Icon % Playlist.IconCount) + Playlist.IconCount) % Playlist.IconCount));
            }
        }

        return new PlaylistState(playlists, dto.AllBooksMusicOn);
    }
}
