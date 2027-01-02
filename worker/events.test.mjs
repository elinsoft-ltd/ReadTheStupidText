// Run: node --test worker/events.test.mjs (node 22.18+/24 strip the types of events.ts).
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

import { FALLBACK_AREAS, FALLBACK_REASONS, LISTEN_NUMBERS, PLAN_STATES, isUnstampedVersion, MAX_EVENTS_PER_REQUEST, handleEvents, handleRtstEvents, isEventsPath, parseEvent, parseRtstEvent, toDataPoint, toRtstDataPoint } from "./events.ts";
import { PREVIEW_STARTED_FROM, STORE_CALL_NETWORKS, STORE_CALL_SITES, STORE_CALL_SOURCES } from "./events/lists.ts";
import { runRollup } from "./stats-rollup.ts";

const BOOK = "0123456789abcdef0123456789abcdef";
const shelfEvent = {
  name: "book_opened",
  book: BOOK,
  language: "en",
  source: "shelf",
  hasRecording: false,
  version: "1.42.0",
  platform: "android",
  day: "2026-10-25",
  sampleRate: 0.5,
};
const ownEvent = { ...shelfEvent, name: "book_finished", book: "own", source: "own", hasRecording: true };

const post = (body, headers = {}) =>
  new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", headers, body: typeof body === "string" ? body : JSON.stringify(body) });

function recorder() {
  const points = [];
  return { points, DINO_USAGE: { writeDataPoint: (point) => points.push(point) } };
}

const on = async () => true;
const off = async () => false;

// Slice 756: where an install came from.
const installEvent = { ...shelfEvent, name: "install_source", book: "none", source: "none", language: "und" };

test("install_source keeps a campaign name or a fixed word, and anything else becomes other", () => {
  for (const known of ["tiktok-parents-en-2701", "test-install-en-2701", "fb-mums-en-2701-2", "google-ads", "apple-ads", "organic", "other", "unavailable"]) {
    assert.equal(parseEvent({ ...installEvent, detail: known }).detail, known);
  }
  for (const odd of ["utm_source=x&gclid=abc", "Tiktok-parents-en-2701", `${"a".repeat(60)}-b-en-2701`, "", "none", 7, undefined]) {
    assert.equal(parseEvent({ ...installEvent, detail: odd }).detail, "other", String(odd));
  }
  assert.equal(parseEvent({ ...installEvent, book: BOOK, source: "shelf", detail: "organic" }), null);
});

test("installCampaign is checked on every count, and a build without it keeps working", () => {
  assert.equal(parseEvent(shelfEvent).installCampaign, "none");
  assert.equal(parseEvent({ ...shelfEvent, installCampaign: "tiktok-parents-en-2701" }).installCampaign, "tiktok-parents-en-2701");
  assert.equal(parseEvent({ ...shelfEvent, installCampaign: "organic" }).installCampaign, "organic");
  assert.equal(parseEvent({ ...shelfEvent, installCampaign: "gclid=secret" }).installCampaign, "other");
  assert.equal(parseEvent({ ...shelfEvent, installCampaign: 5 }).installCampaign, "other");
});

test("installCampaign has no column in Analytics Engine", () => {
  const without = toDataPoint(parseEvent(shelfEvent));
  assert.deepEqual(toDataPoint(parseEvent({ ...shelfEvent, installCampaign: "tiktok-parents-en-2701" })), without);
});

test("a batch of valid counts is written, one data point each, and answered with 204", async () => {
  const env = recorder();
  const response = await handleEvents(post({ schemaVersion: 1, events: [shelfEvent, ownEvent] }), env, on);
  assert.equal(response.status, 204);
  assert.equal(env.points.length, 2);
  assert.deepEqual(env.points[0], {
    indexes: ["book_opened"],
    blobs: ["book_opened", BOOK, "en", "shelf", "no", "1.42.0", "android", "2026-10-25", "", "none", "", "", "", "", "", "", "none", "none", "none", "none"],
    doubles: [2, -1, -1, -1, -1, -1, 0, 0],
  });
  assert.equal(env.points[1].blobs[4], "yes");
});

test("with telemetry off nothing is written, and the answer is the same", async () => {
  const env = recorder();
  const response = await handleEvents(post({ events: [shelfEvent] }), env, off);
  assert.equal(response.status, 204);
  assert.equal(env.points.length, 0);
});

test("a missing dataset binding is a 503 only when telemetry is on", async () => {
  assert.equal((await handleEvents(post({ events: [shelfEvent] }), {}, on)).status, 503);
  assert.equal((await handleEvents(post({ events: [shelfEvent] }), {}, off)).status, 204);
});

test("an unreadable config is a 503, not a silent drop", async () => {
  const broken = async () => {
    throw new Error("r2 down");
  };
  assert.equal((await handleEvents(post({ events: [shelfEvent] }), recorder(), broken)).status, 503);
});

test("invalid counts are dropped one by one and unknown fields never reach the dataset", async () => {
  const env = recorder();
  const extra = { ...shelfEvent, title: "My secret story", deviceId: "abc" };
  const bad = [
    { ...shelfEvent, name: "book_deleted" },
    { ...shelfEvent, book: "My Book" },
    { ...shelfEvent, source: "own" },
    { ...ownEvent, book: BOOK },
    { ...shelfEvent, language: "english please" },
    { ...shelfEvent, hasRecording: "yes" },
    { ...shelfEvent, version: "1.x" },
    { ...shelfEvent, platform: "tv" },
    { ...shelfEvent, day: "2026-02-30" },
    { ...shelfEvent, day: "2026-10-25T10:00:00Z" },
    { ...shelfEvent, sampleRate: 0 },
    { ...shelfEvent, sampleRate: 1.5 },
    { ...shelfEvent, sampleRate: undefined },
    "text",
    null,
  ];
  const response = await handleEvents(post({ events: [...bad, extra] }), env, on);
  assert.equal(response.status, 204);
  assert.equal(env.points.length, 1);
  assert.equal(env.points[0].blobs.length, 20);
  assert.ok(!JSON.stringify(env.points[0]).includes("secret"));
});

test("more than the cap in one request is refused whole", async () => {
  const env = recorder();
  const events = Array.from({ length: MAX_EVENTS_PER_REQUEST + 1 }, () => shelfEvent);
  assert.equal((await handleEvents(post({ events }), env, on)).status, 413);
  assert.equal(env.points.length, 0);
  const atCap = Array.from({ length: MAX_EVENTS_PER_REQUEST }, () => shelfEvent);
  assert.equal((await handleEvents(post({ events: atCap }), env, on)).status, 204);
  assert.equal(env.points.length, MAX_EVENTS_PER_REQUEST);
});

test("a body that is not a batch is a 400, and an oversized body a 413", async () => {
  for (const body of ["{not json", "[]", "null", JSON.stringify({ events: "no" }), JSON.stringify({})]) {
    assert.equal((await handleEvents(post(body), recorder(), on)).status, 400);
  }
  const huge = JSON.stringify({ events: [], pad: "x".repeat(40 * 1024) });
  assert.equal((await handleEvents(post(huge), recorder(), on)).status, 413);
  assert.equal((await handleEvents(post("{}", { "Content-Length": "999999" }), recorder(), on)).status, 413);
});

test("an oversized body without a Content-Length is cut off by the byte cap", async () => {
  const pad = "é".repeat(20 * 1024); // 20 K characters, 40 KB as UTF-8
  const chunked = new Request("https://dinoreader.sirous.uk/api/events", {
    method: "POST",
    body: new ReadableStream({ start(c) { c.enqueue(new TextEncoder().encode(JSON.stringify({ events: [], pad }))); c.close(); } }),
    duplex: "half",
  });
  assert.equal((await handleEvents(chunked, recorder(), on)).status, 413);
});

test("with telemetry off or no binding the body is never read", async () => {
  const unread = () => new Request("https://dinoreader.sirous.uk/api/events", { method: "POST", body: "{not json" });
  assert.equal((await handleEvents(unread(), recorder(), off)).status, 204);
  assert.equal((await handleEvents(unread(), {}, on)).status, 503);
});

test("only POST is answered", async () => {
  const response = await handleEvents(new Request("https://dinoreader.sirous.uk/api/events"), recorder(), on);
  assert.equal(response.status, 405);
  assert.equal(response.headers.get("Allow"), "POST");
});

test("the path check and the parser agree on the shapes they accept", () => {
  assert.ok(isEventsPath("/api/events"));
  assert.ok(!isEventsPath("/api/events/"));
  assert.deepEqual(parseEvent(shelfEvent), { ...shelfEvent, installCampaign: "none", detail: "", session: "", seq: -1, count: -1, deviceCount: -1, textVersion: -1, packVersion: -1, missedPosition: -1, seconds: -1, uiLang: "none", installAge: "none", launchNo: "none", listenNo: "none", planState: "none", sinceLaunch: -1, screen: "none", storeCall: null, ownedUnread: false });
  assert.equal(parseEvent({ ...shelfEvent, language: "pt-BR" })?.language, "pt-BR");
  assert.equal(toDataPoint(shelfEvent).indexes.length, 1);
});

const noBook = { ...shelfEvent, book: "none", source: "none" };
const valid134 = [
  { ...shelfEvent, name: "store_download", detail: "age+author" },
  { ...ownEvent, name: "own_book_added", detail: "pdf", hasRecording: false },
  { ...shelfEvent, name: "recording_made", detail: "2-5" },
  { ...ownEvent, name: "recording_made", detail: "11+" },
  { ...noBook, name: "reading_language_changed", language: "nb", detail: "en" },
  { ...noBook, name: "app_opened" },
];

test("each Slice 134 event is accepted with its own detail and carries it as the last blob", async () => {
  const env = recorder();
  assert.equal((await handleEvents(post({ events: valid134 }), env, on)).status, 204);
  assert.equal(env.points.length, valid134.length);
  assert.deepEqual(env.points.map((p) => p.blobs[8]), ["age+author", "pdf", "2-5", "11+", "en", ""]);
  assert.equal(env.points[4].blobs[1], "none");
  assert.equal(env.points[4].blobs[2], "nb");
});

test("a Slice 134 event with a wrong detail, source or book is dropped, and free text never gets through", () => {
  const bad = [
    { ...shelfEvent, name: "store_download", detail: "Dinosaurs" },
    { ...shelfEvent, name: "store_download" },
    { ...ownEvent, name: "store_download", detail: "none" },
    { ...shelfEvent, name: "own_book_added", detail: "photo" },
    { ...ownEvent, name: "own_book_added", detail: "My diary" },
    { ...ownEvent, name: "own_book_added", detail: "pdf:7" },
    { ...ownEvent, name: "own_book_added", detail: "My diary:2-5" },
    { ...ownEvent, name: "own_book_added", detail: "pdf:2-5:x" },
    { ...ownEvent, name: "own_book_added", detail: "pdf:" },
    { ...ownEvent, name: "own_book_added", detail: ":2-5" },
    { ...ownEvent, name: "own_book_added", detail: "pdf:1-5" },
    { ...ownEvent, name: "own_book_added", detail: "mixed:" },
    { ...shelfEvent, name: "recording_made", detail: "7" },
    { ...noBook, name: "reading_language_changed", detail: "english please" },
    { ...noBook, name: "reading_language_changed", detail: "xyz" },
    { ...noBook, name: "reading_language_changed" },
    { ...noBook, name: "app_opened", detail: "extra" },
    { ...shelfEvent, detail: "age" },
    { ...shelfEvent, name: "constructor" },
    { ...shelfEvent, name: "__proto__" },
  ];
  for (const event of bad) assert.equal(parseEvent(event), null, JSON.stringify(event));
});

test("an older client's reader events, which have no detail, are still taken", () => {
  assert.equal(parseEvent(ownEvent)?.detail, "");
});

test("a preview's start says where it began, and an older app's start without it still counts (Slice 775)", () => {
  assert.deepEqual([...PREVIEW_STARTED_FROM], ["shelf", "book_page"]);
  const started = { ...shelfEvent, name: "preview_started" };
  for (const detail of ["", ...PREVIEW_STARTED_FROM]) assert.equal(parseEvent({ ...started, detail })?.detail, detail, detail);
  for (const bad of ["Shelf", "store_home", "shelf:1", "a book title", 1]) assert.equal(parseEvent({ ...started, detail: bad }), null, String(bad));
});

test("a count from an unstamped desk build (version 1.0) is dropped for both apps (Slice 167)", () => {
  for (const version of ["1.0", "1.0.0", "1.0.0.0", "0.0.0", "0.0.0.0"]) {
    assert.equal(parseEvent({ ...shelfEvent, version }), null, version);
    assert.equal(parseRtstEvent({ ...readStarted, version }), null, version);
  }
  assert.notEqual(parseEvent({ ...shelfEvent, version: "1.0.1" }), null);
  assert.equal(parseRtstEvent({ ...readStarted, version: "1.0" }), null);
  assert.notEqual(parseRtstEvent({ ...readStarted, version: "1.0.1" }), null);
});

test("any version below 1.0 (major part 0) is dropped for both apps (Slice 219)", () => {
  for (const version of ["0.1.1", "0.9", "0.0.1", "0.67.1.2"]) {
    assert.equal(parseEvent({ ...shelfEvent, version }), null, version);
    assert.equal(parseRtstEvent({ ...readStarted, version }), null, version);
  }
  assert.notEqual(parseEvent({ ...shelfEvent, version: "10.1.0" }), null);
  assert.notEqual(parseRtstEvent({ ...readStarted, version: "10.0.1" }), null);
  for (const version of ["00.5", "000.1", "000000.1.2"]) {
    assert.equal(parseEvent({ ...shelfEvent, version }), null, version);
    assert.equal(parseRtstEvent({ ...readStarted, version }), null, version);
  }
  assert.notEqual(parseEvent({ ...shelfEvent, version: "01.0.1" }), null);
  assert.notEqual(parseRtstEvent({ ...readStarted, version: "999999.1" }), null);
  for (const version of ["1234567.1", "-1.2", "0x1.2"]) {
    assert.equal(parseEvent({ ...shelfEvent, version }), null, version);
    assert.equal(parseRtstEvent({ ...readStarted, version }), null, version);
  }
});

