using System.Text.Json;

namespace DinoReader.Core;

/// <summary>Slice 619: a track the parent added from the phone. <paramref name="File"/> is the name of the app's own copy, inside the app's folder for them.</summary>
public sealed record OwnTrack(string Id, string Name, string File, int Seconds);

/// <summary>Slice 619: which music plays under a story.</summary>
public enum MusicChoice
{
	/// <summary>Dino's tracks and the parent's, in one list (the default).</summary>
	DinoAndMine,

	/// <summary>Only the parent's tracks; Dino's are hidden from the list.</summary>
	OnlyMine,
}

/// <summary>Slice 619: why a picked file was not added; nothing of it is kept.</summary>
public enum OwnMusicRefusal
{
	Full,
	WrongKind,
	TooBig,
	CantPlay,
}

/// <summary>Slice 619: the pure rules of the parent's own music: the limits, the ids, the row's name and the saved list.</summary>
public static class OwnMusic
{
	public const string IdPrefix = "own:";
	public const int MaxTracks = 5;
	public const int MaxMegabytes = 20;
	public const long MaxBytes = MaxMegabytes * 1024L * 1024L;

	/// <summary>The file endings that can be added (MP3, AAC in M4A, WAV).</summary>
	public static IReadOnlyList<string> Extensions { get; } = [".mp3", ".m4a", ".wav"];

	public static bool IsOwn(string id) => id.StartsWith(IdPrefix, StringComparison.Ordinal);

	/// <summary>A new track id. It holds no comma, so it can be saved in the playlist's comma-separated lists.</summary>
	public static string NewId() => IdPrefix + Guid.NewGuid().ToString("N");

	/// <summary>The row's name: the file name without its ending.</summary>
	public static string NameFrom(string fileName)
	{
		string name = Path.GetFileNameWithoutExtension(fileName).Trim();
		return name.Length == 0 ? fileName : name;
	}

	/// <summary>The accepted ending of a file name, in lower case; null when it is not one that can be added.</summary>
	public static string? ExtensionOf(string fileName) => Extensions.FirstOrDefault(extension => fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

	/// <summary>What can be refused before the file is read; null when it may be copied.</summary>
	public static OwnMusicRefusal? CheckNew(int ownCount, string fileName) =>
		ownCount >= MaxTracks ? OwnMusicRefusal.Full
		: ExtensionOf(fileName) is null ? OwnMusicRefusal.WrongKind
		: null;

	/// <summary>"Only mine" needs at least one own track: without one the choice is "Dino's and mine".</summary>
	public static MusicChoice Effective(MusicChoice saved, int ownCount) => ownCount == 0 ? MusicChoice.DinoAndMine : saved;

	public static string Encode(IReadOnlyList<OwnTrack> tracks) => JsonSerializer.Serialize(tracks);

	/// <summary>The saved list, newest first; empty for no value or a damaged one. A row that is not an own track, or whose file is not a plain name, is dropped.</summary>
	public static IReadOnlyList<OwnTrack> Decode(string? saved)
	{
		if (string.IsNullOrEmpty(saved))
		{
			return [];
		}

		try
		{
			return [.. (JsonSerializer.Deserialize<List<OwnTrack?>>(saved) ?? []).OfType<OwnTrack>().Where(IsValid)];
		}
		catch (JsonException)
		{
			// no-fallback: a damaged saved list reads as no own music; the copies are then cleaned up
			return [];
		}
	}

	private static bool IsValid(OwnTrack track) =>
		track.Id is not null && IsOwn(track.Id) && !track.Id.Contains(',')
		&& track.Name is not null
		&& !string.IsNullOrEmpty(track.File) && track.File.IndexOfAny(['/', '\\']) < 0 && track.File != "." && track.File != "..";
}
