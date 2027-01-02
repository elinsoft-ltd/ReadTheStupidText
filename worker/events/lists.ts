// The closed lists and constants of Dino Reader's usage counts (Slice 559: moved out of worker/events.ts, unchanged). Every list is checked against
// by dino.ts (the rules), rtst.ts (the phone's counts) and batch.ts (the request handling); this file imports nothing, so no part can make a cycle.

export function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

export function oneOf(list: readonly string[], value: unknown): value is string {
  return typeof value === "string" && list.includes(value);
}

export function matches(pattern: RegExp, value: unknown): value is string {
  return typeof value === "string" && pattern.test(value);
}

export const EVENTS_PATH = "/api/events";

/** The request format; the Worker reads `events` and ignores fields it does not know. */
export const EVENTS_SCHEMA_VERSION = 1;

/** One request carries at most this many counts. */
export const MAX_EVENTS_PER_REQUEST = 50;

export const OWN_BOOK = "own";
export const SHELF_SOURCE = "shelf";
export const NO_BOOK = "none";
export const PLATFORMS = ["android", "ios", "windows"] as const;
export const BOOK_SOURCES = [SHELF_SOURCE, OWN_BOOK] as const;
export const NO_DETAIL = "";
// A wait count says nothing about a language (Slice 148): the app sends this "undetermined" code, the only one the Worker takes for it.
export const NO_LANGUAGE = "und";
export const STORE_FILTERS = ["none", "age", "author", "age+author"] as const;
// Slice 191 adds "restore" (one per book a backup restore put back). Slice 178: file imports and mixed books; older apps send the plain first four, newer ones "<kind>:<page bucket>".
export const OWN_BOOK_KINDS = ["photo", "pdf", "scan", "typed", "docx", "txt", "mixed", "restore"] as const;
export const PAGE_BUCKETS = ["1", "2-5", "6-10", "11+"] as const;
// The app's supported reading languages (UiLanguage.Supported in DinoReader.Core); UsageEventTests fails when this list and the app's drift apart.
export const READING_LANGUAGES = ["en", "fa", "fr", "es", "pt", "zh", "ar", "ru", "ja", "da", "fi", "sv", "nb", "nl", "de", "it", "pl", "uk", "ro", "tr", "ko", "hi"] as const;
/** The waits the phone apps' overlay can show (WaitStage in the app, Slice 148); both products count them, and a test keeps this list and the app's `UsageWaitStage` the same. */
export const WAIT_STAGES = ["preparing_voice", "stalled", "downloading_model", "translating", "reading_pictures", "saving", "getting_file", "getting_quick_file"] as const;
export const WAIT_DETAIL_SEPARATOR = ":";
// Slice 739 A5: `store_download_time`, "<stage>:<duration bucket>": which stage of a user's store download finished and how long it took (the app's StoreDownloadStage wire names; a test keeps the list the same; the buckets are the wait count's).
export const STORE_DOWNLOAD_STAGES = ["purchase_check", "book_fetch", "book_import", "audio_fetch", "audio_unpack"] as const;
// Slice 739 B6: `store_download_resume`, "<file>:<outcome>": how a store download that was cut ended (the app's ResumeWire names; a test keeps the lists the same).
export const STORE_DOWNLOAD_RESUME_FILES = ["book", "audio"] as const;
export const STORE_DOWNLOAD_RESUME_OUTCOMES = ["resumed", "restarted", "gave_up"] as const;
// Slice 739 D4: `download_cancel_tapped` detail (where Cancel was pressed) and `store_download_ended` detail (how a store-page run ended); the app's DownloadCancelWire names, a test keeps the lists the same.
export const DOWNLOAD_CANCEL_STAGES = ["purchase_wait", "network_wait", "book", "audio"] as const;
export const DOWNLOAD_ENDED_OUTCOMES = ["done", "failed", "cancelled", "audio_cancelled"] as const;
// Slice 773: `kept_free` detail, a kept free book's life on a phone (the app's KeptFreeDetail names; part A of the slice adds the app side and its list test).
export const KEPT_FREE_DETAILS = ["shelf", "download", "update", "refused"] as const;
// Slice 764: `start_time` detail, what the Windows start picture did (the app's StartPictureDetail constants; a test keeps the lists the same).
export const START_PICTURE_DETAILS = ["picture", "picture_expired", "no_picture"] as const;
export const RTST_DURATION_BUCKETS = ["<0.5", "0.5-1", "1-2", "2-5", "5-10", "10-20", ">20"] as const;
// The first-run intro (Slice 155; Slice 173 added the story languages step; Slice 228 the two places and the read step): six steps, each tried or skipped; it starts from the first run or a replay and ends finished or skipped all.
// Slice 362: the new first run's steps (language, story_languages, listen, voice, and Slice 629's notifications) count as intro steps too; corner and books (Slice 701) are retired, but apps released before still send them.
export const INTRO_STEPS = ["places", "read", "store", "record", "add", "languages", "language", "story_languages", "books", "listen", "voice", "lock", "notifications", "corner"] as const;
export const INTRO_ACTIONS = ["tried", "skipped"] as const;
export const INTRO_STARTS = ["first_run", "replay"] as const;
export const INTRO_ENDS = ["finished", "skipped_all"] as const;
// Slice 692: `notify_ask`, "<where>:<answer>": where the new-book news page was answered and what the grown-up chose (the app's UsageDetail Notify* constants; a test keeps the lists the same).
export const NOTIFY_ASK_WHERE = ["onboarding", "unlock"] as const;
export const NOTIFY_ASK_ANSWERS = ["yes_allowed", "yes_blocked", "not_now"] as const;
// Slice 789 part D: `book_list_sync`, "<how>:<result>": whether a read of the book list was the first (whole) one or a changes-only one, and how it ended (the app's UsageDetail BookListSync* constants; a test keeps the lists the same).
export const BOOK_LIST_SYNC_HOW = ["first", "changes"] as const;
export const BOOK_LIST_SYNC_RESULTS = ["ok", "failed", "count_differs"] as const;
// Slice 698: `shop_language_pick`, "<where>:<outcome>": where a shop language choice was made and how it ended (the app's UsageDetail Shop* constants; a test keeps the lists the same).
export const SHOP_LANGUAGE_WHERE = ["home", "all_books", "book_page", "preview", "search", "author", "author_pick"] as const;
export const SHOP_LANGUAGE_OUTCOMES = ["saved", "cancelled", "failed"] as const;
// Slice 701 part D: `tour_step`, the detail names the tour step reached (T1 to T5) or "done" for the tour ending (the app's TourUsage names; a test keeps the list the same).
export const TOUR_STEPS = ["free_book", "book_menu", "playlists", "settings", "lock", "done"] as const;
// Slice 596: the background downloads, all about no book: `shelf_arrived` "<how many of the added books open>:<quality>", `download_plan` "<device>:<plan>", `first_download` "<quality>:<result>", `quality_upgrade` "<from>:<to>:<result>"
// (the app's DownloadUsage names; a test keeps the lists the same).
export const SHELF_READY = ["none", "some", "all"] as const;
export const BOOK_QUALITIES = ["quick", "standard", "hd"] as const;
export const PLAN_DEVICES = ["phone", "tablet"] as const;
export const DOWNLOAD_PLANS = ["normal", "slow", "high_only"] as const;
export const FIRST_DOWNLOAD_RESULTS = ["done", "failed", "retried"] as const;
export const UPGRADE_FROM = ["quick", "standard"] as const;
export const UPGRADE_TO = ["standard", "hd"] as const;
export const UPGRADE_RESULTS = ["done", "failed"] as const;
// Slice 712: `new_books_shown` detail, where the pop-up came from (the app's UsageDetail NewBooksFrom* constants; a test keeps the lists the same).
export const NEW_BOOKS_SOURCES = ["start", "notification"] as const;
// Slice 486: `record_line`, "<line>:<action>": the book's name and ending steps of the Record screen; and `spoken_line`, "<line>:<voice>": whose voice said each in a read (the app's UsageDetail Line* and Voice* constants; a test keeps the lists the same).
export const RECORD_LINES = ["title", "ending"] as const;
export const RECORD_LINE_ACTIONS = ["shown", "record", "stop", "record_again", "play", "play_old", "keep_old", "next", "skip", "done", "back", "use_dino", "undo", "recorded"] as const;
// Slice 735: `record_save_failed`, "<where>:<outcome>": where a Record screen take failed to save and whether it was saved in the end (the app's RecordSaveRules names; a test keeps the lists the same).
export const RECORD_SAVE_WHERE = ["first", "next", "back_swipe", "leave"] as const;
export const RECORD_SAVE_OUTCOMES = ["shown", "retry_saved", "retry_failed", "left_unsaved"] as const;
export const SPOKEN_LINES = ["title", "ending", "now_story"] as const;
export const SPOKEN_LINE_VOICES = ["family", "narrator"] as const;
// Slice 814: the covers of a book in the reader (the app's UsageDetail Cover* and Ending* constants; a test keeps the lists the same): `cover_shown`, `cover_left`, `back_cover_shown` and `ending_done`.
export const COVER_SOUNDS = ["title", "silent"] as const;
export const COVER_TURNS = ["itself", "next", "swipe"] as const;
export const COVER_LEFT_HOW = ["itself", "next", "swipe", "closed"] as const;
export const ENDING_ENDS = ["whole", "left"] as const;
// Story languages (Slice 173): the set saved at "<count of story languages>:<where>", and a voice pack download's outcome.
export const STORY_LANGUAGE_COUNTS = ["1", "2", "3"] as const;
export const STORY_LANGUAGE_WHERE = ["intro", "settings"] as const;
export const READ_VOICES = ["premade", "partial", "device:no_pack", "device:pack_failed", "device:text_mismatch", "device:clip_missing", "device:newer_app", "device:delisted"] as const; // Slice 801: the last two
// Slice 273: the `fallback` count, one per (area, reason) a feature fell back for. Both apps send the same two closed lists (the app's FallbackArea and FallbackReason; a test keeps them the same). Later parts append inside their own block.
export const FALLBACK_AREAS = [
  "premade_audio",
  // part B: speech, voices and translation
  "speech", "translation",
  // part C: packs, OCR, documents, store, config and UI language
  "pack", "ocr", "document", "store", "config", "ui_language",
  // part D: platform gaps and the swallowed-error class
  "window", "font", "library",
  // Slice 275
  "input",
  // Slice 279
  "ui",
] as const;
export const FALLBACK_REASONS = [
  "no_pack", "pack_failed", "text_mismatch", "clip_missing", "partial",
  // part B, speech
  "neural_not_ready", "neural_unavailable", "stream_unavailable", "engine_build_failed", "segments_unsupported", "phone_cannot_speak", "no_voice", "silent_retake", "silent_sibling", "silent_gave_up", "quiet_retake", "quiet_sibling", "quiet_gave_up",
  "voice_not_in_roster", "recording_unplayable", "phone_language_missing",
  // part B, translation
  "translation_timeout", "translation_pack_missing", "translation_error", "stream_plan_failed", "stream_partial", "translation_model_missing", "translation_skipped", "written_line_missing", "translation_pack_failed",
  // part C
  "pack_sync_failed", "storyteller_failed", "recast_failed", "catalogue_failed",
  "ocr_builtin_no_pack", "ocr_builtin_failed", "ocr_platform_fallback", "ocr_pack_failed", "scanner_start_failed",
  "pdf_import_failed", "store_unreachable", "update_check_failed", "config_cached", "config_default", "ui_language_unsupported",
  // part D
  "storyteller_pack_missing", "animal_clip_unplayable", "clip_unplayable", "clip_speed_unset", "in_app_update_failed", "window_frame_failed", "displays_unreadable", "saved_position_moved", "dpi_defaulted",
  "font_fallback", "shelf_order_unreadable", "story_unreadable", "language_detect_failed", "page_read_failed", "intro_state_reset",
  // Slice 275
  "ocr_crop_degraded", "uia_unavailable", "store_failed", "preference_unsaved",
  // Slice 279
  "tap_failed", "layout_failed", "focus_move_failed", // Slice 420: the last one
  // Slice 351: the real causes behind clip_missing (no_pack and pack_failed are above), and the two ways an animal clip failed
  "file_missing", "no_clip", "animal_clip_copy_failed", "animal_clip_play_failed",
  // Slice 359: a book's drawn back cover is named but its picture file is missing
  "back_cover_missing",
  // Slice 360: a read had no sound for a missing pack (the Wi-Fi wait is gone; its reason stays so old rows parse)
  "waiting_wifi", "pack_missing_on_play",
  // Slice 804 C: a free preview had no sound (not listed for the language, or listed but its download failed)
  "preview_no_sound_unlisted", "preview_no_sound_failed",
  // Slice 358: the platform store answered with no price for a paid book's product
  "prices_missing", "billing_error",
  // Slice 346 E2: a paid book's files were refused (402/400, or 403 after any retry)
  "download_refused", "purchase_not_valid",
  // Slice 362: the onboarding's recorded try could not be deleted
  "onboarding_try_not_deleted",
  // Slice 460: why a store call failed (store_unreachable and store_failed stay accepted: older builds, and the other-cause catch-all)
  "store_timeout", "store_no_network", "store_dns", "store_tls", "store_http_5xx", "store_http_4xx", "store_not_associated", "store_no_window", "store_settle_timeout",
  // Slice 463: the background standard download that replaces a quick first book failed
  "quick_upgrade_failed",
  // Slice 642: iOS Firebase configure failed (bad GoogleService-Info.plist); the app runs without push
  "push_config_failed",
  // Slice 595: work nobody awaits failed with no more exact reason
  "background_failed",
  // Slice 425: one reason per site that said story_unreadable (which stays accepted: old builds, and a speaker's fault)
  "story_id_mismatch", "story_empty", "story_invalid", "story_newer_version", "story_no_pages", "story_missing_fields", "story_listing_cleanup_failed",
  "shelf_rebuild_timeout", "shelf_rebuild_cancelled", "shelf_rebuild_io", "shelf_rebuild_layout", "shelf_rebuild_library", "shelf_rebuild_other",
  "own_books_cleanup_failed", "own_book_delete_failed", "backup_book_unapplied",
  // Slice 647: a paid book's Buy asked the store for the book's own product and the ask failed
  "buy_ask_failed",
  // Slice 721: Google Play refused to acknowledge a paid purchase (its code is the row's `deviceCount`); the app tries again at the next store read
  "acknowledge_failed",
  // Slice 801: why a store book was read with no sound: the store's sound needs a newer app, or the store no longer lists the book (no_pack stays accepted: older builds, and every other case)
  "newer_app", "delisted",
] as const;
// Slice 425: the reasons whose detail may carry a third part, the store book's catalogue id ("library:story_empty:<id>"); every other reason takes exactly two parts.
export const FALLBACK_BOOK_AREA = "library";
export const FALLBACK_BOOK_REASONS = ["story_id_mismatch", "story_empty", "story_invalid", "story_newer_version", "story_no_pages", "story_missing_fields", "backup_book_unapplied"] as const;
// Slice 647: two store reasons take a third part. `store:prices_missing:<groups>` names the price groups left without a price (one to four group names joined with "+", each lower case letters, digits or "_", at most 24 characters;
// FALLBACK_GROUP_PATTERN is PriceReport.IsGroupsPart in DinoReader.Core); `store:buy_ask_failed:<book id>` names the store book (STORY_ID_PATTERN) whose own product could not be asked at Buy.
export const FALLBACK_STORE_AREA = "store";
export const FALLBACK_GROUPS_REASON = "prices_missing";
export const FALLBACK_STORE_BOOK_REASON = "buy_ask_failed";
export const FALLBACK_GROUP_PATTERN = /^[a-z0-9_]{1,24}(\+[a-z0-9_]{1,24}){0,3}$/;
// Slice 647: the price read's own counts (all about no book). prices_shown: "<live|saved>:<try 1-9>"; prices_recovered: "<fallback reason>:<store code, -1 for none>" of the first failure.
export const PRICES_SHOWN_SOURCES = ["live", "saved"] as const;
export const PRICES_MAX_TRY = 9;
export const PRICES_MAX_CODE = 1_000_000;
// Slice 565: the fallbacks that carry the store's own error number, as the row's `deviceCount` (double4, "store_code" in the docs; -1 for none). Any other fallback's `deviceCount` is dropped.
// Slice 721: store:acknowledge_failed too (StoreCodes.Carries in Sirous.Reading.Application).
export const FALLBACK_STORE_CODE_DETAILS = ["store:billing_error", "store:acknowledge_failed"] as const;
export const MAX_COUNT = 1_000_000;
export const MAX_SECONDS = 86_400;
export const NO_COUNT = -1;
// Slice 313: a shelf book was behind the store: "<result>:<from version>:<to version>", like "updated:5:6" (the app's BookUpdateResult; versions only).
// Slice 641: "skipped_schema:<app reader schema>:<book's reader schema>", an update the app cannot read.
export const BOOK_UPDATE_RESULTS = ["staged", "updated", "skipped_edited", "failed", "skipped_schema"] as const;
export const BOOK_UPDATE_VERSION = /^\d{1,4}$/;
export const AUDIO_PACK_OUTCOMES = ["queued", "started", "done", "failed:network", "failed:size", "failed:unzip", "failed:clip", "failed:missing", "failed:storage", "cancelled", "not_fitting"] as const;
// Slice 720: how a read's wait for its sound pack ended (the app's AudioPackUsage.WaitEnd; a test keeps the two lists the same).
export const PACK_WAIT_ENDS = ["installed", "cancelled", "left", "gave_up"] as const;
// Slice 801: a store book kept closed, `book_closed` detail "<reason>.<stage>" (the app's BookDoorReason words and BookDoorUsage.Stages; a test keeps the lists the same).
export const BOOK_CLOSED_REASONS = ["coming", "failed", "offline", "newer_app", "not_listed"] as const;
export const BOOK_CLOSED_STAGES = ["shown", "tap", "update", "arrived", "failed", "left"] as const;
// Slice 250: why a read stopped (the app's ReadStopReason; a test keeps the two lists the same). `window_stopped` is sent (Slice 477) when the system tore the page down while the window was stopped.
export const READ_STOP_REASONS = ["left_book", "finished", "cancelled", "language_changed", "restarted", "window_stopped", "skipped", "failed", "other"] as const;