// The same case table as UsageEligibilityTests (Slice 223): both sides must reject and accept the same versions.
const UNSTAMPED_CASES = ["1.0", "1.0.0", "1.0.0.0", "0.0.0", "0.0.0.0", "0.1.1", "0.67.1.2", "00.5", "000.1", "000000.1.2", "1234567.1", "-1.2", "0x1.2", "1", "1.x", "100.x", "", " 1.0 ", " 2.0 ", "2.0\n", "٣.1", "１.0"];
const STAMPED_CASES = ["1.0.1", "1.71.1", "2.0", "10.1.0", "100.0.1", "01.0.1", "999999.1"];

test("isUnstampedVersion decides alone on the shared case table, malformed input included (Slice 223)", () => {
  for (const version of UNSTAMPED_CASES) assert.equal(isUnstampedVersion(version), true, version);
  for (const version of STAMPED_CASES) assert.equal(isUnstampedVersion(version), false, version);
  for (const version of [undefined, null, 1.5, {}]) assert.equal(isUnstampedVersion(version), true, String(version));
});

test("a 99.0.0 count from a test build is not stored or forwarded, on either route (Slice 639)", async () => {
  const testBuild = { ...shelfEvent, version: "99.0.0" };
  const real = { ...shelfEvent, version: "99.0.1" };
  for (const path of ["/api/events", "/api/events/beta"]) {
    const env = betaRecorder();
    const forwarded = [];
    const response = await handleEvents(postTo(path, { events: [testBuild, { ...testBuild, tester: true }, real] }), env, on, (written) => forwarded.push(...written));
    assert.equal(response.status, 204, path);
    const stored = [...env.production, ...env.beta];
    assert.deepEqual(stored.map((p) => p.blobs[5]), ["99.0.1"], path);
    assert.deepEqual(forwarded.map((w) => w.event.version), path === "/api/events" ? ["99.0.1"] : [], path);
  }
  assert.equal(parseRtstEvent({ ...readStarted, version: "99.0.0" }), null);
});

test("every phone event name drops a 0.x or malformed version on the shared envelope (Slice 223)", () => {
  const timing = rtst("timing", { stage: "first_audio", outcome: "done", durationBucket: "0.5-1" });
  const waitShown = rtst("wait_shown", { waitStage: "stalled", durationBucket: "2-5" });
  for (const event of [readStarted, timing, waitShown]) {
    assert.notEqual(parseRtstEvent(event), null, `${event.name} control`);
    for (const version of ["0.9.0", "0.0.0", "00.5", "1.x"]) assert.equal(parseRtstEvent({ ...event, version }), null, `${event.name} ${version}`);
  }
});

// ---- Read The Stupid Text's phone counts (Slice 137) ----------------------------------------------------------------

const rtst = (name, fields) => ({ name, version: "1.4.0", platform: "android", day: "2026-10-26", sampleRate: 0.5, ...fields });
const rtstPost = (events) =>
  new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ schemaVersion: 1, events }) });
const rtstRecorder = () => {
  const points = [];
  return { points, RTST_USAGE: { writeDataPoint: (point) => points.push(point) } };
};

const readStarted = rtst("read_started", { language: "fr", sourceLanguage: "fr", mode: "original", engine: "supertonic", voiceDefault: true, lengthBucket: "200-1000" });

test("a phone read count is written with its fields in the fixed blob order", async () => {
  const env = rtstRecorder();
  const response = await handleRtstEvents(rtstPost([readStarted]), env, on);
  assert.equal(response.status, 204);
  assert.deepEqual(env.points, [
    {
      indexes: ["read_started"],
      blobs: ["read_started", "1.4.0", "android", "2026-10-26", "fr", "fr", "original", "supertonic", "yes", "200-1000", "", "", "", "", "", "", "", "none", "", ""],
      doubles: [2, -1, -1, -1],
    },
  ]);
});

test("a Windows read count carries its source as a blob (Slice 140)", async () => {
  const env = rtstRecorder();
  const windowsRead = { ...rtst("read_started", { language: "en", mode: "translation", engine: "windows", voiceDefault: true, lengthBucket: "<200", sourceLanguage: "fr", source: "hotkey" }), platform: "windows" };
  assert.equal((await handleRtstEvents(rtstPost([windowsRead]), env, on)).status, 204);
  assert.deepEqual(env.points[0].blobs.slice(3), ["2026-10-26", "en", "fr", "translation", "windows", "yes", "<200", "", "", "", "", "hotkey", "", "", "none", "", ""]);
  assert.equal(env.points[0].blobs[2], "windows");
});

test("a timing count carries whether the head start had run, as the blob before the wait stage (Slice 139)", async () => {
  const env = rtstRecorder();
  const timing = rtst("timing", { stage: "first_audio", outcome: "done", durationBucket: "0.5-1", language: "en", early: true });
  assert.equal((await handleRtstEvents(rtstPost([timing]), env, on)).status, 204);
  assert.equal(env.points[0].blobs.at(-5), "yes");
  assert.equal(parseRtstEvent(rtst("timing", { stage: "first_audio", outcome: "done", durationBucket: "0.5-1", early: "yes" })), null);
  assert.equal(parseRtstEvent({ ...readStarted, early: true }), null);
});

test("a phone wait count carries its stage and duration, and the stage is the last blob (Slice 148)", async () => {
  const env = rtstRecorder();
  const shown = rtst("wait_shown", { waitStage: "stalled", durationBucket: "2-5" });
  const cancelled = { ...rtst("wait_cancelled", { waitStage: "preparing_voice", durationBucket: "<0.5" }), platform: "windows" };
  assert.equal((await handleRtstEvents(rtstPost([shown, cancelled]), env, on)).status, 204);
  assert.equal(env.points.length, 2);
  assert.equal(env.points[0].blobs.at(-4), "stalled");
  assert.equal(env.points[0].blobs.at(-7), "2-5");
});

test("a phone wait count with an unknown stage, a missing duration or an extra field is dropped", () => {
  assert.equal(parseRtstEvent(rtst("wait_shown", { waitStage: "loading", durationBucket: "2-5" })), null);
  assert.equal(parseRtstEvent(rtst("wait_shown", { waitStage: "stalled" })), null);
  assert.equal(parseRtstEvent(rtst("wait_cancelled", { waitStage: "stalled", durationBucket: "3-4" })), null);
  assert.equal(parseRtstEvent(rtst("wait_shown", { waitStage: "stalled", durationBucket: "2-5", language: "en" })), null);
  assert.equal(parseRtstEvent({ ...readStarted, waitStage: "stalled" }), null);
});

test("Dino takes wait counts about no book, with a stage:bucket detail from the closed lists (Slice 148)", () => {
  const wait = { ...shelfEvent, name: "wait_shown", book: "none", source: "none", language: "und", detail: "stalled:2-5" };
  assert.notEqual(parseEvent(wait), null);
  assert.notEqual(parseEvent({ ...wait, name: "wait_cancelled", detail: "getting_file:>20" }), null);
  for (const detail of ["", "stalled", "stalled:", "stalled:3-4", "loading:2-5", "stalled:2-5:x", ":2-5"]) {
    assert.equal(parseEvent({ ...wait, detail }), null, detail);
  }
  assert.equal(parseEvent({ ...wait, book: BOOK, source: "shelf" }), null);
  assert.equal(parseEvent({ ...wait, language: "en" }), null); // a wait count carries no language
});

test("Dino takes the intro counts about no book, with a closed detail (Slice 155)", () => {
  const intro = { ...shelfEvent, book: "none", source: "none", language: "en" };
  assert.notEqual(parseEvent({ ...intro, name: "intro_started", detail: "first_run" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_started", detail: "replay" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_step", detail: "store:tried" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_step", detail: "add:skipped" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_ended", detail: "skipped_all" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_ended", detail: "finished" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_step", detail: "places:tried" }), null);
  assert.notEqual(parseEvent({ ...intro, name: "intro_step", detail: "read:skipped" }), null);
  for (const detail of ["", "watch:tried", "store","store:done", "store:tried:x", ":tried"]) {
    assert.equal(parseEvent({ ...intro, name: "intro_step", detail }), null, detail);
  }
  assert.equal(parseEvent({ ...intro, name: "intro_started", detail: "finished" }), null);
  assert.equal(parseEvent({ ...intro, name: "intro_ended", detail: "replay" }), null);
  assert.equal(parseEvent({ ...intro, name: "intro_ended", detail: "finished", book: BOOK, source: "shelf" }), null);
});

test("Dino takes the store_download_time count about no book, with a closed stage:bucket detail and no language (Slice 739)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "und", name: "store_download_time" };
  for (const stage of ["purchase_check", "book_fetch", "book_import", "audio_fetch", "audio_unpack"]) {
    for (const bucket of ["<0.5", "0.5-1", "1-2", "2-5", "5-10", "10-20", ">20"]) {
      assert.notEqual(parseEvent({ ...noBook, detail: `${stage}:${bucket}` }), null, `${stage}:${bucket}`);
    }
  }
  for (const detail of ["", "total:2-5", "book_fetch", "book_fetch:3", "book_fetch:2-5:x", ":2-5", "2-5:book_fetch"]) {
    assert.equal(parseEvent({ ...noBook, detail }), null, detail);
  }
  assert.equal(parseEvent({ ...noBook, detail: "book_fetch:2-5", language: "en" }), null);
  assert.equal(parseEvent({ ...noBook, detail: "book_fetch:2-5", book: BOOK, source: "shelf" }), null);
});

test("Dino takes the store_download_resume count about no book, with a closed file:outcome detail and no language (Slice 739)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "und", name: "store_download_resume" };
  for (const file of ["book", "audio"]) {
    for (const outcome of ["resumed", "restarted", "gave_up"]) {
      assert.notEqual(parseEvent({ ...noBook, detail: `${file}:${outcome}` }), null, `${file}:${outcome}`);
    }
  }
  for (const detail of ["", "book", "book:done", "pack:resumed", "book:resumed:x", ":resumed", "resumed:book"]) {
    assert.equal(parseEvent({ ...noBook, detail }), null, detail);
  }
  assert.equal(parseEvent({ ...noBook, detail: "book:resumed", language: "en" }), null);
  assert.equal(parseEvent({ ...noBook, detail: "book:resumed", book: BOOK, source: "shelf" }), null);
});

test("Dino takes the three Cancel counts about a store book, with closed details (Slice 739 part D)", () => {
  const shelf = (name, detail) => ({ ...shelfEvent, name, detail });
  assert.notEqual(parseEvent(shelf("download_cancel_shown", "")), null);
  assert.equal(parseEvent(shelf("download_cancel_shown", "book")), null);
  for (const stage of ["purchase_wait", "network_wait", "book", "audio"]) {
    assert.notEqual(parseEvent(shelf("download_cancel_tapped", stage)), null, stage);
  }
  for (const outcome of ["done", "failed", "cancelled", "audio_cancelled"]) {
    assert.notEqual(parseEvent(shelf("store_download_ended", outcome)), null, outcome);
  }
  for (const detail of ["", "done", "network", "book:done", "Book"]) {
    assert.equal(parseEvent(shelf("download_cancel_tapped", detail)), null, detail);
  }
  for (const detail of ["", "book", "cancel", "audio_cancelled:x"]) {
    assert.equal(parseEvent(shelf("store_download_ended", detail)), null, detail);
  }
  assert.equal(parseEvent({ ...shelf("download_cancel_tapped", "book"), book: "none", source: "none", language: "und" }), null);
  assert.equal(parseEvent({ ...shelf("store_download_ended", "done"), book: "own", source: "own" }), null);
});

test("Dino takes kept_free about a store book with 4 closed details and keeps the book (Slice 773 B3)", () => {
  const shelf = (detail) => ({ ...shelfEvent, name: "kept_free", detail });
  for (const detail of ["shelf", "download", "update", "refused"]) {
    const parsed = parseEvent(shelf(detail));
    assert.notEqual(parsed, null, detail);
    assert.equal(parsed.book, shelfEvent.book, "the book is kept");
    assert.equal(parsed.detail, detail);
  }
  for (const detail of ["", "free", "Shelf", "shelf:x", "refused "]) assert.equal(parseEvent(shelf(detail)), null, detail);
  assert.equal(parseEvent({ ...shelf("shelf"), book: "own", source: "own" }), null);
  assert.equal(parseEvent({ ...shelf("shelf"), book: "none", source: "none", language: "und" }), null);
});

test("Dino takes the notify_ask count about no book, with a closed where:answer detail (Slice 692)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "en", name: "notify_ask" };
  for (const detail of ["onboarding:yes_allowed", "onboarding:yes_blocked", "onboarding:not_now", "unlock:yes_allowed", "unlock:yes_blocked", "unlock:not_now"]) {
    assert.notEqual(parseEvent({ ...noBook, detail }), null, detail);
  }
  for (const detail of ["", "unlock", "unlock:yes", "settings:not_now", "unlock:not_now:x", ":not_now", "yes_allowed:unlock"]) {
    assert.equal(parseEvent({ ...noBook, detail }), null, detail);
  }
  assert.equal(parseEvent({ ...noBook, detail: "unlock:not_now", book: BOOK, source: "shelf" }), null);
});

test("Dino takes the tour_step count about no book, with a closed step detail (Slice 701)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "en", name: "tour_step" };
  for (const detail of ["free_book", "book_menu", "playlists", "settings", "lock", "done"]) {
    assert.notEqual(parseEvent({ ...noBook, detail }), null, detail);
  }
  for (const detail of ["", "store", "lock:done", "Done", "tour", "free_book:tapped"]) {
    assert.equal(parseEvent({ ...noBook, detail }), null, detail);
  }
  assert.equal(parseEvent({ ...noBook, detail: "lock", book: BOOK, source: "shelf" }), null);
});

