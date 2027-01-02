using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 831 item 2/3: the place an author page keeps (first cover, book scroll), and Choose resetting it.
public class AuthorPagesPlaceTests
{
    private static AuthorPages<string> Open(string? book = "b")
    {
        AuthorPages<string> pages = new();
        pages.Open("Aesop", book, []);
        return pages;
    }

    [Fact]
    public void RememberPlace_KeepsIndex_AndClampsNegative()
    {
        AuthorPages<string> pages = Open();
        pages.RememberPlace(7);
        Assert.Equal(7, pages.Top.FirstIndex);
        pages.RememberPlace(-3);
        Assert.Equal(0, pages.Top.FirstIndex);
    }

    [Fact]
    public void Choose_ResetsPlace_ButKeepsBookScroll()
    {
        AuthorPages<string> pages = Open();
        pages.RememberPlace(5);
        pages.RememberBookScroll(120);
        pages.Choose(AuthorSort.Popular);
        Assert.Equal(0, pages.Top.FirstIndex);
        Assert.Equal(120, pages.Top.BookScroll);
    }

    [Fact]
    public void RememberBookScroll_NeedsABook_AndNeverGoesNegative()
    {
        AuthorPages<string> none = Open(null);
        none.RememberBookScroll(50);
        Assert.Equal(0, none.Top.BookScroll);
        AuthorPages<string> pages = Open();
        pages.RememberBookScroll(-9);
        Assert.Equal(0, pages.Top.BookScroll);
    }

    [Fact]
    public void NothingOpen_RememberingChangesNothing()
    {
        AuthorPages<string> pages = new();
        pages.RememberPlace(4);
        pages.RememberBookScroll(4);
        Assert.False(pages.IsOpen);
    }
}
