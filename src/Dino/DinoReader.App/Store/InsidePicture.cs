namespace DinoReader;

/// <summary>Slice 648c: the answer for one "Inside the book" picture: its local file, or no file because the book has none (<see cref="Missing"/>, a 404) or it could not be fetched now (an offline tile stays a plain block).</summary>
public readonly record struct InsidePicture(string? Path, bool Missing)
{
	/// <summary>The book has no such picture: the tile is hidden.</summary>
	public static InsidePicture Gone => new(null, true);
}
