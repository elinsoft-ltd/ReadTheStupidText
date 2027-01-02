// Run: node --test worker/sonos-link.test.mjs (Slice 438: every Sonos home links through the Dino app and saves its story language).
// The D1 database is a real SQLite (node:sqlite) running worker/schema/sonos-homes.sql, so the SQL the Worker sends is the SQL that is tested.
import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { serveObject } from "./downloads.ts";
import { handleSonos, isSonosPath, withHttpHeader } from "./sonos.ts";
import { STORY_LANGUAGES, addCalendarMonths, sonosRuleOf, callbackWithCode, currentWord, isSonosCallback, resetSubscriptionAnswers, storyLanguageTap, storyLanguageTitle } from "./sonos-link.ts";
import { LABEL_LANGUAGES, SUBSCRIBE_MESSAGES } from "./sonos-labels.ts";
import { parseSonosRequest } from "./sonos-soap.ts";

const NS = "http://www.sonos.com/Services/1.1";
const ID_A = "7d0e5a4e000040008000000000000001";
const ID_C = "7d0e5a4e000040008000000000000003";
const HOME_1 = "Sonos_HOME_ONE_abc123";
const HOME_2 = "Sonos_HOME_TWO_def456";
const CALLBACK = "sonos://sonos.com/applink?state=STATE42";
const PROOF = "ios:uk.sirous.dinoreader.sub.monthly:txn-100001";
const PROOF_RENEWED = "ios:uk.sirous.dinoreader.sub.monthly:txn-100002";
const PROOF_THIRD = "ios:uk.sirous.dinoreader.sub.monthly:txn-100003";
const NOW = 1_800_000_000_000;

function bookFiles(id, meta, listenLangs) {
  const folder = `dinoreader/stories/${id}/`;
  const files = [[`${folder}meta.json`, Buffer.from(JSON.stringify(meta))], [`${folder}story-v2.dino`, Buffer.from("pkg")], [`${folder}cover.jpg`, Buffer.from("jpg")]];
  for (const lang of listenLangs) files.push([`${folder}audio-${lang}-v3.zip`, Buffer.from("zip")], [`${folder}listen-${lang}-v3.m4a`, Buffer.from("m4a")]);
  return files;
}

function bucketOf(files) {
  const objects = new Map(files);
  return {
    async list({ prefix }) {
      return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false };
    },
    async head(key) {
      return objects.has(key) ? { size: objects.get(key).length, httpEtag: '"e"' } : null;
    },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"e"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}

const bookA = { schemaVersion: 1, title: "Goldilocks & Bears", language: "en", version: 2, added: "2026-11-01", titles: { fa: "دخترک" }, ageMin: 3, ageMax: 5, audio: { en: { version: 3, bytes: 5, listenSeconds: 600 }, fa: { version: 3, bytes: 5, listenSeconds: 540 } } };
const bookC = { schemaVersion: 1, title: "Second", language: "en", version: 2, added: "2026-11-01", audio: { en: { version: 3, bytes: 5, listenSeconds: 120 } } };
const bucket = { DOWNLOADS: bucketOf([...bookFiles(ID_A, bookA, ["en", "fa"]), ...bookFiles(ID_C, bookC, ["en"])]) };

// A D1Database over node:sqlite: prepare().bind() with first/run/all, and batch() as one transaction.
function fakeD1() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec(readFileSync(new URL("./schema/sonos-homes.sql", import.meta.url), "utf8"));
  const statement = (sql, args = []) => ({
    sql,
    args,
    bind: (...values) => statement(sql, values),
    first: async () => sqlite.prepare(sql).get(...args) ?? null,
    all: async () => ({ results: sqlite.prepare(sql).all(...args) }),
    run: async () => ({ meta: { changes: Number(sqlite.prepare(sql).run(...args).changes) } }),
  });
  return {
    sqlite,
    prepare: (sql) => statement(sql),
    async batch(statements) {
      sqlite.exec("BEGIN");
      try {
        const results = [];
        for (const item of statements) results.push(await item.run());
        sqlite.exec("COMMIT");
        return results;
      } catch (error) {
        sqlite.exec("ROLLBACK");
        throw error;
      }
    },
  };
}

function rows(db, table) {
  return db.sqlite.prepare(`SELECT * FROM ${table}`).all();
}

function loginHeader(login) {
  return login === null ? "" : `<credentials xmlns="${NS}"><loginToken><token>${login.token}</token><key>${login.key}</key><householdId>${login.householdId}</householdId></loginToken><deviceId>XX</deviceId></credentials>`;
}

function envelope(action, inner = "", login = null) {
  return `<?xml version="1.0"?><s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/"><s:Header>${loginHeader(login)}</s:Header><s:Body><ns:${action} xmlns:ns="${NS}">${inner}</ns:${action}></s:Body></s:Envelope>`;
}

function world(now = NOW) {
  const db = fakeD1();
  const clock = { now };
  // Slice 439: the subscription source the Worker builds from the paid gate; here it answers what `sub.answer` says and notes what it was asked.
  // The default answer is an active subscription, so a link made with a proof passes the store check at confirm (review 1, finding 3); tests change `sub.answer` after linking.
  const sub = { answer: { kind: "status", status: { state: "active", expiresAt: "2027-01-01T00:00:00Z" } }, asked: [] };
  const subscription = async (proof, clientKey) => {
    sub.asked.push({ proof, clientKey });
    if (proof === "") return sub.answer.kind === "off" ? sub.answer : { kind: "no-proof" }; // the real source reads its switch first, then wants a proof
    return sub.answer;
  };
  resetSubscriptionAnswers();
  const links = { db, now: () => clock.now, subscription };
  const soap = async (action, inner = "", { login = null, language = "en", host = "https://dino.test", files = bucket, headers = {} } = {}) => {
    const request = new Request(`${host}/sonos`, { method: "POST", body: envelope(action, inner, login), headers: { "Accept-Language": language, ...headers } });
    const response = await handleSonos(request, files, "", serveObject, undefined, undefined, links);
    return { status: response.status, text: await response.text() };
  };
  const api = async (body, extraHeaders = {}) => {
    const response = await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: JSON.stringify(body), headers: { "Content-Type": "application/json", ...extraHeaders } }), bucket, "", serveObject, undefined, undefined, links);
    return { status: response.status, json: await response.json() };
  };
  // Slice 439: a GET of a file route of this module (the paid-book media route, the subscribe message), as a player sends it.
  const get = async (path, { token = null, method = "GET", headers = {}, files = bucket } = {}) => {
    const sent = { ...headers, ...(token === null ? {} : { Authorization: `Bearer ${token}` }) };
    const response = await handleSonos(new Request(`https://dino.test${path}`, { method, headers: sent }), files, "", serveObject, undefined, undefined, links);
    return { status: response.status, text: await response.text(), headers: response.headers };
  };
  return { db, clock, links, soap, api, get, sub };
}

const between = (text, tagName) => new RegExp(`<${tagName}>([^<]*)</${tagName}>`).exec(text)?.[1];

async function startLink(w, household = HOME_1) {
  const { text } = await w.soap("getAppLink", `<ns:householdId>${household}</ns:householdId><ns:hardware>x</ns:hardware><ns:callbackPath>${CALLBACK}</ns:callbackPath>`);
  return between(text, "linkCode");
}

async function fullLink(w, { household = HOME_1, language = "fa", proof = null } = {}) {
  const code = await startLink(w, household);
  const confirmed = await w.api({ op: "confirm", code, language, ...(proof === null ? {} : { proof }) });
  assert.equal(confirmed.status, 200);
  const { text } = await w.soap("getDeviceAuthToken", `<ns:householdId>${household}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  return { code, login: { token: between(text, "authToken"), key: between(text, "privateKey"), householdId: household } };
}

const browse = (w, login, id = "root", options = {}) => w.soap("getMetadata", `<ns:id>${id}</ns:id><ns:index>0</ns:index><ns:count>100</ns:count>`, { login, ...options });

test("getAppLink returns the app link with a link code and keeps one pending row (hashes, not the household id)", async () => {
  const w = world();
  const { status, text } = await w.soap("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`);
  assert.equal(status, 200);
  const code = between(text, "linkCode");
  assert.match(code, /^[0-9a-f]{32}$/);
  assert.equal(between(text, "appUrl"), `https://dino.test/dino/sonos-link.html?code=${code}&amp;scope=mcs&amp;client_id=uk.sirous.dinoreader&amp;response_type=code&amp;state=STATE42&amp;redirect_uri=sonos%3A%2F%2Fsonos.com%2Fapplink`);
  assert.equal(between(text, "regUrl"), `https://dino.test/dino/sonos-link.html?code=${code}`);
  assert.equal(between(text, "appUrlStringId"), "SIGN_IN");
  const pending = rows(w.db, "sonos_pending_links");
  assert.equal(pending.length, 1);
  assert.equal(pending[0].story_language, null);
  assert.ok(!JSON.stringify(pending).includes(HOME_1) && !JSON.stringify(pending).includes(code));
});

test("getAppLink refuses a missing household or a callback that is not Sonos's", async () => {
  const w = world();
  for (const inner of [`<ns:callbackPath>${CALLBACK}</ns:callbackPath>`, `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>https://evil.example/x?state=1</ns:callbackPath>`, `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>javascript:alert(1)</ns:callbackPath>`]) {
    const { status, text } = await w.soap("getAppLink", inner);
    assert.equal(status, 500);
    assert.match(text, /Server\.ServiceUnknownError/);
  }
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
  assert.equal(isSonosCallback("https://play.sonos.com/x?state=1"), true);
  assert.equal(isSonosCallback("https://sonos.com.evil.example/"), false);
  assert.equal(isSonosCallback("sonos-app://x?state=1"), true);
  assert.equal(callbackWithCode(CALLBACK, "abc"), "sonos://sonos.com/applink?code=abc&state=STATE42");
});

test("getDeviceAuthToken asks Sonos to retry until the app confirms, then gives tokens; the callback carries the code and state", async () => {
  const w = world();
  const code = await startLink(w);
  const early = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.equal(early.status, 500);
  assert.match(early.text, /<faultcode>Client\.NOT_LINKED_RETRY<\/faultcode>/);
  assert.match(early.text, /<ExceptionInfo>NOT_LINKED_RETRY<\/ExceptionInfo><SonosError>5<\/SonosError>/);
  const confirmed = await w.api({ op: "confirm", code, language: "fa" });
  assert.equal(confirmed.status, 200);
  assert.equal(confirmed.json.callback, `sonos://sonos.com/applink?code=${code}&state=STATE42`);
  const done = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.equal(done.status, 200);
  assert.match(between(done.text, "authToken"), /^[0-9a-f]{64}$/);
  assert.match(between(done.text, "privateKey"), /^[0-9a-f]{64}$/);
  const homes = rows(w.db, "sonos_homes");
  assert.equal(homes.length, 1);
  assert.equal(homes[0].story_language, "fa");
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
  const stored = JSON.stringify(homes);
  for (const secret of [HOME_1, between(done.text, "authToken"), between(done.text, "privateKey")]) assert.ok(!stored.includes(secret), "only hashes are stored");
});

// Slice 759: Sonos asks for the account's details and reports that it added the account; both failed on every link before.
const userIdOf = (text) => between(text, "userIdHashCode");

test("getUserInfo names the linked home by one opaque id, the same as in the token answer, and the same after a relink", async () => {
  const w = world();
  const code = await startLink(w);
  await w.api({ op: "confirm", code, language: "fa" });
  const linked = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  const login = { token: between(linked.text, "authToken"), key: between(linked.text, "privateKey"), householdId: HOME_1 };
  assert.match(linked.text, /<\/privateKey><userInfo><userIdHashCode>[0-9a-f]{64}<\/userIdHashCode><\/userInfo><\/getDeviceAuthTokenResult>/);
  const info = await w.soap("getUserInfo", "", { login });
  assert.equal(info.status, 200);
  assert.match(info.text, /<getUserInfoResponse xmlns="http:\/\/www\.sonos\.com\/Services\/1\.1"><getUserInfoResult><userIdHashCode>[0-9a-f]{64}<\/userIdHashCode><\/getUserInfoResult><\/getUserInfoResponse>/);
  assert.equal(userIdOf(info.text), userIdOf(linked.text));
  const again = await fullLink(w, { language: "en" });
  assert.equal(userIdOf((await w.soap("getUserInfo", "", { login: again.login })).text), userIdOf(info.text));
  const other = await fullLink(w, { household: HOME_2 });
  assert.notEqual(userIdOf((await w.soap("getUserInfo", "", { login: other.login })).text), userIdOf(info.text));
  assert.ok(!JSON.stringify(rows(w.db, "sonos_homes")).includes(userIdOf(info.text)), "the id is not our stored home hash");
  assert.ok(!info.text.includes(HOME_1));
});

test("reportAccountAction answers a linked home with an empty result, without the catalogue", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const { status, text } = await w.soap("reportAccountAction", "<ns:type>addAccount</ns:type>", { login, files: {} });
  assert.equal(status, 200);
  assert.match(text, /<reportAccountActionResponse xmlns="http:\/\/www\.sonos\.com\/Services\/1\.1"><reportAccountActionResult><\/reportAccountActionResult><\/reportAccountActionResponse>/);
});

test("getUserInfo and reportAccountAction with no login or an old token get the relink fault", async () => {
  const w = world();
  const { login } = await fullLink(w);
  await fullLink(w); // Slice 837: a relink keeps the first login working, so a token that was never issued stands for "an old token"
  const unknown = { ...login, token: "0".repeat(64) };
  for (const action of ["getUserInfo", "reportAccountAction"]) {
    for (const stale of [null, unknown]) {
      const { status, text } = await w.soap(action, "", { login: stale });
      assert.equal(status, 500);
      assert.match(text, /<faultcode>Client\.AuthTokenExpired<\/faultcode>/);
    }
  }
});

test("a reported account action is counted as a link step, and neither account call leaves a fault row", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const points = [];
  const deferred = [];
  const usage = { dataset: { writeDataPoint: (point) => points.push(point) }, telemetryEnabled: async () => true, defer: (work) => deferred.push(work) };
  for (const action of ["getUserInfo", "reportAccountAction"]) {
    const request = new Request("https://dino.test/sonos", { method: "POST", body: envelope(action, "", login) });
    assert.equal((await handleSonos(request, bucket, "", serveObject, usage, undefined, w.links)).status, 200);
  }
  await Promise.all(deferred);
  assert.deepEqual(points.map((point) => [point.blobs[0], point.blobs[8]]), [["sonos_link", "account_reported"]]);
});

// Slice 759: Sonos's cloud browses with the token and the household only (the key is for refreshing), so a login without a key is a login.
function browseEnvelope(loginXml) {
  return `<?xml version="1.0"?><s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/"><s:Header><credentials xmlns="${NS}">${loginXml}</credentials></s:Header><s:Body><getMetadata xmlns="${NS}"><id>root</id><index>0</index><count>100</count></getMetadata></s:Body></s:Envelope>`;
}

async function postRaw(w, body, usage) {
  const response = await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body }), bucket, "", serveObject, usage, undefined, w.links);
  return { status: response.status, text: await response.text() };
}

