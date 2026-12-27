// Run: node --test "tools/dino/store-notifications/*.test.mjs" (Slice 458 item 4: fetch is mocked, nothing leaves the machine.)
import test from "node:test";
import assert from "node:assert/strict";
import { generateKeyPairSync, verify } from "node:crypto";
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { spawnSync } from "node:child_process";
import { join } from "node:path";
import { checkTestNotification, DINO_APP_ID, loadKeys, main, makeToken, missingNames, notificationUrlsBody, NOTIFICATION_URL, requestTestNotification, setNotificationUrls } from "./apple-notifications.mjs";

const { privateKey, publicKey } = generateKeyPairSync("ec", { namedCurve: "P-256" });
const pem = privateKey.export({ type: "pkcs8", format: "pem" });
const reply = (body, status = 200) => ({ ok: status < 300, status, text: async () => JSON.stringify(body) });

function recorder(...answers) {
  const calls = [];
  const fetchImpl = async (url, init) => { calls.push({ url, ...init }); return answers.shift() ?? reply({}); };
  return { calls, fetchImpl };
}

test("the token is an ES256 JWT with kid, iss, aud and the extra claims, and its signature verifies", () => {
  const token = makeToken({ keyId: "K1", issuerId: "I1", privateKeyPem: pem, extra: { bid: "b" }, now: 1000 });
  const [h, p, s] = token.split(".");
  assert.deepEqual(JSON.parse(Buffer.from(h, "base64url")), { alg: "ES256", kid: "K1", typ: "JWT" });
  assert.deepEqual(JSON.parse(Buffer.from(p, "base64url")), { iss: "I1", iat: 1000, exp: 1300, aud: "appstoreconnect-v1", bid: "b" });
  assert.equal(verify("sha256", Buffer.from(`${h}.${p}`), { key: publicKey, dsaEncoding: "ieee-p1363" }, Buffer.from(s, "base64url")), true);
});

test("set-urls PATCHes the app with both URLs at version V2", async () => {
  const { calls, fetchImpl } = recorder(reply({}));
  await setNotificationUrls({ fetchImpl, token: "T" });
  assert.equal(calls[0].method, "PATCH");
  assert.equal(calls[0].url, `https://api.appstoreconnect.apple.com/v1/apps/${DINO_APP_ID}`);
  assert.equal(calls[0].headers.authorization, "Bearer T");
  assert.deepEqual(JSON.parse(calls[0].body), notificationUrlsBody(DINO_APP_ID, NOTIFICATION_URL, NOTIFICATION_URL));
  const attributes = JSON.parse(calls[0].body).data.attributes;
  assert.equal(attributes.subscriptionStatusUrlVersion, "V2");
  assert.equal(attributes.subscriptionStatusUrlVersionForSandbox, "V2");
});