test("Dino takes the four background-download counts about no book, with closed details (Slice 596)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "und" };
  const good = {
    shelf_arrived: ["none:standard", "some:quick", "all:hd"],
    download_plan: ["phone:normal", "tablet:slow", "tablet:high_only"],
    first_download: ["quick:done", "standard:failed", "hd:retried"],
    quality_upgrade: ["quick:standard:done", "quick:hd:failed", "standard:hd:done"],
  };
  const bad = {
    shelf_arrived: ["", "none", "most:hd", "all:high", "all:hd:x"],
    download_plan: ["", "desktop:slow", "phone:fast", "phone"],
    first_download: ["", "hd:cancelled", "low:done", "done:hd"],
    quality_upgrade: ["", "quick:standard", "standard:standard:done", "hd:standard:done", "quick:standard:retried"],
  };
  for (const [name, details] of Object.entries(good)) {
    for (const detail of details) {
      assert.notEqual(parseEvent({ ...noBook, name, detail }), null, `${name} ${detail}`);
      assert.equal(parseEvent({ ...noBook, name, detail, book: BOOK, source: "shelf" }), null, `${name} about a book`);
    }
    for (const detail of bad[name]) {
      assert.equal(parseEvent({ ...noBook, name, detail }), null, `${name} ${detail}`);
    }
  }
});

test("Dino takes the slow-internet pop-up and the shelf's new presses (Slice 596)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "und" };
  assert.notEqual(parseEvent({ ...noBook, name: "screen", detail: "slow_popup:shown" }), null);
  for (const detail of ["slow_popup:ok", "slow_popup:high_only", "shelf:cover_retry", "shelf:not_ready", "corner_books:retry"]) {
    assert.notEqual(parseEvent({ ...noBook, name: "tap", detail }), null, detail);
  }
  assert.equal(parseEvent({ ...noBook, name: "tap", detail: "slow_popup:maybe" }), null);
});

test("Dino takes the new-books pop-up and notification-tap counts about no book (Slice 712)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "en" };
  for (const detail of ["start", "notification"]) {
    const parsed = parseEvent({ ...noBook, name: "new_books_shown", detail, count: 7, deviceCount: 3 });
    assert.notEqual(parsed, null, detail);
    assert.equal(parsed.count, 7, detail);
    assert.equal(parsed.deviceCount, -1, detail);
  }
  for (const detail of ["", "tap", "start:x", "Start"]) {
    assert.equal(parseEvent({ ...noBook, name: "new_books_shown", detail }), null, detail);
  }
  assert.equal(parseEvent({ ...noBook, name: "new_books_shown", detail: "start", book: BOOK, source: "shelf" }), null);
  assert.notEqual(parseEvent({ ...noBook, name: "new_books_notification_opened" }), null);
  assert.equal(parseEvent({ ...noBook, name: "new_books_notification_opened", detail: "notification" }), null);
  assert.equal(parseEvent({ ...noBook, name: "new_books_notification_opened", book: BOOK, source: "shelf" }), null);
});

test("Dino takes the start time about no book, whole seconds in count, the start picture in detail (Slice 764)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "und", name: "start_time" };
  for (const detail of ["picture", "picture_expired", "no_picture"]) {
    const parsed = parseEvent({ ...noBook, count: 7, detail });
    assert.notEqual(parsed, null, detail);
    assert.equal(parsed.detail, detail);
    assert.equal(parsed.count, 7);
    assert.equal(parsed.deviceCount, -1);
    assert.equal(parseEvent({ ...noBook, count: 7, detail, book: BOOK, source: "shelf" }), null, detail);
  }
  for (const detail of [undefined, "", "x", "Picture", "expired", "picture:no_picture"]) {
    assert.equal(parseEvent({ ...noBook, count: 7, detail }), null, String(detail));
  }
});

test("Dino takes the failed-save count about a book, with a closed two-part detail (Slice 735)", () => {
  for (const where of ["first", "next", "back_swipe", "leave"]) {
    for (const outcome of ["shown", "retry_saved", "retry_failed", "left_unsaved"]) {
      assert.notEqual(parseEvent({ ...shelfEvent, name: "record_save_failed", detail: `${where}:${outcome}` }), null, `${where}:${outcome}`);
    }
  }
  for (const detail of ["", "next", "next:saved", "swipe:shown", "next:shown:x", "shown:next", "My take.m4a:shown"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "record_save_failed", detail }), null, detail);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "record_save_failed", detail: "next:shown", book: "none", source: "none" }), null);
});

test("Dino takes the title and ending counts about a book, with closed two-part details (Slice 486)", () => {
  for (const detail of ["title:shown", "title:record", "title:stop", "title:record_again", "title:play", "title:play_old", "ending:keep_old", "title:next", "title:skip", "title:done", "title:back", "ending:use_dino", "ending:undo", "ending:recorded"]) {
    assert.notEqual(parseEvent({ ...shelfEvent, name: "record_line", detail }), null, detail);
  }
  for (const detail of ["", "title", "title:tap", "now_story:shown", "page:skip", "title:skip:x", "skip:title"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "record_line", detail }), null, detail);
  }
  for (const detail of ["title:family", "title:narrator", "ending:family", "ending:narrator", "now_story:narrator"]) {
    assert.notEqual(parseEvent({ ...shelfEvent, name: "spoken_line", detail }), null, detail);
  }
  for (const detail of ["", "title", "title:device", "family:title", "title:family:x"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "spoken_line", detail }), null, detail);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "record_line", detail: "title:skip", book: "none", source: "none" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "spoken_line", detail: "title:family", book: "none", source: "none" }), null);
});

test("Dino takes the cover, ending and read-again counts about a book, with closed details (Slice 814)", () => {
  const allowed = {
    cover_shown: ["title", "silent"],
    cover_left: ["itself", "next", "swipe", "closed"],
    back_cover_shown: ["itself", "next", "swipe"],
    ending_done: ["whole", "left"],
    read_again: [""],
  };
  for (const [name, details] of Object.entries(allowed)) {
    for (const detail of details) {
      assert.notEqual(parseEvent({ ...shelfEvent, name, detail }), null, `${name} ${detail}`);
      assert.equal(parseEvent({ ...shelfEvent, name, detail, book: "none", source: "none" }), null, `${name} about no book`);
    }
    assert.equal(parseEvent({ ...shelfEvent, name, detail: "previous" }), null, name);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "back_cover_shown", detail: "closed" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "cover_shown", detail: "" }), null);
});

test("Dino takes the story-language counts with closed details (Slice 173)", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", language: "fa" };
  assert.notEqual(parseEvent({ ...noBook, name: "story_languages_set", detail: "2:settings" }), null);
  assert.notEqual(parseEvent({ ...noBook, name: "story_languages_set", detail: "1:intro" }), null);
  for (const detail of ["", "2", "4:intro", "2:store", "2:intro:x", ":intro", "two:intro"]) {
    assert.equal(parseEvent({ ...noBook, name: "story_languages_set", detail }), null, detail);
  }
  assert.notEqual(parseEvent({ ...noBook, name: "story_language_added" }), null);
  assert.equal(parseEvent({ ...noBook, name: "story_language_added", detail: "fa" }), null);
  // Slice 724 part D: no Dino build fires voice_changed or voice_pack_download (no voice is chosen, audio packs count as audio_pack_download), so the Worker lists dropped both names.
  for (const name of ["voice_changed", "voice_pack_download"]) {
    assert.equal(parseEvent({ ...noBook, name, detail: "done" }), null, name);
  }
});

test("a story-language switch is about a shelf book, an own book or no book (the shelf button), never a book id for the wrong source", () => {
  const switched = { ...shelfEvent, name: "story_language_switched", language: "fa" };
  assert.notEqual(parseEvent(switched), null);
  assert.notEqual(parseEvent({ ...switched, book: "own", source: "own" }), null);
  assert.notEqual(parseEvent({ ...switched, book: "none", source: "none" }), null);
  assert.equal(parseEvent({ ...switched, book: "own", source: "shelf" }), null);
  assert.equal(parseEvent({ ...switched, detail: "fa" }), null);
});

test("the intro counts take the story-languages step (Slice 173)", () => {
  const intro = { ...shelfEvent, book: "none", source: "none", language: "en", name: "intro_step" };
  assert.notEqual(parseEvent({ ...intro, detail: "languages:tried" }), null);
  assert.notEqual(parseEvent({ ...intro, detail: "languages:skipped" }), null);
});

test("the intro counts take the six steps of the new first run (Slice 362)", () => {
  const intro = { ...shelfEvent, book: "none", source: "none", language: "en", name: "intro_step" };
  for (const step of ["language", "story_languages", "books", "listen", "voice", "lock", "corner", "notifications"]) {
    assert.notEqual(parseEvent({ ...intro, detail: `${step}:tried` }), null, step); // Slice 826 F: the lock step sits between voice and notifications
  }
  assert.notEqual(parseEvent({ ...intro, detail: "voice:skipped" }), null); // Continue without recording
  assert.equal(parseEvent({ ...intro, detail: "story:tried" }), null);
  assert.equal(parseEvent({ ...intro, detail: "voice:done" }), null);
});

test("the Windows translate switch count needs no source language, but a source outside the list drops a read", () => {
  assert.notEqual(parseRtstEvent(rtst("translate_chosen", { language: "en" })), null);
  assert.equal(parseRtstEvent({ ...readStarted, source: "window title" }), null);
  assert.equal(parseRtstEvent(rtst("voice_changed", { language: "en", engine: "windows", source: "panel" })), null);
});

test("every phone event name is taken with its required fields", () => {
  const good = [
    rtst("app_opened", { language: "en", osMajor: 15 }),
    readStarted,
    rtst("translate_offered", { sourceLanguage: "fr", language: "en" }),
    rtst("translate_chosen", { sourceLanguage: "fr", language: "en" }),
    rtst("voice_changed", { language: "en", engine: "phone" }),
    rtst("timing", { stage: "translate", outcome: "done", durationBucket: "1-2", sourceLanguage: "fr", language: "en" }),
    rtst("timing", { stage: "first_audio", outcome: "cancelled", durationBucket: ">20", language: "en" }),
  ];
  for (const event of good) assert.notEqual(parseRtstEvent(event), null, event.name);
});

test("an unknown field is ignored and never reaches the dataset", () => {
  const event = parseRtstEvent(rtst("app_opened", { language: "en", osMajor: 15, text: "hello", deviceId: "abc" }));
  assert.deepEqual(event.fields, { language: "en", osMajor: 15 });
});

test("a phone count with a missing, extra or out-of-list field is dropped whole", () => {
  const bad = [
    rtst("app_opened", { language: "en" }),
    rtst("app_opened", { language: "en", osMajor: 0 }),
    rtst("app_opened", { language: "en", osMajor: 15.5 }),
    rtst("app_opened", { language: "en", osMajor: 15, mode: "original" }),
    { ...readStarted, mode: "both" },
    { ...readStarted, engine: "neural" },
    { ...readStarted, voiceDefault: "yes" },
    { ...readStarted, lengthBucket: "long" },
    { ...readStarted, language: "french please" },
    rtst("translate_offered", { language: "en" }),
    rtst("voice_changed", { language: "en", engine: "phone", mode: "original" }),
    rtst("timing", { stage: "download", outcome: "done", durationBucket: "1-2" }),
    rtst("timing", { stage: "translate", outcome: "slow", durationBucket: "1-2" }),
    rtst("timing", { stage: "translate", outcome: "done", durationBucket: "3-4" }),
    rtst("book_opened", { language: "en" }),
    { ...readStarted, platform: "tv" },
    { ...readStarted, day: "2026-10-26T10:00:00Z" },
    { ...readStarted, version: "1.x" },
    { ...readStarted, sampleRate: 0 },
    "not an event",
    null,
  ];
  for (const event of bad) assert.equal(parseRtstEvent(event), null, JSON.stringify(event));
});

test("with telemetry off the phone endpoint writes nothing and answers 204; with it on and no binding it is a 503", async () => {
  const env = rtstRecorder();
  assert.equal((await handleRtstEvents(rtstPost([readStarted]), env, off)).status, 204);
  assert.equal(env.points.length, 0);
  assert.equal((await handleRtstEvents(rtstPost([readStarted]), {}, off)).status, 204);
  assert.equal((await handleRtstEvents(rtstPost([readStarted]), {}, on)).status, 503);
});

test("only valid phone counts of a batch reach the dataset, and Dino's dataset is never used", async () => {
  const env = { ...rtstRecorder(), DINO_USAGE: { writeDataPoint: () => assert.fail("Dino's dataset must not be written") } };
  await handleRtstEvents(rtstPost([readStarted, { ...readStarted, mode: "x" }, "junk"]), env, on);
  assert.equal(env.points.length, 1);
});

test("a phone batch over the limit is refused and a GET is a 405", async () => {
  const events = Array.from({ length: MAX_EVENTS_PER_REQUEST + 1 }, () => readStarted);
  assert.equal((await handleRtstEvents(rtstPost(events), rtstRecorder(), on)).status, 413);
  const get = new Request("https://readthestupidtext.sirous.uk/api/events");
  assert.equal((await handleRtstEvents(get, rtstRecorder(), on)).status, 405);
});

// ---- Device context and country (Slice 166) --------------------------------------------------------------------------

const device = { osMajor: 15, formFactor: "tablet", arch: "arm64", cores: "5-8", ram: "4-6" };
const withCountry = (request, country) => Object.defineProperty(request, "cf", { value: { country } });
const dinoPost = (body, country) => withCountry(post(body), country);

test("Dino stamps the batch's country and device facts on every point as blob10-blob15", async () => {
  const env = recorder();
  const response = await handleEvents(dinoPost({ schemaVersion: 1, device, events: [shelfEvent, ownEvent] }, "GB"), env, on);
  assert.equal(response.status, 204);
  for (const point of env.points) assert.deepEqual(point.blobs.slice(9, 15), ["GB", "15", "tablet", "arm64", "5-8", "4-6"]);
  assert.deepEqual(env.points[0].doubles, [2, -1, -1, -1, -1, -1, 0, 0]);
});

