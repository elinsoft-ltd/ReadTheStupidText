using System.Text.Json;

namespace DinoReader.Core;

/// <summary>Slice 484: one track of the music pack, as its <c>music.json</c> lists it (Slice 483).</summary>
public sealed record MusicTrack(string Id, string Title, string Author, string File, int Seconds, string Sha256, int Order);

/// <summary>Slice 484: the pack's <c>music.json</c>: the tracks in the owner's order, the owner's loudness, and the credit lines the licences require.</summary>
public sealed record MusicPackManifest(string Version, double DefaultLoudness, IReadOnlyList<MusicTrack> Tracks, IReadOnlyList<string> Credits)
{
	/// <summary>The pack's id in the catalog and the folder name of the unpacked pack.</summary>
	public const string PackId = "dino-music";

	/// <summary>The manifest file inside the pack.</summary>
	public const string FileName = "music.json";

	/// <summary>The track ids in the owner's order.</summary>
	public IReadOnlyList<string> DefaultOrder => [.. Tracks.OrderBy(t => t.Order).Select(t => t.Id)];

	/// <summary>Reads a manifest; null when the text is not a music manifest with at least one track (a half-written or foreign file).</summary>
	public static MusicPackManifest? Parse(string json)
	{
		try
		{
			using JsonDocument doc = JsonDocument.Parse(json);
			JsonElement root = doc.RootElement;
			if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tracks", out JsonElement tracks) || tracks.ValueKind != JsonValueKind.Array)
			{
				return null;
			}

			List<MusicTrack> list = [.. tracks.EnumerateArray().Select(ReadTrack).OfType<MusicTrack>()];
			if (list.Count == 0)
			{
				return null;
			}

			return new MusicPackManifest(Text(root, "version"), Number(root, "defaultLoudness", 0.5), list, Strings(root, "credits"));
		}
		catch (JsonException)
		{
			// no-fallback: an unreadable manifest is "no music pack yet"; the caller reports the pack as failed
			return null;
		}
	}

	private static MusicTrack? ReadTrack(JsonElement e)
	{
		if (e.ValueKind != JsonValueKind.Object)
		{
			return null;
		}

		string id = Text(e, "id");
		string file = Text(e, "file");
		return id.Length == 0 || file.Length == 0 ? null : new MusicTrack(id, Text(e, "title"), Text(e, "author"), file, (int)Number(e, "seconds", 0), Text(e, "sha256"), (int)Number(e, "order", 0));
	}

	/// <summary>The catalog id of the Slice 656a track list (<c>dino-music-tracks-&lt;v&gt;.json</c>), which lists every track as its own download.</summary>
	public const string TracksId = "dino-music-tracks";

	internal static string Text(JsonElement e, string name) => e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

	internal static double Number(JsonElement e, string name, double fallback) => e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : fallback;

	internal static List<string> Strings(JsonElement e, string name) =>
		e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Array ? [.. v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "")] : [];
}

/// <summary>Slice 656a: one track of the track list, downloadable on its own: its <see cref="Url"/> is the release base plus <see cref="File"/>.</summary>
public sealed record MusicListedTrack(string Id, string Title, string Author, string File, int Seconds, string Sha256, long SizeBytes, int Order, string Url)
{
	/// <summary>The same track as the pack manifest lists it, for code that reads either.</summary>
	public MusicTrack ToTrack() => new(Id, Title, Author, File, Seconds, Sha256, Order);
}

/// <summary>Slice 656a: <c>dino-music-tracks-&lt;v&gt;.json</c>, the list of music tracks that are each published as their own file (replaces the whole-pack zip for new apps).</summary>
public sealed record MusicTrackList(string Version, double DefaultLoudness, IReadOnlyList<MusicListedTrack> Tracks, IReadOnlyList<string> Credits)
{
	/// <summary>The track ids in the owner's order.</summary>
	public IReadOnlyList<string> DefaultOrder => [.. Tracks.OrderBy(t => t.Order).Select(t => t.Id)];

