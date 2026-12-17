using System.Net;
using System.Net.Http.Headers;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 656c C1: one music track downloads from its own release address, from where its .partial file stopped (a Range request); a 206 appends, a 200 starts again.</summary>
public sealed class MusicPackFetcherTests : IDisposable
{
	private const string TrackUrl = "https://github.com/elinsoft-ltd/ReadTheStupidText/releases/download/packs-14/dino-music-dunes-abcdef01.m4a";
	private static readonly byte[] Body = [.. Enumerable.Range(0, 200).Select(i => (byte)i)];
	private readonly string _root = Path.Combine(Path.GetTempPath(), "music-fetcher-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
	{
		public List<RangeHeaderValue?> Ranges { get; } = [];

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Ranges.Add(request.Headers.Range);
			return Task.FromResult(answer(request));
		}
	}

	private sealed class Collect : IProgress<long>
	{
		public List<long> Reports { get; } = [];

		public void Report(long value) => Reports.Add(value);
	}

	private static MusicListedTrack Track(string url = TrackUrl, long size = 200) => new("dunes", "Dunes", "A", "dino-music-dunes-abcdef01.m4a", 200, "aa", size, 1, url);

	// The server honours Range: 206 with the rest of the body, as a CDN does.
	private static HttpResponseMessage Honour(HttpRequestMessage request)
	{
		long from = request.Headers.Range?.Ranges.First().From ?? 0;
		var response = new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new ByteArrayContent(Body[(int)from..]) };
		if (from > 0)
		{
			response.Content.Headers.ContentRange = new ContentRangeHeaderValue(from, Body.Length - 1, Body.Length);
		}

		return response;
	}

	private string Partial => Path.Combine(_root, "dino-music-dunes-abcdef01.m4a.partial");

	[Fact]
	public async Task A_fresh_track_is_downloaded_with_no_range_header()
	{
		var handler = new StubHandler(Honour);
		var progress = new Collect();

		await new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, progress, TestContext.Current.CancellationToken);

		Assert.Equal(Body, await File.ReadAllBytesAsync(Partial, TestContext.Current.CancellationToken));
		Assert.Null(Assert.Single(handler.Ranges));
		Assert.Equal(200, progress.Reports.Last());
	}

	[Fact]
	public async Task A_clean_short_stream_keeps_the_partial_and_the_next_call_resumes_with_Range()
	{
		var handler = new StubHandler(request => request.Headers.Range is null
			? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Body[..120]) } // the connection ended cleanly early
			: Honour(request));
		var fetcher = new MusicPackFetcher(new HttpClient(handler));

		await Assert.ThrowsAsync<IOException>(() => fetcher.FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken));

		Assert.Equal(120, new FileInfo(Partial).Length);
		await fetcher.FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken);
		Assert.Equal(Body, await File.ReadAllBytesAsync(Partial, TestContext.Current.CancellationToken));
		Assert.Equal(120, handler.Ranges.Last()!.Ranges.Single().From);
	}

	[Fact]
	public async Task A_partial_file_resumes_with_one_range_request_and_the_206_is_appended()
	{
		Directory.CreateDirectory(_root);
		await File.WriteAllBytesAsync(Partial, Body[..80], TestContext.Current.CancellationToken);
		var handler = new StubHandler(Honour);

		await new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken);

		Assert.Equal(Body, await File.ReadAllBytesAsync(Partial, TestContext.Current.CancellationToken));
		RangeHeaderValue range = Assert.Single(handler.Ranges)!;
		Assert.Equal(80, range.Ranges.Single().From);
		Assert.Null(range.Ranges.Single().To);
	}

	[Fact]
	public async Task A_server_that_ignores_range_and_answers_200_starts_the_file_again()
	{
		Directory.CreateDirectory(_root);
		await File.WriteAllBytesAsync(Partial, Body[..80], TestContext.Current.CancellationToken);
		var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Body) });

		await new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken);

		Assert.Equal(Body, await File.ReadAllBytesAsync(Partial, TestContext.Current.CancellationToken)); // not 80 old bytes + 200 new ones
	}

	[Fact]
	public async Task A_416_deletes_the_stale_partial_and_starts_again_from_zero_in_the_same_call()
	{
		Directory.CreateDirectory(_root);
		await File.WriteAllBytesAsync(Partial, Body[..80], TestContext.Current.CancellationToken);
		var handler = new StubHandler(request => request.Headers.Range is null
			? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Body) }
			: new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable));

		await new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken);

		Assert.Equal(Body, await File.ReadAllBytesAsync(Partial, TestContext.Current.CancellationToken));
		Assert.Equal(2, handler.Ranges.Count);
	}

	[Fact]
	public async Task A_206_from_another_offset_than_the_partial_holds_is_refused()
	{
		Directory.CreateDirectory(_root);
		await File.WriteAllBytesAsync(Partial, Body[..80], TestContext.Current.CancellationToken);
		var handler = new StubHandler(request =>
		{
			if (request.Headers.Range is null)
			{
				return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Body) };
			}

			var response = new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = new ByteArrayContent(Body[100..]) };
			response.Content.Headers.ContentRange = new ContentRangeHeaderValue(100, 199, 200);
			return response;
		});

		await new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken);

		Assert.Equal(Body, await File.ReadAllBytesAsync(Partial, TestContext.Current.CancellationToken)); // refused, then restarted clean
	}

	[Fact]
	public async Task A_partial_that_already_holds_the_whole_track_sends_no_request()
	{
		Directory.CreateDirectory(_root);
		await File.WriteAllBytesAsync(Partial, Body, TestContext.Current.CancellationToken); // a finished background transfer
		var handler = new StubHandler(Honour);

		await new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken);

		Assert.Empty(handler.Ranges);
	}

	[Fact]
	public async Task A_listed_size_of_zero_is_refused_not_treated_as_already_downloaded()
	{
		var handler = new StubHandler(Honour);

		await Assert.ThrowsAsync<InvalidDataException>(() => new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(size: 0), Partial, new Collect(), TestContext.Current.CancellationToken));
	}

	[Fact]
	public async Task A_404_is_reported_as_not_found()
	{
		var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

		await Assert.ThrowsAsync<AudioPackNotFoundException>(() => new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(), Partial, new Collect(), TestContext.Current.CancellationToken));
	}

	[Theory]
	[InlineData("http://github.com/x/dino-music-dunes.m4a")]
	[InlineData("file:///etc/passwd")]
	[InlineData("not a url")]
	public async Task Only_an_https_address_is_downloaded(string url)
	{
		var handler = new StubHandler(Honour);

		await Assert.ThrowsAsync<HttpRequestException>(() => new MusicPackFetcher(new HttpClient(handler)).FetchTrackAsync(Track(url), Partial, new Collect(), TestContext.Current.CancellationToken));

		Assert.Empty(handler.Ranges);
	}
}
