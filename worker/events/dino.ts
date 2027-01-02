// Dino Reader's event rules and the check of one count (Slice 559: moved out of worker/events.ts, unchanged). A count is accepted only when its name has a rule here
// and every field is on its closed list or strict pattern; the lists themselves are in lists.ts.

import { STORY_ID_PATTERN } from "../download-keys.mjs";
import {
  AUDIO_PACK_OUTCOMES, BOOK_CLOSED_REASONS, BOOK_CLOSED_STAGES, BOOK_SOURCES, BOOK_UPDATE_RESULTS, BOOK_UPDATE_VERSION, CONTROLS, FALLBACK_AREAS, FALLBACK_BOOK_AREA, FALLBACK_BOOK_REASONS, FALLBACK_GROUPS_REASON, FALLBACK_GROUP_PATTERN, FALLBACK_REASONS, FALLBACK_STORE_AREA, FALLBACK_STORE_BOOK_REASON, FALLBACK_STORE_CODE_DETAILS,
  PRICES_MAX_CODE, PRICES_MAX_TRY, PRICES_SHOWN_SOURCES,
  INSTALL_AGES, INTRO_ACTIONS, INTRO_ENDS, INTRO_STARTS, INTRO_STEPS, LAUNCH_NUMBERS, LISTEN_NUMBERS, MAX_COUNT, MAX_SECONDS, MAX_SEQ, MAX_SINCE_LAUNCH, MIN_SAMPLE_RATE,
  NEW_BOOKS_SOURCES, NOTIFY_ASK_ANSWERS, NOTIFY_ASK_WHERE, NO_BOOK, NO_CONTEXT_FIELD, NO_COUNT, NO_DETAIL, NO_LANGUAGE, NO_SCREEN, NO_SEQ, NO_SESSION, OLD_INSTALL_AGES, OLD_LAUNCH_NUMBERS, OWN_BOOK, OWN_BOOK_KINDS, PACK_WAIT_ENDS, PAGE_BUCKETS, TOUR_STEPS,
  PLAN_STATES, PLATFORMS, PURCHASE_BOOK, PURCHASE_OFFERS, PURCHASE_OUTCOMES, PURCHASE_SEPARATOR, PURCHASE_SUBSCRIPTIONS, PURCHASE_WHATS, READING_LANGUAGES, READ_ORIGINS,
  READ_STOP_REASONS, READ_VOICES, RTST_DURATION_BUCKETS, SCREENS, SCREEN_ACTIONS, SESSION_PATTERN, SETTING_VALUES, SHELF_SOURCE, STORE_BOOK_KINDS, STORE_BOOK_OFFER, STORE_FILTERS,
  STORE_OFFERS, STORE_PLAN_SOURCES, STORE_DOWNLOAD_STAGES, STORE_DOWNLOAD_RESUME_FILES, STORE_DOWNLOAD_RESUME_OUTCOMES, DOWNLOAD_CANCEL_STAGES, DOWNLOAD_ENDED_OUTCOMES, KEPT_FREE_DETAILS, STORE_PLATFORMS, STORE_SEPARATOR, STORE_SUBSCRIPTION_KINDS, STORY_LANGUAGE_COUNTS, WINDOWS_STORE_PLATFORM, STORY_LANGUAGE_WHERE, WAIT_DETAIL_SEPARATOR, WAIT_STAGES,
  AFTER_PURCHASE_CHOICES, NEEDS_APP_UPDATE_PLACES, BOOK_OFFER_STATES, BOOK_PAGE_ORIGINS, FILTER_AGE_PATTERN, FILTER_IDS, PLUS_OPENED_FROM, PLUS_PLANS, PREVIEW_END_CHOICES, PREVIEW_STARTED_FROM, STORE_ROW_OPENED, STORE_SEARCH_FROM, STORE_SEARCH_RESULTS, STORE_SEARCH_TAPS, AUTHOR_OPENED_FROM, AUTHOR_SORTS, AUTHOR_PICK_FROM, AUTHOR_PICK_LEFT, TRIAL_REMINDER_DETAILS,
  RECORD_LINES, RECORD_LINE_ACTIONS, RECORD_SAVE_WHERE, RECORD_SAVE_OUTCOMES, SPOKEN_LINES, SPOKEN_LINE_VOICES, SHOP_LANGUAGE_OUTCOMES, SHOP_LANGUAGE_WHERE,
  INSTALL_CAMPAIGN_WORDS, BOOK_LIST_SYNC_HOW, BOOK_LIST_SYNC_RESULTS,
  BOOK_QUALITIES, DOWNLOAD_PLANS, FIRST_DOWNLOAD_RESULTS, PLAN_DEVICES, SHELF_READY, UPGRADE_FROM, UPGRADE_RESULTS, UPGRADE_TO, START_PICTURE_DETAILS,
  isRecord, matches, oneOf,
} from "./lists.ts";
import { parseCampaign } from "../campaign-links.ts";
import {
  MAX_HTTP_STATUS, MIN_HTTP_STATUS, PURCHASE_CODED_OUTCOMES, PURCHASE_EVENT, PURCHASE_FINISHING_KINDS, PURCHASE_FINISHING_STATES,
  STORE_CALL_NETWORKS, STORE_CALL_SITES, STORE_CALL_SOURCES, STORE_LIST_SOURCES, STORE_OFFER_STATES,
} from "./lists.ts"; // Slice 754 part E
import { COVER_LEFT_HOW, COVER_SOUNDS, COVER_TURNS, ENDING_ENDS } from "./lists.ts"; // Slice 814

/** What an event name allows: the sources it may come from and the one extra value (`detail`) it carries. */
interface EventRule {
  readonly sources: readonly string[];
  readonly detail: (value: unknown) => boolean;
  /** When set, the only language the event may carry. */
  readonly language?: string;
  /** Slice 273: true for the events whose `count` and `deviceCount` are kept (`fallback`, `read_voice`, and since Slice 376 `audio_pack_download`, whose `count` is the pack version); every other event's numbers are dropped. */
  readonly counts?: boolean;
  /** Slice 376: false keeps `deviceCount` at -1 for a `counts` event that has no device count (`audio_pack_download`). */
  readonly deviceCount?: boolean;
  /** Slice 565, 721: when set, `deviceCount` is a store code and is kept only for a detail this accepts (two `fallback` reasons, a failed `purchase`), with or without `counts`. */
  readonly storeCodeOn?: (detail: string) => boolean;
  /** Slice 288: true for the events whose `seconds` is kept, 0 to a day: seconds of audio played (`read_paused`, `read_stopped`), or since the purchase was started (`purchase`, Slice 721). */
  readonly seconds?: boolean;
  /** Slice 455, 793: when set, the sources the event's detail allows (a `purchase` of a book is a shelf count, a plan's may name the book it was started from, a restore or code is about no book). */
  readonly sourcesOf?: (detail: string) => readonly string[];
  /** Slice 458: true for an event only the Worker writes (from a store's signed notification); `parseEvent` refuses it from an app's batch, `isStoreCount` is the check the Worker's own row passes. */
  readonly serverOnly?: boolean;
  /** Slice 756: when set, the detail that is kept instead of the one sent (`install_source`: anything that is not a known campaign becomes `other`). */
  readonly cleanDetail?: (value: unknown) => string;
}