// ---- Screens, taps, settings and read origins (Slice 352) ----------------------------------------------------------------
// Closed lists only (no free text, no typed text, no own-book title, no id). The app's UiScreens / UiScreenActions / UiControls / UiSettings / ReadOrigins in DinoReader.Core must be the same lists:
// UiUsageTests fails when they drift. The screen a count was made on is also stored on every row as blob20 ("none" for an old build or a count made before any page).
// A `tap` or `screen` count's detail is "<screen>:<control or action>"; `setting_changed` is "<setting>:<value>"; app_backgrounded / app_resumed carry the screen alone.
// `first_books` is retired (Slice 701 removed the setup's book picker); apps released before it still send it.
export const SCREENS = [
  "intro_1", "intro_2", "intro_3", "intro_4", "first_run", "first_books", "shelf", "reading", "corner_books", "corner_store", "corner_settings", "corner_playlists", "gate", "story_languages", "language", "reading_speed", "animal_sounds", "music",
  "record_intro", "record", "backup", "usage_counts", "about", "report_problem", "update", "close_question", "drop_language",
  "rate_popup",
  "sonos_link", // Slice 724 part D
  "new_books", // Slice 724 part A
  "slow_popup", // Slice 596
  "grown_up_lock", // Slice 826 part E: the Settings page "Grown-up lock"
] as const;
export const SCREEN_ACTIONS = [
  "shown", "next", "back", "skip", "close", "quick_upgraded",
  "result_returned", "result_failed", "result_cancelled", "callback_opened", // Slice 766: how a Sonos link was handed over
  "callback_failed", // Slice 780: the callback address could not be opened
  "handback", // Slice 766 item 7: the grown-up gate was passed and Dino starts the return to Sonos
  "plus_offered", "plus_opened", "plus_taken", "plus_left", "store_not_reached", "plus_refused", "reconnect_shown", // Slice 771 part C: the Plus rule on the Sonos Connect page
] as const;
export const CONTROLS = [
  "play", "pause", "stop", "next_page", "previous_page", "sentence", "back", "close", "done", "cancel", "confirm", "next", "skip", "skip_all", "try_it", "continue", "retry", "save", "restore", "send", "copy_code", "update", "download", "delete",
  "filter", "language", "voice", "speed", "mode", "book", "book_more", "read_now", "record", "open_corner", "tab_books", "tab_store", "tab_settings", "tab_playlists", "settings_row", "toggle", "reorder", "pick", "dismiss", "gate_key", "see_stories",
  "rate", "rate_dino", "not_now", "never",
  "plus_yearly", "plus_monthly", "plus_continue", "terms", "privacy", "manage_subscription", "all_books_open", "all_books_close", "filter_open", "filter_clear",
  "like_see_all", // Slice 698 part C
  "connect", // Slice 724 part D
  "more", "main", // Slice 724 part A
  "ok", "high_only", "cover_retry", "not_ready", // Slice 596
] as const;
export const SETTINGS = [
  "usage_counts", "animal_sounds", "reading_speed", "reading_mode", "app_language",
  "new_books_notification", "music_choice", "music_mode", "music_track", "music_repeat_track", "music_playlist", "music_own", "playlist_lock_screen", // Slice 724 part D
] as const;
export const SETTING_SWITCH = ["on", "off"] as const;
export const SPEED_BUCKETS = ["slow", "normal", "fast"] as const;
export const READING_MODES = ["text", "picture", "picture_text"] as const;
export const READ_ORIGINS = ["wizard", "shelf", "corner", "resume", "next_book"] as const;
export const SETTING_VALUES: Readonly<Record<string, readonly string[]>> = {
  usage_counts: SETTING_SWITCH,
  animal_sounds: SETTING_SWITCH,
  reading_speed: SPEED_BUCKETS,
  reading_mode: READING_MODES,
  app_language: READING_LANGUAGES,
  // Slice 724 part D
  new_books_notification: SETTING_SWITCH,
  music_choice: ["dino_and_mine", "only_mine"],
  music_mode: ["play_next", "repeat_same"],
  music_track: SETTING_SWITCH,
  music_repeat_track: ["picked"],
  music_playlist: ["reset"],
  music_own: ["added", "removed"],
  playlist_lock_screen: SETTING_SWITCH,
};
// Slice 724 part A: where a store visit came from (book_page_opened's detail; the app's StoreOrigins).
export const BOOK_PAGE_ORIGINS = ["new_books", "preview_end"] as const;
export const NO_SCREEN = "none";

