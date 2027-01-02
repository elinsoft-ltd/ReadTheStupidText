using DinoReader.Core;

namespace DinoReader.Tests;

// Slice 648 E3, E4, E6: the free preview's pure rules: the listing's fields, the button, the chip's numbers, when the end sheet opens, the cache and the end choices.
public class FreePreviewTests
{
    private const string BookId = "0123456789abcdef0123456789abcdef";
    private const string Price = "£0.99";
    private const string PreviewAddress = "https://example.test/api/stories/x/preview?v=3";

    private static string Entry(string extra) =>
        "{\"id\":\"" + BookId + "\",\"title\":\"Bear\",\"language\":\"en\",\"schemaVersion\":1,\"version\":3,\"pageCount\":12,\"minutes\":6,\"downloadUrl\":\"/d\",\"access\":\"paid\",\"productId\":\"p\"" + extra + "}";

    private static StoreItem Listed(string extra) => Assert.Single(StoreCatalog.Parse($$"""{"stories":[{{Entry(extra)}}]}"""));

    private static StoreItem Book(int version = 3, string? previewUrl = PreviewAddress, params (string Language, int Version)[] previewPacks) =>
        new(BookId, "Bear", "en", 1, version, 12, 6, null, "/d", Sale: BookSale.Paid, PreviewUrl: previewUrl,
            PreviewAudio: previewPacks.Length == 0 ? null : previewPacks.ToDictionary(p => p.Language, p => CurrentReader.Pack(p.Version, null, $"https://example.test/preview-audio/{p.Language}?v={p.Version}")),
            Audio: new Dictionary<string, AudioPackInfo> { ["fa"] = CurrentReader.Pack(2, 1000, "/a/fa"), ["en"] = CurrentReader.Pack(4, 1000, "/a/en") });

    // ---- the listing's fields --------------------------------------------------------------------------------------------

    [Fact]
    public void Parse_ReadsThePreviewAddressAndItsSoundPacks()
    {
        StoreItem item = Listed(",\"previewUrl\":\"" + PreviewAddress + "\",\"previewAudio\":{\"fa\":{\"version\":2,\"url\":\"https://example.test/p/fa\"}}");

        Assert.True(item.HasPreview);
        Assert.Equal(PreviewAddress, item.PreviewUrl);
        Assert.Equal(2, Assert.Single(item.PreviewAudio!).Value.Version);
    }

    [Fact]
    public void Parse_AnOlderListHasNoPreview()
    {
        StoreItem item = Listed(string.Empty);

        Assert.False(item.HasPreview);
        Assert.Null(item.PreviewAudio);
    }

    [Theory]
    [InlineData(",\"previewUrl\":7")]
    [InlineData(",\"previewUrl\":\"  \"")]
    [InlineData(",\"previewUrl\":null")]
    public void Parse_AWrongTypedOrBlankPreviewAddressReadsAsNone_AndNeverCostsTheBookItsPlace(string extra)
    {
        StoreItem item = Listed(extra);

        Assert.False(item.HasPreview);
        Assert.Equal(BookId, item.Id);
    }

    [Fact]
    public void PreviewAudioIn_CarriesTheFullPacksReaderFields_AndIsNotOfferedWhereTheFullPackIsNot()
    {
        StoreItem item = Book(3, PreviewAddress, ("fa", 2), ("de", 1));

        Assert.Equal(2, item.PreviewAudioIn("fa")!.Version);
        Assert.Null(item.PreviewAudioIn("de")); // the book lists no full German pack: the preview's sound is never offered alone
        Assert.Null(item.PreviewAudioIn("ja"));
    }

    // ---- the button (rule 7) ---------------------------------------------------------------------------------------------

    private static BookPagePlan Plan(bool free = false, bool member = false, bool onShelf = false, bool listed = true, bool reachable = true)
    {
        StoreItem item = Book();
        StoreCardPlan card = BookAccess.Plan(true, item with { Sale = free ? BookSale.Free : BookSale.Paid }, onShelf, new HashSet<string>(), new HashSet<string>(), Price, StoreAnswer.Answered);
        var input = new BookPageInput(card, free, member, false, false, false, false, "£1.99", BookPagePrices.Loaded, PreviewListed: listed, PreviewReachable: reachable);
        return BookPagePlan.Choose(input);
    }