/** Slice 756: a campaign name of our short links or one of the fixed words, as the app sends it; anything else is `other` (`parseCampaign` answers that for a name off the pattern). */
const installCampaignOf = (value: unknown): string => {
  if (typeof value !== "string") return parseCampaign("").campaign;
  return oneOf(INSTALL_CAMPAIGN_WORDS, value) ? value : parseCampaign(value).campaign;
};

const emptyDetail = (value: unknown): boolean => value === undefined || value === NO_DETAIL;
const detailIn = (list: readonly string[]) => (value: unknown): boolean => oneOf(list, value);

// A wait count's detail is "<stage>:<duration bucket>", like "stalled:2-5" (Slice 148): both halves come from closed lists.
const waitDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(WAIT_STAGES, parts[0]) && oneOf(RTST_DURATION_BUCKETS, parts[1]);
};

// Slice 739 A5: a store_download_time count's detail is "<stage>:<duration bucket>", like "book_fetch:2-5": both halves come from closed lists.
const storeDownloadTimeDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(STORE_DOWNLOAD_STAGES, parts[0]) && oneOf(RTST_DURATION_BUCKETS, parts[1]);
};

// Slice 739 B6: a store_download_resume count's detail is "<file>:<outcome>", like "book:resumed": both halves come from closed lists.
const storeDownloadResumeDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(STORE_DOWNLOAD_RESUME_FILES, parts[0]) && oneOf(STORE_DOWNLOAD_RESUME_OUTCOMES, parts[1]);
};

// An own-book count's detail is a kind alone (older apps) or "<kind>:<page bucket>", like "pdf:6-10" (Slice 178): both halves come from closed lists.
const ownBookDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  if (parts.length === 1) return oneOf(OWN_BOOK_KINDS, parts[0]);
  return parts.length === 2 && oneOf(OWN_BOOK_KINDS, parts[0]) && oneOf(PAGE_BUCKETS, parts[1]);
};

// An intro step count's detail is "<step>:<action>", like "store:tried" (Slice 155): both halves come from closed lists.
const introStepDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(INTRO_STEPS, parts[0]) && oneOf(INTRO_ACTIONS, parts[1]);
};

// Slice 692: a notify_ask count's detail is "<where>:<answer>", like "unlock:yes_blocked": both halves come from closed lists.
const notifyAskDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(NOTIFY_ASK_WHERE, parts[0]) && oneOf(NOTIFY_ASK_ANSWERS, parts[1]);
};

// Slice 698: a shop_language_pick count's detail is "<where>:<outcome>", like "home:saved": both halves come from closed lists.
const shopLanguagePickDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(SHOP_LANGUAGE_WHERE, parts[0]) && oneOf(SHOP_LANGUAGE_OUTCOMES, parts[1]);
};

// Slice 486: a record_line count's detail is "<line>:<action>", like "title:skip", and a spoken_line's is "<line>:<voice>", like "ending:family": all from closed lists.
const recordLineDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(RECORD_LINES, parts[0]) && oneOf(RECORD_LINE_ACTIONS, parts[1]);
};
// Slice 735: a record_save_failed count's detail is "<where>:<outcome>", like "next:retry_saved": both halves come from closed lists.
const recordSaveFailedDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(RECORD_SAVE_WHERE, parts[0]) && oneOf(RECORD_SAVE_OUTCOMES, parts[1]);
};
const spokenLineDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(SPOKEN_LINES, parts[0]) && oneOf(SPOKEN_LINE_VOICES, parts[1]);
};

// A story-languages count's detail is "<count>:<where>", like "2:settings" (Slice 173): both halves come from closed lists.
const storyLanguagesDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(STORY_LANGUAGE_COUNTS, parts[0]) && oneOf(STORY_LANGUAGE_WHERE, parts[1]);
};

const bookUpdateDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 3 && oneOf(BOOK_UPDATE_RESULTS, parts[0]) && matches(BOOK_UPDATE_VERSION, parts[1]) && matches(BOOK_UPDATE_VERSION, parts[2]);
};

// Slice 801: a closed store book's detail is "<reason>.<stage>", like "newer_app.shown"; both halves come from closed lists.
const bookClosedDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(".") : [];
  return parts.length === 2 && oneOf(BOOK_CLOSED_REASONS, parts[0]) && oneOf(BOOK_CLOSED_STAGES, parts[1]);
};

const PREMADE_AUDIO_DETAIL_PREFIX = "premade_audio:";

// A fallback count's detail is "<area>:<reason>", like "premade_audio:partial" (Slice 273): both halves come from closed lists.
const fallbackDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  if (parts.length === 3) return storeThirdPart(parts) || (parts[0] === FALLBACK_BOOK_AREA && oneOf(FALLBACK_BOOK_REASONS, parts[1]) && matches(STORY_ID_PATTERN, parts[2]));
  return parts.length === 2 && oneOf(FALLBACK_AREAS, parts[0]) && oneOf(FALLBACK_REASONS, parts[1]);
};

// Slice 647: the two store reasons with a third part (the price groups without a price, the book whose own product could not be asked).
const storeThirdPart = (parts: readonly string[]): boolean =>
  parts[0] === FALLBACK_STORE_AREA && (
    (parts[1] === FALLBACK_GROUPS_REASON && matches(FALLBACK_GROUP_PATTERN, parts[2])) ||
    (parts[1] === FALLBACK_STORE_BOOK_REASON && matches(STORY_ID_PATTERN, parts[2])));

// Slice 647: "<live|saved>:<try>" and "<reason>:<code>", every part on a closed list or a bounded whole number.
const wholeNumber = (text: string | undefined, min: number, max: number): boolean =>
  typeof text === "string" && /^-?\d{1,7}$/.test(text) && Number(text) >= min && Number(text) <= max && String(Number(text)) === text;
const pricesShownDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(PRICES_SHOWN_SOURCES, parts[0]) && wholeNumber(parts[1], 1, PRICES_MAX_TRY);
};
const pricesRecoveredDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(FALLBACK_REASONS, parts[0]) && wholeNumber(parts[1], NO_COUNT, PRICES_MAX_CODE);
};

