// Run: node --test "tools/dino/*.test.mjs" (Slice 511 item 1: the read-only Partner Center script).
import test from "node:test";
import assert from "node:assert/strict";

import { cleanText, escapeAnnotation, formatRows, formatTrailers, main, missingEnv, tokenRequest } from "./partner-center-read.mjs";

const ENV = { AZURE_AD_TENANT_ID: "tenant", AZURE_AD_APPLICATION_CLIENT_ID: "cid", AZURE_AD_APPLICATION_SECRET: "sec", STORE_APP_ID: "APP1" };
const json = (body) => ({ ok: true, status: 200, json: async () => body });

function fakeFetch(calls) {
  return async (url, init) => {
    calls.push({ url, method: init?.method ?? "GET", headers: init?.headers });
    if (url.includes("/oauth2/token")) return json({ access_token: "tok" });
    if (url.endsWith("/applications/APP1")) {
      return json({ pendingApplicationSubmission: { id: "11", resourceLocation: "applications/APP1/submissions/11" }, lastPublishedApplicationSubmission: { id: "10", resourceLocation: "applications/APP1/submissions/10" } });
    }
    const id = url.split("/").pop();
    return json({ id, status: id === "11" ? "Certification" : "Published" });
  };
}

test("lists the pending and last published submission with their status", async () => {
  const calls = [];
  const lines = [];
  const rows = await main(ENV, fakeFetch(calls), (l) => lines.push(l));
  assert.deepEqual(rows.map((r) => [r.kind, r.id, r.status]), [["pending", "11", "Certification"], ["lastPublished", "10", "Published"]]);
  assert.match(lines[0], /^note: apiCreated is not exposed/);
  assert.equal(lines.filter((l) => l.includes("apiCreated")).length, 1);
  assert.equal(lines[1], "pending: id=11 status=Certification");
});

