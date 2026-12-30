using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 470 item 6: what the takeover leaves for the Store when a grown-up passes the lock from it. The Store's next appearance takes it once and shows the "Just arrived" group
/// (newest first, the tapped book first). Nothing else reads it, so a Store opened any other way shows no group.
/// </summary>
internal static class NewBooksHandOff
{
	private static readonly object Gate = new();
	private static IReadOnlyList<StoreItem>? _books;

	/// <summary>Leaves <paramref name="newestFirst"/> for the Store; <paramref name="firstId"/> (a tapped cover) moves that book to the top of the group.</summary>
	public static void Set(IReadOnlyList<StoreItem> newestFirst, string? firstId)
	{
		lock (Gate)
		{
			_books = NewBooksRules.WithFirst(newestFirst, firstId);
		}
	}

	/// <summary>The books left by the takeover, once; null when there are none waiting.</summary>
	public static IReadOnlyList<StoreItem>? Take()
	{
		lock (Gate)
		{
			IReadOnlyList<StoreItem>? books = _books;
			_books = null;
			return books;
		}
	}
}

/// <summary>Slice 775 C3: the book whose page "For grown-ups" at the end of a shelf preview leaves for the Store; the Store's next appearance takes it once and opens that book's page.</summary>
internal static class BookPageHandOff
{
	private static readonly object Gate = new();
	private static string? _bookId;

	public static void Set(string bookId)
	{
		lock (Gate)
		{
			_bookId = bookId;
		}
	}

	public static string? Take()
	{
		lock (Gate)
		{
			string? id = _bookId;
			_bookId = null;
			return id;
		}
	}
}

/// <summary>Slice 724 part A: the one hold of the store-visit origin (<see cref="StoreOriginHold"/>), set by a press on the new-books pop-up that passed the lock.</summary>
internal static class StoreOrigin
{
	public static StoreOriginHold Hold { get; } = new();
}