// Slice 458: a store notification's detail is "<platform>.<kind>.<offer>" (the lists are in lists.ts).
// The source says what the row is about: a book (shelf, with its id), a subscription plan, or none (a plan the Worker could not tell).
const storeDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(STORE_SEPARATOR) : [];
  if (parts.length !== 3 || !oneOf(STORE_PLATFORMS, parts[0])) return false;
  if (parts[0] === WINDOWS_STORE_PLATFORM) return oneOf(STORE_SUBSCRIPTION_KINDS, parts[1]) && parts[2] === STORE_BOOK_OFFER; // Slice 574: Windows has subscription counts only, and only "paid" (the API has no trial or code count)
  if (oneOf(STORE_BOOK_KINDS, parts[1])) return parts[2] === STORE_BOOK_OFFER;
  return oneOf(STORE_SUBSCRIPTION_KINDS, parts[1]) && oneOf(STORE_OFFERS, parts[2]);
};
const storeSource = (detail: string): string => (oneOf(STORE_BOOK_KINDS, detail.split(STORE_SEPARATOR)[1]) ? SHELF_SOURCE : NO_BOOK);

const purchaseDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(PURCHASE_SEPARATOR) : [];
  if (parts.length < 2 || parts.length > 3 || !oneOf(PURCHASE_WHATS, parts[0]) || !oneOf(PURCHASE_OUTCOMES, parts[1])) return false;
  return oneOf(PURCHASE_SUBSCRIPTIONS, parts[0]) ? parts.length === 3 && oneOf(PURCHASE_OFFERS, parts[2]) : parts.length === 2;
};
const purchaseSources = (detail: string): readonly string[] => {
  const what = detail.split(PURCHASE_SEPARATOR)[0];
  if (what === PURCHASE_BOOK) return [SHELF_SOURCE];
  return oneOf(PURCHASE_SUBSCRIPTIONS, what) ? [NO_BOOK, SHELF_SOURCE] : [NO_BOOK]; // Slice 793: a plan bought from a book's page names that book
};
/** Slice 793: the two places a Dino Plus opening may name the book of (`BookAccess.PlanBookOf` in the app); apps before it name none. */
const PLUS_OPENED_FROM_BOOK = ["book_page", "preview_end"] as const;
const plusOpenedSources = (detail: string): readonly string[] => (oneOf(PLUS_OPENED_FROM_BOOK, detail) ? [NO_BOOK, SHELF_SOURCE] : [NO_BOOK]);

/** Slice 721: true for a purchase count whose outcome carries a store code: a failed buy, and since Slice 754 E6 a cancelled one (900009: stopped during the check before the sheet). */
const isCodedPurchase = (detail: string): boolean => oneOf(PURCHASE_CODED_OUTCOMES, detail.split(PURCHASE_SEPARATOR)[1]);

// Slice 604: the reorder mode's closed lists (ReorderUsage in DinoReader.Core holds the same two; ReorderUsageTests compares them).
const REORDER_BOOK_BUCKETS = ["1_5", "6_12", "13_25", "26_plus"] as const;
const REORDER_LEFT_DETAILS = ["moved", "unchanged"] as const;

// Slice 774 part A: what ended a visit (LockCloseDetails in DinoReader.Core holds the same four; LockVisitTests compares them).
const LOCK_CLOSE_DETAILS = ["tap", "after_buying", "background", "story"] as const;

// Slice 774 part B: where the grown-ups' gate was opened from (GateOrigins in DinoReader.Core holds the same six; UiUsageGateCountsTests compares them).
const GATE_ORIGINS = ["lock", "store_tab", "settings_tab", "playlists_tab", "preview_end", "other"] as const;

// Slice 352: a read's origin (book_opened, read_started) is empty for an older build, else one of READ_ORIGINS.
const originDetail = (value: unknown): boolean => emptyDetail(value) || oneOf(READ_ORIGINS, value);

// Slice 826 part B: the Make a passcode page's counts; the word lists mirror PasscodeUsage.Hows and PasscodeUsage.Wheres in the app.
const PASSCODE_HOWS = ["made", "skipped", "changed", "reset", "left"] as const;
const PASSCODE_WHERES = ["setup", "update", "settings", "lock"] as const; // lock: part D, "Forgot the passcode?"
// Slice 826 part D: how the lock was opened or answered wrong (LockDoors.Names), what came after a failed face or fingerprint (LockWayCounts.FaceNexts), how "Forgot the passcode?" ended (LockWayCounts.ForgotEnds).
const LOCK_METHODS = ["face", "passcode", "sum", "phone_code"] as const;
const FACE_FAILED_NEXTS = ["retry", "passcode", "sum", "phone_code", "left"] as const;
const PASSCODE_FORGOT_ENDS = ["phone_code", "sum", "cancelled"] as const;
// Slice 826 part E (LockWaysUsage in the app): lock_method_set "<ways on, joined by '-'>:<default>:<where>", lock_ways_page "<where>:<end>", settings_row "grown_up_lock". `continue` and the wheres setup and update are for parts F and G.
const LOCK_WAYS_MIXES = ["face", "passcode", "sum", "face-passcode", "face-sum", "passcode-sum", "face-passcode-sum"] as const;
const LOCK_WAY_DEFAULTS = ["face", "passcode", "sum"] as const;
const LOCK_WAYS_WHERES = ["setup", "update", "settings"] as const;
const LOCK_WAYS_ENDS = ["shown", "continue", "left"] as const;
const lockMethodSetDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 3 && oneOf(LOCK_WAYS_MIXES, parts[0]) && oneOf(LOCK_WAY_DEFAULTS, parts[1]) && oneOf(LOCK_WAYS_WHERES, parts[2]) && parts[0].split("-").includes(parts[1]); // the default is a way that is on
};
const gateDetail = (value: unknown): boolean => oneOf(GATE_ORIGINS, value) || pairDetail(GATE_ORIGINS, LOCK_METHODS)(value); // "<origin>:<method>"; released apps send the origin alone

// Slice 352: "<left>:<right>", both halves on closed lists.
const pairDetail = (left: readonly string[], right: readonly string[]) => (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 2 && oneOf(left, parts[0]) && oneOf(right, parts[1]);
};

// Slice 828: "<end>:<version>:<covers>:<price>", like "shown:free_books:3:price" (ChangesMessage in DinoReader.Core holds the same words; ChangesMessageTests compares them). No amount, no book.
const CHANGES_MESSAGE_ENDS = ["shown", "ok", "backup", "left"] as const;
const CHANGES_MESSAGE_VERSIONS = ["free_books", "other_books", "plus"] as const;
const changesMessageDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 4 && oneOf(CHANGES_MESSAGE_ENDS, parts[0]) && oneOf(CHANGES_MESSAGE_VERSIONS, parts[1]) && oneOf(["1", "2", "3"], parts[2]) && oneOf(["price", "no_price"], parts[3]);
};

// Slice 596: "<from>:<to>:<result>", like "quick:standard:done", every part on its closed list; a copy is never "upgraded" to the quality it already has.
const qualityUpgradeDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  return parts.length === 3 && oneOf(UPGRADE_FROM, parts[0]) && oneOf(UPGRADE_TO, parts[1]) && parts[0] !== parts[1] && oneOf(UPGRADE_RESULTS, parts[2]);
};

