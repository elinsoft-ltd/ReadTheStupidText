using System.Net;
using System.Text.Json;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader;

/// <summary>What the Worker answered about the subscription: its state (<see cref="SubscriptionAccess.WorkerStates"/>) and the end of the paid, trial or grace period.</summary>
public sealed record WorkerSubscription(string State, DateTimeOffset? ExpiresAt);

/// <summary>Where the app gets the subscription's real end date on iOS and Android (Slice 384): the Worker, which asks Apple or Google. A seam so the tests and the Debug fake store do not call the network.</summary>
public interface ISubscriptionEnd
{
    /// <summary>Asks about the subscription whose proof header is <paramref name="proofHeader"/>; null when there is no answer (offline, a refusal, an error). Never throws.</summary>
    Task<WorkerSubscription?> AskAsync(string proofHeader, CancellationToken cancel);

    /// <summary>Slice 502: asks the Worker whether the store says the purchase behind <paramref name="proofHeader"/> (a book or a plan) was a test one (Play license tester); no answer (with whether asking again could help) otherwise. Never throws.</summary>
    Task<TestCheckAsk> AskTestAsync(string proofHeader, CancellationToken cancel) => Task.FromResult(new TestCheckAsk(null, false));
}

/// <summary>
/// <c>GET /api/stories/subscription</c> with the same <c>X-Purchase-Proof</c> header a paid book's files carry (Slice 384). A reply that is not 200 with a readable body is no answer: the caller keeps its record, it never
/// treats silence as an expired subscription. Runs in the background; the shelf never waits for it.
/// </summary>
public sealed class SubscriptionEndClient : ISubscriptionEnd
{
    private const string Path = "/api/stories/subscription";
    private const string TestPath = "/api/stories/purchase-test";
    private const int MaxBodyBytes = 4096;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

    public async Task<WorkerSubscription?> AskAsync(string proofHeader, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Timeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(StoreClient.BaseAddress), Path));
            request.Headers.TryAddWithoutValidation(PurchaseProofs.HeaderName, proofHeader);
            StoreClient.Label.Apply(request); // Slice 786 F
            using var response = new GuardedResponse(await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token));
            return response.Message.StatusCode == HttpStatusCode.OK ? Parse(await CappedBodyReader.ReadAsync(response, Timeout, MaxBodyBytes, limit.Token)) : null; // Slice 472: through the guard (Slice 400)
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException or TimeoutException)
        {
            // no-fallback: no answer keeps the held record; BookPurchases reports one store fallback when the device was online
            return null;
        }
    }

    /// <summary><c>GET /api/stories/purchase-test</c> (Slice 502): <c>{ "test": true | false }</c>; a reply that is not 200 with that body is no answer (null), which the caller counts as unverified.</summary>
    public async Task<TestCheckAsk> AskTestAsync(string proofHeader, CancellationToken cancel)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(Timeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(StoreClient.BaseAddress), TestPath));
            request.Headers.TryAddWithoutValidation(PurchaseProofs.HeaderName, proofHeader);
            StoreClient.Label.Apply(request); // Slice 786 F
            using var response = new GuardedResponse(await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token));
            int status = (int)response.Message.StatusCode;
            bool? test = status == (int)HttpStatusCode.OK ? ParseTest(await CappedBodyReader.ReadAsync(response, Timeout, MaxBodyBytes, limit.Token)) : null;
            return test is { } answer ? TestCheckAsk.Answered(answer) : TestCheckAsk.NoAnswer(status);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or IOException or TimeoutException)
        {
            // no-fallback: no answer means the buy is counted as unverified (beta data), never as a sale; no status came, so a second try may help
            return TestCheckAsk.NoAnswer(null);
        }
    }

    /// <summary>Reads <c>{ "test": true | false }</c>; null for anything else.</summary>
    internal static bool? ParseTest(byte[] body)
    {
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement root = document.RootElement;
        return root.ValueKind == JsonValueKind.Object && root.TryGetProperty("test", out JsonElement test) && test.ValueKind is JsonValueKind.True or JsonValueKind.False ? test.GetBoolean() : null;
    }

    /// <summary>Reads <c>{ "state": "...", "expiresAt": "ISO time" | null }</c>; null for anything else.</summary>
    internal static WorkerSubscription? Parse(byte[] body)
    {
        using JsonDocument document = JsonDocument.Parse(body);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("state", out JsonElement state) || state.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        DateTimeOffset? ends = root.TryGetProperty("expiresAt", out JsonElement at) && at.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(at.GetString(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out DateTimeOffset parsed) ? parsed : null;
        return new WorkerSubscription(state.GetString() ?? string.Empty, ends);
    }
}