// ---- Session id (Slice 250) ----------------------------------------------------------------------------------------------
// A random id the app makes at every cold start and keeps only in memory, plus the count's order inside that session. Neither is tied to an
// install, a device or a person. Both are optional (older builds, RTST) and checked on their own: a malformed one is dropped from the row, never the event.
export const SESSION_PATTERN = /^[0-9a-f]{32}$/;
export const NO_SESSION = "";
/** The sequence a row gets when the build sent none (a real one is never negative), like the device buckets' "no data". */
export const NO_SEQ = -1;
export const MAX_SEQ = 1_000_000;

// ---- Who and when (Slice 351) --------------------------------------------------------------------------------------------
// Every Dino count may carry four closed context fields: the app's screen language (blob17, the 15 app languages), the install-age and launch-count buckets (blob18, blob19; worked out on
// the device from a first-launch day that is never sent, so there is still no install id) and the whole seconds since the launch started (double6). A missing or invalid one is stored as
// "none" / -1 and keeps the event, like the device block. blob20 is the screen (Slice 352, below).
export const NO_CONTEXT_FIELD = "none";
// Slice 500: the install age goes past a month (months, then whole years), the launch number gets finer ranges, and two more fields ride in doubles: the phone's listen-number range (double7) and its plan state (double8),
// stored as the 1-based position in LISTEN_NUMBERS / PLAN_STATES (0 = none). Never an exact count. An older build still sends the OLD_ values, so those stay accepted (the dataset keeps its blob17-blob19 text as sent).
export const INSTALL_AGES = ["first", "d0", "d1_7", "d8_30", "m1_3", "m3_6", "m6_9", "m9_12", "y1", "y2", "y3", "y4", "y5_plus"] as const;
export const LAUNCH_NUMBERS = ["1", "2", "3_5", "6_20", "21_100", "100_plus"] as const;
export const LISTEN_NUMBERS = ["0", "1", "2", "3_5", "6_20", "21_100", "100_plus"] as const;
// Slice 756: where an install came from (`install_source` detail, `installCampaign` on every count): a campaign name of our short links (campaign-links.ts) or one of these words. The field goes to Ninjalog only: all 20 blobs are taken.
export const INSTALL_CAMPAIGN_WORDS = ["google-ads", "apple-ads", "organic", "other", "unavailable"] as const;
export const PLAN_STATES = ["never", "trial_d1_2", "trial_d3_5", "trial_d6_7", "paid", "expired"] as const;
export const OLD_INSTALL_AGES = ["d31_plus"] as const;
export const OLD_LAUNCH_NUMBERS = ["2_5", "21_plus"] as const;
/** The double a listen range or plan state gets when the build sent none (a code is 1 or more). */
export const NO_CODE = 0;
export const MAX_SINCE_LAUNCH = 86_400;