test("a batch with no device object is still written, with the device fields empty (an older build)", async () => {
  const env = recorder();
  assert.equal((await handleEvents(dinoPost({ events: [shelfEvent] }, "DE"), env, on)).status, 204);
  assert.deepEqual(env.points[0].blobs.slice(9, 15), ["DE", "", "", "", "", ""]);
  const nulled = recorder();
  assert.equal((await handleEvents(dinoPost({ events: [shelfEvent], device: null }, "DE"), nulled, on)).status, 204);
  assert.deepEqual(nulled.points[0].blobs.slice(10, 15), ["", "", "", "", ""]);
});

test("an invalid device field becomes empty and never drops the count", async () => {
  const env = recorder();
  const badDevice = { osMajor: 150, formFactor: "fridge", arch: "mips", cores: "12", ram: "512GB", model: "Pixel 9" };
  assert.equal((await handleEvents(dinoPost({ events: [shelfEvent], device: badDevice }, "FR"), env, on)).status, 204);
  assert.deepEqual(env.points[0].blobs.slice(9, 15), ["FR", "", "", "", "", ""]);
  assert.ok(!JSON.stringify(env.points[0]).includes("Pixel"));
  const partial = recorder();
  await handleEvents(dinoPost({ events: [shelfEvent], device: { ...device, osMajor: "15", cores: "9+" } }, "FR"), partial, on);
  assert.deepEqual(partial.points[0].blobs.slice(10, 15), ["", "tablet", "arm64", "9+", "4-6"]);
});

test("the country is none for XX, T1, lower case, the wrong length, a non-string or no cf at all", async () => {
  for (const country of ["XX", "T1", "gb", "GBR", "G", "", 5, null, undefined]) {
    const env = recorder();
    await handleEvents(dinoPost({ events: [shelfEvent] }, country), env, on);
    assert.equal(env.points[0].blobs[9], "none", String(country));
  }
  const bare = recorder();
  await handleEvents(post({ events: [shelfEvent] }), bare, on);
  assert.equal(bare.points[0].blobs[9], "none");
});

test("the RTST phone count gets country, form factor and arch as blob18-blob20 and the bucket bounds as doubles", async () => {
  const env = rtstRecorder();
  const request = withCountry(new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ schemaVersion: 1, device, events: [readStarted] }) }), "SE");
  assert.equal((await handleRtstEvents(request, env, on)).status, 204);
  const point = env.points[0];
  assert.equal(point.blobs.length, 20);
  assert.deepEqual(point.blobs.slice(17), ["SE", "tablet", "arm64"]);
  assert.equal(point.blobs[10], "15", "osMajor (blob11) is filled on every event from the device object");
  assert.deepEqual(point.doubles, [2, 5, 4, -1]);
});

test("the RTST bucket doubles cover every bucket, and -1 means the build sent none", async () => {
  const cases = [["1-4", "<3", 1, 0], ["5-8", "3-4", 5, 3], ["9+", "4-6", 9, 4], ["1-4", "6-8", 1, 6], ["9+", "8+", 9, 8]];
  for (const [cores, ram, coreBound, ramBound] of cases) {
    const env = rtstRecorder();
    const request = new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ device: { ...device, cores, ram }, events: [readStarted] }) });
    await handleRtstEvents(request, env, on);
    assert.deepEqual(env.points[0].doubles.slice(1, 3), [coreBound, ramBound], `${cores} ${ram}`);
  }
  const old = rtstRecorder();
  await handleRtstEvents(rtstPost([readStarted]), old, on);
  assert.deepEqual(old.points[0].doubles, [2, -1, -1, -1]);
});

test("an old RTST build keeps its own osMajor on app_opened, and the event's value wins over the device's", async () => {
  const env = rtstRecorder();
  const opened = rtst("app_opened", { language: "en", osMajor: 14 });
  const request = new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ device, events: [opened] }) });
  await handleRtstEvents(request, env, on);
  assert.equal(env.points[0].blobs[10], "14");
  const old = rtstRecorder();
  await handleRtstEvents(rtstPost([opened]), old, on);
  assert.deepEqual([old.points[0].blobs[10], old.points[0].blobs[17]], ["14", "none"]);
});

test("an RTST batch with an invalid device object is still written with empty device fields", async () => {
  const env = rtstRecorder();
  const request = new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ device: "phone", events: [readStarted] }) });
  assert.equal((await handleRtstEvents(request, env, on)).status, 204);
  assert.deepEqual(env.points[0].blobs.slice(17), ["none", "", ""]);
});

// ---- Robot and emulator drop (Slice 179) -----------------------------------------------------------------------------

test("an Android or iOS Dino batch from an x64 or x86 device is accepted and writes nothing", async () => {
  for (const arch of ["x64", "x86"]) {
    for (const platform of ["android", "ios"]) {
      const env = recorder();
      const response = await handleEvents(dinoPost({ device: { ...device, arch }, events: [{ ...shelfEvent, platform }] }, "US"), env, on);
      assert.equal(response.status, 204, `${platform} ${arch}`);
      assert.equal(env.points.length, 0, `${platform} ${arch}`);
    }
  }
});

test("an arm64 phone batch writes, and so does a Windows desktop on x64", async () => {
  const arm = recorder();
  await handleEvents(dinoPost({ device, events: [shelfEvent] }, "US"), arm, on);
  assert.equal(arm.points.length, 1);
  const desktop = recorder();
  await handleEvents(dinoPost({ device: { ...device, arch: "x64", formFactor: "desktop" }, events: [{ ...shelfEvent, platform: "windows" }] }, "US"), desktop, on);
  assert.equal(desktop.points.length, 1);
});

test("the RTST phone batch from x64 is dropped, a batch with no device object still writes", async () => {
  const dropped = rtstRecorder();
  const request = new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ device: { ...device, arch: "x64" }, events: [readStarted] }) });
  assert.equal((await handleRtstEvents(request, dropped, on)).status, 204);
  assert.equal(dropped.points.length, 0);
  const old = rtstRecorder();
  await handleRtstEvents(rtstPost([readStarted]), old, on);
  assert.equal(old.points.length, 1);
});

test("an own-book count takes a kind alone or kind:pages with the Slice 178 kinds", () => {
  for (const detail of ["pdf", "typed", "docx:1", "txt:2-5", "mixed:6-10", "photo:11+", "scan:1", "restore", "restore:2-5"]) {
    assert.equal(parseEvent({ ...ownEvent, name: "own_book_added", detail })?.detail, detail);
  }
});

test("an own-book restore count with free text or a bad bucket is refused", () => {
  for (const detail of ["restore:", "restore:3", "restore:2-5:x", "restore:hello"]) {
    assert.equal(parseEvent({ ...ownEvent, name: "own_book_added", detail }), null);
  }
});

// ---- Slice 251: beta route ----
function betaRecorder() {
  const production = [];
  const beta = [];
  return { production, beta, DINO_USAGE: { writeDataPoint: (p) => production.push(p) }, DINO_USAGE_BETA: { writeDataPoint: (p) => beta.push(p) } };
}
const postTo = (path, body) => new Request("https://dinoreader.sirous.uk" + path, { method: "POST", body: JSON.stringify(body) });

test("a batch posted to the beta route lands only in the beta dataset", async () => {
  const env = betaRecorder();
  const response = await handleEvents(postTo("/api/events/beta", { schemaVersion: 1, events: [shelfEvent, ownEvent] }), env, on);
  assert.equal(response.status, 204);
  assert.equal(env.beta.length, 2);
  assert.equal(env.production.length, 0);
});

test("the workers.dev /dino prefix reaches the beta route too", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/dino/api/events/beta", { events: [shelfEvent] }), env, on);
  assert.equal(env.beta.length, 1);
  assert.equal(env.production.length, 0);
});

test("a lookalike path that merely ends with the beta path is not beta", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/other/api/events/beta", { events: [shelfEvent] }), env, on);
  assert.equal(env.beta.length, 0);
  assert.equal(env.production.length, 1);
});

test("a batch on the production route lands only in production", async () => {
  const env = betaRecorder();
  assert.equal((await handleEvents(postTo("/api/events", { schemaVersion: 1, events: [shelfEvent] }), env, on)).status, 204);
  assert.equal(env.production.length, 1);
  assert.equal(env.beta.length, 0);
});

test("the production route refuses a batch that carries channel beta and writes nothing", async () => {
  const env = betaRecorder();
  assert.equal((await handleEvents(postTo("/api/events", { channel: "beta", events: [shelfEvent] }), env, on)).status, 400);
  assert.equal(env.production.length + env.beta.length, 0);
});

test("the beta route needs only the beta binding, and without it answers 503 and writes nothing to production", async () => {
  const betaOnly = betaRecorder();
  delete betaOnly.DINO_USAGE;
  assert.equal((await handleEvents(postTo("/api/events/beta", { events: [shelfEvent] }), betaOnly, on)).status, 204);
  assert.equal(betaOnly.beta.length, 1);
  const env = recorder();
  assert.equal((await handleEvents(postTo("/api/events/beta", { events: [shelfEvent] }), env, on)).status, 503);
  assert.equal(env.points.length, 0);
});

test("a beta batch is dropped when telemetry is off, like any other", async () => {
  const env = betaRecorder();
  assert.equal((await handleEvents(postTo("/api/events/beta", { events: [shelfEvent] }), env, off)).status, 204);
  assert.equal(env.beta.length, 0);
});

test("the beta path is an events path; Read The Stupid Text answers it 404 and writes nothing", async () => {
  assert.ok(isEventsPath("/api/events/beta"));
  const env = rtstRecorder();
  const request = new Request("https://readthestupidtext.sirous.uk/api/events/beta", { method: "POST", body: JSON.stringify({ events: [readStarted] }) });
  assert.equal((await handleRtstEvents(request, env, on)).status, 404);
  assert.equal(env.points.length, 0);
});

test("Read The Stupid Text ignores the channel field and never touches the Dino beta dataset", async () => {
  const env = rtstRecorder();
  env.DINO_USAGE_BETA = { writeDataPoint: () => assert.fail("RTST must not write to the Dino beta dataset") };
  const request = new Request("https://readthestupidtext.sirous.uk/api/events", { method: "POST", body: JSON.stringify({ channel: "beta", events: [readStarted] }) });
  assert.equal((await handleRtstEvents(request, env, on)).status, 204);
  assert.equal(env.points.length, 1);
});

// ---- Playback events and the session id (Slice 250) -----------------------------------------------------------------------

const SESSION = "0123456789abcdef0123456789abcdef";
const playback = (name, detail) => ({ ...shelfEvent, name, ...(detail === undefined ? {} : { detail }) });
const STOP_REASONS = ["left_book", "finished", "cancelled", "language_changed", "restarted", "window_stopped", "skipped", "failed", "other"];

test("the five playback names are accepted for a shelf or an own book, with no detail except read_stopped's reason", () => {
  for (const name of ["read_started", "read_paused", "read_resumed", "book_left"]) {
    assert.ok(parseEvent(playback(name)), name);
    assert.ok(parseEvent({ ...ownEvent, name }), `${name} own`);
    assert.equal(parseEvent(playback(name, "left_book")), null, `${name} takes no detail`);
  }
  assert.equal(parseEvent(playback("read_stopped")), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "read_started", book: "none", source: "none" }), null);
});

test("read_stopped takes exactly the nine closed reasons and drops any other", () => {
  for (const reason of STOP_REASONS) assert.equal(parseEvent(playback("read_stopped", reason))?.detail, reason);
  for (const bad of ["page left", "Left_Book", "left_book:1", "", "user", "x".repeat(40)]) assert.equal(parseEvent(playback("read_stopped", bad)), null, bad);
});

test("a valid session id and sequence are written as blob16 and double2", async () => {
  const env = recorder();
  await handleEvents(post({ events: [{ ...shelfEvent, session: SESSION, seq: 7 }, { ...shelfEvent, session: SESSION, seq: 0 }] }), env, on);
  assert.equal(env.points[0].blobs.length, 20);
  assert.equal(env.points[0].blobs[15], SESSION);
  assert.deepEqual(env.points[0].doubles, [2, 7, -1, -1, -1, -1, 0, 0]);
  assert.equal(env.points[1].doubles[1], 0);
});

test("a malformed session id is dropped from the row, never the event", async () => {
  const bad = ["0123", SESSION.toUpperCase(), SESSION + "0", "g".repeat(32), 5, null, { id: SESSION }, ""];
  for (const session of bad) {
    const env = recorder();
    await handleEvents(post({ events: [{ ...shelfEvent, session, seq: 3 }] }), env, on);
    assert.equal(env.points.length, 1, String(session));
    assert.equal(env.points[0].blobs[15], "", String(session));
    assert.deepEqual(env.points[0].doubles, [2, -1, -1, -1, -1, -1, 0, 0], `${String(session)}: a sequence without a valid session is dropped too`);
  }
});

test("a malformed sequence is dropped from the row and keeps the session id", async () => {
  for (const seq of [-1, 1.5, "3", null, 1_000_001, Number.NaN, undefined]) {
    const env = recorder();
    await handleEvents(post({ events: [{ ...shelfEvent, session: SESSION, seq }] }), env, on);
    assert.equal(env.points.length, 1, String(seq));
    assert.equal(env.points[0].blobs[15], SESSION, String(seq));
    assert.equal(env.points[0].doubles[1], -1, String(seq));
  }
});

test("a count from a build without the fields still writes an empty session and sequence", () => {
  const point = toDataPoint(parseEvent(shelfEvent));
  assert.equal(point.blobs[15], "");
  assert.deepEqual(point.doubles, [2, -1, -1, -1, -1, -1, 0, 0]);
});

// ---- Who and when on every row (Slice 351) -----------------------------------------------------------------------------------

const CONTEXT = { uiLang: "fa", installAge: "d1_7", launchNo: "2_5", sinceLaunch: 95 };

test("the who-and-when fields are written as blob17-blob19 and double6, blob20 is the screen (none without one)", async () => {
  const env = recorder();
  await handleEvents(post({ events: [{ ...shelfEvent, name: "app_opened", book: "none", source: "none", ...CONTEXT }] }), env, on);
  assert.equal(env.points.length, 1);
  assert.deepEqual(env.points[0].blobs.slice(16), ["fa", "d1_7", "2_5", "none"]);
  assert.equal(env.points[0].blobs.length, 20);
  assert.equal(env.points[0].doubles[5], 95);
});

