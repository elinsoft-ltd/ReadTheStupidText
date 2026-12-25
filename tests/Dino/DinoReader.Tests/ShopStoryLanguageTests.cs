using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 698 part A: the shop's book content follows the story language; app text and the filter key stay in the app language.</summary>
public class ShopStoryLanguageTests
{
    private const string Farsi = "fa";
    private const string English = "en";

    [Fact]
    public void English_app_with_a_Farsi_story_language_shows_Farsi_content()
    {
        Assert.Equal(Farsi, ShopStoryLanguage.ContentLanguage(Farsi, English));
    }

    [Fact]
    public void No_story_language_falls_back_to_the_app_language()
    {
        Assert.Equal(English, ShopStoryLanguage.ContentLanguage(null, English));
        Assert.Equal(English, ShopStoryLanguage.ContentLanguage(" ", English));
    }

    [Fact]
    public void The_title_cache_is_keyed_per_story_language_and_refreshes_on_a_switch()
    {
        string before = ShopStoryLanguage.TitleCacheLanguage(English, English);
        string after = ShopStoryLanguage.TitleCacheLanguage(Farsi, English);

        Assert.NotEqual(before, after);
        Assert.Equal(after, ShopStoryLanguage.TitleCacheLanguage(Farsi, English));
    }

    private static StoreItem Book() => new("pigs", "The Three Little Pigs", English, 1, 1, 5, 3, null, "https://x/pigs", Credits: "Retold by Ash",
        Titles: new Dictionary<string, string> { ["fa"] = "سه بچه خوک" },
        CreditsByLanguage: new Dictionary<string, string> { ["fa"] = "بازگویی از اش" },
        Blurbs: new Dictionary<string, string> { ["en"] = "Three pigs build houses.", ["fa"] = "سه خوک خانه می‌سازند." });

    [Fact]
    public void English_app_with_Farsi_story_language_gives_Farsi_title_credits_and_about_text()
    {
        ShopStoryLanguage.BookText text = ShopStoryLanguage.TextOf(Book(), Farsi, English);

        Assert.Equal(("سه بچه خوک", "بازگویی از اش", "سه خوک خانه می‌سازند."), (text.Title, text.Credits, text.Blurb));
    }

    [Fact]
    public void Switching_the_story_language_changes_only_the_book_words_and_back_again()
    {
        ShopStoryLanguage.BookText english = ShopStoryLanguage.TextOf(Book(), null, English);

        Assert.Equal(("The Three Little Pigs", "Retold by Ash", "Three pigs build houses."), (english.Title, english.Credits, english.Blurb));
        Assert.NotEqual(english, ShopStoryLanguage.TextOf(Book(), Farsi, English));
        Assert.Equal(english, ShopStoryLanguage.TextOf(Book(), English, English));
    }

    [Fact]
    public void A_book_with_nothing_in_the_story_language_keeps_its_English_words()
    {
        ShopStoryLanguage.BookText text = ShopStoryLanguage.TextOf(Book(), "de", English);

        Assert.Equal(("The Three Little Pigs", "Retold by Ash", "Three pigs build houses."), (text.Title, text.Credits, text.Blurb));
    }

    // Buttons, prices and the filter names are app text: their sources must not read the story language.
    [Theory]
    [InlineData("Store/StorePage.Filter.cs", "return LanguageChoice.Current() + \"|\"")]
    public void The_filter_key_reads_the_app_language_never_the_story_language(string file, string key)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

        Assert.Contains(key, source);
        Assert.DoesNotContain("StoryLanguages.", source[source.IndexOf("private string PanelKey()", StringComparison.Ordinal)..][..300]);
    }

    [Theory]
    [InlineData("StorePage.xaml.cs", "public string Title =>")]
    [InlineData("StorePage.xaml.cs", "public string Credits =>")]
    public void Only_the_book_words_of_a_row_read_the_story_language_not_the_app_text(string file, string member)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));
        string line = source.Split('\n').Single(l => l.Contains(member));

        Assert.Contains("ShopContentLanguage", line);
        foreach (string appText in new[] { "public string GetHint", "public string ProgressHint", "public string Detail" })
        {
            Assert.DoesNotContain("ShopContentLanguage", source.Split('\n').Single(l => l.Contains(appText)));
        }
    }

    [Fact]
    public void Farsi_titles_align_to_the_end_and_Latin_titles_to_the_start()
    {
        Assert.True(ShopStoryLanguage.AlignsEnd("سه بچه خوک"));
        Assert.False(ShopStoryLanguage.AlignsEnd("The Three Little Pigs"));
        Assert.False(ShopStoryLanguage.AlignsEnd(""));
    }

    // Android and iOS put an End-aligned label's text on the LEFT when the label is right to left, so a story-language text takes its direction from its own text and keeps Start.
    [Theory]
    [InlineData("Store/StoreCardView.cs", "_title.FlowDirection = UiFlow.ForText(row.Title);", "_title.HorizontalTextAlignment")]
    [InlineData("Store/StorePage.BookPage.cs", "BookTitle.FlowDirection = UiFlow.ForText(row.Title);", "BookTitle.HorizontalTextAlignment")]
    [InlineData("Store/StorePage.BookPage.cs", "BookBlurb.FlowDirection = UiFlow.ForText(BookBlurb.Text);", "BookBlurb.HorizontalTextAlignment")]
    [InlineData("GalleryPage.xaml", "FlowDirection=\"{Binding Title, Converter={x:Static local:TextFlowConverter.Instance}}\"", "{Binding TitleAlignment}")]
    public void A_story_language_text_takes_its_direction_from_its_own_text_and_keeps_start_alignment(string file, string direction, string alignment)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", file));

        Assert.Contains(direction, source);
        Assert.DoesNotContain(alignment, source);
    }

    [Fact]
    public void The_usage_event_counts_a_story_language_once_and_never_the_app_language()
    {
        var counted = new ShopStoryLanguage.Counted();

        Assert.False(counted.ShouldCount(English, English, true));
        Assert.True(counted.ShouldCount(Farsi, English, true));
        Assert.False(counted.ShouldCount(Farsi, English, true));
        Assert.True(counted.ShouldCount("de", English, true));
        Assert.False(counted.ShouldCount("", English, true));
    }

    [Fact]
    public void A_hidden_shop_never_counts_and_does_not_mark_the_language()
    {
        var counted = new ShopStoryLanguage.Counted();

        Assert.False(counted.ShouldCount(Farsi, English, false));
        Assert.True(counted.ShouldCount(Farsi, English, true));
    }

    [Fact]
    public void The_Worker_takes_store_story_language_about_no_book()
    {
        string source = WorkerEventsSource.Read(RepoRoot());

        Assert.Contains($"  {UsageEventName.StoreStoryLanguage}: {{ sources: [NO_BOOK], detail: emptyDetail }}", source);
        UsageEvent sent = UsageEvent.ForNoBook(UsageEventName.StoreStoryLanguage, Farsi, "", 1, "1.0", AppPlatform.Android, DateTimeOffset.UtcNow);
        Assert.Equal(("store_story_language", "none", "none", Farsi), (sent.Name, sent.Book, sent.Source, sent.Language));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ReadTheStupidText.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repo root (ReadTheStupidText.slnx) not found.");
    }
}