// Slice 352: a changed setting, "<setting>:<value>", the value from that setting's own list.
const settingDetail = (value: unknown): boolean => {
  const parts = typeof value === "string" ? value.split(WAIT_DETAIL_SEPARATOR) : [];
  const allowed = parts.length === 2 && Object.hasOwn(SETTING_VALUES, parts[0]!) ? SETTING_VALUES[parts[0]!]! : [];
  return parts.length === 2 && oneOf(allowed, parts[1]);
};

// Slice 133 events carry no detail; Slice 134 added the rest. Anything not named here is dropped.
const EVENT_RULES: Readonly<Record<string, EventRule>> = {
  book_opened: { sources: BOOK_SOURCES, detail: originDetail },
  book_finished: { sources: BOOK_SOURCES, detail: emptyDetail },
  // Slice 643: the three one-time counts of a store book (the phone decides from its own note; own books have none).
  book_first_finish: { sources: [SHELF_SOURCE], detail: emptyDetail },
  book_replayed: { sources: [SHELF_SOURCE], detail: emptyDetail },
  book_started_month: { sources: [SHELF_SOURCE], detail: emptyDetail },
  store_download: { sources: [SHELF_SOURCE], detail: detailIn(STORE_FILTERS) },
  own_book_added: { sources: [OWN_BOOK], detail: ownBookDetail },
  recording_made: { sources: BOOK_SOURCES, detail: detailIn(PAGE_BUCKETS) },
  reading_language_changed: { sources: [NO_BOOK], detail: detailIn(READING_LANGUAGES) },
  app_opened: { sources: [NO_BOOK], detail: emptyDetail },
  install_source: { sources: [NO_BOOK], detail: () => true, cleanDetail: installCampaignOf, language: NO_LANGUAGE }, // Slice 756: once per install; an unknown value is kept as `other`, never as sent
  wait_shown: { sources: [NO_BOOK], detail: waitDetail, language: NO_LANGUAGE },
  wait_cancelled: { sources: [NO_BOOK], detail: waitDetail, language: NO_LANGUAGE },
  store_download_time: { sources: [NO_BOOK], detail: storeDownloadTimeDetail, language: NO_LANGUAGE },
  store_download_resume: { sources: [NO_BOOK], detail: storeDownloadResumeDetail, language: NO_LANGUAGE },
  // Slice 739 D4: Cancel on a store book's download; about the store book and its language, closed detail only.
  download_cancel_shown: { sources: [SHELF_SOURCE], detail: emptyDetail },
  download_cancel_tapped: { sources: [SHELF_SOURCE], detail: detailIn(DOWNLOAD_CANCEL_STAGES) },
  store_download_ended: { sources: [SHELF_SOURCE], detail: detailIn(DOWNLOAD_ENDED_OUTCOMES) },
  kept_free: { sources: [SHELF_SOURCE], detail: detailIn(KEPT_FREE_DETAILS) }, // Slice 773: a kept free book on a phone; the app sends it only for one of the 4 kept books, but the rule accepts the event about any store book (the id is checked as a store book, not against the 4)
  intro_started: { sources: [NO_BOOK], detail: detailIn(INTRO_STARTS) },
  intro_step: { sources: [NO_BOOK], detail: introStepDetail },
  intro_ended: { sources: [NO_BOOK], detail: detailIn(INTRO_ENDS) },
  notify_ask: { sources: [NO_BOOK], detail: notifyAskDetail },
  book_list_sync: { sources: [NO_BOOK], detail: pairDetail(BOOK_LIST_SYNC_HOW, BOOK_LIST_SYNC_RESULTS), counts: true, deviceCount: false, seconds: true, language: NO_LANGUAGE }, // Slice 789 part D: `count` is the books the read received, `seconds` the whole seconds it took
  tour_step: { sources: [NO_BOOK], detail: detailIn(TOUR_STEPS) }, // Slice 701 part D
  passcode_shown: { sources: [NO_BOOK], detail: detailIn(PASSCODE_WHERES) }, // Slice 826 part B
  passcode_set: { sources: [NO_BOOK], detail: pairDetail(PASSCODE_HOWS, PASSCODE_WHERES) }, // Slice 826 part B: "<how>:<where>", never the numbers
  passcode_wait: { sources: [NO_BOOK], detail: emptyDetail }, // Slice 826 part B: the 5th wrong try starts the wait
  // Slice 596: the background downloads; about no book, so no title and no id, and no language.
  shelf_arrived: { sources: [NO_BOOK], detail: pairDetail(SHELF_READY, BOOK_QUALITIES), language: NO_LANGUAGE },
  download_plan: { sources: [NO_BOOK], detail: pairDetail(PLAN_DEVICES, DOWNLOAD_PLANS), language: NO_LANGUAGE },
  first_download: { sources: [NO_BOOK], detail: pairDetail(BOOK_QUALITIES, FIRST_DOWNLOAD_RESULTS), language: NO_LANGUAGE },
  quality_upgrade: { sources: [NO_BOOK], detail: qualityUpgradeDetail, language: NO_LANGUAGE },
  new_books_shown: { sources: [NO_BOOK], detail: detailIn(NEW_BOOKS_SOURCES), counts: true, deviceCount: false }, // Slice 712: `count` is how many books the pop-up held
  new_books_notification_opened: { sources: [NO_BOOK], detail: emptyDetail },
  start_time: { sources: [NO_BOOK], detail: detailIn(START_PICTURE_DETAILS), counts: true, deviceCount: false, language: NO_LANGUAGE }, // Slice 764 item 4: Windows only; `count` is whole seconds from the process start to the first page's first layout, detail what the start picture did (item 6)
  story_languages_set: { sources: [NO_BOOK], detail: storyLanguagesDetail },
  story_language_added: { sources: [NO_BOOK], detail: emptyDetail },
  story_language_switched: { sources: [...BOOK_SOURCES, NO_BOOK], detail: emptyDetail },
  store_story_language: { sources: [NO_BOOK], detail: emptyDetail }, // Slice 698 A5: `language` is the story language the shop shows; once per language per app run
  shop_language_pick: { sources: [NO_BOOK], detail: shopLanguagePickDetail }, // Slice 698 B2: `language` is the language chosen; detail "<where>:<outcome>"
  // Slice 250: playback events, each about a book (a shelf book or the grown-up's own); only read_stopped has a detail.
  read_started: { sources: BOOK_SOURCES, detail: originDetail },
  read_paused: { sources: BOOK_SOURCES, detail: emptyDetail, seconds: true },
  read_resumed: { sources: BOOK_SOURCES, detail: emptyDetail },
  // Slice 477: `count` is the pages the read moved on while the phone was locked (double3, 0 when none); no `deviceCount`.
  read_stopped: { sources: BOOK_SOURCES, detail: detailIn(READ_STOP_REASONS), seconds: true, counts: true, deviceCount: false },
  book_left: { sources: BOOK_SOURCES, detail: emptyDetail },
  // Slice 288: a reading reached 30 s of played audio (one per reading); `seconds` is double5 on read_paused / read_stopped only (an app's book_listened carries none and one sent to /api/events is ignored; only a speaker platform's row (Slice 289, speaker-usage.ts, platform `sonos`, detail `estimated`) carries an estimated `seconds`, so always filter hours on blob1 and blob7).
  book_listened: { sources: BOOK_SOURCES, detail: emptyDetail },
  // Slice 267: which voice a read used, and how one pre-made audio pack download went; closed lists only (docs/analytics/dino-voice-queries.md).
  read_voice: { sources: BOOK_SOURCES, detail: detailIn(READ_VOICES), counts: true },
  // Slice 486: the book's name and its ending line: the two steps on the Record screen, and whose voice said each in a read.
  record_line: { sources: BOOK_SOURCES, detail: recordLineDetail },
  spoken_line: { sources: BOOK_SOURCES, detail: spokenLineDetail },
  // Slice 814: the front cover shown (with the title said over it, or silent) and left, the back cover shown, the ending line over, and "Read again".
  cover_shown: { sources: BOOK_SOURCES, detail: detailIn(COVER_SOUNDS) },
  cover_left: { sources: BOOK_SOURCES, detail: detailIn(COVER_LEFT_HOW) },
  back_cover_shown: { sources: BOOK_SOURCES, detail: detailIn(COVER_TURNS) },
  ending_done: { sources: BOOK_SOURCES, detail: detailIn(ENDING_ENDS) },
  read_again: { sources: BOOK_SOURCES, detail: emptyDetail },
  // Slice 735: a take of the Record screen did not save, and whether it was saved in the end.
  record_save_failed: { sources: BOOK_SOURCES, detail: recordSaveFailedDetail },
  // Slice 376 item 5: `count` is the pack version the download asked for (double3), so a `failed:missing` says which version the store did not have; no `deviceCount`.
  audio_pack_download: { sources: [SHELF_SOURCE], detail: detailIn(AUDIO_PACK_OUTCOMES), counts: true, deviceCount: false },
  // Slice 720: a read stopped waiting for its sound pack; `count` is the whole seconds it waited (double3); no `deviceCount`.
  pack_wait: { sources: [SHELF_SOURCE], detail: detailIn(PACK_WAIT_ENDS), counts: true, deviceCount: false },
  // Slice 801: a store book kept closed (reason.stage); `count` is how many sound languages the phone holds for it (double3); no `deviceCount`.
  book_closed: { sources: [SHELF_SOURCE], detail: bookClosedDetail, counts: true, deviceCount: false },
  // Slice 313: a shelf book was behind the store; one count per book and outcome (result:from:to).
  book_update: { sources: [SHELF_SOURCE], detail: bookUpdateDetail },
  // Slice 273: a feature fell back (area:reason); about a book or about no book. Its `count` is how many times in that session.
  fallback: { sources: [...BOOK_SOURCES, NO_BOOK], detail: fallbackDetail, counts: true, storeCodeOn: (detail) => oneOf(FALLBACK_STORE_CODE_DETAILS, detail) }, // Slice 565: deviceCount is the store code of store:billing_error (and store:acknowledge_failed, Slice 721) only
  // Slice 455: a buy, restore or code outcome (what.outcome[.offer]); a book's count names the book (shelf), a plan's the book whose page it was started from, if any (Slice 793), every other one names none.
  // Slice 721: an outcome's `seconds` is the time since the buy started, a `failed` one's deviceCount the store's code; both -1 from an app before it.
  purchase: { sources: [SHELF_SOURCE, NO_BOOK], detail: purchaseDetail, sourcesOf: purchaseSources, seconds: true, storeCodeOn: isCodedPurchase },
  // Slice 754 part E: what the shop showed on a visit and what the store would let a parent do; about no book, `purchase_finishing` too (it says only "book" or "plan").
  // store_list: which list the visit showed first and after how long ("live:1-2", "none:>20"); store_offer: the best the visit offered; payments_blocked: "payments off" or "purchases turned off" was on screen, once per run, by store;
  // purchase_finishing: a bought product waited for the store's own list ("shown:book"), and how that ended ("listed:book", "ruled_out:plan").
  store_list: { sources: [NO_BOOK], detail: pairDetail(STORE_LIST_SOURCES, RTST_DURATION_BUCKETS) },
  store_offer: { sources: [NO_BOOK], detail: detailIn(STORE_OFFER_STATES) },
  payments_blocked: { sources: [NO_BOOK], detail: detailIn(PLATFORMS) },
  purchase_finishing: { sources: [NO_BOOK], detail: pairDetail(PURCHASE_FINISHING_STATES, PURCHASE_FINISHING_KINDS) },
  // Slice 647: the store's price read. prices_shown: the first time a paid book had a price to show in the session ("live:2": a read, the 2nd try; "saved:1": the saved price, nothing was read in time);
  // prices_recovered: a live price after a failure ("billing_error:12": the first failure's reason and store code). Once per session each, about no book.
  prices_shown: { sources: [NO_BOOK], detail: pricesShownDetail },
  prices_recovered: { sources: [NO_BOOK], detail: pricesRecoveredDetail },
  // Slice 458: a store's own notification (trial started, renewed, refunded...); written by the Worker only. A subscription row's source is its plan (or none), a book row's is shelf.
  store: { sources: [SHELF_SOURCE, NO_BOOK, ...STORE_PLAN_SOURCES], detail: storeDetail, serverOnly: true },
  // Slice 352: where the app was and what was pressed; all about no book, closed lists only.
  screen: { sources: [NO_BOOK], detail: pairDetail(SCREENS, SCREEN_ACTIONS) },
  tap: { sources: [NO_BOOK], detail: pairDetail(SCREENS, CONTROLS) },
  setting_changed: { sources: [NO_BOOK], detail: settingDetail },
  app_backgrounded: { sources: [NO_BOOK], detail: detailIn([...SCREENS, NO_SCREEN]) },
  app_resumed: { sources: [NO_BOOK], detail: detailIn([...SCREENS, NO_SCREEN]) },
  // Slice 604: the shelf's reorder mode, all about no book. entered: the shelf's book-count bucket; left: moved or unchanged; moved and slow (the first 3 s dropped over a quarter of their frames) have no detail.
  reorder_entered: { sources: [NO_BOOK], detail: detailIn(REORDER_BOOK_BUCKETS) },
  reorder_moved: { sources: [NO_BOOK], detail: emptyDetail },
  reorder_left: { sources: [NO_BOOK], detail: detailIn(REORDER_LEFT_DETAILS) },
  reorder_slow: { sources: [NO_BOOK], detail: emptyDetail },
  reorder_cover_restored: { sources: [NO_BOOK], detail: emptyDetail }, // Slice 788
  lock_closed: { sources: [NO_BOOK], detail: detailIn(LOCK_CLOSE_DETAILS) },
  // Slice 774 part B: the grown-ups' gate; only where it was opened from, never the question or the answer typed.
  gate_passed: { sources: [NO_BOOK], detail: gateDetail },
  gate_wrong_answer: { sources: [NO_BOOK], detail: gateDetail },
  gate_face_failed: { sources: [NO_BOOK], detail: detailIn(FACE_FAILED_NEXTS) }, // Slice 826 part D
  passcode_forgot: { sources: [NO_BOOK], detail: detailIn(PASSCODE_FORGOT_ENDS) }, // Slice 826 part D
  gate_left: { sources: [NO_BOOK], detail: detailIn(GATE_ORIGINS) },
  lock_method_set: { sources: [NO_BOOK], detail: lockMethodSetDetail }, // Slice 826 part E
  lock_ways_page: { sources: [NO_BOOK], detail: pairDetail(LOCK_WAYS_WHERES, LOCK_WAYS_ENDS) }, // Slice 826 part E
  settings_row: { sources: [NO_BOOK], detail: detailIn(["grown_up_lock"]) }, // Slice 826 part E: a tap on the Settings row
  // Slice 648 E5: the store redesign. A book page and the free preview are about a store book (shelf source, its id); the Dino Plus page and a filter are about no book.
  book_page_opened: { sources: [SHELF_SOURCE], detail: (value) => emptyDetail(value) || oneOf(BOOK_PAGE_ORIGINS, value) }, // Slice 724 part A: the origin of a visit that began on the new-books pop-up
  preview_started: { sources: [SHELF_SOURCE], detail: (value) => emptyDetail(value) || oneOf(PREVIEW_STARTED_FROM, value) }, // Slice 775: from the shelf or the book page; released apps send no detail
  preview_finished: { sources: [SHELF_SOURCE], detail: emptyDetail },
  preview_end_choice: { sources: [SHELF_SOURCE], detail: detailIn(PREVIEW_END_CHOICES) },
  // Slice 775 part D: the book page of a paid book (what it offered) and "Thank you!" after a purchase (the choice); both are about a store book.
  book_offer_state: { sources: [SHELF_SOURCE], detail: detailIn(BOOK_OFFER_STATES) },
  after_purchase_choice: { sources: [SHELF_SOURCE], detail: detailIn(AFTER_PURCHASE_CHOICES) },
  // Slice 806 part D: a store book said it needs a newer app, and its text was tapped; about that book, in the language it would open in, detail: the place.
  needs_app_update_shown: { sources: [SHELF_SOURCE], detail: detailIn(NEEDS_APP_UPDATE_PLACES) },
  needs_app_update_tapped: { sources: [SHELF_SOURCE], detail: detailIn(NEEDS_APP_UPDATE_PLACES) },
  // Slice 775 part E: the book page's Amazon row was shown, and its link opened; about a store book, detail: the link's language.
  paperback_shown: { sources: [SHELF_SOURCE], detail: detailIn(READING_LANGUAGES) },
  paperback_opened: { sources: [SHELF_SOURCE], detail: detailIn(READING_LANGUAGES) },
  dino_plus_opened: { sources: [NO_BOOK, SHELF_SOURCE], detail: detailIn(PLUS_OPENED_FROM), sourcesOf: plusOpenedSources },
  dino_plus_plan: { sources: [NO_BOOK], detail: detailIn(PLUS_PLANS) },
  dino_plus_left: { sources: [NO_BOOK], detail: detailIn(PLUS_PLANS) },
  // Slice 776 part A: the store search; the detail is the outcome only, never the typed words. A tapped story names its book, a tapped author names none.
  store_search_opened: { sources: [NO_BOOK], detail: detailIn(STORE_SEARCH_FROM) },
  store_search: { sources: [NO_BOOK], detail: detailIn(STORE_SEARCH_RESULTS) },
  store_search_tapped: { sources: [NO_BOOK, SHELF_SOURCE], detail: detailIn(STORE_SEARCH_TAPS), sourcesOf: (detail) => (detail === "story" ? [SHELF_SOURCE] : [NO_BOOK]) },
  // Slice 776 part B: the author page; where it was opened from and which sort was picked. No author name, no book.
  author_opened: { sources: [NO_BOOK], detail: detailIn(AUTHOR_OPENED_FROM) },
  author_sorted: { sources: [NO_BOOK], detail: detailIn(AUTHOR_SORTS) },
  // Slice 776 part C: "See all" on the Free books, On offer or Paperbacks row of the store home. No book, no title.
  store_row_opened: { sources: [NO_BOOK], detail: detailIn(STORE_ROW_OPENED) },
  store_row_shown: { sources: [NO_BOOK], detail: detailIn(STORE_ROW_OPENED) }, // one of those rows on screen, once per shop visit: the base of the See all count
  // Slice 776 part C: the Author filter's list of writers was opened, or left without a pick (a pick is filter_applied "author"). No book, no name, no typed text.
  author_pick_shown: { sources: [NO_BOOK], detail: detailIn(AUTHOR_PICK_FROM) },
  author_pick_left: { sources: [NO_BOOK], detail: detailIn(AUTHOR_PICK_LEFT) },
  trial_reminder: { sources: [NO_BOOK], detail: detailIn(TRIAL_REMINDER_DETAILS) }, // Slice 777 part B
  changes_message: { sources: [NO_BOOK], detail: changesMessageDetail }, // Slice 828
  filter_applied: { sources: [NO_BOOK], detail: (value) => oneOf(FILTER_IDS, value) || matches(FILTER_AGE_PATTERN, value) },
};
export const LANGUAGE_PATTERN = /^[a-z]{2,3}(-[A-Za-z]{2,4})?$/;
/** The version pattern both phone endpoints check (Slice 227 shares it with `/api/crash`). */
export const VERSION_PATTERN = /^\d{1,6}(\.\d{1,6}){1,3}$/;
// Slice 167: the project default version of a build never stamped by CI, i.e. built on a desk. A backstop for the apps' own test-build gate:
// such a count is dropped, not written, in both datasets.
const UNSTAMPED_VERSIONS: readonly string[] = ["1.0", "1.0.0", "1.0.0.0"];
// Slice 219: any version whose major part is 0 (including 0.0.0 and 0.0.0.0) is a pre-1.0 dev build, never a store release.
const PRE_RELEASE_MAJOR = 0;

