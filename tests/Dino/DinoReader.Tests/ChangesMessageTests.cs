using System.Text.RegularExpressions;
using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 828: the one-time message for people who already have the app: who sees it, in which version, with which covers, and that it never holds another page back.</summary>
public class ChangesMessageTests
{
    private static readonly string[] Kept = ["gingerbread", "pigs", "lion", "treasure"];
    private static readonly string[] Others = ["own-1", "own-2", "own-3", "own-4"];

    private static ChangesMessageFacts Facts(
        InstallAge? install = InstallAge.HadTheApp, bool shown = false, bool live = true, bool plus = false, string[]? kept = null, string[]? others = null, bool tour = false) =>
        new(install, shown, tour, live, plus, kept ?? Kept, others ?? Others);

    private static ChangesMessagePlan Ready(ChangesMessageFacts facts)
    {
        Assert.Equal(ChangesMessageState.Ready, ChangesMessage.StateOf(facts));
        return Assert.IsType<ChangesMessagePlan>(ChangesMessage.Plan(facts));
    }

    private static void Waits(ChangesMessageState why, ChangesMessageFacts facts)
    {
        Assert.Equal(why, ChangesMessage.StateOf(facts));
        Assert.Null(ChangesMessage.Plan(facts));
    }

    private static StoreItem Book(string id, BookSale sale = BookSale.Paid, string? product = null) =>
        new(id, id, "en", 1, 1, null, null, null, "https://x/" + id, Sale: sale, ProductId: product, UnlockedBy: product is null ? null : [product]);

    [Fact]
    public void Old_free_books_show_their_own_covers_up_to_three_with_the_backup_part()
    {
        ChangesMessagePlan plan = Ready(Facts());
        Assert.Equal(ChangesMessageVersion.FreeBooks, plan.Version);
        Assert.Equal(["gingerbread", "pigs", "lion"], plan.Covers.Take(ChangesMessage.MaxCovers));
        Assert.DoesNotContain(plan.Covers, id => Others.Contains(id)); // only the family's own old free books
        Assert.True(plan.HasBackup);

        Assert.Equal(["pigs"], Ready(Facts(kept: ["pigs"])).Covers);
    }

    [Fact]
    public void No_old_free_books_shows_books_they_have_and_no_backup_part()
    {
        ChangesMessagePlan plan = Ready(Facts(kept: []));
        Assert.Equal(ChangesMessageVersion.OtherBooks, plan.Version);
        Assert.Equal(Others, plan.Covers);
        Assert.False(plan.HasBackup);
    }

    [Fact]
    public void No_books_at_all_shows_no_message_also_for_a_member()
    {
        Waits(ChangesMessageState.NoBooks, Facts(kept: [], others: []));
        Waits(ChangesMessageState.NoBooks, Facts(plus: true, kept: [], others: []));
    }

    [Fact]
    public void A_Dino_Plus_member_gets_the_second_version_and_never_a_price()
    {
        ChangesMessagePlan withOld = Ready(Facts(plus: true));
        Assert.Equal(ChangesMessageVersion.Plus, withOld.Version);
        Assert.True(withOld.HasBackup);
        Assert.Equal(Kept, withOld.Covers);

        ChangesMessagePlan without = Ready(Facts(plus: true, kept: []));
        Assert.Equal(ChangesMessageVersion.Plus, without.Version);
        Assert.False(without.HasBackup);

        Assert.Null(ChangesMessage.PriceFor(ChangesMessageVersion.Plus, [Book("a", product: "p.a")], new Dictionary<string, string> { ["p.a"] = "£1.99" }));
    }

    [Fact]
    public void A_new_install_never_sees_it_and_an_unwritten_mark_counts_as_one()
    {
        Waits(ChangesMessageState.NewInstall, Facts(install: InstallAge.New));
        Waits(ChangesMessageState.NewInstall, Facts(install: null));
    }

    [Fact]
    public void The_install_mark_is_written_once_and_never_rewritten()
    {
        string old = ChangesMessage.InstallMark(stored: null, languageChosen: true);
        string fresh = ChangesMessage.InstallMark(stored: null, languageChosen: false);
        Assert.Equal(InstallAge.HadTheApp, ChangesMessage.AgeOf(old));
        Assert.Equal(InstallAge.New, ChangesMessage.AgeOf(fresh));

        Assert.Equal(fresh, ChangesMessage.InstallMark(fresh, languageChosen: true)); // the next start of a new install has a language by then
        Assert.Equal(old, ChangesMessage.InstallMark(old, languageChosen: false));
        Assert.Null(ChangesMessage.AgeOf(null));
        Assert.Null(ChangesMessage.AgeOf("something else"));
    }

    [Fact]
    public void It_is_shown_once()
    {
        Waits(ChangesMessageState.AlreadyShown, Facts(shown: true));
    }

