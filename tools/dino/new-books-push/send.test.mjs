import assert from "node:assert/strict";
import { test } from "node:test";
import { readFileSync } from "node:fs";
import { generateKeyPairSync } from "node:crypto";
import { LANGUAGES, MESSAGES } from "./strings.mjs";
import { SATURDAY, alertText, allOffsets, buildMessage, dueTopics, emptyState, headlineOf, isDue, paidStories, pickBatch, run, stateForRun, topicName, weekKeyOf, withoutUnsellable } from "./send.mjs";

const at = (iso) => Date.parse(iso);
const SATURDAY_0300 = at("2026-12-12T03:00:00Z");
const RED_HEN = { id: "hen", title: "The Little Red Hen", titles: { de: "Die kleine rote Henne", fa: "مرغ سرخ کوچولو" }, addedAt: "2026-12-10T00:00:00.000Z" };
const headline = ({ title, titles }) => ({ title, titles });
const batchOf = (count) => ({ since: "2026-12-09T23:59:59.000Z", count, headline: headline(RED_HEN) });

test("topic names match the app (half hours, negative and zero offsets)", () => {
  assert.equal(topicName("en", 60), "dino-new-books-en-p0100");
  assert.equal(topicName("ja", 570), "dino-new-books-ja-p0930");
  assert.equal(topicName("fa", 210), "dino-new-books-fa-p0330");
  assert.equal(topicName("de", -300), "dino-new-books-de-m0500");
  assert.equal(topicName("nb", 0), "dino-new-books-nb-p0000");
});

// Slice 730: the app's own codes (AppLanguage.cs), so a new app language without a notification text fails here.
const APP_CODES = [...readFileSync(new URL("../../../src/Shared/Sirous.Reading.Application/Reading/AppLanguage.cs", import.meta.url), "utf8").matchAll(/\[AppLanguage\.\w+\] = "(\w+)"/g)].map((m) => m[1]);
const N = APP_CODES.length;

test("every language has a message and every app language is covered", () => {
  assert.ok(N >= 22);
  assert.deepEqual([...LANGUAGES].sort(), [...APP_CODES].sort());
  for (const language of LANGUAGES) {
    const { title, one, several } = MESSAGES[language];
    assert.ok(title, language);
    assert.deepEqual(one.match(/\{\d\}/g), ["{0}"], language);
    assert.deepEqual(several.match(/\{\d\}/g), ["{0}", "{1}"], language);
  }
});

test("offsets cover UTC-12:00 to UTC+14:00 in quarter hours", () => {
  const offsets = allOffsets();
  assert.equal(offsets[0], -720);
  assert.equal(offsets.at(-1), 840);
  assert.equal(offsets.length, 105);
});

test("a zone is due from its Saturday 17:00 until midnight", () => {
  assert.equal(isDue(SATURDAY_0300, 840), true);       // UTC+14: 17:00 Saturday
  assert.equal(isDue(SATURDAY_0300, 825), false);      // UTC+13:45: 16:45
  assert.equal(isDue(at("2026-12-12T17:00:00Z"), 0), true);
  assert.equal(isDue(at("2026-12-12T16:45:00Z"), 0), false);
  assert.equal(isDue(at("2026-12-12T23:59:00Z"), 0), true);
  assert.equal(isDue(at("2026-12-13T00:00:00Z"), 0), false); // Sunday
  assert.equal(isDue(at("2026-12-13T05:00:00Z"), -720), true); // UTC-12: Saturday 17:00
  assert.equal(isDue(at("2026-12-11T17:00:00Z"), 0), false);   // Friday
});

test("week key: a Sunday-morning run belongs to the Saturday before", () => {
  assert.equal(weekKeyOf(at("2026-12-12T20:00:00Z")), "2026-12-12");
  assert.equal(weekKeyOf(at("2026-12-13T04:00:00Z")), "2026-12-12");
});

