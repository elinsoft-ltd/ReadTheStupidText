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

    [Fact]
    public void The_filter_key_never_changes_with_the_story_language()
    {
        Assert.Equal(ShopStoryLanguage.FilterCacheLanguage(English), ShopStoryLanguage.FilterCacheLanguage(English));
        Assert.Equal(English, ShopStoryLanguage.FilterCacheLanguage(English));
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
