using System.Net;

namespace DinoReader.Tests;

/// <summary>Slice 484 item 5: the music pack comes from a GitHub release address, not the store Worker, so it needs its own fetcher.</summary>
public sealed class MusicPackFetcherTests : IDisposable
{
	private const string PackUrl = "https://github.com/elinsoft-ltd/ReadTheStupidText/releases/download/packs-12/dino-music-1.zip";
	private readonly string _root = Path.Combine(Path.GetTempPath(), "music-fetcher-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	private sealed class StubHandler(HttpStatusCode status, byte[] body) : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
			Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(body) });
	}

	private static MusicPackFetcher Fetcher(HttpStatusCode status, byte[] body) => new(new HttpClient(new StubHandler(status, body)));

	[Fact]
	public async Task A_release_address_outside_the_store_is_downloaded_to_the_file()
	{
		string to = Path.Combine(_root, "pack.part");
		await Fetcher(HttpStatusCode.OK, [1, 2, 3]).FetchAsync(PackUrl, to, new Progress<long>(), TestContext.Current.CancellationToken);

		Assert.Equal(new byte[] { 1, 2, 3 }, await File.ReadAllBytesAsync(to, TestContext.Current.CancellationToken));
	}

	[Fact]
	public async Task A_404_is_a_not_found_pack()
	{
		await Assert.ThrowsAsync<AudioPackNotFoundException>(() => Fetcher(HttpStatusCode.NotFound, []).FetchAsync(PackUrl, Path.Combine(_root, "x"), new Progress<long>(), TestContext.Current.CancellationToken));
	}

	[Fact]
	public async Task A_plain_http_address_is_refused()
	{
		await Assert.ThrowsAsync<HttpRequestException>(() => Fetcher(HttpStatusCode.OK, [1]).FetchAsync("http://github.com/x.zip", Path.Combine(_root, "x"), new Progress<long>(), TestContext.Current.CancellationToken));
	}
}
