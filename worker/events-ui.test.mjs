// Run: node --test worker/events-ui.test.mjs (Slice 352: screens, taps, settings, read origins and the screen on every row).
import test from "node:test";
import assert from "node:assert/strict";

import { CONTROLS, READ_ORIGINS, SCREENS, SCREEN_ACTIONS, SETTINGS, handleEvents, parseEvent, toDataPoint } from "./events.ts";

const BOOK = "0123456789abcdef0123456789abcdef";
const base = {
  name: "screen",
  book: "none",
  language: "und",
  source: "none",
  hasRecording: false,
  version: "1.42.0",
  platform: "android",
  day: "2026-11-12",
  sampleRate: 1,
};
const ui = (name, detail, extra = {}) => ({ ...base, name, detail, ...extra });
const shelf = { ...base, book: BOOK, source: "shelf", language: "en" };

const post = (body) => new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", body: JSON.stringify(body) });
const on = async () => true;

test("every screen with every action is accepted, and the detail is kept", () => {
  for (const screen of SCREENS) for (const action of SCREEN_ACTIONS) assert.equal(parseEvent(ui("screen", `${screen}:${action}`))?.detail, `${screen}:${action}`);
});

test("how a Sonos link ended is accepted on the Sonos link screen (Slice 766)", () => {
  for (const detail of ["sonos_link:result_returned", "sonos_link:result_failed", "sonos_link:result_cancelled", "sonos_link:callback_opened", "sonos_link:callback_failed"]) {
    assert.equal(parseEvent(ui("screen", detail))?.detail, detail, detail);
  }
});

test("the Plus rule's counts on the Sonos link screen are accepted (Slice 771 part C)", () => {
  for (const action of ["plus_offered", "plus_opened", "plus_taken", "plus_left", "store_not_reached", "plus_refused", "reconnect_shown"]) {
    assert.equal(parseEvent(ui("screen", `sonos_link:${action}`))?.detail, `sonos_link:${action}`, action);
  }
  assert.equal(parseEvent(ui("screen", "sonos_link:plus_offer")), null);
});

test("the start of the return to Sonos after the gate, sonos_link:handback, is accepted and kept with its platform and version (Slice 766 item 7)", () => {
  for (const platform of ["android", "ios"]) {
    const event = parseEvent(ui("screen", "sonos_link:handback", { platform, version: "1.151.0" }));
    assert.equal(event?.detail, "sonos_link:handback");
    assert.equal(event?.platform, platform);
    assert.equal(event?.version, "1.151.0");
  }
  assert.equal(parseEvent(ui("screen", "sonos_link:hand_back")), null);
});

test("every screen with every control is accepted as a tap", () => {
  for (const screen of SCREENS) for (const control of CONTROLS) assert.equal(parseEvent(ui("tap", `${screen}:${control}`))?.name, "tap");
});

test("a screen or tap with an unknown screen, action or control, a missing half or free text is dropped", () => {
  const bad = ["", "shelf", "shelf:", ":shown", "nowhere:shown", "shelf:typed text", "shelf:shown:extra", "My Book:shown", "Shelf:shown", "intro_9:next"];
  for (const detail of bad) assert.equal(parseEvent(ui("screen", detail)), null, detail);
  for (const detail of ["shelf:shown", "shelf:next_book", "reading:Play", "reading:play:now"]) assert.equal(parseEvent(ui("tap", detail)), null, detail);
  assert.equal(parseEvent(ui("tap", undefined)), null);
});

test("screen, tap and setting counts are about no book: a shelf or own book is refused", () => {
  assert.equal(parseEvent({ ...shelf, name: "tap", detail: "shelf:book" }), null);
  assert.equal(parseEvent({ ...shelf, name: "screen", detail: "shelf:shown", source: "own", book: "own" }), null);
});