test("statusDetails errors and warnings are printed, and the expected submission is reported found or not", async () => {
  const rows = [{ kind: "pending", id: "11", status: "CommitFailed", errors: ["Code1: bad thing"], warnings: ["W: careful"] }];
  const lines = formatRows(rows, "11");
  assert.ok(lines.includes("  error: Code1: bad thing"));
  assert.ok(lines.includes("  warning: W: careful"));
  assert.ok(lines.includes("expected submission 11: found"));
  assert.match(formatRows(rows, "99").at(-1), /expected submission 99: not listed by the API \(INCONCLUSIVE/);
});

test("annotation text is escaped, the submission URL is built from ids, and an unset app id names the variable", async () => {
  assert.equal(escapeAnnotation("a%b\r\n::error::x"), "a%25b%0D%0A::error::x");
  const calls = [];
  await main(ENV, fakeFetch(calls), () => {});
  assert.ok(calls.some((c) => c.url.endsWith("/my/applications/APP1/submissions/11")));
  await assert.rejects(main({ ...ENV, STORE_APP_ID: "" }, fakeFetch([]), () => {}), /DINOREADER_STORE_APP_ID/);
});

test("a failed read reports the response body (capped) but never the secret", async () => {
  const body = (text) => ({ ok: false, status: 401, text: async () => text });
  const badToken = async () => body(`{"error_description":"AADSTS7000215: Invalid client secret"}`);
  await assert.rejects(main(ENV, badToken, () => {}), (e) => /HTTP 401: .*AADSTS7000215/.test(e.message) && !e.message.includes("sec\""));
  const badGet = async (url) => (url.includes("/oauth2/") ? json({ access_token: "t" }) : body("x".repeat(5000)));
  await assert.rejects(main(ENV, badGet, () => {}), (e) => e.message.length < 600);
});

test("no method other than GET is used on the Store API (the token POST is the only exception)", async () => {
  const calls = [];
  await main(ENV, fakeFetch(calls), () => {});
  const storeCalls = calls.filter((c) => c.url.startsWith("https://manage.devcenter.microsoft.com/"));
  assert.ok(storeCalls.length >= 3);
  assert.ok(storeCalls.every((c) => c.method === "GET"));
  const others = calls.filter((c) => !storeCalls.includes(c));
  assert.deepEqual(others.map((c) => [c.method, new URL(c.url).host]), [["POST", "login.microsoftonline.com"]]);
});

test("the token request carries the client credentials and the Store resource", () => {
  const { url, init } = tokenRequest(ENV);
  assert.equal(url, "https://login.microsoftonline.com/tenant/oauth2/token");
  assert.match(init.body, /grant_type=client_credentials/);
  assert.match(init.body, /resource=https%3A%2F%2Fmanage\.devcenter\.microsoft\.com/);
});

test("missing env and failed reads are reported", async () => {
  assert.deepEqual(missingEnv({ ...ENV, STORE_APP_ID: "" }), ["STORE_APP_ID"]);
  await assert.rejects(main({ ...ENV, STORE_APP_ID: "" }, fakeFetch([]), () => {}), /missing env: STORE_APP_ID/);
  const failing = async (url) => (url.includes("/oauth2/") ? json({ access_token: "t" }) : { ok: false, status: 403, text: async () => "" });
  await assert.rejects(main(ENV, failing, () => {}), /HTTP 403/);
  assert.deepEqual(formatRows([]), ["no pending or published submission found"]);
});

// Slice 480 C1: the trailer permission and the live submission's trailers.
const TRAILER = {
  id: "T1",
  videoFileName: "Trailers\\Dino.mp4",
  videoFileId: "V1",
  trailerAssets: {
    "en-us": { title: "Dino trailer", imageList: [{ fileName: "Images\\thumb.png", id: "I1", description: "still" }] },
    "sv-se": { title: "Dino film", imageList: [] },
  },
};

async function readLines({ app = {}, live = {}, pending } = {}) {
  const lines = [];
  const fetchFn = async (url) => {
    if (url.includes("/oauth2/")) return json({ access_token: "tok" });
    if (url.endsWith("/applications/APP1")) return json({ lastPublishedApplicationSubmission: { id: "10" }, ...(pending && { pendingApplicationSubmission: { id: "11" } }), ...app });
    return json(url.endsWith("/11") ? pending : { status: "Published", ...live });
  };
  await main(ENV, fetchFn, (l) => lines.push(l));
  return lines;
}

test("the advanced listing permission is printed once as true, false or not in the answer", async () => {
  for (const [app, want] of [[{ hasAdvancedListingPermission: true }, "true"], [{ hasAdvancedListingPermission: false }, "false"], [{}, "not in the answer"], [{ hasAdvancedListingPermission: "::error::x" }, "not in the answer"]]) {
    const lines = await readLines({ app });
    assert.deepEqual(lines.filter((l) => l.includes("hasAdvancedListingPermission")), [`hasAdvancedListingPermission: ${want}`]);
  }
});

test("the live submission's trailers are printed: count, ids, and title and thumbnail per language", async () => {
  const lines = await readLines({ live: { trailers: [TRAILER] } });
  const start = lines.indexOf("  trailers: 1");
  assert.equal(lines[start - 1], "lastPublished: id=10 status=Published");
  assert.deepEqual(lines.slice(start + 1, start + 6), [
    "    trailer: id=T1 videoFileName=Trailers\\Dino.mp4 videoFileId=V1",
    "      en-us: title=Dino trailer",
    "        thumbnail: fileName=Images\\thumb.png id=I1",
    "      sv-se: title=Dino film",
    "        thumbnail: none",
  ]);
});

test("a missing or empty trailer list prints none, and a pending submission's trailers are not printed", async () => {
  for (const live of [{}, { trailers: [] }, { trailers: null }]) {
    const lines = await readLines({ live, pending: { status: "PendingCommit", trailers: [TRAILER] } });
    assert.deepEqual(lines.filter((l) => l.includes("trailer")), ["  trailers: none"]);
  }
});

test("a trailer with missing fields is still printed", () => {
  assert.deepEqual(formatTrailers([null, { id: "T2", trailerAssets: { en: null } }]), [
    "  trailers: 2",
    "    trailer: id=? videoFileName=? videoFileId=?",
    "    trailer: id=T2 videoFileName=? videoFileId=?",
    "      en: title=?",
    "        thumbnail: none",
  ]);
});

const titled = (title) => ({ baseListing: { title } });

test("the published listing titles are printed, one line per language, and a pending submission's are not", async () => {
  const listings = { "en-us": titled("Dino: Kids Books & Stories"), "zh-hans": titled("\u513f\u7ae5"), de: titled(null), fr: null };
  const lines = await readLines({ live: { listings }, pending: { status: "PendingCommit", listings: { "en-us": titled("Draft title") } } });
  const start = lines.indexOf("  listing titles:");
  assert.deepEqual(lines.slice(start + 1, start + 5), ["    en-us: Dino: Kids Books & Stories", "    zh-hans: \u513f\u7ae5", "    de: ?", "    fr: ?"]);
  assert.ok(lines.every((l) => !l.includes("Draft title")));
});

test("a published submission without listings prints none", async () => {
  for (const live of [{}, { listings: {} }, { listings: null }]) assert.ok((await readLines({ live })).includes("  listing titles: none"));
});

test("a listing title cannot run a workflow command, break a line, pass the cap or show a signed URL", async () => {
  const bad = "x\r\n::error::a ##[add-mask]b https://bin.blob.core.windows.net/x?sv=1&sig=SECRETSIG ";
  const lines = await readLines({ live: { listings: { [bad]: titled(bad + "y".repeat(5000)) } } });
  assert.ok(lines.every((l) => !/::|##\[|[\r\n]|SECRETSIG/.test(l) && l.length < 1000), lines.join("\n"));
});

test("API text cannot run a workflow command, break a line or pass the cap", async () => {
  const bad = "x\r\n::error::a ##[add-mask]b :::warning::c";
  const trailer = { id: bad, videoFileName: bad, videoFileId: bad, trailerAssets: { [bad]: { title: bad + "y".repeat(5000), imageList: [{ fileName: bad, id: bad }] } } };
  const lines = await readLines({ live: { status: bad, statusDetails: { errors: [{ code: bad, details: bad }] }, trailers: [trailer] } });
  assert.ok(lines.some((l) => l.includes("x : :error: :a ## [add-mask]b")));
  assert.ok(lines.every((l) => !/::|##\[|[\r\n]/.test(l) && l.length < 1000), lines.join("\n"));
});

test("fileUploadUrl and the query of any other URL are never printed", async () => {
  const signed = "https://productingestionbin1.blob.core.windows.net/ingestion/1?sv=2014&sig=SECRETSIG&sp=rwl";
  const lines = await readLines({ live: { fileUploadUrl: signed, statusDetails: { warnings: [{ code: "W", details: `see ${signed}` }] }, trailers: [{ ...TRAILER, videoFileName: signed }] } });
  assert.ok(lines.every((l) => !l.includes("SECRETSIG") && !l.includes("fileUploadUrl")));
  assert.equal(cleanText(signed), "https://productingestionbin1.blob.core.windows.net/ingestion/1?[removed]");
});
