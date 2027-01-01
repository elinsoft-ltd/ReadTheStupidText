using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 776 part B: what an author's page lists and the order of its three sortings; the events of the page.
public class StoreAuthorsTests
{
    private static StoreItem Book(string id, string title, string[]? writers, DateTimeOffset? added = null, StoreTag[]? tags = null, Dictionary<string, string>? titles = null, Dictionary<string, Dictionary<string, string>>? names = null, string language = "en") =>
        new(id.PadLeft(32, '0'), title, language, 1, 1, 10, 5, null, "/d", null, 3, 5, writers is null ? null : string.Join(" & ", writers), titles, Tags: tags, AddedAt: added, Authors: writers,
            AuthorTranslations: names?.ToDictionary(entry => entry.Key, entry => (IReadOnlyDictionary<string, string>)entry.Value));

    private static DateTimeOffset Day(int n) => new(2026, 12, n, 0, 0, 0, TimeSpan.Zero);

    private static readonly StoreItem[] Aesop =
    [
        Book("a", "The Tortoise and the Hare", ["Aesop"], Day(3)),
        Book("b", "The Lion and the Mouse", ["Aesop"], Day(9), [StoreTag.Popular]),
        Book("c", "Androcles", ["Aesop"], Day(5)),
        Book("d", "The Crow", ["Aesop"], null, [StoreTag.Popular]),
    ];

    [Fact]
    public void Popular_puts_the_popular_tag_first_then_newest()
    {
        IReadOnlyList<StoreItem> sorted = StoreAuthors.Sorted(Aesop, AuthorSort.Popular, "en");

        Assert.Equal(["b", "d", "c", "a"], sorted.Select(item => item.Id.TrimStart('0')));
    }

    [Fact]
    public void Newest_follows_the_date_the_list_carries_and_a_book_with_none_is_last()
    {
        Assert.Equal(["b", "c", "a", "d"], StoreAuthors.Sorted(Aesop, AuthorSort.Newest, "en").Select(item => item.Id.TrimStart('0')));
    }

    [Fact]
    public void A_to_Z_sorts_by_the_title_shown_in_the_story_language()
    {
        StoreItem[] books =
        [
            Book("x", "Zebra", ["Aesop"], titles: new() { ["de"] = "Ärger" }),
            Book("y", "Apple", ["Aesop"], titles: new() { ["de"] = "Zucker" }),
            Book("z", "Mango", ["Aesop"]),
        ];

        Assert.Equal(["y", "z", "x"], StoreAuthors.Sorted(books, AuthorSort.AToZ, "en").Select(item => item.Id.TrimStart('0')));
        Assert.Equal(["x", "z", "y"], StoreAuthors.Sorted(books, AuthorSort.AToZ, "de").Select(item => item.Id.TrimStart('0'))); // Ärger, Mango (no German title: the listing's), Zucker
    }

    [Fact]
    public void A_to_Z_uses_the_language_s_own_order_not_the_code_point_order()
    {
        StoreItem[] books = [Book("o", "Zorro", ["Aesop"]), Book("p", "Ärger", ["Aesop"]), Book("q", "Apfel", ["Aesop"])];

        // code point order would put "Ärger" last (Ä is after Z); German sorts it with the A's.
        Assert.Equal(["q", "p", "o"], StoreAuthors.Sorted(books, AuthorSort.AToZ, "de").Select(item => item.Id.TrimStart('0')));
    }

    [Fact]
    public void Every_sort_gives_the_same_order_every_time_for_books_that_tie()
    {
        StoreItem[] same = [Book("3", "Same", ["Aesop"], Day(1)), Book("1", "Same", ["Aesop"], Day(1)), Book("2", "Same", ["Aesop"], Day(1))];

        foreach (AuthorSort sort in Enum.GetValues<AuthorSort>())
        {
            string[] once = [.. StoreAuthors.Sorted(same, sort, "en").Select(item => item.Id)];
            string[] again = [.. StoreAuthors.Sorted(same.Reverse(), sort, "en").Select(item => item.Id)];
            Assert.Equal(once, again);
        }
    }

