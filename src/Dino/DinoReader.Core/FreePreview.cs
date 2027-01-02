using System.Text.Json;

namespace DinoReader.Core;

/// <summary>What the end sheet of the free preview offers (Slice 775 C3, board PreviewEnd): the one choice, counted as <see cref="StoreUsage.PreviewEndChoices"/>. Nothing here sells: no price, plan or outside link.</summary>
public enum PreviewEndChoice
{
    /// <summary>"Back to my books": the preview closes and the shelf is there (or the book page, when a grown-up opened the preview from it).</summary>
    BackToBooks,

    /// <summary>"For grown-ups": the preview closes and opens the grown-ups' lock, then that book's page (a grown-up already on the book page just returns to it).</summary>
    ForGrownUps,
}

/// <summary>Slice 648 E3: the chip's numbers, "Free preview · N of M": N is the page shown, M the page count of the file that was opened (2, or 3 for two books), never a constant.</summary>
public readonly record struct PreviewProgress(int Page, int Count)
{
    /// <summary>The chip for <paramref name="shownPage"/> (0-based) of a file with <paramref name="pageCount"/> pages: a page outside the file is held to its first or last.</summary>
    public static PreviewProgress Of(int shownPage, int pageCount)
    {
        int count = Math.Max(1, pageCount);
        return new PreviewProgress(Math.Clamp(shownPage + 1, 1, count), count);
    }
}

/// <summary>Slice 648 E4: when the end sheet of the free preview opens (rule 5): the read reached its end, or next was tapped on the last page of the file.</summary>
public static class PreviewEnd
{
    /// <summary>Whether <paramref name="shownPage"/> (0-based) is the last page of a file with <paramref name="pageCount"/> pages.</summary>
    public static bool IsLastPage(int shownPage, int pageCount) => pageCount > 0 && shownPage >= pageCount - 1;

    /// <summary>
    /// A press of next (<paramref name="delta"/> above 0) on the last page opens the sheet; previous and every other page never do. <paramref name="filePage"/> is the file's page the current sentence is on
    /// (<see cref="FilePageOfSentence"/>), never a screen number. In text mode the screens are cut by font size, so the sheet also waits for the last text screen (<paramref name="onLastScreen"/>): never earlier.
    /// </summary>
    public static bool NextOpensSheet(int filePage, int pageCount, int delta, bool onLastScreen = true) => delta > 0 && onLastScreen && IsLastPage(filePage, pageCount);

    /// <summary>
    /// The file's page (0-based) the sentence <paramref name="sentence"/> starts on, from the pages' own text (the same cut as the picture views), whatever the surface shows: text mode counts screens, the file counts pages.
    /// A sentence outside the list (none yet) is on the first page.
    /// </summary>
    public static int FilePageOfSentence(IReadOnlyList<StoryPage> pages, IReadOnlyList<SentenceSpan> sentences, int sentence)
    {
        if (pages.Count == 0 || sentence < 0 || sentence >= sentences.Count)
        {
            return 0;
        }

        int[] starts = ScanLayout.PageStarts(pages);
        int start = sentences[sentence].Start;
        int found = 0;
        for (int i = 0; i < starts.Length && starts[i] <= start; i++)
        {
            found = i;
        }

        return found;
    }

    /// <summary>
    /// The sentence the chip and "next" count the file page from: what is on screen. The sentence being read when it is on the shown page (<paramref name="sessionPage"/> equals <paramref name="shownPage"/>),
    /// else the shown page's first sentence (<paramref name="firstOnShownPage"/>, -1 when it has none); a shown page with no sentence (a cover) keeps the session's sentence.
    /// </summary>
    public static int SentenceForShownPage(int sessionSentence, int sessionPage, int shownPage, int firstOnShownPage)
    {
        if (sessionSentence >= 0 && sessionPage == shownPage)
        {
            return sessionSentence;
        }

        return firstOnShownPage >= 0 ? firstOnShownPage : sessionSentence;
    }

    /// <summary>The read of the whole file ended by itself (its last piece was heard or shown): the sheet opens, once per read.</summary>
    public static bool ReadEndOpensSheet(bool finished, bool alreadyShownForThisRead) => finished && !alreadyShownForThisRead;
}