test("a setting change takes only the values of its own setting", () => {
  const good = ["usage_counts:on", "usage_counts:off", "animal_sounds:off", "reading_speed:slow", "reading_speed:fast", "reading_mode:picture_text", "app_language:fa", "app_language:nb", "music_mode:play_next", "music_own:removed", "playlist_lock_screen:off"];
  for (const detail of good) assert.equal(parseEvent(ui("setting_changed", detail))?.detail, detail, detail);
  const bad = ["usage_counts:maybe", "reading_speed:1.2", "reading_speed:on", "reading_mode:fast", "app_language:xx", "app_language:Persian", "music_mode:on", "music_own:My song.mp3", "music_repeat_track:off", "volume:on", "usage_counts", "__proto__:on", "constructor:on", ""];
  for (const detail of bad) assert.equal(parseEvent(ui("setting_changed", detail)), null, detail);
  assert.deepEqual(
    [...SETTINGS],
    [
      "usage_counts", "animal_sounds", "reading_speed", "reading_mode", "app_language",
      "new_books_notification", "music_choice", "music_mode", "music_track", "music_repeat_track", "music_playlist", "music_own", "playlist_lock_screen",
    ],
  );
});

test("every event that carries a language takes Hindi (Slice 664 part G)", () => {
  const opened = { ...shelf, name: "read_started", language: "hi", uiLang: "hi" };
  assert.equal(parseEvent(opened)?.language, "hi");
  assert.equal(parseEvent(opened)?.uiLang, "hi");
  assert.equal(parseEvent(ui("setting_changed", "app_language:hi"))?.detail, "app_language:hi");
  assert.equal(parseEvent({ ...base, name: "reading_language_changed", language: "hi", detail: "en" })?.language, "hi");
  assert.equal(parseEvent({ ...base, name: "reading_language_changed", language: "en", detail: "hi" })?.detail, "hi");
});

test("app_backgrounded and app_resumed carry a screen or none, nothing else", () => {
  for (const name of ["app_backgrounded", "app_resumed"]) {
    assert.equal(parseEvent(ui(name, "reading"))?.detail, "reading");
    assert.equal(parseEvent(ui(name, "none"))?.detail, "none");
    assert.equal(parseEvent(ui(name, "shelf:shown")), null);
    assert.equal(parseEvent(ui(name, "a book title")), null);
  }
});

test("lock_closed carries one of four details about no book, nothing else (Slice 774 A5)", () => {
  for (const detail of ["tap", "after_buying", "background", "story"]) assert.equal(parseEvent(ui("lock_closed", detail))?.detail, detail, detail);
  for (const bad of ["", "timer", "tap:1", "Tap", "30"]) assert.equal(parseEvent(ui("lock_closed", bad)), null, bad);
});

test("the gate's three counts carry one of six origins about no book, never an answer (Slice 774 B4)", () => {
  for (const name of ["gate_passed", "gate_wrong_answer", "gate_left"]) {
    for (const origin of ["lock", "store_tab", "settings_tab", "playlists_tab", "preview_end", "other"]) assert.equal(parseEvent(ui(name, origin))?.detail, origin, `${name} ${origin}`);
    for (const bad of ["", undefined, "84", "lock:84", "fourteen times six", "Lock", "shelf"]) assert.equal(parseEvent(ui(name, bad)), null, `${name} ${bad}`);
    assert.equal(parseEvent({ ...shelf, name, detail: "lock" }), null, `${name} about a book`);
    const point = JSON.stringify(toDataPoint(parseEvent(ui(name, "lock", { answer: "84", typed: "84", count: 84, seconds: 84 }))));
    assert.ok(!point.includes("84"), `${name} keeps nothing typed: ${point}`);
  }
});

test("the lock's counts say which way was used, from closed words, and an older app's origin alone still counts (Slice 826 D6)", () => {
  const methods = ["face", "passcode", "sum", "phone_code"];
  for (const name of ["gate_passed", "gate_wrong_answer"]) {
    for (const method of methods) assert.equal(parseEvent(ui(name, `lock:${method}`))?.detail, `lock:${method}`, `${name} ${method}`);
    for (const bad of ["passcode", "lock:1357", "lock:passcode:1357", "lock:finger", "shelf:sum", "lock:"]) assert.equal(parseEvent(ui(name, bad)), null, `${name} ${bad}`);
  }
  assert.equal(parseEvent(ui("gate_left", "lock:sum")), null, "leaving has no method");
  for (const next of ["retry", "passcode", "sum", "phone_code", "left"]) assert.equal(parseEvent(ui("gate_face_failed", next))?.detail, next, next);
  for (const bad of ["", "face", "1357", "retry:lock"]) assert.equal(parseEvent(ui("gate_face_failed", bad)), null, `face failed ${bad}`);
  for (const end of ["phone_code", "sum", "cancelled"]) assert.equal(parseEvent(ui("passcode_forgot", end))?.detail, end, end);
  for (const bad of ["", "face", "1357", "reset"]) assert.equal(parseEvent(ui("passcode_forgot", bad)), null, `forgot ${bad}`);
  for (const [name, detail] of [["gate_face_failed", "retry"], ["passcode_forgot", "sum"]]) {
    assert.equal(parseEvent({ ...shelf, name, detail }), null, `${name} about a book`);
    assert.ok(!JSON.stringify(toDataPoint(parseEvent(ui(name, detail, { passcode: "1357", typed: "1357", count: 1357 })))).includes("1357"), `${name} keeps nothing typed`);
  }
});

