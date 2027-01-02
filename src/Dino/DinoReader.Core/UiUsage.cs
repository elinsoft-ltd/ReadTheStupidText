namespace DinoReader.Core;

/// <summary>
/// Slice 352: the screens Dino counts. A screen is a place the app can be (a wizard page, the child's shelf, a tab of the grown-ups' corner, a settings page). The Worker keeps the same closed list
/// (<c>SCREENS</c> in worker/events.ts; <c>UiUsageTests</c> keeps the two equal). The current screen is also on every count as <c>blob20</c>.
/// </summary>
public static class UiScreens
{
    public const string Intro1 = "intro_1";
    public const string Intro2 = "intro_2";
    public const string Intro3 = "intro_3";
    public const string Intro4 = "intro_4";
    public const string FirstRun = "first_run";
    public const string Shelf = "shelf";
    public const string Reading = "reading";
    public const string CornerBooks = "corner_books";
    public const string CornerStore = "corner_store";
    public const string CornerSettings = "corner_settings";
    public const string CornerPlaylists = "corner_playlists";
    public const string Gate = "gate";
    public const string StoryLanguages = "story_languages";
    public const string Language = "language";
    public const string ReadingSpeed = "reading_speed";
    public const string AnimalSounds = "animal_sounds";
    public const string Music = "music";
    public const string RecordIntro = "record_intro";
    public const string Record = "record";
    public const string Backup = "backup";
    public const string UsageCounts = "usage_counts";
    public const string About = "about";
    public const string ReportProblem = "report_problem";
    public const string Update = "update";
    public const string CloseQuestion = "close_question";
    public const string DropLanguage = "drop_language";
    public const string RatePopup = "rate_popup";

    // Slice 724 part D
    public const string SonosLink = "sonos_link";

    /// <summary>Slice 826 part E: the Settings page "Grown-up lock".</summary>
    public const string GrownUpLock = "grown_up_lock";

    /// <summary>Slice 724 part A: the new-books pop-up. Only a name for the presses on it and the lock's "beneath" rule: no <c>screen new_books:shown</c> is sent (Slice 712's <c>new_books_shown</c> counts the pop-up being shown).</summary>
    public const string NewBooks = "new_books";

    /// <summary>Slice 596: the pop-up over the grown-up's shelf that says the internet is slow.</summary>
    public const string SlowPopup = "slow_popup";

    /// <summary>The value a count carries when no screen is known (also the worker's "none").</summary>
    public const string None = "none";

    /// <summary>Every screen, in the order the Worker lists them.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Intro1, Intro2, Intro3, Intro4, FirstRun, Shelf, Reading, CornerBooks, CornerStore, CornerSettings, CornerPlaylists, Gate, StoryLanguages, Language, ReadingSpeed, AnimalSounds, Music,
        RecordIntro, Record, Backup, UsageCounts, About, ReportProblem, Update, CloseQuestion, DropLanguage, RatePopup,
        SonosLink, NewBooks, SlowPopup, GrownUpLock,
    ];

    /// <summary>Slice 724 part A: a screen that is only a name for the counts (the rate popup, the new-books pop-up, the slow-internet pop-up); the grown-up lock reads the screen beneath it.</summary>
    public static bool LockReadsBeneath(string screen) => screen is RatePopup or NewBooks or SlowPopup;

    /// <summary>Slice 724 part A: false for the new-books pop-up, whose showing is Slice 712's count, so it sends no <c>screen:shown</c> row.</summary>
    public static bool CountsShown(string screen) => screen != NewBooks;

    /// <summary>Slice 724 part A: whether the screen put back when the modal <paramref name="closed"/> closes is counted as shown again. Not after a name-only pop-up (<see cref="LockReadsBeneath"/>): the screen beneath was never left, so its <c>screen:shown</c> was counted once already.</summary>
    public static bool CountsRestoreAfter(string closed) => !LockReadsBeneath(closed);

    /// <summary>The wizard screen for the 0-based step <paramref name="step"/> (<see cref="IntroSteps"/>), or null outside the four.</summary>
    public static string? IntroOf(int step) => step switch
    {
        0 => Intro1,
        1 => Intro2,
        2 => Intro3,
        3 => Intro4,
        _ => null,
    };
}