test("every closed install age and launch bucket is accepted, and a store_download carries them too", async () => {
  const download = { ...shelfEvent, name: "store_download", detail: "none" };
  for (const installAge of ["first", "d0", "d1_7", "d8_30", "m1_3", "m3_6", "m6_9", "m9_12", "y1", "y2", "y3", "y4", "y5_plus"]) assert.equal(parseEvent({ ...download, installAge })?.installAge, installAge);
  for (const launchNo of ["1", "2", "3_5", "6_20", "21_100", "100_plus"]) assert.equal(parseEvent({ ...download, launchNo })?.launchNo, launchNo);
  assert.equal(parseEvent({ ...download, ...CONTEXT })?.uiLang, "fa");
});

// ---- Retention buckets (Slice 500) ---------------------------------------------------------------------------------------------

test("the values an older build still sends (d31_plus, 2_5, 21_plus) stay accepted", () => {
  const download = { ...shelfEvent, name: "store_download", detail: "none" };
  assert.equal(parseEvent({ ...download, installAge: "d31_plus" })?.installAge, "d31_plus");
  for (const launchNo of ["2_5", "21_plus"]) assert.equal(parseEvent({ ...download, launchNo })?.launchNo, launchNo);
});

test("the listen range and plan state are written as double7 and double8 codes, and the codes map back to the lists", async () => {
  const env = recorder();
  const listenNo = "21_100";
  const planState = "trial_d3_5";
  await handleEvents(post({ events: [{ ...shelfEvent, name: "book_listened", detail: "", listenNo, planState }] }), env, on);
  const [point] = env.points;
  assert.equal(point.doubles.length, 8);
  assert.equal(LISTEN_NUMBERS[point.doubles[6] - 1], listenNo);
  assert.equal(PLAN_STATES[point.doubles[7] - 1], planState);
  assert.deepEqual(point.doubles.slice(6, 8), [6, 3]);
});

test("every closed listen range and plan state is accepted, a missing or invalid one is none (code 0) and keeps the event", () => {
  for (const listenNo of LISTEN_NUMBERS) assert.equal(parseEvent({ ...shelfEvent, listenNo })?.listenNo, listenNo);
  for (const planState of PLAN_STATES) assert.equal(parseEvent({ ...shelfEvent, planState })?.planState, planState);
  for (const bad of ["7", "trial", "", 4, null]) {
    const event = parseEvent({ ...shelfEvent, listenNo: bad, planState: bad });
    assert.deepEqual([event?.listenNo, event?.planState], ["none", "none"], String(bad));
    assert.deepEqual(toDataPoint(event).doubles.slice(6, 8), [0, 0]);
  }
});

test("a missing who-and-when field is stored as none / -1 and keeps the event (an older build)", () => {
  const event = parseEvent(shelfEvent);
  assert.deepEqual([event?.uiLang, event?.installAge, event?.launchNo, event?.sinceLaunch], ["none", "none", "none", -1]);
});

test("an invalid who-and-when field is dropped from the row, never the event", () => {
  const bad = { uiLang: "xx", installAge: "yesterday", launchNo: "3", sinceLaunch: -1 };
  const event = parseEvent({ ...shelfEvent, ...bad });
  assert.deepEqual([event?.uiLang, event?.installAge, event?.launchNo, event?.sinceLaunch], ["none", "none", "none", -1]);
  for (const sinceLaunch of [1.5, "9", null, 86_401, Number.NaN]) assert.equal(parseEvent({ ...shelfEvent, sinceLaunch })?.sinceLaunch, -1, String(sinceLaunch));
  for (const sinceLaunch of [0, 86_400]) assert.equal(parseEvent({ ...shelfEvent, sinceLaunch })?.sinceLaunch, sinceLaunch);
  assert.equal(parseEvent({ ...shelfEvent, uiLang: "en-US" })?.uiLang, "none");
});

test("the new Slice 351 fallback reasons are accepted for their areas and the old reasons stay", () => {
  const fallback = (detail) => parseEvent({ ...shelfEvent, name: "fallback", detail });
  for (const detail of ["premade_audio:no_pack", "premade_audio:pack_failed", "premade_audio:file_missing", "premade_audio:no_clip", "premade_audio:text_mismatch", "premade_audio:clip_missing", "speech:animal_clip_copy_failed", "speech:animal_clip_play_failed", "speech:animal_clip_unplayable"]) {
    assert.equal(fallback(detail)?.detail, detail, detail);
  }
});

test("Read The Stupid Text rows never carry a session id, even when a body sends one", () => {
  const event = parseRtstEvent({ ...readStarted, session: SESSION, seq: 1 });
  assert.ok(event);
  assert.ok(!JSON.stringify(toRtstDataPoint(event)).includes(SESSION));
});

test("a session in order: the Slice 248 sequence reads read_started, book_left, read_stopped left_book, book_opened, read_started", async () => {
  const env = recorder();
  const names = [
    ["read_started"], ["book_left"], ["read_stopped", "left_book"], ["book_opened"], ["read_started"],
  ];
  const events = names.map(([name, detail], index) => ({ ...playback(name, detail), session: SESSION, seq: index + 1 }));
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => [p.blobs[0], p.blobs[8], p.blobs[15], p.doubles[1]]), names.map(([name, detail], index) => [name, detail ?? "", SESSION, index + 1]));
});

// ---- Which voice a read used and how a pack download went (Slice 267) -------------------------------------------------------

const VOICE_DETAILS = ["premade", "partial", "device:no_pack", "device:pack_failed", "device:text_mismatch", "device:clip_missing", "device:newer_app", "device:delisted"]; // Slice 801: the last two
const PACK_DETAILS = ["queued", "started", "done", "failed:network", "failed:size", "failed:unzip", "failed:clip", "failed:missing", "failed:storage", "cancelled", "not_fitting"];

test("read_voice takes exactly the closed voice details for a shelf or an own book and drops any other", () => {
  for (const detail of VOICE_DETAILS) {
    assert.equal(parseEvent({ ...shelfEvent, name: "read_voice", detail })?.detail, detail, detail);
    assert.ok(parseEvent({ ...ownEvent, name: "read_voice", detail }), `${detail} own`);
  }
  for (const bad of ["", "device", "device:", "device:other", "premade:1", "Premade", "device:no_pack:x", "a title", "x".repeat(40)]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "read_voice", detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "read_voice" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "read_voice", book: "none", source: "none", detail: "premade" }), null);
});

test("audio_pack_download takes exactly the closed outcomes for a shelf book and drops any other", () => {
  for (const detail of PACK_DETAILS) assert.equal(parseEvent({ ...shelfEvent, name: "audio_pack_download", detail })?.detail, detail, detail);
  for (const bad of ["", "failed", "failed:", "failed:disk", "done:1", "Started", "file.zip", "x".repeat(40)]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "audio_pack_download", detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...ownEvent, name: "audio_pack_download", detail: "done" }), null);
});

test("Slice 720: pack_wait takes exactly how a wait can end, for a shelf book, and keeps the seconds waited as count", async () => {
  for (const detail of ["installed", "cancelled", "left", "gave_up"]) assert.equal(parseEvent({ ...shelfEvent, name: "pack_wait", detail })?.detail, detail, detail);
  for (const bad of ["", "offline", "Installed", "installed:1", "file.zip"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "pack_wait", detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...ownEvent, name: "pack_wait", detail: "installed" }), null);
  const env = recorder();
  await handleEvents(post({ events: [{ ...shelfEvent, name: "pack_wait", detail: "installed", count: 42, deviceCount: 7 }] }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(2, 4)), [[42, -1]]);
});

test("Slice 801: book_closed takes reason.stage for a shelf book and drops any other detail", () => {
  for (const reason of ["coming", "failed", "offline", "newer_app", "not_listed"]) {
    for (const stage of ["shown", "tap", "update", "arrived", "failed", "left"]) {
      const detail = `${reason}.${stage}`;
      assert.equal(parseEvent({ ...shelfEvent, name: "book_closed", detail })?.detail, detail, detail);
    }
  }
  for (const bad of ["", "coming", "coming.", ".shown", "delisted.shown", "coming.done", "coming.shown.tap", "coming:shown", "Coming.shown", "no_pack"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "book_closed", detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...ownEvent, name: "book_closed", detail: "coming.shown" }), null);
});

test("book_update takes result:from:to for a shelf book and drops any other detail", () => {
  for (const detail of ["staged:5:6", "updated:1:12", "skipped_edited:5:6", "failed:0:6", "skipped_schema:1:2"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "book_update", detail })?.detail, detail, detail);
  }
  for (const bad of ["", "updated", "updated:5", "updated:5:6:7", "done:5:6", "updated:a:6", "updated:5:", "updated:12345:6", "Updated:5:6"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "book_update", detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...ownEvent, name: "book_update", detail: "updated:5:6" }), null);
});

// ---- The purchase count (Slice 455) ---------------------------------------------------------------------------------------
test("purchase takes what.outcome[.offer] from the closed lists: a book is a shelf count, everything else can name no book", () => {
  const shelfDetails = ["book.shown", "book.started", "book.bought", "book.pending", "book.cancelled", "book.failed", "book.already_owned", "book.abandoned"];
  const otherDetails = ["restore.restored", "restore.nothing_to_restore", "code.started", "code.bought", "sub_monthly.shown.trial", "sub_yearly.started.paid", "sub_monthly.bought.code", "sub_yearly.already_owned.paid"];
  for (const detail of shelfDetails) assert.equal(parseEvent({ ...shelfEvent, name: "purchase", detail })?.detail, detail, detail);
  for (const detail of otherDetails) assert.equal(parseEvent({ ...noBook, name: "purchase", detail })?.detail, detail, detail);
});

test("a plan's purchase may name the book whose page it was started from; a restore or a code never does (Slice 793)", () => {
  for (const detail of ["sub_monthly.shown.trial", "sub_yearly.started.trial", "sub_yearly.bought.paid", "sub_monthly.failed.paid"]) {
    const kept = parseEvent({ ...shelfEvent, name: "purchase", detail });
    assert.deepEqual([kept?.book, kept?.source, kept?.detail], [shelfEvent.book, "shelf", detail]);
    assert.equal(parseEvent({ ...noBook, name: "purchase", detail })?.book, "none", `${detail} from an older app or another place`);
  }
  for (const detail of ["restore.restored", "code.started", "code.bought"]) assert.equal(parseEvent({ ...shelfEvent, name: "purchase", detail }), null, detail);
});

test("purchase drops an unknown or malformed detail, a wrong offer part and a source that does not match the detail", () => {
  for (const bad of ["", "book", "book.", "buy.started", "book.refunded", "book.bought.paid", "sub_monthly.bought", "sub_monthly.bought.free", "restore.restored.paid", "book.bought.x.y", "Book.bought"]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "purchase", detail: bad }), null, bad);
    assert.equal(parseEvent({ ...noBook, name: "purchase", detail: bad }), null, `${bad} none`);
  }
  assert.equal(parseEvent({ ...noBook, name: "purchase", detail: "book.bought" }), null, "a book count without a book");
  assert.equal(parseEvent({ ...shelfEvent, name: "purchase", detail: "restore.restored" }), null, "a restore naming a book");
  assert.equal(parseEvent({ ...ownEvent, name: "purchase", detail: "book.bought" }), null, "an own book");
  assert.equal(parseEvent({ ...shelfEvent, book: "not-a-guid", name: "purchase", detail: "book.bought" }), null, "a book without a valid GUID");
});

test("Slice 721, 754 E6: a purchase outcome keeps its seconds, only a failed or cancelled one keeps the store's code, and an older app's row is unchanged", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "purchase", detail: "book.failed", deviceCount: 900003, seconds: 12 },
    { ...noBook, name: "purchase", detail: "sub_yearly.failed.trial", deviceCount: 6, seconds: 3 },
    { ...noBook, name: "purchase", detail: "sub_yearly.abandoned.paid", seconds: 3600 },
    { ...shelfEvent, name: "purchase", detail: "book.cancelled", deviceCount: 900009, count: 4, seconds: 0 },
    { ...shelfEvent, name: "purchase", detail: "book.failed", deviceCount: "declined", seconds: 86401 },
    { ...shelfEvent, name: "purchase", detail: "book.failed" },
    { ...shelfEvent, name: "purchase", detail: "book.bought", deviceCount: 7 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(2, 5)), [[-1, 900003, 12], [-1, 6, 3], [-1, -1, 3600], [-1, 900009, 0], [-1, -1, -1], [-1, -1, -1], [-1, -1, -1]]);
});

// ---- The fallback count (Slice 273 part A) ----------------------------------------------------------------------------------

const FALLBACK_DETAILS = FALLBACK_AREAS.flatMap((area) => FALLBACK_REASONS.map((reason) => `${area}:${reason}`));

test("fallback takes exactly area:reason from the closed lists, for a shelf book, an own book or no book", () => {
  assert.ok(FALLBACK_DETAILS.length >= 5);
  for (const detail of FALLBACK_DETAILS) {
    assert.equal(parseEvent({ ...shelfEvent, name: "fallback", detail })?.detail, detail, detail);
    assert.ok(parseEvent({ ...ownEvent, name: "fallback", detail }), `${detail} own`);
    assert.ok(parseEvent({ ...noBook, name: "fallback", detail }), `${detail} none`);
  }
  for (const bad of ["", "premade_audio", "premade_audio:", ":partial", "premade_audio:other", "other:partial", "premade_audio:partial:1", "a title", "x".repeat(40)]) {
    assert.equal(parseEvent({ ...shelfEvent, name: "fallback", detail: bad }), null, bad);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "fallback" }), null);
});

test("a fallback and a read_voice carry their counts as double3 and double4, and a malformed count is dropped from the row", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "fallback", detail: "premade_audio:partial", count: 3 },
    { ...shelfEvent, name: "read_voice", detail: "partial", count: 8, deviceCount: 2 },
    { ...shelfEvent, name: "fallback", detail: "premade_audio:partial", count: -1 },
    { ...shelfEvent, name: "fallback", detail: "premade_audio:partial", count: "3", deviceCount: 1.5 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(2, 4)), [[3, -1], [8, 2], [-1, -1], [-1, -1]]);
});

