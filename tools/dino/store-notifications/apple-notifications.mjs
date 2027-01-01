// Slice 458 item 4: point App Store Server Notifications v2 at the Worker and prove it with Apple's test notification.
//   node tools/dino/store-notifications/apple-notifications.mjs set-urls [--apply]
//   node tools/dino/store-notifications/apple-notifications.mjs test [--sandbox] [--send]
// Without its flag a command sends nothing: it prints the plan (set-urls also the App Store Connect console link). No secret value is ever printed.
// The flags differ on purpose (ClaudeSkills Slice 562): `--apply` changes the store settings and is on `.claude/store-writes.json`; `--send` only asks Apple for a test notification.
// Keys (names only): ASC_API_KEY_ID, ASC_API_ISSUER_ID, ASC_API_KEY_P8_BASE64 (App Store Connect team key, set-urls) and
// APPLE_IAP_KEY_ID, APPLE_IAP_ISSUER_ID, APPLE_IAP_KEY_P8_FILE (In-App Purchase key, test); read from the environment first,
// else from D:/secrets (SECRETS_ROOT overrides): lets-call-mom/secrets.env and dinoreader/secrets.env.
import { createPrivateKey, sign } from "node:crypto";
import { existsSync, readFileSync } from "node:fs";
import { join, resolve } from "node:path";
import { isEntryScript, parseEnvText } from "../../../.github/scripts/store-products-local.mjs";

export const DINO_APP_ID = "6825053435";
export const DINO_BUNDLE_ID = "uk.sirous.dinoreader";
export const NOTIFICATION_URL = "https://dinoreader.sirous.uk/api/store/apple";
export const CONSOLE_URL = `https://appstoreconnect.apple.com/apps/${DINO_APP_ID}/distribution/info`;
const ASC_API = "https://api.appstoreconnect.apple.com";
const SERVER_API = { production: "https://api.storekit.apple.com", sandbox: "https://api.storekit-sandbox.apple.com" };
const AUDIENCE = "appstoreconnect-v1";
const TOKEN_SECONDS = 300;
const VERSION_2 = "V2";
const SEND_SUCCESS = "SUCCESS";
const APPLY_FLAG = "--apply";
const SEND_FLAG = "--send";
const POLL_ATTEMPTS = 6;
const POLL_DELAY_MS = 5000;

const base64Url = (value) => Buffer.from(value).toString("base64url");

/** Pure: an ES256 JWT (Apple wants the raw r||s signature, so ieee-p1363). `extra` adds claims (the Server API needs `bid`). */
export function makeToken({ keyId, issuerId, privateKeyPem, extra = {}, now = Math.floor(Date.now() / 1000) }) {
  const header = base64Url(JSON.stringify({ alg: "ES256", kid: keyId, typ: "JWT" }));
  const payload = base64Url(JSON.stringify({ iss: issuerId, iat: now, exp: now + TOKEN_SECONDS, aud: AUDIENCE, ...extra }));
  const signature = sign("sha256", Buffer.from(`${header}.${payload}`), { key: createPrivateKey(privateKeyPem), dsaEncoding: "ieee-p1363" });
  return `${header}.${payload}.${base64Url(signature)}`;
}

/** Pure: the PATCH /v1/apps/{id} body that sets both notification URLs to version 2. */
export function notificationUrlsBody(appId, productionUrl, sandboxUrl) {
  return { data: { type: "apps", id: appId, attributes: {
    subscriptionStatusUrl: productionUrl, subscriptionStatusUrlVersion: VERSION_2,
    subscriptionStatusUrlForSandbox: sandboxUrl, subscriptionStatusUrlVersionForSandbox: VERSION_2 } } };
}

async function callApple(fetchImpl, url, token, init = {}) {
  const response = await fetchImpl(url, { ...init, headers: { authorization: `Bearer ${token}`, "content-type": "application/json", connection: "close" } }); // close: no keep-alive socket is left open when the script ends
  const text = await response.text();
  if (!response.ok) throw new Error(`Apple answered ${response.status} for ${init.method ?? "GET"} ${new URL(url).pathname}: ${text.slice(0, 300)}`);
  return text === "" ? {} : parseAnswer(text, init.method ?? "GET", url);
}

