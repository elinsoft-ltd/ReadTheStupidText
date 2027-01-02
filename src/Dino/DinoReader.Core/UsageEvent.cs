using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using DeviceContext = Sirous.Reading.Application.Usage.DeviceContext;
using StoreCallFacts = Sirous.Reading.Application.Usage.StoreCallFacts;

namespace DinoReader.Core;

/// <summary>The few things Dino counts (Slice 133, Decision 140). The Worker accepts exactly these names.</summary>
public static class UsageEventName
{
    /// <summary>Slice 643: the three one-time counts of a store book, decided by <see cref="BookPlayNotes"/>: the phone's first finish of it, its first start after that, and its first start in 30 days.</summary>
    public const string BookFirstFinish = "book_first_finish";
    public const string BookReplayed = "book_replayed";
    public const string BookStartedMonth = "book_started_month";

    public const string BookOpened = "book_opened";
    public const string BookFinished = "book_finished";
    public const string StoreDownload = "store_download";
    public const string OwnBookAdded = "own_book_added";
    public const string RecordingMade = "recording_made";
    public const string ReadingLanguageChanged = "reading_language_changed";
    public const string AppOpened = "app_opened";

    /// <summary>Slice 764 item 4: how long the start took, Windows only. <c>count</c> is whole seconds from the process start to the first page's first layout (<see cref="StartTimeUsage"/>). Detail is what the start picture did (<see cref="StartPictureDetail"/>). About no book, once per launch.</summary>
    public const string StartTime = "start_time";

    /// <summary>Slice 756: where this install came from, once per install when it is known; detail is an <see cref="InstallCampaign"/> value. About no book.</summary>
    public const string InstallSource = "install_source";
    public const string WaitShown = "wait_shown";
    public const string WaitCancelled = "wait_cancelled";

    /// <summary>Slice 739 A5: how long one stage of a user's store download took, detail <see cref="UsageDetail.StoreDownloadTime"/>.</summary>
    public const string StoreDownloadTime = "store_download_time";

    /// <summary>Slice 739 B6: how a store download that was cut ended, detail <see cref="UsageDetail.StoreDownloadResume"/>.</summary>
    public const string StoreDownloadResume = "store_download_resume";

    /// <summary>Slice 739 D4: the book page first showed Cancel in a download run (a store book, no detail).</summary>
    public const string DownloadCancelShown = "download_cancel_shown";

    /// <summary>Slice 739 D4: Cancel was pressed, detail <see cref="UsageDetail.DownloadCancelTapped"/> (a store book).</summary>
    public const string DownloadCancelTapped = "download_cancel_tapped";

    /// <summary>Slice 739 D4: how a run started on the store page ended, detail <see cref="UsageDetail.StoreDownloadEnded"/> (a store book).</summary>
    public const string StoreDownloadEnded = "store_download_ended";
    public const string IntroStarted = "intro_started";
    public const string IntroStep = "intro_step";
    public const string IntroEnded = "intro_ended";

    /// <summary>Slice 692: a grown-up's answer to the new-book news page, detail <see cref="UsageDetail.NotifyAsk"/>.</summary>
    public const string NotifyAsk = "notify_ask";

    /// <summary>Slice 789 part D: a read of the book list ended; detail <see cref="UsageDetail.BookListSync"/>, count the books received, seconds the whole seconds it took. About no book.</summary>
    public const string BookListSync = "book_list_sync";

    /// <summary>Slice 701 part D: a step of the tour after setup was reached, or the tour ended; detail is a <see cref="TourUsage"/> name (<c>free_book</c> .. <c>lock</c>, <c>done</c>).</summary>
    public const string TourStep = "tour_step";

    /// <summary>Slice 712: the new-books pop-up was put on screen; <c>count</c> is how many books it held, detail <see cref="UsageDetail.NewBooksFromStart"/> or <see cref="UsageDetail.NewBooksFromNotification"/>.</summary>
    public const string NewBooksShown = "new_books_shown";

    /// <summary>Slice 712: a new-books notification was tapped (no detail).</summary>
    public const string NewBooksNotificationOpened = "new_books_notification_opened";
    public const string StoryLanguagesSet = "story_languages_set";
    public const string StoryLanguageAdded = "story_language_added";
    public const string StoryLanguageSwitched = "story_language_switched";

    /// <summary>Slice 698 A5: the shop showed its books in a story language other than the app language, once per language per app run (language = the story language; no book, no detail).</summary>
    public const string StoreStoryLanguage = "store_story_language";

    /// <summary>Slice 698 B2: a choice on the shop's language button or the preview's switch, detail <see cref="UsageDetail.ShopLanguagePick"/> (<c>&lt;where&gt;:&lt;outcome&gt;</c>); language = the language chosen.</summary>
    public const string ShopLanguagePick = "shop_language_pick";

    // Slice 250: the playback events. Each names its book; read_stopped's detail is a ReadStopReason name (ReadPlaybackNames).
    public const string ReadStarted = "read_started";
    public const string ReadPaused = "read_paused";
    public const string ReadResumed = "read_resumed";
    public const string ReadStopped = "read_stopped";
    public const string BookLeft = "book_left";

    // Slice 288: a reading that reached 30 s of played audio (one per reading). read_paused and read_stopped also carry Seconds.
    public const string BookListened = "book_listened";

    // Slice 267: which voice a read used (detail: AudioPackUsage.ReadVoice), and how one pre-made audio pack download went (detail: started / done / failed:<kind>; Count: the pack version it asked for, Slice 376 item 5).
    public const string ReadVoice = "read_voice";
    public const string AudioPackDownload = "audio_pack_download";

    // Slice 486: the two steps around a book on the Record screen, its name and its ending line (detail: UsageDetail.RecordLine, "<line>:<action>"), and whose voice said each while the book was read (detail: UsageDetail.SpokenLine, "<line>:<voice>").
    public const string RecordLine = "record_line";
    public const string SpokenLine = "spoken_line";

    // Slice 814: the two covers of a book on the reading screen and "Read again" (CoverCounts decides when; all name the book). cover_shown: once per opening (detail CoverWithTitle or CoverSilent); cover_left: once per opening, when it goes
    // (detail CoverItself, CoverNext, CoverSwipe or CoverClosed); back_cover_shown: each time it comes on screen (detail CoverItself, CoverNext or CoverSwipe); ending_done: the ending line stopped (detail EndingWhole or EndingLeft); read_again: no detail.
    public const string CoverShown = "cover_shown";
    public const string CoverLeft = "cover_left";
    public const string BackCoverShown = "back_cover_shown";
    public const string EndingDone = "ending_done";
    public const string ReadAgain = "read_again";

    // Slice 735: a take of the Record screen did not save (detail: RecordSaveRules.Detail, "<where>:<outcome>").
    public const string RecordSaveFailed = "record_save_failed";

    // Slice 720: a read that waited for its sound pack stopped waiting (detail: AudioPackUsage.WaitEnd; Count: whole seconds waited; blob3: the reading language).
    public const string PackWait = "pack_wait";

    // Slice 801: a store book was kept closed because its sound in the reading language is not on the phone (detail: BookDoorUsage.Detail, "<reason>.<stage>"; Count: how many sound languages the phone holds for the book; blob3: the reading language).
    public const string BookClosed = "book_closed";

    // Slice 273: a feature fell back to something else (detail: FallbackUsage.Detail, "<area>:<reason>"; Count: how many times in the session).
    public const string Fallback = "fallback";

    // Slice 313: a shelf book was behind the store (detail: BookUpdateUsage.Detail, "<result>:<from>:<to>", versions only).
    public const string BookUpdate = "book_update";