// ---- Store notifications and purchases (Slices 458, 455) -----------------------------------------------------------------
// Slice 458: a store notification's detail is "<platform>.<kind>.<offer>", like "ios.trial_started.trial" or "android.book_bought.paid". Only the Worker writes it (EventRule.serverOnly), from a signed store notification.
export const STORE_SEPARATOR = ".";
export const WINDOWS_STORE_PLATFORM = "windows";
export const STORE_PLATFORMS = ["android", "ios", WINDOWS_STORE_PLATFORM] as const; // Slice 574: windows rows come from the daily Partner Center poll and use the subscription kinds with offer "paid" only
export const STORE_SUBSCRIPTION_KINDS = ["trial_started", "subscribed", "converted", "renewed", "cancelled", "expired", "refunded", "grace", "billing_retry", "code_redeemed"] as const;
export const STORE_BOOK_KINDS = ["book_bought", "book_refunded"] as const;
export const STORE_OFFERS = ["trial", "paid", "code"] as const;
export const STORE_BOOK_OFFER = "paid";
export const PLAN_MONTHLY_SOURCE = "sub_monthly";
export const PLAN_YEARLY_SOURCE = "sub_yearly";
export const STORE_PLAN_SOURCES = [PLAN_MONTHLY_SOURCE, PLAN_YEARLY_SOURCE] as const;