/// <summary>Slice 352: what a <c>screen</c> count says happened on a screen (closed list, equal to the Worker's <c>SCREEN_ACTIONS</c>).</summary>
public static class UiScreenActions
{
    public const string Shown = "shown";
    public const string Next = "next";
    public const string Back = "back";
    public const string Skip = "skip";
    public const string Close = "close";

    /// <summary>Slice 463: a quick first book was replaced by its standard package in the background (counted on the shelf, where the swap is applied).</summary>
    public const string QuickUpgraded = "quick_upgraded";

    /// <summary>Slice 766: how a Sonos link was handed over (counted on the Sonos link screen): the result went back to the Sonos app that started Dino, it could not, or the callback address was opened instead.</summary>
    public const string ResultReturned = "result_returned";
    public const string ResultFailed = "result_failed";
    public const string ResultCancelled = "result_cancelled"; // Slice 823: Back on the link screen answered "cancelled" to the Sonos app that waited
    public const string CallbackOpened = "callback_opened";

    /// <summary>Slice 780: the callback address could not be opened (nothing takes it, or the opening threw); one count per try, since Connect tries again.</summary>
    public const string CallbackFailed = "callback_failed";

    /// <summary>Slice 766 item 7: the grown-up gate was passed and the app starts the return to Sonos (the result or the opened address); the four endings above still say how it ended.</summary>
    public const string Handback = "handback";

    /// <summary>Slice 771 part C: the Plus rule on the Connect page. Plus offered (the store says no running plan), Plus opened (the grown-up took the offer), Plus taken (after the trip a running plan was found), Plus left (back from the trip with none),
    /// store not reached (Connect stopped with "try again"), Plus refused (the Worker said Plus is needed although the store read said otherwise), and reconnect shown (the page opened when the kept 3-month date had passed).</summary>
    public const string PlusOffered = "plus_offered";
    public const string PlusOpened = "plus_opened";
    public const string PlusTaken = "plus_taken";
    public const string PlusLeft = "plus_left";
    public const string StoreNotReached = "store_not_reached";
    public const string PlusRefused = "plus_refused";
    public const string ReconnectShown = "reconnect_shown";

    public static readonly IReadOnlyList<string> All = [Shown, Next, Back, Skip, Close, QuickUpgraded, ResultReturned, ResultFailed, ResultCancelled, CallbackOpened, CallbackFailed, Handback, PlusOffered, PlusOpened, PlusTaken, PlusLeft, StoreNotReached, PlusRefused, ReconnectShown];
}

/// <summary>Slice 352: the controls a <c>tap</c> count names (closed list, equal to the Worker's <c>CONTROLS</c>). One flat list: the screen in the count says where it was.</summary>
public static class UiControls
{
    public const string Play = "play";
    public const string Pause = "pause";
    public const string Stop = "stop";
    public const string NextPage = "next_page";
    public const string PreviousPage = "previous_page";
    public const string Sentence = "sentence";
    public const string Back = "back";
    public const string Close = "close";
    public const string Done = "done";
    public const string Cancel = "cancel";
    public const string Confirm = "confirm";
    public const string Next = "next";
    public const string Skip = "skip";
    public const string SkipAll = "skip_all";
    public const string TryIt = "try_it";
    public const string Continue = "continue";
    public const string Retry = "retry";
    public const string Save = "save";
    public const string Restore = "restore";
    public const string Send = "send";
    public const string CopyCode = "copy_code";
    public const string Update = "update";
    public const string Download = "download";
    public const string Delete = "delete";
    public const string Filter = "filter";
    public const string Language = "language";
    public const string Voice = "voice";
    public const string Speed = "speed";
    public const string Mode = "mode";
    public const string Book = "book";
    public const string BookMore = "book_more";
    public const string ReadNow = "read_now";
    public const string Record = "record";
    public const string OpenCorner = "open_corner";
    public const string TabBooks = "tab_books";
    public const string TabStore = "tab_store";
    public const string TabSettings = "tab_settings";
    public const string TabPlaylists = "tab_playlists";
    public const string SettingsRow = "settings_row";
    public const string Toggle = "toggle";
    public const string Reorder = "reorder";
    public const string Pick = "pick";
    public const string Dismiss = "dismiss";
    public const string GateKey = "gate_key";
    public const string SeeStories = "see_stories";