    // Slice 352: where the app was and what was pressed. All are about no book. screen: UiUsageDetail.Screen ("<screen>:<action>"), tap: UiUsageDetail.Tap ("<screen>:<control>"),
    // setting_changed: UiUsageDetail.Setting ("<setting>:<value>"), app_backgrounded / app_resumed: the screen the app was on.
    public const string Screen = "screen";
    public const string Tap = "tap";
    public const string SettingChanged = "setting_changed";
    public const string AppBackgrounded = "app_backgrounded";
    public const string AppResumed = "app_resumed";

    // Slice 455: a buy, restore or code outcome (detail: PurchaseDetail.Of, "<what>.<outcome>[.<offer>]"); a book's count names the book, every other one names none.
    public const string Purchase = "purchase";

    // Slice 647: the store's price read, both about no book and once per session. prices_shown: PriceReport.ShownDetail ("<live|saved>:<try>"); prices_recovered: PriceReport.RecoveredDetail ("<reason>:<store code>" of the first failure).
    public const string PricesShown = "prices_shown";
    public const string PricesRecovered = "prices_recovered";

    // Slice 774 part A: a visit ended (the lock closed). About no book; detail: LockCloseDetails (tap, after_buying, background, story); sent once per real change from open to locked, never for a lock already closed.
    public const string LockClosed = "lock_closed";

    // Slice 774 part B: the grown-ups' gate, all about no book; detail: GateOrigins, where the gate was opened from, never the question or anything typed. One showing of the gate counts each wrong answer and one end at most (GateCounts):
    // passed, or left (the "Back to my books" button, the system's Back and Esc; not a gate the app closes by itself).
    public const string GatePassed = "gate_passed";
    public const string GateWrongAnswer = "gate_wrong_answer";
    public const string GateLeft = "gate_left";

    // Slice 826 part D: gate_passed and gate_wrong_answer carry "<origin>:<method>" (LockDoors: face, passcode, sum, phone_code). Two more, about no book: gate_face_failed (LockWayCounts.FaceNexts, what was done next) and
    // passcode_forgot (LockWayCounts.ForgotEnds). Never the passcode, and nothing about a face or a finger.
    public const string GateFaceFailed = "gate_face_failed";
    public const string PasscodeForgot = "passcode_forgot";

    // Slice 826 part E (LockWaysUsage): lock_method_set ("<ways>:<default>:<where>"), lock_ways_page ("<where>:<end>") and settings_row ("grown_up_lock"), all about no book.
    public const string LockMethodSet = LockWaysUsage.MethodSetEvent;
    public const string LockWaysPage = LockWaysUsage.PageEvent;
    public const string SettingsRow = LockWaysUsage.SettingsRowEvent;

    // Slice 604: the shelf's reorder mode. All are about no book. reorder_entered: ReorderUsage.BookBucket, reorder_left: ReorderUsage.LeftDetail, reorder_moved and reorder_slow carry no detail
    // (reorder_slow: the first 3 seconds of the mode, the open phase, dropped more than a quarter of their frames; sent once those 3 seconds have passed, even when the mode is left before the steady phase ends).
    public const string ReorderEntered = "reorder_entered";
    public const string ReorderMoved = "reorder_moved";
    public const string ReorderLeft = "reorder_left";
    public const string ReorderSlow = "reorder_slow";
    public const string ReorderCoverRestored = "reorder_cover_restored"; // Slice 788: no detail, no book: a cover hidden by a drag was shown again because the drag's normal end never came

    // Slice 648 E5: the store redesign's counts (the Worker's closed rules: worker/events/dino.ts, worker/events/lists.ts; StoreUsageTests compares them). The first four name a store book (details:
    // book_page_opened StoreOrigins, preview_started UsageDetail.PreviewStartedFrom since Slice 775, preview_end_choice StoreUsage.PreviewEndChoices); dino_plus_opened (detail: StoreUsage.PlusOpenedFrom) and filter_applied (detail: StoreUsage.FilterIdOf) are about no book.
    public const string BookPageOpened = "book_page_opened";
    public const string PreviewStarted = "preview_started";
    public const string PreviewFinished = "preview_finished";
    public const string PreviewEndChoice = "preview_end_choice";

    // Slice 775 part D: what a paid book's page showed about buying it (detail: BookPageUsage.OfferStates) and what a person picked on "Thank you!" (detail: BookPageUsage.AfterPurchaseChoices). Both name a store book.
    public const string BookOfferState = "book_offer_state";
    public const string AfterPurchaseChoice = "after_purchase_choice";

    // Slice 775 part E: the book page's Amazon row was shown (PaperbackShownCounter: once per page opening and link language) and its link opened. Both name a store book; the detail is the link's language.
    public const string PaperbackShown = "paperback_shown";
    public const string PaperbackOpened = "paperback_opened";

    // Slice 806 part D: a store card, a book page or a shelf cover said the book needs a newer app, and that text was tapped (detail: NeedsAppUpdateUsage.Places; blob3: the language the book would open in). Both name a store book.
    public const string NeedsAppUpdateShown = "needs_app_update_shown";
    public const string NeedsAppUpdateTapped = "needs_app_update_tapped";

    public const string DinoPlusOpened = "dino_plus_opened";

    // Slice 777 part A: dino_plus_plan, a plan picked by hand on the Dino Plus page (never the first selection); dino_plus_left, the page closed without buying, once per visit. Both about no book, detail StoreUsage.PlusPlans.
    public const string DinoPlusPlanPicked = "dino_plus_plan";
    public const string DinoPlusLeft = "dino_plus_left";
    public const string FilterApplied = "filter_applied";

    // Slice 777 part B: the day-5 reminder of the free trial. One event about no book; detail TrialReminderDetail (set, not_allowed, shown, opened, cancelled), each once per trial.
    public const string TrialReminder = "trial_reminder";

    // Slice 754 E3: what a shop visit showed and what the store would let a parent do, all about no book (details: ShopUsage; StoreUsageVisitTests compares them with the Worker's lists).
    // store_list and store_offer: once per visit (ShopVisitCounts); payments_blocked: once per run, detail the platform (PaymentsBlockedOnce); purchase_finishing: once when shown and once at its end (FinishingCounts).
    public const string StoreList = "store_list";
    public const string StoreOffer = "store_offer";
    public const string PaymentsBlocked = "payments_blocked";
    public const string PurchaseFinishing = "purchase_finishing";

    // Slice 596: the background downloads, all about no book (details: DownloadUsage). shelf_arrived: once per install, 20 seconds after the shelf first shows with a book added after setup (during the tour or after it); download_plan: once per run, when the link is judged
    // (or not judged because of "only high quality"); first_download: each try of a book's first download; quality_upgrade: each book fetched again in a better quality.
    public const string ShelfArrived = "shelf_arrived";
    public const string DownloadPlan = "download_plan";
    public const string FirstDownload = "first_download";
    public const string QualityUpgrade = "quality_upgrade";

    // Slice 776 part A: the store search. store_search_opened (detail StoreUsage.SearchFromHome or SearchFromAllBooks, the field tapped) when the search page opens; store_search (detail StoreUsage.SearchFound or SearchNothing)
    // once per search when typing stops, about no book; store_search_tapped (detail StoreUsage.SearchTapAuthor, about no book, or SearchTapStory, naming the story). Never the typed words (StoreSearchCounter makes the detail from the result alone).
    public const string StoreSearchOpened = "store_search_opened";
    public const string StoreSearch = "store_search";
    public const string StoreSearchTapped = "store_search_tapped";

