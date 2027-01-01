using System.Text.RegularExpressions;
using DinoReader.BookBuilder;
using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 775 C5: the child's side sells nothing. These read the sources of every locked-screen surface (the preview's end sheet, the shelf's tile template and the shelf's preview code) and fail on what they find, not on a list of
// today's button names: a new Buy, plan, price or outside link there brings a new text key, a new call or a new element, and one of these catches it. The pages are MAUI code this project does not build, so their source is read.
public sealed class LockedScreenTests
{
    private const string Sheet = "src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs";
    private const string Shelf = "src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs";
    private const string Tile = "src/Dino/DinoReader.App/StoryTile.cs";
    private const string Xaml = "src/Dino/DinoReader.App/GalleryPage.xaml";
    private const string FeatureFolder = "src/Dino/DinoReader.App/Resources/Strings/Features";

    // every text the end sheet may draw: the book's name in the body, the two choices, and the scrim's name
    private static readonly string[] SheetTexts = ["Preview_BackToBooks", "Preview_Close", "Preview_EndBody", "Preview_EndTitle", "Preview_ForGrownUps", "Format"];

    private static readonly Regex Selling = new(@"price|plan|buy|subscri|purchase|upgrade|offer|http|launcher|browser|\buri\b", RegexOptions.IgnoreCase);

    private static IEnumerable<string> AppTexts(string source) =>
        Regex.Matches(source, @"AppResources\.(\w+)").Select(match => match.Groups[1].Value).Distinct();

    [Fact]
    public void Every_text_the_end_sheet_can_show_is_one_of_its_five_and_none_sells()
    {
        string[] used = [.. AppTexts(SourceText.Read(Sheet)).Order()];

        Assert.Empty(used.Except(SheetTexts)); // a new button needs a new text key: it is not in the list
        Assert.Empty(used.Where(name => Selling.IsMatch(name)));
    }

    [Fact]
    public void The_end_sheet_has_two_choices_and_raises_nothing_else()
    {
        string sheet = SourceText.Read(Sheet);

        Assert.Equal(["BackToBooks", "ForGrownUps"], Regex.Matches(sheet, @"PreviewEndChoice\.(\w+)").Select(match => match.Groups[1].Value).Distinct().Order());
        Assert.Equal(["BackToBooks", "ForGrownUps"], Enum.GetNames<PreviewEndChoice>().Order());
        Assert.Equal(2, Regex.Matches(sheet, @"new Button\b").Count); // the drawn button's real press and the quiet link: a third one is a new choice
    }

    [Fact]
    public void No_text_of_the_preview_set_in_any_language_sells()
    {
        string[] files = ["Preview.resx", .. UiLanguage.Supported.Where(code => code != "en").Select(code => $"Preview.{code}.resx")];

        Assert.True(files.Length >= 15);
        foreach (string name in files)
        {
            string text = SourceText.Read($"{FeatureFolder}/{name}");
            string[] keys = [.. Regex.Matches(text, "<data name=\"(\\w+)\"").Select(match => match.Groups[1].Value)];
            Assert.Empty(keys.Where(key => Regex.IsMatch(key, "Buy|Plus|Price|Plan|Subscri", RegexOptions.IgnoreCase)));
            Assert.DoesNotContain("Preview_Back\"", text); // "Back to the store" went with the store's end sheet
        }
    }

    [Fact]
    public void The_tile_template_has_a_button_or_a_buy_binding_only_inside_the_grown_ups_pills()
    {
        string xaml = SourceText.Read(Xaml);
        string template = xaml[xaml.IndexOf("<DataTemplate x:Key=\"StoryTemplate\"", StringComparison.Ordinal)..];
        template = template[..template.IndexOf("</DataTemplate>", StringComparison.Ordinal)];
        int pills = template.IndexOf("<VerticalStackLayout IsVisible=\"{Binding ShowPills}\"", StringComparison.Ordinal);
        string rest = template.Remove(pills, template.IndexOf("</VerticalStackLayout>", pills, StringComparison.Ordinal) + "</VerticalStackLayout>".Length - pills);

        Assert.True(pills > 0);
        Assert.DoesNotContain("<Button", rest);
        Assert.DoesNotContain("Clicked=", rest);
        Assert.DoesNotMatch(@"BuyThisLabel|BuyPrice|SubscribeAgainLabel", rest);
        Assert.Contains("ShowPills => IsLapsed && !IsFinishing && Mode.IsGrownUp", SourceText.Read(Tile)); // even a lapsed tile shows no pill, and so no price, while locked
    }

