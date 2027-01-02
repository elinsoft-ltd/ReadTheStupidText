// Run: node --test worker/sonos-reporting.test.mjs (Slice 436 A2: Sonos play reports at /sonos/v2.0/timePlayed).
import test from "node:test";
import assert from "node:assert/strict";

import { readFileSync } from "node:fs";

import { serveObject } from "./downloads.ts";
import { runFirst, stripJsonc } from "./jsonc-run-first.mjs";
import { MAX_COUNTED_PER_REQUEST, SONOS_REPORTING_BASES, SONOS_REPORTING_PATH, countedSeconds, handleSonosReporting, isSonosReportingPath, parseReports, reportShape } from "./sonos-reporting.ts";

const ID_A = "7d0e5a4e000040008000000000000001";

function bucket() {
  const folder = `dinoreader/stories/${ID_A}/`;
  const objects = new Map([
    [`${folder}meta.json`, Buffer.from(JSON.stringify({ schemaVersion: 1, title: "A", language: "en", version: 2, added: "2026-11-01", audio: { en: { version: 3, bytes: 3, listenSeconds: 540 } } }))],
    [`${folder}story-v2.dino`, Buffer.from("pkg")], [`${folder}cover.jpg`, Buffer.from("jpg")],
    [`${folder}audio-en-v3.zip`, Buffer.from("zip")], [`${folder}listen-en-v3.m4a`, Buffer.from("m4a")],
  ]);
  return {
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { return objects.has(key) ? { size: objects.get(key).length, httpEtag: '"e"' } : null; },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"e"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}

function usageOf(enabled = true) {
  const points = [];
  return { points, usage: { dataset: { writeDataPoint: (point) => points.push(point) }, telemetryEnabled: async () => enabled } };
}

async function report(body, usage, method = "POST") {
  const init = { method, body: method === "POST" ? (typeof body === "string" ? body : JSON.stringify(body)) : undefined };
  return handleSonosReporting(new Request("https://dino.test/sonos/v2.0/timePlayed", init), { DOWNLOADS: bucket() }, "", serveObject, usage);
}

const item = (type, millis, id = `track:en:${ID_A}`) => ({ objectId: id, type, durationPlayedMillis: millis });

test("the path is /sonos/v2.0/timePlayed", () => {
  assert.equal(isSonosReportingPath("/sonos/v2.0/timePlayed"), true);
  assert.equal(isSonosReportingPath("/sonos/timePlayed"), false);
  assert.equal(isSonosReportingPath("/sonos"), false);
});

test("Slice 467: /sonos/v2 and /sonos/v2.0 both serve timePlayed and answer GET/HEAD on the base", async () => {
  for (const base of ["/sonos/v2", "/sonos/v2.0"]) {
    assert.equal(isSonosReportingPath(`${base}/timePlayed`), true, base);
    for (const path of [base, `${base}/`]) {
      assert.equal(isSonosReportingPath(path), true, path);
      for (const method of ["GET", "HEAD"]) {
        const response = await handleSonosReporting(new Request(`https://dino.test${path}`, { method }), { DOWNLOADS: bucket() }, "", serveObject);
        assert.equal(response.status, 200, `${method} ${path}`);
        assert.equal(await response.text(), "");
      }
      assert.equal((await handleSonosReporting(new Request(`https://dino.test${path}`, { method: "POST", body: "{}" }), { DOWNLOADS: bucket() }, "", serveObject)).status, 405);
    }
  }
  assert.equal(isSonosReportingPath("/sonos/v3"), false);
  assert.equal(isSonosReportingPath("/sonos/v2/other"), false);
});

test("Slice 467: a final report POSTed to /sonos/v2/timePlayed counts like the v2.0 one", async () => {
  const { points, usage } = usageOf();
  const body = JSON.stringify({ items: [item("final", 120_000)] });
  const response = await handleSonosReporting(new Request("https://dino.elinsoft.co.uk/sonos/v2/timePlayed", { method: "POST", body }), { DOWNLOADS: bucket() }, "", serveObject, usage);
  assert.equal(response.status, 200);
  assert.equal(points.length, 1);
  assert.equal((await handleSonosReporting(new Request("https://dino.elinsoft.co.uk/sonos/v2/timePlayed", { method: "POST", body: "" }), { DOWNLOADS: bucket() }, "", serveObject)).status, 400);
});

test("a final report of 30 s or more is one reported row with the played seconds", async () => {
  const { points, usage } = usageOf();
  const response = await report({ items: [item("final", 120_000)] }, usage);
  assert.equal(response.status, 200);
  assert.equal(points.length, 1);
  assert.equal(points[0].blobs[0], "book_listened");
  assert.equal(points[0].blobs[1], ID_A);
  assert.equal(points[0].blobs[2], "en");
  assert.equal(points[0].blobs[6], "sonos");
  assert.equal(points[0].blobs[8], "reported");
  assert.equal(points[0].doubles[4], 120);
});

test("the seconds are capped at the book's length", async () => {
  const { points, usage } = usageOf();
  await report({ items: [item("final", 99_000_000)] }, usage);
  assert.equal(points[0].doubles[4], 540);
});

const skipsOf = (points) => points.filter((point) => point.blobs[0] === "sonos_fault").map((point) => point.blobs[8]);
const playsOf = (points) => points.filter((point) => point.blobs[0] === "book_listened");

test("update reports and short plays count no play, and a telemetry-off switch writes no row at all", async () => {
  const one = usageOf();
  assert.equal((await report({ items: [item("update", 300_000), item("final", 29_999)] }, one.usage)).status, 200);
  assert.equal(playsOf(one.points).length, 0);
  const off = usageOf(false);
  assert.equal((await report({ items: [item("final", 300_000), item("update", 300_000)] }, off.usage)).status, 200);
  assert.equal(off.points.length, 0);
});

test("an unknown or malformed item is skipped: the valid reports around it count and the answer is 200", async () => {
  const { points, usage } = usageOf();
  const response = await report({ items: [item("final", 60_000), item("final", 60_000, "track:en:nope"), { type: "final", objectId: `track:en:${ID_A}` }, "junk", item("final", 90_000)] }, usage);
  assert.equal(response.status, 200);
  assert.deepEqual(playsOf(points).map((point) => point.doubles[4]), [60, 90]);
  assert.deepEqual(skipsOf(points).sort(), ["report_skipped:no_played_time", "report_skipped:other_type", "report_skipped:unknown_book"]);
});

for (const [reason, skippedItem] of [
  ["update_only", item("update", 300_000)],
  ["other_type", item("paused", 300_000)],
  ["no_id", { type: "final", durationPlayedMillis: 60_000 }],
  ["no_played_time", { type: "final", objectId: `track:en:${ID_A}` }],
  ["too_short", item("final", 29_999)],
  ["unknown_book", item("final", 60_000, "track:en:nope")],
]) {
  test(`Slice 771 F3: a report skipped as ${reason} is one sonos_fault row with its reason and nothing that names a book or a home`, async () => {
    const { points, usage } = usageOf();
    assert.equal((await report({ items: [skippedItem] }, usage)).status, 200);
    assert.equal(points.length, 1);
    const [name, book, language] = points[0].blobs;
    assert.deepEqual([name, book, language, points[0].blobs[6], points[0].blobs[8]], ["sonos_fault", "", "", "sonos", `report_skipped:${reason}`]);
    assert.ok(!JSON.stringify(points).includes("track:"));
  });
}

test("Slice 771 F3: a counted play adds no other row, and 50 skipped reports in one request write one row per reason", async () => {
  const played = usageOf();
  await report({ items: [item("final", 30_000)] }, played.usage);
  assert.deepEqual(played.points.map((point) => point.blobs[0]), ["book_listened"]);
  const many = usageOf();
  await report({ items: Array.from({ length: 50 }, (_, index) => item(index % 2 === 0 ? "update" : "final", 1000)) }, many.usage);
  assert.deepEqual(skipsOf(many.points).sort(), ["report_skipped:too_short", "report_skipped:update_only"]);
  assert.equal(many.points.length, 2);
});

test("Slice 771 F3: each request logs the item count, type values and field names, never an id, a token or a value", async (t) => {
  const lines = [];
  t.mock.method(console, "log", (line) => lines.push(line));
  const secret = "Sonos_HOME_ONE_abc123";
  const items = [{ ...item("final", 61_234), reportId: "r-77", mediaUrl: "https://dino.test/a?token=t0k3n" }, { type: secret, [secret]: 1 }, "junk", { householdId: secret }];
  await report({ items }, usageOf().usage);
  assert.deepEqual(lines, ["sonos report: items=4 types=final,other fields=objectId,type,durationPlayedMillis,reportId,mediaUrl,other,householdId media=our_host_other_path,none"]);
  const wide = Object.fromEntries(Array.from({ length: 676 }, (_, index) => [String.fromCharCode(97 + Math.floor(index / 26), 97 + (index % 26)), 1]));
  assert.equal(reportShape({ items: [wide] }).split("fields=")[1].split(",").length, 30, "a made-up body cannot fill the log");
});

test("a final report with only the track's length counts nothing: only durationPlayedMillis is a played time", async () => {
  const { points, usage } = usageOf();
  const response = await report({ items: [{ objectId: `track:en:${ID_A}`, type: "final", durationMillis: 540_000, duration: 540, positionMillis: 540_000 }] }, usage);
  assert.equal(response.status, 200);
  assert.equal(playsOf(points).length, 0);
});

test("the documented cloud queue shape (id, reportId, mediaUrl) is read", async () => {
  const { points, usage } = usageOf();
  const queueItem = { reportId: "0e5614b9-fcc7-4eec-b087-1892b7e64fa6", id: `track:en:${ID_A}`, mediaUrl: "http://media.example.com/a.m4a", type: "final", positionMillis: 500, durationPlayedMillis: 45_000 };
  assert.equal((await report({ items: [queueItem] }, usage)).status, 200);
  assert.equal(points.length, 1);
  assert.equal(points[0].doubles[4], 45);
});

test("one request writes at most MAX_COUNTED_PER_REQUEST rows", async () => {
  const { points, usage } = usageOf();
  await report({ items: Array.from({ length: 20 }, (_, index) => item("final", 60_000 + index)) }, usage);
  assert.equal(points.length, MAX_COUNTED_PER_REQUEST);
});

test("a repeated reportId counts once: inside one request and on a Sonos retry (Cache API memory)", async () => {
  const kept = new Map();
  globalThis.caches = { default: { match: async (key) => kept.get(key.url), put: async (key, response) => void kept.set(key.url, response) } };
  try {
    const { points, usage } = usageOf();
    const withId = (reportId) => ({ ...item("final", 60_000), reportId });
    await report({ items: [withId("r1"), withId("r1")] }, usage);
    assert.equal(points.length, 1, "twice in one request");
    await report({ items: [withId("r1"), withId("r2")] }, usage);
    assert.equal(points.length, 2, "the retried r1 is skipped, r2 is new");
    assert.match([...kept.values()][0].headers.get("Cache-Control"), /max-age=\d{5,}/);
  } finally {
    delete globalThis.caches;
  }
});

// Slice 771 G2: the report a real player sent on 2026-12-30 (made-up numbers): no id and no reportId, only the address and the clock fields.
const LISTEN = `/api/stories/${ID_A}/listen/en`;
const MEDIA = `/sonos/media/en/${ID_A}.m4a`;
const played = (mediaUrl, more = {}) => ({ mediaUrl, type: "final", positionMillis: 342_000, positionMillisAtSegmentStart: 300_000, durationPlayedMillis: 48_000, timeSincePlaybackMillis: 48_900, ...more });

for (const [form, address] of [
  ["a free book's listening address", `https://dino.elinsoft.co.uk${LISTEN}?v=3`],
  ["the listening address of an older take", `https://dino.elinsoft.co.uk${LISTEN}?v=2&t=1`],
  ["the listening address on the older host", `https://dinoreader.sirous.uk${LISTEN}?v=3`],
  ["the listening address under /dino", `https://dino.test/dino${LISTEN}?v=3`],
  ["the media address", `https://dino.elinsoft.co.uk${MEDIA}`],
  ["the media address under /dino", `https://dino.test/dino${MEDIA}`],
]) {
  test(`Slice 771 G2: a finished play with no id is counted from ${form}`, async () => {
    const { points, usage } = usageOf();
    assert.equal((await report({ items: [played(address)] }, usage)).status, 200);
    assert.deepEqual(points.map((point) => [point.blobs[0], point.blobs[1], point.blobs[2], point.doubles[4]]), [["book_listened", ID_A, "en", 48]]);
  });
}

for (const [address, reason] of [
  [`https://media.example.com${MEDIA}`, "no_id"],
  [`https://media.example.com${LISTEN}?v=3`, "no_id"],
  [`https://dino.elinsoft.co.uk.example.com${MEDIA}`, "no_id"],
  [`https://dino.elinsoft.co.uk/api/stories/${ID_A}/audio/en?v=3`, "no_id"],
  ["not an address", "no_id"],
  [42, "no_id"],
  ["https://dino.elinsoft.co.uk/sonos/media/en/nope.m4a", "unknown_book"],
]) {
  test(`Slice 771 G2: ${address} counts no play (${reason})`, async () => {
    const { points, usage } = usageOf();
    await report({ items: [played(address)] }, usage);
    assert.deepEqual(points.map((point) => [point.blobs[0], point.blobs[8]]), [["sonos_fault", `report_skipped:${reason}`]]);
  });
}

for (const [kind, address] of [
  ["ours", `https://dino.elinsoft.co.uk${MEDIA}`],
  ["ours", `https://dinoreader.sirous.uk${LISTEN}?v=2`],
  ["our_host_other_path", `https://dino.elinsoft.co.uk/api/stories/${ID_A}/audio/en?v=3`],
  ["foreign_http", `http://secret.example.com${MEDIA}`],
  ["sonos_scheme", `x-sonosapi-hls-static:track%3aen%3a${ID_A}?sid=253&flags=32800&sn=46`],
  ["sonos_scheme", `x-sonos-http:track%3aen%3a${ID_A}.mp4?sid=253`],
  ["other", "file:///secret"],
  ["other", "secret"],
  ["other", 42],
  ["none", undefined],
]) {
  test(`Slice 771 G2: the log names only the kind of the address: ${kind} for ${address}`, async (t) => {
    const lines = [];
    t.mock.method(console, "log", (line) => lines.push(line));
    for (const type of ["final", "update"]) await report({ items: [played(address, { type })] }, usageOf().usage);
    assert.deepEqual(lines.map((line) => line.split(" media=")[1]), [kind, kind]);
    for (const line of lines) assert.doesNotMatch(line, new RegExp(`${ID_A}|elinsoft|sirous|secret|253|https?:|x-sonos`));
  });
}

test("Slice 771 G2: Sonos's HLS address form is not read into a book", async () => {
  const { points, usage } = usageOf();
  await report({ items: [played(`x-sonosapi-hls-static:track%3aen%3a${ID_A}?sid=253`)] }, usage);
  assert.deepEqual(points.map((point) => point.blobs[8]), ["report_skipped:no_id"]);
});

// Slice 771 G3: the form the real speaker holds (made-up ids and numbers).
const sonosHttp = (id = `track%3aen%3a${ID_A}`, tail = ".mp4?sid=1812&flags=8232&sn=9") => `x-sonos-http:${id}${tail}`;
const skippedAs = (points) => points.map((point) => [point.blobs[0], point.blobs[8]]);

test("Slice 771 G3: the real x-sonos-http form counts one book_listened row with the right book, language and seconds", async () => {
  const { points, usage } = usageOf();
  await report({ items: [played(sonosHttp())] }, usage);
  assert.deepEqual(points.map((point) => [point.blobs[0], point.blobs[1], point.blobs[2], point.blobs[8], point.doubles[4]]), [["book_listened", ID_A, "en", "reported", 48]]);
});

test("Slice 771 G3: capital and small hex in the escapes both count; an item id in the report wins", async () => {
  for (const id of [`track%3Aen%3A${ID_A}`, `track%3aen%3a${ID_A}`]) {
    const { points, usage } = usageOf();
    await report({ items: [played(sonosHttp(id))] }, usage);
    assert.deepEqual(points.map((point) => [point.blobs[0], point.blobs[1]]), [["book_listened", ID_A]], id);
  }
  const { points, usage } = usageOf();
  await report({ items: [played(sonosHttp("track%3aen%3a" + "0".repeat(32)), { objectId: `track:en:${ID_A}` })] }, usage);
  assert.deepEqual(points.map((point) => point.blobs[1]), [ID_A], "objectId wins over the address");
});

test("Slice 771 G3: a repeat with the same play marks is one row; under 30 s and over the book's length", async () => {
  const kept = new Map();
  globalThis.caches = { default: { match: async (key) => kept.get(key.url), put: async (key, response) => void kept.set(key.url, response) } };
  try {
    const { points, usage } = usageOf();
    await report({ items: [played(sonosHttp()), played(sonosHttp())] }, usage);
    await report({ items: [played(sonosHttp())] }, usage);
    assert.equal(points.length, 1, "a repeat");
    await report({ items: [played(sonosHttp(), { durationPlayedMillis: 29_000 })] }, usage);
    assert.deepEqual(skippedAs(points.slice(1)), [["sonos_fault", "report_skipped:too_short"]]);
    await report({ items: [played(sonosHttp(), { durationPlayedMillis: 900_000 })] }, usage);
    assert.equal(points.at(-1).doubles[4], 540, "capped at the book's length");
  } finally {
    delete globalThis.caches;
  }
});

for (const [why, address] of [
  ["a broken escape", sonosHttp("track%3aen%3a%E0%A4%A")],
  ["another service's id", sonosHttp("spotify%3atrack%3a" + ID_A)],
  ["no .mp4", `x-sonos-http:track%3aen%3a${ID_A}?sid=1812`],
  ["an extra path part", `x-sonos-http:extra/track%3aen%3a${ID_A}.mp4?sid=1812`],
  ["the HLS form", `x-sonosapi-hls-static:track%3aen%3a${ID_A}?sid=253&flags=32800&sn=46`],
]) {
  test(`Slice 771 G3: ${why} is skipped as no_id`, async () => {
    const { points, usage } = usageOf();
    assert.equal((await report({ items: [played(address)] }, usage)).status, 200);
    assert.deepEqual(skippedAs(points), [["sonos_fault", "report_skipped:no_id"]]);
  });
}

test("Slice 771 G3: a track of ours that is no listed book is skipped as unknown_book", async () => {
  const { points, usage } = usageOf();
  await report({ items: [played(sonosHttp("track%3aen%3a" + "0".repeat(32)))] }, usage);
  assert.deepEqual(skippedAs(points), [["sonos_fault", "report_skipped:unknown_book"]]);
});

test("Slice 771 G3: the log holds no id, sid or sn for the counted form", async (t) => {
  const lines = [];
  t.mock.method(console, "log", (line) => lines.push(line));
  await report({ items: [played(sonosHttp())] }, usageOf().usage);
  assert.equal(lines.length, 1);
  assert.match(lines[0], /media=sonos_scheme$/);
  assert.doesNotMatch(lines[0], new RegExp(`${ID_A}|1812|8232|sn=|x-sonos|track`));
});

test("Slice 771 G2: a play sent twice with no reportId is one row, for as long as the play lasted; another play is a row of its own", async () => {
  const kept = new Map();
  let now = 0;
  const secondsOf = (response) => Number(/max-age=(\d+)/.exec(response.headers.get("Cache-Control"))[1]);
  globalThis.caches = { default: { match: async (key) => (kept.get(key.url)?.until > now ? new Response(null) : undefined), put: async (key, response) => void kept.set(key.url, { until: now + secondsOf(response) }) } };
  try {
    const { points, usage } = usageOf();
    const address = `https://dino.elinsoft.co.uk${LISTEN}?v=3`;
    await report({ items: [played(address), played(address)] }, usage);
    assert.equal(points.length, 1, "twice in one request");
    now = 47;
    await report({ items: [played(address, { timeSincePlaybackMillis: 95_900 })] }, usage);
    assert.equal(points.length, 1, "sent again 47 s later, its running clock moved on");
    await report({ items: [played(address, { durationPlayedMillis: 48_001 }), played(address, { positionMillis: 1 }), played(address, { positionMillisAtSegmentStart: 0 })] }, usage);
    assert.equal(points.length, 4, "a play with any other number is another play");
    now = 48;
    await report({ items: [played(address)] }, usage);
    assert.equal(points.length, 5, "the same numbers after the play's own length: a second play");
  } finally {
    delete globalThis.caches;
  }
});

test("a reportId whose row write failed is not remembered: the retry counts it", async () => {
  const kept = new Map();
  globalThis.caches = { default: { match: async (key) => kept.get(key.url), put: async (key, response) => void kept.set(key.url, response) } };
  try {
    const { points, usage } = usageOf();
    const failing = { ...usage, dataset: { writeDataPoint: () => { throw new Error("write failed"); } } };
    const body = { items: [{ ...item("final", 60_000), reportId: "r9" }] };
    await report(body, failing);
    assert.equal(kept.size, 0, "nothing remembered after a failed write");
    await report(body, usage);
    assert.equal(points.length, 1, "the retry is counted");
  } finally {
    delete globalThis.caches;
  }
});

test("a bad payload is 400 and a wrong method 405", async () => {
  assert.equal((await report("not json", usageOf().usage)).status, 400);
  assert.equal((await report({ nothing: 1 }, usageOf().usage)).status, 400);
  assert.equal((await report([item("final", 60_000)], usageOf().usage)).status, 400);
  assert.equal((await report("x".repeat(20_000), usageOf().usage)).status, 400, "over the byte cap");
  assert.equal((await report(null, usageOf().usage, "GET")).status, 405);
});

test("both wrangler configs run the Worker first for the report path and its /dino twin (assets would answer 404)", () => {
  for (const name of ["wrangler.jsonc", "wrangler.workers-dev.jsonc"]) {
    const config = JSON.parse(stripJsonc(readFileSync(new URL(`../${name}`, import.meta.url), "utf8")));
    assert.ok(runFirst(config).includes(SONOS_REPORTING_PATH), `${name} lacks ${SONOS_REPORTING_PATH}`);
    assert.ok(runFirst(config).includes(`/dino${SONOS_REPORTING_PATH}`), `${name} lacks the /dino twin`);
    for (const base of SONOS_REPORTING_BASES) {
      for (const path of [`${base}/timePlayed`, base, `${base}/`]) {
        assert.ok(runFirst(config).includes(path), `${name} lacks ${path}`);
        assert.ok(runFirst(config).includes(`/dino${path}`), `${name} lacks /dino${path}`);
      }
    }
  }
});

test("parseReports keeps only final reports; countedSeconds applies the 30 s bar", () => {
  assert.deepEqual(parseReports({ items: [item("update", 1000), item("final", 45_000)] }), { ok: true, reports: [{ id: `track:en:${ID_A}`, seconds: 45, playMarks: "45000--" }], skipped: ["update_only"] });
  assert.equal(countedSeconds({ id: "x", seconds: 29.9 }, { seconds: 540 }), null);
  assert.equal(countedSeconds({ id: "x", seconds: 30 }, { seconds: 540 }), 30);
});