    // Slice 776 part B: the author page. author_opened (detail StoreUsage.AuthorFromSearch, AuthorFromBookPage or AuthorFromMoreBy) when it opens; author_sorted (detail StoreUsage.AuthorSortDetail) when another sort is tapped. About no book, never the author's name.
    public const string AuthorOpened = "author_opened";
    public const string AuthorSorted = "author_sorted";

    // Slice 776 part C: "See all" on one of the three top rows of the store home. store_row_opened (detail StoreHome.RowOpenedDetail: free, on_offer or paperbacks). About no book.
    public const string StoreRowOpened = "store_row_opened";

    // store_row_shown: a top row drawn on the home in front of the person, once per row per shop visit (the base of store_row_opened; detail as there). author_pick_shown: the filter's list of writers opened (detail sheet or panel);
    // author_pick_left: it was closed with no pick (detail UsageDetail.AuthorPickLeft). Never a writer's name or typed text.
    public const string StoreRowShown = "store_row_shown";
    public const string AuthorPickShown = "author_pick_shown";
    public const string AuthorPickLeft = "author_pick_left";

    // Slice 773: a kept free book's life on a phone (detail: KeptFreeBooks.Wire(KeptFreeDetail)); names the book.
    public const string KeptFree = "kept_free";
}

/// <summary>
/// Slice 455: the closed detail of a <c>purchase</c> count, <c>&lt;what&gt;.&lt;outcome&gt;</c> or, for a subscription, <c>&lt;what&gt;.&lt;outcome&gt;.&lt;offer&gt;</c>.
/// <c>worker/events.ts</c> holds the same three lists; <c>PurchaseUsageTests</c> compares them. No price, account, transaction or receipt is ever carried.
/// </summary>
public static class PurchaseDetail
{
    public const string Book = "book";
    public const string SubMonthly = "sub_monthly";
    public const string SubYearly = "sub_yearly";
    public const string Restore = "restore";
    public const string Code = "code";

    public const string Shown = "shown";
    public const string Started = "started";
    public const string Bought = "bought";
    public const string Pending = "pending";
    public const string Cancelled = "cancelled";
    public const string Failed = "failed";
    public const string AlreadyOwned = "already_owned";
    public const string Restored = "restored";
    public const string NothingToRestore = "nothing_to_restore";

    /// <summary>Slice 721: a started purchase the store never answered, and a later store read that answered knows no such purchase.</summary>
    public const string Abandoned = "abandoned";

    public const string OfferTrial = "trial";
    public const string OfferPaid = "paid";
    public const string OfferCode = "code";

    private const char Separator = '.';

    public static IReadOnlyList<string> Whats { get; } = [Book, SubMonthly, SubYearly, Restore, Code];

    public static IReadOnlyList<string> Outcomes { get; } = [Shown, Started, Bought, Pending, Cancelled, Failed, AlreadyOwned, Restored, NothingToRestore, Abandoned];

    public static IReadOnlyList<string> Offers { get; } = [OfferTrial, OfferPaid, OfferCode];

    /// <summary>Whether <paramref name="what"/> is one of the two subscription plans, which alone carry an offer.</summary>
    public static bool IsSubscription(string what) => what is SubMonthly or SubYearly;

    /// <summary>The detail of a count; the offer is kept for a subscription (paid when none is given) and left out for everything else.</summary>
    public static string Of(string what, string outcome, string? offer = null) =>
        IsSubscription(what) ? string.Concat(what, Separator, outcome, Separator, offer ?? OfferPaid) : string.Concat(what, Separator, outcome);

    /// <summary>What a store product is: a subscription plan by its product id, anything else a book.</summary>
    public static string WhatOf(string productId) => productId switch
    {
        SubscriptionProducts.Monthly => SubMonthly,
        SubscriptionProducts.Yearly => SubYearly,
        _ => Book,
    };

    /// <summary>The ids in <paramref name="read"/> that are not in <paramref name="logged"/>, each once: the redemptions the app has not counted yet.</summary>
    public static IReadOnlyList<string> NotYetLogged(IEnumerable<string> logged, IEnumerable<string> read)
    {
        var seen = new HashSet<string>(logged);
        return [.. read.Where(id => id.Length > 0 && !seen.Contains(id)).Distinct()];
    }

    /// <summary>The offer a plan was bought on: the free trial when the card promised it, else paid.</summary>
    public static string OfferOf(bool withTrial) => withTrial ? OfferTrial : OfferPaid;

    /// <summary>The offer a subscription buy is counted under once the store was read again: Trial is the free trial, Active is paid, and any other answer (none, unknown, grace, expired: store data that may lag) keeps what the card asked for.</summary>
    public static string OfferAfterBuy(SubscriptionState? stateAfter, string askedOffer) => stateAfter switch
    {
        SubscriptionState.Trial => OfferTrial,
        SubscriptionState.Active => OfferPaid,
        _ => askedOffer,
    };

    /// <summary>The outcome of one Restore purchases press, judged from that press's own fresh read alone: a read that failed or had no internet is failed; a read that holds an owned paid book or an entitled subscription is restored; else nothing to restore.</summary>
    public static string RestoreOutcome(bool readSucceeded, bool hadInternet, bool holdsAnyBook, bool holdsEntitledSubscription) =>
        !readSucceeded || !hadInternet ? Failed : holdsAnyBook || holdsEntitledSubscription ? Restored : NothingToRestore;
}

/// <summary>Slice 228: the one rule for a demo read (the intro's read step), which is not a real reading of a book and so counts no book open, finish or (Slice 250) playback event.</summary>
public static class DemoReadCounting
{
    private static readonly HashSet<string> BookCounts =
    [
        UsageEventName.BookOpened, UsageEventName.BookFinished, UsageEventName.BookLeft,
        UsageEventName.ReadStarted, UsageEventName.ReadPaused, UsageEventName.ReadResumed, UsageEventName.ReadStopped, UsageEventName.ReadVoice, UsageEventName.SpokenLine, UsageEventName.BookListened,
        UsageEventName.BookFirstFinish, UsageEventName.BookReplayed, UsageEventName.BookStartedMonth, // Slice 643: a demo read writes no play note either
        UsageEventName.PackWait, // Slice 750 G: the other reading counts leave the demo out, so does the wait for its pack
        UsageEventName.CoverShown, UsageEventName.CoverLeft, UsageEventName.BackCoverShown, UsageEventName.EndingDone, UsageEventName.ReadAgain, // Slice 814: nor its covers (a free preview is a demo read too)
    ];

    /// <summary>Whether the count <paramref name="eventName"/> may be recorded for a read that is (<paramref name="demoRead"/>) or is not a demo.</summary>
    public static bool Counts(string eventName, bool demoRead) => !demoRead || !BookCounts.Contains(eventName);
}

/// <summary>Where a counted book came from: Dino's own shelf (a starter or a store story) or a grown-up's own book.</summary>
public static class UsageSource
{
    public const string Shelf = "shelf";
    public const string Own = "own";

    /// <summary>The book and source of a count that is about no book (a voice change, an app launch).</summary>
    public const string None = "none";
}

/// <summary>
/// The closed values of <see cref="UsageEvent.Detail"/> (Slice 134, Decision 140): what else a count says besides its book and language. The Worker
/// accepts exactly these shapes per event name, so nothing a grown-up typed or picked from free text can be carried.
/// </summary>
public static class UsageDetail
{
    public const string StoreNoFilter = "none";
    public const string StoreAge = "age";
    public const string StoreAuthor = "author";
    public const string StoreAgeAndAuthor = "age+author";

