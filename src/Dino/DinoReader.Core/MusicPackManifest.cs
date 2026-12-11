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

	private static string Text(JsonElement e, string name) => e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

	private static double Number(JsonElement e, string name, double fallback) => e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : fallback;

	private static List<string> Strings(JsonElement e, string name) =>
		e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.Array ? [.. v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "")] : [];
}

/// <summary>Slice 484: the catalog's entry for the music pack (<c>kind: music</c>), found without the shared catalog parser, which skips kinds it does not know.</summary>
public sealed record MusicPackEntry(string Version, string Url, string Sha256, long SizeBytes)
{
	/// <summary>The music entry of a <c>packs.json</c> catalog; null when the catalog has none or is not readable.</summary>
	public static MusicPackEntry? Find(string catalogJson)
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
				if (e.ValueKind == JsonValueKind.Object && Text(e, "id") == MusicPackManifest.PackId && Text(e, "url").Length > 0 && Text(e, "sha256").Length > 0 && IsPlainVersion(Text(e, "version")))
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