test("a browse whose login has the token and household but no key opens the shelves; a refresh without the key is refused", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const keyless = `<loginToken><token>${login.token}</token><householdId>${HOME_1}</householdId></loginToken>`;
  for (const xml of [keyless, keyless.replace("</token>", "</token><key></key>"), keyless.replace("</token>", "</token><key/>")]) {
    const { status, text } = await postRaw(w, browseEnvelope(xml));
    assert.equal(status, 200, text);
    assert.match(text, /<getMetadataResult>/);
  }
  const refresh = await postRaw(w, browseEnvelope(keyless).replaceAll("getMetadata", "refreshAuthToken"));
  assert.match(refresh.text, /Client\.AuthTokenExpired/);
  assert.equal((await browse(w, login)).status, 200, "the refused refresh changed nothing");
});

test("a refused login is counted with its reason, and the row names no home or token", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const cases = [
    ["", "login_missing"],
    [`<loginToken><token>${login.token}</token></loginToken>`, "login_partial"],
    [`<loginToken><token>${login.token}</token><householdId>${HOME_2}</householdId></loginToken>`, "login_other_home"],
    [`<loginToken><token>${"0".repeat(64)}</token><householdId>${HOME_1}</householdId></loginToken>`, "login_old_token"],
  ];
  for (const [xml, reason] of cases) {
    const points = [];
    const deferred = [];
    const usage = { dataset: { writeDataPoint: (point) => points.push(point) }, telemetryEnabled: async () => true, defer: (work) => deferred.push(work) };
    const { status, text } = await postRaw(w, browseEnvelope(xml), usage);
    assert.equal(status, 500);
    assert.match(text, /Client\.AuthTokenExpired/);
    for (let seen = 0; seen < deferred.length; seen = deferred.length) await Promise.all(deferred.slice(seen));
    assert.deepEqual(points.map((point) => `${point.blobs[0]} ${point.blobs[8]}`).sort(), ["sonos_fault Client.AuthTokenExpired:getMetadata", `sonos_link ${reason}`]);
    assert.ok(!JSON.stringify(points).includes(login.token) && !JSON.stringify(points).includes("Sonos_HOME"));
  }
});

test("one token pair per link: a second getDeviceAuthToken for the same code fails and the first pair keeps working", async () => {
  const w = world();
  const { code, login } = await fullLink(w);
  const second = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.match(second.text, /Client\.NOT_LINKED_FAILURE/);
  assert.equal((await browse(w, login)).status, 200);
});

test("a getAppLink for a linked home changes nothing stored until the new link is confirmed and its tokens are fetched", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "fa" });
  const before = JSON.stringify(rows(w.db, "sonos_homes"));
  const code = await startLink(w);
  assert.equal(JSON.stringify(rows(w.db, "sonos_homes")), before);
  assert.equal((await browse(w, login)).status, 200);
  const early = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.match(early.text, /Client\.NOT_LINKED_RETRY/);
  assert.equal(JSON.stringify(rows(w.db, "sonos_homes")), before);
  w.clock.now += 3_600_001;
  assert.equal((await w.api({ op: "confirm", code, language: "en" })).status, 404);
  assert.equal(JSON.stringify(rows(w.db, "sonos_homes").map((row) => [row.token_hash, row.story_language])), JSON.stringify(JSON.parse(before).map((row) => [row.token_hash, row.story_language])));
});

test("a start on a linked home leaves its row byte-identical, and a home keeps at most 3 pending rows (the 4th start drops the oldest)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "fa", proof: PROOF });
  const before = JSON.stringify(rows(w.db, "sonos_homes"));
  const codes = [];
  for (let i = 0; i < 5; i += 1) {
    w.clock.now += 1000;
    codes.push(await startLink(w));
    assert.equal(JSON.stringify(rows(w.db, "sonos_homes")), before, "starting never writes the home row");
  }
  assert.equal(rows(w.db, "sonos_pending_links").length, 3);
  await startLink(w, HOME_2);
  assert.equal(rows(w.db, "sonos_pending_links").length, 4, "another home has its own cap");
  assert.equal((await w.api({ op: "confirm", code: codes[0], language: "en" })).status, 404, "the oldest pending row went");
  assert.equal((await w.api({ op: "confirm", code: codes[4], language: "en" })).status, 200, "the newest stays");
  assert.equal((await browse(w, login)).status, 200);
});

test("a relink without a proof clears the stored proof and its hash, as the app forgets it too (review 2, finding 4)", async () => {
  const w = world();
  await fullLink(w, { language: "fa", proof: PROOF });
  assert.notEqual(rows(w.db, "sonos_homes")[0].proof_hash, null);
  await fullLink(w, { language: "en" });
  const [row] = rows(w.db, "sonos_homes");
  assert.deepEqual([row.proof_hash, row.proof, row.story_language], [null, null, "en"]);
  assert.equal((await w.api({ op: "unlink", proof: PROOF })).json.removed, 0, "no home holds the old proof any more");
});

test("a database without the proof column still links: the row is written without the proof and the home has no subscription (review 2, finding 1)", async () => {
  const w = world();
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN proof; ALTER TABLE sonos_pending_links DROP COLUMN proof");
  const warned = [];
  const original = console.warn;
  console.warn = (line) => warned.push(String(line));
  try {
    const { login } = await fullLink(w, { language: "en", proof: PROOF });
    const browsed = await browse(w, login);
    assert.equal(browsed.status, 200);
    assert.equal(rows(w.db, "sonos_homes").length, 1);
    await fullLink(w, { language: "fa" });
    assert.equal(rows(w.db, "sonos_homes")[0].story_language, "fa", "a relink works too");
  } finally {
    console.warn = original;
  }
  assert.ok(warned.some((line) => line.includes("fallback=no-proof-column")));
  assert.ok(warned.every((line) => !line.includes(PROOF) && !line.includes(HOME_1)));
});

test("every link call purges expired pending links, not only getAppLink", async () => {
  const w = world();
  await startLink(w, HOME_2);
  assert.equal(rows(w.db, "sonos_pending_links").length, 1);
  w.clock.now += 3_700_000;
  await w.api({ op: "confirm", code: "0".repeat(32), language: "en" });
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
  await startLink(w, HOME_2);
  w.clock.now += 3_700_000;
  await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${"0".repeat(32)}</ns:linkCode>`);
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
  await startLink(w, HOME_2);
  w.clock.now += 3_700_000;
  await w.api({ op: "unlink", proof: PROOF });
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
});

test("a wrong household, an unknown code and an expired code are the permanent not-linked failure", async () => {
  const w = world();
  const code = await startLink(w);
  await w.api({ op: "confirm", code, language: "en" });
  const wrong = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_2}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.match(wrong.text, /Client\.NOT_LINKED_FAILURE/);
  assert.match(wrong.text, /<SonosError>6<\/SonosError>/);
  const unknown = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${"0".repeat(32)}</ns:linkCode>`);
  assert.match(unknown.text, /Client\.NOT_LINKED_FAILURE/);
  w.clock.now += 3_600_001;
  const expired = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.match(expired.text, /Client\.NOT_LINKED_FAILURE/);
  assert.equal((await w.api({ op: "confirm", code, language: "en" })).status, 404);
  assert.equal(rows(w.db, "sonos_homes").length, 0);
});

test("the confirm call checks its input: language, code and proof", async () => {
  const w = world();
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "xx" })).status, 400);
  assert.equal((await w.api({ op: "confirm", code: "short", language: "fa" })).status, 400);
  assert.equal((await w.api({ op: "confirm", code, language: "fa", proof: "x y" })).status, 400);
  assert.equal((await w.api({ op: "nope" })).status, 400);
  assert.equal((await w.api({ op: "confirm", code: "f".repeat(32), language: "fa" })).status, 404);
  assert.equal((await w.api({ op: "confirm", code, language: "fa", proof: PROOF })).status, 200);
});

test("an unlinked request, a wrong token and a request with no database all fault; a linked one browses", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const anonymous = await browse(w, null);
  assert.equal(anonymous.status, 500);
  assert.match(anonymous.text, /Client\.AuthTokenExpired/);
  const wrongToken = await browse(w, { ...login, token: "f".repeat(64) });
  assert.match(wrongToken.text, /Client\.AuthTokenExpired/);
  const otherHome = await browse(w, { ...login, householdId: HOME_2 });
  assert.match(otherHome.text, /Client\.AuthTokenExpired/);
  const ok = await browse(w, login);
  assert.equal(ok.status, 200);
  const noDb = await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: envelope("getMetadata", "<ns:id>root</ns:id>", login) }), bucket, "", serveObject, undefined, undefined, { db: undefined });
  assert.equal(noDb.status, 500);
  assert.match(await noDb.text(), /Server\.ServiceUnavailable/);
});

test("the root of a linked home starts with the Story language row and shows the saved language's shelves in the phone's words", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "fa" });
  const english = (await browse(w, login, "root", { language: "en" })).text;
  assert.match(english, /<title>Story language: Farsi<\/title>/);
  assert.match(english, /<artist>Tap to change · saved for your home<\/artist>/);
  assert.ok(english.indexOf("Story language") < english.indexOf("Bedtime: 10 minutes or less"));
  assert.match(english, /<id>lang:fa-en\/bedtime<\/id>/);
  assert.match(english, /<id>pick:en<\/id>/);
  assert.ok(!/Other languages/.test(english), "no Other languages row");
  const farsi = (await browse(w, login, "root", { language: "fa-IR" })).text;
  assert.match(farsi, /<title>زبان قصه‌ها: فارسی<\/title>/);
  assert.match(farsi, /<artist>برای تغییر بزنید · برای خانه‌ی شما ذخیره می‌شود<\/artist>/);
  assert.match(farsi, /<id>lang:fa\/bedtime<\/id>/, "the same story and phone language needs no label in the id");
});

test("a shelf in the saved language lists its books with the phone-language title and no age part; the story-language-only shelf keeps its own words", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "fa" });
  const shelf = (await browse(w, login, "lang:fa-en/bedtime", { language: "en" })).text;
  assert.match(shelf, /<title>دخترک<\/title>/);
  assert.match(shelf, /<album>Goldilocks &amp; Bears · 9 min<\/album>/);
  assert.ok(!/Ages 3/.test(shelf));
  const same = (await browse(w, login, "lang:fa/bedtime", { language: "fa" })).text;
  assert.match(same, /<album>[^<]*۹ دقیقه[^<]*<\/album>/);
  assert.ok(!/Goldilocks/.test(same), "no second title when the two languages are the same");
});

test("the picker lists the saved language first as current, then the rest with their story counts, in the phone's language", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en" });
  const pick = (await browse(w, login, "pick:en", { language: "en" })).text;
  const titles = [...pick.matchAll(/<title>([^<]*)<\/title>/g)].map((match) => match[1]);
  assert.deepEqual(titles, ["English", "فارسی"]);
  assert.match(pick, /<artist>English · current<\/artist>/);
  assert.match(pick, /<artist>Farsi · 1 story<\/artist>/);
  assert.match(pick, /<id>setlang:fa:en<\/id>/);
});

test("browsing setlang saves the language for the home and answers with the new root; the catalog token follows it", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en" });
  const update = (await w.soap("getLastUpdate", "", { login })).text;
  const saved = await browse(w, login, "setlang:fa:en");
  assert.equal(saved.status, 200);
  assert.match(saved.text, /<title>Story language: Farsi<\/title>/);
  assert.match(saved.text, /<id>lang:fa-en\/bedtime<\/id>/);
  assert.equal(rows(w.db, "sonos_homes")[0].story_language, "fa");
  assert.notEqual((await w.soap("getLastUpdate", "", { login })).text, update);
  assert.match((await browse(w, login, "root")).text, /Story language: Farsi/);
  assert.match((await browse(w, login, "setlang:zz:en")).text, /Client\.ItemNotFound/);
  assert.match((await browse(w, null, "setlang:fa:en")).text, /Client\.AuthTokenExpired/);
});

test("the Dino app's story language is what the home starts with, and a home with no books in it falls back to the phone's language", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "de" });
  const root = (await browse(w, login, "root", { language: "fa" })).text;
  assert.match(root, /<title>زبان قصه‌ها: فارسی<\/title>/);
});

test("one row per home: a second home linked with the same subscription replaces the first; another subscription keeps both", async () => {
  const w = world();
  const first = await fullLink(w, { household: HOME_1, proof: PROOF });
  const second = await fullLink(w, { household: HOME_2, proof: PROOF });
  const homes = rows(w.db, "sonos_homes");
  assert.equal(homes.length, 1);
  assert.equal((await browse(w, second.login)).status, 200);
  assert.match((await browse(w, first.login)).text, /Client\.AuthTokenExpired/);
  const third = await fullLink(w, { household: "Sonos_HOME_THREE", proof: "android:uk.sirous.dinoreader.sub.yearly:token-200002" });
  assert.equal(rows(w.db, "sonos_homes").length, 2);
  assert.equal((await browse(w, second.login)).status, 200);
  assert.equal((await browse(w, third.login)).status, 200);
  await fullLink(w, { household: HOME_2, language: "en", proof: PROOF });
  assert.equal(rows(w.db, "sonos_homes").length, 2, "the same home linking again keeps its one row");
});

test("refreshAuthToken gives new tokens for the right token and key and retires the old ones", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const wrongKey = await w.soap("refreshAuthToken", "", { login: { ...login, key: "0".repeat(64) } });
  assert.match(wrongKey.text, /Client\.AuthTokenExpired/);
  const refreshed = await w.soap("refreshAuthToken", "", { login });
  assert.equal(refreshed.status, 200);
  const next = { ...login, token: between(refreshed.text, "authToken"), key: between(refreshed.text, "privateKey") };
  assert.notEqual(next.token, login.token);
  assert.match((await browse(w, login)).text, /Client\.AuthTokenExpired/);
  assert.equal((await browse(w, next)).status, 200);
  assert.match((await w.soap("refreshAuthToken", "", { login: null })).text, /Client\.AuthTokenExpired/);
});

test("unlinking before Sonos asks for the token also drops the confirmed pending link, so no token is issued with the revoked proof", async () => {
  const w = world();
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "fa", proof: PROOF })).status, 200);
  assert.deepEqual((await w.api({ op: "unlink", proof: PROOF })).json, { removed: 0 });
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
  const { text } = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.match(text, /Client\.NOT_LINKED_FAILURE/);
  assert.equal(rows(w.db, "sonos_homes").length, 0);
});

test("unlink deletes the homes of one subscription proof and nothing else; the removed home's token faults", async () => {
  const w = world();
  const { login } = await fullLink(w, { household: HOME_1, proof: PROOF });
  const other = await fullLink(w, { household: HOME_2, proof: "android:uk.sirous.dinoreader.sub:token-300003" });
  assert.equal((await w.api({ op: "unlink", proof: "bad proof" })).status, 400);
  assert.deepEqual((await w.api({ op: "unlink", proof: PROOF })).json, { removed: 1 });
  assert.deepEqual((await w.api({ op: "unlink", proof: PROOF })).json, { removed: 0 });
  assert.match((await browse(w, login)).text, /Client\.AuthTokenExpired/);
  assert.equal((await browse(w, other.login)).status, 200);
});

