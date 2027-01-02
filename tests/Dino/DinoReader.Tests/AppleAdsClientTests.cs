using System.Net;
using System.Text;
using System.Text.Json;
using DinoReader.Core;
using Xunit;

namespace DinoReader.Tests;

// Slice 756 part B: the iPhone asks our server (which asks Apple) whether the install came from an Apple ad. The call is a parameter, so nothing here touches a network.
public class AppleAdsClientTests
{
    private static readonly Uri Host = new("https://dinoreader.sirous.uk");

    private static AppleAdsClient ClientAnswering(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send, TimeSpan? limit = null) =>
        new(send, Host, limit ?? TimeSpan.FromSeconds(5));

    private static Task<HttpResponseMessage> Json(HttpStatusCode status, string body) =>
        Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

    [Theory]
    [InlineData("{\"source\":\"apple-ads\"}", "apple-ads")]
    [InlineData("{\"source\":\"organic\"}", "organic")]
    public async Task BothAnswersComeBackAsTheInstallCampaignWord(string body, string expected)
    {
        var client = ClientAnswering((_, _) => Json(HttpStatusCode.OK, body));

        Assert.Equal(expected, await client.AskAsync("token123"));
        Assert.True(InstallCampaign.IsValue(expected));
    }

    [Fact]
    public async Task TheTokenGoesToOurOwnRouteAsPlainTextAndNowhereElse()
    {
        HttpRequestMessage? seen = null;
        string? sentBody = null;
        var client = ClientAnswering(async (request, _) =>
        {
            seen = request;
            sentBody = await request.Content!.ReadAsStringAsync();
            return await Json(HttpStatusCode.OK, "{\"source\":\"organic\"}");
        });

        await client.AskAsync("token123");

        Assert.Equal(HttpMethod.Post, seen!.Method);
        Assert.Equal("https://dinoreader.sirous.uk/api/apple-ads-source", seen.RequestUri!.ToString());
        Assert.DoesNotContain("token123", seen.RequestUri.ToString());
        Assert.Equal("text/plain", seen.Content!.Headers.ContentType!.MediaType);
        Assert.Equal("token123", sentBody);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.RequestEntityTooLarge)]
    public async Task ARefusalIsNoAnswerSoTheReadIsTriedAgainAtALaterLaunch(HttpStatusCode status)
    {
        var client = ClientAnswering((_, _) => Json(status, "{\"source\":\"apple-ads\"}"));

        Assert.Null(await client.AskAsync("token123"));
    }

    [Fact]
    public async Task ASlowAnswerEndsAtTheTimeLimitWithNoAnswer()
    {
        var client = ClientAnswering(async (_, cancel) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }, TimeSpan.FromMilliseconds(50));

        Assert.Null(await client.AskAsync("token123"));
    }

    [Fact]
    public async Task ANetworkFailureIsNoAnswer()
    {
        var client = ClientAnswering((_, _) => throw new HttpRequestException("offline"));

        Assert.Null(await client.AskAsync("token123"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"source\":\"other\"}")]
    [InlineData("{\"source\":\"google-ads\"}")]
    [InlineData("{\"source\":true}")]
    [InlineData("[\"apple-ads\"]")]
    [InlineData("{\"attribution\":true}")]
    public void OnlyTheTwoWordsAreAnAnswer(string body) => Assert.Null(AppleAdsClient.Parse(body));

    [Fact]
    public void TheWorkerRouteAndTheAnswersMatchTheWorkerFile()
    {
        string worker = SourceText.Read("worker/apple-ads-source.ts");

        Assert.Contains($"APPLE_ADS_PATH = \"{AppleAdsClient.Path}\"", worker);
        Assert.Contains($"APPLE_ADS_ANSWERS = [\"{InstallCampaign.AppleAds}\", \"{InstallCampaign.Organic}\"]", worker);
    }

    [Theory]
    [InlineData("apple-ads")]
    [InlineData("organic")]
    public async Task OnIosTheSourceFillsInstallSourceAndStampsEveryLaterCount(string answer)
    {
        var store = new IosCampaignStore();
        var sent = new List<string>();
        var run = new InstallCampaignRun(store, new AnswerSource(answer));

        await run.RunAsync(true, value => { sent.Add(value); return true; });

        Assert.Equal([answer], sent);
        Assert.Equal(answer, run.Campaign);
        var count = new UsageEvent("app_opened", "none", "en", "none", false, "1.153.0", "ios", "2027-01-01", 1, InstallCampaign: run.Campaign);
        using JsonDocument json = JsonDocument.Parse(UsageBatch.ToJson([count]));
        Assert.Equal(answer, json.RootElement.GetProperty("events")[0].GetProperty("installCampaign").GetString());
    }

    [Theory]
    [InlineData(true, true, true, 0.5, 0.2, true)] // everything says yes: the token may be read
    [InlineData(false, true, true, 0.5, 0.2, false)] // the grown-up's switch is off
    [InlineData(true, false, true, 0.5, 0.2, false)] // no remote config held yet (the default has telemetry off)
    [InlineData(true, true, false, 0.5, 0.2, false)] // counts are off remotely
    [InlineData(true, true, true, 0.5, 0.7, false)] // the sample rate left this launch out
    public void TheTokenIsReadOnlyWhenCountsAreReallyOn(bool enabled, bool known, bool remote, double rate, double roll, bool expected) =>
        Assert.Equal(expected, InstallCampaignRun.MayRead(enabled, known, new TelemetryConfig(remote, rate), roll));

    [Fact]
    public void TheCounterAsksMayReadBeforeTheTokenIsRead() =>
        Assert.Contains("InstallCampaignRun.MayRead(Enabled, _config.HasCopy, _config.Current.Telemetry, _session.Roll)", SourceText.Read("src/Dino/DinoReader.App/UsageCounter.cs"));

    [Fact]
    public async Task WithCountsOffTheTokenIsNeverAskedFor()
    {
        var source = new AnswerSource("apple-ads");
        var run = new InstallCampaignRun(new IosCampaignStore(), source);

        await run.RunAsync(false, _ => throw new InvalidOperationException("sent with counts off"));

        Assert.Equal(0, source.Reads);
        Assert.Null(run.Campaign);
    }

    [Fact]
    public async Task ARefusedReadIsTriedAtTheNextLaunchThreeTimesThenUnavailable()
    {
        var store = new IosCampaignStore();
        var refusing = new AnswerSource(null);

        for (int launch = 0; launch < InstallCampaignRun.MaxReads; launch++)
        {
            await new InstallCampaignRun(store, refusing).RunAsync(true, _ => true);
        }

        Assert.Equal(InstallCampaignRun.MaxReads, refusing.Reads);
        Assert.Equal(InstallCampaign.Unavailable, store.Campaign);
    }

    private sealed class AnswerSource(string? answer) : IInstallSource
    {
        public int Reads { get; private set; }

        public Task<string?> ReadAsync()
        {
            Reads++;
            return Task.FromResult(answer);
        }
    }

    private sealed class IosCampaignStore : IInstallCampaignStore
    {
        public string? Campaign { get; private set; }

        public int FailedReads { get; private set; }

        public bool CampaignSent { get; private set; }

        public void SaveCampaign(string campaign) => Campaign = campaign;

        public void SaveFailedReads(int failed) => FailedReads = failed;

        public void SaveCampaignSent() => CampaignSent = true;
    }
}