/** Slice 639: the version the emulator, phone and iOS simulator test builds are stamped with, to clear the remote config's minVersion (Slice 433). Never a store release; `dino_usage` readers leave its old rows out. */
export const TEST_BUILD_VERSION = "99.0.0";

/** True for a build never stamped by CI, a pre-1.0 dev build or a test build (Slice 639), and for anything that is not a well-formed version (Slice 223); the Worker drops such a count or report. */
export function isUnstampedVersion(version: unknown): boolean {
  if (!matches(VERSION_PATTERN, version)) return true;
  const majorPart = version.split(".")[0] ?? "";
  return version === TEST_BUILD_VERSION || UNSTAMPED_VERSIONS.includes(version) || Number.parseInt(majorPart, 10) === PRE_RELEASE_MAJOR;
}
const DAY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;

/** A count that passed every check; these are exactly the fields that reach the dataset. */
export interface UsageEvent {
  readonly name: string;
  readonly book: string;
  readonly language: string;
  readonly source: string;
  readonly hasRecording: boolean;
  readonly version: string;
  readonly platform: string;
  readonly day: string;
  readonly sampleRate: number;
  /** The event's one extra closed value (see EVENT_RULES); empty for the reader events. */
  readonly detail: string;
  /** Slice 250: the per-launch session id (32 hex digits), or empty when the build sent none or a malformed one. */
  readonly session: string;
  /** Slice 250: the count's order inside its session (0 or more), or -1 when there is no valid session id or sequence. */
  readonly seq: number;
  /** Slice 273: how many times (a fallback in its session) or how many pieces were read by clips (read_voice), or -1 when the build sent none. */
  readonly count: number;
  /** Slice 273: how many pieces a read gave to the device voice (read_voice), or -1 when none was sent. */
  readonly deviceCount: number;
  /** Slice 622: the book text version on the phone (`premade_audio` fallbacks only), or -1. Stored as double9. */
  readonly textVersion: number;
  /** Slice 622: the audio pack version on the phone for the reading language (`premade_audio` fallbacks only), or -1. Stored as double10. */
  readonly packVersion: number;
  /** Slice 572: the lowest audio pack position that missed for the row's reason (`premade_audio` fallbacks only; a number, never text), or -1. Stored as double11. */
  readonly missedPosition: number;
  /** Slice 288: whole seconds of audio played (read_paused, read_stopped), or -1 when none was sent or it was out of range. */
  readonly seconds: number;
  /** Slice 351: the app's screen language (one of the 15), or "none". */
  readonly uiLang: string;
  /** Slice 351: install age bucket (INSTALL_AGES), or "none". */
  readonly installAge: string;
  /** Slice 351: launch count bucket (LAUNCH_NUMBERS), or "none". */
  readonly launchNo: string;
  /** Slice 500: the phone's listen-number range (LISTEN_NUMBERS), or "none". Stored as double7 (its 1-based position, 0 for none). */
  readonly listenNo: string;
  /** Slice 500: the phone's plan state (PLAN_STATES), or "none". Stored as double8 (its 1-based position, 0 for none). */
  readonly planState: string;
  /** Slice 756: where the install came from (a campaign name or an INSTALL_CAMPAIGN_WORDS word), or "none" when the build sent none. Goes to Ninjalog only, no column in Analytics Engine. */
  readonly installCampaign: string;
  /** Slice 351: whole seconds since the launch started (0 to a day), or -1. */
  readonly sinceLaunch: number;
  /** Slice 352: the screen the app was on (SCREENS), or "none". Stored as blob20. */
  readonly screen: string;
  /** Slice 754 E1: who was asked and what came back (`fallback` rows of the area `store` only), or null when the build sent none. Stored as double12-double17. */
  readonly storeCall?: StoreCall | null;
  /** Slice 754 E6: the buy's sheet opened although the store had not said what the family owns (`purchase` only). Stored as double18 = 1. */
  readonly ownedUnread?: boolean;
}

