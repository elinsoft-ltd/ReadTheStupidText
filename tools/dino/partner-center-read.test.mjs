// Run: node --test "tools/dino/*.test.mjs" (Slice 511 item 1: the read-only Partner Center script).
import test from "node:test";
import assert from "node:assert/strict";

import { escapeAnnotation, formatRows, main, missingEnv, tokenRequest } from "./partner-center-read.mjs";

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
