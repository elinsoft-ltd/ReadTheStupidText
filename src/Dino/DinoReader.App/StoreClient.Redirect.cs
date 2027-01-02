using System.Diagnostics;
using System.Text.Json;
using DinoReader.BookStorage;
using DinoReader.Core;
using Sirous.Reading.Application.Net;
using Sirous.Reading.Application.Reading;

namespace DinoReader;

// Slice 789 part D: the list and the files of a book come from the books API (/api/books, /api/books/<id>/file ...). A file address answers 307 to the story route that holds today's file; the phone follows
// that redirect in its own code on every platform, because what the platform handlers (HttpClientHandler, AndroidMessageHandler, NSUrlSessionHandler) do with the X-Purchase-Proof and Range headers on a
// redirected request is not the same everywhere (see "Redirect: what was found" in the slice file). Our own code sends the next request itself, so the rule is one: the address in Location goes through
// Resolve (our own https host, a story route), the proof and the kept-free header are worked out for THAT address, and Range and If-Range are copied from the request that was redirected.
public sealed partial class StoreClient
{
	private const string BooksListPath = "/api/books";
	private const string BooksPathPrefix = "/api/books/";
	private const string LegacyDoneKey = "dino.books.legacy.done";
	private const string SourceExtension = ".src";
	private static readonly string[] OwnHeaders = [PurchaseProofs.HeaderName, KeptFreeBooks.HeaderName, ClientLabel.HeaderName];

	private static bool IsBooksUri(Uri uri) => uri.AbsolutePath == BooksListPath || uri.AbsolutePath.StartsWith(BooksPathPrefix, StringComparison.Ordinal);

	private static bool IsBooksAddress(string url) => Uri.TryCreate(new Uri(BaseAddress), url, out Uri? uri) && IsBooksUri(uri);

	private static bool IsRedirect(System.Net.HttpStatusCode status) => status is System.Net.HttpStatusCode.TemporaryRedirect or System.Net.HttpStatusCode.Redirect or System.Net.HttpStatusCode.MovedPermanently or System.Net.HttpStatusCode.PermanentRedirect;

	// A books address has no purchase to prove (the route answers a redirect and nothing else): the request carries the label alone. The proof goes only to the story address it redirects to, which Resolve checked.
	private static HttpRequestMessage BooksRequestFor(Uri uri)
	{
		var request = new HttpRequestMessage(HttpMethod.Get, uri);
		Label.Apply(request);
		return request;
	}

	// One send that follows one redirect of a books address, in our own code. Anything else is returned as it came.
	private static async Task<GuardedResponse> SendFollowingAsync(HttpClient http, Func<HttpRequestMessage> make, bool withProof, TimeSpan headerWait, CancellationToken cancel)
	{
		GuardedResponse first = await StallGuardedRead.SendAsync(http, make, headerWait, cancel);
		if (first.Message.RequestMessage is not { RequestUri: { } sent } original || !IsBooksUri(sent) || !IsRedirect(first.Message.StatusCode))
		{
			return first;
		}

		Uri target;
		List<KeyValuePair<string, string[]>> carried;
		try
		{
			target = RedirectTarget(first.Message, sent);
			carried = [.. original.Headers.Where(h => !OwnHeaders.Contains(h.Key, StringComparer.OrdinalIgnoreCase)).Select(h => new KeyValuePair<string, string[]>(h.Key, [.. h.Value]))];
		}
		finally
		{
			first.Dispose();
		}

		return await StallGuardedRead.SendAsync(http, () => NextRequest(target, carried, withProof), headerWait, cancel);
	}

	/// <summary>The address a books address redirected to: in Location, made absolute, and only one of our own story routes (our host, https, <c>/api/stories/...</c>); any other host or a second books address is refused.</summary>
	private static Uri RedirectTarget(HttpResponseMessage response, Uri sent)
	{
		Uri location = response.Headers.Location ?? throw new HttpRequestException("The store answered a redirect with no address.", null, response.StatusCode);
		Uri target = Resolve(location.IsAbsoluteUri ? location.AbsoluteUri : new Uri(sent, location).AbsoluteUri);
		return IsBooksUri(target) ? throw new HttpRequestException("The store redirected a books address to another books address.", null, response.StatusCode) : target;
	}

