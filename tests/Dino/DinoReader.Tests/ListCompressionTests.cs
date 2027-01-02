using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>
/// Slice 789 part E: only the list call asks for a compressed answer; every download keeps the plain client.
/// The local-server tests run the real <see cref="StoreListClient"/> (linked from the app) with the Windows settings, on any host.
/// StoreClient.cs is a MAUI file the test project cannot compile, so the wiring tests read it as text.
/// </summary>
public class ListCompressionTests
{
    private const string ListText = "{\"books\":[{\"id\":\"one\",\"title\":\"Pigs\"}]}";
    private static string Client => SourceText.Read("src/Dino/DinoReader.App/StoreClient.cs");

    [Fact]
    public async Task The_list_request_carries_gzip_and_brotli()
    {
        await using var server = new LoopbackServer(_ => Plain(ListText));
        using HttpClient list = StoreListClient.CreateCompressed();

        await list.GetStringAsync(server.Url, TestContext.Current.CancellationToken);

        string header = server.LastAcceptEncoding;
        Assert.Contains("gzip", header);
        Assert.Contains("br", header);
    }

    [Fact]
    public async Task A_gzip_answer_comes_back_as_the_list_text()
    {
        await using var server = new LoopbackServer(_ => Packed("gzip", ListText, s => new GZipStream(s, CompressionLevel.Optimal, true)));

        Assert.Equal(ListText, await ReadListAsync(server));
    }

    [Fact]
    public async Task A_brotli_answer_comes_back_as_the_list_text()
    {
        await using var server = new LoopbackServer(_ => Packed("br", ListText, s => new BrotliStream(s, CompressionLevel.Optimal, true)));

        Assert.Equal(ListText, await ReadListAsync(server));
    }

    [Fact]
    public async Task A_plain_answer_still_works()
    {
        await using var server = new LoopbackServer(_ => Plain(ListText));

        Assert.Equal(ListText, await ReadListAsync(server));
    }

    [Fact]
    public async Task A_small_answer_that_unpacks_above_the_cap_is_refused()
    {
        string huge = new('a', checked((int)KnownListing.MaxListBytes + 1));
        await using var server = new LoopbackServer(_ => Packed("gzip", huge, s => new GZipStream(s, CompressionLevel.Optimal, true)));

        IOException refused = await Assert.ThrowsAsync<IOException>(() => ReadListAsync(server));

        Assert.Equal(StoreListClient.TooLargeMessage, refused.Message);
        Assert.True(server.LastBodyBytes < 100_000, "the compressed body is small; only the unpacked text is over the cap");
    }

    [Fact]
    public async Task The_download_client_sends_no_accept_encoding()
    {
        await using var server = new LoopbackServer(_ => Plain(ListText));
        using HttpClient download = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

        await download.GetStringAsync(server.Url, TestContext.Current.CancellationToken);

        Assert.Equal("", server.LastAcceptEncoding);
    }

    [Fact]
    public void Windows_gets_its_own_client_and_the_other_platforms_keep_the_download_client()
    {
        using HttpClient download = new();

        Assert.Same(download, StoreListClient.For(false, download));
        using HttpClient own = StoreListClient.For(true, download);
        Assert.NotSame(download, own);
    }

    [Fact]
    public void The_download_client_never_decompresses()
    {
        Match http = Regex.Match(Client, @"static readonly HttpClient Http = [^\r\n]*");

        Assert.True(http.Success);
        Assert.DoesNotContain("AutomaticDecompression", http.Value);
    }

    [Fact]
    public void The_list_client_settings_live_in_one_place_with_the_download_clients_values()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/StoreListClient.cs");