/// <summary>
/// Slice 648 E3 (rule 3): the one preview the cache holds. Which story and which sound packs are on disk is a small record next to them; the pure rules say what a new open must fetch.
/// The listed version of a preview is the book's own version (<c>preview-v&lt;version&gt;.dino</c>), and a pack's version is the full pack's.
/// </summary>
public sealed record PreviewCacheRecord(string BookId, int Version, int PageCount, IReadOnlyDictionary<string, int> Packs)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>The record as the text kept beside the preview.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>The record read back, or null when the text is blank or broken (a broken record reads as no preview kept).</summary>
    public static PreviewCacheRecord? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            PreviewCacheRecord? record = JsonSerializer.Deserialize<PreviewCacheRecord>(json, Options);
            return record is { BookId.Length: > 0, Version: >= 1, PageCount: >= 1 } ? record with { Packs = record.Packs ?? new Dictionary<string, int>() } : null;
        }
        catch (JsonException)
        {
            // no-fallback: a pure parser; a record that does not read means the cached preview is not trusted and a fresh one is fetched
            return null;
        }
    }

    /// <summary>Whether the kept story is the listed preview of <paramref name="item"/>: the same book at the same listed version.</summary>
    public bool HoldsStoryOf(StoreItem item) => string.Equals(BookId, item.Id, StringComparison.OrdinalIgnoreCase) && Version == item.Version;
}

/// <summary>What a new open of the free preview must fetch, worked out from the kept record and the listing (rule 3).</summary>
public sealed record PreviewFetchPlan(bool FetchStory, AudioPackInfo? FetchPack, string? PackLanguage)
{
    /// <summary>Nothing to fetch: the same version is already kept (and its sound, when the list offers any).</summary>
    public bool NothingToFetch => !FetchStory && FetchPack is null;
}

/// <summary>Slice 648 E3: the rules of the preview cache and of the button's reach (rule 7), pure.</summary>
public static class PreviewCache
{
    /// <summary>
    /// What a fresh open fetches for <paramref name="item"/> read in <paramref name="language"/> (the book-translation key of the spoken language). A listed version that changed replaces the kept story; the sound pack is fetched
    /// when the list offers one in that language that the kept copy does not hold at the listed version (a replaced story keeps no old sound).
    /// <paramref name="mayFetchSound"/> false (Slice 806 D1: the saved list is an older app's and could not be read again) fetches no sound: nothing is downloaded from that list.
    /// </summary>
    public static PreviewFetchPlan Plan(PreviewCacheRecord? kept, StoreItem item, string language, bool mayFetchSound = true)
    {
        bool holdsStory = kept?.HoldsStoryOf(item) == true;
        AudioPackInfo? listed = item.PreviewAudioIn(language);
        bool packKept = holdsStory && listed is not null && kept!.Packs.TryGetValue(BundledTranslations.Key(language), out int version) && version == listed.Version;
        bool fetchPack = mayFetchSound && listed is not null && !packKept;
        return new PreviewFetchPlan(!holdsStory, fetchPack ? listed : null, fetchPack ? BundledTranslations.Key(language) : null);
    }

    /// <summary>
    /// Rule 2 (Slice 693 B2): the language the preview reads in is the one the reading screen would open the book in: the child's remembered pick (<paramref name="pick"/>) when the preview has that language's sound,
    /// else the app's language (<paramref name="appLanguage"/>, <c>StoryLanguages.Current().Main</c>), with no fallback to the book's own language. The preview file carries every translation, so the page shows that language's text
    /// when the book has it; the sound is fetched only when the list offers it in that language (<see cref="Plan"/>).
    /// </summary>
    public static string ReadingLanguage(StoreItem item, string appLanguage, string? pick = null) =>
        !string.IsNullOrWhiteSpace(pick) && item.PreviewAudioIn(pick) is not null ? pick : appLanguage;

    /// <summary>
    /// Slice 704 A2: the same, and when the language button will show (two or more of <paramref name="storyLanguages"/> have preview sound) the opening language is always one of them, by the fallback the book's own language
    /// button uses (<see cref="LanguagePick.Effective"/>), so the button never shows a flag its menu does not list and the child can always go back.
    /// </summary>
    public static string ReadingLanguage(StoreItem item, string appLanguage, string? pick, IEnumerable<string> storyLanguages)
    {
        string language = ReadingLanguage(item, appLanguage, pick);
        IReadOnlyList<string> switchable = SwitchableLanguages(item, storyLanguages);
        return switchable.Count >= LanguagePick.MinimumChoices && !switchable.Contains(language) ? LanguagePick.Effective(switchable, appLanguage, language) : language;
    }

