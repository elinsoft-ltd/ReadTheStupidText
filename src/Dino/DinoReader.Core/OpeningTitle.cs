namespace DinoReader.Core;

/// <summary>
/// Slice 814: whether a read that starts at the first sentence says the book's title first. The title is said once per opening of the book: over the front cover, or over page 1 when the book has no
/// cover picture. Leaving the cover (by itself, Next, a swipe) or going to a story page by Next or Previous counts as said; starting from the cover, or reading the book again, says it once more.
/// </summary>
public sealed class OpeningTitle
{
    private bool _over;

    /// <summary>Whether a read from the first sentence, started now, begins with the title.</summary>
    public bool IsDue(bool onFrontCover) => onFrontCover || !_over;

    /// <summary>The title was said, or the child went past it.</summary>
    public void Over() => _over = true;

    /// <summary>The book is read from its start again.</summary>
    public void Renew() => _over = false;
}