// Slice 455: a purchase count's detail is "<what>.<outcome>" or, for a subscription, "<what>.<outcome>.<offer>", like "book.bought" or "sub_monthly.shown.trial". Every part comes from a closed list.
export const PURCHASE_EVENT = "purchase";
export const TEST_KEY = "test"; // Slice 502: the app's JSON keys for a flagged purchase count (UsageEvent.Test, UsageEvent.Unverified)
export const UNVERIFIED_KEY = "unverified";
export const PURCHASE_ID_KEY = "id"; // Slice 523: a purchase count's stable id (UsageEvent.Id, 32 hex digits); a resend carries the same one
export const PURCHASE_ID_PATTERN = /^[0-9a-f]{32}$/;
export const PURCHASE_SEPARATOR = ".";
export const PURCHASE_BOOK = "book";
export const PURCHASE_SUBSCRIPTIONS = ["sub_monthly", "sub_yearly"] as const;
export const PURCHASE_WHATS = [PURCHASE_BOOK, ...PURCHASE_SUBSCRIPTIONS, "restore", "code"] as const;
export const PURCHASE_OUTCOMES = ["shown", "started", "bought", "pending", "cancelled", "failed", "already_owned", "restored", "nothing_to_restore", "abandoned"] as const; // Slice 721: abandoned = nobody answered and the store knows no such purchase
export const PURCHASE_FAILED = "failed"; // Slice 721: an outcome whose store code (`deviceCount`) is kept (PURCHASE_CODED_OUTCOMES)
export const PURCHASE_OFFERS = ["trial", "paid", "code"] as const;

