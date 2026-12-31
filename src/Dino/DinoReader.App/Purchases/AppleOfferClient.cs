using System.Net;
using DinoReader.Core;
using Sirous.Reading.Application.Reading;
using Sirous.Reading.Mobile.Shared.Usage;

namespace DinoReader;

/// <summary>
/// Slice 775 part B4: <c>GET /api/stories/apple-prices?country=GBR</c>. The only thing sent is the store country StoreKit named (three letters, no id, no account); the answer is the offers of that country, which the
/// three-way check (<see cref="AppleOffers"/>) judges against StoreKit's price. No answer (offline, a refusal, a bad body, over the time) is null: StoreKit's price shows alone. Never throws, never waited for by a price read.
/// </summary>
public static class AppleOfferClient
{
    private const string Path = "/api/stories/apple-prices";
    private const int MaxBodyBytes = 262_144;
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

    /// <summary>The offers the app keeps and judges prices against; a changed answer re-reads the store, which then applies them to StoreKit's current prices.</summary>
    public static AppleOfferFeed Feed { get; } = new(AskAsync, () => DateTimeOffset.UtcNow, PurchaseUpdates.Raise);

    /// <summary>The offers of one store country (<paramref name="country"/> is StoreKit's three letters); null when there was no usable answer.</summary>
    public static async Task<IReadOnlyList<AppleOffer>?> AskAsync(string country, CancellationToken cancel)
    {
        if (country.Length != 3 || !country.All(char.IsAsciiLetter))
        {
            return null;
        }

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(AppleOfferFeed.Timeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(StoreClient.BaseAddress), $"{Path}?country={country.ToUpperInvariant()}"));
            StoreClient.Label.Apply(request); // Slice 786 F
            using var response = new GuardedResponse(await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token));
            if (response.Message.StatusCode != HttpStatusCode.OK)
            {
                return null;
            }

            byte[] body = await CappedBodyReader.ReadAsync(response, AppleOfferFeed.Timeout, MaxBodyBytes, limit.Token);
            return AppleOffers.Parse(System.Text.Encoding.UTF8.GetString(body));
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or TimeoutException)
        {
            // no-fallback: no answer means StoreKit's price shows alone; the offer is a bonus, never the price
            return null;
        }
    }
}