test("an Apple error names the status and the path", async () => {
  const { fetchImpl } = recorder(reply({ errors: [] }, 409));
  await assert.rejects(setNotificationUrls({ fetchImpl, token: "T" }), /409 for PATCH \/v1\/apps\//);
});

test("the test notification goes to the right host per environment and is then read back by its token", async () => {
  const { calls, fetchImpl } = recorder(reply({ testNotificationToken: "tok/1" }), reply({ sendAttempts: [{ sendAttemptResult: "SUCCESS" }] }));
  const { testNotificationToken } = await requestTestNotification({ fetchImpl, token: "T", environment: "sandbox" });
  const status = await checkTestNotification({ fetchImpl, token: "T", testToken: testNotificationToken, environment: "sandbox" });
  assert.equal(calls[0].url, "https://api.storekit-sandbox.apple.com/inApps/v1/notifications/test");
  assert.equal(calls[0].method, "POST");
  assert.equal(calls[1].url, "https://api.storekit-sandbox.apple.com/inApps/v1/notifications/test/tok%2F1");
  assert.equal(status.sendAttempts[0].sendAttemptResult, "SUCCESS");
});

test("a dry run sends nothing and prints the console link", async () => {
  const lines = [];
  const original = globalThis.fetch;
  globalThis.fetch = () => { throw new Error("no network in a dry run"); };
  try {
    await main(["set-urls"], { asc: {}, iap: {} }, (line) => lines.push(line));
    await main(["test"], { asc: {}, iap: {} }, (line) => lines.push(line));
  } finally { globalThis.fetch = original; }
  assert.ok(lines.some((line) => line.includes(`appstoreconnect.apple.com/apps/${DINO_APP_ID}`)));
  assert.ok(lines.some((line) => line.startsWith("dry run")));
});

test("--apply with a key missing names the variable, never a value", async () => {
  await assert.rejects(main(["set-urls", "--apply"], { asc: { keyId: "k" }, iap: {} }, () => {}), /ASC_API_ISSUER_ID, ASC_API_KEY_P8_BASE64/);
  assert.deepEqual(missingNames({ iap: { keyId: "k", issuerId: "i", privateKeyPem: "p" } }, "iap"), []);
});

test("keys come from the environment before the secrets store", () => {
  const keys = loadKeys({ ASC_API_KEY_ID: "E", ASC_API_ISSUER_ID: "I", ASC_API_KEY_P8_BASE64: Buffer.from("PEM").toString("base64") }, "Z:/no-such-root");
  assert.equal(keys.asc.keyId, "E");
  assert.equal(keys.asc.privateKeyPem, "PEM");
  assert.equal(keys.iap.keyId, undefined);
});

const iapKeys = { asc: {}, iap: { keyId: "K", issuerId: "I", privateKeyPem: pem } };
const noSleep = { sleep: async () => {} };

async function withFetch(impl, run) {
  const original = globalThis.fetch;
  globalThis.fetch = impl;
  try { return await run(); } finally { globalThis.fetch = original; }
}

test("test --apply ends with an error naming --send and sends nothing, also beside --send", async () => {
  const { calls, fetchImpl } = recorder();
  for (const flags of [["--apply"], ["--sandbox", "--apply"], ["--send", "--apply"]]) {
    await assert.rejects(withFetch(fetchImpl, () => main(["test", ...flags], iapKeys, () => {}, noSleep)), /pass --send/);
  }
  assert.equal(calls.length, 0);
});

test("set-urls sends on --apply only: --send stays a dry run", async () => {
  const { calls, fetchImpl } = recorder(reply({}));
  const ascKeys = { asc: { keyId: "K", issuerId: "I", privateKeyPem: pem }, iap: {} };
  await withFetch(fetchImpl, () => main(["set-urls", "--send"], ascKeys, () => {}));
  assert.equal(calls.length, 0);
  await withFetch(fetchImpl, () => main(["set-urls", "--apply"], ascKeys, () => {}));
  assert.deepEqual(calls.map((call) => call.method), ["PATCH"]);
});

test("each dry run names its own flag", async () => {
  const dryRun = async (command) => {
    const lines = [];
    await main([command], { asc: {}, iap: {} }, (line) => lines.push(line));
    return lines.slice(-2).join("\n");
  };
  assert.match(await dryRun("set-urls"), /\(--apply will fail\)[^]*pass --apply to send it/);
  assert.match(await dryRun("test"), /\(--send will fail\)[^]*pass --send to send it/);
});

test("test --send waits for the delayed attempt and succeeds on SUCCESS", async () => {
  const { calls, fetchImpl } = recorder(reply({ testNotificationToken: "t" }), reply({ sendAttempts: [] }), reply({ sendAttempts: [{ sendAttemptResult: "SUCCESS" }] }));
  const lines = [];
  await withFetch(fetchImpl, () => main(["test", "--send"], iapKeys, (line) => lines.push(line), noSleep));
  assert.equal(calls.length, 3);
  assert.ok(lines.some((line) => line.includes('["SUCCESS"]')));
});

test("test --send keeps polling past a failed attempt until Apple's retry succeeds", async () => {
  const { calls, fetchImpl } = recorder(reply({ testNotificationToken: "t" }), reply({ sendAttempts: [{ sendAttemptResult: "TIMED_OUT" }] }), reply({ sendAttempts: [{ sendAttemptResult: "TIMED_OUT" }, { sendAttemptResult: "SUCCESS" }] }));
  await withFetch(fetchImpl, () => main(["test", "--send"], iapKeys, () => {}, noSleep));
  assert.equal(calls.length, 3);
});

test("test --send fails when no attempt ever arrives or the last attempt is not SUCCESS", async () => {
  const never = recorder(reply({ testNotificationToken: "t" }), ...Array.from({ length: 6 }, () => reply({ sendAttempts: [] })));
  await assert.rejects(withFetch(never.fetchImpl, () => main(["test", "--send"], iapKeys, () => {}, noSleep)), /did not reach the Worker/);
  const failed = recorder(reply({ testNotificationToken: "t" }), reply({ sendAttempts: [{ sendAttemptResult: "TIMED_OUT" }] }));
  await assert.rejects(withFetch(failed.fetchImpl, () => main(["test", "--send"], iapKeys, () => {}, noSleep)), /did not reach the Worker/);
});

test("a dry run names the missing keys (names only)", async () => {
  const lines = [];
  await main(["set-urls"], { asc: { keyId: "k" }, iap: {} }, (line) => lines.push(line));
  assert.ok(lines.some((line) => line.includes("missing key names") && line.includes("ASC_API_ISSUER_ID") && !line.includes("ASC_API_KEY_ID")));
});

test("a blank environment variable counts as unset, an absolute key path is used as is", () => {
  const root = mkdtempSync(join(import.meta.dirname, "tmp-keys-"));
  try {
    mkdirSync(join(root, "dinoreader"));
    writeFileSync(join(root, "dinoreader/secrets.env"), `APPLE_IAP_KEY_ID=FILEKEY\nAPPLE_IAP_KEY_P8_FILE=${join(root, "abs.p8").replaceAll("\\", "/")}\n`);
    writeFileSync(join(root, "abs.p8"), "ABSPEM");
    const keys = loadKeys({ APPLE_IAP_KEY_ID: "" }, root);
    assert.equal(keys.iap.keyId, "FILEKEY");
    assert.equal(keys.iap.privateKeyPem, "ABSPEM");
  } finally { rmSync(root, { recursive: true, force: true }); }
});

test("a key path relative to the secrets root (dinoreader/...) is found", () => {
  const root = mkdtempSync(join(import.meta.dirname, "tmp-keys-"));
  try {
    mkdirSync(join(root, "dinoreader"));
    writeFileSync(join(root, "dinoreader/secrets.env"), "APPLE_IAP_KEY_P8_FILE=dinoreader/SubscriptionKey_X.p8\n");
    writeFileSync(join(root, "dinoreader/SubscriptionKey_X.p8"), "RELPEM");
    assert.equal(loadKeys({}, root).iap.privateKeyPem, "RELPEM");
  } finally { rmSync(root, { recursive: true, force: true }); }
});

test("a key path whose file is absent leaves the key empty, is listed as missing, and the error shows the path tried", async () => {
  const root = mkdtempSync(join(import.meta.dirname, "tmp-keys-"));
  try {
    mkdirSync(join(root, "dinoreader"));
    writeFileSync(join(root, "dinoreader/secrets.env"), "APPLE_IAP_KEY_ID=K\nAPPLE_IAP_ISSUER_ID=I\nAPPLE_IAP_KEY_P8_FILE=dinoreader/Absent.p8\n");
    const keys = loadKeys({}, root);
    assert.equal(keys.iap.privateKeyPem, undefined);
    assert.deepEqual(missingNames(keys, "iap"), ["APPLE_IAP_KEY_P8_FILE"]);
    await assert.rejects(main(["test", "--send"], keys, () => {}), /missing key names: APPLE_IAP_KEY_P8_FILE \(APPLE_IAP_KEY_P8_FILE resolved to .*Absent\.p8, not found\)/);
  } finally { rmSync(root, { recursive: true, force: true }); }
});

test("run as a script, a failing command prints its message and exits 1 (exit code, not process.exit)", () => {
  const run = spawnSync(process.execPath, [join(import.meta.dirname, "apple-notifications.mjs"), "nonsense"], { encoding: "utf8" });
  assert.equal(run.status, 1);
  assert.match(run.stderr, /usage: apple-notifications\.mjs/);
});

test("every Apple call asks the server to close the connection", async () => {
  const { calls, fetchImpl } = recorder(reply({}));
  await setNotificationUrls({ fetchImpl, token: "T" });
  assert.equal(calls[0].headers.connection, "close");
});

test("a non-JSON success answer names the status path", async () => {
  const { fetchImpl } = recorder({ ok: true, status: 200, text: async () => "<html>" });
  await assert.rejects(setNotificationUrls({ fetchImpl, token: "T" }), /PATCH \/v1\/apps\/.* is not JSON/);
});
