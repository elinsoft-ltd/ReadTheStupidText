using System.Runtime.Versioning;
using AdServices;
using DinoReader.Core;
using Foundation;

namespace DinoReader;

/// <summary>
/// Slice 756 part B: asks Apple whether this install came from an Apple ad. The app gets Apple's one-day AdServices token (no App Tracking Transparency question, no advertising
/// identifier, no ad-network code), sends it only to our own server, and keeps only the answer (<see cref="InstallCampaign.AppleAds"/> or <see cref="InstallCampaign.Organic"/>).
/// The token and Apple's reply are never stored, logged or sent anywhere else. Null (a failed read) is tried again at a later launch by <see cref="InstallCampaignRun"/>.
/// </summary>
public sealed class AppleAdsSource : IInstallSource
{
	// AdServices needs iOS 14.3; the app supports 15.5, but the check keeps the call honest if the minimum ever moves.
	private const int FirstMajor = 14;
	private const int FirstMinor = 3;

	private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

	private readonly AppleAdsClient _client = new(SendAsync, new Uri(StoreClient.BaseAddress), AppleAdsClient.DefaultLimit);

	private static Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
	{
		StoreClient.Label.Apply(request); // Slice 786 F: every request to our own server carries the label
		return Http.SendAsync(request, cancel);
	}

	public async Task<string?> ReadAsync()
	{
		if (!OperatingSystem.IsIOSVersionAtLeast(FirstMajor, FirstMinor))
		{
			return null;
		}

		string? token = await Task.Run(TokenOrNull).ConfigureAwait(false); // the token call talks to a system service, so it never runs on the main thread
#if DEBUG
		Sirous.Reading.Mobile.Shared.Testing.TestHookLog.Write($"[Usage] apple token {(string.IsNullOrEmpty(token) ? "none" : "read")}"); // whether one came, never its text
#endif
		return string.IsNullOrEmpty(token) ? null : await _client.AskAsync(token).ConfigureAwait(false);
	}

	[SupportedOSPlatform("ios14.3")]
	private static string? ReadToken()
	{
		// AAAttribution.GetAttributionToken(out NSError) is the binding of attributionTokenWithError: (names to be confirmed by the dinoreader-ios compile check).
		return AAAttribution.GetAttributionToken(out NSError? error) is { Length: > 0 } token && error is null ? token : null;
	}

	private static string? TokenOrNull()
	{
		try
		{
			return ReadToken();
		}
		catch (Exception ex) when (ex is NSErrorException or InvalidOperationException or PlatformNotSupportedException)
		{
			// no-fallback: no token is a failed read, tried again at a later launch; nothing of it is logged
			return null;
		}
	}
}