        Assert.Contains("DecompressionMethods.GZip | System.Net.DecompressionMethods.Brotli", source);
        Assert.Contains("UseCookies = false", source);
        Assert.Contains("AllowAutoRedirect = false", source);
        Assert.Contains("Timeout = Timeout.InfiniteTimeSpan", source);
        Assert.Contains("StoreListClient.For(OperatingSystem.Is" + "Windows(), Http)", Client); // iPhone and Android keep the client that already asks and unpacks by itself
        Assert.DoesNotContain("AutomaticDecompression", Client);
    }

    [Fact]
    public void No_header_is_set_by_hand()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/StoreListClient.cs");

        foreach (string text in new[] { Client, source })
        {
            Assert.DoesNotContain("AcceptEncoding", text); // Android stops unpacking by itself when the app sets Accept-Encoding
            Assert.DoesNotContain("Accept-Encoding", text);
        }
    }

    [Fact]
    public void Only_the_list_call_uses_the_list_client()
    {
        string redirect = SourceText.Read("src/Dino/DinoReader.App/StoreClient.Redirect.cs");
        MatchCollection uses = Regex.Matches(Client + redirect, @"\bListHttp\b");

        Assert.Equal(3, uses.Count); // its declaration, and the two list calls of part D: a page of the books API and the one-time read of the old list
        Assert.Contains("RequestFor(address, withProof), timeout.Token, ListHttp)", redirect);
        Assert.Contains("RequestFor(ListPath, withProof), timeout.Token, ListHttp)", redirect);
        Assert.Matches(@"HttpClient\? client = null\)", Client); // every other call passes none and gets Http
    }

    private static async Task<string> ReadListAsync(LoopbackServer server)
    {
        using HttpClient list = StoreListClient.CreateCompressed();
        using HttpResponseMessage response = await list.GetAsync(server.Url, HttpCompletionOption.ResponseHeadersRead);
        await using Stream body = await response.Content.ReadAsStreamAsync();
        return await StoreListClient.ReadCappedTextAsync(response.Content.Headers.ContentLength, body, KnownListing.MaxListBytes, CancellationToken.None);
    }

    private static (string? Encoding, byte[] Body) Plain(string text) => (null, Encoding.UTF8.GetBytes(text));

    private static (string? Encoding, byte[] Body) Packed(string encoding, string text, Func<Stream, Stream> pack)
    {
        using var buffer = new MemoryStream();
        using (Stream packed = pack(buffer))
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            packed.Write(bytes, 0, bytes.Length);
        }

        return (encoding, buffer.ToArray());
    }

    /// <summary>A real HTTP/1.1 server on a loopback port, answering each request with one fixed body and closing; it records the request's Accept-Encoding.</summary>
    private sealed class LoopbackServer : IAsyncDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _loop;
        private readonly Func<string, (string? Encoding, byte[] Body)> _answer;

        public LoopbackServer(Func<string, (string? Encoding, byte[] Body)> answer)
        {
            _answer = answer;
            _listener.Start();
            _loop = Task.Run(AcceptLoopAsync);
        }

        public Uri Url => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/api/books");
        public string LastAcceptEncoding { get; private set; } = "";
        public int LastBodyBytes { get; private set; }

        private async Task AcceptLoopAsync()
        {
            try
            {
                while (!_stop.IsCancellationRequested)
                {
                    using TcpClient client = await _listener.AcceptTcpClientAsync(_stop.Token);
                    await ServeAsync(client);
                }
            }
            catch (Exception) when (_stop.IsCancellationRequested)
            {
                // the test ended and closed the listener
            }
        }

        private async Task ServeAsync(TcpClient client)
        {
            NetworkStream stream = client.GetStream();
            string head = await ReadHeadAsync(stream);
            Match accept = Regex.Match(head, @"^Accept-Encoding:[ \t]*(.*?)\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            LastAcceptEncoding = accept.Success ? accept.Groups[1].Value : "";

            (string? encoding, byte[] body) = _answer(head);
            LastBodyBytes = body.Length;
            string encodingLine = encoding is null ? "" : $"Content-Encoding: {encoding}\r\n";
            byte[] header = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\n{encodingLine}Content-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(header);
            await stream.WriteAsync(body);
            await stream.FlushAsync();
        }

        private static async Task<string> ReadHeadAsync(NetworkStream stream)
        {
            var text = new StringBuilder();
            byte[] one = new byte[1];
            while (!text.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal) && await stream.ReadAsync(one) == 1)
            {
                text.Append((char)one[0]);
            }

            return text.ToString();
        }

        public async ValueTask DisposeAsync()
        {
            _stop.Cancel();
            _listener.Stop();
            await _loop;
            _stop.Dispose();
        }
    }
}
