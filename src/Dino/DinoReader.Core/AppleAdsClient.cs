using System.Text;
using System.Text.Json;

namespace DinoReader.Core;

/// <summary>
/// Slice 756 part B: sends the one-day AdServices token to our own server (<see cref="Path"/>) and turns the answer into <see cref="InstallCampaign.AppleAds"/>,
/// <see cref="InstallCampaign.Organic"/> or null (any other answer: the app asks again at a later launch). The token and the answer are never stored, logged or sent anywhere else.
/// The HTTP call is a parameter, so a test runs it with no network; the iPhone side (getting the token) is <c>Platforms/iOS/AppleAdsSource.cs</c>.
/// </summary>
public sealed class AppleAdsClient(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send, Uri address, TimeSpan limit)
{
	/// <summary>The route of <c>worker/apple-ads-source.ts</c>.</summary>
	public const string Path = "/api/apple-ads-source";

	/// <summary>The server retries Apple for up to about 10 seconds, so the app waits longer than that before giving up.</summary>
	public static readonly TimeSpan DefaultLimit = TimeSpan.FromSeconds(25);

	private const string SourceField = "source";

	/// <summary>Asks once. Returns null for a slow answer, a refusal, a non-200 status or a body that is not exactly one of the two words; never throws for those.</summary>
	public async Task<string?> AskAsync(string token)
	{
		using var cancel = new CancellationTokenSource(limit);
		using var body = new StringContent(token, Encoding.ASCII, "text/plain");
		using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(address, Path)) { Content = body };
		try
		{
			using HttpResponseMessage response = await send(request, cancel.Token).ConfigureAwait(false);
			return response.IsSuccessStatusCode ? Parse(await response.Content.ReadAsStringAsync(cancel.Token).ConfigureAwait(false)) : null;
		}
		catch (Exception ex) when (ex is OperationCanceledException or HttpRequestException)
		{
			// no-fallback: a slow or refused answer is a failed read; the existing install-campaign code tries again at a later launch, three times at most
			return null;
		}
	}

	/// <summary>The value in <c>{"source": "apple-ads"}</c>, or null when the text is anything else.</summary>
	public static string? Parse(string? text)
	{
		try
		{
			using JsonDocument json = JsonDocument.Parse(text ?? string.Empty);
			string? value = json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty(SourceField, out JsonElement source) && source.ValueKind == JsonValueKind.String ? source.GetString() : null;
			return value is InstallCampaign.AppleAds or InstallCampaign.Organic ? value : null;
		}
		catch (JsonException)
		{
			// no-fallback: an answer that is not JSON is not an answer
			return null;
		}
	}
}
