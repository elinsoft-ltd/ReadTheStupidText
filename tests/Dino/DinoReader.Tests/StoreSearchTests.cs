using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 776 A2, A5: the comparing form, where a match sits in the shown text, and what the store's search finds in the user's own story languages.
public class StoreSearchTests
{
    private const string Ashkan = "Ashkan Sirous";
    private const string AshkanFa = "اشکان سیروس";

    private static StoreItem Item(string id, string title, string language = "en", string? author = null, Dictionary<string, string>? titles = null, Dictionary<string, Dictionary<string, string>>? names = null, bool readable = true) =>
        new(id.PadLeft(32, '0'), title, language, readable ? 1 : 999, 1, 10, 5, null, "/d", null, 3, 5, author, titles, Authors: author is null ? null : [author], AuthorTranslations: names?.ToDictionary(entry => entry.Key, entry => (IReadOnlyDictionary<string, string>)entry.Value));

    private static readonly Dictionary<string, Dictionary<string, string>> AshkanNames = new() { [Ashkan] = new() { ["en"] = Ashkan, ["fa"] = AshkanFa } };

    private static readonly StoreItem[] Books =
    [
        Item("1", "The Ant and the Grasshopper", author: "Aesop"),
        Item("2", "Giant Peaches", author: "Anthony Example"),
        Item("3", "Anthony's Picnic", author: "Anthony Example"),
        Item("4", "Moon Fox", titles: new() { ["fa"] = "روباه ماه", ["de"] = "Mondfuchs" }, author: Ashkan, names: AshkanNames),
        Item("5", "Old Story", author: "Traditional"),
    ];

    private static string Shown(string text, SearchText.Mark? mark) => mark is { } m ? text.Substring(m.Start, m.Length) : string.Empty;

    [Fact]
    public void Ash_and_the_Farsi_letters_both_find_the_writer_with_English_and_Farsi()
    {
        foreach (string typed in new[] { "ash", "اش" })
        {
            StoreSearch.Result result = StoreSearch.Run(Books, typed, ["en", "fa"]);
            StoreSearch.AuthorHit hit = Assert.Single(result.Authors);
            Assert.Equal(Ashkan, hit.Writer);
            Assert.Equal(1, hit.BookCount);
        }
    }

    [Fact]
    public void A_match_in_the_other_language_name_still_finds_the_writer_and_the_shown_name_follows_the_first_language()
    {
        StoreSearch.AuthorHit hit = Assert.Single(StoreSearch.Run(Books, "اش", ["fa", "en"]).Authors);
        Assert.Equal(AshkanFa, hit.Shown);
        Assert.Equal(Ashkan, hit.Original);
        Assert.Equal("اش", Shown(hit.Shown, hit.ShownMark));
        Assert.Null(hit.OriginalMark);
    }

    [Fact]
    public void Ant_finds_The_Ant_and_Anthony_but_not_Giant()
    {
        StoreSearch.Result result = StoreSearch.Run(Books, "ant", ["en"]);
        Assert.Equal(["Anthony's Picnic", "The Ant and the Grasshopper"], result.Stories.Select(hit => hit.Title)); // a title that starts with the words first
        Assert.Equal("Ant", Shown("The Ant and the Grasshopper", result.Stories[1].Mark));
        Assert.Equal("Anthony Example", Assert.Single(result.Authors).Writer);
        Assert.Equal(2, result.Authors[0].BookCount);
    }

    [Fact]
    public void A_language_the_user_does_not_have_is_not_searched()
    {
        Assert.True(StoreSearch.Run(Books, "Mondfuchs", ["en", "fa"]).IsEmpty);
        Assert.Single(StoreSearch.Run(Books, "Mondfuchs", ["en", "de"]).Stories);
        Assert.True(StoreSearch.Run(Books, "روباه", ["en"]).IsEmpty);
        StoreSearch.StoryHit found = Assert.Single(StoreSearch.Run(Books, "روباه", ["en", "fa"]).Stories);
        Assert.Equal("fa", found.Language);
        Assert.Equal("روباه", Shown(found.Title, found.Mark));
    }

    [Fact]
    public void Traditional_is_not_a_writer_and_a_book_that_cannot_be_read_is_never_found()
    {
        Assert.Empty(StoreSearch.Run(Books, "trad", ["en"]).Authors);
        Assert.True(StoreSearch.Run([Item("9", "Future Tale", readable: false)], "future", ["en"]).IsEmpty);
    }

