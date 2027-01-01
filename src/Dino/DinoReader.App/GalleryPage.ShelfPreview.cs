using DinoReader.Core;

namespace DinoReader;

// Slice 805 (Decision 183): the shelf is where the books the family got or bought live; the Store is where the books they did not get live. The child's shelf therefore never reads the store's list, shows no "New" badge
// or lock mark, and a tap on it only reads. A free preview starts only from a book page in the Store. This file is what is left of Slice 775 part C's shelf code: the order of the family's own books (Core's ShelfBooks).
public partial class GalleryPage
{
	// The child's books in order: the unlocked copies in the family's order, a book just bought first, a book with two copies of one store id once. A locked copy is not here: it is hidden on the child's shelf, its files kept.
	private static IReadOnlyList<Story> ChildShelfBooks(IReadOnlyList<Story> stories, BookSales sales)
	{
		Dictionary<string, Story> byId = [];
		foreach (Story story in stories)
		{
			byId.TryAdd(story.Id, story);
		}

		IReadOnlyList<string> ids = ShelfBooks.Own([.. stories.Select(story => new ShelfCopy(story.Id, story.SourceId, sales.IsLocked(story)))], JustBoughtBooks.Snapshot());
		return [.. ids.Select(id => byId[id])];
	}
}