test("a link started later deletes pending rows past their hour and homes idle for 400 days; a use is noted at most once a day", async () => {
  const w = world();
  const { login } = await fullLink(w);
  const day = 86_400_000;
  w.clock.now += day + 1;
  assert.equal((await browse(w, login)).status, 200);
  assert.equal(rows(w.db, "sonos_homes")[0].last_seen, w.clock.now);
  const seen = w.clock.now;
  w.clock.now += 1000;
  await browse(w, login);
  assert.equal(rows(w.db, "sonos_homes")[0].last_seen, seen, "not written again within a day");
  await startLink(w, HOME_2);
  w.clock.now += 3_700_000;
  await startLink(w, HOME_2);
  assert.equal(rows(w.db, "sonos_pending_links").length, 1);
  w.clock.now += 401 * day;
  await startLink(w, HOME_2);
  assert.equal(rows(w.db, "sonos_homes").length, 0);
});

test("a D1 failure is a service-unavailable fault, logged by error name only", async () => {
  const w = world();
  const lines = [];
  const original = console.warn;
  console.warn = (line) => lines.push(String(line));
  try {
    w.db.sqlite.exec("DROP TABLE sonos_homes");
    const { login } = { login: { token: "t".repeat(64), key: "k".repeat(64), householdId: HOME_1 } };
    const response = await browse(w, login);
    assert.match(response.text, /Server\.ServiceUnavailable/);
    const confirm = await w.api({ op: "unlink", proof: PROOF });
    assert.equal(confirm.status, 503);
  } finally {
    console.warn = original;
  }
  assert.ok(lines.length >= 2);
  for (const line of lines) assert.match(line, /^sonos link d1 error=\w+$/);
});

test("the request reader finds the login token in the header only, and the link parameters in the body", () => {
  const login = { token: "T1", key: "K1", householdId: "H1" };
  const parsed = parseSonosRequest(envelope("getDeviceAuthToken", "<ns:householdId>H2</ns:householdId><ns:linkCode>abc</ns:linkCode>", login));
  assert.deepEqual(parsed.login, login);
  assert.equal(parsed.householdId, "H2");
  assert.equal(parsed.linkCode, "abc");
  const forged = parseSonosRequest(envelope("getMetadata", "<ns:id>root</ns:id><loginToken><token>X</token><key>Y</key><householdId>Z</householdId></loginToken>"));
  assert.equal(forged.login, null);
});

test("the story-language words cover every label language, and every story language is one the labels know", () => {
  assert.deepEqual([...STORY_LANGUAGES].sort(), [...LABEL_LANGUAGES].sort());
  for (const language of STORY_LANGUAGES) {
    assert.ok(storyLanguageTitle(language, "X").includes("X"), language);
    assert.ok(storyLanguageTap(language).length > 5 && currentWord(language).length > 1, language);
  }
  assert.notEqual(storyLanguageTitle("fa", "X"), storyLanguageTitle("en", "X"));
});

test("without links the service stays the anonymous one: no token needed, link calls unsupported", async () => {
  const request = new Request("https://dino.test/sonos", { method: "POST", body: envelope("getMetadata", "<ns:id>root</ns:id>") });
  assert.equal((await handleSonos(request, bucket, "", serveObject)).status, 200);
  const link = await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: envelope("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId>`) }), bucket, "", serveObject);
  assert.match(await link.text(), /Unsupported call/);
});

// Slice 439: a linked home with an active Dino subscription plays the paid books; every other home hears the spoken "subscribe in the Dino app" message.
const ID_P = "7d0e5a4e000040008000000000000009";
const bookP = { schemaVersion: 1, title: "Big Paid", language: "en", version: 2, added: "2026-11-02", access: "paid", ageMin: 3, ageMax: 5, audio: { en: { version: 3, bytes: 5, listenSeconds: 420 }, fa: { version: 3, bytes: 5, listenSeconds: 420 } } };
const SUBSCRIBE_KEY = "dinoreader/sonos/subscribe-en.m4a";
const paidFiles = () => ({ DOWNLOADS: bucketOf([...bookFiles(ID_A, bookA, ["en", "fa"]), ...bookFiles(ID_P, bookP, ["en", "fa"]), [SUBSCRIBE_KEY, Buffer.from("spoken")]]) });
const ACTIVE = { kind: "status", status: { state: "active", expiresAt: "2027-01-01T00:00:00Z" } };
const status = (state) => ({ kind: "status", status: { state, expiresAt: null } });
const PAID_URI = `https://dino.test/api/stories/${ID_P}/listen/en?v=3`;
const SUBSCRIBE_URI = "https://dino.test/sonos/subscribe/en.m4a";

async function mediaUri(w, login, id = ID_P, files = paidFiles()) {
  return w.soap("getMediaURI", `<ns:id>track:en:${id}</ns:id>`, { login, files });
}

test("confirm keeps the subscription proof as sent and refuses a single-book or Windows proof with a clear reason (C1)", async () => {
  const w = world();
  const code = await startLink(w);
  const book = await w.api({ op: "confirm", code, language: "en", proof: "ios:uk.sirous.dinoreader.book.big_paid:txn-5555555" });
  assert.deepEqual([book.status, book.json], [400, { error: "not_subscription" }]);
  assert.equal((await w.api({ op: "confirm", code, language: "en", proof: "windows::keykeykey" })).json.error, "not_subscription");
  assert.equal((await w.api({ op: "confirm", code, language: "en", proof: PROOF })).status, 200);
  assert.equal(rows(w.db, "sonos_pending_links")[0].proof, PROOF);
  await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF);
  assert.notEqual(rows(w.db, "sonos_homes")[0].proof_hash, null);
});

const IP = "203.0.113.7";
const SHELF_ALL = "<ns:id>lang:en/all</ns:id><ns:index>0</ns:index><ns:count>50</ns:count>";
const PAID_MEDIA = `/sonos/media/en/${ID_P}.m4a`;

test("confirm asks the store first: a lapsed, unknown or unverifiable proof is refused and never stored, and the limiter key is the connection's IP, not the home hash (review 1, finding 3)", async () => {
  const cases = [[status("expired"), 403, "subscription_inactive"], [{ kind: "bad-proof" }, 403, "subscription_inactive"], [{ kind: "rate-limited" }, 429, "rate_limited"], [{ kind: "cannot-verify" }, 503, "unavailable"]];
  for (const [answer, httpStatus, error] of cases) {
    const w = world();
    const code = await startLink(w);
    w.sub.answer = answer;
    const refused = await w.api({ op: "confirm", code, language: "en", proof: PROOF }, { "CF-Connecting-IP": IP });
    assert.deepEqual([refused.status, refused.json], [httpStatus, { error }], answer.kind);
    assert.equal(rows(w.db, "sonos_pending_links")[0].proof, null, "a refused proof is not stored");
    assert.deepEqual(w.sub.asked, [{ proof: PROOF, clientKey: IP }]);
  }
  const w = world();
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "en", proof: PROOF })).status, 200);
  assert.equal(w.sub.asked.at(-1).clientKey, "unknown", "no IP header: the gate's own 'unknown' key, never a per-home key");
  assert.equal((await w.api({ op: "confirm", code: await startLink(w, HOME_2), language: "en" })).status, 200);
  assert.equal(w.sub.asked.length, 1, "a link without a proof asks the store nothing");
});

test("with the paid-books switch off, confirm links the home without storing the proof and renew answers 'paid_books_off' with a 200, never a 503 (review 2, finding 2)", async () => {
  const w = world();
  const code = await startLink(w);
  w.sub.answer = { kind: "off" };
  const confirmed = await w.api({ op: "confirm", code, language: "en", proof: PROOF });
  assert.equal(confirmed.status, 200);
  assert.deepEqual([rows(w.db, "sonos_pending_links")[0].proof, rows(w.db, "sonos_pending_links")[0].proof_hash], [null, null]);
  const linked = await fullLink(w, { language: "en", proof: PROOF });
  assert.equal(rows(w.db, "sonos_homes")[0].proof, null, "no proof is stored while the switch is off");
  w.sub.answer = ACTIVE;
  const second = await fullLink(w, { household: HOME_2, language: "en", proof: PROOF });
  assert.ok(second.login.token !== linked.login.token);
  w.sub.answer = { kind: "off" };
  const renewed = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.deepEqual([renewed.status, renewed.json.status], [200, "paid_books_off"]);
  assert.equal(rows(w.db, "sonos_homes").find((row) => row.proof !== null).proof, PROOF, "nothing was swapped");
});

test("an active subscription plays a paid book: no access word, canPlay, and getMediaURI hands the player the Worker's media URL with the home's own Sonos token, never the proof (C2, review 1 finding 2)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const shown = await w.soap("getMetadata", SHELF_ALL, { login, files: paidFiles() });
  assert.match(shown.text, /<album>Ages 3–5 · 7 min<\/album>.*?<canPlay>true<\/canPlay>/s);
  const asked = w.sub.asked.length;
  const played = await mediaUri(w, login);
  assert.equal(played.status, 200);
  assert.match(played.text, new RegExp(`<getMediaURIResult>https://dino\\.test${PAID_MEDIA.replace("/", "/")}</getMediaURIResult>`));
  assert.match(played.text, new RegExp(`<httpHeaders><httpHeader><header>Authorization</header><value>Bearer ${login.token}</value></httpHeader></httpHeaders></getMediaURIResponse>`));
  assert.doesNotMatch(played.text, /txn-100001|X-Purchase-Proof|listen/, "the proof never leaves the Worker");
  assert.equal(w.sub.asked.length, asked, "getMediaURI does not call the store");
  const free = await mediaUri(w, login, ID_A);
  assert.doesNotMatch(free.text, /httpHeaders/, "a free book carries no header");
});

test("confirm says whether the proof was stored: true when kept, false with no proof, with the switch off, or on a database without the proof column (review 3, finding 1)", async () => {
  const w = world();
  const kept = await w.api({ op: "confirm", code: await startLink(w), language: "en", proof: PROOF, claim: "c".repeat(32) });
  assert.equal(kept.json.proofStored, true);
  assert.equal(kept.json.claimStored, true, "with the claim column the claim is kept");
  assert.equal((await w.api({ op: "confirm", code: await startLink(w, HOME_2), language: "en" })).json.proofStored, false);
  w.sub.answer = { kind: "off" };
  assert.equal((await w.api({ op: "confirm", code: await startLink(w), language: "en", proof: PROOF })).json.proofStored, false);
  const old = world();
  old.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN proof; ALTER TABLE sonos_pending_links DROP COLUMN proof");
  const original = console.warn;
  console.warn = () => {};
  try {
    assert.equal((await old.api({ op: "confirm", code: await startLink(old), language: "en", proof: PROOF })).json.proofStored, false);
  } finally {
    console.warn = original;
  }
});

test("with the paid-books switch off, a linked home's paid book plays like everyone else's, with or without a proof, never the subscribe clip (review 3, finding 2)", async () => {
  const w = world();
  const withProof = await fullLink(w, { household: HOME_1, language: "en", proof: PROOF });
  const without = await fullLink(w, { household: HOME_2, language: "en" });
  assert.equal((await w.get(PAID_MEDIA, { token: without.login.token, files: paidFiles() })).text, "spoken", "switch on, no subscription: the message");
  w.sub.answer = { kind: "off" };
  for (const { login } of [withProof, without]) {
    assert.deepEqual((({ status, text }) => [status, text])(await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })), [200, "m4a"]);
  }
});

test("a Range or HEAD request is answered from the kept answer, so the store-call limit cannot cut a book mid-play; only the first request asks the store (review 3, finding 5)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a");
  const asked = w.sub.asked.length;
  w.sub.answer = { kind: "rate-limited" };
  const ranged = await w.get(PAID_MEDIA, { token: login.token, files: paidFiles(), headers: { Range: "bytes=1-2" } });
  assert.deepEqual([ranged.status, ranged.text], [200, "m4a"], "the file is served (the test's object server ignores Range), not a 503");
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles(), method: "HEAD" })).status, 200);
  assert.equal(w.sub.asked.length, asked, "neither continuation asked the store");
  w.clock.now += 11 * 60_000;
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles(), headers: { Range: "bytes=1-2" } })).status, 503, "past the kept answer's time the store is asked again");
});

test("a browse keys the store-call limiter on the linked home, whatever the caller's IP (review 3, finding 1)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  w.sub.asked.length = 0;
  assert.equal((await browse(w, login, "root", { headers: { "CF-Connecting-IP": IP } })).status, 200);
  const keys = w.sub.asked.map((ask) => ask.clientKey);
  assert.ok(keys.length > 0 && keys.every((key) => key === `home:${rows(w.db, "sonos_homes")[0].home_hash}`), JSON.stringify(keys));
});

test("the media route streams the paid book for an active or grace subscription and asks the store with the stored proof at play time (C2)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const file = await w.get(PAID_MEDIA, { token: login.token, files: paidFiles(), headers: { "CF-Connecting-IP": IP } });
  assert.deepEqual([file.status, file.text], [200, "m4a"]);
  assert.equal(file.headers.get("Cache-Control"), "private, no-store");
  assert.deepEqual(w.sub.asked.at(-1), { proof: PROOF, clientKey: `home:${rows(w.db, "sonos_homes")[0].home_hash}` }, "a Sonos call keys the limiter on the linked home, not the shared Sonos IP (review 3, finding 1)");
  w.sub.answer = status("grace");
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a", "a grace period still plays");
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles(), method: "HEAD" })).status, 200);
});

test("the media route refuses a missing or wrong token, a book that is not paid and a POST (review 1, finding 2)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const asked = w.sub.asked.length;
  assert.equal((await w.get(PAID_MEDIA, { files: paidFiles() })).status, 401);
  assert.equal((await w.get(PAID_MEDIA, { token: "f".repeat(64), files: paidFiles() })).status, 401);
  assert.equal((await w.get(PAID_MEDIA, { token: PROOF, files: paidFiles() })).status, 401, "the store proof is not a credential");
  assert.equal((await w.get(`/sonos/media/en/${ID_A}.m4a`, { token: login.token, files: paidFiles() })).status, 404, "a free book is not served here");
  assert.equal((await w.get("/sonos/media/en/nope.m4a", { token: login.token, files: paidFiles() })).status, 404);
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles(), method: "POST" })).status, 405);
  assert.equal(w.sub.asked.length, asked, "none of these reached the store");
  assert.ok(isSonosPath(PAID_MEDIA) && !isSonosPath("/sonos/media/en/x.mp3") && !isSonosPath("/sonos/media/../x.m4a"));
});