test("the choose-your-ways counts carry closed words about no book, and nothing typed (Slice 826 E4)", () => {
  for (const detail of ["face-passcode-sum:face:settings", "sum:sum:settings", "passcode-sum:sum:update", "face-sum:face:setup", "face:face:settings"]) {
    assert.equal(parseEvent(ui("lock_method_set", detail))?.detail, detail, detail);
  }
  for (const bad of ["", "face:face", "sum:face:settings", "face-passcode-sum:sum:home", "sum-face:sum:settings", "none:sum:settings", "1357:sum:settings", "face-sum:passcode:settings", "sum:sum:settings:1"]) {
    assert.equal(parseEvent(ui("lock_method_set", bad)), null, `method ${bad}`);
  }
  for (const where of ["settings", "setup", "update"]) {
    for (const end of ["shown", "continue", "left"]) assert.equal(parseEvent(ui("lock_ways_page", `${where}:${end}`))?.detail, `${where}:${end}`, `${where} ${end}`);
  }
  for (const bad of ["", "settings", "settings:done", "home:shown", "shown:settings", "settings:shown:1"]) assert.equal(parseEvent(ui("lock_ways_page", bad)), null, `page ${bad}`);
  assert.equal(parseEvent(ui("settings_row", "grown_up_lock"))?.detail, "grown_up_lock");
  for (const bad of ["", "language", "Grown_up_lock", "grown_up_lock:1"]) assert.equal(parseEvent(ui("settings_row", bad)), null, `row ${bad}`);
  assert.equal(parseEvent(ui("tap", "grown_up_lock:toggle"))?.detail, "grown_up_lock:toggle", "the new screen is a closed screen name");
  for (const [name, detail] of [["lock_method_set", "sum:sum:settings"], ["lock_ways_page", "settings:shown"], ["settings_row", "grown_up_lock"]]) {
    assert.equal(parseEvent({ ...shelf, name, detail }), null, `${name} about a book`);
    assert.ok(!JSON.stringify(toDataPoint(parseEvent(ui(name, detail, { passcode: "1357", typed: "1357", count: 1357 })))).includes("1357"), `${name} keeps nothing typed`);
  }
});

test("book_opened and read_started carry a read origin, an older build's empty detail still works", () => {
  for (const name of ["book_opened", "read_started"]) {
    for (const origin of READ_ORIGINS) assert.equal(parseEvent({ ...shelf, name, detail: origin })?.detail, origin);
    assert.equal(parseEvent({ ...shelf, name })?.detail, "");
    assert.equal(parseEvent({ ...shelf, name, detail: "home" }), null);
    assert.equal(parseEvent({ ...shelf, name, detail: "shelf:book" }), null);
  }
  assert.deepEqual([...READ_ORIGINS], ["wizard", "shelf", "corner", "resume", "next_book"]);
});

test("the screen is stored as blob20 on every row; a bad or missing one is none and keeps the event", async () => {
  const env = { points: [], DINO_USAGE: { writeDataPoint: (point) => env.points.push(point) } };
  const events = [ui("tap", "reading:play", { screen: "reading" }), ui("tap", "reading:play", { screen: "Reading" }), ui("tap", "reading:play"), { ...shelf, name: "book_opened", detail: "shelf", screen: "shelf" }];
  assert.equal((await handleEvents(post({ events }), env, on)).status, 204);
  assert.deepEqual(env.points.map((p) => p.blobs[19]), ["reading", "none", "none", "shelf"]);
  assert.ok(env.points.every((p) => p.blobs.length === 20));
  assert.equal(env.points[0].blobs[8], "reading:play");
});