    /// <summary>Slice 724 part A: the "+N" tile and the main button of the new-books pop-up (a cover is <see cref="Book"/>, the Back button <see cref="Back"/>).</summary>
    public const string More = "more";
    public const string Main = "main";

    /// <summary>Slice 724 part B: the three choices of the rate popup (a tap outside, Back and Esc count as <see cref="NotNow"/>).</summary>
    public const string Rate = "rate";

    /// <summary>Slice 827: the "Rate Dino" row at the end of Settings.</summary>
    public const string RateDino = "rate_dino";
    public const string NotNow = "not_now";
    public const string Never = "never";

    /// <summary>Slice 724 part C: the store's Dino Plus plan and Continue presses, its three subscription links, and the All books and filter presses.</summary>
    public const string PlusYearly = "plus_yearly";
    public const string PlusMonthly = "plus_monthly";
    public const string PlusContinue = "plus_continue";
    public const string Terms = "terms";
    public const string Privacy = "privacy";
    public const string ManageSubscription = "manage_subscription";
    public const string AllBooksOpen = "all_books_open";
    public const string AllBooksClose = "all_books_close";
    public const string FilterOpen = "filter_open";
    public const string FilterClear = "filter_clear";

    /// <summary>Slice 698 part C: "See all" beside "If you like this one" on the unfolded Duo's book page.</summary>
    public const string LikeSeeAll = "like_see_all";

    // Slice 724 part D
    public const string Connect = "connect";

    /// <summary>Slice 596: the two buttons of the slow-internet pop-up, the retry badge on a failed cover (the banner's own Try again is <see cref="Retry"/>), and a tap on a cover whose book is not here yet.</summary>
    public const string Ok = "ok";
    public const string HighOnly = "high_only";
    public const string CoverRetry = "cover_retry";
    public const string NotReady = "not_ready";

    public static readonly IReadOnlyList<string> All =
    [
        Play, Pause, Stop, NextPage, PreviousPage, Sentence, Back, Close, Done, Cancel, Confirm, Next, Skip, SkipAll, TryIt, Continue, Retry, Save, Restore, Send, CopyCode, Update, Download, Delete,
        Filter, Language, Voice, Speed, Mode, Book, BookMore, ReadNow, Record, OpenCorner, TabBooks, TabStore, TabSettings, TabPlaylists, SettingsRow, Toggle, Reorder, Pick, Dismiss, GateKey, SeeStories, Rate, RateDino, NotNow, Never,
        PlusYearly, PlusMonthly, PlusContinue, Terms, Privacy, ManageSubscription, AllBooksOpen, AllBooksClose, FilterOpen, FilterClear,
        LikeSeeAll, Connect, More, Main, Ok, HighOnly, CoverRetry, NotReady,
    ];
}

/// <summary>
/// Slice 352: the settings a <c>setting_changed</c> count names and the closed values each may take (the Worker's <c>SETTING_VALUES</c>). A value is never typed text: a switch is <c>on</c>/<c>off</c>,
/// a language is one of the 15 codes, a speed is a bucket.
/// </summary>
public static class UiSettings
{
    public const string UsageCounts = "usage_counts";
    public const string AnimalSounds = "animal_sounds";
    public const string ReadingSpeed = "reading_speed";
    public const string ModeSetting = "reading_mode";
    public const string AppLanguage = "app_language";