test("batch: books added after the cut-off, since is the earliest minus one second", () => {
  const stories = [{ addedAt: "2026-12-08T10:00:00.000Z" }, { addedAt: "2026-12-10T00:00:00.000Z" }, { addedAt: "2026-11-01T00:00:00.000Z" }, {}];
  const batch = pickBatch(stories, at("2026-12-05T00:00:00Z"), SATURDAY_0300);
  assert.deepEqual(batch, { count: 2, since: "2026-12-08T09:59:59.000Z", headline: null });
  assert.deepEqual(pickBatch(stories, at("2026-12-11T00:00:00Z"), SATURDAY_0300), { count: 0, since: null, headline: null });
});

test("Slice 701: the batch names its newest book, and books added at the same moment always give the same one", () => {
  const older = { id: "a", title: "Older", addedAt: "2026-12-09T00:00:00.000Z" };
  const twin = { id: "zebra", title: "Twin", addedAt: RED_HEN.addedAt };
  const untitled = { id: "b", title: " ", addedAt: "2026-12-11T00:00:00.000Z" };
  for (const stories of [[older, RED_HEN, twin, untitled], [untitled, twin, RED_HEN, older]]) {
    const batch = pickBatch(stories, at("2026-12-05T00:00:00Z"), SATURDAY_0300);
    assert.equal(batch.count, 4);
    assert.deepEqual(batch.headline, headline(RED_HEN));
  }
  assert.equal(headlineOf([untitled]), null);
});

