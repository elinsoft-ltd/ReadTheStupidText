namespace DinoReader.Core;

/// <summary>
/// Slice 776 part B: the author pages that are open, one on top of the other, and what Back returns to from each. A page keeps its writer, the order chosen on it,
/// and the book page it was opened from with that page's trail (two panes). Pure, so the rules are tested here; the app draws the top page and shows a left page's book again.
/// </summary>
public sealed class AuthorPages<TBook>
    where TBook : class
{
    public sealed record Frame(string Writer, AuthorSort Sort, TBook? Book, IReadOnlyList<TBook> Trail);

    private readonly List<Frame> _frames = [];

    public bool IsOpen => _frames.Count > 0;

    public Frame Top => _frames[^1];

    /// <summary>
    /// Opens <paramref name="writer"/>'s page. From a book page (<paramref name="book"/> given) it is always a page of its own, so Back returns to that book, also when
    /// the same writer's page lies under it. With no book, the same writer already on top stays as it is.
    /// </summary>
    public void Open(string writer, TBook? book, IEnumerable<TBook> trail)
    {
        if (book is null && IsOpen && string.Equals(Top.Writer, writer, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _frames.Add(new Frame(writer, AuthorSort.Popular, book, book is null ? [] : [.. trail]));
    }

    /// <summary>The order chosen on the top page; the pages under it keep their own.</summary>
    public void Choose(AuthorSort sort) => _frames[^1] = Top with { Sort = sort };

    /// <summary>Drops the top page and returns it: its book, when it has one, is the page to show again with its trail. Null when no page is open.</summary>
    public Frame? Back()
    {
        if (!IsOpen)
        {
            return null;
        }

        Frame left = Top;
        _frames.RemoveAt(_frames.Count - 1);
        return left;
    }

    public void Clear() => _frames.Clear();
}
