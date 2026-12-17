using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared;

namespace DinoReader;

/// <summary>
/// Slice 656c (decision 3): on iPhone a track goes through the platform's background transfer (<see cref="PackDownloadHost.BodyFetcher"/>, the background URLSession the voice packs use), so it
/// finishes with the app closed and a finished body is appended to the partial file at the next launch; elsewhere (Android, Windows) the plain HTTP fetcher runs under the keep-alive the queue holds.
/// </summary>
public sealed class PlatformMusicTrackFetcher(IMusicTrackFetcher http) : IMusicTrackFetcher
{
	public Task FetchTrackAsync(MusicListedTrack track, string partialPath, IProgress<long> bytesSoFar, CancellationToken cancel)
	{
		if (PackDownloadHost.BodyFetcher is not { } background)
		{
			return http.FetchTrackAsync(track, partialPath, bytesSoFar, cancel);
		}

		return FetchInBackgroundAsync(background, track, partialPath, bytesSoFar, cancel);
	}

	private static async Task FetchInBackgroundAsync(IPackBodyFetcher background, MusicListedTrack track, string partialPath, IProgress<long> bytesSoFar, CancellationToken cancel)
	{
		if (track.SizeBytes <= 0)
		{
			throw new InvalidDataException($"music track {track.Id} has no size");
		}

		long have = File.Exists(partialPath) ? new FileInfo(partialPath).Length : 0;
		if (have > track.SizeBytes)
		{
			File.Delete(partialPath);
			have = 0;
		}

		var info = new PackInfo(PackIdOf(track), [], PackKind.Voice, track.Sha256, track.SizeBytes, track.Sha256, string.Empty, track.Url);
		var progress = new Progress<double>(fraction => bytesSoFar.Report((long)(fraction * track.SizeBytes)));
		Directory.CreateDirectory(Path.GetDirectoryName(partialPath)!);
		await background.FetchAsync(info, partialPath, have, progress, cancel);
		long got = File.Exists(partialPath) ? new FileInfo(partialPath).Length : 0;
		if (got < track.SizeBytes)
		{
			throw new IOException($"The music track ended early ({got} of {track.SizeBytes} bytes); the partial file stays for a Range resume.");
		}
	}

	/// <summary>The id the platform transfer knows the track by.</summary>
	public static string PackIdOf(MusicListedTrack track) => $"{MusicPackManifest.PackId}-{track.Id}";
}
