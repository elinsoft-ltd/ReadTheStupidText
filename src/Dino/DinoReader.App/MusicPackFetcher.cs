using System.Net;
using System.Net.Http.Headers;
using DinoReader.Core;

namespace DinoReader;

/// <summary>Slice 656c: fetches one music track into its <c>.partial</c> file, from where the file stopped (a Range request), and reports the bytes the file holds so far.</summary>
public interface IMusicTrackFetcher
{
	Task FetchTrackAsync(MusicListedTrack track, string partialPath, IProgress<long> bytesSoFar, CancellationToken cancel);
}

/// <summary>
/// Slice 484 item 5, reshaped by Slice 656c: downloads one music track from the address its track list names (a pinned GitHub release asset, which redirects to GitHub's CDN).
/// <see cref="StoreAudioPackFetcher"/> is not used: it accepts only the store Worker's own <c>/api/stories</c> paths. A track's <c>.partial</c> file is resumed with an HTTP Range request
/// (<c>Range: bytes=N-</c>, the same rule as the voice packs): a 206 appends, a 200 means the server ignored Range and the file starts again, a 416 (or a 206 from another offset) deletes the stale partial and
/// starts again from zero in the same call. Only https is accepted; a 404 is <see cref="AudioPackNotFoundException"/>; a stall (no bytes for <see cref="StallTimeout"/>) ends the download. Plain .NET,
/// so it is unit-testable.
/// </summary>
public sealed class MusicPackFetcher(HttpClient http, Action<string>? log = null) : IMusicTrackFetcher
{
	private const int BufferBytes = 81920;
	private const long MaxBytes = 100L * 1024 * 1024; // per track (Slice 656c: the 200 MB whole-pack cap becomes a per-track cap)
	private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);

	public async Task FetchTrackAsync(MusicListedTrack track, string partialPath, IProgress<long> bytesSoFar, CancellationToken cancel)
	{
		if (!Uri.TryCreate(track.Url, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			throw new HttpRequestException($"The music track address is not an https address: {track.Url}");
		}

		if (track.SizeBytes <= 0 || track.SizeBytes > MaxBytes)
		{
			throw new InvalidDataException("The music track has no valid size or is larger than the limit.");
		}

		long have = PartialLength(partialPath, track.SizeBytes);
		bytesSoFar.Report(have);
		if (have == track.SizeBytes)
		{
			return; // the whole body is already there (a finished background transfer); only the hash check is left
		}

		using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		stall.CancelAfter(StallTimeout);
		using var request = new HttpRequestMessage(HttpMethod.Get, uri);
		if (have > 0)
		{
			request.Headers.Range = new RangeHeaderValue(have, null);
			Trace($"range request {track.Id} from {have}");
		}

		bool copied;
		using (HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stall.Token))
		{
			copied = await CopyBodyAsync(response, track, partialPath, have, bytesSoFar, stall);
		}

		if (!copied)
		{
			await FetchTrackAsync(track, partialPath, bytesSoFar, cancel); // the stale partial is gone: one clean restart from zero in the same call, the first response already closed
		}
	}

	// False when the stale partial did not match the file (it is deleted); the caller starts again from zero.
	private static async Task<bool> CopyBodyAsync(HttpResponseMessage response, MusicListedTrack track, string partialPath, long have, IProgress<long> bytesSoFar, CancellationTokenSource stall)
	{
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			throw new AudioPackNotFoundException(track.Url);
		}

		if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
		{
			if (have == 0)
			{
				throw new IOException("The server refused a request that had no range.");
			}

			File.Delete(partialPath); // the stale partial no longer matches the file
			return false;
		}

		response.EnsureSuccessStatusCode();
		bool resumed = response.StatusCode == HttpStatusCode.PartialContent && have > 0;
		if (resumed && response.Content.Headers.ContentRange?.From is { } from && from != have)
		{
			File.Delete(partialPath);
			return false;
		}

		long total = resumed ? have : 0; // a 200 means the server sent the whole body: the file starts again
		Directory.CreateDirectory(Path.GetDirectoryName(partialPath)!);
		await using Stream body = await response.Content.ReadAsStreamAsync(stall.Token);
		await using var file = new FileStream(partialPath, resumed ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, BufferBytes, useAsync: true);
		byte[] buffer = new byte[BufferBytes];
		int read;
		while ((read = await body.ReadAsync(buffer, stall.Token)) > 0)
		{
			total += read;
			if (total > MaxBytes)
			{
				throw new InvalidDataException("The music track is larger than the limit.");
			}

			await file.WriteAsync(buffer.AsMemory(0, read), stall.Token);
			stall.CancelAfter(StallTimeout);
			bytesSoFar.Report(total);
		}

		if (total < track.SizeBytes)
		{
			throw new IOException($"The music track ended early ({total} of {track.SizeBytes} bytes); the partial file stays for a Range resume."); // not hashed: a hash miss would delete the partial
		}

		return true;
	}

	// A partial longer than the whole file can only be wrong: it is deleted and the track starts again.
	private static long PartialLength(string path, long expected)
	{
		if (!File.Exists(path))
		{
			return 0;
		}

		long length = new FileInfo(path).Length;
		if (length > expected)
		{
			File.Delete(path);
			return 0;
		}

		return length;
	}

	private void Trace(string message) => log?.Invoke($"music download: {message}");
}