test("Slice 565: store:billing_error keeps its store code as double4, every other fallback drops deviceCount, a malformed code is dropped from the row", async () => {
  const env = recorder();
  const events = [
    { ...noBook, name: "fallback", detail: "store:billing_error", count: 1, deviceCount: 3 },
    { ...noBook, name: "fallback", detail: "store:billing_error", count: 1, deviceCount: 101 },
    { ...noBook, name: "fallback", detail: "store:billing_error", count: 1 },
    { ...noBook, name: "fallback", detail: "store:billing_error", count: 1, deviceCount: -5 },
    { ...noBook, name: "fallback", detail: "store:prices_missing", count: 1, deviceCount: 3 },
    { ...noBook, name: "fallback", detail: "store:acknowledge_failed", count: 2, deviceCount: 6 }, // Slice 721
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(2, 4)), [[1, 3], [1, 101], [1, -1], [1, -1], [1, -1], [2, 6]]);
});

test("count and deviceCount are kept only for fallback and read_voice and dropped from every other event", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "book_opened", count: 999999, deviceCount: 5 },
    { ...shelfEvent, name: "read_started", count: 7 },
    { ...shelfEvent, name: "read_voice", detail: "premade", count: 7, deviceCount: 0 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(2, 4)), [[-1, -1], [-1, -1], [7, 0]]);
});

test("Slice 376 item 5: audio_pack_download keeps its count (the pack version) as double3, a malformed one is dropped from the row", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "audio_pack_download", detail: "failed:missing", count: 2 },
    { ...shelfEvent, name: "audio_pack_download", detail: "done" },
    { ...shelfEvent, name: "audio_pack_download", detail: "started", count: -3 },
    { ...shelfEvent, name: "audio_pack_download", detail: "done", count: 2, deviceCount: 7 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(2, 4)), [[2, -1], [-1, -1], [-1, -1], [2, -1]]);
});

// ---- Slice 502: store test purchases never reach dino_usage ----
const purchaseEvent = { ...shelfEvent, name: "purchase", book: "none", source: "none", detail: "sub_yearly.bought.paid", language: "und" };

test("a purchase count flagged test goes only to the beta dataset, from the production route", async () => {
  const env = betaRecorder();
  assert.equal((await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, test: true }] }), env, on)).status, 204);
  assert.equal(env.production.length, 0);
  assert.equal(env.beta.length, 1);
});

test("a purchase count flagged unverified goes only to the beta dataset", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, unverified: true }] }), env, on);
  assert.equal(env.production.length, 0);
  assert.equal(env.beta.length, 1);
});

test("a flagged purchase is dropped, never written to production, when the beta binding is missing", async () => {
  const env = recorder();
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, test: true }] }), env, on);
  assert.equal(env.points.length, 0);
});

test("a flagged purchase on the beta route lands in beta, and an unflagged one on the production route still counts", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/api/events/beta", { events: [{ ...purchaseEvent, test: true }] }), env, on);
  assert.equal(env.beta.length, 1);
  await handleEvents(postTo("/api/events", { events: [purchaseEvent, { ...purchaseEvent, test: false }] }), env, on);
  assert.equal(env.production.length, 2);
  assert.equal(env.beta.length, 1);
});

test("the test flag changes nothing for a count that is not a purchase", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/api/events", { events: [{ ...shelfEvent, test: true }] }), env, on);
  assert.equal(env.production.length, 1);
  assert.equal(env.beta.length, 0);
});

test("a flagged but invalid purchase count is written nowhere", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, detail: "sub_yearly.bought", test: true }] }), env, on);
  assert.equal(env.production.length + env.beta.length, 0);
});

// ---- Slice 288: listens and played seconds -----------------------------------------------------------------------------

test("book_listened is a book count with no detail, from a shelf or own book, never about no book", () => {
  assert.ok(parseEvent({ ...shelfEvent, name: "book_listened" }));
  assert.ok(parseEvent({ ...ownEvent, name: "book_listened" }));
  assert.equal(parseEvent({ ...shelfEvent, name: "book_listened", detail: "x" }), null);
  assert.equal(parseEvent({ ...noBook, name: "book_listened" }), null);
});

test("seconds is kept for read_paused and read_stopped as double5 (-1 when absent), and ignored on book_listened", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "read_paused", seconds: 35 },
    { ...shelfEvent, name: "read_stopped", detail: "finished", seconds: 10 },
    { ...shelfEvent, name: "book_listened", seconds: 30 },
    { ...shelfEvent, name: "read_paused" },
    { ...shelfEvent, name: "read_stopped", detail: "finished", seconds: 0 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles[4]), [35, 10, -1, -1, 0]);
});

test("read_stopped keeps count (pages moved while locked) as double3 with no device count, and read_paused still drops it (Slice 477)", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "read_stopped", detail: "window_stopped", seconds: 600, count: 12, deviceCount: 3 },
    { ...shelfEvent, name: "read_stopped", detail: "finished", seconds: 10 },
    { ...shelfEvent, name: "read_paused", seconds: 5, count: 4 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => [p.doubles[2], p.doubles[3]]), [[12, -1], [-1, -1], [-1, -1]]);
});

test("a malformed or out-of-range seconds is dropped from the row, never the event", async () => {
  const env = recorder();
  const bad = [-1, 86401, 1.5, "35", null, Number.NaN, 1e9];
  const events = bad.map((seconds) => ({ ...shelfEvent, name: "read_paused", seconds }));
  events.push({ ...shelfEvent, name: "read_paused", seconds: 86400 });
  await handleEvents(post({ events }), env, on);
  assert.equal(env.points.length, bad.length + 1);
  assert.deepEqual(env.points.map((p) => p.doubles[4]), [...bad.map(() => -1), 86400]);
});

test("seconds is dropped from every other event", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "book_opened", seconds: 5 },
    { ...shelfEvent, name: "read_started", seconds: 5 },
    { ...shelfEvent, name: "read_resumed", seconds: 5 },
    { ...shelfEvent, name: "read_voice", detail: "premade", seconds: 5 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles[4]), [-1, -1, -1, -1]);
});

test("no fallback area or reason ever equals an RTST timing stage or outcome, so the shared blobs stay unambiguous", () => {
  const source = readFileSync(new URL("./events.ts", import.meta.url), "utf8");
  const listOf = (name) => [...source.match(new RegExp(`${name} = \\[([^\\]]*)\\]`))[1].matchAll(/"([a-z0-9_:]+)"/g)].map((m) => m[1]);
  const timing = [...listOf("RTST_STAGES"), ...listOf("RTST_OUTCOMES")];
  assert.ok(timing.length >= 6);
  for (const value of [...FALLBACK_AREAS, ...FALLBACK_REASONS]) {
    assert.ok(!timing.includes(value), `${value} is also a timing stage or outcome`);
  }
});

test("the RTST fallback count stores area and reason in the stage and outcome blobs and count as double4", async () => {
  const env = rtstRecorder();
  const good = rtst("fallback", { fallbackArea: "premade_audio", fallbackReason: "no_pack", count: 4 });
  await handleRtstEvents(rtstPost([good]), env, on);
  assert.equal(env.points.length, 1);
  assert.equal(env.points[0].blobs[11], "premade_audio");
  assert.equal(env.points[0].blobs[12], "no_pack");
  assert.equal(env.points[0].doubles[3], 4);
  assert.ok(parseRtstEvent({ ...good, count: undefined }));
  assert.deepEqual(toRtstDataPoint(parseRtstEvent({ ...good, count: undefined })).doubles.slice(3), [-1]);
  for (const bad of [{ fallbackArea: "x" }, { fallbackReason: "x" }, { count: -2 }, { count: 1.5 }, { stage: "translate" }, { mode: "original" }]) {
    assert.equal(parseRtstEvent({ ...good, ...bad }), null, JSON.stringify(bad));
  }
  assert.equal(parseRtstEvent({ ...good, fallbackArea: undefined }), null);
  assert.equal(parseRtstEvent({ ...readStarted, fallbackArea: "premade_audio" }), null);
});

test("the part D fallbacks (windows, fonts, library, swallowed catches) are accepted by both apps' events", () => {
  const partD = [
    ["speech", "storyteller_pack_missing"], ["speech", "animal_clip_unplayable"], ["premade_audio", "clip_unplayable"], ["premade_audio", "clip_speed_unset"],
    ["store", "in_app_update_failed"], ["window", "window_frame_failed"], ["window", "displays_unreadable"], ["window", "saved_position_moved"],
    ["window", "dpi_defaulted"], ["font", "font_fallback"], ["config", "intro_state_reset"],
    ["library", "shelf_order_unreadable"], ["library", "story_unreadable"], ["translation", "language_detect_failed"], ["ocr", "page_read_failed"], ["ocr", "ocr_crop_degraded"], ["input", "uia_unavailable"], ["store", "store_failed"], ["config", "preference_unsaved"], ["library", "back_cover_missing"],
    ["premade_audio", "waiting_wifi"], ["premade_audio", "pack_missing_on_play"], // Slice 360
    ["premade_audio", "preview_no_sound_unlisted"], ["premade_audio", "preview_no_sound_failed"], // Slice 804 C
    ["store", "prices_missing"], ["store", "billing_error"], // Slice 358
    ["store", "download_refused"], ["store", "purchase_not_valid"], // Slice 346 E2
    ["library", "onboarding_try_not_deleted"], // Slice 362
  ];
  for (const [area, reason] of partD) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail: `${area}:${reason}` })?.detail, `${area}:${reason}`, `${area}:${reason}`);
    assert.ok(parseRtstEvent(rtst("fallback", { fallbackArea: area, fallbackReason: reason, count: 1 })), `${area}:${reason} rtst`);
  }
});

test("Slice 463: the quick first-book wait stage and the failed quick upgrade fallback are accepted, with their closed halves", () => {
  const wait = { ...shelfEvent, name: "wait_shown", book: "none", source: "none", language: "und", detail: "getting_quick_file:5-10" };
  assert.equal(parseEvent(wait)?.detail, "getting_quick_file:5-10");
  assert.equal(parseEvent({ ...wait, detail: "getting_quick_file:3-4" }), null);
  assert.equal(parseEvent({ ...wait, detail: "getting_quick_file" }), null);
  assert.equal(parseEvent({ ...noBook, name: "fallback", detail: "store:quick_upgrade_failed" })?.detail, "store:quick_upgrade_failed");
  assert.equal(parseEvent({ ...noBook, name: "fallback", detail: "store:quick_upgrade_failed:x" })?.detail, undefined);
  assert.equal(parseEvent({ ...noBook, name: "fallback", detail: "config:push_config_failed" })?.detail, "config:push_config_failed"); // Slice 642
  assert.equal(parseEvent({ ...noBook, name: "fallback", detail: "ui:background_failed" })?.detail, "ui:background_failed"); // Slice 595
});

test("Slice 460: the store failure causes are accepted, the old store reasons stay accepted, and a cause with a sub-field or free text is not", () => {
  const causes = ["store_timeout", "store_no_network", "store_dns", "store_tls", "store_http_5xx", "store_http_4xx", "store_not_associated", "store_no_window", "store_settle_timeout"];
  for (const reason of [...causes, "store_unreachable", "store_failed"]) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail: `store:${reason}` })?.detail, `store:${reason}`, reason);
    assert.ok(parseRtstEvent(rtst("fallback", { fallbackArea: "store", fallbackReason: reason, count: 1 })), `${reason} rtst`);
  }
  for (const detail of ["store:store_timeout:0x803F6107", "store:store_http_500", "store:HRESULT 0x803F6107", "store:store_other", "store:store_not_associated:window"]) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail })?.detail, undefined, detail);
  }
});

test("the part C fallbacks (packs, OCR, documents, store, config, UI language) are accepted by both apps' events", () => {
  const partC = [
    ["pack", "pack_sync_failed"], ["pack", "storyteller_failed"], ["pack", "recast_failed"], ["pack", "catalogue_failed"], ["pack", "pack_failed"],
    ["ocr", "ocr_builtin_no_pack"], ["ocr", "ocr_builtin_failed"], ["ocr", "ocr_platform_fallback"], ["ocr", "ocr_pack_failed"], ["ocr", "scanner_start_failed"],
    ["document", "pdf_import_failed"], ["store", "store_unreachable"], ["store", "update_check_failed"],
    ["config", "config_cached"], ["config", "config_default"], ["ui_language", "ui_language_unsupported"],
  ];
  for (const [area, reason] of partC) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail: `${area}:${reason}` })?.detail, `${area}:${reason}`, `${area}:${reason}`);
    assert.ok(parseRtstEvent(rtst("fallback", { fallbackArea: area, fallbackReason: reason, count: 1 })), `${area}:${reason} rtst`);
  }
});

test("Slice 425: each unreadable-story site has its own reason; story_unreadable stays; only a store-book reason takes a catalogue id as a third part", () => {
  const own = ["story_id_mismatch", "story_empty", "story_invalid", "story_newer_version", "story_no_pages", "story_missing_fields", "story_listing_cleanup_failed",
    "shelf_rebuild_timeout", "shelf_rebuild_cancelled", "shelf_rebuild_io", "shelf_rebuild_layout", "shelf_rebuild_library", "shelf_rebuild_other",
    "own_books_cleanup_failed", "own_book_delete_failed", "backup_book_unapplied", "story_unreadable"];
  for (const reason of own) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail: `library:${reason}` })?.detail, `library:${reason}`, reason);
    assert.ok(parseRtstEvent(rtst("fallback", { fallbackArea: "library", fallbackReason: reason, count: 1 })), `${reason} rtst`);
  }
  const id = "0123456789abcdef0123456789abcdef";
  for (const reason of ["story_id_mismatch", "story_empty", "story_invalid", "story_newer_version", "story_no_pages", "story_missing_fields", "backup_book_unapplied"]) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail: `library:${reason}:${id}` })?.detail, `library:${reason}:${id}`, reason);
  }
  for (const detail of [`library:story_unreadable:${id}`, `library:own_book_delete_failed:${id}`, `library:shelf_rebuild_io:${id}`, `store:store_timeout:${id}`,
    "library:story_empty:short", "library:story_empty:0123456789ABCDEF0123456789ABCDEF", `library:story_empty:${id}:x`, "library:story_empty:", "library:story_bogus"]) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail })?.detail, undefined, detail);
  }
});