    [Fact]
    public void A_child_shelf_tile_is_never_lapsed_and_carries_no_price()
    {
        string previewing = SourceText.BodyOf(SourceText.Read(Tile), "Previewing");

        Assert.NotEmpty(previewing);
        Assert.DoesNotMatch(@"IsLapsed|BuyPrice|IsUnbought|IsFinishing", previewing);
        Assert.Empty(typeof(ShelfCover).GetProperties().Select(property => property.Name).Where(name => Regex.IsMatch(name, "Price|Plan|Buy|Subscri|Product|Url", RegexOptions.IgnoreCase)));
    }

    [Fact]
    public void The_shelfs_preview_code_names_no_price_plan_buy_or_outside_address()
    {
        string source = Regex.Replace(SourceText.Read(Shelf), @"//.*", string.Empty); // the comments say what is absent

        Assert.DoesNotMatch(@"Price|BuyAsync|BuyThis|Subscribe|Launcher\.|Browser\.|new Uri\(|https?:", source);
        Assert.DoesNotContain("LockedBookPrice", source);
    }

    [Fact]
    public void A_tap_on_a_book_not_owned_never_reaches_the_grown_ups_lock()
    {
        string source = SourceText.Read(Shelf);
        string tap = SourceText.BodyOf(source, "OpenShelfCoverAsync") + SourceText.BodyOf(source, "OpenShelfPreviewAsync") + SourceText.BodyOf(source, "DownloadAndOpenAsync") + SourceText.BodyOf(source, "OpenLandedAsync") + SourceText.BodyOf(source, "SayPreviewUnavailable");

        Assert.NotEmpty(tap);
        Assert.DoesNotMatch(@"_gate\b|ToggleLock|\.Enter\(|SelectTab|RequestAsync", tap);
        Assert.Contains("_gate.RequestAsync(Navigation, GateOrigin.PreviewEnd)", SourceText.BodyOf(source, "ForGrownUpsAsync")); // the one place the lock is asked for: after "For grown-ups"
        Assert.Equal(1, Regex.Matches(source, @"_gate\.RequestAsync").Count);
    }

    // Slice 794: BusyGuard drops other actions, so the download must not hold it (the lock, the other covers and Back stay usable); the guard is taken to open the landed book, and "free" is asked inside it.
    [Fact]
    public void A_shelf_download_holds_no_busy_guard_and_only_the_opening_takes_it()
    {
        string source = SourceText.Read(Shelf);
        string download = SourceText.BodyOf(source, "DownloadAndOpenAsync");
        string open = SourceText.BodyOf(source, "OpenLandedAsync");

        Assert.Contains("ShelfTapResult.Download => DownloadAndOpenAsync(item!)", SourceText.BodyOf(source, "OpenShelfCoverAsync"));
        Assert.InRange(download.IndexOf("_opening.Add(item.Id)", StringComparison.Ordinal), 0, download.IndexOf("await ", StringComparison.Ordinal)); // a double tap is dropped before anything waits
        Assert.True(download.IndexOf("AddFromStoreAsync", StringComparison.Ordinal) < download.IndexOf("_busy.RunAsync(() => OpenLandedAsync(landed))", StringComparison.Ordinal));
        Assert.Single(Regex.Matches(download, @"_busy\."));
        Assert.Matches(@"if \(_appeared && !_mode\.IsGrownUp && !_wait\.IsActive && ShelfFreeForSwap\(busy: false\)\)[^\n]*\n\s*\{\s*await ReadFromShelfAsync\(landed\);", open);
    }

