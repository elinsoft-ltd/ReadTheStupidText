// Slice 511 item 1: read-only look at the Dino app's Partner Center submissions (Microsoft Store submission API).
// GET only: the one POST is the Azure AD token request (it changes nothing in the Store). Never create, delete or commit a submission.
// Env: AZURE_AD_TENANT_ID, AZURE_AD_APPLICATION_CLIENT_ID, AZURE_AD_APPLICATION_SECRET, STORE_APP_ID (e.g. 9N9VHRLCZXN5); optional EXPECT_SUBMISSION_ID (printed as found / not found).
// Run: node tools/dino/partner-center-read.mjs   (exit 1 on a failed read)
// Slice 480 C1: also prints hasAdvancedListingPermission and the live submission's trailers; C3: and its listing titles. The run log is public: never print fileUploadUrl or any other signed URL.
// Docs: learn.microsoft.com/windows/uwp/monetize/get-app-data, get-an-app and manage-app-submissions.
import { pathToFileURL } from "node:url";

export const API_ROOT = "https://manage.devcenter.microsoft.com/v1.0/my/";
const TOKEN_HOST = "https://login.microsoftonline.com/";
const RESOURCE = "https://manage.devcenter.microsoft.com";
// The API does not record who created a submission, so "created through the API" cannot be read from it.
export const API_ORIGIN_NOTE = "not exposed by the API (a submission edited in Partner Center cannot be changed by the API afterwards)";

export function tokenRequest(env) {
  const body = new URLSearchParams({
    grant_type: "client_credentials",
    client_id: env.AZURE_AD_APPLICATION_CLIENT_ID,
    client_secret: env.AZURE_AD_APPLICATION_SECRET,
    resource: RESOURCE,
  });
  return { url: `${TOKEN_HOST}${env.AZURE_AD_TENANT_ID}/oauth2/token`, init: { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: body.toString() } };
}

export function missingEnv(env) {
  return ["AZURE_AD_TENANT_ID", "AZURE_AD_APPLICATION_CLIENT_ID", "AZURE_AD_APPLICATION_SECRET", "STORE_APP_ID"].filter((k) => !env[k]);
}

const BODY_CAP = 400;
export const APP_ID_VARIABLE = "DINOREADER_STORE_APP_ID";

// A workflow command in a remote body must not run: escape % CR LF the way GitHub documents.
export function escapeAnnotation(text) {
  return String(text).replace(/%/g, "%25").replace(/\r/g, "%0D").replace(/\n/g, "%0A");
}

