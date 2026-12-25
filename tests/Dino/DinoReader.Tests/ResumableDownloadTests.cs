using DinoReader.BookBuilder;
using System.Net;
using System.Net.Http.Headers;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;

namespace DinoReader.Tests;

/// <summary>Slice 739 B1/B2/B5: a fetch carries on from the bytes on disk, against a fake server that answers each way.</summary>
public sealed class ResumableDownloadTests : IDisposable
{
    private const string Tag = "\"v1\"";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "rtst-resume-" + Guid.NewGuid().ToString("N"));
    private readonly byte[] _content = Enumerable.Range(0, 5000).Select(i => (byte)(i % 251)).ToArray();

    public ResumableDownloadTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, true);

    private string Part(string name = "book-v1-standard.part") => Path.Combine(_folder, name);

    /// <summary>How the fake server answers a request: the status, the ETag it sends and the bytes it delivers before the connection drops (null: all of them).</summary>
    private sealed class Server
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        public Func<HttpRequestMessage, HttpResponseMessage>? Answer { get; set; }
    }

    private HttpResponseMessage Whole(string? etag = Tag, int? dropAfter = null, long? lie = null)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new DroppingStream(_content, dropAfter)) };
        response.Content.Headers.ContentLength = lie ?? _content.Length;
        if (etag is not null)
        {
            response.Headers.ETag = EntityTagHeaderValue.Parse(etag);
        }

        return response;
    }

    private HttpResponseMessage Partial(long from, string? etag = Tag, long? total = null, int? dropAfter = null)
    {
        byte[] rest = _content[(int)from..];
        var response = new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = new StreamContent(new DroppingStream(rest, dropAfter)) };
        response.Content.Headers.ContentRange = new ContentRangeHeaderValue(from, _content.Length - 1, total ?? _content.Length);
        response.Content.Headers.ContentLength = rest.Length;
        if (etag is not null)
        {
            response.Headers.ETag = EntityTagHeaderValue.Parse(etag);
        }

        return response;
    }

    private ResumeFetch FetchFor(Server server, string part, ResumeTally tally, List<long>? seen = null, Func<string, bool, Stream>? open = null) => new()
    {
        Send = (decorate, token) => StallGuardedRead.SendAsync(
            new HttpClient(new Handler(server)),
            () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, "https://dino.test/book");
                decorate(request);
                return request;
            },
            TimeSpan.FromSeconds(5),
            token),
        EnsureSuccess = (response, _) => Task.FromResult(response.Message.EnsureSuccessStatusCode()),
        PartPath = part,
        Cap = 1_000_000,
        BufferBytes = 512,
        OnBytes = (done, _) => seen?.Add(done),
        Tally = tally,
        OpenPart = open ?? ((path, append) => new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write)),
    };

    private sealed class Handler(Server server) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            server.Requests.Add(request);
            return Task.FromResult(server.Answer!(request));
        }
    }

    /// <summary>A body that delivers its bytes and then, when asked, throws as a dropped connection does.</summary>
    private sealed class DroppingStream(byte[] data, int? dropAfter) : Stream
    {
        private int _position;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            int limit = dropAfter ?? data.Length;
            if (_position >= limit)
            {
                return dropAfter is null ? 0 : throw new IOException("The connection dropped.");
            }

            int count = Math.Min(Math.Min(buffer.Length, limit - _position), data.Length - _position);
            data.AsMemory(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => data.Length;

        public override long Position { get => _position; set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static string? RangeOf(HttpRequestMessage request) => request.Headers.Range?.ToString();

    // The first attempt drops after 2000 bytes: the part and its sidecar stay.
    private async Task<(Server Server, string Part)> DroppedAsync(string name = "book-v1-standard.part")
    {
        var server = new Server { Answer = _ => Whole(dropAfter: 2000) };
        string part = Part(name);
        await Assert.ThrowsAsync<IOException>(() => ResumableDownload.FetchAsync(FetchFor(server, part, new ResumeTally()), TestContext.Current.CancellationToken));
        return (server, part);
    }

    [Fact]
    public async Task A_whole_download_leaves_the_file_and_no_sidecar_and_reports_nothing()
    {
        var server = new Server { Answer = _ => Whole() };
        var reported = new List<ResumeOutcome>();
        var tally = new ResumeTally(reported.Add);

        await ResumeRetry.RunAsync(() => ResumableDownload.FetchAsync(FetchFor(server, Part(), tally), TestContext.Current.CancellationToken), _ => false, (_, _) => Task.CompletedTask, _ => new TaskCompletionSource().Task, tally, TestContext.Current.CancellationToken);

        Assert.Equal(_content, await File.ReadAllBytesAsync(Part(), TestContext.Current.CancellationToken));
        Assert.False(File.Exists(ResumableDownload.MetaPathOf(Part())));
        Assert.Empty(reported);
        Assert.Null(RangeOf(server.Requests[0]));
    }

    [Fact]
    public async Task A_drop_keeps_the_part_and_the_next_try_asks_for_the_rest_with_the_etag_and_a_206_appends()
    {
        (Server server, string part) = await DroppedAsync();
        Assert.True(File.Exists(ResumableDownload.MetaPathOf(part)));
        long onDisk = new FileInfo(part).Length;
        Assert.InRange(onDisk, 1, 2000);

        var seen = new List<long>();
        var tally = new ResumeTally();
        server.Answer = request => Partial(request.Headers.Range!.Ranges.First().From!.Value);
        await ResumableDownload.FetchAsync(FetchFor(server, part, tally, seen), TestContext.Current.CancellationToken);

        HttpRequestMessage resumed = server.Requests[^1];
        Assert.Equal($"bytes={onDisk}-", RangeOf(resumed));
        Assert.Equal(Tag, resumed.Headers.IfRange!.EntityTag!.Tag);
        Assert.Equal(_content, await File.ReadAllBytesAsync(part, TestContext.Current.CancellationToken));
        Assert.True(tally.Resumed);
        Assert.True(seen.All(done => done > onDisk), "the bar never goes back: every report counts the bytes already on disk");
        Assert.False(File.Exists(ResumableDownload.MetaPathOf(part)));
    }

    [Fact]
    public async Task The_app_restarting_carries_on_from_a_part_and_sidecar_it_finds_on_disk()
    {
        string part = Part();
        await File.WriteAllBytesAsync(part, _content[..1234], TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(ResumableDownload.MetaPathOf(part), System.Text.Json.JsonSerializer.Serialize(new PartMeta(Tag, _content.Length)), TestContext.Current.CancellationToken);
        var server = new Server { Answer = request => Partial(request.Headers.Range!.Ranges.First().From!.Value) };

        await ResumableDownload.FetchAsync(FetchFor(server, part, new ResumeTally()), TestContext.Current.CancellationToken);

        Assert.Equal("bytes=1234-", RangeOf(server.Requests.Single()));
        Assert.Equal(_content, await File.ReadAllBytesAsync(part, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_200_to_a_range_request_starts_again_from_zero()
    {
        (Server server, string part) = await DroppedAsync();
        var tally = new ResumeTally();
        server.Answer = _ => Whole();

        await ResumableDownload.FetchAsync(FetchFor(server, part, tally), TestContext.Current.CancellationToken);

        Assert.Equal(_content, await File.ReadAllBytesAsync(part, TestContext.Current.CancellationToken));
        Assert.True(tally.Restarted);
        Assert.False(tally.Resumed);
    }

    [Fact]
    public async Task A_416_deletes_the_part_and_asks_again_without_a_range()
    {
        (Server server, string part) = await DroppedAsync();
        var tally = new ResumeTally();
        server.Answer = request => request.Headers.Range is null ? Whole() : new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable);

        await ResumableDownload.FetchAsync(FetchFor(server, part, tally), TestContext.Current.CancellationToken);

        Assert.Equal(_content, await File.ReadAllBytesAsync(part, TestContext.Current.CancellationToken));
        Assert.Null(RangeOf(server.Requests[^1]));
        Assert.Equal(3, server.Requests.Count);
        Assert.True(tally.Restarted);
    }

    [Fact]
    public async Task A_206_of_another_etag_or_another_total_is_never_used()
    {
        foreach ((string? etag, long? total) in new (string?, long?)[] { ("\"v2\"", null), (Tag, 9999) })
        {
            (Server server, string part) = await DroppedAsync($"x-{etag}-{total}.part".Replace("\"", string.Empty));
            var tally = new ResumeTally();
            server.Answer = request => request.Headers.Range is null ? Whole() : Partial(request.Headers.Range.Ranges.First().From!.Value, etag, total);

            await ResumableDownload.FetchAsync(FetchFor(server, part, tally), TestContext.Current.CancellationToken);

            Assert.Equal(_content, await File.ReadAllBytesAsync(part, TestContext.Current.CancellationToken));
            Assert.True(tally.Restarted);
            Assert.False(tally.Resumed);
        }
    }

    [Fact]
    public async Task A_part_of_the_wrong_length_is_deleted_and_the_next_try_starts_clean()
    {
        var server = new Server { Answer = _ => Whole(lie: _content.Length + 100) };
        string part = Part();

        await Assert.ThrowsAsync<ResumeLengthException>(() => ResumableDownload.FetchAsync(FetchFor(server, part, new ResumeTally()), TestContext.Current.CancellationToken));

        Assert.False(File.Exists(part));
        Assert.False(File.Exists(ResumableDownload.MetaPathOf(part)));
        Assert.True(ResumeRetry.IsDrop(new ResumeLengthException(1, 2), false));
    }

    [Fact]
    public async Task Without_a_strong_etag_nothing_is_kept_to_resume_and_the_next_try_starts_clean()
    {
        var server = new Server { Answer = _ => Whole(etag: "W/\"weak\"", dropAfter: 2000) };
        string part = Part();
        await Assert.ThrowsAsync<IOException>(() => ResumableDownload.FetchAsync(FetchFor(server, part, new ResumeTally()), TestContext.Current.CancellationToken));
        Assert.False(File.Exists(ResumableDownload.MetaPathOf(part)));

        server.Answer = _ => Whole();
        await ResumableDownload.FetchAsync(FetchFor(server, part, new ResumeTally()), TestContext.Current.CancellationToken);

        Assert.Null(RangeOf(server.Requests[^1]));
        Assert.Equal(_content, await File.ReadAllBytesAsync(part, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_part_of_another_picture_size_is_never_read_as_the_quick_packages_bytes()
    {
        (Server server, string standard) = await DroppedAsync(PartFiles.BookPart("book", 1, PictureSize.Standard));
        string quick = Part(PartFiles.BookPart("book", 1, PictureSize.Quick));
        Assert.NotEqual(standard, quick);

        // The slow-link switch drops the standard part, then fetches the quick package into its own part name from zero.
        ResumableDownload.DeletePart(standard);
        server.Answer = _ => Whole();
        await ResumableDownload.FetchAsync(FetchFor(server, quick, new ResumeTally()), TestContext.Current.CancellationToken);

        Assert.False(File.Exists(standard));
        Assert.Null(RangeOf(server.Requests[^1]));
        Assert.Equal(_content, await File.ReadAllBytesAsync(quick, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_refusal_is_not_handled_here_and_leaves_no_part()
    {
        var server = new Server { Answer = _ => new HttpResponseMessage(HttpStatusCode.PaymentRequired) };

        HttpRequestException refused = await Assert.ThrowsAsync<HttpRequestException>(() => ResumableDownload.FetchAsync(FetchFor(server, Part(), new ResumeTally()), TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.PaymentRequired, refused.StatusCode);
        Assert.False(File.Exists(Part()));
    }

    [Fact]
    public async Task A_200_never_leaves_the_old_bytes_beside_the_new_etag_when_the_open_fails()
    {
        (Server server, string part) = await DroppedAsync();
        server.Answer = _ => Whole("\"v2\"");

        await Assert.ThrowsAsync<IOException>(() => ResumableDownload.FetchAsync(FetchFor(server, part, new ResumeTally(), open: (_, _) => throw new IOException("disk")), TestContext.Current.CancellationToken));

        Assert.False(File.Exists(part), "the old bytes are gone before the new sidecar can exist");
    }

    [Fact]
    public void The_start_sweep_keeps_a_usable_part_and_deletes_the_rest_but_never_a_running_book()
    {
        string Make(string name, int bytes = 10, int ageDays = 0, bool sidecar = true)
        {
            string path = Part(name);
            File.WriteAllBytes(path, new byte[bytes]);
            if (sidecar)
            {
                File.WriteAllText(ResumableDownload.MetaPathOf(path), "{}");
            }

            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-ageDays));
            return path;
        }

        string usable = Make("good-v2-standard.part");
        string old = Make("oldbook-v2-standard.part", ageDays: 8);
        string otherVersion = Make("verbook-v1-standard.part");
        string noSidecar = Make("nosidecar-v2-standard.part", sidecar: false);
        string running = Make("running-v2-standard.part", ageDays: 30, sidecar: false);
        string randomName = Make("5f3a9c0e11.part");

        int removed = PartFiles.SweepBookFolder(_folder, id => id == "verbook" ? 2 : 2, id => id == "running", DateTime.UtcNow);

        Assert.True(File.Exists(usable));
        Assert.True(File.Exists(running));
        Assert.False(File.Exists(old));
        Assert.False(File.Exists(otherVersion));
        Assert.False(File.Exists(noSidecar));
        Assert.False(File.Exists(randomName));
        Assert.False(File.Exists(ResumableDownload.MetaPathOf(old)));
        Assert.Equal(4, removed);
    }

    [Fact]
    public void A_sidecar_with_no_part_is_swept()
    {
        string meta = ResumableDownload.MetaPathOf(Part("lonely-v1-standard.part"));
        File.WriteAllText(meta, "{}");

        PartFiles.SweepBookFolder(_folder, _ => null, _ => false, DateTime.UtcNow);

        Assert.False(File.Exists(meta));
    }

    [Fact]
    public void The_network_wait_shows_no_store_state_and_the_app_sweeps_the_book_folder_at_start()
    {
        string app = Path.Combine(StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App");
        string client = File.ReadAllText(Path.Combine(app, "StoreClient.cs"));
        string resumeCall = client[client.IndexOf("private static Task FetchResumableAsync", StringComparison.Ordinal)..];
        resumeCall = resumeCall[..resumeCall.IndexOf("private static HttpRequestMessage DecoratedRequest", StringComparison.Ordinal)];

        Assert.DoesNotContain("waitingForStore", resumeCall);
        Assert.DoesNotContain("Waiting", resumeCall);
        Assert.Contains("SweepDownloadParts", File.ReadAllText(Path.Combine(app, "App.xaml.cs")));
    }
}