    [Fact]
    public void A_book_with_two_writers_is_on_both_pages()
    {
        StoreItem both = Book("b", "Together", ["Ann", "Bob"]);
        StoreItem[] all = [both, Book("a", "Ann only", ["Ann"]), Book("z", "Other", ["Cy"])];

        Assert.Equal(["a", "b"], StoreAuthors.PageOf(all, "Ann", "en")!.Books.Select(item => item.Id.TrimStart('0')).Order());
        Assert.Equal(["b"], StoreAuthors.PageOf(all, "bob", "en")!.Books.Select(item => item.Id.TrimStart('0'))); // letter case ignored
    }

    [Fact]
    public void Traditional_and_a_retelling_credit_get_no_page()
    {
        StoreItem retold = Book("r", "Retold", ["Traditional", "Anne Retold"]);
        StoreItem own = Book("o", "Own", ["Anne Retold"]);
        StoreItem[] all = [retold, Book("t", "Old", ["Traditional"]), own];

        Assert.Null(StoreAuthors.PageOf(all, "Traditional", "en"));
        Assert.Equal(["o"], StoreAuthors.PageOf(all, "Anne Retold", "en")!.Books.Select(item => item.Id.TrimStart('0'))); // the retold book is not on it
        Assert.DoesNotContain("Traditional", StoreSearch.WritersOf(all));
        Assert.Empty(StoreSearch.Run(all, "retold", ["en"]).Authors.Where(hit => hit.BookCount == 2));
    }

    [Fact]
    public void A_writer_with_one_book_has_a_page_of_one()
    {
        StoreAuthors.Page page = StoreAuthors.PageOf([Book("a", "Only", ["Solo"])], "Solo", "en")!;

        Assert.Equal("Solo", page.Name);
        Assert.Single(page.Books);
    }

    [Fact]
    public void A_writer_nobody_lists_has_no_page_and_an_unreadable_book_is_not_on_one()
    {
        StoreItem newer = Book("n", "From the future", ["Ann"]) with { SchemaVersion = 999 };

        Assert.Null(StoreAuthors.PageOf([newer], "Ann", "en"));
        Assert.Null(StoreAuthors.PageOf(Aesop, "Nobody", "en"));
    }

    [Fact]
    public void The_name_is_in_the_story_language_with_the_original_beside_it_when_it_differs()
    {
        Dictionary<string, Dictionary<string, string>> names = new() { ["Ashkan Sirous"] = new() { ["en"] = "Ashkan Sirous", ["fa"] = "اشکان سیروس" } };
        StoreItem[] books = [Book("a", "Moon", ["Ashkan Sirous"], names: names)];

        StoreAuthors.Page fa = StoreAuthors.PageOf(books, "Ashkan Sirous", "fa")!;
        Assert.Equal("اشکان سیروس", fa.Name);
        Assert.Equal("Ashkan Sirous", fa.Original);

        StoreAuthors.Page en = StoreAuthors.PageOf(books, "Ashkan Sirous", "en")!;
        Assert.Equal("Ashkan Sirous", en.Name);
        Assert.Null(en.Original);
    }

    [Fact]
    public void Without_author_names_the_one_name_is_used_in_every_language()
    {
        StoreItem[] books = [Book("a", "Moon", ["Ashkan Sirous"])];

        foreach (string language in new[] { "en", "fa", "ja" })
        {
            StoreAuthors.Page page = StoreAuthors.PageOf(books, "Ashkan Sirous", language)!;
            Assert.Equal("Ashkan Sirous", page.Name);
            Assert.Null(page.Original);
        }
    }

    [Theory]
    [InlineData(360, 3)]
    [InlineData(390, 3)]
    [InlineData(600, 4)]
    public void A_phone_shows_three_covers_across_and_more_when_wider(double width, int columns)
    {
        var grid = StoreLayout.AuthorGrid(StoreLayout.SizesOf(StoreShape.Phone, width), width);

        Assert.Equal((columns, 18d, 12d, 16d), grid);
    }

