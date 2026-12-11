namespace DinoReader;

/// <summary>
/// Slice 484 item 5: downloads the music pack zip from the address its catalog entry names (a pinned GitHub release asset, which redirects to GitHub's CDN). <see cref="StoreAudioPackFetcher"/> is not
/// used: it accepts only the store Worker's own <c>/api/stories</c> paths and refuses any other address, so it failed this download with "The address is not one of the store's" before any request.
/// Only https is accepted; a 404 is <see cref="AudioPackNotFoundException"/>; a stall (no bytes for <see cref="StallTimeout"/>) ends the download. Plain .NET, so it is unit-testable.
/// </summary>
public sealed class MusicPackFetcher(HttpClient http) : IAudioPackFetcher
{
	private const int BufferBytes = 81920;
	private const long MaxBytes = 200L * 1024 * 1024;
	private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);

	public async Task FetchAsync(string url, string toPath, IProgress<long> bytesSoFar, CancellationToken cancel)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
		{
			throw new HttpRequestException($"The music pack address is not an https address: {url}");
		}

		using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		stall.CancelAfter(StallTimeout);
		using HttpResponseMessage response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, stall.Token);
		if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
		{
			throw new AudioPackNotFoundException(url);
		}

		response.EnsureSuccessStatusCode();
		if (response.Content.Headers.ContentLength > MaxBytes)
		{
			throw new InvalidDataException("The music pack is larger than the limit.");
		}

		await CopyAsync(response, toPath, bytesSoFar, stall);
	}

	private static async Task CopyAsync(HttpResponseMessage response, string toPath, IProgress<long> bytesSoFar, CancellationTokenSource stall)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(toPath)!);
		await using Stream body = await response.Content.ReadAsStreamAsync(stall.Token);
		await using FileStream file = File.Create(toPath);
		byte[] buffer = new byte[BufferBytes];
		long total = 0;
		int read;
		while ((read = await body.ReadAsync(buffer, stall.Token)) > 0)
		{
			total += read;
			if (total > MaxBytes)
			{
				throw new InvalidDataException("The music pack is larger than the limit.");
			}

			await file.WriteAsync(buffer.AsMemory(0, read), stall.Token);
			stall.CancelAfter(StallTimeout);
			bytesSoFar.Report(total);
		}
	}
}