	/// <summary>
	/// Reads a track list; <paramref name="listUrl"/> is the list's own https url from the catalog entry, and every track's url is that url's folder plus the track's file.
	/// Null when the text is not a track list, the url is not https, or no track is usable. A track with a file name that is not a plain name, or with no sha256 or size, is left out.
	/// </summary>
	public static MusicTrackList? Parse(string json, string listUrl)
	{
		if (!Uri.TryCreate(listUrl, UriKind.Absolute, out Uri? list) || list.Scheme != Uri.UriSchemeHttps)
		{
			return null;
		}

		try
		{
			using JsonDocument doc = JsonDocument.Parse(json);
			JsonElement root = doc.RootElement;
			if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tracks", out JsonElement tracks) || tracks.ValueKind != JsonValueKind.Array)
			{
				return null;
			}

			List<MusicListedTrack> listed = [.. tracks.EnumerateArray().Select(e => ReadTrack(e, list)).OfType<MusicListedTrack>()];
			return listed.Count == 0 ? null : new MusicTrackList(MusicPackManifest.Text(root, "version"), MusicPackManifest.Number(root, "defaultLoudness", 0.5), listed, MusicPackManifest.Strings(root, "credits"));
		}
		catch (JsonException)
		{
			// no-fallback: an unreadable track list is "no tracks yet"; the queue reports it and tries again later
			return null;
		}
	}

	private static MusicListedTrack? ReadTrack(JsonElement e, Uri list)
	{
		if (e.ValueKind != JsonValueKind.Object)
		{
			return null;
		}

		string id = MusicPackManifest.Text(e, "id");
		string file = MusicPackManifest.Text(e, "file");
		string sha = MusicPackManifest.Text(e, "sha256");
		long size = (long)MusicPackManifest.Number(e, "sizeBytes", 0);
		if (id.Length == 0 || sha.Length == 0 || size <= 0 || !IsPlainFileName(file))
		{
			return null;
		}

		return new MusicListedTrack(id, MusicPackManifest.Text(e, "title"), MusicPackManifest.Text(e, "author"), file, (int)MusicPackManifest.Number(e, "seconds", 0), sha, size, (int)MusicPackManifest.Number(e, "order", 0), new Uri(list, file).AbsoluteUri);
	}

	// The file name becomes part of a path and a url: a plain name only, no folders, no "..".
	private static bool IsPlainFileName(string file) => file.Length > 0 && file[0] != '.' && file.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}

/// <summary>Slice 484: the catalog's entry for the music pack (<c>kind: music</c>), found without the shared catalog parser, which skips kinds it does not know.</summary>
public sealed record MusicPackEntry(string Version, string Url, string Sha256, long SizeBytes)
{
	/// <summary>The music entry of a <c>packs.json</c> catalog; null when the catalog has none or is not readable.</summary>
	public static MusicPackEntry? Find(string catalogJson) => Find(catalogJson, MusicPackManifest.PackId);

	/// <summary>Slice 656a: the catalog entry with the given id (<see cref="MusicPackManifest.PackId"/> for the old zip, <see cref="MusicPackManifest.TracksId"/> for the track list).</summary>
	public static MusicPackEntry? Find(string catalogJson, string id)
	{
		try
		{
			using JsonDocument doc = JsonDocument.Parse(catalogJson);
			JsonElement root = doc.RootElement;
			if (root.ValueKind != JsonValueKind.Array)
			{
				return null;
			}

			foreach (JsonElement e in root.EnumerateArray())
			{
				if (e.ValueKind == JsonValueKind.Object && Text(e, "id") == id && Text(e, "url").Length > 0 && Text(e, "sha256").Length > 0 && IsPlainVersion(Text(e, "version")))
				{
					return new MusicPackEntry(Text(e, "version"), Text(e, "url"), Text(e, "sha256"), e.TryGetProperty("sizeBytes", out JsonElement s) && s.ValueKind == JsonValueKind.Number ? s.GetInt64() : 0);
				}
			}

			return null;
		}
		catch (JsonException)
		{
			// no-fallback: an unreadable catalog is "no music entry"; the pack store reports the install as not found
			return null;
		}
	}

	// The version becomes part of a folder name, so only digits are accepted: no separators, no "..".
	private static bool IsPlainVersion(string version) => version.Length > 0 && version.All(char.IsAsciiDigit);

	private static string Text(JsonElement e, string name) => e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