    [Fact]
    public void Nothing_typed_or_only_marks_finds_nothing()
    {
        foreach (string typed in new[] { "", "  ", "\u064E\u064F", null! })
        {
            Assert.True(StoreSearch.Run(Books, typed, ["en"]).IsEmpty);
        }
    }

    [Fact]
    public void A_writer_without_names_is_found_by_the_one_name()
    {
        StoreSearch.AuthorHit hit = Assert.Single(StoreSearch.Run(Books, "aes", ["en", "fa"]).Authors);
        Assert.Equal("Aesop", hit.Shown);
        Assert.Null(hit.Original);
    }

    [Theory]
    [InlineData("كي", "کی")]
    [InlineData("ك", "ک")]
    [InlineData("آب", "اب")]
    [InlineData("مدرسة", "مدرسه")]
    [InlineData("Café", "cafe")]
    [InlineData("İstanbul", "istanbul")]
    [InlineData("ISPARTA", "ısparta")]
    public void Forms_of_one_letter_are_the_same_for_comparing(string one, string other)
    {
        Assert.Equal(SearchText.Fold(other).Text, SearchText.Fold(one).Text);
        Assert.NotNull(SearchText.Find($"x {one}", other, false));
    }

    [Fact]
    public void An_accent_typed_or_left_out_finds_the_same()
    {
        Assert.NotNull(SearchText.Find("Crème brûlée", "creme", false));
        Assert.NotNull(SearchText.Find("Creme brulee", "crème", false));
        Assert.NotNull(SearchText.Find("Crème brûlée", "brûl", false));
    }

    [Fact]
    public void Persian_and_Arabic_spellings_find_the_same_book()
    {
        StoreItem[] fa = [Item("7", "Fox", "fa", titles: new() { ["fa"] = "کیک شکلاتی" })];
        Assert.Single(StoreSearch.Run(fa, "كي", ["fa"]).Stories);
        Assert.Single(StoreSearch.Run(fa, "کی", ["fa"]).Stories);
    }

    [Fact]
    public void A_half_space_starts_a_word()
    {
        Assert.NotNull(SearchText.Find("کتاب\u200Cخانه", "خانه", false));
        Assert.Null(SearchText.Find("کتابخانه", "خانه", false));
    }

    [Fact]
    public void Chinese_and_Japanese_match_anywhere_and_other_languages_only_at_word_starts()
    {
        Assert.NotNull(SearchText.Find("小兔子的月亮", "兔子", SearchText.SearchesAnywhere("zh")));
        Assert.Null(SearchText.Find("Giant", "ant", SearchText.SearchesAnywhere("en")));
        StoreItem[] zh = [Item("8", "Moon", titles: new() { ["zh"] = "小兔子的月亮" })];
        Assert.Equal("兔子", Shown("小兔子的月亮", Assert.Single(StoreSearch.Run(zh, "兔子", ["en", "zh"]).Stories).Mark));
    }

    [Fact]
    public void Chinese_or_Japanese_in_the_story_languages_does_not_let_other_names_match_mid_word()
    {
        Dictionary<string, Dictionary<string, string>> names = new() { [Ashkan] = new() { ["en"] = Ashkan, ["fa"] = AshkanFa, ["ja"] = "アシュカン・シルス" } };
        StoreItem[] books = [Item("7", "Moon", author: Ashkan, names: names)];
        foreach (string[] languages in new string[][] { ["en", "zh"], ["zh", "en"], ["ja", "fa"], ["fa", "ja"] })
        {
            Assert.Empty(StoreSearch.Run(books, "irous", languages).Authors);
            Assert.Single(StoreSearch.Run(books, "sir", languages).Authors);
        }

        Assert.Empty(StoreSearch.Run(books, "یروس", ["fa", "ja"]).Authors);
        Assert.Single(StoreSearch.Run(books, "カン", ["ja", "en"]).Authors);
        Assert.Single(StoreSearch.Run(books, "カン", ["en", "ja"]).Authors);
    }

    [Fact]
    public void A_Hindi_vowel_sign_does_not_start_a_word()
    {
        Assert.Null(SearchText.Find("कहानी", "नी", false)); // after the sign aa
        Assert.Null(SearchText.Find("किताब", "ताब", false)); // after the sign i
        Assert.NotNull(SearchText.Find("चाँद की कहानी", "कहा", false));
        Assert.NotNull(SearchText.Find("कहानी", "कहा", false));
    }