    public const string KindPhoto = "photo";
    public const string KindPdf = "pdf";
    public const string KindScan = "scan";
    public const string KindTyped = "typed";
    public const string KindDocx = "docx";
    public const string KindTxt = "txt";
    public const string KindMixed = "mixed";

    /// <summary>A book that came back from a backup restore (Slice 191), one count per restored book.</summary>
    public const string KindRestore = "restore";

    public const string PagesOne = "1";
    public const string PagesTwoToFive = "2-5";
    public const string PagesSixToTen = "6-10";
    public const string PagesMore = "11+";

    public const string ChangeCharacterVoice = "character_voice";
    public const string ChangeFlavour = "flavour";
    public const string ChangeNarrator = "narrator";

    public const string IntroFirstRun = "first_run";
    public const string IntroReplay = "replay";
    public const string IntroFinished = "finished";
    public const string IntroSkippedAll = "skipped_all";
    public const string IntroTried = "tried";
    public const string IntroSkipped = "skipped";

    public const string LanguagesFromIntro = "intro";
    public const string LanguagesFromSettings = "settings";

    /// <summary>Separates a wait count's stage from its duration bucket in <c>detail</c> (Slice 148): <c>stalled:2-5</c>.</summary>
    public const char WaitSeparator = ':';

    private const int TwoPages = 2;
    private const int FivePages = 5;
    private const int TenPages = 10;

    /// <summary>Which store filters were in use when a story was downloaded: only whether each was set, never its value.</summary>
    public static string StoreFilters(bool ageSet, bool authorSet) => (ageSet, authorSet) switch
    {
        (true, true) => StoreAgeAndAuthor,
        (true, false) => StoreAge,
        (false, true) => StoreAuthor,
        _ => StoreNoFilter,
    };

    /// <summary>The detail of a wait count: the wait's stage (a <c>UsageWaitStage</c> name) and how long its overlay showed (a <c>UsageBuckets.Duration</c> bucket).</summary>
    public static string Wait(string stage, string durationBucket) => string.Concat(stage, WaitSeparator, durationBucket);

    /// <summary>The detail of a <c>store_download_time</c> count (Slice 739 A5): a <see cref="StoreDownloadStage"/> wire name and a <c>UsageBuckets.Duration</c> bucket, like <c>book_fetch:2-5</c>.</summary>
    public static string StoreDownloadTime(string stage, string durationBucket) => string.Concat(stage, WaitSeparator, durationBucket);

    /// <summary>The detail of a <c>store_download_resume</c> count (Slice 739 B6): the file (<c>book</c> or <c>audio</c>) and the outcome (<c>resumed</c>, <c>restarted</c>, <c>gave_up</c>), like <c>book:resumed</c>.</summary>
    public static string StoreDownloadResume(ResumeFile file, ResumeOutcome outcome) => ResumeWire.Detail(file, outcome);

    /// <summary>The detail of a <c>download_cancel_tapped</c> count (Slice 739 D4): <c>purchase_wait</c>, <c>network_wait</c>, <c>book</c> or <c>audio</c>.</summary>
    public static string DownloadCancelTapped(DownloadCancelStage stage) => DownloadCancelWire.NameOf(stage);

    /// <summary>The detail of a <c>store_download_ended</c> count (Slice 739 D4): <c>done</c>, <c>failed</c>, <c>cancelled</c> or <c>audio_cancelled</c>.</summary>
    public static string StoreDownloadEnded(DownloadEndedOutcome outcome) => DownloadCancelWire.NameOf(outcome);

    /// <summary>The detail of an intro step count (Slice 155): the step (an <see cref="IntroSteps"/> name) and the action (<c>tried</c> or <c>skipped</c>), like <c>store:tried</c>.</summary>
    public static string IntroStepAction(string step, bool tried) => string.Concat(step, WaitSeparator, tried ? IntroTried : IntroSkipped);

    /// <summary>Slice 775 C4: where a free preview was started (<c>preview_started</c>): a cover on the shelf, or the book page in the shop. Equal to the Worker's <c>PREVIEW_STARTED_FROM</c>.</summary>
    public const string PreviewFromShelf = "shelf";
    public const string PreviewFromBookPage = "book_page";

    public static IReadOnlyList<string> PreviewStartedFrom { get; } = [PreviewFromShelf, PreviewFromBookPage];

    /// <summary>Slice 692: where the new-book news page was answered (<c>notify_ask</c> detail, first half).</summary>
    public const string NotifyWhereOnboarding = "onboarding";
    public const string NotifyWhereUnlock = "unlock";

    /// <summary>Slice 692: the answer (second half): a yes the phone allowed, a yes the phone blocks, or "Not now".</summary>
    public const string NotifyYesAllowed = "yes_allowed";
    public const string NotifyYesBlocked = "yes_blocked";
    public const string NotifyNotNow = "not_now";

    /// <summary>The detail of a <c>notify_ask</c> count (Slice 692): <c>&lt;where&gt;:&lt;answer&gt;</c>, like <c>unlock:yes_blocked</c>.</summary>
    public static string NotifyAsk(bool onboarding, string answer) => string.Concat(onboarding ? NotifyWhereOnboarding : NotifyWhereUnlock, WaitSeparator, answer);

    /// <summary>Slice 789 part D: which read of the book list it was (<c>book_list_sync</c> detail, first half): the first, whole one, or one for the changes only.</summary>
    public const string BookListSyncFirst = "first";
    public const string BookListSyncChanges = "changes";

    /// <summary>Slice 789 part D: how the read ended (second half): read and written, not read, or read whole again because the count did not match.</summary>
    public const string BookListSyncOk = "ok";
    public const string BookListSyncFailed = "failed";
    public const string BookListSyncCountDiffers = "count_differs";

    public static IReadOnlyList<string> BookListSyncHow { get; } = [BookListSyncFirst, BookListSyncChanges];

    public static IReadOnlyList<string> BookListSyncResults { get; } = [BookListSyncOk, BookListSyncFailed, BookListSyncCountDiffers];

    /// <summary>The detail of a <c>book_list_sync</c> count (Slice 789 part D): <c>&lt;first|changes&gt;:&lt;ok|failed|count_differs&gt;</c>.</summary>
    public static string BookListSync(bool first, string result) => string.Concat(first ? BookListSyncFirst : BookListSyncChanges, WaitSeparator, result);

    /// <summary>Slice 698 B2: where a shop language choice was made (<c>shop_language_pick</c> detail, first half) and how it ended (second half).</summary>
    public const string ShopWhereHome = "home";
    public const string ShopWhereAllBooks = "all_books";
    public const string ShopWhereBookPage = "book_page";
    public const string ShopWherePreview = "preview";
    public const string ShopWhereSearch = "search";
    public const string ShopWhereAuthor = "author";
    public const string ShopWhereAuthorPick = "author_pick";

    // Slice 776 part C: the closed words of the counts of the filter's list of writers (never a writer's name or typed text).
    public const string AuthorPickFromSheet = "sheet";
    public const string AuthorPickFromPanel = "panel";
    public const string AuthorPickLeftByButton = "button";
    public const string AuthorPickLeftByBack = "back";
    public const string AuthorPickLeftByPage = "closed"; // the sheet or All books under it closed

    public static IReadOnlyList<string> AuthorPickOpenedFrom { get; } = [AuthorPickFromSheet, AuthorPickFromPanel];

    public static IReadOnlyList<string> AuthorPickLeft { get; } = [AuthorPickLeftByButton, AuthorPickLeftByBack, AuthorPickLeftByPage];