test("a lapsed, unknown or missing subscription plays the spoken subscribe message from the media route, and the shelf lists the book playable with 'In the Dino app' (C2, C5, review 1 finding 9)", async () => {
  for (const answer of [status("expired"), status("revoked"), { kind: "bad-proof" }]) {
    const w = world();
    const { login } = await fullLink(w, { language: "en", proof: PROOF });
    w.sub.answer = answer;
    const played = await mediaUri(w, login);
    assert.match(played.text, /<getMediaURIResult>https:\/\/dino\.test\/sonos\/media\/en\//, "the same media URL: the route decides");
    const message = await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
    assert.deepEqual([message.status, message.text], [200, "spoken"], answer.kind);
    const shown = await w.soap("getMetadata", SHELF_ALL, { login, files: paidFiles() });
    assert.match(shown.text, /<album>Ages 3–5 · 7 min<\/album>.*?<canPlay>true<\/canPlay>/s, "playable, so the message is reachable from browse");
    assert.doesNotMatch(shown.text, /In the Dino app/);
  }
});

test("an anonymous browse still lists a paid book unplayable and its getMediaURI faults (Slice 437 A1)", async () => {
  const request = new Request("https://dino.test/sonos", { method: "POST", body: envelope("getMetadata", SHELF_ALL) });
  const shown = await (await handleSonos(request, paidFiles(), "", serveObject)).text();
  assert.match(shown, /<album>[^<]* · \d+ min<\/album>.*?<canPlay>false<\/canPlay>/s);
  assert.doesNotMatch(shown, /In the Dino app/);
});

test("a home linked with no subscription never asks the store about a proof and hears the message; its free books still play (C2, C5)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en" });
  const message = await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(message.text, "spoken");
  assert.ok(w.sub.asked.every((asked) => asked.proof === ""), "only the paid-books switch is read, with no proof");
  assert.match((await mediaUri(w, login, ID_A)).text, /<getMediaURIResult>https:\/\/dino\.test\/api\/stories\/[0-9a-f]+\/listen\/en\?v=3<\/getMediaURIResult>/);
});

test("the message is in the book's language and the subscription is checked again at every play (C2, C3)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const files = { DOWNLOADS: bucketOf([...bookFiles(ID_P, bookP, ["en", "fa"]), ["dinoreader/sonos/subscribe-fa.m4a", Buffer.from("parlé")], [SUBSCRIBE_KEY, Buffer.from("spoken")]]) };
  assert.equal((await w.get(`/sonos/media/fa/${ID_P}.m4a`, { token: login.token, files })).text, "m4a");
  w.sub.answer = status("expired");
  assert.equal((await w.get(`/sonos/media/fa/${ID_P}.m4a`, { token: login.token, files })).text, "parlé");
  assert.equal(w.sub.asked.length, 3, "each play asks the subscription source again (the link's own check is the first)");
});

test("a subscribe clip missing from R2 plays the English one, and with that missing too the media route answers 503, never 404, and logs the miss (review 3, finding 6)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  w.sub.answer = status("expired");
  const warnings = [];
  const realWarn = console.warn;
  console.warn = (line) => warnings.push(String(line));
  try {
    const noFa = { DOWNLOADS: bucketOf([...bookFiles(ID_P, bookP, ["en", "fa"]), [SUBSCRIBE_KEY, Buffer.from("spoken")]]) };
    assert.equal((await w.get(`/sonos/media/fa/${ID_P}.m4a`, { token: login.token, files: noFa })).text, "spoken", "no Farsi clip yet: the English one plays");
    assert.ok(warnings.some((line) => line.includes("language=fa")), "the miss is logged");
    const none = { DOWNLOADS: bucketOf([...bookFiles(ID_P, bookP, ["en", "fa"])]) };
    for (const path of [PAID_MEDIA, `/sonos/media/fa/${ID_P}.m4a`]) {
      assert.equal((await w.get(path, { token: login.token, files: none })).status, 503, `${path}: no clip at all is a 503`);
    }
    assert.ok(warnings.some((line) => line.includes("language=en")));
  } finally {
    console.warn = realWarn;
  }
});

test("a store error or rate limit keeps the home's last real answer for ten minutes, then the message plays (review 1, finding 10)", async () => {
  for (const failing of [{ kind: "cannot-verify" }, { kind: "rate-limited" }, { kind: "off" }]) {
    const w = world();
    const { login } = await fullLink(w, { language: "en", proof: PROOF });
    assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a");
    w.sub.answer = failing;
    assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a", `${failing.kind}: a paying home keeps playing`);
    assert.match((await w.soap("getMetadata", SHELF_ALL, { login, files: paidFiles() })).text, /<album>Ages 3–5 · 7 min<\/album>/, "and keeps its shelf");
    w.clock.now += 11 * 60_000;
    const after = await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
    if (failing.kind === "off") assert.equal(after.text, "m4a", "the switch is off: the paid books are free for everyone, as on the app's own route");
    else assert.equal(after.status, 503, "the kept answer ends after its time; the store is unknown, so the player retries");
  }
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  for (const failing of [{ kind: "cannot-verify" }, { kind: "rate-limited" }]) {
    w.sub.answer = failing;
    const unknown = await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
    assert.equal(unknown.status, 503, `${failing.kind}, no earlier answer: the player retries, never the subscribe clip (review 2, finding 5)`);
    assert.notEqual(unknown.text, "spoken");
  }
  w.sub.answer = { kind: "off" };
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a", "switch off, no earlier answer: the paid books play (review 3, finding 2)");
  w.sub.answer = ACTIVE;
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a");
  w.sub.answer = status("expired");
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "spoken", "a real lapsed answer replaces the kept one at once");
});

test("the catalog token never depends on a per-home answer: a browse, a lapse or a cold isolate leave it alone; getLastUpdate never asks the store about a proof (Slice 466 item 4)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const token = async () => between((await w.soap("getLastUpdate", "", { login, files: paidFiles() })).text, "catalog");
  const browseOnce = () => w.soap("getMetadata", SHELF_ALL, { login, files: paidFiles() });
  w.sub.asked.length = 0;
  const first = await token();
  assert.ok(w.sub.asked.every((asked) => asked.proof === ""), "polling reads only the paid-books switch, never a proof");
  await browseOnce();
  assert.equal(await token(), first, "a browse that saw the active subscription does not move the token");
  resetSubscriptionAnswers(); // a cold isolate: no kept answers
  assert.equal(await token(), first, "and neither does a cold isolate");
  w.sub.answer = status("expired");
  await browseOnce();
  assert.equal(await token(), first, "nor a lapsed answer");
});

test("the catalog token moves when the paid-books switch flips, with or without a proof (Slice 466 item 5)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en" });
  const token = async () => between((await w.soap("getLastUpdate", "", { login, files: paidFiles() })).text, "catalog");
  const on = await token();
  w.sub.answer = { kind: "off" };
  const off = await token();
  assert.notEqual(on, off, "switching the paid books off unlocks them, so the poll token moves");
  w.sub.answer = ACTIVE;
  assert.equal(await token(), on, "and back on moves it back");
});

test("the media route accepts the token a refresh just replaced for an hour, browse never does (Slice 466 item 2)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const refreshed = await w.soap("refreshAuthToken", "", { login });
  const next = between(refreshed.text, "authToken");
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a", "a track queued before the refresh still plays");
  assert.equal((await w.get(PAID_MEDIA, { token: next, files: paidFiles() })).text, "m4a");
  assert.match((await browse(w, login)).text, /Client\.AuthTokenExpired/, "browse still needs the current token");
  w.clock.now += 3_600_000 + 1;
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).status, 401, "after the hour the old token is refused");
  assert.equal((await w.get(PAID_MEDIA, { token: next, files: paidFiles() })).text, "m4a");
});

test("a database without the previous-token columns still refreshes and plays with the current token (Slice 466 item 2)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN prev_token_hash");
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN prev_token_at");
  const original = console.warn;
  console.warn = () => {};
  try {
    const refreshed = await w.soap("refreshAuthToken", "", { login });
    assert.equal(refreshed.status, 200);
    assert.equal((await w.get(PAID_MEDIA, { token: between(refreshed.text, "authToken"), files: paidFiles() })).text, "m4a");
  } finally {
    console.warn = original;
  }
});

test("a claim held only by a pending link (callback not run yet) answers unknown_home, not unknown_claim (Slice 512 review #2)", async () => {
  const w = world();
  const claim = "e".repeat(32);
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "en", claim })).status, 200);
  assert.equal(rows(w.db, "sonos_homes").length, 0);
  const early = await w.api({ op: "renew", claim, newProof: PROOF });
  assert.deepEqual([early.status, early.json.error], [404, "unknown_home"], "the app keeps its claim until the home exists");
  const other = await w.api({ op: "renew", claim: "f".repeat(32), newProof: PROOF });
  assert.equal(other.json.error, "unknown_claim");
});

test("a proof is attached to a home linked without one by its claim, with no old proof and no relink (Slice 466 item 1)", async () => {
  const w = world();
  const claim = "c".repeat(32);
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "en", claim })).status, 200);
  await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  const [home] = rows(w.db, "sonos_homes");
  assert.equal(home.proof, null);
  assert.notEqual(home.claim_hash, null);
  assert.ok(!JSON.stringify(rows(w.db, "sonos_homes")).includes(claim), "only the claim's hash is kept");
  const wrong = await w.api({ op: "renew", claim: "d".repeat(32), newProof: PROOF });
  assert.deepEqual([wrong.status, wrong.json.error], [404, "unknown_claim"], "Slice 512: a claim no home holds has its own answer, so the app drops it");
  const attached = await w.api({ op: "renew", claim, newProof: PROOF });
  assert.deepEqual([attached.status, attached.json.renewed], [200, 1]);
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF);
  const swapped = await w.api({ op: "renew", claim, newProof: PROOF_RENEWED });
  assert.equal(swapped.status, 200, "the claim also swaps a later proof");
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF_RENEWED);
});

test("with the Slice 466 columns not added yet, link (proof kept, no claim), browse, refresh and media all still work (Slice 466 degrade)", async () => {
  const w = world();
  for (const column of ["claim_hash", "prev_token_hash", "prev_token_at"]) w.db.sqlite.exec(`ALTER TABLE sonos_homes DROP COLUMN ${column}`);
  w.db.sqlite.exec("ALTER TABLE sonos_pending_links DROP COLUMN claim_hash");
  const original = console.warn;
  console.warn = () => {};
  try {
    const code = await startLink(w);
    assert.equal((await w.api({ op: "confirm", code, language: "en", proof: PROOF, claim: "a".repeat(32) })).json.proofStored, true);
    const noClaim = await w.api({ op: "confirm", code: await startLink(w, HOME_2), language: "en", proof: PROOF, claim: "b".repeat(32) });
    assert.equal(noClaim.json.claimStored, false, "no claim column: the Worker kept no claim and says so");
    const { text } = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
    const login = { token: between(text, "authToken"), key: between(text, "privateKey"), householdId: HOME_1 };
    assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF, "the proof is still kept");
    assert.equal((await browse(w, login)).status, 200);
    assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "m4a");
    const refreshed = await w.soap("refreshAuthToken", "", { login });
    assert.equal(refreshed.status, 200);
    const renewed = await w.api({ op: "renew", claim: "a".repeat(32), newProof: PROOF_RENEWED });
    assert.deepEqual([renewed.status, renewed.json.error], [503, "unavailable"], "a claim with no old proof and no claim column is retry-later, never 'unknown home'");
    const byProof = await w.api({ op: "renew", claim: "a".repeat(32), oldProof: PROOF, newProof: PROOF_RENEWED });
    assert.deepEqual([byProof.status, byProof.json.renewed], [200, 1], "with the old proof the renew falls back to it");
  } finally {
    console.warn = original;
  }
});

test("a claim no home holds falls back to the old proof; a relink clears the previous token; a retried confirm keeps the first claim (review findings 2, 6, 7)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const fallback = await w.api({ op: "renew", claim: "9".repeat(32), oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.deepEqual([fallback.status, fallback.json.renewed], [200, 1]);
  const refreshed = await w.soap("refreshAuthToken", "", { login });
  assert.equal(refreshed.status, 200);
  const code = await startLink(w);
  await w.api({ op: "confirm", code, language: "en", claim: "1".repeat(32) });
  const second = await w.api({ op: "confirm", code, language: "en", claim: "2".repeat(32) });
  assert.equal(second.status, 200);
  await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).status, 401, "the token from before the relink no longer plays");
  assert.equal((await w.api({ op: "renew", claim: "2".repeat(32), newProof: PROOF })).status, 200, "check-2 #4: the claim the last confirm sent is the one stored");
  assert.equal((await w.api({ op: "renew", claim: "1".repeat(32), newProof: PROOF })).status, 404);
});

test("a home gaining a subscription moves the catalog token once, and a renew leaves it (review finding 5)", async () => {
  const w = world();
  const claim = "f".repeat(32);
  const code = await startLink(w);
  await w.api({ op: "confirm", code, language: "en", claim });
  const { text } = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  const login = { token: between(text, "authToken"), key: between(text, "privateKey"), householdId: HOME_1 };
  const token = async () => between((await w.soap("getLastUpdate", "", { login, files: paidFiles() })).text, "catalog");
  const before = await token();
  assert.equal((await w.api({ op: "renew", claim, newProof: PROOF })).status, 200);
  const after = await token();
  assert.notEqual(after, before);
  assert.equal((await w.api({ op: "renew", claim, newProof: PROOF_RENEWED })).status, 200);
  assert.equal(await token(), after);
});

test("a claim cannot take a proof another home holds; a renew with neither claim nor old proof is a bad request (Slice 466 item 1)", async () => {
  const w = world();
  await fullLink(w, { household: HOME_1, language: "en", proof: PROOF });
  const claim = "e".repeat(32);
  const code = await startLink(w, HOME_2);
  await w.api({ op: "confirm", code, language: "en", claim });
  await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_2}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  const taken = await w.api({ op: "renew", claim, newProof: PROOF });
  assert.deepEqual([taken.status, taken.json.error], [409, "proof_taken"]);
  assert.equal((await w.api({ op: "renew", newProof: PROOF })).status, 400);
  assert.equal((await w.api({ op: "renew", claim: "not-hex", newProof: PROOF })).status, 400);
});

test("Slice 512: a homes table without claim_hash reports claimStored false even though the pending row kept the claim (s466 check pass)", async () => {
  const w = world();
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN claim_hash");
  const confirmed = await w.api({ op: "confirm", code: await startLink(w), language: "en", claim: "a".repeat(32) });
  assert.equal(confirmed.status, 200);
  assert.equal(confirmed.json.claimStored, false, "the claim would be dropped when the link copies it into the homes table");
});

test("Slice 512: a fallback log names the column that was really missing (s466 review, pr-1437-check-2 #6)", async () => {
  const w = world();
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN claim_hash");
  const warned = [];
  const original = console.warn;
  console.warn = (line) => warned.push(String(line));
  try {
    const code = await startLink(w);
    await w.api({ op: "confirm", code, language: "en", proof: PROOF, claim: "a".repeat(32) });
    await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  } finally { console.warn = original; }
  assert.ok(warned.some((line) => line.includes("fallback=no-claim-column column=")), warned.join("\n"));
  assert.ok(warned.every((line) => !line.includes("column=unknown")), warned.join("\n"));
});

test("Slice 512: renew lookups are limited per client before any D1 read, and the limit resets with the window (s466 check pass)", async () => {
  const w = world();
  const headers = { "CF-Connecting-IP": "198.51.100.9" };
  const renew = () => w.api({ op: "renew", claim: "e".repeat(32), newProof: PROOF }, headers);
  for (let i = 0; i < 20; i += 1) assert.equal((await renew()).status, 404);
  const limited = await renew();
  assert.deepEqual([limited.status, limited.json.error], [429, "rate_limited"]);
  const other = await w.api({ op: "renew", claim: "e".repeat(32), newProof: PROOF }, { "CF-Connecting-IP": "198.51.100.10" });
  assert.equal(other.status, 404, "another client has its own count");
  w.clock.now += 61_000;
  assert.equal((await renew()).status, 404, "a new window");
});

