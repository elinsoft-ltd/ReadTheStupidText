namespace DinoReader.Tests;

// Slice 775 C1e (e): the wiring of the shelf index in the pages and the store client, which the test project does not build (MAUI types).
public class ShelfIndexSourceTests
{
    private static string Client => SourceText.Read("src/Dino/DinoReader.App/StoreClient.cs");

    private static string IndexPart => SourceText.Read("src/Dino/DinoReader.App/StoreClient.ShelfIndex.cs");

    // line endings made "\n": FullTapAsync is cut out by its closing line, and a Windows checkout has CRLF
    private static string Preview => SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs").ReplaceLineEndings("\n");

    [Fact]
    public void One_save_replaces_the_list_and_the_index_under_the_one_lock()
    {
        string save = SourceText.BodyOf(Client, "SaveListingAsync");

        Assert.Contains("_savedList.Save(items", save);
        int move = save.IndexOf("File.Move(temp, SavedListingPath", StringComparison.Ordinal);
        int index = save.IndexOf("WriteShelfIndex(items.Values)", StringComparison.Ordinal);
        Assert.True(move > 0 && index > move, "the index is written after the list file is in place, inside the save");
        Assert.Contains("class StoreClient", Client);
        Assert.Contains("partial class StoreClient", Client);
    }

    [Fact]
    public void The_stamp_is_read_back_from_the_disk_and_the_index_goes_through_a_temp_file()
    {
        string write = SourceText.BodyOf(IndexPart, "WriteShelfIndex");

        Assert.Contains("StampOf(new FileInfo(SavedListingPath))", write);
        Assert.Contains("File.Move(temp, ShelfIndexPath, overwrite: true)", write);
        Assert.DoesNotContain("DateTime.UtcNow", write);
        Assert.Contains("LastWriteTimeUtc.Ticks", SourceText.BodyOf(IndexPart, "StampOf"));
    }

    [Fact]
    public void The_first_layout_no_longer_loads_the_full_list_by_itself()
    {
        string first = SourceText.BodyOf(Client, "FirstLayoutDone");

        Assert.DoesNotContain("_savedList.Start()", first);
        Assert.Contains("StartListAfterIndex()", first);
        Assert.Contains("StartListWhenShelfAllowsAsync", SourceText.BodyOf(IndexPart, "StartListAfterIndex"));
        string start = SourceText.BodyOf(IndexPart, "StartListWhenShelfAllowsAsync");
        Assert.Contains("_shelfWhole.WaitAsync(FirstLayoutGate.DefaultWait)", start);
        Assert.Contains("_savedList.Start()", start);
    }

    [Fact]
    public void The_start_readers_of_the_full_list_wait_for_the_same_moment()
    {
        Assert.Contains("WaitForListMomentAsync()", SourceText.BodyOf(Client, "ReadStartPricesAsync"));
        Assert.Contains("WaitForListMomentAsync()", SourceText.BodyOf(Client, "SweepDownloadPartsAfterFirstLayoutAsync"));
        string moment = SourceText.BodyOf(IndexPart, "WaitForListMomentAsync");
        Assert.Contains("_firstLayout.WaitAsync(FirstLayoutGate.DefaultWait)", moment);
        Assert.Contains("_shelfWhole.WaitAsync(FirstLayoutGate.DefaultWait)", moment);
    }

    [Fact]
    public void The_shelf_uses_the_full_list_in_memory_else_the_index_and_only_the_shelf_does()
    {
        Assert.Contains("ShelfListAsync()", SourceText.BodyOf(Preview, "ChildShelfListAsync"));
        string shelf = SourceText.BodyOf(IndexPart, "ShelfListAsync");
        Assert.Contains("!_savedList.IsLoaded", shelf);
        Assert.Contains("ListIsHiddenOrTest()", shelf);
        Assert.DoesNotContain("ShelfListAsync", Client);
    }

    [Fact]
    public void A_tap_takes_the_full_entry_before_it_acts_and_a_missing_book_gets_the_calm_line()
    {
        string tap = SourceText.BodyOf(Preview, "OpenShelfCoverAsync");
        Assert.Contains("FullTapAsync(cover)", tap);
        Assert.DoesNotContain("cover.Listed", tap);

        int start = Preview.IndexOf("FullTapAsync(ShelfCover cover)", StringComparison.Ordinal); // BodyOf does not read a tuple return type
        Assert.True(start > 0);
        string full = Preview[start..Preview.IndexOf("\n\t}\n", start, StringComparison.Ordinal)];
        Assert.Contains("ShelfListIndex.IsEntry(listed)", full);
        Assert.Contains("_wait.RunAsync(", full);
        Assert.Contains("FullEntryAsync(listed.Id)", full);
        Assert.Contains("ShelfTapResult.PreviewUnavailable", full);
    }

    [Fact]
    public void The_shelf_tells_the_client_when_it_is_whole()
    {
        Assert.Contains("ShelfWhole()", SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfFirstPart.cs"), "EndShelfRest"));
        Assert.Contains("ShelfWhole()", SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs"), "RebuildShelfAsync"));
    }

    [Fact]
    public void The_debug_marks_are_under_the_debug_guard()
    {
        string marked = SourceText.BodyOf(IndexPart, "ReadShelfIndexMarked");

        Assert.Contains("#if " + "DEBUG", marked); // split so this file is not taken for one with a Debug-only case (WindowsOnlyTestsGuardTests)
        Assert.Contains("ShelfIndex.LoadBegin", marked);
        Assert.Contains("ShelfIndex.LoadEnd", marked);
        Assert.Contains("ShelfIndex.NotUsed reason=", marked);
        Assert.Contains("#else", marked);
    }
}