    public const string ShopSaved = "saved";
    public const string ShopCancelled = "cancelled";
    public const string ShopFailed = "failed";

    /// <summary>The detail of a <c>shop_language_pick</c> count (Slice 698 B2), like <c>home:saved</c> or <c>preview:failed</c>.</summary>
    public static string ShopLanguagePick(string where, string outcome) => string.Concat(where, WaitSeparator, outcome);

    /// <summary>The outcome word of a preview switch's result.</summary>
    public static string ShopOutcomeOf(PreviewSwitchResult result) => result switch
    {
        PreviewSwitchResult.Saved => ShopSaved,
        PreviewSwitchResult.Cancelled => ShopCancelled,
        _ => ShopFailed,
    };

    /// <summary>Slice 712: where a <c>new_books_shown</c> pop-up came from (its detail): the cold start, or a tapped notification.</summary>
    public const string NewBooksFromStart = "start";
    public const string NewBooksFromNotification = "notification";

    /// <summary>The answer a Yes counts as, from what the switch shows afterwards.</summary>
    public static string NotifyYesAnswer(PushSwitchState state) => state == PushSwitchState.BlockedByPhone ? NotifyYesBlocked : NotifyYesAllowed;

    /// <summary>Slice 486: the lines around a book, in a <c>record_line</c> or <c>spoken_line</c> detail (first half). The playlist's "Now, the story of ..." is only ever spoken.</summary>
    public const string LineTitle = "title";
    public const string LineEnding = "ending";
    public const string LineNowStory = "now_story";

    /// <summary>Slice 486: what happened on the title or ending step of the Record screen (second half): it was shown, a button was tapped, or the family's take was kept (<see cref="LineRecorded"/>). A step ends recorded, or with skip, or it is left with done or back.</summary>
    public const string LineShown = "shown";
    public const string LineRecord = "record";
    public const string LineStop = "stop";
    public const string LineRecordAgain = "record_again";
    public const string LinePlay = "play";
    public const string LinePlayOld = "play_old";
    public const string LineKeepOld = "keep_old";
    public const string LineNext = "next";
    public const string LineSkip = "skip";
    public const string LineDone = "done";
    public const string LineBack = "back";
    public const string LineUseDino = "use_dino";
    public const string LineUndo = "undo";
    public const string LineRecorded = "recorded";

    /// <summary>Slice 486: whose voice said a line of a read.</summary>
    public const string VoiceFamily = "family";
    public const string VoiceNarrator = "narrator";

    /// <summary>Slice 814: whether the title is said over the front cover (the detail of <c>cover_shown</c>).</summary>
    public const string CoverWithTitle = "title";
    public const string CoverSilent = "silent";

    /// <summary>Slice 814: how a cover came or went (the detail of <c>cover_left</c> and <c>back_cover_shown</c>): the reading turned the page, the child pressed Next, or swiped; <see cref="CoverClosed"/> is the book closed on its front cover.</summary>
    public const string CoverItself = "itself";
    public const string CoverNext = "next";
    public const string CoverSwipe = "swipe";
    public const string CoverClosed = "closed";

    /// <summary>The ways a page turn reaches or leaves a cover; the front cover also goes with <see cref="CoverClosed"/>.</summary>
    public static readonly IReadOnlyList<string> CoverTurns = [CoverItself, CoverNext, CoverSwipe];

    /// <summary>Slice 814: whether the ending line was said to its end (the detail of <c>ending_done</c>).</summary>
    public const string EndingWhole = "whole";
    public const string EndingLeft = "left";

    /// <summary>The detail of a <c>record_line</c> count (Slice 486): <c>&lt;line&gt;:&lt;action&gt;</c>, like <c>title:skip</c>.</summary>
    public static string RecordLine(SpokenLine line, string action) => string.Concat(LineName(line), WaitSeparator, action);

    /// <summary>The detail of a <c>spoken_line</c> count (Slice 486): <c>&lt;line&gt;:&lt;voice&gt;</c>, like <c>ending:family</c>.</summary>
    public static string SpokenLine(SpokenLine line, bool family) => string.Concat(LineName(line), WaitSeparator, family ? VoiceFamily : VoiceNarrator);

    private static string LineName(SpokenLine line) => line switch
    {
        Core.SpokenLine.Ending => LineEnding,
        Core.SpokenLine.NowStory => LineNowStory,
        _ => LineTitle,
    };

    /// <summary>The detail of a story-languages count (Slice 173): how many story languages there are now (1 to 3) and where the parent set them (<see cref="LanguagesFromIntro"/> or <see cref="LanguagesFromSettings"/>), like <c>2:settings</c>.</summary>
    public static string StoryLanguages(int count, string where) => string.Concat(count.ToString(CultureInfo.InvariantCulture), WaitSeparator, where);

    /// <summary>The detail of an own-book count (Slice 178): how the book came in (a <c>Kind</c> value) and its page-count bucket, like <c>pdf:6-10</c>.</summary>
    public static string OwnBookAdded(string kind, int pageCount) => string.Concat(kind, WaitSeparator, PagesBucket(pageCount));

    /// <summary>
    /// The detail of the count for a book a backup restore put back (Slice 191), like <c>restore:2-5</c>, or null when the book is not the grown-up's own:
    /// a restored starter or store book has a <see cref="Story.SourceId"/> and is not counted (the store download already was).
    /// </summary>
    public static string? RestoredBook(Story restored) =>
        restored.SourceId is null ? OwnBookAdded(KindRestore, restored.Pages.Count) : null;

    /// <summary>How many pages of a book have a parent recording, as a bucket (never the exact count).</summary>
    public static string PagesBucket(int recordedPages) => recordedPages switch
    {
        < TwoPages => PagesOne,
        <= FivePages => PagesTwoToFive,
        <= TenPages => PagesSixToTen,
        _ => PagesMore,
    };
}

/// <summary>
/// Names an own book's kind from where each of its saved pages came in (Slice 178): all pages from one source give that kind, pages from
/// more than one source, or pages written in the wizard beside an import, give <see cref="UsageDetail.KindMixed"/>, and a book with
/// no import at all is <see cref="UsageDetail.KindTyped"/>.
/// </summary>
public static class OwnBookKind
{
    /// <summary>The kind for pages that came in by <paramref name="origins"/> (a <see cref="UsageDetail"/> kind each; null is a page written by hand).</summary>
    public static string Of(IEnumerable<string?> origins)
    {
        List<string> kinds = origins.Select(o => o ?? UsageDetail.KindTyped).Distinct().ToList();
        return kinds.Count switch
        {
            0 => UsageDetail.KindTyped,
            1 => kinds[0],
            _ => UsageDetail.KindMixed,
        };
    }
}

/// <summary>The first-run intro's steps in order (Slice 155, Decision 160): (Slice 228) the two places and a read step, then recording a book, adding an own book, and (Slice 173) the story languages. Slice 261 took the store step out (the first-run book picker replaced it). The index is what is saved, so a restart resumes at the same step.</summary>
public static class IntroSteps
{
    public const string Places = "places";
    public const string Read = "read";
    public const string Record = "record";
    public const string Languages = "languages";

    // Slice 362: the steps of the new first run (OnboardingFlow, five since Slice 418; the retired Corner name stays for apps that sent it) count under these closed names; the old wizard names above stay for apps released before it and for the wizard's last installs.
    public const string Language = "language";
    public const string StoryLanguages = "story_languages";
    public const string Listen = "listen";
    public const string Voice = "voice";
    public const string Corner = "corner";
    public const string Notifications = "notifications";

    /// <summary>Slice 826 F: the lock step, between voice and notifications.</summary>
    public const string Lock = "lock";

