namespace DinoReader.Tests;

// Slice 775 C1e (d): the shelf keeps its place while the rest of the books is added at the end.
public class ShelfScrollModeSourceTests
{
    [Fact]
    public void The_shelf_list_keeps_its_scroll_offset_when_items_are_added()
    {
        string xaml = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml");
        int start = xaml.IndexOf("x:Name=\"StoryList\"", StringComparison.Ordinal);
        Assert.True(start > 0, "the shelf list is in GalleryPage.xaml");
        int end = xaml.IndexOf('>', start);

        Assert.Contains("ItemsUpdatingScrollMode=\"KeepScrollOffset\"", xaml[start..end]);
    }
}