    /// <summary>Slice 693 B3: the user's story languages the preview has sound in, in the user's order; the preview's language button shows when there are <see cref="LanguagePick.MinimumChoices"/> or more.</summary>
    public static IReadOnlyList<string> SwitchableLanguages(StoreItem item, IEnumerable<string> storyLanguages) =>
        [.. storyLanguages.Where(language => item.PreviewAudioIn(language) is not null)];

    /// <summary>Rule 7: the button needs the network, or a kept copy of this very listed version.</summary>
    public static bool Reachable(PreviewCacheRecord? kept, StoreItem item, bool online) => online || kept?.HoldsStoryOf(item) == true;
}

/// <summary>Slice 804 C: why a free preview has no sound in a language (the reasons of <c>premade_audio</c> fallbacks).</summary>
public enum PreviewSilence
{
    /// <summary>The store list offers no preview sound this app can read in that language.</summary>
    Unlisted,

    /// <summary>The sound is listed, but it is not on the phone (its download failed).</summary>
    Failed,
}

/// <summary>
/// Slice 804 C: the choice between the two silent-preview reasons, and the rule that a preview counts a language once. One instance belongs to one open of the preview; a new open makes a new one,
/// so a language switched back to in the same open counts no second time while closing and opening the preview counts again.
/// </summary>
public sealed class PreviewSilenceLog
{
    private readonly HashSet<string> _reported = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Which reason a silent preview of <paramref name="item"/> in <paramref name="language"/> has: unlisted when the list has no readable preview sound there, else failed.</summary>
    public static PreviewSilence ReasonOf(StoreItem item, string language) =>
        item.PreviewAudioIn(language) is null ? PreviewSilence.Unlisted : PreviewSilence.Failed;

    /// <summary>
    /// The reason to count now, or null when nothing is counted: while the sound is still being fetched (<paramref name="fetching"/>, not a failure yet), when the language's sound is on the phone
    /// (<paramref name="hasSound"/>: a piece that stays silent then is not a silent preview), or when this language was already counted in this open.
    /// </summary>
    public PreviewSilence? Take(StoreItem item, string language, bool fetching, bool hasSound)
    {
        if (fetching || hasSound || !_reported.Add($"{item.Id}/{BundledTranslations.Key(language)}"))
        {
            return null;
        }

        return ReasonOf(item, language);
    }
}

/// <summary>Slice 698 B4: how a preview's language switch ended. Only <see cref="Saved"/> remembers the pick.</summary>
public enum PreviewSwitchResult
{
    /// <summary>The new language's sound is on the phone: the page changed and the pick is saved.</summary>
    Saved,

    /// <summary>The wait's Cancel, the end sheet or leaving the page stopped it: nothing is saved.</summary>
    Cancelled,

    /// <summary>Offline, a failed download or no sound in that language: nothing is saved and the preview stays as it was.</summary>
    Failed,
}

/// <summary>Slice 698 B4: the preview switch's one rule (Decision 9: the sound first, the pick only after it loaded).</summary>
public static class PreviewSwitchRule
{
    /// <summary>The result from what the fetch found: <paramref name="stopped"/> when it was cancelled or the page went; else only a ready file of the same story with its sound is a save.</summary>
    public static PreviewSwitchResult Of(bool stopped, bool ready, bool sameStory, bool hasSound) =>
        stopped ? PreviewSwitchResult.Cancelled : ready && sameStory && hasSound ? PreviewSwitchResult.Saved : PreviewSwitchResult.Failed;

    /// <summary>Only a switch whose sound loaded is remembered.</summary>
    public static bool SavesPick(PreviewSwitchResult result) => result == PreviewSwitchResult.Saved;