    /// <summary>The names of the first run's steps in path order (Slice 362; Slice 629 added notifications, Slice 826 the lock; Corner is retired but kept), which the Worker lists next to the wizard's. The Worker also keeps the retired "books" (Slice 701) for apps that still send it.</summary>
    public static readonly IReadOnlyList<string> Onboarding = [Language, StoryLanguages, Listen, Voice, Lock, Notifications, Corner];

    /// <summary>The retired add-your-own-book step (Slice 278): no longer shown, but apps released before it still send <c>add:tried</c> and <c>add:skipped</c>, so the Worker keeps the name.</summary>
    public const string Add = "add";

    /// <summary>The retired store step (Slice 261): no longer shown, but apps released before it still send <c>store:tried</c>, so the Worker keeps accepting the name.</summary>
    public const string Store = "store";

    private static readonly string[] Order = [Places, Read, Record, Languages];

    public static int Count => Order.Length;

    /// <summary>The name of step <paramref name="index"/> (0-based), or null outside the list.</summary>
    public static string? NameAt(int index) => index >= 0 && index < Order.Length ? Order[index] : null;

    /// <summary>True while <paramref name="index"/> names a step; a saved value outside the list means the intro is not running.</summary>
    public static bool IsStep(int index) => NameAt(index) is not null;
}

/// <summary>
/// One anonymous count (Slice 133, Decision 140): a name plus context, and nothing that identifies a person or a device. The book is the
/// shelf book's package id (32 lower-case hex digits) or <see cref="UsageSource.Own"/> for a grown-up's own book, never a title; the day is
/// the UTC date, no finer. <see cref="SampleRate"/> is the share of launches counted when this was queued, so the Worker can weight each count by 1 / rate.
/// <see cref="Detail"/> (Slice 134) is the event's one extra closed value (see <see cref="UsageDetail"/>), empty for the reader events; a count about no book has <see cref="UsageSource.None"/> as book and source.
/// <see cref="Session"/> and <see cref="Seq"/> (Slice 250) are the per-launch random session id (32 hex digits, in memory and on disk only inside unsent queued counts, never reused for a later launch) and the count's order inside it; null for a count made before they existed.
/// <see cref="Count"/> and <see cref="DeviceCount"/> (Slice 273) are two optional whole numbers: a <c>fallback</c> count's number of times in the session, and a <c>read_voice</c> count's pieces read by clips (<see cref="Count"/>) and by the device voice (<see cref="DeviceCount"/>); on a failed <c>purchase</c> count <see cref="DeviceCount"/> is the store's code (Slice 721, <c>StoreCodes</c>); left out of the JSON when null.
/// <see cref="Screen"/> (Slice 352) is the screen the app was on when the count was made (a <see cref="UiScreens"/> name; the Worker keeps it as <c>blob20</c>), left out of the JSON when null.
/// <see cref="ListenNo"/> and <see cref="PlanState"/> (Slice 500) are two more closed values every count carries: the range of this phone's listen number and its plan state (see <see cref="UsageContext"/>); the Worker keeps them as <c>double7</c> and <c>double8</c> codes and leaves them out of the JSON when null.
/// <see cref="Seconds"/> (Slice 288) is the whole seconds of audio played since the previous paused or stopped row of the reading, on <c>read_paused</c> and <c>read_stopped</c> (always, 0 allowed; never on <c>book_listened</c>), and on a <c>purchase</c> outcome the whole seconds since that purchase was started (Slice 721); left out of the JSON when null.
/// <see cref="Test"/> and <see cref="Unverified"/> (Slice 502) are set only on a <c>purchase</c> count: Test when the store says the buy was a test one (a Play license tester, an Apple sandbox buy), Unverified when the store check gave no answer. The Worker writes such a count to <c>dino_usage_beta</c>, never <c>dino_usage</c>; left out of the JSON when null.
/// <see cref="Id"/> (Slice 523) is a stable random id (32 hex digits) on a <c>purchase</c> count only, so the queued count can be replaced in place by the check's answer and the Worker ignores an id it has already seen; tied to no install or person; left out of the JSON when null.
/// <see cref="TextVersion"/> and <see cref="PackVersion"/> (Slice 622) are on a <c>premade_audio</c> fallback only: the book text version installed on the phone and the audio pack version installed for the reading language (null when unknown), so a stale text can be told from a stale pack; the Worker keeps them as <c>double9</c> and <c>double10</c>.
/// <see cref="MissedPosition"/> (Slice 572) is on a <c>premade_audio</c> fallback only: the lowest pack position (the manifest's index; a number, never text) that missed for the row's reason, so a mismatch names its piece; the Worker keeps it as <c>double11</c>.
/// <see cref="FailSource"/>, <see cref="FailSite"/>, <see cref="HttpStatus"/>, <see cref="Network"/>, <see cref="TryNo"/> and <see cref="ElapsedMs"/> (Slice 754 E1) are on a <c>store:*</c> fallback only (<see cref="WithCall"/>).
/// <see cref="OwnedUnread"/> (Slice 754 E6) is true on a <c>purchase</c> count whose sheet opened although the store had not said what the account owns; the Worker keeps it as <c>double18</c> = 1; null on every other count.
/// <see cref="InstallCampaign"/> (Slice 756) is where the install came from (an <c>InstallCampaign</c> value: a campaign name of ours or a fixed word) on every count once it is known, left out until then and on a platform with no source; the Worker forwards it to Ninjalog only.
/// </summary>
public sealed record UsageEvent(string Name, string Book, string Language, string Source, bool HasRecording, string Version, string Platform, string Day, double SampleRate, string Detail = "", string? Session = null, int? Seq = null, int? Count = null, int? DeviceCount = null, int? Seconds = null, string? UiLang = null, string? InstallAge = null, string? LaunchNo = null, int? SinceLaunch = null, string? Screen = null, string? ListenNo = null, string? PlanState = null, bool? Test = null, bool? Unverified = null, string? Id = null, int? TextVersion = null, int? PackVersion = null, int? MissedPosition = null,
    string? FailSource = null, string? FailSite = null, int? HttpStatus = null, string? Network = null, int? TryNo = null, int? ElapsedMs = null, bool? OwnedUnread = null, string? InstallCampaign = null)
{
    /// <summary>Slice 754 E1: this count with the facts of the store call that failed (<c>store:*</c> fallbacks only); the Worker keeps them as <c>double12</c> to <c>double17</c>.</summary>
    public UsageEvent WithCall(StoreCallFacts facts)
    {
        StoreCallFacts kept = facts.InRange();
        return this with { FailSource = kept.Source, FailSite = kept.Site, HttpStatus = kept.HttpStatus, Network = kept.Network, TryNo = kept.Try, ElapsedMs = kept.ElapsedMs };
    }

    /// <summary>Slice 754: the line a Debug or test build writes for the count (<c>analytics-event &lt;name&gt; &lt;fields&gt;</c>), so a device check reads what was counted without anything leaving the phone.</summary>
    public string MarkerLine()
    {
        (string Name, object? Value)[] fields =
        [
            ("detail", Detail.Length == 0 ? null : Detail), ("count", Count), ("code", DeviceCount), ("seconds", Seconds), ("source", FailSource), ("site", FailSite), ("http", HttpStatus), ("network", Network), ("try", TryNo), ("ms", ElapsedMs),
            ("ownedUnread", OwnedUnread),
        ];
        return string.Join(' ', fields.Where(field => field.Value is not null).Select(field => $"{field.Name}={field.Value}").Prepend($"analytics-event {Name}"));
    }

    private const int PackageIdLength = 32;
    private const string DayFormat = "yyyy-MM-dd";

    /// <summary>
    /// The count for <paramref name="name"/> about <paramref name="story"/>; <paramref name="language"/> is the language it was read in (Slice 173), the book's own when null. Only a book that came from the starters or the store
    /// (<paramref name="fromCatalogue"/>) with a usable package id is a shelf book; any other book, a re-imported own one included, counts as the grown-up's own.
    /// </summary>
    public static UsageEvent For(string name, Story story, bool fromCatalogue, double sampleRate, string version, AppPlatform platform, DateTimeOffset now, string detail = "", string? language = null)
    {
        string? shelfId = fromCatalogue ? ShelfId(story.SourceId) : null;
        return new UsageEvent(
            name,
            shelfId ?? UsageSource.Own,
            language ?? story.Language,
            shelfId is null ? UsageSource.Own : UsageSource.Shelf,
            StoryRecordings.Count(story) > 0,
            version,
            platform.ToString().ToLowerInvariant(),
            DayOf(now),
            sampleRate,
            detail);
    }

    /// <summary>A count about a store story (by its package id, <paramref name="storyId"/>) the user has not necessarily got yet; null when the id is not a package id.</summary>
    public static UsageEvent? ForShelfBook(string name, string storyId, string language, string detail, double sampleRate, string version, AppPlatform platform, DateTimeOffset now) =>
        ShelfId(storyId) is { } id
            ? new UsageEvent(name, id, language, UsageSource.Shelf, false, version, platform.ToString().ToLowerInvariant(), DayOf(now), sampleRate, detail)
            : null;

    /// <summary>A count that is about no book (a voice change, a launch): <paramref name="language"/> is the one that matters for it.</summary>
    public static UsageEvent ForNoBook(string name, string language, string detail, double sampleRate, string version, AppPlatform platform, DateTimeOffset now) =>
        new(name, UsageSource.None, language, UsageSource.None, false, version, platform.ToString().ToLowerInvariant(), DayOf(now), sampleRate, detail);

    /// <summary>The language code a count sends when it is about no language (a wait count, Slice 148); the Worker takes only this for those counts.</summary>
    public const string NoLanguage = "und";

    private static string DayOf(DateTimeOffset now) => now.UtcDateTime.ToString(DayFormat, CultureInfo.InvariantCulture);

    /// <summary>The package id in its stored form (hex digits, no dashes, lower case), or null when <paramref name="sourceId"/> is missing or not an id.</summary>
    public static string? ShelfId(string? sourceId)
    {
        string compact = (sourceId ?? string.Empty).Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        return compact.Length == PackageIdLength && compact.All(Uri.IsHexDigit) ? compact : null;
    }
}