test("Slice 546: renews for one claim share a Worker-wide limit keyed on the claim's hash, whatever the client IP", async () => {
  const w = world();
  const keys = [];
  const budget = new Map();
  w.links.renewLimit = async (claimHash) => { keys.push(claimHash); budget.set(claimHash, (budget.get(claimHash) ?? 0) + 1); return budget.get(claimHash) <= 2; };
  const renew = (claim, ip) => w.api({ op: "renew", claim: claim.repeat(32), newProof: PROOF }, { "CF-Connecting-IP": ip });
  assert.equal((await renew("e", "198.51.100.1")).status, 404);
  assert.equal((await renew("e", "198.51.100.2")).status, 404);
  const limited = await renew("e", "198.51.100.3");
  assert.deepEqual([limited.status, limited.json.error], [429, "rate_limited"], "a third IP shares the claim's count");
  assert.equal((await renew("d", "198.51.100.1")).status, 404, "another claim has its own count");
  assert.ok(keys.every((key) => /^[0-9a-f]{64}$/.test(key) && !key.includes("e".repeat(32))), "the limiter sees a hash, never the claim");
});

test("Slice 546: a renew limiter that refuses (no binding fails closed in index.ts) answers 429 before any D1 read; a call with no claim skips it", async () => {
  const w = world();
  w.links.renewLimit = async () => false;
  const refused = await w.api({ op: "renew", claim: "e".repeat(32), newProof: PROOF });
  assert.deepEqual([refused.status, refused.json.error], [429, "rate_limited"]);
  const byProof = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.equal(byProof.status, 404, "an old-proof-only call has no claim to key on");
});

test("withHttpHeader refuses a body without the closing tag instead of dropping the header silently (Slice 466 item 9)", async () => {
  const ok = await withHttpHeader(new Response("<getMediaURIResponse><getMediaURIResult>u</getMediaURIResult></getMediaURIResponse>"), "Authorization", "Bearer t");
  assert.match(await ok.text(), /<httpHeaders><httpHeader><header>Authorization<\/header><value>Bearer t<\/value><\/httpHeader><\/httpHeaders><\/getMediaURIResponse>/);
  const original = console.warn;
  const warned = [];
  console.warn = (line) => warned.push(String(line));
  try {
    await assert.rejects(() => withHttpHeader(new Response("<other/>"), "Authorization", "Bearer t"));
  } finally {
    console.warn = original;
  }
  assert.equal(warned.length, 1);
});

test("an old Free shelf id of a linked home opens the same list as A-Z, paid books included (Slice 771 D1; was review 1, finding 11)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const free = (text) => text.includes("Big Paid");
  const onShelf = async (shelf) => (await w.soap("getMetadata", `<ns:id>lang:en/${shelf}</ns:id><ns:index>0</ns:index><ns:count>50</ns:count>`, { login, files: paidFiles() })).text;
  assert.ok(free(await onShelf("all")), "the paid book is on A-Z");
  assert.ok(free(await onShelf("free")), "and on an old Free favourite, which no longer filters");
  assert.match(await onShelf("free"), /Goldilocks/);
  w.sub.answer = status("expired");
  assert.ok(free(await onShelf("free")), "an unsubscribed home lists it too (playing it says Plus is needed)");
});

test("a database where the proof column was not added yet still reads the home: it has no proof, its paid books play the message, nothing faults (review 1, finding 4)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN proof");
  const warned = [];
  const original = console.warn;
  console.warn = (line) => warned.push(String(line));
  try {
    assert.equal((await browse(w, login)).status, 200);
    assert.equal((await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() })).text, "spoken");
  } finally {
    console.warn = original;
  }
  assert.ok(warned.some((line) => line.includes("fallback=no-proof-column")), "reported, by name only");
  assert.ok(warned.every((line) => !line.includes(PROOF) && !line.includes(HOME_1)));
});

test("renew swaps the stored proof of the home that held the old one, once the store confirms the new one; the new proof decides from then on (C4)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const renewed = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED }, { "CF-Connecting-IP": IP });
  assert.deepEqual([renewed.status, renewed.json], [200, { renewed: 1 }]);
  assert.deepEqual(w.sub.asked.at(-1), { proof: PROOF_RENEWED, clientKey: IP }, "the store was asked about the new proof");
  const [row] = rows(w.db, "sonos_homes");
  assert.equal(row.proof, PROOF_RENEWED);
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(w.sub.asked.at(-1).proof, PROOF_RENEWED);
  assert.deepEqual((await w.api({ op: "unlink", proof: PROOF_RENEWED })).json, { removed: 1 }, "unlink finds the home by the new proof");
});

// Slice 469 item 14: with the SONOS_PROOF_KEY secret the proof is stored sealed (`enc1:`), the store is still asked about the plain proof, and plain rows from before the secret still work.
const SEAL_KEY = Buffer.alloc(32, 7).toString("base64");

test("with the proof key the stored proof is encrypted, never the plain token, and the store is asked the plain proof (slice 469 item 14)", async () => {
  const w = world();
  w.links.proofEnv = { SONOS_PROOF_KEY: SEAL_KEY };
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const [row] = rows(w.db, "sonos_homes");
  assert.match(row.proof, /^enc1:/);
  assert.ok(!row.proof.includes("txn-100001"));
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(w.sub.asked.at(-1).proof, PROOF, "the media route opens the sealed proof before asking the store");
  const renewed = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED }, { "CF-Connecting-IP": IP });
  assert.equal(renewed.json.renewed, 1);
  assert.match(rows(w.db, "sonos_homes")[0].proof, /^enc1:/, "a renew seals the new proof too");
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(w.sub.asked.at(-1).proof, PROOF_RENEWED);
});

test("a plain row from before the secret is still read, and a sealed row without the secret reads as no subscription (slice 469 item 14)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF, "no secret: stored plain, as before");
  w.links.proofEnv = { SONOS_PROOF_KEY: SEAL_KEY };
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(w.sub.asked.at(-1).proof, PROOF, "the old plain row is read with the secret set");
  const sealed = world();
  sealed.links.proofEnv = { SONOS_PROOF_KEY: SEAL_KEY };
  const linked = await fullLink(sealed, { language: "en", proof: PROOF });
  sealed.links.proofEnv = {};
  sealed.sub.asked.length = 0;
  await sealed.get(PAID_MEDIA, { token: linked.login.token, files: paidFiles() });
  assert.ok(sealed.sub.asked.every((ask) => ask.proof === ""), "a sealed row is never sent to the store as it is");
});

// Slice 469 item 16: a plain row is re-sealed on the first read once a seal exists; no seal changes nothing; a sealed row is left alone.
test("a plain proof row is re-sealed on read once the secret is set, and still reads the same proof (slice 469 item 16)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF);
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF, "no secret: the row stays plain");
  w.links.proofEnv = { SONOS_PROOF_KEY: SEAL_KEY };
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(w.sub.asked.at(-1).proof, PROOF, "the read itself still uses the plain proof");
  const [row] = rows(w.db, "sonos_homes");
  assert.match(row.proof, /^enc1:/, "the media read re-sealed the row");
  assert.ok(!row.proof.includes("txn-100001"));
  const sealedOnce = row.proof;
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(rows(w.db, "sonos_homes")[0].proof, sealedOnce, "a sealed row is not rewritten");
  assert.equal(w.sub.asked.at(-1).proof, PROOF);
});

test("a plain proof row is re-sealed by a browse (homeFor) too, and a failed write never fails the read (slice 469 item 16)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  w.links.proofEnv = { SONOS_PROOF_KEY: SEAL_KEY };
  const real = w.db.prepare.bind(w.db);
  let blocked = true;
  w.db.prepare = (sql) => (blocked && /^UPDATE sonos_homes SET proof/.test(sql) ? { bind: () => ({ run: async () => { throw new Error("d1 down"); } }) } : real(sql));
  await w.get(PAID_MEDIA, { token: login.token, files: paidFiles() });
  assert.equal(w.sub.asked.at(-1).proof, PROOF, "the read worked although the re-seal write failed");
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF, "the failed write left the row plain");
  assert.equal((await browse(w, login)).status, 200, "a browse also survives a failed re-seal write");
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF);
  blocked = false;
  assert.equal((await browse(w, login)).status, 200);
  assert.match(rows(w.db, "sonos_homes")[0].proof, /^enc1:/, "the browse (homeFor) re-sealed the row");
});

test("a plain pending proof equal to the re-sealed one is sealed too, a pending row with another proof is left alone (slice 469 item 16)", async () => {
  const w = world();
  const { login } = await fullLink(w, { language: "en", proof: PROOF });
  const same = await startLink(w, HOME_2);
  assert.equal((await w.api({ op: "confirm", code: same, language: "en", proof: PROOF })).status, 200);
  const other = await startLink(w, "Sonos_HOME_THREE_ghi789");
  assert.equal((await w.api({ op: "confirm", code: other, language: "en", proof: PROOF_THIRD })).status, 200);
  assert.deepEqual(rows(w.db, "sonos_pending_links").map((r) => r.proof).sort(), [PROOF, PROOF_THIRD]);
  w.links.proofEnv = { SONOS_PROOF_KEY: SEAL_KEY };
  assert.equal((await browse(w, login)).status, 200);
  const pending = rows(w.db, "sonos_pending_links").map((r) => r.proof);
  assert.equal(pending.filter((p) => /^enc1:/.test(p)).length, 1, "the pending row carrying the re-sealed proof is sealed");
  assert.ok(pending.includes(PROOF_THIRD), "a pending row with another proof stays as it was");
});

test("renew changes nothing unless the store confirms the new proof as active: a made-up, lapsed or unverifiable one is refused (review 1, finding 1)", async () => {
  for (const [answer, httpStatus] of [[status("expired"), 403], [{ kind: "bad-proof" }, 403], [{ kind: "rate-limited" }, 429], [{ kind: "cannot-verify" }, 503]]) {
    const w = world();
    await fullLink(w, { language: "en", proof: PROOF });
    w.sub.answer = answer;
    const refused = await w.api({ op: "renew", oldProof: PROOF, newProof: "ios:uk.sirous.dinoreader.sub.monthly:junk-junk" });
    assert.equal(refused.status, httpStatus, answer.kind);
    assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF, "the stored proof is untouched");
  }
});

test("renew refuses an unknown old proof without asking the store, a non-subscription proof and a malformed body; the same proof twice is harmless (C4)", async () => {
  const w = world();
  await fullLink(w, { language: "en", proof: PROOF });
  const asked = w.sub.asked.length;
  assert.deepEqual(await w.api({ op: "renew", oldProof: "ios:uk.sirous.dinoreader.sub.yearly:nobody-has-this", newProof: PROOF_RENEWED }), { status: 404, json: { error: "unknown_home" } });
  assert.equal(w.sub.asked.length, asked, "review high #1: a caller whose old proof no home ever swapped gets the 404 without a store call, so a gone home never answers 403/429/503");
  w.sub.answer = status("expired");
  assert.deepEqual((await w.api({ op: "renew", oldProof: "ios:uk.sirous.dinoreader.sub.yearly:nobody-has-this", newProof: PROOF_RENEWED })).status, 404, "an inactive new proof does not turn the unknown home into a 403");
  w.sub.answer = ACTIVE;
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF);
  assert.equal((await w.api({ op: "renew", oldProof: PROOF, newProof: "ios:uk.sirous.dinoreader.book.big_paid:txn-5555555" })).json.error, "not_subscription");
  assert.equal((await w.api({ op: "renew", oldProof: PROOF })).status, 400);
  assert.deepEqual((await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF })).json, { renewed: 1 });
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF);
});

test("renew is idempotent: a retry, or a stale old proof, once the new proof is held answers 200 renewed 0, and only a home holding neither is unknown (check-1 #4)", async () => {
  const w = world();
  await fullLink(w, { language: "en", proof: PROOF });
  assert.deepEqual((await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED })).json, { renewed: 1 });
  const retry = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.deepEqual([retry.status, retry.json], [200, { renewed: 0 }]);
  assert.equal(rows(w.db, "sonos_homes")[0].proof, PROOF_RENEWED);
  const neither = await w.api({ op: "renew", oldProof: "ios:uk.sirous.dinoreader.sub.yearly:nobody-has-this", newProof: "ios:uk.sirous.dinoreader.sub.yearly:nobody-has-that" });
  assert.deepEqual([neither.status, neither.json.error], [404, "unknown_home"]);
});

test("'already renewed' needs both proofs: a guessed old proof, another pairing or a different home never matches (check-2 #1, R1)", async () => {
  const w = world();
  await fullLink(w, { household: HOME_1, language: "en", proof: PROOF });
  await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  const guessed = await w.api({ op: "renew", oldProof: "ios:uk.sirous.dinoreader.sub.yearly:guessed-old-proof", newProof: PROOF_RENEWED });
  assert.deepEqual([guessed.status, guessed.json.error], [404, "unknown_home"], "an old proof the caller does not hold gets the same 404 as an unknown home");
  assert.equal((await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED })).json.renewed, 0, "both proofs known: done");
  await fullLink(w, { household: HOME_2, language: "en", proof: PROOF_THIRD });
  const other = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_THIRD });
  assert.deepEqual([other.status, other.json.error], [404, "unknown_home"], "another home holding the new proof, which never replaced the old one, never matches");
  assert.equal(rows(w.db, "sonos_homes").find((row) => row.proof === PROOF_THIRD).prev_proof_hash, null);
});

test("'already renewed' is throttled and switched like any renew: the store limit and the paid-books switch answer first (check-2 #1 and #2, R1 and R2)", async () => {
  const w = world();
  await fullLink(w, { language: "en", proof: PROOF });
  await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  w.sub.answer = { kind: "rate-limited" };
  const limited = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.deepEqual([limited.status, limited.json.error], [429, "rate_limited"]);
  w.sub.answer = { kind: "off" };
  const off = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.deepEqual([off.status, off.json], [200, { renewed: 0, status: "paid_books_off" }], "the switch is answered before any 'already renewed'");
});

test("a database without prev_proof_hash still swaps; a repeated renew then answers unknown_home; a relink clears the column (check-2 #1, R1)", async () => {
  const w = world();
  await fullLink(w, { language: "en", proof: PROOF });
  await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.notEqual(rows(w.db, "sonos_homes")[0].prev_proof_hash, null);
  await fullLink(w, { language: "en", proof: PROOF_RENEWED });
  assert.equal(rows(w.db, "sonos_homes")[0].prev_proof_hash, null, "a relink clears the recorded previous proof");
  w.db.sqlite.exec("ALTER TABLE sonos_homes DROP COLUMN prev_proof_hash");
  const original = console.warn;
  console.warn = () => {};
  try {
    assert.deepEqual((await w.api({ op: "renew", oldProof: PROOF_RENEWED, newProof: PROOF_THIRD })).json, { renewed: 1 });
    assert.equal((await w.api({ op: "renew", oldProof: PROOF_RENEWED, newProof: PROOF_THIRD })).status, 404);
  } finally {
    console.warn = original;
  }
});