    /// <summary>Why the old language stays for a <paramref name="result"/> (Slice 704 A2): none for a save; a cancel is a cancel; a failed load is "no internet" only when the phone is <paramref name="offline"/>, else a failed sound.</summary>
    public static PreviewSwitchFailure FailureOf(PreviewSwitchResult result, bool offline) => result switch
    {
        PreviewSwitchResult.Saved => PreviewSwitchFailure.None,
        PreviewSwitchResult.Cancelled => PreviewSwitchFailure.Cancelled,
        _ => offline ? PreviewSwitchFailure.NoInternet : PreviewSwitchFailure.SoundFailed,
    };

    /// <summary>The result a failure stands for: none is a save, a missing sound (no internet or failed) a failed load, any other reason (cancel, end sheet, page left) a cancel.</summary>
    public static PreviewSwitchResult ResultOf(PreviewSwitchFailure failure) => failure switch
    {
        PreviewSwitchFailure.None => PreviewSwitchResult.Saved,
        PreviewSwitchFailure.NoInternet or PreviewSwitchFailure.SoundFailed => PreviewSwitchResult.Failed,
        _ => PreviewSwitchResult.Cancelled,
    };

    /// <summary>True when the sound-status pill says the sound is missing (and why): only for a failed load, never for a cancel.</summary>
    public static bool ShowsMissingPill(PreviewSwitchFailure failure) => ResultOf(failure) == PreviewSwitchResult.Failed;
}

/// <summary>Slice 704 A2: why a preview's language switch kept the old language. Replaces the free words the page used to compare.</summary>
public enum PreviewSwitchFailure
{
    /// <summary>It worked: the new language's sound is on the phone.</summary>
    None,

    /// <summary>The wait's Cancel stopped it.</summary>
    Cancelled,

    /// <summary>The end sheet opened while it ran.</summary>
    EndSheetOpened,

    /// <summary>The page was left while it ran.</summary>
    PageLeft,

    /// <summary>The load failed and the phone has no internet.</summary>
    NoInternet,

    /// <summary>The load failed with the internet there (a failed or missing pack, an unsupported language).</summary>
    SoundFailed,
}

/// <summary>Slice 648 E5: the closed words of the store redesign's usage counts; <c>worker/events/lists.ts</c> holds the same lists and <c>StoreUsageTests</c> compares them.</summary>
public static class StoreUsage
{
    public const string EndBackToBooks = "back_to_books";
    public const string EndForGrownUps = "for_grown_ups";

    // The older apps' end sheet had these three; the Worker still takes them from released apps and this app never sends them.
    public const string EndBuy = "buy";
    public const string EndDinoPlus = "dino_plus";
    public const string EndBack = "back";

    public const string FromBookPage = "book_page";
    public const string FromPreviewEnd = "preview_end";
    public const string FromMemberBadge = "member_badge";
    public const string FromStoreHome = "store_home";
    public const string FromPlansLink = "plans_link";

    private const string AgeIdPrefix = "age_";
    private const char AgeSeparator = '_';

    public static IReadOnlyList<string> PreviewEndChoices { get; } = [EndBackToBooks, EndForGrownUps, EndBuy, EndDinoPlus, EndBack];

    public static IReadOnlyList<string> PlusOpenedFrom { get; } = [FromBookPage, FromPreviewEnd, FromMemberBadge, FromStoreHome, FromPlansLink];

    // Slice 776 part A: the closed words of the store search counts.
    public const string SearchFromHome = "home";
    public const string SearchFromAllBooks = "all_books";

    public static IReadOnlyList<string> SearchOpenedFrom { get; } = [SearchFromHome, SearchFromAllBooks];

    public const string SearchFound = "found";
    public const string SearchNothing = "nothing";
    public const string SearchTapAuthor = "author";
    public const string SearchTapStory = "story";

    public static IReadOnlyList<string> SearchResults { get; } = [SearchFound, SearchNothing];

    public static IReadOnlyList<string> SearchTaps { get; } = [SearchTapAuthor, SearchTapStory];

    // Slice 776 part B: the closed words of the author page counts (never the author's name).
    public const string AuthorFromSearch = "search";
    public const string AuthorFromBookPage = "book_page";
    public const string AuthorFromMoreBy = "more_by";
    public const string AuthorSortPopular = "popular";
    public const string AuthorSortNewest = "newest";
    public const string AuthorSortAToZ = "a_z";

    public static IReadOnlyList<string> AuthorOpenedFrom { get; } = [AuthorFromSearch, AuthorFromBookPage, AuthorFromMoreBy];