/** Slice 754 E1: the facts of one failed store call, each on its closed list or number range; "" or -1 for one that was missing or malformed. */
export interface StoreCall {
  readonly source: string;
  readonly site: string;
  readonly httpStatus: number;
  readonly network: string;
  readonly tryNo: number;
  readonly elapsedMs: number;
}

const FALLBACK_EVENT = "fallback";
const STORE_DETAIL_PREFIX = "store:";
const NO_VALUE = "";

/** Slice 754 E1: the call facts of a store fallback, or null when none came (an older app) or the row is about something else. A malformed one is dropped, never the event. */
function storeCallOf(raw: Record<string, unknown>, name: string, detail: string): StoreCall | null {
  if (name !== FALLBACK_EVENT || !detail.startsWith(STORE_DETAIL_PREFIX)) return null;
  const { failSource, failSite, network } = raw;
  const status = countOrNone(raw["httpStatus"]);
  const call: StoreCall = {
    source: oneOf(STORE_CALL_SOURCES, failSource) ? failSource : NO_VALUE,
    site: oneOf(STORE_CALL_SITES, failSite) ? failSite : NO_VALUE,
    httpStatus: status >= MIN_HTTP_STATUS && status <= MAX_HTTP_STATUS ? status : NO_COUNT,
    network: oneOf(STORE_CALL_NETWORKS, network) ? network : NO_VALUE,
    tryNo: countOrNone(raw["tryNo"]),
    elapsedMs: countOrNone(raw["elapsedMs"]),
  };
  return Object.values(call).every((value) => value === NO_VALUE || value === NO_COUNT) ? null : call;
}