test("Slice 647: store:prices_missing may end with one to four price groups, store:buy_ask_failed with a catalogue id, nothing else takes a third part", () => {
  const id = "0123456789abcdef0123456789abcdef";
  for (const detail of ["store:prices_missing", "store:prices_missing:standard", "store:prices_missing:alpha+beta+gamma+delta", "store:prices_missing:none",
    "store:buy_ask_failed", `store:buy_ask_failed:${id}`, "store:billing_error"]) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail })?.detail, detail, detail);
  }
  for (const detail of ["store:prices_missing:a+b+c+d+e", "store:prices_missing:Has Space", "store:prices_missing:", "store:prices_missing:a++b", `store:prices_missing:${"x".repeat(25)}`,
    "store:buy_ask_failed:short", `store:buy_ask_failed:${id.toUpperCase()}`, `store:buy_ask_failed:${id}:x`, "store:billing_error:standard", `store:store_timeout:${id}`]) {
    assert.equal(parseEvent({ ...noBook, name: "fallback", detail })?.detail, undefined, detail);
  }
  assert.ok(FALLBACK_REASONS.includes("buy_ask_failed"));
});

test("Slice 647: prices_shown takes live or saved and a try from 1 to 9, prices_recovered a fallback reason and a store code, both with no book", () => {
  const event = (name, detail, extra = {}) => parseEvent({ ...noBook, name, detail, ...extra });
  for (const detail of ["live:1", "saved:1", "live:9"]) {
    assert.equal(event("prices_shown", detail)?.detail, detail, detail);
  }
  for (const detail of ["live:0", "live:10", "cached:1", "live", "live:01", "live:1:2", ""]) {
    assert.equal(event("prices_shown", detail), null, detail);
  }
  for (const detail of ["billing_error:2", "prices_missing:-1", "store_failed:0", "billing_error:1000000"]) {
    assert.equal(event("prices_recovered", detail)?.detail, detail, detail);
  }
  for (const detail of ["made_up:2", "billing_error:-2", "billing_error:1000001", "billing_error", "billing_error:1.5", "billing_error:02"]) {
    assert.equal(event("prices_recovered", detail), null, detail);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "prices_shown", detail: "live:1" }), null); // an event with a book is refused: a price read is no book's
});

test("Slice 574: a Windows store row is the Worker's own, so an app's batch can never write one", () => {
  const fromApp = { name: "store", book: "none", language: "und", source: "sub_monthly", hasRecording: false, version: "1.42.0", platform: "windows", day: "2026-12-10", sampleRate: 1, detail: "windows.subscribed.paid" };
  assert.equal(parseEvent(fromApp), null);
});

// ---- Slice 523: a purchase count's id is counted once ----
const BUY_ID = "fedcba9876543210fedcba9876543210";

function kvStore({ failGet = false, failPut = false } = {}) {
  const keys = new Map();
  return {
    keys,
    get: async (key) => {
      if (failGet) throw new Error("kv down");
      return keys.get(key) ?? null;
    },
    put: async (key, value, options) => {
      if (failPut) throw new Error("kv down");
      keys.set(key, { value, ttl: options.expirationTtl });
    },
  };
}

test("Slice 523: a resent purchase id is dropped, and the key expires", async () => {
  const env = { ...betaRecorder(), STORE_DEDUP: kvStore() };
  const batch = { events: [{ ...purchaseEvent, id: BUY_ID }] };
  await handleEvents(postTo("/api/events", batch), env, on);
  await handleEvents(postTo("/api/events", batch), env, on);
  assert.equal(env.production.length, 1);
  assert.ok([...env.STORE_DEDUP.keys.values()].every((k) => k.ttl > 0));
});

test("Slice 523: the same id twice in one batch counts once", async () => {
  const env = { ...betaRecorder(), STORE_DEDUP: kvStore() };
  const one = { ...purchaseEvent, id: BUY_ID };
  await handleEvents(postTo("/api/events", { events: [one, one] }), env, on);
  assert.equal(env.production.length, 1);
});

test("Slice 523: an unverified row then its real-sale answer with the same id counts once in each dataset", async () => {
  const env = { ...betaRecorder(), STORE_DEDUP: kvStore() };
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID, unverified: true }] }), env, on);
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID }] }), env, on);
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID, unverified: true }] }), env, on);
  assert.equal(env.beta.length, 1);
  assert.equal(env.production.length, 1);
});

test("Slice 523: a real sale then a resent unverified row with the same id counts once in each dataset", async () => {
  const env = { ...betaRecorder(), STORE_DEDUP: kvStore() };
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID }] }), env, on);
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID, unverified: true }] }), env, on);
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID, unverified: true }] }), env, on);
  assert.equal(env.production.length, 1);
  assert.equal(env.beta.length, 1);
});

test("Slice 523: the same id first sent to the beta route, then as a real sale, still counts once in production", async () => {
  const env = { ...betaRecorder(), STORE_DEDUP: kvStore() };
  await handleEvents(postTo("/api/events/beta", { events: [{ ...purchaseEvent, id: BUY_ID }] }), env, on);
  await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID }] }), env, on);
  await handleEvents(postTo("/api/events/beta", { events: [{ ...purchaseEvent, id: BUY_ID }] }), env, on);
  assert.equal(env.beta.length, 1);
  assert.equal(env.production.length, 1);
});

test("Slice 523: without the binding, with a broken one, or with a missing or malformed id every count is written as before", async () => {
  const batch = { events: [{ ...purchaseEvent, id: BUY_ID }, { ...purchaseEvent, id: BUY_ID }, { ...purchaseEvent }, { ...purchaseEvent, id: "not-an-id" }, { ...purchaseEvent, id: "not-an-id" }] };
  const none = betaRecorder();
  await handleEvents(postTo("/api/events", batch), none, on);
  assert.equal(none.production.length, 5);
  for (const broken of [kvStore({ failGet: true }), kvStore({ failPut: true })]) {
    const env = { ...betaRecorder(), STORE_DEDUP: broken };
    await handleEvents(postTo("/api/events", { events: [{ ...purchaseEvent, id: BUY_ID }] }), env, on);
    assert.equal(env.production.length, 1);
  }
});

test("Slice 523: an id on a count that is not a purchase is ignored", async () => {
  const env = { ...recorder(), STORE_DEDUP: kvStore() };
  await handleEvents(post({ events: [{ ...shelfEvent, id: BUY_ID }, { ...shelfEvent, id: BUY_ID }] }), env, on);
  assert.equal(env.points.length, 2);
  assert.equal(env.STORE_DEDUP.keys.size, 0);
});

// ---- Slice 623: a tester install's whole batch goes to beta ----
test("a production-route batch flagged tester writes every count to beta and none to production", async () => {
  const env = betaRecorder();
  const purchase = { ...shelfEvent, name: "purchase", detail: "book.shown" };
  const response = await handleEvents(postTo("/api/events", { schemaVersion: 1, tester: true, events: [shelfEvent, purchase] }), env, on);
  assert.equal(response.status, 204);
  assert.equal(env.production.length, 0);
  assert.equal(env.beta.length, 2);
});

test("a beta-route batch with purchase counts never writes DINO_USAGE", async () => {
  const env = betaRecorder();
  const purchase = { ...shelfEvent, name: "purchase", detail: "book.started" };
  await handleEvents(postTo("/api/events/beta", { schemaVersion: 1, events: [purchase, { ...purchase, detail: "book.bought", test: true }] }), env, on);
  assert.equal(env.production.length, 0);
  assert.equal(env.beta.length, 2);
});

test("a batch without the tester flag still goes to production", async () => {
  const env = betaRecorder();
  await handleEvents(postTo("/api/events", { schemaVersion: 1, events: [shelfEvent] }), env, on);
  assert.equal(env.production.length, 1);
  assert.equal(env.beta.length, 0);
});

test("Slice 622: a premade_audio fallback keeps textVersion and packVersion as double9 and double10, every other event drops them", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "fallback", detail: "premade_audio:text_mismatch", count: 1, textVersion: 21, packVersion: 1 },
    { ...shelfEvent, name: "fallback", detail: "premade_audio:text_mismatch", count: 1, textVersion: -3, packVersion: 1.5 },
    { ...shelfEvent, name: "fallback", detail: "store:billing_error", count: 1, textVersion: 21, packVersion: 1 },
    { ...shelfEvent, name: "read_voice", detail: "partial", count: 8, textVersion: 21, packVersion: 1 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(8, 10)), [[21, 1], [], [], []]);
});

test("Slice 572: a premade_audio fallback keeps missedPosition as double11 (a whole number), every other event and a malformed one drop it", async () => {
  const env = recorder();
  const events = [
    { ...shelfEvent, name: "fallback", detail: "premade_audio:text_mismatch", count: 1, textVersion: 21, packVersion: 5, missedPosition: 17 },
    { ...shelfEvent, name: "fallback", detail: "premade_audio:no_clip", count: 1, missedPosition: 0 },
    { ...shelfEvent, name: "fallback", detail: "premade_audio:text_mismatch", count: 1, textVersion: 21, packVersion: 5, missedPosition: -4 },
    { ...shelfEvent, name: "fallback", detail: "premade_audio:text_mismatch", count: 1, textVersion: 21, packVersion: 5, missedPosition: "17" },
    { ...shelfEvent, name: "fallback", detail: "store:billing_error", count: 1, missedPosition: 17 },
    { ...shelfEvent, name: "read_voice", detail: "partial", count: 8, missedPosition: 17 },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(8, 11)), [[21, 5, 17], [-1, -1, 0], [21, 5, -1], [21, 5, -1], [], []]);
});

const PLAY_COUNTS = ["book_first_finish", "book_replayed", "book_started_month"];

test("Slice 643: the three play counts are accepted for a store book only, with no detail", async () => {
  const env = recorder();
  const events = PLAY_COUNTS.flatMap((name) => [
    { ...shelfEvent, name },
    { ...ownEvent, name },
    { ...shelfEvent, name, detail: "x" },
  ]);
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.blobs[0]), PLAY_COUNTS);
});

test("Slice 643: the rollup files each play count under its own metric from the downloads query, test builds excluded", async () => {
  const line = (name, value, version = "1.130.0") => ({ day: "2026-12-14", book: BOOK, platform: "android", form: "phone", version, name, value });
  const downloads = [line("store_download", 7), line("book_first_finish", 3), line("book_replayed", 2), line("book_started_month", 5), line("book_replayed", 40, "99.0.0")];
  const inserted = [];
  const statement = (sql) => ({
    sql,
    args: [],
    bind(...args) { this.args = args; return this; },
    async all() { return { results: [] }; },
    async run() { return {}; },
  });
  const db = {
    prepare: statement,
    async batch(statements) {
      for (const s of statements) if (s.sql.startsWith("INSERT INTO daily_stats")) inserted.push(...JSON.parse(s.args[0]));
    },
  };
  const bodies = [];
  const fetchFn = async (_url, init) => {
    bodies.push(init.body);
    return new Response(JSON.stringify({ data: init.body.includes("store_download") ? downloads : [] }), { status: 200 });
  };
  await runRollup({ STATS: db, CF_ANALYTICS_READ_TOKEN: "t", ANALYTICS_ACCOUNT_ID: "a" }, Date.UTC(2026, 11, 14, 14), fetchFn);
  assert.deepEqual(inserted.map((r) => [r.metric, r.value]), [["downloads", 7], ["first_finish", 3], ["replayed", 2], ["started_month", 5]]);
  const playQuery = bodies.filter((sql) => sql.includes("book_first_finish"));
  assert.equal(playQuery.length, 1, "the play counts cost no query of their own");
  for (const name of PLAY_COUNTS) assert.ok(playQuery[0].includes(`'${name}'`), name);
});

// ---- Slice 724 part D: Settings, Sonos link, music and playlist counts ---------------------------------------------------
test("Slice 724 D: the Sonos link screen, its Connect press and the new settings are accepted with their closed values and no other", () => {
  assert.notEqual(parseEvent({ ...noBook, name: "screen", detail: "sonos_link:shown" }), null);
  assert.notEqual(parseEvent({ ...noBook, name: "tap", detail: "sonos_link:connect" }), null);
  assert.notEqual(parseEvent({ ...noBook, name: "tap", detail: "corner_playlists:reorder" }), null);
  const good = {
    new_books_notification: ["on", "off"], music_choice: ["dino_and_mine", "only_mine"], music_mode: ["play_next", "repeat_same"], music_track: ["on", "off"],
    music_repeat_track: ["picked"], music_playlist: ["reset"], music_own: ["added", "removed"], playlist_lock_screen: ["on", "off"],
  };
  for (const [setting, values] of Object.entries(good)) {
    for (const value of values) assert.notEqual(parseEvent({ ...noBook, name: "setting_changed", detail: `${setting}:${value}` }), null, `${setting}:${value}`);
    for (const value of ["", "maybe", "My song.mp3"]) assert.equal(parseEvent({ ...noBook, name: "setting_changed", detail: `${setting}:${value}` }), null, `${setting}:${value}`);
  }
});

// ---- Slice 724 part B: the rate popup's screen and its three choices ----
test("Slice 724 B: the rate popup screen and each of its choices are accepted as screen and tap details", async () => {
  const noBookEvent = { ...shelfEvent, book: "none", source: "none" };
  const events = [
    { ...noBookEvent, name: "screen", detail: "rate_popup:shown" },
    ...["rate", "not_now", "never"].map((control) => ({ ...noBookEvent, name: "tap", detail: `rate_popup:${control}` })),
  ];
  const env = recorder();
  assert.equal((await handleEvents(post({ events }), env, on)).status, 204);
  assert.equal(env.points.length, events.length);
  assert.equal(parseEvent({ ...noBookEvent, name: "tap", detail: "rate_popup:dismissed" }), null);
});

