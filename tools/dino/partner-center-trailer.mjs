// Slice 480 C2: sends the Dino trailer to the Microsoft Store through the submission API, changing nothing else in the listing.
//   node tools/dino/partner-center-trailer.mjs            dry run: makes a submission, puts the trailer in, checks it, deletes it again
//   node tools/dino/partner-center-trailer.mjs --apply    the same, then commits it: it goes to Microsoft's certification
//   node tools/dino/partner-center-trailer.mjs stage --video <path> --thumbnail <path>    uploads the two files to the private bucket (write keys, this PC only)
// Env: AZURE_AD_TENANT_ID, AZURE_AD_APPLICATION_CLIENT_ID, AZURE_AD_APPLICATION_SECRET, STORE_APP_ID and the DINO_CONTENT_R2_* read keys.
// The run log is public: every text from the API goes through scrub(), and no signed URL is ever printed.
// A submission this run did not create is never changed or deleted, nor is one whose commit was requested (unless it surely failed).
// Docs: learn.microsoft.com/windows/uwp/monetize/manage-app-submissions (create-, update-, commit-, delete-an-app-submission, and the Python sample for
// trailers: forward slashes in ZIP paths, "+" in fileUploadUrl sent as %2B) and learn.microsoft.com/rest/api/storageservices/put-blob.
import { execFileSync } from "node:child_process";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { setTimeout as delay } from "node:timers/promises";

import { sha256Hex } from "./content/layout.mjs";
import { createR2Client } from "./content/store.mjs";
import { isEntryPoint } from "./music/music-lib.mjs";
import { API_ROOT, APP_ID_VARIABLE, cleanText, escapeAnnotation, fetchToken, formatTrailers, missingEnv } from "./partner-center-read.mjs";

export const DINO_APP_ID = "9N9VHRLCZXN5";
export const APPLY_FLAG = "--apply";
export const VIDEO_PATH = "Trailers/dino-trailer.mp4";
export const THUMBNAIL_PATH = "Trailers/dino-trailer-thumbnail.png";
const SPEC_FILE = new URL("./partner-center-trailer.json", import.meta.url);
const KEY_PREFIX = "marketing/trailer/"; // outside the bucket's locked sha256/ prefix
const THUMBNAIL_WIDTH = 1920;
const THUMBNAIL_HEIGHT = 1080;

const CALL_TIMEOUT_MS = 60_000;
const UPLOAD_TIMEOUT_MS = 5 * 60_000;
const POLL_INTERVAL_MS = 20_000;
const POLL_ATTEMPTS = 30; // 10 minutes
const DELETE_ATTEMPTS = 3;
const DELETE_RETRY_MS = 5_000;
const MAX_DIFF_LINES = 50;

const Status = { PendingCommit: "PendingCommit", CommitStarted: "CommitStarted", CommitFailed: "CommitFailed" };
const ACCEPTED_STATUSES = new Set(["PreProcessing", "Certification", "PendingPublication", "Publishing", "Published", "Release"]);
// The only fields that may differ between the submission as first read and what we commit, next to isKnownEcho's.
const OWN_FIELDS = new Set(["trailers", "fileUploadUrl", "status", "statusDetails"]);
// The product's old reserved name: a draft can read it back for a title that is published as sent.
const OLD_PRODUCT_NAME = "Dino Book Reader";
// What must also be, in the submission as first read, as it is in the published one.
const PUBLISHED_FIELDS = ["listings", "pricing", "applicationPackages"];

/** A failure after which our submission must stay: its commit was requested and may have gone through. */
class CommittedError extends Error {}

class ApiError extends Error {
  constructor(message, status) {
    super(message);
    this.status = status;
  }
}