/** The optional fields of a count, all "none" (a caller that has none of them, like a speaker row, spreads this and sets only what it has). Typed on UsageEvent, so a new field there fails to compile wherever a row is built. */
export const NO_EXTRA_FIELDS: Pick<UsageEvent, "detail" | "session" | "seq" | "count" | "deviceCount" | "textVersion" | "packVersion" | "missedPosition" | "seconds" | "uiLang" | "installAge" | "launchNo" | "listenNo" | "planState" | "installCampaign" | "sinceLaunch" | "screen"> = {
  screen: NO_SCREEN,
  installCampaign: NO_CONTEXT_FIELD,
  listenNo: NO_CONTEXT_FIELD,
  planState: NO_CONTEXT_FIELD,
  uiLang: NO_CONTEXT_FIELD,
  installAge: NO_CONTEXT_FIELD,
  launchNo: NO_CONTEXT_FIELD,
  sinceLaunch: NO_COUNT,
  detail: NO_DETAIL,
  session: NO_SESSION,
  seq: NO_SEQ,
  count: NO_COUNT,
  deviceCount: NO_COUNT,
  textVersion: NO_COUNT,
  packVersion: NO_COUNT,
  missedPosition: NO_COUNT,
  seconds: NO_COUNT,
};

export function isRealDay(value: unknown): value is string {
  const parts = typeof value === "string" ? DAY_PATTERN.exec(value) : null;
  if (parts === null) return false;
  const [year, month, day] = [Number(parts[1]), Number(parts[2]), Number(parts[3])];
  const date = new Date(Date.UTC(year, month - 1, day));
  return date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
}