test("renew never deletes another home: a new proof another home already holds is refused and both homes stay (review 1, finding 1)", async () => {
  const w = world();
  await fullLink(w, { household: HOME_1, proof: PROOF });
  await fullLink(w, { household: HOME_2, proof: PROOF_RENEWED });
  const refused = await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED });
  assert.deepEqual([refused.status, refused.json], [409, { error: "proof_taken" }]);
  const left = rows(w.db, "sonos_homes");
  assert.equal(left.length, 2);
  assert.deepEqual(left.map((row) => row.proof).sort(), [PROOF, PROOF_RENEWED].sort());
});

test("the spoken message is served from R2 at /sonos/subscribe/<language>.m4a and nowhere else (C3)", async () => {
  const get = (path, method = "GET") => handleSonos(new Request(`https://dino.test${path}`, { method }), paidFiles(), "", serveObject, undefined, undefined, undefined);
  const spoken = await get("/sonos/subscribe/en.m4a");
  assert.equal(spoken.status, 200);
  assert.equal(await spoken.text(), "spoken");
  assert.equal(spoken.headers.get("Content-Type"), "audio/mp4");
  assert.equal((await get("/sonos/subscribe/de.m4a")).status, 404, "a language not rendered yet is not found");
  assert.equal((await get("/sonos/subscribe/en.m4a", "POST")).status, 405);
  assert.ok(isSonosPath("/sonos/subscribe/en.m4a") && !isSonosPath("/sonos/subscribe/en.mp3") && !isSonosPath("/sonos/subscribe/xx.m4a") && !isSonosPath("/sonos/subscribe/../x.m4a"));
});

test("the subscribe message has words in exactly the 15 story languages, each short and naming the Dino app (C3)", () => {
  assert.deepEqual(Object.keys(SUBSCRIBE_MESSAGES).sort(), [...STORY_LANGUAGES].sort());
  for (const [language, words] of Object.entries(SUBSCRIBE_MESSAGES)) {
    assert.ok(words.length > 20 && words.length <= 140, `${language} is a sentence or two`);
    assert.match(words, /Dino|داینو|داينو/, `${language} names the app`);
  }
});

// The link page's store choice (B4): the script block between the storeFor markers is run as it is shipped.
const page = readFileSync(new URL("../site/dino/sonos-link.html", import.meta.url), "utf8");
const storeFor = new Function(`${page.split("// storeFor:start")[1].split("// storeFor:end")[0]}; return storeFor;`)();
const PLAY = "https://play.google.com/store/apps/details?id=uk.sirous.dinoreader";

test("the link page sends a phone without the app to the store of its system", () => {
  const android = "Mozilla/5.0 (Linux; Android 14; SM-G991B) AppleWebKit/537.36 Chrome/120 Mobile Safari/537.36";
  const iphone = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148 Safari/604.1";
  const ipadAsMac = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 Version/17.0 Safari/605.1.15";
  const windows = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36";
  assert.deepEqual(storeFor(android, 5), { system: "android", url: PLAY });
  assert.equal(storeFor(iphone, 5).url, "https://apps.apple.com/app/id6825053435");
  assert.equal(storeFor(ipadAsMac, 5).system, "ios");
  assert.equal(storeFor(ipadAsMac, 0).system, "other");
  assert.equal(storeFor(windows, 0).url, "https://apps.microsoft.com/detail/9N9VHRLCZXN5");
  assert.deepEqual(storeFor("Mozilla/5.0 (X11; Linux x86_64) Firefox/120", 0), { system: "other", url: "https://elinsoft.co.uk/dino" });
  assert.equal(storeFor("", 0).system, "other");
  const home = readFileSync(new URL("../site/dino/index.html", import.meta.url), "utf8");
  for (const url of [PLAY, "https://apps.apple.com/app/id6825053435", "https://apps.microsoft.com/detail/9N9VHRLCZXN5"]) assert.ok(home.includes(url), `${url} is on the Dino home page`);
});

// Slice 479 A2: the files that make the link page a verified Android App Link and an iOS Universal Link.
test("assetlinks.json and apple-app-site-association name the Dino app, and _headers serves both as JSON", () => {
  const read = (path) => readFileSync(new URL(`../site/${path}`, import.meta.url), "utf8");
  const android = JSON.parse(read(".well-known/assetlinks.json"))[0];
  assert.deepEqual(android.relation, ["delegate_permission/common.handle_all_urls"]);
  assert.equal(android.target.package_name, "uk.sirous.dinoreader");
  for (const print of android.target.sha256_cert_fingerprints) assert.match(print, /^([0-9A-F]{2}:){31}[0-9A-F]{2}$/);
  const apple = JSON.parse(read(".well-known/apple-app-site-association")).applinks.details[0];
  assert.deepEqual(apple.appIDs, ["J4TBWA5379.uk.sirous.dinoreader"]);
  assert.equal(apple.components[0]["/"], "/dino/sonos-link*");
  const headers = read("_headers");
  for (const file of ["assetlinks.json", "apple-app-site-association"]) assert.match(headers, new RegExp(`/\\.well-known/${file}\\s+Content-Type: application/json`));
});

// Slice 780: the reason of a refused refresh costs a D1 read only when a row can be written, and the answer never waits for it.
test("a refused refresh reads D1 for its login reason only while telemetry is on", async () => {
  const reads = async (telemetryOn) => {
    const w = world();
    const { login } = await fullLink(w);
    const seen = [];
    const real = w.links.db.prepare;
    w.links.db.prepare = (sql) => (seen.push(sql), real(sql));
    const pending = [];
    const usage = { dataset: { writeDataPoint() {} }, telemetryEnabled: async () => telemetryOn, defer: (work) => pending.push(work) };
    const request = new Request("https://dino.test/sonos", { method: "POST", body: envelope("refreshAuthToken", "", { ...login, key: "0".repeat(64) }) });
    const response = await handleSonos(request, bucket, "", serveObject, usage, undefined, w.links);
    assert.match(await response.text(), /Client\.AuthTokenExpired/);
    seen.length = 0; // what the answer itself read is not the question
    await drain(pending);
    return seen.length;
  };
  assert.equal(await reads(false), 0, "telemetry off: no lookup after the answer");
  assert.ok((await reads(true)) > 0, "telemetry on: the reason is looked up after the answer");
});

// Slice 479 B1/B2: an old connection is told to authorize again, and each step and fault is counted with nothing that names a home.
// Slice 780: waits for every deferred count, including the ones a count hands over while it runs.
async function drain(pending) {
  for (let seen = 0; seen < pending.length; seen = pending.length) await Promise.allSettled(pending.slice(seen));
}

function countedWorld() {
  const w = world();
  const points = [];
  const pending = [];
  const usage = { dataset: { writeDataPoint: (point) => points.push(point) }, telemetryEnabled: async () => true, defer: (work) => pending.push(work) }; // Slice 780: the counts are awaited through `defer`, not by a fixed wait
  const soap = async (action, inner = "", login = null) => {
    const request = new Request("https://dino.test/sonos", { method: "POST", body: envelope(action, inner, login) });
    const response = await handleSonos(request, bucket, "", serveObject, usage, undefined, w.links);
    return response.text();
  };
  const api = async (body) => (await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: JSON.stringify(body), headers: { "Content-Type": "application/json" } }), bucket, "", serveObject, usage, undefined, w.links)).status;
  const details = async () => (await drain(pending), points.map((point) => point.blobs.filter((blob) => /^(sonos_|app_link|confirm_|token_|refresh|login_|refused:|Client\.|Server\.)/.test(blob))));
  return { w, soap, api, details, points };
}

test("an old connection's token (a home never linked) gets Client.AuthTokenExpired on browse and on refresh, so Sonos asks to authorize again", async () => {
  const { soap } = countedWorld();
  const old = { token: "a".repeat(64), key: "b".repeat(64), householdId: HOME_1 };
  assert.match(await soap("getMetadata", "<ns:id>root</ns:id><ns:index>0</ns:index><ns:count>10</ns:count>", old), /<faultcode>Client\.AuthTokenExpired<\/faultcode>/);
  assert.match(await soap("refreshAuthToken", "", old), /<faultcode>Client\.AuthTokenExpired<\/faultcode>/);
  assert.match(await soap("getMetadata", "<ns:id>root</ns:id><ns:index>0</ns:index><ns:count>10</ns:count>", null), /<faultcode>Client\.AuthTokenExpired<\/faultcode>/);
});