    [Fact]
    public void The_free_list_is_live_only_when_a_list_read_in_this_run_sells_an_old_free_book()
    {
        string old = KeptFreeBooks.Ids[2];
        Assert.True(ChangesMessage.FreeListLive(listReadThisRun: true, id => id == old));
        Assert.False(ChangesMessage.FreeListLive(listReadThisRun: false, id => id == old)); // offline, or not read yet: the saved list is no proof
        Assert.False(ChangesMessage.FreeListLive(listReadThisRun: true, _ => false)); // the list as it is today: all 4 still free
        Assert.False(ChangesMessage.FreeListLive(listReadThisRun: true, id => !KeptFreeBooks.IsListed(id))); // other books being for sale says nothing
    }

    [Fact]
    public void While_the_free_list_is_not_live_the_message_waits_and_the_rating_card_is_not_held_back()
    {
        ChangesMessageFacts waiting = Facts(live: false);
        Waits(ChangesMessageState.ListNotLive, waiting);

        var queue = new UnlockQueue();
        bool ready(UnlockQueueStep step) => step switch
        {
            UnlockQueueStep.Message => ChangesMessage.Plan(waiting) is not null,
            UnlockQueueStep.RateCard => true,
            _ => false,
        };
        Assert.False(queue.TryTake(UnlockQueueStep.Message, ready));
        Assert.True(queue.TryTake(UnlockQueueStep.RateCard, ready));
    }

    [Fact]
    public void A_tour_saved_part_way_holds_the_message_back_but_not_the_rating_card()
    {
        ChangesMessageFacts waiting = Facts(tour: true);
        Waits(ChangesMessageState.TourPending, waiting); // "Make a backup" would be undone: the tour brings its own tab to the front

        var queue = new UnlockQueue();
        bool ready(UnlockQueueStep step) => step switch
        {
            UnlockQueueStep.Message => ChangesMessage.Plan(waiting) is not null,
            UnlockQueueStep.RateCard => true,
            _ => false,
        };
        Assert.False(queue.TryTake(UnlockQueueStep.Message, ready));
        Assert.True(queue.TryTake(UnlockQueueStep.RateCard, ready));

        Assert.Contains("TourSession.IsPending", App("ChangesMessage/ChangesMessageHost.cs"));
    }

    [Fact]
    public void It_never_shows_after_the_same_unlock_as_another_of_our_pages()
    {
        bool asked = false;
        bool shown = false;
        bool ready(UnlockQueueStep step) => step switch
        {
            UnlockQueueStep.NotifyAsk => !asked,
            UnlockQueueStep.Message => ChangesMessage.Plan(Facts(shown: shown)) is not null,
            UnlockQueueStep.RateCard => true,
            _ => false,
        };
        var queue = new UnlockQueue();

        Assert.False(queue.TryTake(UnlockQueueStep.Message, ready)); // the notifications question goes first
        Assert.True(queue.TryTake(UnlockQueueStep.NotifyAsk, ready));
        asked = true;
        Assert.False(queue.TryTake(UnlockQueueStep.Message, ready)); // and has this unlock

        queue.BeginUnlock();
        Assert.False(queue.TryTake(UnlockQueueStep.RateCard, ready)); // the message is before the rating card
        Assert.True(queue.TryTake(UnlockQueueStep.Message, ready));
        shown = true;
        Assert.False(queue.TryTake(UnlockQueueStep.RateCard, ready));

        queue.BeginUnlock();
        Assert.False(queue.TryTake(UnlockQueueStep.Message, ready));
        Assert.True(queue.TryTake(UnlockQueueStep.RateCard, ready));
    }

    [Fact]
    public void The_price_is_the_one_price_of_the_books_sold_on_their_own()
    {
        StoreItem[] books = [Book("a", product: "p.a"), Book("b", product: "p.b"), Book("free", BookSale.Free)];
        var same = new Dictionary<string, string> { ["p.a"] = "£1.99", ["p.b"] = "£1.99" };
        Assert.Equal("£1.99", ChangesMessage.PriceFor(ChangesMessageVersion.FreeBooks, books, same));
        Assert.Equal("£1.99", ChangesMessage.PriceFor(ChangesMessageVersion.OtherBooks, books, same));
    }

    [Fact]
    public void An_unknown_price_or_two_prices_leave_the_price_out_and_the_message_still_shows()
    {
        StoreItem[] books = [Book("a", product: "p.a"), Book("b", product: "p.b")];
        Assert.Null(ChangesMessage.PriceFor(ChangesMessageVersion.FreeBooks, books, new Dictionary<string, string>()));
        Assert.Null(ChangesMessage.PriceFor(ChangesMessageVersion.FreeBooks, books, new Dictionary<string, string> { ["p.a"] = " " }));
        Assert.Null(ChangesMessage.PriceFor(ChangesMessageVersion.FreeBooks, books, new Dictionary<string, string> { ["p.a"] = "£1.99", ["p.b"] = "£2.99" }));
        Assert.Null(ChangesMessage.PriceFor(ChangesMessageVersion.FreeBooks, [], new Dictionary<string, string>()));
        Assert.Equal("£1.99", ChangesMessage.PriceFor(ChangesMessageVersion.FreeBooks, books, new Dictionary<string, string> { ["p.a"] = "£1.99" })); // a book the store gave no price is no second price
        Assert.NotNull(ChangesMessage.Plan(Facts())); // the price is no part of what makes it ready
    }