// ---- Slice 827: the "Rate Dino" row in Settings ----
test("Slice 827: a tap on the Rate Dino row is accepted on the Settings screen and nowhere made up", async () => {
  const noBookEvent = { ...shelfEvent, book: "none", source: "none" };
  const env = recorder();
  assert.equal((await handleEvents(post({ events: [{ ...noBookEvent, name: "tap", detail: "corner_settings:rate_dino" }] }), env, on)).status, 204);
  assert.equal(env.points.length, 1);
  assert.equal(parseEvent({ ...noBookEvent, name: "tap", detail: "corner_settings:rate_dinos" }), null);
});

// ---- Slice 724 part A: the new-books pop-up's presses and the origin of the book page that follows ----
test("Slice 724 A: the new-books pop-up presses are accepted and a book page may carry the origin new_books", async () => {
  const noBookEvent = { ...shelfEvent, book: "none", source: "none" };
  const events = ["book", "more", "main", "back"].map((control) => ({ ...noBookEvent, name: "tap", detail: `new_books:${control}` }));
  const pages = ["", "new_books", "preview_end"].map((detail) => ({ ...shelfEvent, name: "book_page_opened", detail })); // Slice 775: preview_end = the page "For grown-ups" opened
  const env = recorder();
  assert.equal((await handleEvents(post({ events: [...events, ...pages] }), env, on)).status, 204);
  assert.equal(env.points.length, events.length + pages.length);
  assert.equal(parseEvent({ ...noBookEvent, name: "tap", detail: "new_books:dismissed" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "book_page_opened", detail: "somewhere" }), null);
});

// ---- Slice 775 part D: what a paid book's page showed about buying it, and what "Thank you!" led to ----
test("Slice 775 D: book_offer_state and after_purchase_choice take only their closed words, about a store book", async () => {
  const offers = ["buy", "offer", "plus_only", "connect"].map((detail) => ({ ...shelfEvent, name: "book_offer_state", detail }));
  const choices = ["shelf", "store"].map((detail) => ({ ...shelfEvent, name: "after_purchase_choice", detail }));
  const env = recorder();
  assert.equal((await handleEvents(post({ events: [...offers, ...choices] }), env, on)).status, 204);
  assert.equal(env.points.length, offers.length + choices.length);
  assert.equal(parseEvent({ ...shelfEvent, name: "book_offer_state", detail: "cant_buy" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "book_offer_state", detail: "" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "after_purchase_choice", detail: "lock" }), null);
  assert.equal(parseEvent({ ...shelfEvent, name: "after_purchase_choice", book: "none", source: "none", detail: "shelf" }), null); // both are about a book
});

// ---- Slice 806 part D: a book that needs a newer app ----
test("Slice 806 D: needs_app_update_shown and needs_app_update_tapped take only their places, about a store book", async () => {
  const names = ["needs_app_update_shown", "needs_app_update_tapped"];
  const events = names.flatMap((name) => ["store_card", "book_page", "shelf"].map((detail) => ({ ...shelfEvent, name, detail })));
  const env = recorder();
  assert.equal((await handleEvents(post({ events }), env, on)).status, 204);
  assert.equal(env.points.length, events.length);
  for (const name of names) {
    for (const detail of ["", "settings"]) assert.equal(parseEvent({ ...shelfEvent, name, detail }), null, `${name} ${detail}`);
    assert.equal(parseEvent({ ...shelfEvent, name, book: "none", source: "none", detail: "shelf" }), null, `${name} about no book`);
  }
});

// ---- Slice 775 part E: the book page's Amazon row ----
test("Slice 775 E: paperback_shown and paperback_opened take only a story language, about a store book", async () => {
  const names = ["paperback_shown", "paperback_opened"];
  const events = names.flatMap((name) => ["en", "de", "fa"].map((detail) => ({ ...shelfEvent, name, detail })));
  const env = recorder();
  assert.equal((await handleEvents(post({ events }), env, on)).status, 204);
  assert.equal(env.points.length, events.length);
  for (const name of names) {
    for (const detail of ["", "xx", "https://www.amazon.de/dp/B0TEST0001"]) assert.equal(parseEvent({ ...shelfEvent, name, detail }), null, `${name} ${detail}`);
    assert.equal(parseEvent({ ...shelfEvent, name, book: "none", source: "none", detail: "en" }), null, `${name} about no book`);
  }
});

// ---- Slice 724 part C: the store's presses ----
test("Slice 724 C: the store's plan, link, All books and filter presses are accepted as tap details", async () => {
  const noBookEvent = { ...shelfEvent, book: "none", source: "none" };
  const controls = ["plus_yearly", "plus_monthly", "plus_continue", "terms", "privacy", "manage_subscription", "all_books_open", "all_books_close", "filter_open", "filter_clear", "like_see_all"];
  const events = controls.map((control) => ({ ...noBookEvent, name: "tap", detail: `corner_store:${control}` }));
  const env = recorder();
  assert.equal((await handleEvents(post({ events }), env, on)).status, 204);
  assert.equal(env.points.length, events.length);
  assert.equal(parseEvent({ ...noBookEvent, name: "tap", detail: "corner_store:plus_weekly" }), null);
});

// ---- Slice 754 part E: whose fault a store failure was, and what the shop showed ----
const NO_BOOK_EVENT = { ...shelfEvent, book: "none", source: "none" };
const STORE_FAILURE = { ...NO_BOOK_EVENT, name: "fallback", detail: "store:store_timeout", count: 1 };
const CALL_FACTS = { failSource: "our_server", failSite: "book_list", httpStatus: 503, network: "wifi", tryNo: 2, elapsedMs: 10_000 };
const CALL_COLUMNS = [1, 2, 503, 2, 2, 10_000];

test("Slice 754 E1: a store fallback keeps who was asked in double12-double17 and writes -1 in the audio columns 9-11, never moving either", async () => {
  const env = recorder();
  await handleEvents(post({ events: [{ ...STORE_FAILURE, ...CALL_FACTS }, { ...STORE_FAILURE, ...CALL_FACTS, detail: "store:billing_error", deviceCount: 900010, failSource: "apple", failSite: "prices", httpStatus: -1, textVersion: 21, packVersion: 1, missedPosition: 4 }] }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(8)), [[-1, -1, -1, ...CALL_COLUMNS], [-1, -1, -1, 3, 9, -1, 2, 2, 10_000]]);
  assert.equal(env.points[1].doubles[3], 900010);
});

test("Slice 754 E1: a row with none of the new facts keeps today's length: an older app's store failure, an audio fallback, every other event", async () => {
  const env = recorder();
  const events = [
    STORE_FAILURE,
    { ...shelfEvent, name: "fallback", detail: "premade_audio:text_mismatch", count: 1, textVersion: 21, packVersion: 5, missedPosition: 17, ...CALL_FACTS },
    { ...shelfEvent, ...CALL_FACTS, ownedUnread: true },
    { ...shelfEvent, name: "purchase", detail: "book.started", ...CALL_FACTS },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.length), [8, 11, 8, 8]);
  assert.deepEqual(env.points[1].doubles.slice(8), [21, 5, 17]);
});

test("Slice 754 E1: a malformed fact is dropped from the row, never the event, and a field this Worker does not know is ignored", async () => {
  const env = recorder();
  const events = [
    { ...STORE_FAILURE, failSource: "the moon", failSite: "https://x", httpStatus: 42, network: "5g", tryNo: -1, elapsedMs: "10" },
    { ...STORE_FAILURE, ...CALL_FACTS, failSource: "the moon", httpStatus: 600, elapsedMs: 1.5 },
    { ...STORE_FAILURE, ...CALL_FACTS, aFieldOfALaterApp: "x" },
  ];
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(8)), [[], [-1, -1, -1, 0, 2, -1, 2, 2, -1], [-1, -1, -1, ...CALL_COLUMNS]]);
});

test("Slice 754 E1: the stored positions of the call lists never move", () => {
  assert.deepEqual(STORE_CALL_SOURCES, ["our_server", "google", "apple", "microsoft", "app"]);
  assert.deepEqual(STORE_CALL_SITES.slice(0, 15), ["other", "book_list", "cover", "inside_picture", "book_file", "book_update", "saved_list", "shop_page", "prices", "owned", "buy", "redeem", "manage", "plan_end", "acknowledge"]);
  assert.deepEqual(STORE_CALL_NETWORKS, ["offline", "wifi", "cellular", "ethernet", "other"]);
});

test("Slice 754 E6: a purchase whose sheet opened with ownership unread writes 1 in double18 only", async () => {
  const env = recorder();
  const purchase = { ...shelfEvent, name: "purchase", detail: "book.started" };
  await handleEvents(post({ events: [{ ...purchase, ownedUnread: true }, { ...purchase, ownedUnread: "yes" }, purchase] }), env, on);
  assert.deepEqual(env.points.map((p) => p.doubles.slice(8)), [[-1, -1, -1, 0, 0, -1, 0, -1, -1, 1], [], []]);
  assert.ok(env.points[0].doubles.length <= 20);
});

test("Slice 754 E3: the shop's four counts are accepted about no book, from their closed lists only", async () => {
  const good = {
    store_list: ["live:<0.5", "saved:1-2", "none:>20"],
    store_offer: ["buy", "loading", "unpriced", "blocked", "not_sold"],
    payments_blocked: ["android", "ios", "windows"],
    purchase_finishing: ["shown:book", "listed:plan", "ruled_out:book"],
  };
  const bad = { store_list: ["", "live", "live:3", "old:1-2"], store_offer: ["", "bought"], payments_blocked: ["", "google"], purchase_finishing: ["shown", "shown:book:x", "done:book"] };
  const env = recorder();
  const events = Object.entries(good).flatMap(([name, details]) => details.map((detail) => ({ ...NO_BOOK_EVENT, name, detail })));
  await handleEvents(post({ events }), env, on);
  assert.deepEqual(env.points.map((p) => p.blobs[8]), events.map((e) => e.detail));
  assert.ok(env.points.every((p) => p.doubles.length === 8));
  for (const [name, details] of Object.entries(bad)) for (const detail of details) assert.equal(parseEvent({ ...NO_BOOK_EVENT, name, detail }), null, `${name} ${detail}`);
  for (const [name, details] of Object.entries(good)) assert.equal(parseEvent({ ...shelfEvent, name, detail: details[0] }), null, `${name} about a book`);
});

// ---- Slice 776 part A: the store search counts carry an outcome only ----
test("Slice 776 A4: store_search takes found or nothing about no book, and store_search_tapped an author (no book) or a story (its book)", async () => {
  const noBook = { ...shelfEvent, book: "none", source: "none" };
  const good = [{ ...noBook, name: "store_search", detail: "found" }, { ...noBook, name: "store_search", detail: "nothing" }, { ...noBook, name: "store_search_tapped", detail: "author" }, { ...shelfEvent, name: "store_search_tapped", detail: "story" }];
  const env = recorder();
  assert.equal((await handleEvents(post({ events: good }), env, on)).status, 204);
  assert.equal(env.points.length, good.length);
  for (const typed of ["", "moon", "ash", "اش", "found nothing"]) {
    assert.equal(parseEvent({ ...noBook, name: "store_search", detail: typed }), null, `store_search ${typed}`);
    assert.equal(parseEvent({ ...noBook, name: "store_search_tapped", detail: typed }), null, `store_search_tapped ${typed}`);
  }
  assert.equal(parseEvent({ ...shelfEvent, name: "store_search", detail: "found" }), null, "a search names no book");
  assert.equal(parseEvent({ ...shelfEvent, name: "store_search_tapped", detail: "author" }), null, "an author has no book");
  assert.equal(parseEvent({ ...noBook, name: "store_search_tapped", detail: "story" }), null, "a story names its book");
});

test("Slice 776 A4: store_search_opened takes the field that was tapped, about no book", () => {
  const noBook = { ...shelfEvent, book: "none", source: "none", name: "store_search_opened" };
  for (const detail of ["home", "all_books"]) assert.notEqual(parseEvent({ ...noBook, detail }), null, detail);
  for (const detail of ["", "book_page", "moon"]) assert.equal(parseEvent({ ...noBook, detail }), null, detail);
  assert.equal(parseEvent({ ...shelfEvent, name: "store_search_opened", detail: "home" }), null, "opening the search names no book");
  assert.notEqual(parseEvent({ ...noBook, name: "shop_language_pick", detail: "search:saved" }), null, "the search page's language button");
});

// ---- Slice 776 part B: the author page counts carry a place or a sort, never a name ----
test("Slice 776 B3: author_opened takes search, book_page or more_by and author_sorted popular, newest or a_z, about no book", async () => {
  const noBook = { ...shelfEvent, book: "none", source: "none" };
  const good = [
    ...["search", "book_page", "more_by"].map((detail) => ({ ...noBook, name: "author_opened", detail })),
    ...["popular", "newest", "a_z"].map((detail) => ({ ...noBook, name: "author_sorted", detail })),
  ];
  const env = recorder();
  assert.equal((await handleEvents(post({ events: good }), env, on)).status, 204);
  assert.equal(env.points.length, good.length);
  for (const typed of ["", "Aesop", "a-z", "A_Z", "home", "oldest"]) {
    assert.equal(parseEvent({ ...noBook, name: "author_opened", detail: typed }), null, `author_opened ${typed}`);
    assert.equal(parseEvent({ ...noBook, name: "author_sorted", detail: typed }), null, `author_sorted ${typed}`);
  }
  assert.equal(parseEvent({ ...noBook, name: "author_opened", detail: "a_z" }), null, "a sort is not a place");
  assert.equal(parseEvent({ ...noBook, name: "author_sorted", detail: "search" }), null, "a place is not a sort");
  assert.equal(parseEvent({ ...shelfEvent, name: "author_opened", detail: "search" }), null, "an author page names no book");
  assert.equal(parseEvent({ ...shelfEvent, name: "author_sorted", detail: "newest" }), null, "a sort names no book");
});