    // Slice 724 part D: Settings, music and playlists.
    public const string NewBooksNotification = "new_books_notification";
    public const string MusicChoice = "music_choice";
    public const string MusicMode = "music_mode";
    public const string MusicTrack = "music_track";
    public const string MusicRepeatTrack = "music_repeat_track";
    public const string MusicPlaylist = "music_playlist";
    public const string MusicOwn = "music_own";
    public const string PlaylistLockScreen = "playlist_lock_screen";

    /// <summary>Which music is offered: Dino's with the family's own, or only the own ones (<c>MusicChoice</c>).</summary>
    public static readonly IReadOnlyList<string> MusicChoices = ["dino_and_mine", "only_mine"];

    /// <summary>What happens when a music track ends (<c>MusicMode</c>).</summary>
    public static readonly IReadOnlyList<string> MusicModes = ["play_next", "repeat_same"];

    /// <summary>The one value of the repeat-track pick and of the playlist reset: the track picked is never named.</summary>
    public const string Picked = "picked";

    public const string Reset = "reset";

    /// <summary>An own music file added or removed; never its name or path.</summary>
    public static readonly IReadOnlyList<string> OwnMusicChanges = ["added", "removed"];

    public const string On = "on";
    public const string Off = "off";

    /// <summary>The reading-speed buckets a speed is counted as (never the exact number).</summary>
    public static readonly IReadOnlyList<string> SpeedBuckets = ["slow", "normal", "fast"];

    /// <summary>The reading-mode names (<c>ReadingMode</c>: text, picture only, picture and text).</summary>
    public static readonly IReadOnlyList<string> Modes = ["text", "picture", "picture_text"];

    private static readonly IReadOnlyList<string> Switch = [On, Off];

    /// <summary>Each setting and the values it may take; the app languages are <see cref="UiLanguage.Supported"/>.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Values { get; } = new Dictionary<string, IReadOnlyList<string>>
    {
        [UsageCounts] = Switch,
        [AnimalSounds] = Switch,
        [ReadingSpeed] = SpeedBuckets,
        [ModeSetting] = Modes,
        [AppLanguage] = UiLanguage.Supported,
        [NewBooksNotification] = Switch,
        [MusicChoice] = MusicChoices,
        [MusicMode] = MusicModes,
        [MusicTrack] = Switch,
        [MusicRepeatTrack] = [Picked],
        [MusicPlaylist] = [Reset],
        [MusicOwn] = OwnMusicChanges,
        [PlaylistLockScreen] = Switch,
    };

    /// <summary>The bucket for a reading speed multiplier: under 0.95 is slow, up to 1.05 normal, above that fast.</summary>
    public static string SpeedBucketOf(double rate) => rate < 0.95 ? SpeedBuckets[0] : rate <= 1.05 ? SpeedBuckets[1] : SpeedBuckets[2];

    /// <summary>True when a speed moved from one bucket to another; a drag or step inside one bucket is not a changed setting.</summary>
    public static bool SpeedBucketChanged(double before, double after) => SpeedBucketOf(before) != SpeedBucketOf(after);

    /// <summary>The name of a reading mode, as counted.</summary>
    public static string ModeOf(ReadingMode mode) => mode switch
    {
        ReadingMode.Text => Modes[0],
        ReadingMode.PictureOnly => Modes[1],
        _ => Modes[2],
    };

    /// <summary>The music choice, as counted.</summary>
    public static string MusicChoiceOf(bool onlyMine) => MusicChoices[onlyMine ? 1 : 0];

    /// <summary>The music mode, as counted.</summary>
    public static string MusicModeOf(bool repeatSame) => MusicModes[repeatSame ? 1 : 0];

    /// <summary>The value of a switch.</summary>
    public static string OnOff(bool on) => on ? On : Off;
}