test("every link step and fault is counted once, with the step or fault code and method only", async () => {
  const { w, soap, api, details, points } = countedWorld();
  const link = await soap("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`);
  const code = between(link, "linkCode");
  await soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`); // not confirmed yet: retry
  assert.equal(await api({ op: "confirm", code, language: "fa", version: "1.4.0" }), 200);
  assert.equal(await api({ op: "confirm", code: "f".repeat(32), language: "fa" }), 404);
  const done = await soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  const login = { token: between(done, "authToken"), key: between(done, "privateKey"), householdId: HOME_1 };
  await soap("refreshAuthToken", "", login);
  await soap("getMetadata", "<ns:id>root</ns:id><ns:index>0</ns:index><ns:count>10</ns:count>", { ...login, token: "0".repeat(64) });
  const rows = await details();
  assert.deepEqual(rows, [
    ["sonos_link", "app_link"],
    ["sonos_fault", "Client.NOT_LINKED_RETRY:getDeviceAuthToken"],
    ["sonos_link", "token_retry"],
    ["sonos_link", "confirm_ok"],
    ["sonos_link", "confirm_refused"],
    ["sonos_link", "refused:confirm:unknown_link"],
    ["sonos_link", "token_ok"],
    ["sonos_link", "refresh"],
    ["sonos_fault", "Client.AuthTokenExpired:getMetadata"],
    ["sonos_link", "login_old_token"],
  ]);
  // Slice 780: a refused refresh gets its login reason too (a wrong key for a linked household is an old login).
  await soap("refreshAuthToken", "", { ...login, key: "0".repeat(64) });
  const refused = (await details()).slice(rows.length).map((row) => row[1]);
  assert.deepEqual([...refused].sort(), ["Client.AuthTokenExpired:refreshAuthToken", "login_old_token"],"a refused refresh is counted with its reason");
  assert.equal(points.find((point) => point.blobs.includes("confirm_ok")).blobs.includes("1.4.0"), true, "the confirm's app version is kept");
  const everything = JSON.stringify(points);
  for (const secret of [HOME_1, code, login.token, login.key]) assert.ok(!everything.includes(secret), "no household, code or token reaches a row");
  assert.equal(w.links.db === undefined, false);
});

// Slice 649: the iPhone proof is Apple's signed transaction (a JWS with a certificate chain, about 3 KB), far over the old 512-character cap.
const APPLE_TOKEN = `eyJhbGciOiJFUzI1NiIsIng1YyI6${"MIIBkTCB".repeat(400)}.${"eyJ0cmFuc2FjdGlvbklk".repeat(30)}.${"c2lnbmF0dXJl".repeat(12)}`;
const APPLE_PROOF = `ios:uk.sirous.dinoreader.sub.monthly:${APPLE_TOKEN}`;
const APPLE_PROOF_RENEWED = `ios:uk.sirous.dinoreader.sub.monthly:${APPLE_TOKEN}x`;

test("an iPhone proof of Apple's real length is accepted by confirm and renew, and an over-long one is still refused (Slice 649)", async () => {
  assert.ok(APPLE_PROOF.length > 3000 && APPLE_PROOF.length < 8000, "a realistic Apple length");
  const w = world();
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "en", proof: APPLE_PROOF })).status, 200);
  await fullLink(w, { language: "en", proof: APPLE_PROOF });
  const renewed = await w.api({ op: "renew", oldProof: APPLE_PROOF, newProof: APPLE_PROOF_RENEWED });
  assert.equal(renewed.status, 200);
  const tooLong = `ios:uk.sirous.dinoreader.sub.monthly:${"a".repeat(9000)}`;
  assert.equal((await w.api({ op: "confirm", code: await startLink(w, HOME_2), language: "en", proof: tooLong })).status, 400);
  assert.equal((await w.api({ op: "renew", oldProof: APPLE_PROOF_RENEWED, newProof: tooLong })).status, 400);
});

// Slice 766 items 6 and 7: the appUrl carries every field Sonos documents (code, scope, client_id, response_type, state, redirect_uri), the hand-back is redirect_uri plus code and state, and every refused link is counted with a closed reason.
const IOS_CALLBACK = "sonos-2://x-callback-url/addAccount?state=sid%3D1%26hhid%3Dh1%26callbackPath%3D%2FaddAccount";
const ANDROID_CALLBACK = "sonos://sonos.com/applink?state=sid%3D2%26callbackPath%3D%2FaddAccount%26x%3Da";
const ENCODED_STATE_CALLBACK = "sonos-2://x-callback-url/addAccount?state=sid%3D1%26hhid%3Dh%2B1%2525x%2520y%3D%3D&other=1";

async function linkWith(w, callback) {
  const { text } = await w.soap("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${callback.replaceAll("&", "&amp;")}</ns:callbackPath>`);
  const raw = between(text, "appUrl");
  return { params: new URL(raw.replaceAll("&amp;", "&")).searchParams, code: between(text, "linkCode"), raw };
}

for (const [name, callback, state, redirect] of [
  ["an iOS callback", IOS_CALLBACK, "sid=1&hhid=h1&callbackPath=/addAccount", "sonos-2://x-callback-url/addAccount"],
  ["an Android callback", ANDROID_CALLBACK, "sid=2&callbackPath=/addAccount&x=a", "sonos://sonos.com/applink"],
  ["a state with encoded separators, a percent, a plus and a space", ENCODED_STATE_CALLBACK, "sid=1&hhid=h+1%25x%20y==", "sonos-2://x-callback-url/addAccount"],
]) {
  test(`the appUrl of ${name} holds every documented field once, each encoded once, and the confirm hands back redirect_uri with code and state`, async () => {
    const w = world();
    const { params, code, raw } = await linkWith(w, callback);
    assert.deepEqual([...params.keys()], ["code", "scope", "client_id", "response_type", "state", "redirect_uri"]);
    assert.equal(params.get("code"), code);
    assert.equal(params.get("response_type"), "code");
    assert.equal(params.get("scope"), "mcs");
    assert.equal(params.get("client_id"), "uk.sirous.dinoreader");
    assert.equal(params.get("state"), state, "state is the callback's state after one decoding");
    assert.equal(params.get("redirect_uri"), redirect);
    assert.ok(raw.startsWith("https://dino.test/dino/sonos-link.html?code="), "the page is unchanged");
    assert.ok(!raw.includes("&amp;amp;"), "XML-escaped once");
    const confirmed = await w.api({ op: "confirm", code, language: "en" });
    assert.equal(confirmed.status, 200);
    assert.equal(confirmed.json.callback, `${redirect}?code=${code}&state=${encodeURIComponent(state)}`, "redirect_uri, then exactly code and state");
    const back = new URL(confirmed.json.callback);
    assert.equal(back.searchParams.get("state"), state, "state comes back as Sonos gave it");
    assert.equal(back.searchParams.get("code"), code);
  });
}

test("a callback whose state is a broken percent sequence is refused and nothing is stored", async () => {
  const w = world();
  const { status, text } = await w.soap("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>sonos://sonos.com/applink?state=%E0%A4%A</ns:callbackPath>`);
  assert.equal(status, 500);
  assert.match(text, /Server\.ServiceUnknownError/);
  assert.equal(rows(w.db, "sonos_pending_links").length, 0);
});

// "Reauthorize account" in the Sonos app sends a callback with no state (Workers Logs, 2026-12-30 13:02:17Z).
for (const [name, callback, redirect, handBack] of [
  ["no query", "sonos://sonos.com/applink", "sonos://sonos.com/applink", (code) => `sonos://sonos.com/applink?code=${code}`],
  ["another field only", "sonos-2://x-callback-url/addAccount?x=1", "sonos-2://x-callback-url/addAccount", (code) => `sonos-2://x-callback-url/addAccount?x=1&code=${code}`],
  ["an empty state", "sonos://sonos.com/applink?state=", "sonos://sonos.com/applink", (code) => `sonos://sonos.com/applink?state=&code=${code}`],
]) {
  test(`Slice 771 F1: a callback with no state (${name}) gets a link code and an appUrl without state, and a linked home connects again with it`, async () => {
    const w = world();
    const before = await fullLink(w);
    const { params, code } = await linkWith(w, callback);
    assert.match(code, /^[0-9a-f]{32}$/);
    assert.deepEqual([...params.keys()], ["code", "scope", "client_id", "response_type", "redirect_uri"]);
    assert.equal(params.get("code"), code);
    assert.equal(params.get("redirect_uri"), redirect);
    const confirmed = await w.api({ op: "confirm", code, language: "en" });
    assert.equal(confirmed.status, 200);
    assert.equal(confirmed.json.callback, handBack(code));
    const done = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
    assert.equal(done.status, 200);
    const login = { token: between(done.text, "authToken"), key: between(done.text, "privateKey"), householdId: HOME_1 };
    assert.equal((await browse(w, login)).status, 200, "the new token browses");
    assert.equal((await browse(w, before.login)).status, 200, "Slice 837: the replaced login is kept, so the other account still browses");
  });
}

test("a callback with no state hands back its own query with the code; one with a state gives code then state", () => {
  assert.equal(callbackWithCode("sonos://sonos.com/applink?x=1", "abc"), "sonos://sonos.com/applink?x=1&code=abc");
  assert.equal(callbackWithCode(IOS_CALLBACK, "abc"), `sonos-2://x-callback-url/addAccount?code=abc&state=${encodeURIComponent("sid=1&hhid=h1&callbackPath=/addAccount")}`);
});

test("a released app that confirms before the grown-up gate still gets its tokens: Sonos is told to ask again until the confirm, then it gets them", async () => {
  const w = world();
  const { code } = await linkWith(w, IOS_CALLBACK);
  const early = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.match(early.text, /NOT_LINKED_RETRY/);
  assert.equal((await w.api({ op: "confirm", code, language: "en" })).status, 200);
  const done = await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.ok(between(done.text, "authToken"));
});

test("every refused link is one row with a closed reason, beside confirm_refused and token_failed, and no row holds an address, a code, a state or a household (Slice 766 item 7)", async () => {
  const { soap, api, details, points } = countedWorld();
  const callbackXml = (c) => `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${c}</ns:callbackPath>`;
  await soap("getAppLink", `<ns:callbackPath>${IOS_CALLBACK}</ns:callbackPath>`); // no household
  await soap("getAppLink", callbackXml("https://evil.example/x?state=1")); // not Sonos's
  await soap("getAppLink", callbackXml("sonos://sonos.com/applink?state=%E0%A4%A")); // a state that cannot be decoded
  await soap("getAppLink", callbackXml("sonos://sonos.com/applink")); // no state: accepted, so no row (Slice 771 F1)
  const code = between(await soap("getAppLink", callbackXml(IOS_CALLBACK)), "linkCode");
  assert.equal(await api({ op: "confirm", code: "nope" }), 400);
  assert.equal(await api({ op: "confirm", code, language: "en", proof: "android:uk.sirous.dinoreader.book.x:abcdefgh" }), 400); // not a subscription
  assert.equal(await api({ op: "confirm", code: "e".repeat(32), language: "en" }), 404);
  await soap("getDeviceAuthToken", `<ns:householdId>${HOME_2}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`); // another home: the token call fails for good
  await soap("getDeviceAuthToken", `<ns:linkCode>${code}</ns:linkCode>`); // no household
  const refused = (await details()).map((row) => row[1]).filter((detail) => detail.startsWith("refused:"));
  assert.deepEqual(refused, [
    "refused:app_link:no_household",
    "refused:app_link:bad_callback",
    "refused:app_link:bad_callback",
    "refused:confirm:bad_request",
    "refused:confirm:not_subscription",
    "refused:confirm:unknown_link",
    "refused:token:not_linked",
    "refused:token:bad_request",
  ]);
  const everything = JSON.stringify(points);
  for (const secret of [HOME_1, HOME_2, code, "x-callback-url", "STATE42", "sid", "evil.example"]) assert.ok(!everything.includes(secret), `no ${secret} in a row`);
});

test("a database that cannot be read counts the link as refused with the reason unavailable, for getAppLink, the token call and the confirm", async () => {
  const seen = [];
  const usage = { dataset: { writeDataPoint: (point) => seen.push(point) }, telemetryEnabled: async () => true };
  const down = () => { throw new Error("d1 down"); };
  const links = { ...world().links, db: { prepare: down, batch: down } };
  const soapCall = (action, inner) => handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: envelope(action, inner, null) }), bucket, "", serveObject, usage, undefined, links);
  await soapCall("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${IOS_CALLBACK}</ns:callbackPath>`);
  await soapCall("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${"a".repeat(32)}</ns:linkCode>`);
  await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: JSON.stringify({ op: "confirm", code: "a".repeat(32), language: "en" }), headers: { "Content-Type": "application/json" } }), bucket, "", serveObject, usage, undefined, links);
  await new Promise((resolve) => setTimeout(resolve, 20));
  const refused = seen.map((point) => point.blobs[8]).filter((detail) => detail.startsWith("refused:"));
  assert.deepEqual(refused.sort(), ["refused:app_link:unavailable", "refused:confirm:unavailable", "refused:token:unavailable"]);
  assert.ok(seen.some((point) => point.blobs[8] === "confirm_refused"), "Slice 780: a confirm that throws is also counted as confirm_refused");
});

// Slice 771 part B: "Sonos needs Plus", the reconnect limit and their counts. Off in the committed configs; every case below turns the rule on through `links.rule`.
const RULE_ON = { needsPlus: true, relinkMonths: 3 };
const SMAPI_ROOT = "<ns:id>root</ns:id><ns:index>0</ns:index><ns:count>10</ns:count>";
const FAULT_EXPIRED = /<faultcode>Client\.AuthTokenExpired<\/faultcode>/;

function ruleWorld(rule = undefined) {
  const w = world();
  if (rule !== undefined) w.links.rule = rule;
  const points = [];
  const usage = { dataset: { writeDataPoint: (point) => points.push(point) }, telemetryEnabled: async () => true };
  const soap = async (action, inner = "", login = null) => {
    const response = await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: envelope(action, inner, login) }), paidFiles(), "", serveObject, usage, undefined, w.links);
    return response.text();
  };
  const api = async (body) => {
    const response = await handleSonos(new Request("https://dino.test/sonos", { method: "POST", body: JSON.stringify(body), headers: { "Content-Type": "application/json" } }), paidFiles(), "", serveObject, usage, undefined, w.links);
    return { status: response.status, json: await response.json() };
  };
  const play = async (id, token, headers = {}, method = "GET") => {
    const response = await handleSonos(new Request(`https://dino.test/sonos/media/en/${id}.m4a`, { method, headers: { Authorization: `Bearer ${token}`, ...headers } }), paidFiles(), "", serveObject, usage, undefined, w.links);
    return { status: response.status, text: await response.text() };
  };
  const link = async (proof = null, household = HOME_1) => {
    const code = between(await soap("getAppLink", `<ns:householdId>${household}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`), "linkCode");
    const confirmed = await api({ op: "confirm", code, language: "en", ...(proof === null ? {} : { proof }) });
    const done = await soap("getDeviceAuthToken", `<ns:householdId>${household}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
    return { confirmed, login: { token: between(done, "authToken"), key: between(done, "privateKey"), householdId: household } };
  };
  const details = async () => (await new Promise((resolve) => setTimeout(resolve, 20)), points.map((point) => point.blobs[8]).filter((detail) => /^(refused:|reconnect_)/.test(detail)));
  return { w, soap, api, play, link, details, points };
}

test("3 calendar months are counted right at month ends and across a year (Slice 771 B2)", () => {
  const at = (iso, months = 3) => new Date(addCalendarMonths(Date.parse(iso), months)).toISOString();
  assert.equal(at("2026-11-30T10:00:00Z"), "2027-02-28T10:00:00.000Z");
  assert.equal(at("2027-11-30T10:00:00Z"), "2028-02-29T10:00:00.000Z");
  assert.equal(at("2026-10-31T23:59:59Z"), "2027-01-31T23:59:59.000Z");
  assert.equal(at("2026-12-31T00:00:00Z"), "2027-03-31T00:00:00.000Z");
  assert.equal(at("2026-11-15T12:00:00Z"), "2027-02-15T12:00:00.000Z");
  assert.equal(at("2026-01-31T00:00:00Z", 1), "2026-02-28T00:00:00.000Z");
  assert.deepEqual([sonosRuleOf({}), sonosRuleOf({ SONOS_NEEDS_PLUS: "true", SONOS_RELINK_MONTHS: "1" }), sonosRuleOf({ SONOS_NEEDS_PLUS: "yes", SONOS_RELINK_MONTHS: "x" })], [{ needsPlus: false, relinkMonths: 3 }, { needsPlus: true, relinkMonths: 1 }, { needsPlus: false, relinkMonths: 3 }]);
});

test("with the rule off nothing is refused: a home with no proof connects and plays, a 2-year-old link still browses; the Connect answer only gains its two dates (Slice 771 B1, B3)", async () => {
  const r = ruleWorld();
  const { confirmed, login } = await r.link();
  assert.equal(confirmed.status, 200);
  assert.deepEqual(Object.keys(confirmed.json).sort(), ["callback", "claimStored", "nextReconnectAt", "proofStored"]);
  assert.equal(confirmed.json.nextReconnectAt, new Date(addCalendarMonths(NOW, 3)).toISOString());
  r.w.clock.now = NOW + 2 * 365 * 86_400_000;
  assert.doesNotMatch(await r.soap("getMetadata", SMAPI_ROOT, login), FAULT_EXPIRED);
  assert.match(await r.soap("refreshAuthToken", "", login), /<authToken>/);
  assert.equal((await r.play(ID_P, login.token)).text, "spoken", "a paid book without a plan still plays the message, as before");
  assert.deepEqual(await r.details(), []);
});

test("the Connect answer carries the plan's end when the store gives one and never a guess when it does not (Slice 771 B3)", async () => {
  const r = ruleWorld();
  const withDate = await r.link(PROOF);
  assert.equal(withDate.confirmed.json.planEndsAt, "2027-01-01T00:00:00Z");
  r.w.sub.answer = { kind: "status", status: { state: "active", expiresAt: null } };
  const noDate = await r.link(PROOF_RENEWED, HOME_2);
  assert.equal(noDate.confirmed.status, 200);
  assert.equal("planEndsAt" in noDate.confirmed.json, false);
  r.w.sub.answer = { kind: "status", status: { state: "grace", expiresAt: "2027-01-01T00:00:00Z" } };
  const grace = await r.link("ios:uk.sirous.dinoreader.sub.monthly:txn-100009", HOME_2);
  assert.equal(grace.confirmed.status, 200);
  assert.equal("planEndsAt" in grace.confirmed.json, false, "a grace period's end is not sent");
});

test("with the rule on a Connect with no plan is refused with its own reason and stores nothing; an ended plan and an unreachable store are told apart; the paid-books switch off refuses nothing (Slice 771 B2)", async () => {
  const r = ruleWorld(RULE_ON);
  const code = between(await r.soap("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`), "linkCode");
  const none = await r.api({ op: "confirm", code, language: "en" });
  assert.deepEqual([none.status, none.json], [403, { error: "plus_needed" }]);
  assert.equal(rows(r.w.db, "sonos_pending_links")[0].story_language, null, "nothing was stored on the pending link");
  r.w.sub.answer = status("expired");
  assert.deepEqual((await r.api({ op: "confirm", code, language: "en", proof: PROOF })).json, { error: "subscription_inactive" });
  r.w.sub.answer = { kind: "cannot-verify" };
  const unreachable = await r.api({ op: "confirm", code, language: "en", proof: PROOF });
  assert.deepEqual([unreachable.status, unreachable.json], [503, { error: "unavailable" }], "a store that cannot be asked is never told as 'no Plus'");
  r.w.sub.answer = { kind: "off" };
  assert.equal((await r.api({ op: "confirm", code, language: "en" })).status, 200, "paid books switch off: nothing is refused");
  assert.deepEqual(await r.details(), ["refused:confirm:no_plan", "refused:confirm:subscription_inactive", "refused:confirm:unavailable"]);
});

test("with the rule on a free book of a home without a plan goes through the media route and plays the subscribe message; with a plan it plays (Slice 771 B2)", async () => {
  const r = ruleWorld();
  const bare = await r.link();
  const planned = await r.link(PROOF, HOME_2);
  r.w.links.rule = RULE_ON;
  r.w.sub.answer = status("expired");
  const uri = await r.soap("getMediaURI", `<ns:id>track:en:${ID_A}</ns:id>`, bare.login);
  assert.ok(uri.includes(`https://dino.test/sonos/media/en/${ID_A}.m4a`));
  assert.match(uri, /Authorization/);
  assert.equal((await r.play(ID_A, bare.login.token)).text, "spoken");
  r.w.sub.answer = ACTIVE;
  assert.equal((await r.play(ID_A, planned.login.token)).text, "m4a", "a free book plays for a home with a plan");
  assert.equal((await r.play(ID_P, planned.login.token)).text, "m4a");
  assert.deepEqual(await r.details(), ["refused:play:no_proof"]);
});

test("a refused play says why: no proof, an ended plan, or a store that cannot be asked (Slice 771 B4)", async () => {
  const r = ruleWorld();
  const bare = await r.link();
  const planned = await r.link(PROOF, HOME_2);
  r.w.links.rule = RULE_ON;
  await r.play(ID_A, bare.login.token);
  r.w.sub.answer = status("expired");
  await r.play(ID_A, planned.login.token);
  resetSubscriptionAnswers();
  r.w.sub.answer = { kind: "cannot-verify" };
  assert.equal((await r.play(ID_A, planned.login.token)).status, 503);
  assert.deepEqual(await r.details(), ["refused:play:no_proof", "refused:play:ended", "refused:play:store_not_reached"]);
});