function parseAnswer(text, method, url) {
  try {
    return JSON.parse(text);
  } catch {
    throw new Error(`Apple's answer for ${method} ${new URL(url).pathname} is not JSON: ${text.slice(0, 100)}`);
  }
}

export function setNotificationUrls({ fetchImpl = fetch, token, appId = DINO_APP_ID, productionUrl = NOTIFICATION_URL, sandboxUrl = NOTIFICATION_URL }) {
  return callApple(fetchImpl, `${ASC_API}/v1/apps/${appId}`, token, { method: "PATCH", body: JSON.stringify(notificationUrlsBody(appId, productionUrl, sandboxUrl)) });
}

/** POST /inApps/v1/notifications/test; the answer holds testNotificationToken. */
export function requestTestNotification({ fetchImpl = fetch, token, environment = "production" }) {
  return callApple(fetchImpl, `${SERVER_API[environment]}/inApps/v1/notifications/test`, token, { method: "POST" });
}

/** GET /inApps/v1/notifications/test/{token}: sendAttempts says whether our URL answered 200. */
export function checkTestNotification({ fetchImpl = fetch, token, testToken, environment = "production" }) {
  return callApple(fetchImpl, `${SERVER_API[environment]}/inApps/v1/notifications/test/${encodeURIComponent(testToken)}`, token);
}

const readEnvFile = (path) => (existsSync(path) ? parseEnvText(readFileSync(path, "utf8")) : {});

/** The key names above, from the environment first, then the secrets store. Returns names of what is missing, never values. */
export function loadKeys(env = process.env, root = env.SECRETS_ROOT ?? "D:/secrets") {
  const dino = readEnvFile(join(root, "dinoreader/secrets.env"));
  const apple = readEnvFile(join(root, "lets-call-mom/secrets.env"));
  const pick = (name, from) => env[name] || from[name]; // an exported-but-blank variable counts as unset
  const ascBase64 = pick("ASC_API_KEY_P8_BASE64", apple);
  const iapPath = pick("APPLE_IAP_KEY_P8_FILE", dino) ? resolve(root, pick("APPLE_IAP_KEY_P8_FILE", dino)) : undefined; // relative to the secrets root (the value starts with dinoreader/), or absolute
  return {
    asc: { keyId: pick("ASC_API_KEY_ID", apple), issuerId: pick("ASC_API_ISSUER_ID", apple), privateKeyPem: ascBase64 ? Buffer.from(ascBase64, "base64").toString("utf8") : undefined },
    iap: { keyId: pick("APPLE_IAP_KEY_ID", dino), issuerId: pick("APPLE_IAP_ISSUER_ID", dino), privateKeyPem: iapPath && existsSync(iapPath) ? readFileSync(iapPath, "utf8") : undefined, keyPath: iapPath },
  };
}

/** The path tried for APPLE_IAP_KEY_P8_FILE (a path, not a secret), so a missing key says where it looked. */
function keyPathHint(missing, keys) {
  return missing.includes("APPLE_IAP_KEY_P8_FILE") && keys.iap.keyPath ? ` (APPLE_IAP_KEY_P8_FILE resolved to ${keys.iap.keyPath}, not found)` : "";
}

export function missingNames(keys, which) {
  const names = which === "asc" ? { keyId: "ASC_API_KEY_ID", issuerId: "ASC_API_ISSUER_ID", privateKeyPem: "ASC_API_KEY_P8_BASE64" } : { keyId: "APPLE_IAP_KEY_ID", issuerId: "APPLE_IAP_ISSUER_ID", privateKeyPem: "APPLE_IAP_KEY_P8_FILE" };
  return Object.entries(names).filter(([field]) => !keys[which][field]).map(([, name]) => name);
}

