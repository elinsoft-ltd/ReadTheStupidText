using DinoReader.BookBuilder;

namespace DinoReader.Tests;

// Owner 2026-12-26: a book can list its authors one by one (`authors` in book.json); `author` stays the one line older apps show.
public class BookAuthorsTests
{
    private static readonly BookInfo Two = new(BookKind.Store, "a02c0731b7ac475a896e9184f3575e7b", "Tiny", 1, 3, 6, "Ashkan Sirous and Anne Holm", "Mine", 0, "2026-10-27", 0, null, null, null, null, null,
        Authors: ["Ashkan Sirous", "Anne Holm"]);

    [Fact]
    public void AuthorsNeedNoListing_AndTwoNamesThatAppearInTheAuthorLineAreFine()
    {
        Assert.Null(Books.AuthorsProblem(Two with { Authors = null }));
        Assert.Null(Books.AuthorsProblem(Two));
    }

    [Fact]
    public void ABlankRepeatedOrMissingNameIsRefused()
    {
        Assert.Contains("authors[1]", Books.AuthorsProblem(Two with { Authors = ["Ashkan Sirous", " "] })!);
        Assert.Contains("twice", Books.AuthorsProblem(Two with { Authors = ["Ashkan Sirous", "ashkan sirous"] })!);
        Assert.Contains("Fereydoun", Books.AuthorsProblem(Two with { Authors = ["Ashkan Sirous", "Fereydoun"] })!);
    }

    [Fact]
    public void MoreThanFourNamesAreRefused() =>
        Assert.Contains("the most is 4", Books.AuthorsProblem(Two with { Author = "A B C D E", Authors = ["A", "B", "C", "D", "E"] })!);
}