test("Slice 701: the alert is Dino, then the new book, then how many more", () => {
  assert.deepEqual(alertText("en", batchOf(1)), { title: "Dino", body: "New this week: The Little Red Hen" });
  assert.deepEqual(alertText("en", batchOf(3)), { title: "Dino", body: "New this week: The Little Red Hen and 2 more" });
  assert.equal(alertText("de", batchOf(2)).body, "Neu diese Woche: Die kleine rote Henne und 1 mehr");
  assert.deepEqual(alertText("fa", batchOf(1)), { title: "داینو", body: "تازه‌ی این هفته: مرغ سرخ کوچولو" });
  for (const language of LANGUAGES) {
    for (const count of [1, 2, 5]) assert.doesNotMatch(alertText(language, batchOf(count)).body, /\{|undefined|null/, language);
  }
});

test("Slice 701: a book with no title in the language is named by its own title, and a title's own signs stay", () => {
  assert.equal(alertText("sv", batchOf(1)).body, "Nytt den här veckan: The Little Red Hen");
  const odd = { since: null, count: 2, headline: { title: "$& {1} $1", titles: { en: "" } } };
  assert.equal(alertText("en", odd).body, "New this week: $& {1} $1 and 1 more");
});

// Slice 701 C3: the page tells the grown-up the day of the alert (NewBooksPush_OfferBody), so it must be the day of SATURDAY in every language.
// The longest weekday found is the one a text names: "Saturday" holds "day" words of others in some languages (Turkish Cumartesi holds Cuma, Persian یکشنبه holds شنبه).
const STEM_ONLY = new Set(["pl", "ru", "uk"]); // these inflect the last letter of the weekday (sobota, w sobotę)
const RESX = (language) => new URL(`../../../src/Dino/DinoReader.App/Resources/Strings/Features/NewBooksPush${language === "en" ? "" : `.${language}`}.resx`, import.meta.url);
const weekdays = (language) => [0, 1, 2, 3, 4, 5, 6].map((day) => {
  const name = new Intl.DateTimeFormat(language, { weekday: "long", timeZone: "UTC" }).format(Date.UTC(2026, 10, 1 + day)).toLocaleLowerCase(language); // 1 November 2026 is a Sunday
  return STEM_ONLY.has(language) ? name.slice(0, -1) : name;
});

function dayNamed(language, text) {
  const lower = text.toLocaleLowerCase(language);
  const [found] = weekdays(language).map((name, day) => ({ name, day })).filter(({ name }) => lower.includes(name)).sort((a, b) => b.name.length - a.name.length);
  return found?.day;
}

test("Slice 701: the day the notifications page names is the day the push goes out, in every app language", () => {
  for (const language of APP_CODES) {
    const body = readFileSync(RESX(language), "utf8").match(/name="NewBooksPush_OfferBody"[^>]*><value>([^<]*)</)?.[1] ?? "";
    assert.equal(dayNamed(language, body), SATURDAY, `${language}: ${body}`);
  }
});

test("first run of a week fixes the batch; later runs keep it", () => {
  const stories = [{ addedAt: "2026-12-10T00:00:00.000Z" }];
  const first = stateForRun(emptyState(), SATURDAY_0300, stories);
  assert.equal(first.count, 1);
  assert.equal(first.since, "2026-12-09T23:59:59.000Z");
  const later = stateForRun({ ...first, sent: ["x"] }, SATURDAY_0300 + 3600000, [...stories, { addedAt: "2026-12-12T03:30:00.000Z" }]);
  assert.deepEqual(later.sent, ["x"]);
  assert.equal(later.count, 1);
});

test("Slice 701: every run of a week names the same book, whatever the store lists by then", () => {
  const first = stateForRun(emptyState(), SATURDAY_0300, [RED_HEN]);
  assert.deepEqual(first.headline, headline(RED_HEN));
  const saved = JSON.parse(JSON.stringify(first)); // as the workflow keeps it between runs
  const later = stateForRun(saved, SATURDAY_0300 + 3600000, [{ id: "new", title: "Newer", addedAt: "2026-12-12T03:30:00.000Z" }]);
  assert.deepEqual(alertText("de", later), alertText("de", first));
});

const oldShape = (count, pending = []) => ({ weekKey: "2026-12-12", since: "2026-12-09T23:59:59.000Z", count, sent: ["x"], lastSendAt: "2026-12-12T03:00:00.000Z", pending });

test("Slice 701: a week begun with the old state names the newest book of that week's window, never a held or a later one", async () => {
  const held = { id: "held", title: "Held", addedAt: "2026-12-11T00:00:00.000Z" };
  const later = { id: "later", title: "Later", addedAt: "2026-12-12T04:00:00.000Z" };
  const before = { id: "before", title: "Before", addedAt: "2026-12-01T00:00:00.000Z" };
  const state = stateForRun(oldShape(1, ["held"]), SATURDAY_0300 + 7200000, [before, RED_HEN, held, later]);
  assert.deepEqual(state, { ...oldShape(1, ["held"]), headline: headline(RED_HEN) });
});

test("Slice 701: a week begun with the old state and no such book listed sends nothing and looks again", async () => {
  const calls = [];
  const go = (stories) => run({ nowMs: SATURDAY_0300, state: oldShape(1), stories, account: makeAccount(), fetchFn: fakeFetch(calls) });
  const result = await go([]);
  assert.equal(calls.length, 0);
  assert.deepEqual(result.state, oldShape(1));
  assert.equal((await go([RED_HEN])).sent.length, N);
});

test("next week takes only books added since the last batch", () => {
  const stories = [{ addedAt: "2026-12-10T00:00:00.000Z" }, { addedAt: "2026-12-15T00:00:00.000Z" }];
  const week1 = stateForRun(emptyState(), SATURDAY_0300, stories);
  const week2 = stateForRun(week1, SATURDAY_0300 + 7 * 86400000, stories);
  assert.equal(week2.count, 1);
  assert.equal(week2.since, "2026-12-14T23:59:59.000Z");
  assert.deepEqual(week2.sent, []);
});

test("due topics skip what was sent and cover all languages of a due zone", () => {
  const all = dueTopics(SATURDAY_0300, []);
  assert.equal(all.length, N * 1);
  const rest = dueTopics(SATURDAY_0300, [topicName("en", 840)]);
  assert.equal(rest.length, N - 1);
});

test("message carries since, the Android channel and the language text", () => {
  const { message } = buildMessage("dino-new-books-de-p0100", "de", batchOf(1));
  assert.equal(message.topic, "dino-new-books-de-p0100");
  assert.equal(message.data.since, "2026-12-09T23:59:59.000Z");
  assert.equal(message.android.notification.channel_id, "new_books");
  assert.deepEqual(message.notification, { title: "Dino", body: "Neu diese Woche: Die kleine rote Henne" });
});

test("message expires after 12 hours and collapses with a newer one on both platforms", () => {
  const nowMs = Date.UTC(2026, 11, 12, 17, 0, 0);
  const { message } = buildMessage("dino-new-books-en-p0000", "en", batchOf(1), nowMs);
  assert.equal(message.android.ttl, "43200s");
  assert.ok(message.android.collapse_key);
  assert.equal(message.apns.headers["apns-expiration"], String(nowMs / 1000 + 43200));
  assert.equal(message.apns.headers["apns-collapse-id"], message.android.collapse_key);
});

const makeAccount = () => ({
  project_id: "dino-test",
  client_email: "sender@dino-test.iam.gserviceaccount.com",
  private_key: generateKeyPairSync("rsa", { modulusLength: 2048, privateKeyEncoding: { type: "pkcs8", format: "pem" }, publicKeyEncoding: { type: "spki", format: "pem" } }).privateKey,
});

function fakeFetch(calls, failTopic = null) {
  return async (url, init) => {
    calls.push({ url: String(url), body: init?.body });
    if (String(url).includes("oauth2")) return { ok: true, json: async () => ({ access_token: "tok" }) };
    const topic = JSON.parse(init.body).message.topic;
    return topic === failTopic ? { ok: false, status: 500, text: async () => "boom" } : { ok: true, text: async () => "{}" };
  };
}

test("no new books: nothing is sent", async () => {
  const calls = [];
  const result = await run({ nowMs: SATURDAY_0300, state: emptyState(), stories: [], account: makeAccount(), fetchFn: fakeFetch(calls) });
  assert.equal(calls.length, 0);
  assert.equal(result.sent.length, 0);
});

test("dry run plans and sends nothing", async () => {
  const calls = [];
  const stories = [RED_HEN];
  const result = await run({ nowMs: SATURDAY_0300, state: emptyState(), stories, account: null, fetchFn: fakeFetch(calls), dryRun: true });
  assert.equal(calls.length, 0);
  assert.equal(result.plan.length, N);
});

test("a send marks topics sent; a failed topic is left for the next run", async () => {
  const calls = [];
  const stories = [RED_HEN];
  const failTopic = topicName("fa", 840);
  const result = await run({ nowMs: SATURDAY_0300, state: emptyState(), stories, account: makeAccount(), fetchFn: fakeFetch(calls, failTopic) });
  assert.equal(result.sent.length, N - 1);
  assert.deepEqual(result.failed.map((f) => f.topic), [failTopic]);
  assert.equal(result.state.sent.includes(failTopic), false);
  assert.ok(calls[0].url.includes("oauth2"));
  assert.ok(calls[1].url.endsWith("/v1/projects/dino-test/messages:send"));
  const again = await run({ nowMs: SATURDAY_0300 + 900000, state: result.state, stories, account: makeAccount(), fetchFn: fakeFetch([]) });
  assert.ok(again.sent.includes(failTopic));
  assert.equal(again.sent.length, N + 1); // the failed topic plus the N languages of the zone that reached 17:00 a quarter hour later
});

test("a thrown request fails only that topic, and the state is saved after every accepted topic", async () => {
  const calls = [];
  const stories = [RED_HEN];
  const throwTopic = topicName("de", 840);
  const base = fakeFetch(calls);
  const fetchFn = async (url, init) => {
    if (!String(url).includes("oauth2") && JSON.parse(init.body).message.topic === throwTopic) throw new Error("ECONNRESET");
    return base(url, init);
  };
  const saved = [];
  const result = await run({ nowMs: SATURDAY_0300, state: emptyState(), stories, account: makeAccount(), fetchFn, save: (state) => saved.push(state.sent.length) });
  assert.deepEqual(result.failed.map((f) => f.topic), [throwTopic]);
  assert.equal(result.sent.length, N - 1);
  assert.equal(saved.length, N - 1); // one save per accepted topic, so an abort after topic 25 of 40 keeps those 25
  assert.equal(saved.at(-1), N - 1);
  assert.equal(result.state.sent.includes(throwTopic), false);
});

test("test topic sends once and changes no state", async () => {
  const calls = [];
  const result = await run({ nowMs: SATURDAY_0300, state: emptyState(), stories: [{ ...RED_HEN, addedAt: "2026-10-01T00:00:00.000Z" }], account: makeAccount(), fetchFn: fakeFetch(calls), testTopic: "dino-new-books-de-p0100" });
  assert.equal(result.sent.length, 1);
  assert.deepEqual(result.state, emptyState());
  const { message } = JSON.parse(calls[1].body);
  assert.equal(message.topic, "dino-new-books-de-p0100");
  assert.equal(message.notification.body, "Neu diese Woche: Die kleine rote Henne", "with no batch it names the newest book in the store");
});

test("Slice 701: a test send uses the week's batch, and names nothing when the store is empty", async () => {
  const testTopic = "dino-new-books-en-p0100";
  const send = async (state, stories) => {
    const calls = [];
    await run({ nowMs: SATURDAY_0300, state, stories, account: makeAccount(), fetchFn: fakeFetch(calls), testTopic });
    return calls;
  };
  const calls = await send({ ...emptyState(), ...batchOf(3) }, []);
  assert.equal(JSON.parse(calls[1].body).message.notification.body, "New this week: The Little Red Hen and 2 more");
  assert.equal((await send(emptyState(), [])).length, 0);
});

test("Slice 701: a paid book that cannot be bought yet is neither named nor counted", () => {
  const paid = { id: "paid", title: "Not yet", access: "paid", productId: "p.paid", addedAt: "2026-12-11T00:00:00.000Z" };
  const { stories, heldStories } = withoutUnsellable([{ ...RED_HEN, access: "free" }, paid], new Map([["p.paid", { ready: false }]]));
  const state = stateForRun(emptyState(), SATURDAY_0300, stories, heldStories);
  assert.equal(alertText("en", state).body, "New this week: The Little Red Hen");
});

// Slice 662: the message never names a paid book nobody can buy yet.
const STORIES_662 = [
  { id: "ready", access: "paid", productId: "p.ready", addedAt: "2026-12-10T00:00:00.000Z" },
  { id: "held", access: "paid", productId: "p.held", addedAt: "2026-12-10T00:00:00.000Z" },
  { id: "free", access: "free", productId: null, addedAt: "2026-12-10T00:00:00.000Z" },
  { id: "unchecked", access: "paid", productId: "p.unchecked", addedAt: "2026-12-10T00:00:00.000Z" },
];

test("paid stories are the ones with a product and not free", () => {
  assert.deepEqual(paidStories(STORIES_662).map((story) => story.id), ["ready", "held", "unchecked"]);
});

test("a paid book that is not ready is left out of the batch, a ready one and a free one stay", () => {
  const readiness = new Map([["p.ready", { ready: true }], ["p.held", { ready: false }]]);
  const { stories, held } = withoutUnsellable(STORIES_662, readiness);
  assert.deepEqual(stories.map((story) => story.id), ["ready", "free"]);
  assert.deepEqual(held, ["held", "unchecked"]);
  assert.equal(pickBatch(stories, at("2026-12-05T00:00:00Z"), SATURDAY_0300).count, 2);
  assert.equal(pickBatch(withoutUnsellable(STORIES_662, new Map()).stories, at("2026-12-05T00:00:00Z"), SATURDAY_0300).count, 1);
});

test("Slice 662: a paid book held at the first push of a week is announced in a later week once it is ready", () => {
  const free = { id: "free", addedAt: "2026-12-10T00:00:00.000Z" };
  const seagull = { id: "seagull", addedAt: "2026-12-11T00:00:00.000Z" };
  const week1 = stateForRun(emptyState(), SATURDAY_0300, [free], [seagull]);
  assert.equal(week1.count, 1);
  assert.deepEqual(week1.pending, ["seagull"]);
  const stillHeld = stateForRun(week1, SATURDAY_0300 + 7 * 86400000, [], [seagull]);
  assert.equal(stillHeld.count, 0);
  assert.deepEqual(stillHeld.pending, ["seagull"], "a book still not ready stays pending");
  const week3 = stateForRun(stillHeld, SATURDAY_0300 + 14 * 86400000, [seagull], []);
  assert.equal(week3.count, 1);
  assert.equal(week3.since, "2026-12-10T23:59:59.000Z");
  assert.deepEqual(week3.pending, []);
  assert.equal(stateForRun(week3, SATURDAY_0300 + 21 * 86400000, [seagull], []).count, 0, "announced once only");
});