    [Fact]
    public void The_count_says_how_it_ended_which_version_how_many_covers_and_whether_a_price_stood_there()
    {
        Assert.Equal("shown:free_books:3:price", ChangesMessage.UsageDetail(ChangesMessageEnd.Shown, ChangesMessageVersion.FreeBooks, 3, priceShown: true));
        Assert.Equal("ok:other_books:1:no_price", ChangesMessage.UsageDetail(ChangesMessageEnd.Ok, ChangesMessageVersion.OtherBooks, 1, priceShown: false));
        Assert.Equal("backup:plus:2:no_price", ChangesMessage.UsageDetail(ChangesMessageEnd.Backup, ChangesMessageVersion.Plus, 2, priceShown: false));
        Assert.Equal("left:plus:3:no_price", ChangesMessage.UsageDetail(ChangesMessageEnd.Left, ChangesMessageVersion.Plus, 3, priceShown: false));
    }

    [Fact]
    public void The_Workers_closed_list_holds_the_apps_words_exactly()
    {
        string worker = SourceText.Read("worker/events/dino.ts");
        Assert.Contains($"  {ChangesMessage.EventName}: {{ sources: [NO_BOOK], detail: changesMessageDetail }}", worker);
        Assert.Equal(WordsOf(worker, "CHANGES_MESSAGE_ENDS"), Enum.GetValues<ChangesMessageEnd>().Select(ChangesMessage.Wire));
        Assert.Equal(WordsOf(worker, "CHANGES_MESSAGE_VERSIONS"), Enum.GetValues<ChangesMessageVersion>().Select(ChangesMessage.Wire));
    }

    [Fact]
    public void The_page_counts_shown_when_it_is_on_screen_and_its_end_when_it_closes()
    {
        string host = App("ChangesMessage/ChangesMessageHost.cs");
        Assert.Matches(new Regex(@"PushModalAsync\(page\);\s+ChangesMessageHost\.MarkShown\(\);\s+UiUsage\.ChangesMessage\(ChangesMessageEnd\.Shown, "), host);
        Assert.Contains("UiUsage.ChangesMessage(end, ", host);
        Assert.Contains("RecordGeneral", App("UiUsage.cs"));
        Assert.Contains("ChangesMessage.UsageDetail(end, version, covers, priceShown)", App("UiUsage.cs"));
    }

    [Fact]
    public void The_queue_asks_the_message_only_on_the_shelf_and_the_gallery_takes_its_place()
    {
        Assert.Contains("UnlockQueueStep.Message => GalleryShowing && ", App("UnlockQueueHost.cs"));
        Assert.Contains("UnlockQueueHost.TryTake(UnlockQueueStep.Message)", App("NewBooks/GalleryPage.NotifyAsk.cs"));
    }

    [Fact]
    public void The_install_mark_is_written_at_the_apps_start()
    {
        Assert.Contains("ChangesMessageHost.WriteInstallMark(", App("App.xaml.cs"));
    }

    [Fact]
    public void The_titles_line_height_is_mapped_again_after_its_size_is_set()
    {
        // Windows keeps the line height worked out from the size the title had before, so a wrapped title draws over itself.
        Assert.Matches(new Regex(@"_heading\.FontSize = [^;]+;\s+_heading\.Handler\?\.UpdateValue\(nameof\(Label\.LineHeight\)\);"), App("ChangesMessage/ChangesMessagePage.cs"));
    }

    [Fact]
    public void Every_line_height_grows_with_the_text_size_set_in_Windows()
    {
        // Windows enlarges the glyphs but not a fixed line height (Slice 746), so the title, body and row lines would draw over each other.
        MatchCollection set = Regex.Matches(App("ChangesMessage/ChangesMessagePage.cs"), @"\.LineHeight = ([^;]+);");
        Assert.Equal(3, set.Count); // title, body, row line
        Assert.All(set, found => Assert.StartsWith("DesktopTips.LineHeight(", found.Groups[1].Value));
    }

    [Fact]
    public void The_titles_text_follows_its_language_as_the_other_words_do()
    {
        // The page never mirrors (Decision 100): on Windows a Persian title stood at the left, over right-aligned lines.
        Assert.Contains("_heading.FlowDirection = UiFlow.ForText(_heading.Text);", App("ChangesMessage/ChangesMessagePage.cs"));
    }

    private static string App(string path) => SourceText.Read("src/Dino/DinoReader.App/" + path);

    private static IEnumerable<string> WordsOf(string source, string list)
    {
        Match found = Regex.Match(source, $@"const {list} = \[([^\]]*)\] as const;");
        Assert.True(found.Success, $"{list} is not in worker/events/dino.ts");
        return Regex.Matches(found.Groups[1].Value, "\"([^\"]+)\"").Select(word => word.Groups[1].Value);
    }
}