test("a speaker row has no screen", () => {
  const point = toDataPoint(parseEvent({ ...shelf, name: "book_opened" }));
  assert.equal(point.blobs[19], "none");
});

test("reorder mode counts take their closed detail and are about no book (Slice 604)", () => {
  for (const detail of ["1_5", "6_12", "13_25", "26_plus"]) assert.equal(parseEvent(ui("reorder_entered", detail))?.detail, detail, detail);
  for (const detail of ["moved", "unchanged"]) assert.equal(parseEvent(ui("reorder_left", detail))?.detail, detail, detail);
  for (const name of ["reorder_moved", "reorder_slow", "reorder_cover_restored"]) assert.equal(parseEvent(ui(name, ""))?.name, name);
  for (const bad of ["", "0", "1-5", "27", "a book title", "moved"]) assert.equal(parseEvent(ui("reorder_entered", bad)), null, bad);
  for (const bad of ["", "3", "moved:1", "left"]) assert.equal(parseEvent(ui("reorder_left", bad)), null, bad);
  for (const name of ["reorder_moved", "reorder_slow", "reorder_cover_restored"]) assert.equal(parseEvent(ui(name, "extra")), null, name);
  for (const name of ["reorder_entered", "reorder_moved", "reorder_left", "reorder_slow", "reorder_cover_restored"]) assert.equal(parseEvent({ ...shelf, name, detail: name === "reorder_left" ? "moved" : "" }), null, name);
});

test("the book page and the free preview counts are about a store book and take a closed detail (Slice 648 E5)", () => {
  for (const name of ["book_page_opened", "preview_started", "preview_finished"]) {
    assert.equal(parseEvent({ ...shelf, name, detail: "" })?.name, name, name);
    assert.equal(parseEvent({ ...shelf, name, detail: "extra" }), null, `${name} takes no detail`);
    assert.equal(parseEvent(ui(name, "")), null, `${name} names a book`);
  }
  // Slice 775: the end sheet's two choices; the older apps' three stay accepted
  for (const detail of ["back_to_books", "for_grown_ups", "buy", "dino_plus", "back"]) assert.equal(parseEvent({ ...shelf, name: "preview_end_choice", detail })?.detail, detail, detail);
  for (const bad of ["backToBooks", "for_grownups", "grown_ups"]) assert.equal(parseEvent({ ...shelf, name: "preview_end_choice", detail: bad }), null, bad);
  for (const bad of ["", "Buy", "buy:1", "close", "a book title"]) assert.equal(parseEvent({ ...shelf, name: "preview_end_choice", detail: bad }), null, bad);
  assert.equal(parseEvent(ui("preview_end_choice", "buy")), null, "about a book");
});

test("dino_plus_opened names the book only from its page or its preview's end, and may name none as older apps do (Slice 793)", () => {
  for (const detail of ["book_page", "preview_end"]) {
    const kept = parseEvent({ ...shelf, name: "dino_plus_opened", detail });
    assert.deepEqual([kept?.book, kept?.source, kept?.detail], [shelf.book, "shelf", detail]);
    assert.equal(parseEvent({ ...shelf, name: "dino_plus_opened", detail, book: "none" }), null, `${detail}: a shelf count without a book`);
  }
  for (const detail of ["member_badge", "store_home", "plans_link"]) assert.equal(parseEvent({ ...shelf, name: "dino_plus_opened", detail }), null, detail);
});