// Text from the API on one capped line: a URL loses its query (a signed URL's signature is there), and the
// runner's two command forms ("::name::" and "##[name]") are broken up so a logged line never runs one.
export function cleanText(value) {
  return String(value ?? "?")
    .replace(/[\s\p{Cc}]+/gu, " ")
    .trim()
    .replace(/(https?:\/\/[^\s?]*)\?\S*/gi, "$1?[removed]")
    .replace(/:(?=:)/g, ": ")
    .replace(/##\[/g, "## [")
    .slice(0, BODY_CAP);
}

// The response body of a failed call names the cause (Azure AD error_description, the Store API's error code); never the request secret.
async function errorBody(res) {
  try {
    const text = cleanText(await res.text());
    return text ? `: ${text}` : "";
  } catch {
    return "";
  }
}

async function getJson(fetchFn, url, token) {
  const res = await fetchFn(url, { method: "GET", headers: { Authorization: `Bearer ${token}` } });
  if (!res.ok) throw new Error(`GET ${url} failed: HTTP ${res.status}${await errorBody(res)}`);
  return res.json();
}

export async function fetchToken(fetchFn, env) {
  const { url, init } = tokenRequest(env);
  const res = await fetchFn(url, init);
  if (!res.ok) throw new Error(`token request failed: HTTP ${res.status}${await errorBody(res)}`);
  const json = await res.json();
  if (!json.access_token) throw new Error("token response has no access_token");
  return json.access_token;
}

export async function readSubmissions(fetchFn, token, appId) {
  const app = await getJson(fetchFn, `${API_ROOT}applications/${appId}`, token);
  const refs = [["pending", app.pendingApplicationSubmission], ["lastPublished", app.lastPublishedApplicationSubmission]];
  const rows = [];
  for (const [kind, ref] of refs) {
    if (!ref?.id) continue;
    const sub = await getJson(fetchFn, `${API_ROOT}applications/${appId}/submissions/${ref.id}`, token);
    const row = { kind, id: ref.id, status: sub.status ?? "unknown", errors: detailList(sub.statusDetails?.errors), warnings: detailList(sub.statusDetails?.warnings) };
    if (kind === "lastPublished") {
      row.trailers = Array.isArray(sub.trailers) ? sub.trailers : [];
      row.listings = sub.listings;
    }
    rows.push(row);
  }
  return { advancedListing: app.hasAdvancedListingPermission, rows };
}

// statusDetails.errors/warnings are lists of { code, details }; keep a short text for each, capped.
function detailList(items) {
  if (!Array.isArray(items)) return [];
  return items.map((i) => cleanText(`${i?.code ?? "?"}: ${i?.details ?? ""}`));
}

// Trailers can be sent through the API only when this is true (Slice 480 C2 stops on false).
export function formatPermission(value) {
  return `hasAdvancedListingPermission: ${typeof value === "boolean" ? value : "not in the answer"}`;
}

// Only the named fields are printed, never the whole resource.
export function formatTrailers(trailers) {
  if (!Array.isArray(trailers) || trailers.length === 0) return ["  trailers: none"];
  const lines = [`  trailers: ${trailers.length}`];
  for (const t of trailers) {
    lines.push(`    trailer: id=${cleanText(t?.id)} videoFileName=${cleanText(t?.videoFileName)} videoFileId=${cleanText(t?.videoFileId)}`);
    for (const [language, asset] of Object.entries(t?.trailerAssets ?? {})) lines.push(...formatAsset(language, asset));
  }
  return lines;
}

function formatAsset(language, asset) {
  const images = Array.isArray(asset?.imageList) ? asset.imageList : [];
  const thumbnails = images.map((i) => `        thumbnail: fileName=${cleanText(i?.fileName)} id=${cleanText(i?.id)}`);
  return [`      ${cleanText(language)}: title=${cleanText(asset?.title)}`, ...(thumbnails.length ? thumbnails : ["        thumbnail: none"])];
}

// The titles as published; a draft can read back another one (Slice 480 C3). "?" is a listing with no title of its own.
export function formatTitles(listings) {
  const entries = Object.entries(listings ?? {});
  if (entries.length === 0) return ["  listing titles: none"];
  return ["  listing titles:", ...entries.map(([language, listing]) => `    ${cleanText(language)}: ${cleanText(listing?.baseListing?.title)}`)];
}

export function formatRows(rows, expectId) {
  if (rows.length === 0) return ["no pending or published submission found"];
  const lines = [`note: apiCreated is ${API_ORIGIN_NOTE}`];
  for (const r of rows) {
    lines.push(`${r.kind}: id=${cleanText(r.id)} status=${cleanText(r.status)}`);
    for (const e of r.errors) lines.push(`  error: ${e}`);
    for (const w of r.warnings) lines.push(`  warning: ${w}`);
    if (r.kind === "lastPublished") lines.push(...formatTrailers(r.trailers), ...formatTitles(r.listings));
  }
  if (expectId) lines.push(rows.some((r) => r.id === expectId) ? `expected submission ${expectId}: found` : `expected submission ${expectId}: not listed by the API (INCONCLUSIVE: the API may not list a submission made in Partner Center; check Partner Center itself)`);
  return lines;
}

export async function main(env = process.env, fetchFn = fetch, log = console.log) {
  const missing = missingEnv(env);
  if (missing.length) throw new Error(`missing env: ${missing.join(", ")}${missing.includes("STORE_APP_ID") ? ` (STORE_APP_ID comes from the repo variable ${APP_ID_VARIABLE}, which is unset or empty: set it under Settings > Secrets and variables > Actions > Variables)` : ""}`);
  const token = await fetchToken(fetchFn, env);
  const { advancedListing, rows } = await readSubmissions(fetchFn, token, env.STORE_APP_ID);
  for (const line of [...formatRows(rows, env.EXPECT_SUBMISSION_ID), formatPermission(advancedListing)]) log(line);
  return rows;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  main().catch((e) => { console.error(`::error::${escapeAnnotation(e.message)}`); process.exit(1); });
}