    [Fact]
    public void Button_PaidNotMemberNotOnShelfListedReachable_Shows()
    {
        Assert.True(Plan().PreviewButton);
    }

    [Theory]
    [InlineData(true, false)] // a free book: its main button is Get
    [InlineData(false, true)] // on the shelf: On the shelf
    public void Button_FreeOrOnShelf_NeverShows(bool free, bool onShelf)
    {
        BookPagePlan plan = Plan(free: free, onShelf: onShelf);

        Assert.False(plan.PreviewButton);
        Assert.False(plan.DinoPlusButton);
    }

    private static BookPagePlan MemberPlan(bool listed = true, bool reachable = true, bool onShelf = false)
    {
        var card = new StoreCardPlan(onShelf ? BookState.KeptFromBefore : BookState.Owned, onShelf ? StoreAction.OnShelf : StoreAction.Get, null);
        return BookPagePlan.Choose(new BookPageInput(card, false, true, false, false, false, false, "£1.99", BookPagePrices.Loaded, PreviewListed: listed, PreviewReachable: reachable));
    }

    // Slice 693 B1: a member sees the preview with Get for free, and still no Dino Plus button.
    [Fact]
    public void Button_MemberOnAPaidBookNotOnShelf_Shows_WithGetForFree_AndNoDinoPlus()
    {
        BookPagePlan plan = MemberPlan();

        Assert.Equal(BookMain.GetForFree, plan.Main);
        Assert.True(plan.PreviewButton);
        Assert.False(plan.DinoPlusButton);
    }

    [Fact]
    public void Button_MemberOnShelfUnlistedOrUnreachable_Hidden()
    {
        Assert.False(MemberPlan(onShelf: true).PreviewButton);
        Assert.False(MemberPlan(listed: false).PreviewButton);
        Assert.False(MemberPlan(reachable: false).PreviewButton);
    }

    [Fact]
    public void Button_NoListedPreview_Hidden()
    {
        Assert.False(Plan(listed: false).PreviewButton);
    }

    [Fact]
    public void Button_NoNetworkAndNothingKept_Hidden_ButTheDinoPlusButtonStays()
    {
        BookPagePlan plan = Plan(reachable: false);

        Assert.False(plan.PreviewButton);
        Assert.True(plan.DinoPlusButton);
    }

    // ---- the chip --------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 2, 1, 2)]
    [InlineData(1, 2, 2, 2)]
    [InlineData(2, 3, 3, 3)] // the two books whose cut has 3 pages count against 3
    [InlineData(0, 3, 1, 3)]
    [InlineData(5, 2, 2, 2)] // a page past the file is held to the last
    [InlineData(-1, 2, 1, 2)]
    [InlineData(0, 0, 1, 1)] // a file with no page still reads "1 of 1", never "1 of 0"
    public void Chip_CountsAgainstTheFilesOwnPageCount(int shown, int count, int page, int of)
    {
        Assert.Equal(new PreviewProgress(page, of), PreviewProgress.Of(shown, count));
    }

    // ---- the end sheet (rule 5) ------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 2, false)]
    [InlineData(1, 2, true)]
    [InlineData(1, 3, false)]
    [InlineData(2, 3, true)]
    public void LastPage_IsTheLastPageOfTheFile(int shown, int count, bool last)
    {
        Assert.Equal(last, PreviewEnd.IsLastPage(shown, count));
    }