    [Theory]
    [InlineData("en", "{0} and {1}", "English", "English")]
    [InlineData("en", "{0} and {1}", "English|فارسی", "English and فارسی")]
    [InlineData("de", "{0} und {1}", "Deutsch|English|Norsk", "Deutsch, English und Norsk")]
    [InlineData("fa", "{0} و {1}", "فارسی|English|Deutsch", "فارسی\u060C English و Deutsch")]
    [InlineData("ar", "{0} و{1}", "العربية|English|Deutsch", "العربية\u060C English وDeutsch")]
    [InlineData("ja", "{0}と{1}", "日本語|English|中文", "日本語\u3001Englishと中文")]
    [InlineData("zh-Hans", "{0}和{1}", "中文|English|日本語", "中文\u3001English和日本語")]
    public void The_searched_languages_are_joined_for_the_app_s_language(string appLanguage, string andPattern, string names, string expected) =>
        Assert.Equal(expected, StoreSearch.ListOf(names.Split('|'), andPattern, appLanguage));

    [Theory]
    [InlineData("Crème brûlée", "brule", "brûlé")] // accents are not typed
    [InlineData("Crème brûlée", "BRUL", "brûl")]
    [InlineData("Cre\u0300me brûlée", "creme", "Cre\u0300me")] // a decomposed accent stays inside the mark
    [InlineData("Straße", "strass", "Straß")] // one letter folds to two
    [InlineData("İstanbul ışık", "isik", "ışık")] // dotted and dotless i
    [InlineData("مدرسة کوچک", "مدرسه", "مدرسة")] // te marbuta
    [InlineData("سَلام دوست", "سلام", "سَلام")] // vowel marks inside the text
    [InlineData("Ørsted og Ærø", "aer", "Ær")] // one letter for two
    public void The_mark_points_at_the_right_letters_of_the_shown_text(string shown, string typed, string expected)
    {
        SearchText.Mark? mark = SearchText.Find(shown, typed, false);
        Assert.NotNull(mark);
        Assert.Equal(expected, Shown(shown, mark));
    }

    [Fact]
    public void The_list_s_author_names_are_read_and_a_bad_one_is_dropped_alone()
    {
        const string json = """
            {"stories":[{"id":"0123456789abcdef0123456789abcdef","title":"T","language":"en","schemaVersion":1,"version":1,"downloadUrl":"/d","author":"Ann Writer","authors":["Ann Writer"],
            "authorNames":{"Ann Writer":{"fa":"آن","xx":"no","de":"  ","en":7}}},
            {"id":"fedcba9876543210fedcba9876543210","title":"U","language":"en","schemaVersion":1,"version":1,"downloadUrl":"/d","authorNames":"nonsense"},
            {"id":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","title":"V","language":"en","schemaVersion":1,"version":1,"downloadUrl":"/d"}]}
            """;
        IReadOnlyList<StoreItem> items = StoreCatalog.Parse(json);
        Assert.Equal(3, items.Count);
        Assert.Equal("آن", items[0].AuthorNameIn("ann writer", "fa"));
        Assert.Null(items[0].AuthorNameIn("Ann Writer", "de"));
        Assert.Null(items[0].AuthorNameIn("Ann Writer", "en"));
        Assert.Null(items[1].AuthorTranslations);
        Assert.Null(items[2].AuthorTranslations);
    }

    // Review #1: the list carries `writerNames` for the publish check; this app version reads past it.
    [Fact]
    public void A_top_level_field_the_app_does_not_know_is_ignored()
    {
        const string json = """
            {"stories":[{"id":"0123456789abcdef0123456789abcdef","title":"B","language":"en","schemaVersion":1,"version":1,"downloadUrl":"/d"}],"writerNames":{"Di Writer":{"fa":"x"}}}
            """;

        Assert.Single(StoreCatalog.Parse(json, out int skipped));
        Assert.Equal(0, skipped);
    }
}

// Slice 776 A4: the two search counts carry an outcome only, never the typed words.
public class StoreSearchUsageTests
{
    private static readonly StoreItem[] Books = [new("0123456789abcdef0123456789abcdef", "Moon Fox", "en", 1, 1, 10, 5, null, "/d", Author: "Ann Writer", Authors: ["Ann Writer"])];

    [Fact]
    public void Each_settled_search_is_counted_once_as_found_or_nothing_and_nothing_typed_is_not_counted()
    {
        StoreSearchCounter counter = new();
        Assert.Null(counter.Settled("", StoreSearch.Empty));
        Assert.Equal(StoreUsage.SearchFound, counter.Settled("moon", StoreSearch.Run(Books, "moon", ["en"])));
        Assert.Null(counter.Settled(" moon ", StoreSearch.Run(Books, "moon", ["en"])));
        Assert.Equal(StoreUsage.SearchNothing, counter.Settled("zzz", StoreSearch.Run(Books, "zzz", ["en"])));
        Assert.Equal(StoreUsage.SearchFound, counter.Settled("moon", StoreSearch.Run(Books, "moon", ["en"])));
    }