test("dino_plus_opened and filter_applied take a closed detail and a count about no book (Slice 648 E5)", () => {
  for (const detail of ["book_page", "preview_end", "member_badge", "store_home", "plans_link"]) assert.equal(parseEvent(ui("dino_plus_opened", detail))?.detail, detail, detail);
  for (const bad of ["", "somewhere", "book_page:1"]) assert.equal(parseEvent(ui("dino_plus_opened", bad)), null, bad);
  for (const detail of ["new", "kids_favourite", "popular", "bedtime", "animals", "funny", "fairy_tales", "short_reads", "free", "not_on_shelf", "age_3_5", "age_0_18"]) assert.equal(parseEvent(ui("filter_applied", detail))?.detail, detail, detail);
  for (const bad of ["", "Kids' favourite", "KidsFavourite", "age_3", "age_3_19", "age_03_5", "age_3_5_7", "3-5", "a book title"]) assert.equal(parseEvent(ui("filter_applied", bad)), null, bad);
  assert.equal(parseEvent({ ...shelf, name: "filter_applied", detail: "free" }), null, "filter_applied names no book");
});

test("dino_plus_plan and dino_plus_left take the plan as a closed detail and name no book (Slice 777)", () => {
  for (const name of ["dino_plus_plan", "dino_plus_left"]) {
    for (const detail of ["yearly", "monthly"]) assert.equal(parseEvent(ui(name, detail))?.detail, detail, `${name} ${detail}`);
    for (const bad of ["", "weekly", "Yearly", "yearly:1", "a book title"]) assert.equal(parseEvent(ui(name, bad)), null, `${name} ${bad}`);
    assert.equal(parseEvent({ ...shelf, name, detail: "yearly" }), null, `${name} names no book`);
    assert.equal(parseEvent({ ...ui(name, "yearly"), version: "99.0.0" }), null, `${name} from a test build`);
  }
});

test("trial_reminder takes its five details, names no book and is never written by a test build (Slice 777 part B)", () => {
  for (const detail of ["set", "not_allowed", "shown", "opened", "cancelled"]) assert.equal(parseEvent(ui("trial_reminder", detail))?.detail, detail, detail);
  for (const bad of ["", "Set", "sent", "set:1", "not-allowed", "a book title"]) assert.equal(parseEvent(ui("trial_reminder", bad)), null, bad);
  assert.equal(parseEvent({ ...shelf, name: "trial_reminder", detail: "set" }), null, "trial_reminder names no book");
  assert.equal(parseEvent({ ...ui("trial_reminder", "set"), version: "99.0.0" }), null, "from a test build");
  assert.equal(parseEvent({ ...ui("trial_reminder", "set"), version: "1.0.0" }), null, "from an unstamped build");
});

test("the passcode counts take closed details, name no book and are never written by a test build (Slice 826 part B)", () => {
  for (const detail of ["setup", "update", "settings", "lock"]) assert.equal(parseEvent(ui("passcode_shown", detail))?.detail, detail, detail);
  for (const bad of ["", "Setup", "made", "setup:1"]) assert.equal(parseEvent(ui("passcode_shown", bad)), null, `shown ${bad}`);
  for (const how of ["made", "skipped", "changed", "reset", "left"]) for (const where of ["setup", "update", "settings", "lock"]) assert.equal(parseEvent(ui("passcode_set", `${how}:${where}`))?.detail, `${how}:${where}`, `${how}:${where}`);
  for (const bad of ["", "made", "made:home", "done:setup", "made:setup:1", "1234:setup"]) assert.equal(parseEvent(ui("passcode_set", bad)), null, `set ${bad}`);
  assert.ok(parseEvent(ui("passcode_wait", "")), "wait has no detail");
  assert.equal(parseEvent(ui("passcode_wait", "5")), null, "wait takes no count of tries");
  for (const [name, detail] of [["passcode_shown", "setup"], ["passcode_set", "made:setup"], ["passcode_wait", ""]]) {
    assert.equal(parseEvent({ ...shelf, name, detail }), null, `${name} names no book`);
    assert.equal(parseEvent({ ...ui(name, detail), version: "99.0.0" }), null, `${name} from a test build`);
  }
});

test("the store redesign's counts are never written by a test or dev build (Slice 648 E5)", () => {
  for (const [name, detail, extra] of [["book_page_opened", "", shelf], ["dino_plus_opened", "book_page", {}], ["filter_applied", "free", {}]]) {
    assert.equal(parseEvent({ ...ui(name, detail), ...extra, version: "99.0.0" }), null, `${name} from a test build`);
    assert.equal(parseEvent({ ...ui(name, detail), ...extra, version: "1.0.0" }), null, `${name} from an unstamped build`);
  }
});
