namespace DinoReader.Core;

/// <summary>
/// Slice 776 part B: the author pages that are open, one on top of the other, and what Back returns to from each. A page keeps its writer, the order chosen on it,
/// and the book page it was opened from with that page's trail (two panes). Pure, so the rules are tested here; the app draws the top page and shows a left page's book again.
/// </summary>
public sealed class AuthorPages<TBook>
    where TBook : class
{
    /// <param name="BookScroll">How far the book page this page was opened from was scrolled (Slice 831 part 3), so Back shows it at the same place.</param>
    /// <param name="FirstIndex">The first cover showing when another page was opened over this one, so Back shows the list at the same place.</param>
    public sealed record Frame(string Writer, AuthorSort Sort, TBook? Book, IReadOnlyList<TBook> Trail, double BookScroll = 0, int FirstIndex = 0);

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

    /// <summary>How far the book page the top page was opened from was scrolled; kept for Back. A page with no book keeps nothing.</summary>
    public void RememberBookScroll(double scroll)
    {
        if (IsOpen && Top.Book is not null)
        {
            _frames[^1] = Top with { BookScroll = Math.Max(0, scroll) };
        }
    }

    /// <summary>The order chosen on the top page (its list starts at the top again); the pages under it keep their own.</summary>
    public void Choose(AuthorSort sort) => _frames[^1] = Top with { Sort = sort, FirstIndex = 0 };

    /// <summary>The first cover showing on the top page, kept for when it is the top page again. No page open: nothing.</summary>
    public void RememberPlace(int firstIndex)
    {
        if (IsOpen)
        {
            _frames[^1] = Top with { FirstIndex = Math.Max(0, firstIndex) };
        }
    }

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