// ---- The store redesign's counts (Slice 648 E5) --------------------------------------------------------------------------
// preview_end_choice's detail is what the grown-up pressed on the end of the free preview; dino_plus_opened's is the place the Dino Plus page was opened from (a new place is added here first);
// filter_applied's is the one filter switched on (the app's StoreChoice key in snake case): a highlight, a theme, a price choice, or an age range "age_<min>_<max>" (ages 0 to 18 only).
export const PREVIEW_STARTED_FROM = ["shelf", "book_page"] as const; // Slice 775: where a free preview was started (preview_started's detail; none from an app before it)
export const PREVIEW_END_CHOICES = ["back_to_books", "for_grown_ups", "buy", "dino_plus", "back"] as const; // Slice 775: the last three are the older apps' end sheet
export const BOOK_OFFER_STATES = ["buy", "offer", "plus_only", "connect"] as const; // Slice 775 part D: what a paid book's page showed about buying it (book_offer_state's detail)
export const NEEDS_APP_UPDATE_PLACES = ["store_card", "book_page", "shelf"] as const; // Slice 806 part D: where a book said it needs a newer app, and where its text was tapped (needs_app_update_shown and _tapped's detail)
export const AFTER_PURCHASE_CHOICES = ["shelf", "store"] as const; // Slice 775 part D: what a person picked on "Thank you!" (after_purchase_choice's detail)
export const PLUS_OPENED_FROM = ["book_page", "preview_end", "member_badge", "store_home", "plans_link"] as const;
export const PLUS_PLANS = ["yearly", "monthly"] as const; // Slice 777: the plan picked by hand (dino_plus_plan) or selected when the Dino Plus page closed without buying (dino_plus_left)
// Slice 776 part A: the store search. store_search_opened says which search field was tapped; store_search whether a search found anything; store_search_tapped what a result led to (a story names its book). Never the typed words.
export const STORE_SEARCH_FROM = ["home", "all_books"] as const;
export const STORE_SEARCH_RESULTS = ["found", "nothing"] as const;
export const STORE_SEARCH_TAPS = ["author", "story"] as const;
// Slice 776 part B: the author page. author_opened says where it was opened from; author_sorted which sort was picked (never the author's name).
export const AUTHOR_OPENED_FROM = ["search", "book_page", "more_by"] as const;
export const AUTHOR_SORTS = ["popular", "newest", "a_z"] as const;
export const TRIAL_REMINDER_DETAILS = ["set", "not_allowed", "shown", "opened", "cancelled"] as const; // Slice 777 part B: what happened to the free trial's day-5 reminder (trial_reminder's detail)
export const FILTER_IDS = ["new", "kids_favourite", "popular", "bedtime", "animals", "funny", "fairy_tales", "short_reads", "free", "on_offer", "not_on_shelf", "paperback", "author"] as const; // Slice 776 part C added on_offer, paperback and author (never a writer's name); the ages age_1_5 and age_6_9 (and the old ranges older apps send) match FILTER_AGE_PATTERN
// Slice 776 part C: "See all" on one of the three top rows of the store home.
export const STORE_ROW_OPENED = ["free", "on_offer", "paperbacks"] as const;
// Slice 776 part C: the writers' list of the Author filter (the app's UsageDetail.AuthorPick* constants; a test keeps the lists the same). author_pick_shown says what opened it, author_pick_left how it was left without a pick. Never a name or typed text. `store_row_shown` uses STORE_ROW_OPENED.
export const AUTHOR_PICK_FROM = ["sheet", "panel"] as const;
export const AUTHOR_PICK_LEFT = ["button", "back", "closed"] as const;
export const FILTER_AGE_PATTERN = /^age_([0-9]|1[0-8])_([0-9]|1[0-8])$/;