/// <summary>
/// The context every count carries (Slice 351): <see cref="UsageEvent.UiLang"/> (the app's screen language), <see cref="UsageEvent.InstallAge"/> and <see cref="UsageEvent.LaunchNo"/> (closed buckets from a first-launch date and a launch count that stay on the device, never sent)
/// and <see cref="UsageEvent.SinceLaunch"/> (whole seconds since this launch started). No install id: the buckets cannot tell two installs apart. The Worker keeps the same closed lists.
/// </summary>
public static class UsageContext
{
    public const string AgeFirst = "first";
    public const string AgeSameDay = "d0";
    public const string AgeFirstWeek = "d1_7";
    public const string AgeFirstMonth = "d8_30";
    public const string AgeLater = "d31_plus"; // Slice 500: no longer sent (the ranges below replace it); the Worker still accepts it from old builds
    public const string AgeMonths1To3 = "m1_3";
    public const string AgeMonths3To6 = "m3_6";
    public const string AgeMonths6To9 = "m6_9";
    public const string AgeMonths9To12 = "m9_12";
    public const string AgeYear1 = "y1";
    public const string AgeYear2 = "y2";
    public const string AgeYear3 = "y3";
    public const string AgeYear4 = "y4";
    public const string AgeYears5Plus = "y5_plus";

    public const string LaunchFirst = "1";
    public const string LaunchSecond = "2";
    public const string LaunchFew = "3_5";
    public const string LaunchMany = "6_20";
    public const string LaunchLots = "21_100";
    public const string LaunchOver = "100_plus";

    /// <summary>Slice 500: the listen-number range of a phone that has not finished a listen yet; every other listen range is a launch range (the same closed list).</summary>
    public const string ListenNone = "0";

    public const string PlanNever = "never";
    public const string PlanTrialDays1To2 = "trial_d1_2";
    public const string PlanTrialDays3To5 = "trial_d3_5";
    public const string PlanTrialDays6To7 = "trial_d6_7";
    public const string PlanPaid = "paid";
    public const string PlanExpired = "expired";

    /// <summary>The cap of <see cref="UsageEvent.SinceLaunch"/>: one day.</summary>
    public const int MaxSinceLaunch = 86_400;

    private const int OneWeek = 7;
    private const int OneMonth = 30;
    private const int ThreeMonths = 90;
    private const int SixMonths = 180;
    private const int NineMonths = 270;
    private const int OneYear = 365;
    private const int TwoYears = 730;
    private const int ThreeYears = 1095;
    private const int FourYears = 1460;
    private const int FiveYears = 1825;
    private const int SecondLaunch = 2;
    private const int FifthLaunch = 5;
    private const int TwentiethLaunch = 20;
    private const int HundredthLaunch = 100;
    private const int TrialDays = 7;
    private const int TrialDay2 = 2;
    private const int TrialDay5 = 5;

    /// <summary>The age bucket of an install whose first launch was on <paramref name="firstLaunch"/>, seen at a launch on <paramref name="today"/>; <paramref name="launchNumber"/> 1 is the first launch itself.</summary>
    public static string InstallAgeOf(DateOnly firstLaunch, DateOnly today, int launchNumber)
    {
        int days = Math.Max(0, today.DayNumber - firstLaunch.DayNumber);
        return (launchNumber, days) switch
        {
            (<= 1, 0) => AgeFirst,
            (_, 0) => AgeSameDay,
            (_, <= OneWeek) => AgeFirstWeek,
            (_, <= OneMonth) => AgeFirstMonth,
            (_, <= ThreeMonths) => AgeMonths1To3,
            (_, <= SixMonths) => AgeMonths3To6,
            (_, <= NineMonths) => AgeMonths6To9,
            (_, <= OneYear) => AgeMonths9To12,
            (_, <= TwoYears) => AgeYear1,
            (_, <= ThreeYears) => AgeYear2,
            (_, <= FourYears) => AgeYear3,
            (_, <= FiveYears) => AgeYear4,
            _ => AgeYears5Plus,
        };
    }

    /// <summary>The launch-count range of the <paramref name="launchNumber"/>th launch (1 for the first); never an exact count (Slice 500).</summary>
    public static string LaunchNoOf(int launchNumber) => launchNumber switch
    {
        < SecondLaunch => LaunchFirst,
        SecondLaunch => LaunchSecond,
        <= FifthLaunch => LaunchFew,
        <= TwentiethLaunch => LaunchMany,
        <= HundredthLaunch => LaunchLots,
        _ => LaunchOver,
    };

    /// <summary>Slice 500: the range of the listen number (how many 30-second listens this phone has had, the one being counted included); 0 or less is <see cref="ListenNone"/>, the rest use the launch ranges.</summary>
    public static string ListenNoOf(int listens) => listens <= 0 ? ListenNone : LaunchNoOf(listens);