    [Theory]
    [InlineData(1, 2, 1, true)]
    [InlineData(1, 2, -1, false)] // previous never opens it
    [InlineData(0, 2, 1, false)] // next on page 1 moves on
    [InlineData(1, 3, 1, false)] // page 2 of a 3-page file is not the end
    [InlineData(2, 3, 1, true)]
    public void Next_OpensTheSheetOnlyOnTheLastPage(int shown, int count, int delta, bool opens)
    {
        Assert.Equal(opens, PreviewEnd.NextOpensSheet(shown, count, delta));
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)] // once per read
    [InlineData(false, false, false)]
    public void ReadEnd_OpensTheSheetOncePerRead(bool finished, bool shown, bool opens)
    {
        Assert.Equal(opens, PreviewEnd.ReadEndOpensSheet(finished, shown));
    }

    [Fact]
    public void EndChoices_AreBackToBooksAndForGrownUps_WithTheirClosedWords()
    {
        Assert.Equal(["back_to_books", "for_grown_ups"], Enum.GetValues<PreviewEndChoice>().Select(StoreUsage.EndChoiceOf));
        Assert.Equal(["back_to_books", "for_grown_ups"], StoreUsage.PreviewEndChoices.Take(2)); // the app sends only these
    }

    [Fact]
    public void EndChoices_ListKeepsTheOlderAppsWordsForTheWorker()
    {
        Assert.Equal(["back", "back_to_books", "buy", "dino_plus", "for_grown_ups"], StoreUsage.PreviewEndChoices.Order());
        Assert.Empty(Enum.GetValues<PreviewEndChoice>().Select(StoreUsage.EndChoiceOf).Intersect([StoreUsage.EndBuy, StoreUsage.EndDinoPlus, StoreUsage.EndBack]));
    }

    // ---- the cache (rule 3) ----------------------------------------------------------------------------------------------

    private static PreviewCacheRecord Kept(int version = 3, params (string Language, int Version)[] packs) =>
        new(BookId, version, 2, packs.ToDictionary(p => p.Language, p => p.Version));

    [Fact]
    public void Plan_NothingKept_FetchesTheStoryAndTheListedSound()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(null, Book(3, PreviewAddress, ("fa", 2)), "fa");

        Assert.True(plan.FetchStory);
        Assert.Equal(2, plan.FetchPack!.Version);
        Assert.Equal("fa", plan.PackLanguage);
    }

    [Fact]
    public void Plan_TheSameVersionKept_FetchesNothing()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(Kept(3, ("fa", 2)), Book(3, PreviewAddress, ("fa", 2)), "fa");

        Assert.True(plan.NothingToFetch);
    }

    [Fact]
    public void Plan_AListedVersionThatChanged_ReplacesTheKeptStory_AndFetchesItsSoundAgain()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(Kept(3, ("fa", 2)), Book(4, PreviewAddress, ("fa", 2)), "fa");

        Assert.True(plan.FetchStory);
        Assert.NotNull(plan.FetchPack); // a replaced story keeps none of the old sound
    }

    [Fact]
    public void Plan_ANewerSoundPack_IsFetchedWhileTheSameStoryIsKept()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(Kept(3, ("fa", 1)), Book(3, PreviewAddress, ("fa", 2)), "fa");

        Assert.False(plan.FetchStory);
        Assert.Equal(2, plan.FetchPack!.Version);
    }

    [Fact]
    public void Plan_NoSoundMayBeFetched_TheKeptStoryOpensWithNothingDownloaded()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(Kept(3, ("fa", 1)), Book(3, PreviewAddress, ("fa", 2)), "fa", mayFetchSound: false); // Slice 806 D1: the newer pack is on an older app's list

        Assert.True(plan.NothingToFetch);
        Assert.Null(plan.PackLanguage);
    }

    [Fact]
    public void Plan_AnotherBookKept_IsReplaced()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(Kept() with { BookId = "ffffffffffffffffffffffffffffffff" }, Book(), "en");

        Assert.True(plan.FetchStory);
    }

    [Fact]
    public void Plan_NoSoundListedInTheLanguage_FetchesNoPack_SoThePreviewOpensWithoutSound()
    {
        PreviewFetchPlan plan = PreviewCache.Plan(null, Book(3, PreviewAddress, ("fa", 2)), "de");

        Assert.True(plan.FetchStory);
        Assert.Null(plan.FetchPack);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)] // no network and nothing kept: no button
    [InlineData(false, true, true)] // offline with the same version kept: it still plays
    public void Reachable_NeedsTheNetworkOrTheKeptCopyOfTheListedVersion(bool online, bool keptSame, bool expected)
    {
        Assert.Equal(expected, PreviewCache.Reachable(keptSame ? Kept(3) : null, Book(3), online));
    }

    [Fact]
    public void Reachable_AKeptCopyOfAnotherVersionDoesNotCount()
    {
        Assert.False(PreviewCache.Reachable(Kept(2), Book(3), online: false));
    }

    [Theory]
    [InlineData("en", "en")] // the book's own language
    [InlineData("fa", "fa")] // a listed preview sound in the app language
    [InlineData("de", "de")] // no sound listed: still the app language (the phone's voices read the file's translation), never the book's own language
    public void ReadingLanguage_WithNoPick_IsTheAppLanguage(string app, string expected)
    {
        Assert.Equal(expected, PreviewCache.ReadingLanguage(Book(3, PreviewAddress, ("fa", 2)), app));
    }

    // Slice 693 B2: the child's pick wins when the preview has its sound, else the app language.
    [Theory]
    [InlineData("en", "fa", "fa")] // the pick has a listed preview sound
    [InlineData("en", "de", "en")] // the pick has none
    [InlineData("en", null, "en")]
    [InlineData("en", "", "en")]
    [InlineData("fa", "en", "fa")] // the pick is English but the preview lists no English sound
    public void ReadingLanguage_FollowsThePick_WhenThePreviewHasItsSound(string app, string? pick, string expected)
    {
        Assert.Equal(expected, PreviewCache.ReadingLanguage(Book(3, PreviewAddress, ("fa", 2)), app, pick));
    }

    [Fact]
    public void SwitchableLanguages_AreTheUsersLanguagesWithPreviewSound_InTheirOrder()
    {
        StoreItem item = Book(3, PreviewAddress, ("fa", 2), ("en", 1), ("de", 1));

        Assert.Equal(["en", "fa"], PreviewCache.SwitchableLanguages(item, ["en", "es", "fa"]));
        Assert.Single(PreviewCache.SwitchableLanguages(Book(3, PreviewAddress, ("fa", 2)), ["en", "fa"]));
        Assert.Empty(PreviewCache.SwitchableLanguages(Book(3, null), ["en", "fa"]));
    }

    [Fact]
    public void Plan_AppLanguageWithNoListedSound_ReadsInThatLanguageAndFetchesNoSound()
    {
        StoreItem item = Book(3, PreviewAddress, ("fa", 2));
        string language = PreviewCache.ReadingLanguage(item, "de");

        PreviewFetchPlan plan = PreviewCache.Plan(null, item, language);

        Assert.Equal("de", language);
        Assert.True(plan.FetchStory);
        Assert.Null(plan.FetchPack);
    }

    // ---- the file's page of a sentence (chip and "next", text mode) -----------------------------------------------------------

    // Two file pages "One. Two." and "Three.", joined by the page separator.
    private static readonly StoryPage[] TwoPages = [new("One. Two."), new("Three.")];

    private static SentenceSpan[] SentencesOfTwoPages()
    {
        int second = TwoPages[0].Text.Length + Story.PageSeparator.Length;
        return [new SentenceSpan(0, 4), new SentenceSpan(5, 9), new SentenceSpan(second, second + 6)];
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(-1, 0)] // no sentence yet
    [InlineData(9, 0)]
    public void FilePageOfSentence_IsThePageTheSentenceStartsOn(int sentence, int page)
    {
        Assert.Equal(page, PreviewEnd.FilePageOfSentence(TwoPages, SentencesOfTwoPages(), sentence));
    }

    [Theory]
    [InlineData(0, 0, 1, 2, 2)] // picture mode, swiped ahead from the sentence read (page 0) to page 1: its first sentence counts
    [InlineData(2, 1, 0, 0, 0)] // swiped back to page 0 after the read ended on the last page: page 0's first sentence
    [InlineData(1, 0, 0, 0, 1)] // text mode, one screen holding both file pages: the sentence read on the shown screen counts (chip moves on to page 2 while it is read)
    [InlineData(2, 0, 0, 0, 2)] // the same screen, the read reached the file's second page
    [InlineData(1, 0, 1, 2, 2)] // text mode, more screens than pages: a later screen with no read sentence counts by its first sentence
    [InlineData(2, 3, 3, -1, 2)] // a cover or back cover with no sentence keeps the session's sentence
    [InlineData(-1, -1, 0, 0, 0)] // nothing read yet: the shown page's first sentence
    public void SentenceForShownPage_FollowsWhatIsOnScreen(int session, int sessionPage, int shownPage, int firstOnShown, int expected)
    {
        Assert.Equal(expected, PreviewEnd.SentenceForShownPage(session, sessionPage, shownPage, firstOnShown));
    }

    [Theory]
    [InlineData(1, 2, 1, false, false)] // text mode, more screens than pages: the last page's sentence on an earlier screen does not open it yet
    [InlineData(1, 2, 1, true, true)] // the last screen does
    [InlineData(0, 2, 1, true, false)] // text mode, fewer screens than pages: a sentence of page 1 never opens it
    public void Next_InTextMode_OpensOnlyOnTheLastPageAndTheLastScreen(int filePage, int count, int delta, bool onLastScreen, bool opens)
    {
        Assert.Equal(opens, PreviewEnd.NextOpensSheet(filePage, count, delta, onLastScreen));
    }

    [Fact]
    public void SwitchGate_AllowsOneSwitchAtATime_AndASecondBeginChangesNothing()
    {
        var gate = new PreviewSwitchGate();

        Assert.True(gate.TryBegin(out CancellationToken first));
        Assert.False(gate.TryBegin(out _));
        Assert.True(gate.Running);
        Assert.False(first.IsCancellationRequested);
        gate.End();
        Assert.False(gate.Running);
        Assert.True(gate.TryBegin(out _));
    }

    [Fact]
    public void SwitchGate_Interrupt_DropsTheRunningSwitchAndCancelsItsDownload()
    {
        var gate = new PreviewSwitchGate();
        gate.Interrupt(); // none running: nothing happens
        Assert.False(gate.Interrupted);

        gate.TryBegin(out CancellationToken token);
        gate.Interrupt();

        Assert.True(gate.Interrupted);
        Assert.True(token.IsCancellationRequested);
        gate.End();
        gate.TryBegin(out CancellationToken next);
        Assert.False(gate.Interrupted); // a new switch starts clean
        Assert.False(next.IsCancellationRequested);
    }

    [Fact]
    public void SwitchGate_InterruptAfterTheDownloadButBeforeTheEnd_StopsTheReadAndTheOverlayIsAlreadyOver()
    {
        var gate = new PreviewSwitchGate();
        gate.TryBegin(out _);
        gate.DownloadEnded();

        gate.Interrupt(); // the sheet opens while the page rebuilds

        Assert.True(gate.Running); // a second tap still does nothing
        Assert.False(gate.Downloading); // the wait's Cancel is no longer the switch's
        Assert.False(gate.MayStartRead);
        Assert.False(gate.TryBegin(out _));
    }

    [Fact]
    public void SwitchGate_InterruptAfterEnd_ChangesNothing()
    {
        var gate = new PreviewSwitchGate();
        gate.TryBegin(out _);
        gate.End();

        gate.Interrupt();

        Assert.False(gate.Interrupted);
        Assert.True(gate.MayStartRead);
        Assert.False(gate.Running);
        Assert.True(gate.TryBegin(out _)); // the next switch is not marked dropped
        Assert.True(gate.Downloading);
    }

    [Fact]
    public void Record_RoundTrips_AndABrokenRecordReadsAsNone()
    {
        PreviewCacheRecord record = Kept(3, ("fa", 2));

        PreviewCacheRecord? back = PreviewCacheRecord.FromJson(record.ToJson());

        Assert.Equal((BookId, 3, 2), (back!.BookId, back.Version, back.PageCount));
        Assert.Equal(2, back.Packs["fa"]);
        Assert.Null(PreviewCacheRecord.FromJson(null));
        Assert.Null(PreviewCacheRecord.FromJson("{not json"));
        Assert.Null(PreviewCacheRecord.FromJson("""{"bookId":"","version":0,"pageCount":0}"""));
    }

    // Slice 698 B4: the preview's pick is saved only after the new language's sound is on the phone.
    [Theory]
    [InlineData(false, true, true, true, PreviewSwitchResult.Saved)]
    [InlineData(true, true, true, true, PreviewSwitchResult.Cancelled)]
    [InlineData(false, false, true, true, PreviewSwitchResult.Failed)]
    [InlineData(false, true, false, true, PreviewSwitchResult.Failed)]
    [InlineData(false, true, true, false, PreviewSwitchResult.Failed)]
    public void A_preview_switch_is_saved_only_when_the_file_is_ready_the_same_story_and_its_sound_loaded(bool stopped, bool ready, bool sameStory, bool hasSound, PreviewSwitchResult expected)
    {
        PreviewSwitchResult result = PreviewSwitchRule.Of(stopped, ready, sameStory, hasSound);

        Assert.Equal(expected, result);
        Assert.Equal(expected == PreviewSwitchResult.Saved, PreviewSwitchRule.SavesPick(result));
    }

    [Fact]
    public void A_cancelled_or_failed_switch_saves_nothing_and_each_outcome_has_its_own_count_word()
    {
        Assert.False(PreviewSwitchRule.SavesPick(PreviewSwitchResult.Cancelled));
        Assert.False(PreviewSwitchRule.SavesPick(PreviewSwitchResult.Failed));
        Assert.Equal(["saved", "cancelled", "failed"], new[] { PreviewSwitchResult.Saved, PreviewSwitchResult.Cancelled, PreviewSwitchResult.Failed }.Select(UsageDetail.ShopOutcomeOf));
    }

    // The page turns the fetch's result into a failure word and back before it decides to save: only a null word (a loaded sound) saves.
    [Theory]
    [InlineData(true, false, false, false)] // cancelled
    [InlineData(false, false, true, true)] // not ready
    [InlineData(false, true, false, true)] // another story
    [InlineData(false, true, true, false)] // no sound
    [InlineData(false, true, true, true)] // loaded
    public void The_fetch_result_decides_through_the_rule_whether_the_pick_is_saved(bool stopped, bool ready, bool sameStory, bool hasSound)
    {
        PreviewSwitchResult result = PreviewSwitchRule.Of(stopped, ready, sameStory, hasSound);
        PreviewSwitchFailure failure = PreviewSwitchRule.FailureOf(result, offline: false);

        Assert.Equal(result, PreviewSwitchRule.ResultOf(failure));
        Assert.Equal(!stopped && ready && sameStory && hasSound, PreviewSwitchRule.SavesPick(PreviewSwitchRule.ResultOf(failure)));
        Assert.Equal(failure == PreviewSwitchFailure.None, PreviewSwitchRule.SavesPick(result));
    }

    [Theory]
    [InlineData(PreviewSwitchFailure.Cancelled)]
    [InlineData(PreviewSwitchFailure.EndSheetOpened)]
    [InlineData(PreviewSwitchFailure.PageLeft)]
    [InlineData(PreviewSwitchFailure.NoInternet)]
    [InlineData(PreviewSwitchFailure.SoundFailed)]
    public void A_cancelled_or_failed_load_never_saves_whatever_the_failure(PreviewSwitchFailure failure)
    {
        Assert.False(PreviewSwitchRule.SavesPick(PreviewSwitchRule.ResultOf(failure)));
        Assert.True(PreviewSwitchRule.SavesPick(PreviewSwitchRule.ResultOf(PreviewSwitchFailure.None)));
    }

    [Theory]
    [InlineData(true, PreviewSwitchFailure.NoInternet)]
    [InlineData(false, PreviewSwitchFailure.SoundFailed)]
    public void A_failed_load_says_no_internet_only_when_the_phone_has_none(bool offline, PreviewSwitchFailure expected)
    {
        Assert.Equal(expected, PreviewSwitchRule.FailureOf(PreviewSwitchResult.Failed, offline));
        Assert.True(PreviewSwitchRule.ShowsMissingPill(expected));
    }

    [Theory]
    [InlineData(PreviewSwitchFailure.None)]
    [InlineData(PreviewSwitchFailure.Cancelled)]
    [InlineData(PreviewSwitchFailure.EndSheetOpened)]
    [InlineData(PreviewSwitchFailure.PageLeft)]
    public void A_save_or_a_cancel_shows_no_missing_sound_pill(PreviewSwitchFailure failure) =>
        Assert.False(PreviewSwitchRule.ShowsMissingPill(failure));

    [Fact]
    public void A_cancelled_switch_stays_a_cancel_whether_or_not_the_phone_is_offline()
    {
        Assert.Equal(PreviewSwitchFailure.Cancelled, PreviewSwitchRule.FailureOf(PreviewSwitchResult.Cancelled, offline: true));
        Assert.Equal(PreviewSwitchFailure.None, PreviewSwitchRule.FailureOf(PreviewSwitchResult.Saved, offline: true));
    }

    // Slice 704 A2: the opening language is one the language button lists.
    [Fact]
    public void The_opening_language_is_one_the_button_lists_when_two_or_more_have_sound()
    {
        StoreItem item = Book(3, PreviewAddress, ("fa", 2), ("en", 1)); // sound in fa and en only (the book's own full packs)

        Assert.Equal("fa", PreviewCache.ReadingLanguage(item, "de", null, ["de", "fa", "en"])); // German has no preview sound: the list's first language
        Assert.Equal("en", PreviewCache.ReadingLanguage(item, "de", "en", ["de", "fa", "en"])); // the pick, which has sound
        Assert.Equal("en", PreviewCache.ReadingLanguage(item, "en", null, ["en", "fa"])); // the app language, which has sound
    }

    [Fact]
    public void The_opening_language_keeps_the_old_rule_when_the_button_will_not_show()
    {
        StoreItem item = Book(3, PreviewAddress, ("fa", 2));

        Assert.Equal("en", PreviewCache.ReadingLanguage(item, "en", null, ["en", "fa"])); // one language with sound: no button, the app language as before
        Assert.Equal("en", PreviewCache.ReadingLanguage(Book(3, null), "en", null, ["en", "fa"]));
    }

    [Fact]
    public void The_preview_page_keeps_the_pick_only_through_the_rule_and_opens_in_the_saved_language()
    {
        string page = SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs");

        Assert.Contains("remember: PreviewSwitchRule.SavesPick(result)", page);
        Assert.DoesNotContain("SavesPick(PreviewSwitchResult.Saved)", page);
        Assert.Contains("PreviewSwitchRule.ResultOf(failure)", page);
        Assert.Contains("PreviewSwitchRule.Of(", page);
        Assert.Equal("fa", PreviewCache.ReadingLanguage(Book(3, PreviewAddress, ("fa", 2)), "en", "fa"));
    }

    // Slice 704 A2: the page wiring (the page is a MAUI type this project does not build, so its source is read).
    private static string PreviewPage() => SourceText.Read("src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs");

    [Fact]
    public void The_failure_reasons_are_an_enum_and_no_free_word_is_compared()
    {
        string page = PreviewPage();

        Assert.DoesNotContain("\"page left\"", page);
        Assert.DoesNotContain("\"end sheet opened\"", page);
        Assert.DoesNotContain("string? failure", page);
        Assert.Contains("PreviewSwitchFailure.PageLeft", SourceText.BodyOf(page, "FetchPreviewSoundAsync"));
    }

    [Fact]
    public void The_switch_method_is_no_longer_than_thirty_lines()
    {
        string body = SourceText.BodyOf(PreviewPage(), "SwitchPreviewLanguageAsync");

        Assert.NotEmpty(body);
        Assert.True(body.Split('\n').Length <= 30, $"SwitchPreviewLanguageAsync has {body.Split('\n').Length} lines");
    }

    [Fact]
    public void A_failed_switch_resumes_the_read_only_when_a_read_may_start()
    {
        string keep = SourceText.BodyOf(PreviewPage(), "KeepOldPreviewLanguage");

        Assert.Contains("MayStartPreviewRead()", keep);
        Assert.Contains("_session.Resume(", keep);
        Assert.True(keep.IndexOf("MayStartPreviewRead()", StringComparison.Ordinal) < keep.IndexOf("_session.Resume(", StringComparison.Ordinal));
    }

    [Fact]
    public void An_exception_from_the_preview_open_becomes_a_failed_open_and_the_wait_ends_either_way()
    {
        string open = SourceText.BodyOf(PreviewPage(), "OpenPreviewSoundAsync");

        Assert.Contains("catch (Exception", open);
        Assert.Contains("catch (OperationCanceledException)", open);
        Assert.Contains("DownloadEnded()", open);
        Assert.Contains("// no-fallback:", open);
    }

    [Fact]
    public void The_missing_sound_pill_says_no_internet_only_for_no_internet()
    {
        string pill = SourceText.BodyOf(PreviewPage(), "ShowPreviewSoundMissing");

        Assert.Contains("failure == PreviewSwitchFailure.NoInternet ?", pill);
        Assert.Contains("Reading_SoundFailed", pill);
        Assert.Contains("offline: PreviewPhoneOffline()", SourceText.BodyOf(PreviewPage(), "FetchPreviewSoundAsync"));
    }

    [Fact]
    public void Leaving_the_page_interrupts_a_running_switch_and_the_store_opens_in_a_listed_language()
    {
        Assert.Contains("_previewSwitch.Interrupt()", SourceText.BodyOf(PreviewPage(), "RaisePreviewLeft"));
        Assert.Contains("StoryLanguages.Current().All)", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs").Split("PreviewCache.ReadingLanguage(")[1].Split(';')[0]);
    }

    // ---- Slice 804 C: a silent preview is counted ------------------------------------------------------------------------

    [Fact]
    public void Silence_a_language_with_no_listed_sound_is_unlisted()
    {
        StoreItem item = Book(previewPacks: ("fa", 2));

        Assert.Equal(PreviewSilence.Unlisted, new PreviewSilenceLog().Take(item, "en", fetching: false, hasSound: false));
        Assert.Equal(PreviewSilence.Unlisted, PreviewSilenceLog.ReasonOf(Book(), "en"));
    }

    [Fact]
    public void Silence_a_listed_sound_that_is_not_there_is_failed()
    {
        StoreItem item = Book(previewPacks: ("en", 4));

        Assert.Equal(PreviewSilence.Failed, new PreviewSilenceLog().Take(item, "en", fetching: false, hasSound: false));
    }

    [Fact]
    public void Silence_a_preview_whose_sound_is_on_the_phone_counts_nothing_and_keeps_the_languages_one_count()
    {
        StoreItem item = Book(previewPacks: ("en", 4));
        var open = new PreviewSilenceLog();

        Assert.Null(open.Take(item, "en", fetching: false, hasSound: true)); // one piece that does not play is no silent preview
        Assert.Equal(PreviewSilence.Failed, open.Take(item, "en", fetching: false, hasSound: false)); // and the language's one count was not used up
    }

    [Fact]
    public void Silence_counts_a_language_once_per_open_and_again_in_a_new_open()
    {
        StoreItem item = Book();
        var open = new PreviewSilenceLog();

        Assert.NotNull(open.Take(item, "en", fetching: false, hasSound: false));
        Assert.Null(open.Take(item, "en", fetching: false, hasSound: false)); // switched away and back in the same open
        Assert.NotNull(open.Take(item, "fa", fetching: false, hasSound: false)); // another language counts once too
        Assert.Null(open.Take(item, "fa", fetching: false, hasSound: false));
        Assert.NotNull(new PreviewSilenceLog().Take(item, "en", fetching: false, hasSound: false)); // closing and opening again counts again
    }

    [Fact]
    public void Silence_is_not_counted_while_the_sound_is_still_being_fetched()
    {
        StoreItem item = Book(previewPacks: ("en", 4));
        var open = new PreviewSilenceLog();

        Assert.Null(open.Take(item, "en", fetching: true, hasSound: false));
        Assert.Equal(PreviewSilence.Failed, open.Take(item, "en", fetching: false, hasSound: false)); // the fetch was not held against the language
    }

    [Fact]
    public void Silence_the_page_counts_it_from_the_preview_branch_only_with_the_two_reasons()
    {
        string source = SourceText.Read("src/Dino/DinoReader.App/Reading/SoundPackStatus.cs");
        string branch = SourceText.BodyOf(source, "ReportPreviewNoSound");

        Assert.Contains("ReportPreviewNoSound(book, _preview)", SourceText.BodyOf(source, "ShowAudioStatus"));
        Assert.Contains("fetching: _previewSwitch.Downloading", branch);
        Assert.Contains("hasSound: preview.HasSound", branch);
        Assert.Contains("FallbackReason.PreviewNoSoundUnlisted", branch);
        Assert.Contains("FallbackReason.PreviewNoSoundFailed", branch);
        Assert.Contains("FallbackArea.PremadeAudio", branch);
    }

    [Fact]
    public void Silence_the_preview_opener_tells_the_page_whether_the_sound_is_on_the_phone() => // Slice 805: the Store is the one opener of a preview
        Assert.Matches(@"new PreviewReading\([^;]*opened\.PageCount, opened\.HasSound, ", SourceText.Read("src/Dino/DinoReader.App/Store/StorePage.Preview.cs"));

    [Fact]
    public void Silence_a_successful_language_switch_records_that_the_new_language_has_its_sound()
    {
        string apply = SourceText.BodyOf(PreviewPage(), "ApplyPreviewSwitchAsync");

        Assert.Contains("_preview = preview with { ReadingLanguage = language, HasSound = true };", apply);
        Assert.Single(PreviewPage().Split("ReadingLanguage = language").Skip(1)); // the one place the preview's language changes
    }
}