// ---- Whose fault a store failure was, and what the shop showed (Slice 754 part E) -------------------------------------------
// A `fallback` row of the area `store` says who was asked, for what and over which network. The first three lists are stored as 1-based positions (double12, double13, double15), so a new value goes at the END of its list.
// StoreCallFacts.cs and ShopVisitCounts.cs hold the same lists; StoreUsageCallFactsTests and StoreUsageVisitTests compare them.
export const STORE_CALL_SOURCES = ["our_server", "google", "apple", "microsoft", "app"] as const; // app: nobody outside was asked (a file on the phone, a page that could not be drawn)
export const STORE_CALL_SITES = ["other", "book_list", "cover", "inside_picture", "book_file", "book_update", "saved_list", "shop_page", "prices", "owned", "buy", "redeem", "manage", "plan_end", "acknowledge"] as const;
export const STORE_CALL_NETWORKS = ["offline", "wifi", "cellular", "ethernet", "other"] as const;
export const MIN_HTTP_STATUS = 100;
export const MAX_HTTP_STATUS = 599;
export const STORE_LIST_SOURCES = ["live", "saved", "none"] as const;
export const STORE_OFFER_STATES = ["buy", "loading", "unpriced", "blocked", "not_sold"] as const;
export const PURCHASE_FINISHING_STATES = ["shown", "listed", "ruled_out"] as const;
export const PURCHASE_FINISHING_KINDS = ["book", "plan"] as const;
export const PURCHASE_CODED_OUTCOMES = [PURCHASE_FAILED, "cancelled"] as const; // E6: the outcomes whose code (`deviceCount`) is kept; 900009 on a cancelled one is a press stopped during the check before the store's sheet

export const MIN_SAMPLE_RATE = 0.001;