	private static HttpRequestMessage NextRequest(Uri target, List<KeyValuePair<string, string[]>> carried, bool withProof)
	{
		HttpRequestMessage request = RequestFor(target.PathAndQuery, withProof); // the label, and the proof and kept header for THIS address
		foreach (KeyValuePair<string, string[]> header in carried)
		{
			request.Headers.TryAddWithoutValidation(header.Key, header.Value); // Range and If-Range of a resumed download
		}

		return request;
	}

	// The address a books file address leads to now (one request, no body): a resumed download compares it with the address its first bytes came from.
	private static async Task<string?> ResolvedAddressAsync(string url, CancellationToken cancel)
	{
		using GuardedResponse response = await StallGuardedRead.SendAsync(Http, () => RequestFor(url, withProof: false), StallGuardedRead.HeaderTimeout(StallTimeout), cancel);
		return response.Message.RequestMessage?.RequestUri is { } sent && IsRedirect(response.Message.StatusCode) ? RedirectTarget(response.Message, sent).PathAndQuery : null;
	}

	// A resumed download never joins the halves of two files: the address the first bytes came from is kept beside the part, and a part whose file has changed since is deleted before the next try.
	private static async Task AlignPartAsync(string url, string part, CancellationToken cancel)
	{
		if (!IsBooksAddress(url) || await ResolvedAddressAsync(url, cancel) is not { } now)
		{
			return;
		}

		string side = part + SourceExtension;
		string? saved = File.Exists(side) ? await File.ReadAllTextAsync(side, cancel) : null;
		if (BookListPlan.ResumeOf(saved, now, File.Exists(part)) == ResumeChoice.Restart)
		{
			ResumableDownload.DeletePart(part);
		}

		await File.WriteAllTextAsync(side, now, cancel);
	}

	private static void ForgetPartSource(string part) => TryDelete(part + SourceExtension);

	// ---- the list ----

	private BookListSync CreateListSync(BookDatabase database) => new(
		database, _books, FetchBooksPageAsync, FamilyLanguages, ReaderSchema.Version, ReportListSync,
		new LegacyStep(() => Preferences.Default.Get(LegacyDoneKey, false), HeldFromBeforeAsync, ReadOldListAsync, () => Preferences.Default.Set(LegacyDoneKey, true)), HeldFromBeforeAsync);

	private static IReadOnlyList<string> FamilyLanguages() => [.. StoryLanguages.Current().All.Select(BundledTranslations.Key).Distinct(StringComparer.Ordinal)];

	private static async Task<string> FetchBooksPageAsync(string address, CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(ListTimeout);
		using GuardedResponse response = await SendResendingAsync(withProof => RequestFor(address, withProof), timeout.Token, ListHttp);
		response.Message.EnsureSuccessStatusCode();
		return await ReadCappedTextAsync(response, timeout.Token);
	}

	// The one count of a read (book_list_sync): only a production build's real person is counted, by the path every other count takes.
	private void ReportListSync(BookListSyncReport report) =>
		usage?.RecordGeneral(UsageEventName.BookListSync, UsageEvent.NoLanguage, UsageDetail.BookListSync(report.First, report.Result), count: report.Books, deviceCount: null, seconds: report.Seconds);

	// What the phone holds from before the books API: the recorded version of each book on the shelf and the installed version of each sound of the family's languages.
	private async Task<IReadOnlyList<LegacyHeld>> HeldFromBeforeAsync()
	{
		IReadOnlyList<string> languages = FamilyLanguages();
		HashSet<string> ids = await InstalledIdsAsync();
		return [.. ids.Select(id => new LegacyHeld(id, StarterStories.RecordedVersion(id), SoundVersionsOf(id, languages)))];
	}

	private Dictionary<string, int> SoundVersionsOf(string id, IReadOnlyList<string> languages) =>
		languages.Select(language => (language, version: packs.InstalledVersion(id, language))).Where(p => p.version is not null).ToDictionary(p => p.language, p => p.version!.Value, StringComparer.Ordinal);

	// The only read of /api/stories that is left in the app: once per phone, for the comparison of part D4.
	private static async Task<IReadOnlyList<StoreItem>> ReadOldListAsync(CancellationToken cancel)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
		timeout.CancelAfter(ListTimeout);
		using GuardedResponse response = await SendResendingAsync(withProof => RequestFor(ListPath, withProof), timeout.Token, ListHttp);
		response.Message.EnsureSuccessStatusCode();
		string json = await ReadCappedTextAsync(response, timeout.Token);
		return ParseListing(json, out _, out _);
	}
}