    [Fact]
    public void A_tablet_keeps_the_all_books_grid()
    {
        StoreSizes tablet = StoreLayout.SizesOf(StoreShape.Tablet, 1194);

        Assert.Equal(tablet.AllBooksColumns, StoreLayout.AuthorGrid(tablet, 1194).Columns);
    }

    [Fact]
    public void An_unknown_language_still_sorts_by_the_invariant_order()
    {
        Assert.Equal(4, StoreAuthors.Sorted(Aesop, AuthorSort.AToZ, "zz").Count);
    }

    [Fact]
    public void The_author_events_use_closed_words_and_no_name()
    {
        Assert.Equal(["search", "book_page", "more_by"], StoreUsage.AuthorOpenedFrom);
        Assert.Equal(["popular", "newest", "a_z"], StoreUsage.AuthorSorts);
        foreach (AuthorSort sort in Enum.GetValues<AuthorSort>())
        {
            Assert.Contains(StoreUsage.AuthorSortDetail(sort), StoreUsage.AuthorSorts);
        }

        Assert.Equal("author_opened", UsageEventName.AuthorOpened);
        Assert.Equal("author_sorted", UsageEventName.AuthorSorted);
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
        Assert.Contains($"AUTHOR_OPENED_FROM = [{string.Join(", ", StoreUsage.AuthorOpenedFrom.Select(word => $"\"{word}\""))}]", lists);
        Assert.Contains($"AUTHOR_SORTS = [{string.Join(", ", StoreUsage.AuthorSorts.Select(word => $"\"{word}\""))}]", lists);
        Assert.Contains($"  {UsageEventName.AuthorOpened}: {{ sources: [NO_BOOK], detail: detailIn(AUTHOR_OPENED_FROM) }}", dino);
        Assert.Contains($"  {UsageEventName.AuthorSorted}: {{ sources: [NO_BOOK], detail: detailIn(AUTHOR_SORTS) }}", dino);
    }

    [Fact]
    public void The_page_counts_each_opening_and_only_a_changed_sort()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs");

        Assert.Contains("_usage.RecordGeneral(UsageEventName.AuthorOpened, UsageEvent.NoLanguage, from);", SourceText.BodyOf(page, "OpenAuthor"));
        string sorted = SourceText.BodyOf(page, "ChooseAuthorSort");
        Assert.Contains("_usage.RecordGeneral(UsageEventName.AuthorSorted, UsageEvent.NoLanguage, StoreUsage.AuthorSortDetail(sort));", sorted);
        Assert.True(sorted.IndexOf("CurrentAuthor.Sort == sort", StringComparison.Ordinal) < sorted.IndexOf("AuthorSorted", StringComparison.Ordinal), "the sort already chosen counts nothing");
        Assert.DoesNotContain("AuthorSorted", SourceText.BodyOf(page, "OpenAuthor"), StringComparison.Ordinal); // opening the page is not a sort
        string book = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.BookPage.cs");
        Assert.Contains("OpenAuthor(writer, StoreUsage.AuthorFromMoreBy, row)", book);
        Assert.Contains("OpenAuthor(writer, StoreUsage.AuthorFromBookPage, row)", book);
        Assert.Contains("OpenAuthor(writer, StoreUsage.AuthorFromSearch)", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Search.cs"));
    }

    [Fact]
    public void The_page_remembers_the_book_page_it_was_opened_from_and_Back_returns_to_it_without_a_count()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs");
        string open = SourceText.BodyOf(page, "OpenAuthor");
        int kept = open.IndexOf("_authors.Open(page.Writer, fromBook, _bookTrail);", StringComparison.Ordinal);

        Assert.True(kept >= 0 && kept < open.IndexOf("CloseBookPage();", StringComparison.Ordinal), "the trail is kept before the book page forgets it");
        string back = SourceText.BodyOf(page, "CloseAuthorTop");
        Assert.Contains("_bookTrail.AddRange(left.Trail);", back, StringComparison.Ordinal);
        Assert.Contains("OpenBookPage(book, BookOpen.Back);", back, StringComparison.Ordinal);
        Assert.DoesNotContain("AuthorOpened", back, StringComparison.Ordinal);
    }

    [Fact]
    public void See_all_of_the_books_you_may_like_closes_the_author_and_search_pages_above_All_books()
    {
        string seeAll = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.BookPage.cs"), "OnBookLikeSeeAll");
        int all = seeAll.IndexOf("OpenAllBooks(null);", StringComparison.Ordinal);

        Assert.True(all >= 0);
        Assert.InRange(seeAll.IndexOf("CloseAuthors();", StringComparison.Ordinal), 0, all);
        Assert.InRange(seeAll.IndexOf("CloseSearch();", StringComparison.Ordinal), 0, all);
    }

    [Fact]
    public void The_page_has_the_board_s_header_language_button_and_cover_grid()
    {
        string xaml = SourceText.Read("src/Dino/DinoReader.App/StorePage.xaml");
        Assert.Contains("x:Name=\"AuthorHeader\"", xaml, StringComparison.Ordinal);
        Assert.Contains("<CollectionView x:Name=\"AuthorBooks\" AutomationId=\"StoreAuthorBooks\" Grid.Row=\"2\" SelectionMode=\"None\" ItemTemplate=\"{StaticResource StoreGridCardTemplate}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("\"StoreLanguageAuthor\"", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs"), StringComparison.Ordinal);
        Assert.Contains("StoreLayout.AuthorGrid(_sizes, _contentWidth)", SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs"), "ApplyAuthorGrid"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_More_by_heading_takes_its_direction_from_the_whole_sentence()
    {
        string heading = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.BookPage.cs"), "FillBookAuthorHeading");

        Assert.Contains("BookAuthorTitle.FlowDirection = UiFlow.ForText(BookAuthorTitle.Text);", heading, StringComparison.Ordinal);
    }

    // StoreSearch_Books* already reads "Author · N books" in every language.
    [Fact]
    public void The_header_s_count_line_says_Author_once()
    {
        string header = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Author.cs"), "SetAuthorHeader");

        Assert.Contains("AuthorCount.Text = page.Books.Count == 1 ? AppResources.StoreSearch_BooksOne : AppResources.Format(AppResources.StoreSearch_BooksMany, page.Books.Count);", header, StringComparison.Ordinal);
        Assert.DoesNotContain("BookPage_Author", header, StringComparison.Ordinal);
    }

    // An earlier bold walk put the label on the SemiBold face with no Bold attribute, so writing the family alone draws it regular: the bold rule runs again after it.
    [Theory]
    [InlineData("StorePage.Author.cs", "SetAuthorHeader", "AuthorName.FontFamily = DinoFonts.ForText(page.Name, DinoFonts.Ui);", "AuthorName.FontAttributes = FontAttributes.Bold;", "DinoFonts.ApplyBoldTree(AuthorName);")]
    [InlineData("StorePage.BookPage.cs", "FillBookAuthorHeading", "BookAuthorTitle.FontFamily = DinoFonts.ForText(name, DinoFonts.Ui);", "DinoFonts.ApplyBold(BookAuthorTitle);", "DinoFonts.ApplyBold(BookAuthorTitle);")]
    public void A_writer_s_heading_stays_bold_after_its_font_is_set(string file, string method, string family, string bold, string apply)
    {
        string body = SourceText.BodyOf(SourceText.Read("src/Dino/DinoReader.App/Store/" + file), method);
        int familySet = body.IndexOf(family, StringComparison.Ordinal);
        int boldSet = body.IndexOf(bold, StringComparison.Ordinal);

        Assert.True(familySet >= 0 && boldSet > familySet, "Bold is set after the family");
        Assert.True(body.IndexOf(apply, StringComparison.Ordinal) >= boldSet, "the bold rule runs after both");
    }
}