test("a home over the limit gets Client.AuthTokenExpired on browse, getMediaURI and token refresh and 401 on the first request of a play; a Range or HEAD continuation goes on (Slice 771 B2)", async () => {
  const r = ruleWorld();
  const { login } = await r.link(PROOF);
  r.w.links.rule = RULE_ON;
  const limit = addCalendarMonths(NOW, 3);
  r.w.clock.now = limit - 1;
  assert.doesNotMatch(await r.soap("getMetadata", SMAPI_ROOT, login), FAULT_EXPIRED, "one moment before the limit");
  assert.equal((await r.play(ID_A, login.token)).text, "m4a");
  r.w.clock.now = limit;
  assert.match(await r.soap("getMetadata", SMAPI_ROOT, login), FAULT_EXPIRED);
  assert.match(await r.soap("getMediaURI", `<ns:id>track:en:${ID_P}</ns:id>`, login), FAULT_EXPIRED);
  assert.match(await r.soap("refreshAuthToken", "", login), FAULT_EXPIRED);
  assert.equal((await r.play(ID_P, login.token)).status, 401);
  assert.equal((await r.play(ID_P, login.token, { Range: "bytes=1-2" })).status, 200, "a play already running is never cut");
  assert.equal((await r.play(ID_P, login.token, {}, "HEAD")).status, 200);
  assert.equal(rows(r.w.db, "sonos_homes").length, 1, "its row and tokens stay");
  const seen = await r.details();
  for (const wanted of ["refused:browse:three_months", "refused:token:three_months", "refused:play:three_months", "reconnect_asked"]) assert.ok(seen.includes(wanted), wanted);
});

test("the limit is off with the paid-books switch off and with the rule off (Slice 771 B2)", async () => {
  const r = ruleWorld();
  const { login } = await r.link(PROOF);
  r.w.clock.now = NOW + 400 * 86_400_000;
  assert.doesNotMatch(await r.soap("getMetadata", SMAPI_ROOT, login), FAULT_EXPIRED, "rule off");
  r.w.links.rule = RULE_ON;
  r.w.sub.answer = { kind: "off" };
  assert.doesNotMatch(await r.soap("getMetadata", SMAPI_ROOT, login), FAULT_EXPIRED, "paid books switch off");
  assert.match(await r.soap("refreshAuthToken", "", login), /<authToken>/);
  assert.equal((await r.play(ID_P, login.token)).text, "m4a");
});

test("a renew never moves the date, and a new Connect by an over-limit home works, clears the limit and is counted as a reconnect (Slice 771 B2, B4)", async () => {
  const r = ruleWorld();
  const first = await r.link(PROOF);
  r.w.links.rule = RULE_ON;
  const linkedAt = rows(r.w.db, "sonos_homes")[0].created_at;
  r.w.clock.now = NOW + 30 * 86_400_000;
  assert.equal((await r.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED })).status, 200);
  assert.equal(rows(r.w.db, "sonos_homes")[0].created_at, linkedAt, "a renew leaves the date alone");
  r.w.clock.now = addCalendarMonths(NOW, 3) + 1;
  assert.match(await r.soap("getMetadata", SMAPI_ROOT, first.login), FAULT_EXPIRED);
  const again = await r.link(PROOF_RENEWED);
  assert.equal(again.confirmed.status, 200);
  assert.equal(rows(r.w.db, "sonos_homes")[0].created_at, r.w.clock.now, "the new Connect sets the date");
  assert.doesNotMatch(await r.soap("getMetadata", SMAPI_ROOT, again.login), FAULT_EXPIRED);
  assert.equal((await r.play(ID_P, again.login.token)).text, "m4a");
  assert.ok((await r.details()).includes("reconnect_done"));
});

test("a claim attach does not move the date either (Slice 771 B2)", async () => {
  const r = ruleWorld();
  const claim = "c".repeat(32);
  const code = between(await r.soap("getAppLink", `<ns:householdId>${HOME_1}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`), "linkCode");
  await r.api({ op: "confirm", code, language: "en", claim });
  await r.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  const linkedAt = rows(r.w.db, "sonos_homes")[0].created_at;
  r.w.clock.now = NOW + 40 * 86_400_000;
  assert.equal((await r.api({ op: "renew", claim, newProof: PROOF })).status, 200);
  assert.equal(rows(r.w.db, "sonos_homes")[0].created_at, linkedAt);
  assert.notEqual(rows(r.w.db, "sonos_homes")[0].proof, null);
});

test("the new counts carry a reason name only: no household, token, proof or claim reaches a row (Slice 771 B4)", async () => {
  const r = ruleWorld();
  const { login } = await r.link(PROOF);
  r.w.links.rule = RULE_ON;
  r.w.clock.now = addCalendarMonths(NOW, 3);
  await r.soap("getMetadata", SMAPI_ROOT, login);
  await r.play(ID_P, login.token);
  await r.soap("refreshAuthToken", "", login);
  const code = between(await r.soap("getAppLink", `<ns:householdId>${HOME_2}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`), "linkCode");
  await r.api({ op: "confirm", code, language: "en" });
  await r.details();
  const everything = JSON.stringify(r.points);
  for (const secret of [HOME_1, HOME_2, code, login.token, login.key, PROOF]) assert.ok(!everything.includes(secret));
  assert.ok(r.points.length >= 4);
});

// Slice 837 items 3 and 4: the second Sonos account of one household. Sonos sends a household id, a token and a key, never an account id, so a second link of the same
// household replaced the first account's login and the first account then showed "account access has expired". The replaced login is kept (table sonos_logins).
test("Slice 837: a second login of one household leaves the first login working (browse, refresh), with one home row", async () => {
  const w = world();
  const first = (await fullLink(w, { language: "fa" })).login;
  const second = (await fullLink(w, { language: "de" })).login;
  assert.equal(rows(w.db, "sonos_homes").length, 1, "still one home");
  assert.equal((await browse(w, second)).status, 200);
  assert.equal((await browse(w, first)).status, 200, "the first account's login is not refused");
  const refreshed = await w.soap("refreshAuthToken", "", { login: first });
  assert.equal(refreshed.status, 200, "the first login refreshes");
  const renewed = { ...first, token: between(refreshed.text, "authToken"), key: between(refreshed.text, "privateKey") };
  assert.equal((await browse(w, renewed)).status, 200);
  assert.equal((await browse(w, first)).status, 500, "the rotated login is gone");
  assert.equal((await browse(w, second)).status, 200, "the other account's login was not rotated");
  const stored = JSON.stringify(rows(w.db, "sonos_logins"));
  for (const secret of [HOME_1, first.token, first.key, second.token, second.key]) assert.ok(!stored.includes(secret), "only hashes are stored");
});

test("Slice 837: a kept login plays on the media route with the home's proof, and its rotated token is taken for an hour", async () => {
  const w = world();
  const first = (await fullLink(w, { language: "en", proof: PROOF })).login;
  await fullLink(w, { language: "de", proof: PROOF });
  assert.equal((await w.get(PAID_MEDIA, { token: first.token, files: paidFiles() })).status, 200, "the kept login plays the paid book through the home's subscription");
  const refreshed = await w.soap("refreshAuthToken", "", { login: first });
  const next = between(refreshed.text, "authToken");
  assert.equal((await w.get(PAID_MEDIA, { token: next, files: paidFiles() })).status, 200);
  assert.equal((await w.get(PAID_MEDIA, { token: first.token, files: paidFiles() })).status, 200, "a track queued before the refresh still plays");
  w.clock.now += 3_600_001;
  assert.equal((await w.get(PAID_MEDIA, { token: first.token, files: paidFiles() })).status, 401, "after the hour the replaced token is refused");
});

test("Slice 837: at most 4 replaced logins are kept per home, the oldest go", async () => {
  const w = world();
  const logins = [];
  for (let n = 0; n < 6; n++) {
    logins.push((await fullLink(w)).login);
    w.clock.now += 1000;
  }
  assert.equal(rows(w.db, "sonos_logins").length, 4);
  const statuses = [];
  for (const login of logins) statuses.push((await browse(w, login)).status);
  assert.deepEqual(statuses, [500, 200, 200, 200, 200, 200], "the oldest login is the one that went; the newest is the home's own");
});

test("Slice 837: deleting a home deletes its kept logins (unlink by proof, the idle purge, one subscription one home), and a second login of the same home is never another home", async () => {
  const w = world();
  const first = (await fullLink(w, { proof: PROOF })).login;
  const second = (await fullLink(w, { proof: PROOF })).login;
  assert.equal(rows(w.db, "sonos_homes").length, 1, "the same household with the same proof replaced nothing");
  assert.equal(rows(w.db, "sonos_logins").length, 1);
  const other = (await fullLink(w, { household: HOME_2, proof: PROOF_THIRD })).login;
  assert.equal(rows(w.db, "sonos_homes").length, 2);
  // another household linking with HOME_1's proof replaces HOME_1: its home row and its kept login go; HOME_2's own earlier login is not kept (it was made under another proof)
  await fullLink(w, { household: HOME_2, proof: PROOF });
  assert.equal(rows(w.db, "sonos_homes").length, 1, "one subscription, one home");
  assert.equal(rows(w.db, "sonos_logins").length, 0, "nothing of HOME_1 is kept, and HOME_2's login under another proof is dropped");
  await fullLink(w, { household: HOME_2, proof: PROOF }); // a second login of HOME_2 under the same proof keeps the one before it
  const kept = (await fullLink(w, { household: HOME_2, proof: PROOF })).login;
  assert.equal((await browse(w, kept)).status, 200);
  assert.equal(rows(w.db, "sonos_logins").filter((row) => row.home_hash === rows(w.db, "sonos_homes")[0].home_hash).length, 2, "only HOME_2's own replaced logins are kept");
  assert.equal((await browse(w, first)).status, 500);
  assert.equal((await browse(w, second)).status, 500);
  assert.equal((await browse(w, other)).status, 500, "HOME_2's login made under another proof was dropped");
  assert.deepEqual((await w.api({ op: "unlink", proof: PROOF })).json, { removed: 1 });
  assert.equal(rows(w.db, "sonos_logins").length, 0, "unlink deleted the kept logins too");
  assert.equal((await browse(w, other)).status, 500);
});

test("Slice 837: the idle purge deletes the kept logins of the homes it deletes, and a kept login's use keeps the home", async () => {
  const w = world();
  const first = (await fullLink(w)).login;
  await fullLink(w);
  await fullLink(w, { household: HOME_2 });
  w.clock.now += 2 * 86_400_000;
  assert.equal((await browse(w, first)).status, 200);
  const seen = rows(w.db, "sonos_homes").find((row) => row.last_seen === w.clock.now);
  assert.ok(seen !== undefined, "using a kept login notes the home as seen");
  w.clock.now += 399 * 86_400_000;
  await w.soap("getAppLink", `<ns:householdId>${HOME_2}</ns:householdId><ns:callbackPath>${CALLBACK}</ns:callbackPath>`);
  assert.equal(rows(w.db, "sonos_homes").length, 1, "HOME_2 was idle for over 400 days, HOME_1 was seen");
  const kept = rows(w.db, "sonos_logins");
  assert.ok(kept.every((row) => row.home_hash === seen.home_hash), "no kept login outlives its home");
});

test("Slice 837 review 1 #1: a kept login is kept only for its own subscription: another person's proof drops it, a renew moves it along, an unlink by its proof deletes it", async () => {
  const w = world();
  const first = (await fullLink(w, { proof: PROOF })).login;
  const second = (await fullLink(w, { proof: PROOF })).login;
  assert.equal(rows(w.db, "sonos_logins").length, 1, "the same subscription keeps the first login");
  // the subscription renews: the kept login follows the home's proof, so a later relink with the renewed proof still keeps it
  assert.equal((await w.api({ op: "renew", oldProof: PROOF, newProof: PROOF_RENEWED })).status, 200);
  const third = (await fullLink(w, { proof: PROOF_RENEWED })).login;
  assert.equal((await browse(w, first)).status, 200, "still kept after the renew and a relink");
  assert.equal((await browse(w, second)).status, 200);
  // another person links the same household with their own subscription: no kept login of the first person survives
  await fullLink(w, { proof: PROOF_THIRD });
  assert.equal(rows(w.db, "sonos_logins").length, 0, "no kept login under another person's proof");
  for (const login of [first, second, third]) assert.equal((await browse(w, login)).status, 500);
  // a link with no proof keeps the row but the home no longer holds the proof it was made under, so that login is refused until the home does again
  const w2 = world();
  const a = (await fullLink(w2, { proof: PROOF })).login;
  await fullLink(w2);
  assert.equal((await browse(w2, a)).status, 500);
  assert.equal(rows(w2.db, "sonos_logins").length, 1);
  // unlinking by the kept login's own proof deletes it even when the home has moved on to no proof
  w2.db.sqlite.exec("UPDATE sonos_homes SET proof_hash = NULL, proof = NULL");
  await w2.api({ op: "unlink", proof: PROOF });
  assert.equal(rows(w2.db, "sonos_logins").length, 0);
});

test("Slice 837 review 2 #1: another person's kept login never plays under a subscription attached later by claim", async () => {
  const w = world();
  const a = (await fullLink(w, { proof: PROOF })).login;
  const claim = "e".repeat(32);
  const code = await startLink(w);
  assert.equal((await w.api({ op: "confirm", code, language: "en", claim })).status, 200); // person B links the same household with no proof
  await w.soap("getDeviceAuthToken", `<ns:householdId>${HOME_1}</ns:householdId><ns:linkCode>${code}</ns:linkCode>`);
  assert.equal(rows(w.db, "sonos_logins").length, 1, "A's login is kept, tagged with A's proof");
  assert.equal((await w.api({ op: "renew", claim, newProof: PROOF_THIRD })).json.renewed, 1); // B attaches their own subscription
  assert.equal((await browse(w, a)).status, 500, "A's kept login is refused while the home holds B's subscription");
  assert.equal((await w.get(PAID_MEDIA, { token: a.token, files: paidFiles() })).status, 401, "and does not play B's paid books");
  assert.equal((await w.soap("refreshAuthToken", "", { login: a })).status, 500);
});

test("Slice 837: a database without the sonos_logins table behaves exactly as before (the old login is refused, everything else works)", async () => {
  const w = world();
  w.db.sqlite.exec("DROP TABLE sonos_logins");
  const warn = console.warn;
  console.warn = () => {};
  try {
    const first = (await fullLink(w, { proof: PROOF })).login;
    const second = (await fullLink(w, { proof: PROOF })).login;
    assert.equal((await browse(w, second)).status, 200);
    assert.equal((await browse(w, first)).status, 500, "as before the table: the newest login alone works");
    assert.equal((await w.get(PAID_MEDIA, { token: second.token, files: paidFiles() })).status, 200);
    assert.equal((await w.soap("refreshAuthToken", "", { login: second })).status, 200);
    assert.equal((await w.soap("refreshAuthToken", "", { login: first })).status, 500);
    assert.deepEqual((await w.api({ op: "unlink", proof: PROOF })).json, { removed: 1 });
  } finally {
    console.warn = warn;
  }
});
