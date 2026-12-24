using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// The packs this phone fetched for a book whose text is behind the store's and threw away because they do not fit the text it holds (Slice 720 D3), kept in one preference. Such a pack is not fetched again,
/// and the page says nothing about one, until the store has another version of it or the phone's text changes.
/// </summary>
public static class PackFitCheck
{
	private const string RejectedKey = "dino.pack.notfitting";
	private static readonly object Gate = new();
	private static PackRejections? _rejected; // under Gate: read from the preference once

	/// <summary>What the phone's text of a book is right now: the version on the shelf, the store version last settled, and how this app reads. Another value means the text may have changed.</summary>
	public static string TextStateOf(string bookId) =>
		$"{StarterStories.RecordedVersion(bookId)}/{StarterStories.RecordedSeenVersion(bookId)}/{ReaderSchema.Version}";

	/// <summary>Whether this pack version was already fetched for the text the phone holds now, and did not fit.</summary>
	public static bool IsRejected(string bookId, string language, int packVersion)
	{
		lock (Gate)
		{
			return Current().Holds(bookId, language, packVersion, TextStateOf(bookId));
		}
	}

	/// <summary>Remembers a pack that did not fit; <paramref name="textState"/> is <see cref="TextStateOf"/> from before its texts were read.</summary>
	public static void Reject(string bookId, string language, int packVersion, string textState)
	{
		lock (Gate)
		{
			_rejected = Current().With(bookId, language, packVersion, textState);
			Preferences.Default.Set(RejectedKey, _rejected.Serialize());
		}
	}

	private static PackRejections Current() => _rejected ??= PackRejections.Parse(Preferences.Default.Get(RejectedKey, (string?)null));
}