    /// <summary>
    /// Slice 500: the plan state a count carries, read from the held subscription record only (no store call). No record, or an Expired one that never had an end date or product, is "never";
    /// a Trial is split by its day (the day comes from the record's end date, a trial being <see cref="TrialDays"/> days; without one, from <paramref name="trialSeen"/>, the day this phone first saw the trial, else day 1);
    /// Active and InGrace are "paid"; any other Expired record is "expired".
    /// </summary>
    public static string PlanStateOf(SubscriptionRecord? record, DateTimeOffset now, DateOnly? trialSeen = null) => record?.State switch
    {
        SubscriptionState.Trial => TrialPlanState(record, now, trialSeen),
        SubscriptionState.Active or SubscriptionState.InGrace => PlanPaid,
        SubscriptionState.Expired => record.EndsAt is null && record.ProductId is null ? PlanNever : PlanExpired,
        _ => PlanNever,
    };

    private static string TrialPlanState(SubscriptionRecord record, DateTimeOffset now, DateOnly? trialSeen)
    {
        // Check finding 2: every trial is the stores' 7-day free trial (BookAccess's 7-day offer, FakePurchases, Decision 6's grace is added only to an entitled read's end of "now"), so an end more than 7 days away is
        // not a longer trial but a clock or estimate overshoot; it is clamped to day 1 on purpose. No product has a longer trial, so there is no bucket for one.
        int day = record.EndsAt is { } ends
            ? TrialDays + 1 - (int)Math.Clamp(Math.Ceiling((ends - now).TotalDays), 1, TrialDays)
            : 1 + Math.Max(0, trialSeen is { } seen ? DateOnly.FromDateTime(now.UtcDateTime).DayNumber - seen.DayNumber : 0);
        return day switch
        {
            <= TrialDay2 => PlanTrialDays1To2,
            <= TrialDay5 => PlanTrialDays3To5,
            _ => PlanTrialDays6To7,
        };
    }

    /// <summary>Whole seconds since the launch started, from 0 up to <see cref="MaxSinceLaunch"/>.</summary>
    public static int SinceLaunchOf(TimeSpan elapsed) => (int)Math.Clamp(Math.Floor(elapsed.TotalSeconds), 0, MaxSinceLaunch);
}

/// <summary>
/// The two values kept on the device between launches (Slice 351): the day of the first launch and the number of launches so far. <see cref="Begin"/> counts a launch and
/// gives back the new values to save and the buckets this launch's counts carry. Pure, so a test pins it; the app saves the values in preferences and never sends them.
/// </summary>
public static class LaunchHistory
{
    private const string DayFormat = "yyyy-MM-dd";

    /// <summary>What a launch stamps on its counts, and what to save.</summary>
    public readonly record struct Launch(string FirstDay, int Number, string InstallAge, string LaunchNo);

    /// <summary>Counts a launch on <paramref name="today"/>; a missing or damaged <paramref name="storedFirstDay"/> or a count below 0 makes this the first launch.</summary>
    public static Launch Begin(string? storedFirstDay, int storedLaunches, DateOnly today)
    {
        bool known = DateOnly.TryParseExact(storedFirstDay, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly first) && storedLaunches >= 0;
        int number = known ? storedLaunches + 1 : 1;
        DateOnly firstDay = known ? first : today;
        return new Launch(firstDay.ToString(DayFormat, CultureInfo.InvariantCulture), number, UsageContext.InstallAgeOf(firstDay, today, number), UsageContext.LaunchNoOf(number));
    }
}

/// <summary>The request body of <c>POST /api/events</c> and the rule for who is counted at all.</summary>
public static class UsageBatch
{
    /// <summary>The Worker refuses more than this in one request.</summary>
    public const int MaxEvents = 50;

    /// <summary>Slice 352: the app's queue sends as soon as this many counts wait, and in batches of this size, so a busy session never meets the Worker's 50-count / 32 KB cap.</summary>
    public const int FlushAt = 40;

    public const int SchemaVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>The JSON body for <paramref name="events"/> (at most <see cref="MaxEvents"/>; send longer lists in slices) with the optional <paramref name="device"/> object (Slice 166), left out when null. Slice 623: <paramref name="tester"/> marks an install that made a store test buy; the Worker then writes the whole batch to the beta dataset (left out when false).</summary>
    public static string ToJson(IReadOnlyList<UsageEvent> events, DeviceContext? device = null, bool tester = false) => JsonSerializer.Serialize(new { schemaVersion = SchemaVersion, device, tester = tester ? true : (bool?)null, events }, Options);

    /// <summary>The events in a stored queue, or none when <paramref name="json"/> is missing or damaged.</summary>
    public static List<UsageEvent> ParseQueue(string? json)
    {
        try
        {
            return string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<UsageEvent>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            // no-fallback: usage code never reports on itself; a damaged queue is dropped
            return [];
        }
    }

    public static string QueueToJson(IReadOnlyList<UsageEvent> events) => JsonSerializer.Serialize(events, Options);

    /// <summary>
    /// True when a session with this <paramref name="roll"/> (a random number from 0 up to but not including 1) is counted at the config's
    /// <paramref name="telemetry"/>: the switch is on and the roll is under the sample rate. No id is involved, so the roll is made once per app launch.
    /// </summary>
    public static bool Samples(TelemetryConfig telemetry, double roll) => telemetry.Enabled && roll < telemetry.SampleRate;
}

/// <summary>Slice 806 D5: the closed words of <c>needs_app_update_shown</c> and <c>needs_app_update_tapped</c>; <c>worker/events/lists.ts</c> holds the same list and a test compares them.</summary>
public static class NeedsAppUpdateUsage
{
    public const string StoreCard = "store_card";
    public const string BookPage = "book_page";
    public const string Shelf = "shelf";

    public static IReadOnlyList<string> Places { get; } = [StoreCard, BookPage, Shelf];
}

/// <summary>
/// Slice 806 D5: counts a card's "update the app" words once for each book a shop visit really shows. A card can be drawn while the shop is hidden, and one book can stand on several cards (a home row, All books), so the
/// cards say when they come and go and the visit says when it begins: what is up then counts, what comes later counts then. Main thread only.
/// </summary>
public sealed class CardUpdateWatch
{
    private readonly Dictionary<string, int> _up = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _counted = new(StringComparer.OrdinalIgnoreCase);
    private bool _visiting;

    /// <summary>A card with the words came up; true when this visit has not counted its book yet.</summary>
    public bool CameUp(string bookId)
    {
        _up[bookId] = _up.GetValueOrDefault(bookId) + 1;
        return _visiting && _counted.Add(bookId);
    }

    /// <summary>A card with the words went away, or lost them.</summary>
    public void WentAway(string bookId)
    {
        if (_up.TryGetValue(bookId, out int cards) && cards > 1)
        {
            _up[bookId] = cards - 1;
        }
        else
        {
            _up.Remove(bookId);
        }
    }

    /// <summary>The shop is on screen; the books to count now. A visit that is already open counts nothing again.</summary>
    public IReadOnlyList<string> Begin()
    {
        if (_visiting)
        {
            return [];
        }

        _visiting = true;
        _counted.Clear();
        _counted.UnionWith(_up.Keys);
        return [.. _up.Keys];
    }

    public void End() => _visiting = false;
}

/// <summary>Slice 806 D5: the book page's own words, once for each opening of the page and each language it would open in, never on a redraw.</summary>
public sealed class PageUpdateCounter
{
    private (int Visit, string Language)? _last;

    public bool Take(int visit, string language)
    {
        if (_last == (visit, language))
        {
            return false;
        }

        _last = (visit, language);
        return true;
    }
}