    [Theory]
    [InlineData("moon")]
    [InlineData("ann")]
    [InlineData("secretwords")]
    [InlineData("اش")]
    public void No_typed_text_is_in_a_search_detail(string typed)
    {
        string? detail = new StoreSearchCounter().Settled(typed, StoreSearch.Run(Books, typed, ["en"]));
        Assert.Contains(detail, StoreUsage.SearchResults);
        Assert.DoesNotContain(typed, detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(typed, UsageEventName.StoreSearch + UsageEventName.StoreSearchTapped + string.Concat(StoreUsage.SearchTaps), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_app_s_words_equal_the_Worker_s_lists_and_rules()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "worker", "events", "lists.ts")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("repo root not found");
        }

        string lists = File.ReadAllText(Path.Combine(root, "worker", "events", "lists.ts"));
        string dino = File.ReadAllText(Path.Combine(root, "worker", "events", "dino.ts"));
        Assert.Contains($"STORE_SEARCH_RESULTS = [{string.Join(", ", StoreUsage.SearchResults.Select(word => $"\"{word}\""))}]", lists);
        Assert.Contains($"STORE_SEARCH_TAPS = [{string.Join(", ", StoreUsage.SearchTaps.Select(word => $"\"{word}\""))}]", lists);
        Assert.Contains($"  {UsageEventName.StoreSearch}: {{ sources: [NO_BOOK], detail: detailIn(STORE_SEARCH_RESULTS) }}", dino);
        Assert.Contains($"  {UsageEventName.StoreSearchTapped}: {{ sources: [NO_BOOK, SHELF_SOURCE]", dino);
        Assert.Contains($"STORE_SEARCH_FROM = [{string.Join(", ", StoreUsage.SearchOpenedFrom.Select(word => $"\"{word}\""))}]", lists);
        Assert.Contains($"  {UsageEventName.StoreSearchOpened}: {{ sources: [NO_BOOK], detail: detailIn(STORE_SEARCH_FROM) }}", dino);
    }

    [Fact]
    public void The_search_page_counts_its_opening_and_has_its_language_button()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");

        Assert.Contains("_usage.RecordGeneral(UsageEventName.StoreSearchOpened, UsageEvent.NoLanguage, from);", SourceText.BodyOf(page, "OpenSearch"));
        Assert.Contains("ReferenceEquals(sender, StoreSearchAllPress) ? StoreUsage.SearchFromAllBooks : StoreUsage.SearchFromHome", page);
        Assert.Contains("RenderSearch();", SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml.cs"), "RedrawForStoryLanguage"));
        Assert.Contains("|| _searchOpen", SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml.cs"));
        Assert.Contains("search: SearchPage.IsVisible", SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml.cs"), "SyncCoveredPages"));
        Assert.Contains("UsageDetail.ShopWhereSearch", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs"));
    }

    [Fact]
    public void A_result_draws_the_card_s_pill_which_follows_the_row()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");

        Assert.Contains("new StoreCardView.Pill(row)", SourceText.BodyOf(page, "StoryRow"));
        Assert.Contains("SemanticProperties.DescriptionProperty, new Binding(nameof(StoreRow.CardDescription), source: row)", SourceText.BodyOf(page, "StoryRow"));
        string card = SourceText.Read("src/Dino/DinoReader.App/Store/StoreCardView.cs");
        Assert.Contains("_row.PropertyChanged += OnRowChanged;", card);
        Assert.Contains("_row.PropertyChanged -= OnRowChanged;", card);
    }

    // Slice 776 part B: a tapped author opens the author page (OpenWriter only counts the tap and hands over); that page puts the keyboard down and closes the language list.
    [Fact]
    public void A_tapped_author_opens_the_author_page_with_the_keyboard_down_and_the_language_list_closed()
    {
        string search = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");
        string author = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs"), "OpenAuthor");

        Assert.Contains("OpenAuthor(writer, StoreUsage.AuthorFromSearch);", SourceText.BodyOf(search, "OpenWriter"));
        Assert.Contains("HideSearchKeyboard();", author);
        Assert.Contains("StoryLanguageMenu.DismissOpen(StoreRoot);", author);
    }

    [Theory]
    [InlineData("OpenSearchedStory")]
    public void A_tapped_result_puts_the_keyboard_down(string method)
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");

        Assert.Contains("HideSearchKeyboard();", SourceText.BodyOf(page, method));
        Assert.Contains("SearchEntry.HideSoftInputAsync(", SourceText.BodyOf(page, "HideSearchKeyboard"));
    }

    // Every way out of the search (the header's Back, Android Back, Esc, a tab change, a lock) ends in CloseSearch; Unfocus alone left Android's keyboard up over All books.
    [Fact]
    public void Leaving_the_search_puts_the_keyboard_down()
    {
        string close = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs"), "CloseSearch");

        Assert.Matches(@"HideSearchKeyboard\(\);[\s\S]*SearchPage\.IsVisible = false;", close);
        Assert.DoesNotContain("SearchEntry.Unfocus();", close);
    }

    // Clear empties the field, which hides the pressed button: Windows then left the focus on the results. The field is focused before that and once more after it.
    [Fact]
    public void Clear_leaves_the_keyboard_in_the_search_field()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");

        Assert.Matches(@"SearchEntry\.Focus\(\);[\s\S]*SearchEntry\.Text = string\.Empty;\s*Dispatcher\.Dispatch\(RefocusSearchField\);", SourceText.BodyOf(page, "OnSearchClearClicked"));
        Assert.Matches(@"if \(_searchOpen\)\s*\{\s*SearchEntry\.Focus\(\);", SourceText.BodyOf(page, "RefocusSearchField"));
    }

    // The field is set in the home field's font (Fredoka), a script Fredoka lacks in its own one: an Entry takes no font from the app's Label style.
    [Theory]
    [InlineData("OpenSearch")]
    [InlineData("OnSearchTextChanged")]
    public void The_search_field_takes_the_app_s_font(string method)
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");

        Assert.Contains("ApplySearchFont();", SourceText.BodyOf(page, method));
        Assert.Contains("SearchEntry.FontFamily = DinoFonts.ForText(string.IsNullOrEmpty(SearchEntry.Text) ? SearchEntry.Placeholder : SearchEntry.Text, DinoFonts.Ui);", SourceText.BodyOf(page, "ApplySearchFont"));
    }

    // The search pill draws the only frame: the field inside it has no underline (Android) and no border (iOS, Windows).
    [Fact]
    public void The_search_field_has_no_platform_frame()
    {
        Assert.Contains("<local:BorderlessEntry x:Name=\"SearchEntry\"", SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml"));
        string field = SourceText.Read("src/Dino/DinoReader.App/BorderlessEntry.cs");
        Assert.Contains("handler.PlatformView.Background = null;", field);
        Assert.Contains("UITextBorderStyle.None", field);
        Assert.Contains("TextControlBorderThemeThicknessFocused", field);
    }

    [Fact]
    public void Back_closes_an_open_language_list_and_stays_in_the_search()
    {
        string back = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs"), "HandleSearchBack");

        Assert.Matches(@"if \(!StoryLanguageMenu\.DismissOpen\(StoreRoot\)\)\s*\{\s*LeaveSearch\(\);\s*\}\s*return true;", back);
    }

    [Fact]
    public void Back_closes_an_open_language_list_and_stays_on_the_author_page()
    {
        string back = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs"), "HandleAuthorBack");

        Assert.Matches(@"if \(!StoryLanguageMenu\.DismissOpen\(StoreRoot\)\)\s*\{\s*CloseAuthorTop\(\);\s*\}\s*return true;", back);
    }

    [Fact]
    public void Leaving_the_author_page_by_its_header_closes_the_language_list_first()
    {
        string header = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs"), "OnAuthorBackClicked");

        Assert.Matches(@"StoryLanguageMenu\.DismissOpen\(StoreRoot\);[\s\S]*CloseAuthorTop\(\);", header);
    }

    [Theory]
    [InlineData("OnSearchBackClicked")]
    [InlineData("OpenSearchedStory")]
    [InlineData("CloseSearch")]
    public void Leaving_the_search_another_way_closes_the_language_list(string method)
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs");

        Assert.Contains("StoryLanguageMenu.DismissOpen(StoreRoot);", SourceText.BodyOf(page, method));
    }

    [Fact]
    public void Two_panes_hide_the_line_under_search_and_place_the_search_page_and_field()
    {
        string panes = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Panes.cs");

        Assert.Contains("PaneLine.IsVisible = _sizes.IsTwoPane && !_searchOpen", panes);
        Assert.Contains("PlaceSearchPanes(two, panes);", panes);
        Assert.Contains("PlaceHomeSearchField(two, panes);", panes);
        Assert.Contains("BookPage, PlusPage, AllBooksPage, SearchPage", panes);
    }
}
