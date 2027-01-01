using System.Text.RegularExpressions;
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

    // A row's title, credits and about text come from ShopStoryLanguage.TextOf (the code the tests above run): ShopText reads the story pick and the app language, TextFor builds the text from those two and reuses it only while the item, the pick and the app language are all unchanged; app text never reads the pick.
    [Theory]
    [InlineData("public string Title =>")]
    [InlineData("public string Credits =>")]
    public void The_book_words_of_a_row_come_from_TextOf_and_the_app_text_never_reads_the_story_language(string member)
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "StorePage.xaml.cs"));
        string[] lines = source.Split('\n');

        Assert.Contains("ShopText", lines.Single(l => l.Contains(member)));
        string shopText = lines.Single(l => l.Contains("public ShopStoryLanguage.BookText ShopText"));
        Assert.Contains("=> TextFor(StoryLanguages.Pick(), LanguageChoice.Current());", shopText);
        int start = source.IndexOf("private ShopStoryLanguage.BookText TextFor(string pick, string app)", StringComparison.Ordinal);
        string textFor = source[start..source.IndexOf("public bool TitleAlignsEnd", start, StringComparison.Ordinal)];
        Assert.Contains("if (_shopText is { } kept && ReferenceEquals(kept.Item, Item) && kept.Pick == pick && kept.App == app)", textFor);
        Assert.Contains("ShopStoryLanguage.BookText text = ShopStoryLanguage.TextOf(Item, pick, app,", textFor);
        Assert.Contains("_shopText = (Item, pick, app, text);", textFor);
        foreach (string appText in new[] { "public string GetHint", "public string ProgressHint", "public string Detail", "public string Meta" })
        {
            string line = lines.Single(l => l.Contains(appText));
            Assert.DoesNotContain("StoryLanguages.", line);
            Assert.DoesNotContain("ShopText", line.Replace("Title", string.Empty)); // GetHint and ProgressHint name the book by its Title only
        }
    }

    [Fact]
    public void The_book_page_reads_its_author_and_about_text_through_the_row_not_the_listing()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.BookPage.cs"));

        Assert.Contains("row.ShopText.Blurb", source);
        Assert.Contains("string credits = ShopStoryLanguage.AuthorLine(row.ShopText);", source);
        Assert.DoesNotContain("row.Credits", source);
        Assert.DoesNotContain("BlurbIn(", source);
        Assert.DoesNotContain("CreditsIn(", source);
    }

    [Fact]
    public void TextOf_takes_the_apps_own_title_rule_when_it_is_given()
    {
        ShopStoryLanguage.BookText text = ShopStoryLanguage.TextOf(Book(), "de", English, (_, language) => $"shipped-{language}");

        Assert.Equal("shipped-de", text.Title);
    }

    // Slice 698 part B.

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    public void The_shop_button_hides_with_one_story_language_and_shows_with_two(int count, bool shown)
    {
        Assert.Equal(shown, LanguagePick.ShopButtonShown(Enumerable.Range(0, count).Select(i => $"l{i}").ToList()));
    }

    [Fact]
    public void A_pick_of_the_language_already_shown_does_nothing()
    {
        Assert.Null(ShopStoryLanguage.PickToSave(Farsi, Farsi));
        Assert.Null(ShopStoryLanguage.PickToSave(Farsi, null));
        Assert.Equal(English, ShopStoryLanguage.PickToSave(Farsi, English));
    }

    [Fact]
    public void The_flags_line_leads_with_the_current_language_then_the_family_then_the_book_and_counts_the_rest()
    {
        string[] family = [English, Farsi, "de"];
        ShopStoryLanguage.FlagsLine line = ShopStoryLanguage.Flags(family, Farsi, ["en", "fr", "es", "it", "ja", "nl"]);

        Assert.Equal([Farsi, English, "de", "fr"], line.Shown);
        Assert.Equal(4, line.More); // fa, en, de, fr, es, it, ja, nl: eight, four shown
        ShopStoryLanguage.FlagsLine one = ShopStoryLanguage.Flags([English], English, [English]);
        Assert.Equal([English], one.Shown);
        Assert.Equal(0, one.More);
    }

    [Theory]
    [InlineData(1, PreviewSwitchKind.None)]
    [InlineData(2, PreviewSwitchKind.TwoWay)]
    [InlineData(3, PreviewSwitchKind.Menu)]
    public void A_preview_draws_the_two_way_switch_with_two_languages_and_the_flag_button_with_three(int languages, PreviewSwitchKind kind)
    {
        Assert.Equal(kind, LanguagePick.PreviewSwitchOf(languages));
    }

    [Fact]
    public void The_shop_and_preview_counts_are_a_closed_list_the_Worker_keeps_equal()
    {
        string lists = File.ReadAllText(Path.Combine(RepoRoot(), "worker", "events", "lists.ts"));
        string rules = WorkerEventsSource.Read(RepoRoot());

        Assert.Contains($"SHOP_LANGUAGE_WHERE = [\"{UsageDetail.ShopWhereHome}\", \"{UsageDetail.ShopWhereAllBooks}\", \"{UsageDetail.ShopWhereBookPage}\", \"{UsageDetail.ShopWherePreview}\", \"{UsageDetail.ShopWhereSearch}\", \"{UsageDetail.ShopWhereAuthor}\", \"{UsageDetail.ShopWhereAuthorPick}\"]", lists);
        Assert.Contains($"SHOP_LANGUAGE_OUTCOMES = [\"{UsageDetail.ShopSaved}\", \"{UsageDetail.ShopCancelled}\", \"{UsageDetail.ShopFailed}\"]", lists);
        Assert.Contains($"  {UsageEventName.ShopLanguagePick}: {{ sources: [NO_BOOK], detail: shopLanguagePickDetail }}", rules);
        Assert.Equal("home:saved", UsageDetail.ShopLanguagePick(UsageDetail.ShopWhereHome, UsageDetail.ShopSaved));
        UsageEvent sent = UsageEvent.ForNoBook(UsageEventName.ShopLanguagePick, Farsi, "preview:failed", 1, "1.0", AppPlatform.Android, DateTimeOffset.UtcNow);
        Assert.Equal(("shop_language_pick", "preview:failed"), (sent.Name, sent.Detail));
    }

    [Fact]
    public void Every_shop_language_choice_is_counted_where_it_is_made_and_the_event_is_documented()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string shop = File.ReadAllText(Path.Combine(app, "Store", "StorePage.ShopLanguage.cs"));
        string preview = File.ReadAllText(Path.Combine(app, "Reading", "ReadingPage.Preview.cs"));

        Assert.Contains("UsageEventName.ShopLanguagePick", shop);
        Assert.Contains("UsageDetail.ShopSaved", shop);
        Assert.Contains("UsageDetail.ShopCancelled", shop);
        Assert.Contains("UsageDetail.ShopWherePreview", preview);
        foreach (string doc in new[] { "PRIVACY.md", "STORE.md", Path.Combine("docs", "analytics", "events.md") })
        {
            Assert.Contains("shop_language_pick", File.ReadAllText(Path.Combine(RepoRoot(), doc)), StringComparison.Ordinal);
        }

        Assert.Contains("on the store&rsquo;s language button or on a preview&rsquo;s language switch", File.ReadAllText(Path.Combine(RepoRoot(), "site", "dino", "privacy.html")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_pick_is_saved_through_SetPick_and_the_shop_buttons_use_the_flag_button_rule()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string shop = File.ReadAllText(Path.Combine(app, "Store", "StorePage.ShopLanguage.cs"));
        string page = File.ReadAllText(Path.Combine(app, "StorePage.xaml.cs"));

        Assert.Contains("StoryLanguages.SetPick(language)", shop);
        Assert.Contains("LanguagePick.ShopButtonShown(all)", shop);
        Assert.Contains("StoryLanguageMenu.PickAsync(host, button", shop);
        Assert.Contains("BuildShopLanguageButtons();", page);
    }

    [Fact]
    public void The_gallery_header_button_is_the_shops_on_the_Store_home_and_the_home_draws_no_own_button_outside_two_panes()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string gallery = File.ReadAllText(Path.Combine(app, "GalleryPage.xaml.cs"));
        string shop = File.ReadAllText(Path.Combine(app, "Store", "StorePage.ShopLanguage.cs"));

        Assert.Contains("HeaderLanguage.Of(ShownTab", gallery);
        Assert.Contains("store.ChooseHeaderLanguageAsync(GalleryRoot, _languageButton)", gallery);
        Assert.Contains("_shelfHeader.SetFlagShop(", gallery);
        Assert.Contains("HeaderLanguage.StoreHomeOwnButton(TwoPanes", shop);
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

    // Slice 698 B device finding: the story-language redraw rebuilds the home's rows, so it gives their headings and "See all" the bold face again, as RenderStore does.
    [Fact]
    public void The_story_language_redraw_bolds_the_rebuilt_home_as_RenderStore_does()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "StorePage.xaml.cs"));
        int start = page.IndexOf("private void RedrawForStoryLanguage()", StringComparison.Ordinal);
        string redraw = page[start..page.IndexOf("private void CountShopStoryLanguage()", start, StringComparison.Ordinal)];

        Assert.Matches(@"RenderHome\(\);\s*DinoFonts\.ApplyBoldTree\(HomeStack\);", redraw);
    }

    [Fact]
    public void The_Worker_takes_store_story_language_about_no_book()
    {
        string source = WorkerEventsSource.Read(RepoRoot());

        Assert.Contains($"  {UsageEventName.StoreStoryLanguage}: {{ sources: [NO_BOOK], detail: emptyDetail }}", source);
        UsageEvent sent = UsageEvent.ForNoBook(UsageEventName.StoreStoryLanguage, Farsi, "", 1, "1.0", AppPlatform.Android, DateTimeOffset.UtcNow);
        Assert.Equal(("store_story_language", "none", "none", Farsi), (sent.Name, sent.Book, sent.Source, sent.Language));
    }

    // Slice 698 B5 and the high review's #5: the book page's author line is hidden when the story language has no credits.
    [Fact]
    public void The_author_line_is_empty_when_the_book_has_no_credits_and_never_a_language_name()
    {
        var bare = new StoreItem("owl", "Owl", English, 1, 1, 5, 3, null, "https://x/owl");

        Assert.Equal(string.Empty, ShopStoryLanguage.AuthorLine(ShopStoryLanguage.TextOf(bare, Farsi, English)));
        Assert.Equal("Retold by Ash", ShopStoryLanguage.AuthorLine(ShopStoryLanguage.TextOf(Book(), English, English)));
        Assert.Equal("بازگویی از اش", ShopStoryLanguage.AuthorLine(ShopStoryLanguage.TextOf(Book(), Farsi, English)));
    }

    [Fact]
    public void The_home_and_All_books_title_caches_are_keyed_by_the_story_language_in_the_page_code()
    {
        string store = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store");

        Assert.Contains("ShopStoryLanguage.TitleCacheLanguage(StoryLanguages.Pick()", File.ReadAllText(Path.Combine(store, "StorePage.Home.cs")));
        Assert.Contains("ShopStoryLanguage.TitleCacheLanguage(StoryLanguages.Pick()", File.ReadAllText(Path.Combine(store, "StorePage.AllBooks.cs")));
        Assert.NotEqual(ShopStoryLanguage.TitleCacheLanguage(null, English), ShopStoryLanguage.TitleCacheLanguage(Farsi, English));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("fa")]
    [InlineData("de")]
    public void App_text_stays_in_the_app_language_whatever_the_story_language_is(string? pick)
    {
        Assert.Equal(English, ShopStoryLanguage.AppTextLanguage(pick, English));
        Assert.Equal("fa", ShopStoryLanguage.AppTextLanguage(pick, "fa"));
    }

    [Fact]
    public void Every_page_reaches_the_same_stored_pick_for_the_same_choice()
    {
        string[] shown = [English, Farsi, "de"];

        foreach (string current in shown)
        {
            foreach (string picked in shown)
            {
                string? expected = current == picked ? null : picked;
                Assert.Equal(expected, ShopStoryLanguage.PickToSave(current, picked)); // home, All books, the book page and the preview all call this one rule
            }
        }
    }

    [Fact]
    public void The_preview_switch_counts_one_tap_for_a_choice()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Reading");

        Assert.DoesNotContain("UiControls.Pick", File.ReadAllText(Path.Combine(app, "PreviewLanguageSwitch.cs")).Split('\n').Single(l => l.Contains("Taps.AddLanguageTap")));
        Assert.Contains("UiUsage.Tap(UiControls.Language)", File.ReadAllText(Path.Combine(app, "ReadingPage.Preview.cs")));
    }

    // Slice 698 B4 device finding: the phone preview drew the Farsi title in a system font. ApplyTitle runs on load and on every language switch, the header layout on a fold or a resize.
    [Fact]
    public void The_preview_header_title_takes_the_face_of_its_own_script_at_18_and_a_shelf_book_keeps_its_own()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string layout = File.ReadAllText(Path.Combine(app, "Reading", "ReadingScreenLayout.cs"));
        string page = File.ReadAllText(Path.Combine(app, "ReadingPage.xaml.cs"));

        Assert.Matches(@"void ApplyPreviewTitleFont\(\)\s*\{\s*if \(_preview is null\)\s*\{\s*return;\s*\}\s*TitleLabel\.FontSize = PreviewHeaderTitleSize;\s*TitleLabel\.FontFamily = DinoFonts\.ForText\(TitleLabel\.Text, DinoFonts\.Ui\);\s*DinoFonts\.ApplyBold\(TitleLabel\);", layout);
        Assert.Matches(@"TitleLabel\.FontSize = split [^\r\n]*\s*ApplyPreviewTitleFont\(\);", layout);
        Assert.Matches(@"private void ApplyTitle\(string title, string language\)\s*\{\s*TitleLabel\.Text = title;[^}]*ApplyPreviewTitleFont\(\);[^}]*FitOverlayTransport\(\);", page);
    }

    // Slice 698 B5: the pick's rules (Core `StoryPick`) over a fake store; `StoryLanguages` hands it the preferences.
    private sealed class FakeStore
    {
        public string? Value;
        public StoryLanguageSet Set = StoryLanguageSet.Create(English, [Farsi]);

        public StoryPick Open() => new(() => Set, () => Value, v => Value = v, () => Value = null);
    }

    [Fact]
    public void A_pick_survives_a_restart_because_a_second_pick_over_the_same_store_reads_it()
    {
        var store = new FakeStore();
        store.Open().Set(Farsi);

        Assert.Equal(Farsi, store.Open().Reading());
    }

    [Fact]
    public void One_real_change_tells_every_subscriber_once_and_picking_the_shown_language_tells_nobody()
    {
        var store = new FakeStore();
        StoryPick pick = store.Open();
        var home = new List<string>();
        var shelf = new List<string>();
        pick.Changed += home.Add;
        pick.Changed += shelf.Add;

        pick.Set(Farsi);
        pick.Set(Farsi);
        pick.Set(English);
        pick.Set(English);

        Assert.Equal([Farsi, English], home);
        Assert.Equal([Farsi, English], shelf);
    }

    [Fact]
    public void A_pick_outside_the_set_reads_as_the_app_language_and_tells_nobody()
    {
        var store = new FakeStore();
        StoryPick pick = store.Open();
        int told = 0;
        pick.Changed += _ => told++;

        pick.Set("de");

        Assert.Equal((English, 0), (pick.Reading(), told));
    }

    [Fact]
    public void Saving_the_sides_forgets_a_pick_that_left_the_set_and_keeps_one_that_stayed()
    {
        var store = new FakeStore();
        StoryPick pick = store.Open();
        pick.Set(Farsi);

        pick.ForgetIfLeft(StoryLanguageSet.Create(English, [Farsi]));
        Assert.Equal(Farsi, store.Value);

        pick.ForgetIfLeft(StoryLanguageSet.Create(English, []));
        Assert.Null(store.Value);
    }

    [Fact]
    public void The_language_set_is_read_at_every_call_never_captured_once()
    {
        var store = new FakeStore();
        StoryPick pick = store.Open();
        pick.Set(Farsi);
        Assert.Equal(Farsi, pick.Reading());

        store.Set = StoryLanguageSet.Create("de", []);

        Assert.Equal("de", pick.Reading());
    }

    [Fact]
    public void A_pick_needs_all_four_delegates()
    {
        StoryLanguageSet set = StoryLanguageSet.Create(English, [Farsi]);

        Assert.Throws<ArgumentNullException>(() => new StoryPick(null!, () => null, _ => { }, () => { }));
        Assert.Throws<ArgumentNullException>(() => new StoryPick(() => set, null!, _ => { }, () => { }));
        Assert.Throws<ArgumentNullException>(() => new StoryPick(() => set, () => null, null!, () => { }));
        Assert.Throws<ArgumentNullException>(() => new StoryPick(() => set, () => null, _ => { }, null!));
    }

    [Fact]
    public void StoryLanguages_keeps_its_keys_and_hands_the_pick_rules_to_StoryPick()
    {
        string source = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "StoryLanguages.cs"));

        Assert.Contains("\"dino.story.sides\"", source);
        Assert.Contains("\"dino.story.reading\"", source);

        // The field that holds the StoryPick, whatever it is called; its read, write and remove all go through PickKey, whatever the lambda parameter is called.
        Match field = Regex.Match(source, @"static readonly StoryPick (\w+) = new\(\s*\w+,\s*\(\)\s*=>\s*Preferences\.Default\.Get\(PickKey,\s*\(string\?\)null\),\s*\w+\s*=>\s*Preferences\.Default\.Set\(PickKey,\s*\w+\),\s*\(\)\s*=>\s*Preferences\.Default\.Remove\(PickKey\)\s*\);");
        Assert.True(field.Success, "StoryPick must be built with a read, a write and a remove that all use PickKey");
        string rules = Regex.Escape(field.Groups[1].Value);
        Assert.Matches(rules + @"\.Set\(\w+\)", source);
        Assert.Matches(rules + @"\.ForgetIfLeft\(\w+\);", source);
        Assert.Matches(rules + @"\.Changed \+= \(?(\w+)\)? => PickChanged\?\.Invoke\(\1\);", source);
    }

    [Fact]
    public void The_shop_redraw_covers_the_home_All_books_and_an_open_book_page()
    {
        string page = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "StorePage.xaml.cs"));
        int start = page.IndexOf("private void RedrawForStoryLanguage()", StringComparison.Ordinal);
        string redraw = page[start..page.IndexOf("private void CountShopStoryLanguage()", start, StringComparison.Ordinal)];

        Assert.Contains("RenderHome();", redraw);
        Assert.Contains("RenderAllBooksIfOpen();", redraw);
        Assert.Matches(@"if \(_bookOpen && _bookRow is \{ \} row\)\s*\{\s*FillBookHeader\(row\);\s*RefreshBookPage\(\);", redraw);
        Assert.Contains("MainThread.BeginInvokeOnMainThread(RedrawForStoryLanguage)", page);
    }

    [Fact]
    public void The_shelf_redraws_its_button_and_titles_on_a_pick_and_both_pages_subscribe_and_unsubscribe()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string gallery = File.ReadAllText(Path.Combine(app, "GalleryPage.xaml.cs"));
        string store = File.ReadAllText(Path.Combine(app, "StorePage.xaml.cs"));
        int start = gallery.IndexOf("private void OnStoryPickChanged(string language)", StringComparison.Ordinal);
        string handler = gallery[start..gallery.IndexOf("RequestShelfCheckAsync() =>", start, StringComparison.Ordinal)];

        Assert.Contains("ApplyLanguageButton();", handler);
        Assert.Contains("RequestShelfCheckAsync", handler);
        foreach (string page in new[] { gallery, store })
        {
            Assert.Contains("StoryLanguages.PickChanged += OnStoryPickChanged;", page);
            Assert.Contains("StoryLanguages.PickChanged -= OnStoryPickChanged;", page);
        }
    }

    [Theory]
    [InlineData("Store/StorePage.ShopLanguage.cs", "StoryLanguages.SetPick(language)")]
    [InlineData("Reading/ReadingPage.Preview.cs", "SwitchLanguageAsync(")]
    [InlineData("Reading/StoryLanguageChoice.cs", "StoryLanguages.SetPick(language)")]
    [InlineData("GalleryPage.xaml.cs", "StoryLanguages.SetPick(picked)")]
    public void The_shop_the_preview_and_the_shelf_save_the_pick_only_through_StoryLanguages_SetPick(string file, string call)
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string source = File.ReadAllText(Path.Combine(app, file));

        Assert.Contains(call, source);
        Assert.DoesNotContain("dino.story.reading", source);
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

    // Slice 698 part C: on the Duo the language buttons and the preview's switch move to the right screen; the same objects move (never a second button), so each keeps the tap, the count and the pick it already had.
    [Fact]
    public void The_Duo_moves_the_same_language_buttons_and_never_builds_a_second_one()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string panes = File.ReadAllText(Path.Combine(app, "Store", "StorePage.Panes.cs"));
        string shop = File.ReadAllText(Path.Combine(app, "Store", "StorePage.ShopLanguage.cs"));

        Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(shop, "NewShopLanguageButton\\(\"").Count); // home, All books, book page, search and author (Slice 776): built once each, in the constructor
        Assert.DoesNotContain("new StoryLanguageButton", panes, StringComparison.Ordinal);
        Assert.Contains("Grid.SetColumn(_bookLanguage, two ? 2 : 0)", panes, StringComparison.Ordinal);
        Assert.Contains("Grid.SetColumn(MemberBadgeRow, two ? 2 : 0)", panes, StringComparison.Ordinal); // the home's button rides in this row
        Assert.Contains("AllBooksPage.MoveInto(_allBooksLanguage)", panes, StringComparison.Ordinal);
    }

    // Slice 780 A5: a phone keeps its first sizes, so only the constructor places the button there; both places use the one helper and the page's own side.
    [Fact]
    public void The_book_page_language_button_takes_the_pages_own_side_from_one_helper()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string panes = File.ReadAllText(Path.Combine(app, "Store", "StorePage.Panes.cs"));
        string shop = File.ReadAllText(Path.Combine(app, "Store", "StorePage.ShopLanguage.cs"));

        Assert.Contains("PlaceBookLanguage(TwoPanes);", shop, StringComparison.Ordinal);
        Assert.Contains("\tPlaceBookLanguage(two);", panes, StringComparison.Ordinal);
        Assert.Contains("new Thickness(0, ShopButtonTop, _sizes.BookSide, 0)", panes[panes.IndexOf("private void PlaceBookLanguage(bool two)", StringComparison.Ordinal)..], StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(shop + panes, "_bookLanguage\\.Margin\\s*=")); // nobody else sets its margin
    }

    // A book page in two panes has a pane with no covers: MaxBy over an empty list of tuples throws, so the [StoreDuo] line reads it as 0/0.
    [Fact]
    public void The_Duo_log_line_reads_a_pane_without_covers_as_none()
    {
        string panes = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App", "Store", "StorePage.Panes.cs"));

        Assert.Contains("left.DefaultIfEmpty().MaxBy", panes, StringComparison.Ordinal);
        Assert.Contains("right.DefaultIfEmpty().MaxBy", panes, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Duo_preview_switch_keeps_the_same_pick_callback_and_the_close_button_its_tap()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string layout = File.ReadAllText(Path.Combine(app, "Reading", "ReadingScreenLayout.cs"));

        Assert.Contains("new PreviewLanguageSwitch(_readable, OnPreviewSwitchPickedAsync, duo)", layout, StringComparison.Ordinal);
        Assert.DoesNotContain("new Border", layout[layout.IndexOf("private void PlaceDuoClose", StringComparison.Ordinal)..layout.IndexOf("private const double PreviewTrailingSpacing", StringComparison.Ordinal)], StringComparison.Ordinal); // the back button is moved, not rebuilt
    }

    // Slice 750 R2: the shop's app text is never read through the story language, so a regression that did would fail here (the one-line rule above cannot).
    [Fact]
    public void No_app_resource_in_the_shop_is_chosen_by_the_story_language()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string[] files = [Path.Combine(app, "StorePage.xaml.cs"), .. Directory.GetFiles(Path.Combine(app, "Store"), "StorePage.*.cs")]; // every part of the page, also a later one
        foreach (string file in files)
        {
            // By statement, not by line: a call split over two lines is still one statement.
            foreach (string statement in File.ReadAllText(file).Split(';').Where(l => l.Contains("AppResources.", StringComparison.Ordinal)))
            {
                Assert.DoesNotContain("StoryLanguages.", statement, StringComparison.Ordinal);
                Assert.DoesNotContain("ShopContentLanguage", statement, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void The_shelfs_flag_tap_is_counted_and_the_shop_path_is_not_counted_twice()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string gallery = File.ReadAllText(Path.Combine(app, "GalleryPage.xaml.cs"));
        string menu = gallery[gallery.IndexOf("private async Task OpenLanguageMenuAsync", StringComparison.Ordinal)..];
        menu = menu[..menu.IndexOf("private void ApplyLanguageButton", StringComparison.Ordinal)];

        Assert.Equal(1, menu.Split("UiUsage.Tap(UiControls.Language)").Length - 1);
        Assert.True(menu.IndexOf("ChooseHeaderLanguageAsync", StringComparison.Ordinal) < menu.IndexOf("UiUsage.Tap(UiControls.Language)", StringComparison.Ordinal)); // the shop branch returns first and counts in its own path
    }

    [Fact]
    public void A_fold_with_a_book_page_open_redraws_the_home_button_and_the_title_fit_counts_the_shop_buttons_own_width()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        Assert.Contains("ApplyShopLanguageButtons();", File.ReadAllText(Path.Combine(app, "Store", "StorePage.Panes.cs")));
        string header = File.ReadAllText(Path.Combine(app, "ShelfHeader.cs"));
        Assert.Contains("_flagShop ? _flag.Width : 0", header);
        Assert.Matches(@"_flag\.SizeChanged \+= [^;]*FitWhenFlagChanged\(\)", header); // the button is laid out after the first Fit, so its width re-fits the title
    }

    [Fact]
    public void The_bold_pass_runs_before_the_pages_leave_the_tree_and_every_show_path_applies_its_own_dynamic_words()
    {
        string app = Path.Combine(RepoRoot(), "src", "Dino", "DinoReader.App");
        string page = File.ReadAllText(Path.Combine(app, "StorePage.xaml.cs"));
        Assert.True(page.IndexOf("DinoFonts.ApplyBoldTree(this);", StringComparison.Ordinal) < page.IndexOf("DeferHiddenPages();", StringComparison.Ordinal), "the first bold pass reaches every deferred page while it is still in the tree");
        foreach ((string file, string root) in new[] { ("StorePage.AllBooks.cs", "AllBooksChips"), ("StorePage.BookPage.cs", "BookPage"), ("StorePage.DinoPlus.cs", "PlusPage"), ("StorePage.Filter.cs", "FilterSheetCard") })
        {
            Assert.Contains($"DinoFonts.ApplyBoldTree({root})", File.ReadAllText(Path.Combine(app, "Store", file)));
        }
    }
}
