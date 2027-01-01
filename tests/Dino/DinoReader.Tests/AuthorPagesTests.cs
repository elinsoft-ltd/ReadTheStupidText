using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 776 part B: what Back returns to from an author's page (a stack of pages, each with the book page and trail it was opened from).
public class AuthorPagesTests
{
    private static readonly string[] NoTrail = [];

    [Fact]
    public void The_same_writer_opened_from_a_book_page_is_a_page_of_its_own()
    {
        AuthorPages<string> pages = new();
        pages.Open("Aesop", null, NoTrail);

        pages.Open("Aesop", "crow", NoTrail); // a book tapped on the page, then the writer's name on it

        Assert.Equal("crow", pages.Back()!.Book);
        Assert.True(pages.IsOpen);
        Assert.Null(pages.Back()!.Book);
        Assert.False(pages.IsOpen);
    }

    [Fact]
    public void The_same_writer_opened_again_with_no_book_stays_one_page()
    {
        AuthorPages<string> pages = new();
        pages.Open("Aesop", null, NoTrail);

        pages.Open("aesop", null, NoTrail);

        pages.Back();
        Assert.False(pages.IsOpen);
    }

    [Fact]
    public void A_page_keeps_the_book_trail_it_was_opened_from()
    {
        AuthorPages<string> pages = new();
        List<string> trail = ["first", "second"];

        pages.Open("Aesop", "third", trail);
        trail.Clear(); // the app forgets the trail when it closes the book page

        Assert.Equal(["first", "second"], pages.Back()!.Trail);
    }

    [Fact]
    public void The_chosen_order_belongs_to_the_page_it_was_chosen_on()
    {
        AuthorPages<string> pages = new();
        pages.Open("Aesop", null, NoTrail);
        pages.Choose(AuthorSort.Newest);
        pages.Open("Anne", "fox", NoTrail);

        Assert.Equal(AuthorSort.Popular, pages.Top.Sort);
        pages.Back();

        Assert.Equal("Aesop", pages.Top.Writer);
        Assert.Equal(AuthorSort.Newest, pages.Top.Sort);
    }

    [Fact]
    public void Back_on_no_page_and_clear_leave_nothing_open()
    {
        AuthorPages<string> pages = new();
        Assert.Null(pages.Back());

        pages.Open("Aesop", "crow", NoTrail);
        pages.Clear();

        Assert.False(pages.IsOpen);
    }
}
