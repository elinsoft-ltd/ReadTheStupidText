using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 693 A2: a book with page pictures must carry its three small inside pictures; a book without page pictures needs none. Made-up books only.</summary>
public sealed class InsidePicturesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("inside-pictures").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    private BookFolder Book() =>
        new("made-up", _root, new BookInfo(BookKind.Store, "7d0e5a4e000040008000000000000c02", "Made Up", 1, 3, 6, "Me", "Mine", 0, "2026-12-01", 0, null, null, null, null, null));

    private void MakePagePictures()
    {
        Directory.CreateDirectory(Path.Combine(_root, "pictures"));
        foreach (int n in new[] { 1, 2, 3, 4 })
        {
            File.WriteAllBytes(Path.Combine(_root, "pictures", $"{n}.jpg"), [0xFF, 0xD8]);
        }
    }

    private void MakeInside(int count)
    {
        Directory.CreateDirectory(Path.Combine(_root, InsidePictures.FolderName));
        byte[] good = StoreCover.Render("Page", CoverPalette.ColourAt(0));
        foreach (int n in Enumerable.Range(1, count))
        {
            File.WriteAllBytes(Path.Combine(_root, InsidePictures.FolderName, InsidePictures.SourceName(n)), good);
        }
    }

    [Fact]
    public void A_book_without_page_pictures_needs_no_inside_pictures()
    {
        Assert.Empty(InsidePictures.Problems(Book()));
    }

    [Fact]
    public void A_book_with_page_pictures_but_no_inside_pictures_is_a_problem_naming_the_command_that_makes_them()
    {
        MakePagePictures();

        string problem = Assert.Single(InsidePictures.Problems(Book()));

        Assert.Contains("none of the 3", problem);
        Assert.Contains("prepare-story-pictures.ps1 content/dino/made-up/pictures content/dino/made-up 3 -Inside", problem);
    }

    [Fact]
    public void A_book_with_page_pictures_and_some_inside_pictures_is_a_problem()
    {
        MakePagePictures();
        MakeInside(2);

        Assert.Contains("2 of the 3", Assert.Single(InsidePictures.Problems(Book())));
    }

    [Fact]
    public void A_book_with_page_pictures_and_all_three_inside_pictures_is_fine()
    {
        MakePagePictures();
        MakeInside(3);

        Assert.Empty(InsidePictures.Problems(Book()));
    }
}
