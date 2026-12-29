using DinoReader.Core;

namespace DinoReader.Testing;

/// <summary>
/// Slice 723: the reader number every made-up sound pack carries, in one place, plus the two words a flow uses so it never holds a number that moves with each raise of
/// <see cref="ReaderSchema.Version"/>: <c>newer</c> (one above the app's reader) and <c>current</c> (the app's own reader). Plain numbers still work. Plain .NET, no MAUI.
/// </summary>
internal static class FixturePackSchema
{
	public const string NewerWord = "newer";
	public const string CurrentWord = "current";
	private const char Separator = ',';

	/// <summary>The schema of a pack made for the reader that runs it; a listing that says nothing means reader 1, which the app refuses once the number is raised.</summary>
	public static BookSchema ThisReader => new(ReaderSchema.Version, []);

	/// <summary>A reader number from a flow's word or number, or 0 when it is neither.</summary>
	public static int Parse(string text)
	{
		string word = text.Trim();
		return word.Equals(NewerWord, StringComparison.OrdinalIgnoreCase) ? ReaderSchema.Version + 1
			: word.Equals(CurrentWord, StringComparison.OrdinalIgnoreCase) ? ReaderSchema.Version
			: int.TryParse(word, out int number) && number > 0 ? number : 0;
	}

	/// <summary>The readers a flow lists as compatible ("1,current"); words that are neither number nor word are dropped.</summary>
	public static int[] ParseList(string text) =>
		[.. text.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Parse).Where(number => number > 0)];

	/// <summary>A number as the log prints it: the word for the app's reader or the one after it, else the number.</summary>
	public static string Word(int version) =>
		version == ReaderSchema.Version + 1 ? NewerWord : version == ReaderSchema.Version ? CurrentWord : version.ToString();

	public static string WordList(IEnumerable<int> versions) => string.Join(Separator, versions.Select(Word));
}
