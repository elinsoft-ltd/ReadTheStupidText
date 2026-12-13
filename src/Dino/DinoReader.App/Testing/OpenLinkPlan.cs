#if DEBUG || DINO_TEST_BOOKS // Debug app builds and the DinoReader.Tests link (it defines DINO_TEST_BOOKS); never in a Release app
namespace DinoReader.Testing;

/// <summary>
/// Pure part of the Debug <c>open-link url=&lt;link&gt;</c> hook (Slice 538 item 23): which links the hook may hand to the app's own VIEW intent. Only the app's own scheme and its two link-page hosts
/// are accepted, so a flow can never send the phone to an arbitrary page.
/// </summary>
internal static class OpenLinkPlan
{
	internal const string OwnScheme = "dinoreader";
	internal const string HttpsScheme = "https";
	internal static readonly string[] HttpsHosts = ["dino.elinsoft.co.uk", "dinoreader.sirous.uk"];

	/// <summary>True when <paramref name="url"/> may be opened; otherwise <paramref name="error"/> says why (the text after <c>failed</c> in the log line).</summary>
	internal static bool TryAccept(string url, out string error)
	{
		error = string.Empty;
		if (url.Length == 0)
		{
			error = "no url";
			return false;
		}

		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
		{
			error = "bad url";
			return false;
		}

		bool own = uri.Scheme == OwnScheme;
		bool site = uri.Scheme == HttpsScheme && HttpsHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase);
		if (!own && !site)
		{
			error = "link not allowed";
			return false;
		}

		return true;
	}
}
#endif