    public static IReadOnlyList<string> AuthorSorts { get; } = [AuthorSortPopular, AuthorSortNewest, AuthorSortAToZ];

    /// <summary>The detail of <c>author_sorted</c> for a sort.</summary>
    public static string AuthorSortDetail(AuthorSort sort) => sort switch
    {
        AuthorSort.Popular => AuthorSortPopular,
        AuthorSort.Newest => AuthorSortNewest,
        _ => AuthorSortAToZ,
    };

    public const string PlanYearly = "yearly";
    public const string PlanMonthly = "monthly";

    /// <summary>Slice 777: the detail of <c>dino_plus_plan</c> and <c>dino_plus_left</c>: the plan picked by hand, or the plan selected when the page was closed.</summary>
    public static IReadOnlyList<string> PlusPlans { get; } = [PlanYearly, PlanMonthly];

    /// <summary>The detail naming a plan (<see cref="PlusPlans"/>).</summary>
    public static string PlanDetailOf(DinoPlusPlan plan) => plan == DinoPlusPlan.Yearly ? PlanYearly : PlanMonthly;

    /// <summary>The detail of <c>preview_end_choice</c>.</summary>
    public static string EndChoiceOf(PreviewEndChoice choice) => choice switch
    {
        PreviewEndChoice.ForGrownUps => EndForGrownUps,
        _ => EndBackToBooks,
    };

    /// <summary>
    /// The detail of <c>filter_applied</c>: the filter switched on, the choice's key in snake case ("kids_favourite", "fairy_tales", "not_on_shelf"), or "age_&lt;min&gt;_&lt;max&gt;" for an age range. Never free text.
    /// </summary>
    public static string FilterIdOf(StoreChoice choice)
    {
        if (choice.AsAge is { } age)
        {
            return string.Concat(AgeIdPrefix, age.Min, AgeSeparator, age.Max);
        }

        return SnakeCase(choice.Key);
    }

    private static string SnakeCase(string key) =>
        string.Concat(key.Select((letter, index) => index > 0 && char.IsUpper(letter) ? AgeSeparator.ToString() + char.ToLowerInvariant(letter) : char.ToLowerInvariant(letter).ToString()));
}

/// <summary>
/// Slice 693 B3: the one owner of "a preview language switch is running". One switch at a time (<see cref="TryBegin"/> says no while one runs); the end sheet opening or the page leaving
/// (<see cref="Interrupt"/>) drops the running switch and cancels its download; the sheet wins, so a switch that ends after it never reads behind it.
/// </summary>
public sealed class PreviewSwitchGate
{
    private CancellationTokenSource? _source;

    /// <summary>A switch is running.</summary>
    public bool Running => _source is not null;

    /// <summary>The sound download of the running switch has not ended yet (the wait overlay and its Cancel belong to the switch only during this).</summary>
    public bool Downloading { get; private set; }

    /// <summary>The download ended (found, failed or cancelled); the switch itself runs on until <see cref="End"/>.</summary>
    public void DownloadEnded() => Downloading = false;

    /// <summary>Whether a read may start now: the switch was not dropped (the sheet opened, the page left) since it began.</summary>
    public bool MayStartRead => !Interrupted;

    /// <summary>The running switch was dropped by <see cref="Interrupt"/>: it keeps the old language and starts no read.</summary>
    public bool Interrupted { get; private set; }

    /// <summary>Starts a switch; false (and nothing changes) when one already runs. The token is cancelled by <see cref="Interrupt"/>.</summary>
    public bool TryBegin(out CancellationToken token)
    {
        token = CancellationToken.None;
        if (_source is not null)
        {
            return false;
        }

        _source = new CancellationTokenSource();
        Interrupted = false;
        Downloading = true;
        token = _source.Token;
        return true;
    }

    /// <summary>Drops the running switch and cancels its download; nothing to do when none runs.</summary>
    public void Interrupt()
    {
        if (_source is null)
        {
            return;
        }

        Interrupted = true;
        _source.Cancel();
    }

    /// <summary>The switch finished (whatever the result); the next may begin.</summary>
    public void End()
    {
        _source?.Dispose();
        _source = null;
        Downloading = false;
    }
}