// A shelf book is named by its package id; an own book never carries one, and a count about no book names none, so the source and the book must agree.
export function bookMatchesSource(book: unknown, source: unknown): book is string {
  if (source === OWN_BOOK) return book === OWN_BOOK;
  if (source === NO_BOOK || oneOf(STORE_PLAN_SOURCES, source)) return book === NO_BOOK;
  return matches(STORY_ID_PATTERN, book);
}

function ruleFor(name: unknown): EventRule | null {
  return typeof name === "string" && Object.hasOwn(EVENT_RULES, name) ? EVENT_RULES[name]! : null;
}

/** The checked count in `raw`, or null when any field is missing, of the wrong type or outside its list or pattern. */
export function parseEvent(raw: unknown): UsageEvent | null {
  if (!isRecord(raw)) return null;
  const { name, book, language, source, hasRecording, version, platform, day, sampleRate } = raw;
  const rule = ruleFor(name);
  if (rule === null || rule.serverOnly === true || !rule.detail(raw["detail"])) return null;
  const sentDetail = typeof raw["detail"] === "string" ? raw["detail"] : NO_DETAIL;
  const detail = rule.cleanDetail === undefined ? sentDetail : rule.cleanDetail(raw["detail"]);
  const valid =
    typeof name === "string" &&
    oneOf(rule.sources, source) &&
    (rule.sourcesOf === undefined || oneOf(rule.sourcesOf(detail), source)) &&
    bookMatchesSource(book, source) &&
    matches(LANGUAGE_PATTERN, language) &&
    (rule.language === undefined || language === rule.language) &&
    typeof hasRecording === "boolean" &&
    matches(VERSION_PATTERN, version) &&
    !isUnstampedVersion(version as string) &&
    oneOf(PLATFORMS, platform) &&
    isRealDay(day) &&
    typeof sampleRate === "number" &&
    sampleRate >= MIN_SAMPLE_RATE &&
    sampleRate <= 1;
  if (!valid) return null;
  const session = matches(SESSION_PATTERN, raw["session"]) ? raw["session"] : NO_SESSION;
  const seq = session !== NO_SESSION && isSeq(raw["seq"]) ? raw["seq"] : NO_SEQ;
  const premadeAudioDetail = name === "fallback" && detail.startsWith(PREMADE_AUDIO_DETAIL_PREFIX); // Slice 622
  return { name, book, language, source, hasRecording, version, platform, day, sampleRate, detail, session, seq, count: rule.counts ? countOrNone(raw["count"]) : NO_COUNT, deviceCount: keepsDeviceCount(rule, detail) ? countOrNone(raw["deviceCount"]) : NO_COUNT, textVersion: premadeAudioDetail ? countOrNone(raw["textVersion"]) : NO_COUNT, packVersion: premadeAudioDetail ? countOrNone(raw["packVersion"]) : NO_COUNT, missedPosition: premadeAudioDetail ? countOrNone(raw["missedPosition"]) : NO_COUNT, seconds: rule.seconds ? secondsOrNone(raw["seconds"]) : NO_COUNT, ...contextOf(raw),
    storeCall: storeCallOf(raw, name, detail), ownedUnread: name === PURCHASE_EVENT && raw["ownedUnread"] === true }; // Slice 754 part E
}

/** Slice 458: true when the Worker's own `store` count is well formed: a closed detail, the source that detail demands (a book kind names a shelf book, a subscription kind a plan or none) and a book that matches its source. */
export function isStoreCount(event: Pick<UsageEvent, "name" | "detail" | "source" | "book">): boolean {
  const rule = ruleFor(event.name);
  if (rule === null || rule.serverOnly !== true || !rule.detail(event.detail) || !oneOf(rule.sources, event.source) || !bookMatchesSource(event.book, event.source)) return false;
  return oneOf(STORE_BOOK_KINDS, event.detail.split(STORE_SEPARATOR)[1]) ? event.source === storeSource(event.detail) : event.source !== SHELF_SOURCE;
}

/** Slice 351: the who-and-when fields of a count, each on its closed list or whole-number range, else "none" / -1 (never drops the event). */
function contextOf(raw: Record<string, unknown>): Pick<UsageEvent, "uiLang" | "installAge" | "launchNo" | "listenNo" | "planState" | "installCampaign" | "sinceLaunch" | "screen"> {
  const since = raw["sinceLaunch"];
  return {
    screen: oneOf(SCREENS, raw["screen"]) ? raw["screen"] : NO_SCREEN, // Slice 352: blob20
    uiLang: oneOf(READING_LANGUAGES, raw["uiLang"]) ? raw["uiLang"] : NO_CONTEXT_FIELD,
    installAge: oneOf(INSTALL_AGES, raw["installAge"]) || oneOf(OLD_INSTALL_AGES, raw["installAge"]) ? (raw["installAge"] as string) : NO_CONTEXT_FIELD,
    launchNo: oneOf(LAUNCH_NUMBERS, raw["launchNo"]) || oneOf(OLD_LAUNCH_NUMBERS, raw["launchNo"]) ? (raw["launchNo"] as string) : NO_CONTEXT_FIELD,
    listenNo: oneOf(LISTEN_NUMBERS, raw["listenNo"]) ? raw["listenNo"] : NO_CONTEXT_FIELD,
    planState: oneOf(PLAN_STATES, raw["planState"]) ? raw["planState"] : NO_CONTEXT_FIELD,
    installCampaign: raw["installCampaign"] === undefined || raw["installCampaign"] === null ? NO_CONTEXT_FIELD : installCampaignOf(raw["installCampaign"]), // Slice 756: an older build or a platform with no source sends none
    sinceLaunch: Number.isInteger(since) && (since as number) >= 0 && (since as number) <= MAX_SINCE_LAUNCH ? (since as number) : NO_COUNT,
  };
}

/** Slice 721: true when the row keeps the count's `deviceCount`: a store code on the details that carry one, else the device count of a `counts` event. */
function keepsDeviceCount(rule: EventRule, detail: string): boolean {
  return rule.storeCodeOn !== undefined ? rule.storeCodeOn(detail) : rule.counts === true && rule.deviceCount !== false;
}

/** A count's optional number, 0 to a million, else -1: a malformed one is dropped from the row, never the event. */
function countOrNone(value: unknown): number {
  return Number.isInteger(value) && (value as number) >= 0 && (value as number) <= MAX_COUNT ? (value as number) : NO_COUNT;
}

/** A count's played seconds, 0 to a day, else -1: a malformed one is dropped from the row, never the event. */
function secondsOrNone(value: unknown): number {
  return Number.isInteger(value) && (value as number) >= 0 && (value as number) <= MAX_SECONDS ? (value as number) : NO_COUNT;
}

function isSeq(value: unknown): value is number {
  return Number.isInteger(value) && (value as number) >= 0 && (value as number) <= MAX_SEQ;
}