/// <summary>Slice 352: where a read was started from (closed list, equal to the Worker's <c>READ_ORIGINS</c>). It is the detail of <c>read_started</c> and <c>book_opened</c>.</summary>
public static class ReadOrigins
{
    public const string Wizard = "wizard";
    public const string Shelf = "shelf";
    public const string Corner = "corner";

    /// <summary>A book picked up again where it was left; no path in the app starts one yet, the name is kept for the list the Worker accepts.</summary>
    public const string Resume = "resume";

    /// <summary>A book that follows the one just finished; no path in the app starts one yet.</summary>
    public const string NextBook = "next_book";

    public static readonly IReadOnlyList<string> All = [Wizard, Shelf, Corner, Resume, NextBook];
}

/// <summary>Slice 724 part A: where a store visit came from (closed list, equal to the Worker's <c>BOOK_PAGE_ORIGINS</c>). It is the detail of <c>book_page_opened</c>, which has no other detail.</summary>
public static class StoreOrigins
{
    public const string NewBooks = "new_books";

    /// <summary>Slice 775 C4: the book page was opened from "For grown-ups" at the end of a free preview.</summary>
    public const string PreviewEnd = "preview_end";

    public static readonly IReadOnlyList<string> All = [NewBooks, PreviewEnd];
}

/// <summary>Slice 724 part A: the origin a press on the new-books pop-up leaves for the Store's next book page. Taken once by the first book page opened after the press (a book of the pop-up's group), and cleared when the grown-up lock ends, so it never sticks to a later visit. Pure.</summary>
public sealed class StoreOriginHold
{
    private readonly object _gate = new();
    private string _origin = string.Empty;
    private string _bookId = string.Empty;

    /// <summary>A press on the pop-up passed the lock: the next book page of the group carries <paramref name="origin"/>.</summary>
    public void Set(string origin)
    {
        lock (_gate)
        {
            _origin = origin;
            _bookId = string.Empty;
        }
    }

    /// <summary>Slice 775 C4: "For grown-ups" at the end of a preview passed the lock: the book page of <paramref name="bookId"/> (and no other) carries <paramref name="origin"/>.</summary>
    public void SetForBook(string origin, string bookId)
    {
        lock (_gate)
        {
            _origin = origin;
            _bookId = bookId;
        }
    }

    /// <summary>The origin for a book page now opened (empty when none): given only to a book of the group, and the hold is spent by the first book page either way.</summary>
    public string TakeForBookPage(bool inGroup) => TakeForBook(string.Empty, inGroup);

    /// <summary>As <see cref="TakeForBookPage"/>, and also given to the one book <see cref="SetForBook"/> named; a page of any other book gets none and spends the hold.</summary>
    public string TakeForBook(string bookId, bool inGroup)
    {
        lock (_gate)
        {
            bool named = _bookId.Length > 0 && string.Equals(_bookId, bookId, StringComparison.OrdinalIgnoreCase);
            string origin = inGroup || named ? _origin : string.Empty;
            _origin = string.Empty;
            _bookId = string.Empty;
            return origin;
        }
    }

    /// <summary>The group went (the lock ended) or the Store left: nothing is waiting.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _origin = string.Empty;
            _bookId = string.Empty;
        }
    }
}

/// <summary>Slice 352: the detail strings of the new counts (each half from a closed list; the Worker checks both).</summary>
public static class UiUsageDetail
{
    private const char Separator = ':';

    /// <summary>The detail of a <c>screen</c> count: <c>intro_2:next</c>.</summary>
    public static string Screen(string screen, string action) => string.Concat(screen, Separator, action);

    /// <summary>The detail of a <c>tap</c> count: <c>shelf:book</c>.</summary>
    public static string Tap(string screen, string control) => string.Concat(screen, Separator, control);

    /// <summary>The detail of a <c>setting_changed</c> count: <c>reading_speed:fast</c>.</summary>
    public static string Setting(string setting, string value) => string.Concat(setting, Separator, value);
}