/** API text for the public log: no signature (also outside a URL), then cleanText (one capped line, no URL query, no workflow command). */
export function scrub(value) {
  return cleanText(String(value ?? "?").replace(/\bsig(=|%3D)[^&\s"'<]*/gi, "sig$1[removed]"));
}

// ---- the two files ----

export function readSpec() {
  return JSON.parse(readFileSync(SPEC_FILE, "utf8"));
}

function assetList(spec) {
  return [
    { name: "video", extension: "mp4", check: () => {}, ...spec.video },
    { name: "thumbnail", extension: "png", check: assertThumbnail, ...spec.thumbnail },
  ].map((asset) => ({ ...asset, key: `${KEY_PREFIX}${asset.sha256}.${asset.extension}` }));
}

const PNG_SIGNATURE = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);

function assertThumbnail(bytes) {
  if (bytes.length < 24 || !bytes.subarray(0, 8).equals(PNG_SIGNATURE)) throw new Error("the thumbnail is not a PNG");
  const [width, height] = [bytes.readUInt32BE(16), bytes.readUInt32BE(20)];
  if (width !== THUMBNAIL_WIDTH || height !== THUMBNAIL_HEIGHT) throw new Error(`the thumbnail is ${width}x${height}, expected ${THUMBNAIL_WIDTH}x${THUMBNAIL_HEIGHT}`);
}

function assertAsset(asset, bytes) {
  if (bytes.length !== asset.size) throw new Error(`the ${asset.name} has ${bytes.length} bytes, expected ${asset.size}`);
  if (sha256Hex(bytes) !== asset.sha256) throw new Error(`the ${asset.name} does not hash to ${asset.sha256}`);
  asset.check(bytes);
}

export async function fetchAssets(bucket, spec) {
  const files = {};
  for (const asset of assetList(spec)) {
    const bytes = await bucket.get(asset.key).catch((e) => { throw new Error(`cannot read the ${asset.name} (${asset.key}) from the private bucket: ${scrub(e.message)}`); });
    assertAsset(asset, bytes);
    files[asset.name] = bytes;
  }
  return files;
}

/** Uploads the two files to the private bucket. Both are checked before the first write; an object already there is compared, never replaced. */
export async function stage(bucket, spec, files, log) {
  const assets = assetList(spec);
  for (const asset of assets) assertAsset(asset, files[asset.name]);
  for (const asset of assets) {
    const result = await bucket.put(asset.key, files[asset.name], { ifNoneMatch: "*" });
    assertAsset(asset, await bucket.get(asset.key));
    log(`${asset.name}: ${result === "created" ? "uploaded" : "already there"}, read back and checked: ${asset.key}`);
  }
}

// ---- the API ----

async function failure(what, res) {
  const body = await res.text().then(scrub, () => "");
  return new ApiError(`${what} failed: HTTP ${res.status}${body ? `: ${body}` : ""}`, res.status);
}

const parseJson = (text) => (text.trim() ? JSON.parse(text) : null);

/** `cancel` stops the work when the run is cancelled; the calls that tidy up pass `uncancellable`. */
function storeApi(fetchFn, token, cancel) {
  return async function call(method, resource, { body, uncancellable = false } = {}) {
    const what = `${method} ${resource}`;
    const headers = { Authorization: `Bearer ${token}`, ...(body ? { "Content-Type": "application/json" } : {}) };
    const signal = limit(CALL_TIMEOUT_MS, uncancellable ? undefined : cancel);
    const res = await fetchFn(`${API_ROOT}${resource}`, { method, headers, signal, ...(body ? { body: JSON.stringify(body) } : {}) });
    if (!res.ok) throw await failure(what, res);
    return parseJson(await res.text());
  };
}

function limit(ms, cancel) {
  return AbortSignal.any([AbortSignal.timeout(ms), ...(cancel ? [cancel] : [])]);
}

const APP = `applications/${DINO_APP_ID}`;
const submissionPath = (id) => `${APP}/submissions/${id}`;

function assertCanStart(app) {
  const pending = app?.pendingApplicationSubmission;
  if (pending) throw new Error(`a submission is already pending (id ${scrub(pending.id)}): nothing was created or changed. Wait for it, or finish it in Partner Center`);
  if (app?.hasAdvancedListingPermission !== true) throw new Error("hasAdvancedListingPermission is not true: the API would drop the trailer, so nothing was created");
}

/** The new submission. Its id must be a new one, since that id is what may be deleted later. */
async function createSubmission(call, app) {
  let clone;
  try {
    clone = await call("POST", `${APP}/submissions`);
  } catch (e) {
    throw new Error(`${await pendingAfterFailedCreate(call)}. Creating the submission failed: ${scrub(e.message)}`);
  }
  const valid = /^\d+$/.test(clone?.id ?? "") && clone.id !== app.lastPublishedApplicationSubmission?.id;
  if (!valid) throw new Error(`${await pendingAfterFailedCreate(call)}. The new submission came back without a usable id`);
  return clone;
}

async function pendingAfterFailedCreate(call) {
  try {
    const app = await call("GET", APP, { uncancellable: true });
    const id = app?.pendingApplicationSubmission?.id;
    return id ? `SUBMISSION ${scrub(id)} IS NOW PENDING and may be this run's; it was not deleted: check it in Partner Center` : "The app shows no pending submission";
  } catch (e) {
    return `Whether a submission is now pending could not be read (${scrub(e.message)}): check Partner Center`;
  }
}

/** Deletes the submission this run created and reads the app to prove it is gone. */
async function deleteSubmission(ctx, id) {
  let problem;
  for (let attempt = 1; attempt <= DELETE_ATTEMPTS; attempt++) {
    if (attempt > 1) await ctx.sleep(DELETE_RETRY_MS);
    problem = await tryDelete(ctx.call, id);
    if (!problem) return ctx.log(`deleted submission ${id}; it is no longer pending`);
  }
  throw new Error(`SUBMISSION ${id} WAS NOT DELETED and may block the next release: delete it in Partner Center. ${problem}`);
}

async function tryDelete(call, id) {
  const deleted = await call("DELETE", submissionPath(id), { uncancellable: true }).then(() => "it is still pending after the delete", (e) => scrub(e.message));
  try {
    const app = await call("GET", APP, { uncancellable: true });
    return app?.pendingApplicationSubmission?.id === id ? deleted : null;
  } catch (e) {
    return `${deleted}; ${scrub(e.message)}`;
  }
}

// ---- the change ----

const isEnglish = (language) => /^en(-|$)/i.test(language);

export function buildTrailer(clone, title) {
  const languages = Object.keys(clone.listings ?? {}).filter(isEnglish);
  if (languages.length === 0) throw new Error("the submission has no English listing to put the trailer in");
  const asset = () => ({ title, imageList: [{ fileName: THUMBNAIL_PATH, description: title }] });
  return { videoFileName: VIDEO_PATH, trailerAssets: Object.fromEntries(languages.map((language) => [language, asset()])) };
}

const isObject = (value) => value !== null && typeof value === "object";

/** Where two JSON values differ: { path, before, after }; a missing value is undefined. */
export function diffFields(before, after, at = "") {
  if (!isObject(before) || !isObject(after) || Array.isArray(before) !== Array.isArray(after)) return Object.is(before, after) ? [] : [{ path: at || "(root)", before, after }];
  const keys = new Set([...Object.keys(before), ...Object.keys(after)]);
  return [...keys].flatMap((key) => diffFields(before[key], after[key], at ? `${at}.${key}` : key));
}

export const diffPaths = (before, after) => diffFields(before, after).map((field) => field.path);

const REMOVED = "[removed]";
// The upload address is signed; Microsoft asks for test account names and passwords in notesForCertification.
const HIDDEN_KEY = /(^|\.)(fileUploadUrl|notesForCertification)(\.|$)/i;

/** One value of the submission for the public log: each text inside it is scrubbed on its own, then the whole; a hidden field is never shown. */
export function describeValue(value, fieldPath = "") {
  if (value === undefined) return "(missing)";
  const clean = (key, inner) => {
    if (HIDDEN_KEY.test(key)) return REMOVED;
    return typeof inner === "string" ? scrub(inner) : inner;
  };
  return HIDDEN_KEY.test(fieldPath) ? REMOVED : scrub(JSON.stringify(value, clean, 1));
}

/** One line per differing field, at most MAX_DIFF_LINES. */
function logDifferences(fields, log, label = "differs") {
  for (const { path: at, before, after } of fields.slice(0, MAX_DIFF_LINES)) {
    const [old, now] = [describeValue(before, at), describeValue(after, at)];
    const note = old === now ? " (they differ only in white space, after the cut or in a removed part)" : "";
    log(`  ${label}: ${scrub(at)}: old ${old} -> new ${now}${note}`);
  }
}

/**
 * True for a difference the draft's GET shows after every PUT although the published submission comes out right (C3's second dry run; each Dino release
 * does the same PUT). `before` is what we sent. Any other field, direction or title value is a real change.
 */
function isKnownEcho({ path: at, before, after }, published) {
  if (at === "pricing.isAdvancedPricingModel") return before === true && after === false;
  if (at === "friendlyName" || /^applicationPackages\.\d+\.targetPlatform$/.test(at)) return after === undefined;
  const language = /^listings\.([^.]+)\.baseListing\.title$/.exec(at)?.[1];
  if (!language || typeof before !== "string") return false;
  return after === OLD_PRODUCT_NAME && before === published?.listings?.[language]?.baseListing?.title;
}

/** Why the saved submission must not be committed, or null; each differing field is printed, the known echoes as accepted. */
function changedBeyondTrailer(baseline, saved, published, log) {
  const others = (submission) => Object.fromEntries(Object.entries(submission ?? {}).filter(([key]) => !OWN_FIELDS.has(key)));
  const fields = diffFields(others(baseline), others(saved));
  const accepted = fields.filter((field) => isKnownEcho(field, published));
  const refused = fields.filter((field) => !accepted.includes(field));
  logDifferences(accepted, log, "accepted");
  logDifferences(refused, log);
  if (refused.length) return `${refused.length} other field(s) changed`;
  const known = accepted.length ? ` and ${accepted.length} accepted field(s)` : "";
  log(`nothing but the trailer${known} differs from the submission as it was read before the change`);
  return null;
}

const publishedPart = (submission) => Object.fromEntries(PUBLISHED_FIELDS.map((key) => [key, submission?.[key]]));

/** The published submission, which is only ever read. */
async function readPublished(ctx) {
  const id = ctx.publishedId;
  if (!/^\d+$/.test(id ?? "")) throw new Error("the app names no published submission to compare with, so this is not committed");
  const published = await ctx.call("GET", submissionPath(id));
  maskUploadAddress(ctx, published?.fileUploadUrl);
  if (published?.id !== id) throw new Error(`the published submission ${id} could not be read, so this is not committed`);
  return published;
}

/** Why the first read must not be committed, or null: it is what we send, so it must be what is published. */
function changedFromPublished(ctx, baseline, published) {
  ctx.log(`published submission ${ctx.publishedId} (old) against the first read (new):`);
  const fields = diffFields(publishedPart(published), publishedPart(baseline));
  if (fields.length === 0) {
    ctx.log("listings, pricing and packages are as published");
    return null;
  }
  logDifferences(fields, ctx.log);
  return `${fields.length} field(s) of the first read are not as published`;
}

/** A trailer reduced to what we set; the API adds ids, and may answer with "\" in a path or another case in a language code. */
function comparable(trailer) {
  const file = (name) => String(name).replaceAll("\\", "/");
  const assets = Object.entries(trailer?.trailerAssets ?? {}).map(([language, asset]) => [
    language.toLowerCase(),
    { title: asset?.title, images: (asset?.imageList ?? []).map((i) => [file(i?.fileName), i?.description]) },
  ]);
  return { video: file(trailer?.videoFileName), assets: Object.fromEntries(assets) };
}

function assertTrailerSaved(trailer, saved) {
  const list = Array.isArray(saved?.trailers) ? saved.trailers : [];
  if (list.length !== 1) throw new Error(`the saved submission has ${list.length} trailers, expected 1`);
  const paths = diffPaths(comparable(trailer), comparable(list[0]));
  if (paths.length) throw new Error(`the saved trailer is not the one sent: ${scrub(paths.join(", "))}`);
}

function reportChange(clone, trailer, log) {
  log("before:");
  for (const line of formatTrailers(clone.trailers)) log(scrubLine(line));
  log("after:");
  for (const line of formatTrailers([trailer])) log(scrubLine(line));
  for (const language of Object.keys(trailer.trailerAssets)) {
    const types = (clone.listings[language]?.baseListing?.images ?? []).map((image) => scrub(image?.imageType));
    log(`listing ${scrub(language)}: image types: ${[...new Set(types)].join(", ") || "none"} (a trailer shows at the top of the page only with 16:9 hero art)`);
  }
}

// formatTrailers has cleaned each field; only its indentation is kept here.
const scrubLine = (line) => `${/^ */.exec(line)[0]}${scrub(line)}`;

// ---- the ZIP ----

/** Both files under Trailers/, made with the runner's `zip`. */
export function zipFiles(entries, run = execFileSync) {
  const folder = mkdtempSync(path.join(tmpdir(), "partner-center-trailer-"));
  try {
    for (const [name, bytes] of Object.entries(entries)) {
      mkdirSync(path.dirname(path.join(folder, name)), { recursive: true });
      writeFileSync(path.join(folder, name), bytes);
    }
    run("zip", ["-q", "-X", "upload.zip", ...Object.keys(entries)], { cwd: folder, stdio: "pipe" });
    return readFileSync(path.join(folder, "upload.zip"));
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
}

// A "+" in the signature would be read as a space, so it goes as %2B (Microsoft's own sample does this).
const encodePlus = (fileUploadUrl) => String(fileUploadUrl ?? "").replaceAll("+", "%2B");

function uploadTarget(fileUploadUrl) {
  const target = encodePlus(fileUploadUrl);
  if (!URL.canParse(target) || new URL(target).protocol !== "https:") throw new Error("the submission has no usable upload address");
  return target;
}

/** Hides an upload address in the run log; each answer may carry its own signature, so each is masked as soon as it is read. */
function maskUploadAddress(ctx, fileUploadUrl) {
  const target = encodePlus(fileUploadUrl);
  const signature = URL.canParse(target) ? new URL(target).searchParams.get("sig") : null;
  for (const secret of new Set([fileUploadUrl, target, signature])) if (secret) ctx.mask(secret);
}

async function uploadZip(ctx, fileUploadUrl, zip) {
  const target = uploadTarget(fileUploadUrl);
  const init = { method: "PUT", headers: { "x-ms-blob-type": "BlockBlob" }, body: zip, signal: limit(UPLOAD_TIMEOUT_MS, ctx.cancel) };
  const res = await ctx.fetchFn(target, init);
  // The body of a storage error can quote the signed request, so only the code is named.
  if (!res.ok) throw new Error(`the ZIP upload failed: HTTP ${res.status} ${scrub(res.headers?.get?.("x-ms-error-code") ?? "")}`);
  ctx.log(`uploaded the ZIP (${zip.length} bytes)`);
}

// ---- the run ----

/** The new submission as a GET gives it. The create answer can differ from it with nothing changed (C3's first dry run), so only two GETs are compared. */
async function readBaseline(ctx, created) {
  maskUploadAddress(ctx, created.fileUploadUrl);
  const baseline = await ctx.call("GET", submissionPath(created.id));
  if (baseline?.id !== created.id) throw new Error("the new submission could not be read back");
  maskUploadAddress(ctx, baseline.fileUploadUrl);
  const fields = diffFields(created, baseline);
  ctx.log(`create answer against the first read: ${fields.length} field(s) differ`);
  logDifferences(fields, ctx.log);
  return baseline;
}

async function putTrailer(ctx, created, files) {
  const baseline = await readBaseline(ctx, created);
  const trailer = buildTrailer(baseline, ctx.spec.title);
  reportChange(baseline, trailer, ctx.log);
  await ctx.call("PUT", submissionPath(created.id), { body: { ...baseline, trailers: [trailer] } });
  const zip = ctx.zip({ [VIDEO_PATH]: files.video, [THUMBNAIL_PATH]: files.thumbnail });
  // The create answer's address, as Microsoft's steps say; the one in a GET is not needed.
  await uploadZip(ctx, created.fileUploadUrl, zip);
  const saved = await ctx.call("GET", submissionPath(created.id));
  maskUploadAddress(ctx, saved?.fileUploadUrl);
  assertTrailerSaved(trailer, saved);
  // A failed published read refuses too, but only after the saved submission's differences are printed.
  const { published, readError } = await readPublished(ctx).then((answer) => ({ published: answer }), (e) => ({ readError: e }));
  ctx.log("saved submission against the first read:");
  const changed = changedBeyondTrailer(baseline, saved, published, ctx.log);
  if (readError) throw readError;
  // Both comparisons run before the refusal, so one dry run prints everything.
  const problems = [changed, changedFromPublished(ctx, baseline, published)].filter(Boolean);
  if (problems.length) throw new Error(`${problems.join("; ")}, so this is not committed`);
}

const readStatus = (ctx, id) => ctx.call("GET", `${submissionPath(id)}/status`, { uncancellable: true });

/** One commit request, never repeated. Only a plain refusal (4xx) with the submission still waiting for a commit counts as "not committed". */
async function requestCommit(ctx, id) {
  ctx.cancel?.throwIfAborted();
  try {
    await ctx.call("POST", `${submissionPath(id)}/commit`);
  } catch (e) {
    const status = await readStatus(ctx, id).then((s) => s?.status, () => undefined);
    const refused = e.status >= 400 && e.status < 500 && e.status !== 408;
    if (refused && status === Status.PendingCommit) throw e;
    throw new CommittedError(`submission ${id}: the commit request failed (${scrub(e.message)}) and may still have gone through; status ${scrub(status)}. It was NOT deleted: check Partner Center`);
  }
}

async function waitForCommit(ctx, id) {
  let status;
  for (let attempt = 0; attempt < POLL_ATTEMPTS && !ctx.cancel?.aborted; attempt++) {
    await ctx.sleep(POLL_INTERVAL_MS);
    // A failed read is tried again at the next turn.
    const answer = await readStatus(ctx, id).catch((e) => ctx.log(`status not read: ${scrub(e.message)}`));
    status = answer?.status ?? status;
    if (answer && status !== Status.CommitStarted && status !== Status.PendingCommit) return answer;
  }
  throw new CommittedError(`submission ${id}: the commit was requested but had not finished when this run stopped waiting; last status ${scrub(status)}. It was NOT deleted: check Partner Center`);
}

async function commit(ctx, id) {
  await requestCommit(ctx, id);
  ctx.log(`commit requested for submission ${id}`);
  const { status, statusDetails } = await waitForCommit(ctx, id);
  for (const kind of ["errors", "warnings"]) for (const item of statusDetails?.[kind] ?? []) ctx.log(`  ${kind}: ${scrub(`${item?.code}: ${item?.details}`)}`);
  if (status === Status.CommitFailed) throw new Error(`submission ${id}: the commit failed`);
  if (!ACCEPTED_STATUSES.has(status)) throw new CommittedError(`submission ${id} was committed and is now ${scrub(status)}. It was NOT deleted: check Partner Center`);
  ctx.log(`submission ${id} is committed; status ${scrub(status)}`);
}

async function changeAndTidyUp(ctx, clone, files, apply) {
  try {
    await putTrailer(ctx, clone, files);
    if (apply) return await commit(ctx, clone.id);
  } catch (e) {
    if (e instanceof CommittedError) throw e;
    const reason = scrub(e.message);
    ctx.log(`stopped: ${reason}`);
    await deleteSubmission(ctx, clone.id);
    throw new Error(reason);
  }
  await deleteSubmission(ctx, clone.id);
  ctx.log("dry run: nothing was committed");
}

function assertEnv(env) {
  const missing = missingEnv(env);
  if (missing.length) throw new Error(`missing env: ${missing.join(", ")} (STORE_APP_ID comes from the repo variable ${APP_ID_VARIABLE})`);
  if (env.STORE_APP_ID !== DINO_APP_ID) throw new Error(`STORE_APP_ID is not Dino Reader's (${DINO_APP_ID}): refused`);
}

/** `deps`: fetchFn, bucket (get), zip, log, mask, sleep, cancel (an AbortSignal), spec. */
export async function sendTrailer(env, { apply = false } = {}, deps) {
  assertEnv(env);
  const token = await fetchToken((url, init) => deps.fetchFn(url, { ...init, signal: limit(CALL_TIMEOUT_MS, deps.cancel) }), env);
  const ctx = { ...deps, call: storeApi(deps.fetchFn, token, deps.cancel) };
  const app = await ctx.call("GET", APP);
  assertCanStart(app);
  const files = await fetchAssets(deps.bucket, deps.spec);
  const clone = await createSubmission(ctx.call, app);
  ctx.log(`created submission ${clone.id} (${apply ? "apply" : "dry run"})`);
  await changeAndTidyUp({ ...ctx, publishedId: app.lastPublishedApplicationSubmission?.id }, clone, files, apply);
}

export function parseArgs(argv) {
  if (argv.length === 0) return { command: "send", apply: false };
  if (argv.length === 1 && argv[0] === APPLY_FLAG) return { command: "send", apply: true };
  const [command, videoFlag, video, thumbnailFlag, thumbnail] = argv;
  if (command === "stage" && videoFlag === "--video" && thumbnailFlag === "--thumbnail" && thumbnail && argv.length === 5) return { command, video, thumbnail };
  throw new Error(`usage: partner-center-trailer.mjs [${APPLY_FLAG}] | stage --video <path> --thumbnail <path>`);
}

// Only on a runner, where the line is a command and is not shown; anywhere else it would print the secret.
function maskOnRunner(secret) {
  if (process.env.GITHUB_ACTIONS === "true") process.stdout.write(`::add-mask::${escapeAnnotation(secret)}\n`);
}

/** Aborts when the run is cancelled (the runner sends SIGINT, then SIGTERM), so the submission is still deleted. */
function cancelSignal() {
  const controller = new AbortController();
  for (const name of ["SIGINT", "SIGTERM"]) process.on(name, () => controller.abort(new Error("the run was cancelled")));
  return controller.signal;
}

async function main(argv) {
  const args = parseArgs(argv);
  const spec = readSpec();
  if (args.command === "stage") {
    return stage(await createR2Client(), spec, { video: readFileSync(args.video), thumbnail: readFileSync(args.thumbnail) }, console.log);
  }
  const bucket = await createR2Client(process.env, undefined, { readOnly: true });
  const cancel = cancelSignal();
  const sleep = (ms) => delay(ms, undefined, { signal: cancel }).catch(() => {}); // a cancelled wait just ends
  return sendTrailer(process.env, args, { fetchFn: fetch, bucket, zip: zipFiles, log: console.log, mask: maskOnRunner, sleep, cancel, spec });
}

if (isEntryPoint(import.meta.url)) {
  main(process.argv.slice(2)).catch((e) => {
    console.error(`::error::${escapeAnnotation(scrub(e.message))}`);
    process.exitCode = 1;
  });
}