    [Fact]
    public void The_tap_goes_through_the_core_answer_for_every_cover_and_only_for_a_cover()
    {
        string gallery = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs");
        string open = SourceText.BodyOf(gallery, "OpenTileAsync");

        Assert.Contains("tile.Cover is { } cover", open);
        Assert.Contains("OpenShelfCoverAsync(cover)", open);
        Assert.Contains("cover.TapResult", SourceText.Read(Shelf)); // Slice 775 C1e (e): the answer is read in FullTapAsync, then acted on by OpenShelfCoverAsync
        Assert.Contains("ShelfTapResult.OpenPreview =>", SourceText.Read(Shelf));
        Assert.Contains("ShelfBooks.Build(", SourceText.Read(Shelf));
    }
}

// Slice 775 C4: the events of this part reach the Worker with the words it lists; each is checked where the app sends it.
public sealed class ShelfPreviewEventsTests
{
    // Slice 775 C1e (c): the page's side of the first part of the shelf, pinned from its source (the page builds only on a phone).
    [Fact]
    public void A_new_build_drops_a_pending_rest_before_it_makes_its_tiles_and_starts_the_new_one_after_the_edit()
    {
        string body = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs"), "ApplyBuiltShelf");

        int drop = body.IndexOf("DropShelfRest();", StringComparison.Ordinal);
        int tiles = body.IndexOf("ChildShelfTiles(", StringComparison.Ordinal);
        int edit = body.IndexOf("ApplyShelfEdit(built, stamps);", StringComparison.Ordinal);
        int start = body.IndexOf("StartShelfRest(stamps);", StringComparison.Ordinal);

        Assert.True(drop >= 0 && drop < tiles && tiles < edit && edit < start);
    }

    [Fact]
    public void Each_rest_batch_checks_the_generation_and_the_page_before_it_adds_and_the_rest_is_never_one_long_loop()
    {
        string part = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfFirstPart.cs");
        string batch = SourceText.BodyOf(part, "AppendRestBatch");
        string run = SourceText.BodyOf(part, "RunShelfRestAsync");

        Assert.True(batch.IndexOf("generation != _restGeneration", StringComparison.Ordinal) < batch.IndexOf("AppendRestTiles(rest)", StringComparison.Ordinal));
        Assert.Contains("Handler is null", batch);
        Assert.Contains("OnUiThreadAsync(() => more = AppendRestBatch(rest, generation))", run);
        Assert.Contains("await Task.Delay(RestTurnGapMs)", run);
        Assert.Contains("_items.Count > 0", SourceText.BodyOf(part, "FirstPartEnd"));
    }

