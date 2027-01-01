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
    public void The_shelfs_preview_code_names_no_price_plan_buy_or_outside_address()
    {
        string source = Regex.Replace(SourceText.Read(Shelf), @"//.*", string.Empty); // the comments say what is absent

        Assert.DoesNotMatch(@"Price|BuyAsync|BuyThis|Subscribe|Launcher\.|Browser\.|new Uri\(|https?:", source);
        Assert.DoesNotContain("LockedBookPrice", source);
    }

    // Slice 805: a tap on the shelf only reads (or, for a locked grown-ups tile, does nothing); no tap reaches the store, the lock or a preview from the shelf.
    [Fact]
    public void A_tap_on_the_shelf_never_reaches_the_grown_ups_lock_a_preview_or_a_download()
    {
        string gallery = SourceText.Read("src/Dino/DinoReader.App/GalleryPage.xaml.cs");
        string open = SourceText.BodyOf(gallery, "OpenTileAsync");

        Assert.NotEmpty(open);
        Assert.DoesNotMatch(@"_gate\b|RequestAsync|SelectTab|Preview|AddFromStoreAsync|DownloadAndOpen|\.Cover\b", open);
        Assert.Contains("ReadFromShelfAsync(tile.Story)", open);
        Assert.DoesNotMatch(@"OpenShelfCoverAsync|OpenShelfPreviewAsync|DownloadAndOpenAsync|ForGrownUpsAsync|ShelfPreviewChosenAsync", SourceText.Read(Shelf) + gallery);
    }
}

// Slice 775 C4: the events of this part reach the Worker with the words it lists; each is checked where the app sends it.
public sealed class ShelfPreviewEventsTests
{
    [Fact]
    public void The_preview_end_choice_is_one_of_the_two_and_the_reading_page_counts_where_the_preview_started()
    {
        Assert.Contains("PreviewStarted, preview.Item.Id, preview.Item.Language, preview.StartedFrom)", SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs"));
        Assert.Contains("StoreUsage.EndChoiceOf(choice)", SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs"));
        Assert.Equal(["back_to_books", "for_grown_ups"], Enum.GetValues<PreviewEndChoice>().Select(StoreUsage.EndChoiceOf));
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

    private static IEnumerable<string> Names(string source, string list) =>
        Regex.Matches(Regex.Match(source, "export const " + list + @" = \[(?<names>[^\]]*)\]").Groups["names"].Value, "\"([a-z_]+)\"").Select(match => match.Groups[1].Value);
}