/** Dry run only: which key names are absent (names, never values), so the dry run is a real pre-flight. */
function logPreflight(keys, which, flag, log) {
  const missing = missingNames(keys, which);
  log(missing.length > 0 ? `missing key names (${flag} will fail): ${missing.join(", ")}` : "key names: all present");
}

async function runSetUrls(apply, keys, log) {
  log(`PATCH ${ASC_API}/v1/apps/${DINO_APP_ID}: production and sandbox URL ${NOTIFICATION_URL}, version ${VERSION_2}`);
  log(`Console (the same two fields, by hand): ${CONSOLE_URL}`);
  if (!apply) { logPreflight(keys, "asc", APPLY_FLAG, log); return log(`dry run: pass ${APPLY_FLAG} to send it`); }
  const missing = missingNames(keys, "asc");
  if (missing.length > 0) throw new Error(`missing key names: ${missing.join(", ")}`);
  await setNotificationUrls({ token: makeToken(keys.asc) });
  log("Apple accepted the notification URLs");
}

const sendResults = (status) => (status.sendAttempts ?? []).map((a) => a.sendAttemptResult);

/** Apple sends the test notification asynchronously and retries a failed delivery: read the status until its last attempt is SUCCESS, up to `attempts` reads. Returns the last status. */
export async function pollTestNotification({ token, testToken, environment, fetchImpl = fetch, sleep = (ms) => new Promise((done) => setTimeout(done, ms)), attempts = POLL_ATTEMPTS, delayMs = POLL_DELAY_MS }) {
  let status = {};
  for (let read = 0; read < attempts; read += 1) {
    if (read > 0) await sleep(delayMs);
    status = await checkTestNotification({ fetchImpl, token: token(), testToken, environment });
    if (sendResults(status).at(-1) === SEND_SUCCESS) break;
  }
  return status;
}

async function runTest(send, environment, keys, log, poll) {
  log(`POST ${SERVER_API[environment]}/inApps/v1/notifications/test (bundle ${DINO_BUNDLE_ID}), then read the status`);
  if (!send) { logPreflight(keys, "iap", SEND_FLAG, log); return log(`dry run: pass ${SEND_FLAG} to send it`); }
  const missing = missingNames(keys, "iap");
  if (missing.length > 0) throw new Error(`missing key names: ${missing.join(", ")}${keyPathHint(missing, keys)}`);
  const token = () => makeToken({ ...keys.iap, extra: { bid: DINO_BUNDLE_ID } });
  const { testNotificationToken } = await requestTestNotification({ token: token(), environment });
  const results = sendResults(await pollTestNotification({ token, testToken: testNotificationToken, environment, ...poll }));
  log(`send attempts: ${JSON.stringify(results)}`);
  if (results.at(-1) !== SEND_SUCCESS) throw new Error("the test notification did not reach the Worker (last attempt is not SUCCESS): is the route deployed?");
  log("the Worker answered 200; read the store row back with analytics-query");
}

export async function main(argv, keys = loadKeys(), log = console.log, poll = {}) {
  const [command, ...flags] = argv;
  const apply = flags.includes(APPLY_FLAG);
  if (command === "set-urls") return runSetUrls(apply, keys, log);
  if (command === "test" && apply) throw new Error(`test does not take ${APPLY_FLAG} (that is set-urls); nothing was sent: pass ${SEND_FLAG} to send the test notification`);
  if (command === "test") return runTest(flags.includes(SEND_FLAG), flags.includes("--sandbox") ? "sandbox" : "production", keys, log, poll);
  throw new Error("usage: apple-notifications.mjs set-urls [--apply] | test [--sandbox] [--send]");
}

if (isEntryScript(import.meta.url)) {
  // exitCode, not process.exit(): exiting with fetch sockets still closing prints the libuv UV_HANDLE_CLOSING assertion on Windows.
  main(process.argv.slice(2)).catch((error) => { console.error(error.message); process.exitCode = 1; });
}