    [Fact]
    public void The_time_of_each_add_counts_in_a_rest_turn_a_landed_cover_ends_in_one_rebuild_and_no_layout_swap_finishes_the_rest_at_once()
    {
        string part = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfFirstPart.cs");
        string turn = SourceText.BodyOf(part, "AppendRestTiles");

        Assert.True(turn.IndexOf("_tileSync.Append(_items, [tile]", StringComparison.Ordinal) > turn.IndexOf("rest.Make(", StringComparison.Ordinal));
        Assert.Contains("clock.ElapsedMilliseconds < RestBatchMs", turn);
        Assert.Contains("RequestShelfRefresh(true)", SourceText.BodyOf(part, "EndShelfRest"));
        Assert.DoesNotContain("FinishShelfRestNow", SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs"));
    }

    [Fact]
    public void A_cover_landing_during_the_rest_refreshes_the_shown_tiles_first_and_a_rebuild_still_wins()
    {
        string landed = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs"), "CoverLandedAsync");

        Assert.True(landed.IndexOf("RefreshShownCoversAsync()", StringComparison.Ordinal) < landed.IndexOf("RequestShelfRefresh(true)", StringComparison.Ordinal));
    }

    [Fact]
    public void A_preview_from_the_shelf_says_so_and_the_end_choice_is_one_of_the_two()
    {
        string shelf = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs");

        Assert.Contains("UsageDetail.PreviewFromShelf", shelf);
        Assert.Contains("PreviewStarted, preview.Item.Id, preview.Item.Language, preview.StartedFrom)", SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs"));
        Assert.Contains("StoreUsage.EndChoiceOf(choice)", SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs"));
        Assert.Equal(["back_to_books", "for_grown_ups"], Enum.GetValues<PreviewEndChoice>().Select(StoreUsage.EndChoiceOf));
    }

    [Fact]
    public void For_grown_ups_leaves_the_book_and_its_origin_for_the_page_the_store_opens()
    {
        string shelf = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs");
        string body = SourceText.BodyOf(shelf, "ForGrownUpsAsync");

        Assert.True(body.IndexOf("_gate.RequestAsync", StringComparison.Ordinal) < body.IndexOf("BookPageHandOff.Set(item.Id)", StringComparison.Ordinal));
        Assert.True(body.IndexOf("StoreOrigin.Hold.SetForBook(StoreOrigins.PreviewEnd, item.Id)", StringComparison.Ordinal) < body.IndexOf("_mode.SelectTab(CornerTab.Store)", StringComparison.Ordinal));
        Assert.Contains("TakeForBook(item.Id,", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs")); // book_page_opened with the origin preview_end
        Assert.Contains("BookPageHandOff.Take()", SourceText.Read("src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs"));
    }

    [Fact]
    public void A_preview_the_book_page_started_ends_back_there_and_does_not_lock()
    {
        string body = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs"), "PreviewChosenAsync");

        Assert.NotEmpty(body);
        Assert.DoesNotMatch(@"Lock\(|Enter\(|SelectTab|CloseBookPage|_gate", body);
    }

    [Fact]
    public void The_apps_origin_and_choice_lists_equal_the_Workers()
    {
        string worker = File.ReadAllText(Path.Combine(StarterBuilder.RepoRoot(), "worker", "events", "lists.ts"));

        Assert.Equal(StoreOrigins.All.Order(), Names(worker, "BOOK_PAGE_ORIGINS").Order());
        Assert.Equal(StoreUsage.PreviewEndChoices.Order(), Names(worker, "PREVIEW_END_CHOICES").Order());
        Assert.Equal(UsageDetail.PreviewStartedFrom.Order(), Names(worker, "PREVIEW_STARTED_FROM").Order());
    }

    [Fact]
    public void A_shelf_build_starts_a_bounded_number_of_cover_fetches_and_covers_landing_together_are_one_rebuild() // review 1, important finding 1
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs");
        string cover = SourceText.BodyOf(source, "StoreCoverPath");
        string landed = SourceText.BodyOf(source, "CoverLandedAsync");

        Assert.Contains("_coverBudget = CoverFetchesPerBuild;", SourceText.BodyOf(source, "ChildShelfTiles"));
        Assert.Contains("_coverBudget > 0", cover);
        Assert.True(cover.IndexOf("if (!cover.IsCompleted)", StringComparison.Ordinal) is var gate and > 0 && cover.IndexOf("_coverBudget--", StringComparison.Ordinal) > gate); // review 2: only a fetch still running costs budget; a cover already on disk costs none
        Assert.DoesNotContain("ShowCoverWhenInAsync", cover); // that one rebuilds the shelf for every single cover
        Assert.Contains("Interlocked.Exchange(ref _coverRefreshQueued, 1)", landed);
        Assert.Equal(1, Regex.Matches(landed, @"RequestShelfRefresh\(").Count);
        Assert.True(Regex.Match(source, @"CoverFetchesPerBuild = (\d+)").Groups[1].Value is { Length: > 0 } n && int.Parse(n) <= 30);
    }

    private static IEnumerable<string> Names(string source, string list) =>
        Regex.Matches(Regex.Match(source, "export const " + list + @" = \[(?<names>[^\]]*)\]").Groups["names"].Value, "\"([a-z_]+)\"").Select(match => match.Groups[1].Value);
}
