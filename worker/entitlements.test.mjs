// Run: node --test worker/entitlements.test.mjs (Slice 346: paid books. Proofs, the three store checkers against recorded answers, the gate, and the story routes behind it.)
import test from "node:test";
import assert from "node:assert/strict";
import { generateKeyPairSync } from "node:crypto";

import { appleChecker, resetAppleTokenCache } from "./entitlements/apple.ts";
import { GateAnswer, MAX_CACHED, NOT_OWNED_CACHE_MS, createPaidGate, resetOwnedCache } from "./entitlements/gate.ts";
import { SUBSCRIPTION_REFUSAL_CACHE_MS, createSubscriptionSource, resetSubscriptionCache } from "./entitlements/subscription.ts";
import { googleChecker, resetGoogleTokenCache } from "./entitlements/google.ts";
import { createTestSource } from "./entitlements/purchase-test.ts";
import { microsoftChecker, ownedFromItems, resetMicrosoftTokenCache, serviceTicket } from "./entitlements/microsoft.ts";
import { base64UrlEncode } from "./entitlements/jwt.ts";
import { parseProof, windowsReferenceOf } from "./entitlements/proof.ts";
import { CANNOT_VERIFY, Verdict, checked } from "./entitlements/types.ts";
import { APP_PACKAGE_ID, SUBSCRIPTION_MONTHLY_PRODUCT, SUBSCRIPTION_PRODUCT, SUBSCRIPTION_PRODUCTS, SUBSCRIPTION_YEARLY_PRODUCT, printProductIdFor, printProductOf, productsUnlocking, unlocksBook } from "./products.ts";
import { serveObject } from "./downloads.ts";
import { handleStories, parseMeta, toListItem } from "./stories.ts";

const BOOK = "7d0e5a4e000040008000000000000001";
const FREE_BOOK = "7d0e5a4e000040008000000000000002";
const PRODUCT = `${APP_PACKAGE_ID}.book.goldilocks`;
const OTHER = `${APP_PACKAGE_ID}.book.red-riding-hood`;
const BUNDLE = `${APP_PACKAGE_ID}.bundle.classics`;

const rsa = generateKeyPairSync("rsa", { modulusLength: 2048 });
const ec = generateKeyPairSync("ec", { namedCurve: "P-256" });
const RSA_PEM = rsa.privateKey.export({ type: "pkcs8", format: "pem" });
const EC_PEM = ec.privateKey.export({ type: "pkcs8", format: "pem" });
const ENV = {
  PLAY_SERVICE_ACCOUNT_JSON: JSON.stringify({ client_email: "svc@x.iam", private_key: RSA_PEM }),
  APPLE_IAP_KEY_P8: EC_PEM,
  APPLE_IAP_KEY_ID: "KEYID",
  APPLE_IAP_ISSUER_ID: "issuer",
  MS_STORE_TENANT_ID: "tenant",
  MS_STORE_CLIENT_ID: "client",
  MS_STORE_CLIENT_SECRET: "secret",
};

const json = (body, status = 200) => new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });
const fresh = () => {
  resetGoogleTokenCache();
  resetAppleTokenCache();
  resetMicrosoftTokenCache();
  resetOwnedCache();
};

// A recorded store: each rule is [url fragment, response].
function recorded(rules) {
  const calls = [];
  const fetcher = async (url, init) => {
    calls.push({ url, init });
    const rule = rules.find(([fragment]) => url.includes(fragment));
    if (!rule) throw new Error(`unrecorded request ${url}`);
    const answer = typeof rule[1] === "function" ? rule[1](url, init) : rule[1];
    return answer instanceof Response ? answer.clone() : answer;
  };
  return { fetcher, calls };
}

const signedTransaction = (payload) => `${base64UrlEncode(Buffer.from("{}"))}.${base64UrlEncode(Buffer.from(JSON.stringify(payload)))}.sig`;

test("a proof is store, product and token; anything else is refused", () => {
  assert.deepEqual(parseProof(`android:${PRODUCT}:abc.def:ghi`), { store: "android", productId: PRODUCT, token: "abc.def:ghi" });
  assert.deepEqual(parseProof("windows::KEYKEY"), { store: "windows", productId: "", token: "KEYKEY" });
  for (const bad of ["", "android", "android:x", `android::tok`, `amazon:${PRODUCT}:tok`, `ios:${PRODUCT}:`, `ios:bad id!:tok`, `android:${PRODUCT}:${"a".repeat(9000)}`]) {
    assert.equal(parseProof(bad), null, bad);
  }
});

test("a product unlocks a list of books: a per-book product is one, a bundle row is more", () => {
  assert.deepEqual(productsUnlocking(BOOK, PRODUCT, {}), [PRODUCT, ...SUBSCRIPTION_PRODUCTS]);
  assert.deepEqual(productsUnlocking(BOOK, PRODUCT, { [BUNDLE]: [BOOK, FREE_BOOK] }), [PRODUCT, BUNDLE, ...SUBSCRIPTION_PRODUCTS]);
  assert.deepEqual(productsUnlocking(BOOK, null, {}), [...SUBSCRIPTION_PRODUCTS]);
  assert.equal(unlocksBook([SUBSCRIPTION_YEARLY_PRODUCT], BOOK, PRODUCT, {}), true); // Slice 384: a subscription product unlocks every paid book, also one with no product of its own
  assert.equal(unlocksBook([SUBSCRIPTION_MONTHLY_PRODUCT], BOOK, null, {}), true);
  assert.equal(unlocksBook([BUNDLE], BOOK, PRODUCT, { [BUNDLE]: [BOOK, FREE_BOOK] }), true);
  assert.equal(unlocksBook([BUNDLE], "ffffffffffffffffffffffffffffffff", PRODUCT, { [BUNDLE]: [BOOK] }), false);
  assert.equal(unlocksBook([OTHER], BOOK, PRODUCT, {}), false);
});

test("Google: a purchased token is owned, a cancelled or unknown one is not, an error is cannot-verify", async () => {
  fresh();
  const proof = parseProof(`android:${PRODUCT}:tok123`);
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const owned = recorded([token, ["/tokens/tok123", json({ purchaseState: 0 })]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, owned.fetcher), checked([PRODUCT]));
  const get = owned.calls.find((call) => call.url.includes("/tokens/"));
  assert.ok(get.url.includes(`/applications/${APP_PACKAGE_ID}/purchases/products/${encodeURIComponent(PRODUCT)}/`));
  assert.equal(get.init.headers.Authorization, "Bearer at");
  const cancelled = recorded([token, ["/tokens/", json({ purchaseState: 1 })]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, cancelled.fetcher), checked([]));
  const unknown = recorded([token, ["/tokens/", json({ error: {} }, 404)]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, unknown.fetcher), checked([]));
  const broken = recorded([token, ["/tokens/", json({}, 503)]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, broken.fetcher), CANNOT_VERIFY);
  const noToken = recorded([["oauth2.googleapis.com", json({}, 401)]]);
  fresh();
  assert.deepEqual(await googleChecker.check(proof, ENV, noToken.fetcher), CANNOT_VERIFY);
});

test("Apple: a transaction for this app and product is owned; revoked, other product or other app is not; sandbox is tried on 404", async () => {
  fresh();
  const proof = parseProof(`ios:${PRODUCT}:2000000123`);
  const good = signedTransaction({ bundleId: APP_PACKAGE_ID, productId: PRODUCT, environment: "Production" });
  const production = recorded([["api.storekit.apple.com", json({ signedTransactionInfo: good })]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, production.fetcher), checked([PRODUCT]));
  assert.ok(production.calls[0].url.endsWith("/inApps/v1/transactions/2000000123"));
  assert.match(production.calls[0].init.headers.Authorization, /^Bearer [\w-]+\.[\w-]+\.[\w-]+$/);
  for (const payload of [{ bundleId: APP_PACKAGE_ID, productId: PRODUCT, environment: "Production", revocationDate: 1 }, { bundleId: APP_PACKAGE_ID, productId: OTHER, environment: "Production" }, { bundleId: "other.app", productId: PRODUCT, environment: "Production" }, { bundleId: APP_PACKAGE_ID, productId: PRODUCT }]) {
    const bad = recorded([["api.storekit", json({ signedTransactionInfo: signedTransaction(payload) })]]);
    assert.deepEqual(await appleChecker.check(proof, ENV, bad.fetcher), checked([]), JSON.stringify(payload));
  }
  const down = recorded([["api.storekit", json({}, 500)]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, down.fetcher), CANNOT_VERIFY);
});

test("Apple: in production a sandbox transaction never counts and the sandbox host is not asked; a staging Worker that allows it does", async () => {
  fresh();
  const proof = parseProof(`ios:${PRODUCT}:2000000123`);
  const sandboxTransaction = signedTransaction({ bundleId: APP_PACKAGE_ID, productId: PRODUCT, environment: "Sandbox" });
  const production = recorded([["api.storekit.apple.com", json({}, 404)], ["api.storekit-sandbox.apple.com", json({ signedTransactionInfo: sandboxTransaction })]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, production.fetcher), checked([]));
  assert.equal(production.calls.some((call) => call.url.includes("sandbox")), false);
  const relabelled = recorded([["api.storekit.apple.com", json({ signedTransactionInfo: sandboxTransaction })]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, relabelled.fetcher), checked([]));
  const staging = { ...ENV, APPLE_IAP_ALLOW_SANDBOX: "true" };
  const allowed = recorded([["api.storekit.apple.com", json({}, 404)], ["api.storekit-sandbox.apple.com", json({ signedTransactionInfo: sandboxTransaction })]]);
  assert.deepEqual(await appleChecker.check(proof, staging, allowed.fetcher), checked([PRODUCT]));
});

test("Microsoft: the customer's active durable add-ons are the owned list", async () => {
  fresh();
  const proof = parseProof("windows::STOREIDKEY");
  const items = [
    { productType: "Durable", status: "Active", inAppOfferToken: PRODUCT },
    { productType: "Durable", status: "Revoked", inAppOfferToken: OTHER },
    { productType: "Application", status: "Active", inAppOfferToken: "app" },
    { productType: "Durable", status: "Active" },
  ];
  assert.deepEqual(ownedFromItems(items), [PRODUCT]);
  const store = recorded([["login.microsoftonline.com", json({ access_token: "ms" })], ["collections.mp.microsoft.com", json({ items })]]);
  assert.deepEqual(await microsoftChecker.check(proof, ENV, store.fetcher), checked([PRODUCT]));
  const query = JSON.parse(store.calls[1].init.body);
  assert.equal(query.beneficiaries[0].identityValue, "STOREIDKEY");
  assert.equal(query.beneficiaries[0].identityType, "b2b");
  const refused = recorded([["login.microsoftonline.com", json({ access_token: "ms" })], ["collections", json({}, 500)]]);
  fresh();
  assert.deepEqual(await microsoftChecker.check(proof, ENV, refused.fetcher), CANNOT_VERIFY);
});

// Slice 384: the subscription checks. A proof for a subscription product is read for its end date; expired, revoked or lapsed never counts.
const HOUR = 3_600_000;

test("Google subscription: active, cancelled-not-expired and grace count; expired state, a past expiry or another product do not", async () => {
  fresh();
  const proof = parseProof(`android:${SUBSCRIPTION_PRODUCT}:subtok`);
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const line = (productId, offset) => ({ productId, expiryTime: new Date(Date.now() + offset).toISOString() });
  const body = (state, items) => json({ subscriptionState: state, lineItems: items });
  for (const state of ["SUBSCRIPTION_STATE_ACTIVE", "SUBSCRIPTION_STATE_CANCELED", "SUBSCRIPTION_STATE_IN_GRACE_PERIOD"]) {
    const ok = recorded([token, ["/subscriptionsv2/tokens/subtok", body(state, [line(SUBSCRIPTION_PRODUCT, HOUR)])]]);
    assert.deepEqual(await googleChecker.check(proof, ENV, ok.fetcher), checked([SUBSCRIPTION_PRODUCT]), state);
    assert.ok(ok.calls.find((call) => call.url.includes("subscriptionsv2")).url.includes(`/applications/${APP_PACKAGE_ID}/purchases/subscriptionsv2/tokens/`));
  }
  for (const [state, items] of [["SUBSCRIPTION_STATE_EXPIRED", [line(SUBSCRIPTION_PRODUCT, -HOUR)]], ["SUBSCRIPTION_STATE_ON_HOLD", [line(SUBSCRIPTION_PRODUCT, HOUR)]], ["SUBSCRIPTION_STATE_PAUSED", [line(SUBSCRIPTION_PRODUCT, HOUR)]], ["SUBSCRIPTION_STATE_ACTIVE", [line(SUBSCRIPTION_PRODUCT, -HOUR)]], ["SUBSCRIPTION_STATE_ACTIVE", [line("other.sub", HOUR)]]]) {
    const no = recorded([token, ["/subscriptionsv2/", body(state, items)]]);
    assert.deepEqual(await googleChecker.check(proof, ENV, no.fetcher), checked([]), state);
  }
  const pastGrace = recorded([token, ["/subscriptionsv2/", body("SUBSCRIPTION_STATE_IN_GRACE_PERIOD", [line(SUBSCRIPTION_PRODUCT, -HOUR)])]]); // grace: Play still entitles, though expiryTime is the missed renewal date
  assert.deepEqual(await googleChecker.check(proof, ENV, pastGrace.fetcher), checked([SUBSCRIPTION_PRODUCT]));
  const graceOther = recorded([token, ["/subscriptionsv2/", body("SUBSCRIPTION_STATE_IN_GRACE_PERIOD", [line("other.sub", -HOUR)])]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, graceOther.fetcher), checked([]));
  const unknown = recorded([token, ["/subscriptionsv2/", json({}, 404)]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, unknown.fetcher), checked([]));
  const broken = recorded([token, ["/subscriptionsv2/", json({}, 503)]]);
  assert.deepEqual(await googleChecker.check(proof, ENV, broken.fetcher), CANNOT_VERIFY);
});

test("Apple subscription: the latest transaction must be active or in grace, ahead of now, unrevoked, ours and in production", async () => {
  fresh();
  const proof = parseProof(`ios:${SUBSCRIPTION_MONTHLY_PRODUCT}:2000000777`);
  const tx = (extra) => signedTransaction({ bundleId: APP_PACKAGE_ID, productId: SUBSCRIPTION_MONTHLY_PRODUCT, environment: "Production", expiresDate: Date.now() + HOUR, ...extra });
  const status = (code, extra) => json({ data: [{ subscriptionGroupIdentifier: "g", lastTransactions: [{ status: code, signedTransactionInfo: tx(extra) }] }] });
  for (const code of [1, 4]) {
    const ok = recorded([["api.storekit.apple.com", status(code)]]);
    assert.deepEqual(await appleChecker.check(proof, ENV, ok.fetcher), checked([SUBSCRIPTION_MONTHLY_PRODUCT]), String(code));
    assert.ok(ok.calls[0].url.endsWith("/inApps/v1/subscriptions/2000000777"));
  }
  const grace = recorded([["api.storekit.apple.com", status(4, { expiresDate: Date.now() - HOUR })]]); // billing grace: the transaction's own end is already past, Apple's status still says paid
  assert.deepEqual(await appleChecker.check(proof, ENV, grace.fetcher), checked([SUBSCRIPTION_MONTHLY_PRODUCT]));
  const graceRevoked = recorded([["api.storekit.apple.com", status(4, { expiresDate: Date.now() - HOUR, revocationDate: 1 })]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, graceRevoked.fetcher), checked([]));
  for (const [code, extra] of [[2, {}], [3, {}], [5, {}], [1, { expiresDate: Date.now() - HOUR }], [1, { revocationDate: 1 }], [1, { environment: "Sandbox" }], [1, { bundleId: "other.app" }], [1, { productId: PRODUCT }], [1, { expiresDate: undefined }]]) {
    const no = recorded([["api.storekit.apple.com", status(code, extra)]]);
    assert.deepEqual(await appleChecker.check(proof, ENV, no.fetcher), checked([]), JSON.stringify([code, extra]));
  }
  const none = recorded([["api.storekit.apple.com", json({}, 404)]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, none.fetcher), checked([]));
  const down = recorded([["api.storekit.apple.com", json({}, 500)]]);
  assert.deepEqual(await appleChecker.check(proof, ENV, down.fetcher), CANNOT_VERIFY);
  const staging = { ...ENV, APPLE_IAP_ALLOW_SANDBOX: "true" };
  const sandbox = recorded([["api.storekit.apple.com", json({}, 404)], ["api.storekit-sandbox.apple.com", status(1, { environment: "Sandbox" })]]);
  assert.deepEqual(await appleChecker.check(proof, staging, sandbox.fetcher), checked([SUBSCRIPTION_MONTHLY_PRODUCT]));
});

test("Microsoft subscription: an add-on whose end date has passed is not owned, even while its status reads Active", () => {
  const now = Date.parse("2026-11-15T12:00:00Z");
  const items = [
    { productType: "Durable", status: "Active", inAppOfferToken: SUBSCRIPTION_YEARLY_PRODUCT, endDate: "2026-12-15T12:00:00Z" },
    { productType: "Durable", status: "Active", inAppOfferToken: SUBSCRIPTION_MONTHLY_PRODUCT, endDate: "2026-11-14T12:00:00Z" },
    { productType: "Durable", status: "Active", inAppOfferToken: PRODUCT, endDate: "9999-12-31T00:00:00Z" },
    { productType: "Durable", status: "Active", inAppOfferToken: OTHER },
  ];
  assert.deepEqual(ownedFromItems(items, now), [SUBSCRIPTION_YEARLY_PRODUCT, PRODUCT, OTHER]);
});

test("Microsoft: the ticket handed to the app and the token that queries are two audiences, cached apart (check7 #1)", async () => {
  fresh();
  const proof = parseProof("windows::STOREIDKEY");
  const store = recorded([["login.microsoftonline.com", (_url, init) => json({ access_token: `tok-${new URLSearchParams(init.body).get("resource")}` })], ["collections.mp.microsoft.com", json({ items: [] })]]);
  const ticket = await serviceTicket(ENV, store.fetcher);
  assert.equal(ticket, "tok-https://onestore.microsoft.com/b2b/keys/create/collections");
  await microsoftChecker.check(proof, ENV, store.fetcher);
  const query = store.calls.find((call) => call.url.includes("collections.mp"));
  assert.equal(query.init.headers.Authorization, "Bearer tok-https://onestore.microsoft.com");
  await serviceTicket(ENV, store.fetcher);
  assert.equal(store.calls.filter((call) => call.url.includes("login.microsoftonline")).length, 2); // one token per audience, each reused
});

test("Microsoft: a rotated client secret under the same client id does not reuse the cached token (check8 #8)", async () => {
  fresh();
  const store = recorded([["login.microsoftonline.com", (_url, init) => json({ access_token: `tok-${new URLSearchParams(init.body).get("client_secret")}` })]]);
  assert.equal(await serviceTicket(ENV, store.fetcher), "tok-secret");
  assert.equal(await serviceTicket({ ...ENV, MS_STORE_CLIENT_SECRET: "rotated" }, store.fetcher), "tok-rotated");
  assert.equal(await serviceTicket({ ...ENV, MS_STORE_CLIENT_SECRET: "rotated" }, store.fetcher), "tok-rotated");
  assert.equal(store.calls.length, 2);
});

test("missing store secrets are cannot-verify for every store, never owned, and ask nobody", async () => {
  fresh();
  const never = recorded([]);
  for (const text of [`android:${PRODUCT}:t`, `ios:${PRODUCT}:t`, "windows::t"]) {
    const proof = parseProof(text);
    const checker = { android: googleChecker, ios: appleChecker, windows: microsoftChecker }[proof.store];
    assert.equal((await checker.check(proof, {}, never.fetcher)).verdict, Verdict.CannotVerify, text);
  }
  assert.equal(never.calls.length, 0);
});

function gateWith({ enabled = true, owned, env = ENV, verdict } = {}) {
  const calls = { checks: 0, enabled: 0 };
  const checker = { async check(proof) { calls.checks += 1; return verdict ?? checked(owned ?? [proof.productId]); } };
  const checkers = { android: checker, ios: checker, windows: checker };
  const gate = createPaidGate({ enabled: async () => { calls.enabled += 1; return enabled; }, env, fetcher: async () => json({}), checkers });
  return { gate, calls };
}

test("gate: switch off means no proof is needed and no store is asked", async () => {
  fresh();
  const { gate, calls } = gateWith({ enabled: false });
  assert.equal(await gate(null, { id: BOOK, productId: PRODUCT }), GateAnswer.Off);
  assert.equal(calls.checks, 0);
});

test("gate: a switch that cannot be read counts as off", async () => {
  fresh();
  const gate = createPaidGate({ enabled: async () => { throw new Error("r2"); }, env: ENV, fetcher: async () => json({}) });
  assert.equal(await gate(null, { id: BOOK, productId: PRODUCT }), GateAnswer.Off);
});

test("gate: no proof, a malformed proof, another book's product and a store that cannot answer", async () => {
  fresh();
  const book = { id: BOOK, productId: PRODUCT };
  assert.equal(await gateWith().gate(null, book), GateAnswer.NoProof);
  assert.equal(await gateWith().gate("  ", book), GateAnswer.NoProof);
  assert.equal(await gateWith().gate("garbage", book), GateAnswer.BadProof);
  assert.equal(await gateWith({ owned: [OTHER] }).gate(`android:${OTHER}:t`, book), GateAnswer.BadProof);
  assert.equal(await gateWith({ verdict: CANNOT_VERIFY }).gate(`android:${PRODUCT}:t`, book), GateAnswer.CannotVerify);
  assert.equal(await gateWith({ owned: [PRODUCT] }).gate(`android:${PRODUCT}:t`, book), GateAnswer.Allowed);
});

test("gate: a subscription proof opens any paid book, bought or not; nothing owned (an expired one) does not", async () => {
  fresh();
  const book = { id: BOOK, productId: PRODUCT };
  assert.equal(await gateWith({ owned: [SUBSCRIPTION_PRODUCT] }).gate(`android:${SUBSCRIPTION_PRODUCT}:t`, book), GateAnswer.Allowed);
  assert.equal(await gateWith({ owned: [SUBSCRIPTION_YEARLY_PRODUCT] }).gate(`ios:${SUBSCRIPTION_YEARLY_PRODUCT}:t`, { id: BOOK, productId: null }), GateAnswer.Allowed);
  assert.equal(await gateWith({ owned: [] }).gate(`android:${SUBSCRIPTION_PRODUCT}:expired`, book), GateAnswer.BadProof);
  assert.equal(await gateWith({ owned: [SUBSCRIPTION_MONTHLY_PRODUCT] }).gate("windows::KEY", book), GateAnswer.Allowed);
});

// Captures console.warn lines while `run` runs.
async function warnings(run) {
  const lines = [];
  const original = console.warn;
  console.warn = (...args) => lines.push(args.join(" "));
  try {
    await run();
  } finally {
    console.warn = original;
  }
  return lines;
}

const SECRET_MARKERS = ["STOREIDKEY", "secret", "Bearer", "ms-token", "customer-123", "1.2.3.4", "AADSTS7000215"];
const assertNothingSecret = (lines) => {
  const text = lines.join("\n");
  for (const marker of SECRET_MARKERS) assert.ok(!text.includes(marker), `log leaked ${marker}: ${text}`);
};

test("Microsoft logs: a 400 and a 500 log their codes, a 200 logs the active items, and the answers are unchanged", async () => {
  fresh();
  const proof = parseProof("windows::STOREIDKEY");
  const refusal = (status) => json({ code: "BadRequest", message: "customer-123 is bad", innererror: { code: "InvalidBeneficiary", message: "customer-123" } }, status);
  const bad = recorded([["login.microsoftonline.com", json({ access_token: "ms-token" })], ["collections", refusal(400)]]);
  let answer;
  let lines = await warnings(async () => { answer = await microsoftChecker.check(proof, ENV, bad.fetcher); });
  assert.deepEqual(answer, checked([]));
  assert.ok(lines.some((line) => line.includes("status=400") && line.includes("code=BadRequest") && line.includes("innererror=InvalidBeneficiary")));
  assertNothingSecret(lines);
  fresh();
  const down = recorded([["login.microsoftonline.com", json({ access_token: "ms-token" })], ["collections", refusal(503)]]);
  lines = await warnings(async () => { answer = await microsoftChecker.check(proof, ENV, down.fetcher); });
  assert.deepEqual(answer, CANNOT_VERIFY);
  assert.ok(lines.some((line) => line.includes("status=503")));
  fresh();
  const items = [{ productType: "Durable", status: "Active", inAppOfferToken: PRODUCT, customerId: "customer-123" }, { productType: "Durable", status: "Revoked", inAppOfferToken: OTHER }];
  const good = recorded([["login.microsoftonline.com", json({ access_token: "ms-token" })], ["collections", json({ items })]]);
  lines = await warnings(async () => { answer = await microsoftChecker.check(proof, ENV, good.fetcher); });
  assert.deepEqual(answer, checked([PRODUCT]));
  assert.ok(lines.some((line) => line.includes("items=2") && line.includes(`Durable/Active/${PRODUCT}`) && !line.includes(OTHER)));
  assertNothingSecret(lines);
});

test("Microsoft logs: a failed token mint logs status and error only, a throw logs its name only", async () => {
  fresh();
  const proof = parseProof("windows::STOREIDKEY");
  const denied = recorded([["login.microsoftonline.com", json({ error: "invalid_client", error_description: "AADSTS7000215 secret client tenant 1.2.3.4" }, 401)]]);
  let answer;
  let lines = await warnings(async () => { answer = await microsoftChecker.check(proof, ENV, denied.fetcher); });
  assert.deepEqual(answer, CANNOT_VERIFY);
  assert.ok(lines.some((line) => line.includes("status=401") && line.includes("error=invalid_client")));
  assertNothingSecret(lines);
  fresh();
  lines = await warnings(async () => { answer = await microsoftChecker.check(proof, ENV, async () => { throw new Error("connect secret 1.2.3.4"); }); });
  assert.deepEqual(answer, CANNOT_VERIFY);
  assert.ok(lines.some((line) => line.includes("check threw Error")));
  assertNothingSecret(lines);
  fresh();
  lines = await warnings(async () => { assert.equal(await serviceTicket(ENV, async () => { throw new Error("secret"); }), null); });
  assert.ok(lines.some((line) => line.includes("ticket mint threw Error")));
  assertNothingSecret(lines);
});

test("gate logs: one line per real store check, naming store and product, never the proof; no line for Off, no/bad proof, cache hits or the limiter", async () => {
  fresh();
  const book = { id: BOOK, productId: PRODUCT };
  const answers = [];
  const lines = await warnings(async () => {
    answers.push(await gateWith().gate(null, book));
    answers.push(await gateWith().gate("garbage", book));
    answers.push(await gateWith({ owned: [OTHER] }).gate(`windows:${OTHER}:STOREIDKEY`, book));
    answers.push(await gateWith({ verdict: CANNOT_VERIFY }).gate(`android:${PRODUCT}:STOREIDKEY2`, book));
    answers.push(await gateWith().gate(`ios:${PRODUCT}:STOREIDKEY3`, book, "1.2.3.4"));
  });
  assert.deepEqual(answers, [GateAnswer.NoProof, GateAnswer.BadProof, GateAnswer.BadProof, GateAnswer.CannotVerify, GateAnswer.Allowed]);
  assert.deepEqual(lines.map((line) => line.split(" ").slice(0, 3).join(" ")), [
    "paid-gate answer=bad-proof store=windows", "paid-gate answer=cannot-verify store=android", "paid-gate answer=allowed store=ios",
  ]);
  assert.ok(lines.every((line) => line.endsWith(`product=${PRODUCT}`)));
  assert.ok(!lines.join("\n").includes("STOREIDKEY") && !lines.join("\n").includes("1.2.3.4"));
  assert.deepEqual(await warnings(async () => { await gateWith({ enabled: false }).gate(null, book); }), []);
  const same = gateWith();
  const burst = await warnings(async () => { for (let i = 0; i < 4; i += 1) await same.gate(`ios:${PRODUCT}:STOREIDKEY4`, book); });
  assert.equal(burst.length, 1, "a cached answer is not logged again");
  const limited = createPaidGate({ enabled: async () => true, env: ENV, fetcher: async () => json({}), limit: async () => false, checkers: { android: { check: async () => checked([]) }, ios: { check: async () => checked([]) }, windows: { check: async () => checked([]) } } });
  assert.deepEqual(await warnings(async () => { assert.equal(await limited(`ios:${PRODUCT}:STOREIDKEY5`, book, "k"), GateAnswer.RateLimited); }), []);
});

const msRefusal = (status, inner) => json({ code: "Unauthorized", message: "no", ...(inner === undefined ? {} : { innererror: { code: inner } }) }, status);

async function askMicrosoft(collections) {
  fresh();
  let mints = 0;
  let queries = 0;
  const gate = recorded([
    ["login.microsoftonline.com", () => json({ access_token: `ms-token-${++mints}` })],
    ["collections", () => collections(++queries)],
  ]);
  let answer;
  await warnings(async () => { answer = await microsoftChecker.check(parseProof("windows::made-up-1"), ENV, gate.fetcher); });
  return { answer, mints, queries };
}

test("Microsoft: a 401 AuthenticationTokenInvalid is retried once with a fresh token; a second one is an invalid key (Slice 634)", async () => {
  const stale = await askMicrosoft((n) => (n === 1 ? msRefusal(401, "AuthenticationTokenInvalid") : json({ items: [] })));
  assert.deepEqual(stale, { answer: checked([]), mints: 2, queries: 2 });
  const owned = await askMicrosoft((n) => (n === 1 ? msRefusal(401, "AuthenticationTokenInvalid") : json({ items: [{ productType: "Durable", status: "Active", inAppOfferToken: PRODUCT }] })));
  assert.deepEqual(owned.answer, checked([PRODUCT]));
  assert.equal(owned.mints, 2);
  const invalid = await askMicrosoft(() => msRefusal(401, "AuthenticationTokenInvalid"));
  assert.deepEqual(invalid, { answer: checked([]), mints: 2, queries: 2 });
});

test("Microsoft: a 401 with no or another innererror cannot be verified; a 400 is not owned", async () => {
  for (const inner of [undefined, "SomethingElse"]) {
    assert.deepEqual(await askMicrosoft(() => msRefusal(401, inner)), { answer: CANNOT_VERIFY, mints: 1, queries: 1 });
  }
  assert.deepEqual(await askMicrosoft(() => msRefusal(400)), { answer: checked([]), mints: 1, queries: 1 });
});

test("Microsoft logs: id-like codes and foreign offer tokens are redacted", async () => {
  fresh();
  const proof = parseProof("windows::STOREIDKEY");
  const guid = "3f2504e0-4f89-11d3-9a0c-0305e82c3301";
  const refusal = json({ code: guid, innererror: { code: "deadbeefcafebabe0123" } }, 400);
  const bad = recorded([["login.microsoftonline.com", json({ access_token: "ms-token" })], ["collections", refusal]]);
  let lines = await warnings(async () => { await microsoftChecker.check(proof, ENV, bad.fetcher); });
  assert.ok(lines.some((line) => line.includes("code=redacted") && line.includes("innererror=redacted")));
  assert.ok(!lines.join("\n").includes(guid));
  fresh();
  const denied = recorded([["login.microsoftonline.com", json({ error: guid }, 401)]]);
  lines = await warnings(async () => { await microsoftChecker.check(proof, ENV, denied.fetcher); });
  assert.ok(lines.some((line) => line.includes("error=redacted")));
  fresh();
  const items = [{ productType: "Durable", status: "Active", inAppOfferToken: PRODUCT }, { productType: "Durable", status: "Active", inAppOfferToken: "com.other.app.product" }, { productType: "Durable", status: "Active", inAppOfferToken: guid }];
  const good = recorded([["login.microsoftonline.com", json({ access_token: "ms-token" })], ["collections", json({ items })]]);
  lines = await warnings(async () => { await microsoftChecker.check(proof, ENV, good.fetcher); });
  const line = lines.find((entry) => entry.includes("items=3"));
  assert.ok(line.includes(`Durable/Active/${PRODUCT}`) && line.includes("Durable/Active/other,Durable/Active/other"));
  assert.ok(!line.includes("com.other.app") && !line.includes(guid));
});

test("gate: a good answer is remembered per proof for a request burst", async () => {
  fresh();
  const { gate, calls } = gateWith();
  const book = { id: BOOK, productId: PRODUCT };
  await gate(`android:${PRODUCT}:burst`, book);
  await gate(`android:${PRODUCT}:burst`, book);
  assert.equal(calls.checks, 1);
  await gate(`android:${PRODUCT}:other`, book);
  assert.equal(calls.checks, 2);
});

test("gate: an 'owns nothing' answer is remembered briefly, so a repeated bad proof asks the store once", async (t) => {
  fresh();
  const { gate, calls } = gateWith({ owned: [] });
  const book = { id: BOOK, productId: PRODUCT };
  assert.equal(await gate(`android:${PRODUCT}:nope`, book), GateAnswer.BadProof);
  assert.equal(await gate(`android:${PRODUCT}:nope`, book), GateAnswer.BadProof);
  assert.equal(calls.checks, 1);
  t.mock.timers.enable({ apis: ["Date"], now: Date.now() + NOT_OWNED_CACHE_MS + 1 });
  assert.equal(await gate(`android:${PRODUCT}:nope`, book), GateAnswer.BadProof);
  assert.equal(calls.checks, 2);
});

test("gate: the cache stays bounded", async () => {
  fresh();
  const { gate, calls } = gateWith({ owned: [] });
  const book = { id: BOOK, productId: PRODUCT };
  for (let index = 0; index < MAX_CACHED + 5; index += 1) await gate(`android:${PRODUCT}:t${index}`, book);
  await gate(`android:${PRODUCT}:t0`, book); // evicted, so asked again
  assert.equal(calls.checks, MAX_CACHED + 6);
});

test("gate: a bundle product unlocks every book on its list", async () => {
  fresh();
  const { gate } = gateWith({ owned: [BUNDLE] });
  // BUNDLES is empty in this build, so the product is checked through unlocksBook directly; the gate path with a real row is the same call.
  assert.equal(unlocksBook([BUNDLE], BOOK, PRODUCT, { [BUNDLE]: [BOOK, FREE_BOOK] }), true);
  assert.equal(await gate(`android:${BUNDLE}:t`, { id: BOOK, productId: PRODUCT }), GateAnswer.BadProof);
});

// The story routes behind the gate.
const FOLDER = (id) => `dinoreader/stories/${id}/`;
function storeBucket() {
  const metas = {
    [BOOK]: { schemaVersion: 1, title: "Goldilocks", language: "en", version: 1, access: "paid", productId: PRODUCT, audio: { en: { version: 1, bytes: 3, listenSeconds: 5 } } },
    [FREE_BOOK]: { schemaVersion: 1, title: "Lion", language: "en", version: 1, access: "free", productId: `${APP_PACKAGE_ID}.book.lion` },
  };
  const objects = new Map();
  for (const [id, meta] of Object.entries(metas)) {
    objects.set(`${FOLDER(id)}meta.json`, Buffer.from(JSON.stringify(meta)));
    objects.set(`${FOLDER(id)}story-v1.dino`, Buffer.from("pkg"));
    objects.set(`${FOLDER(id)}cover.jpg`, Buffer.from("jpg"));
    objects.set(`${FOLDER(id)}audio-en-v1.zip`, Buffer.from("zip"));
    objects.set(`${FOLDER(id)}listen-en-v1.m4a`, Buffer.from("m4a"));
  }
  return {
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { const body = objects.get(key); return body ? { size: body.length, httpEtag: '"e"' } : null; },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"e"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}

const callStories = (path, gate, headers = {}) =>
  handleStories(new Request(`https://x.test${path}`, { headers }), { DOWNLOADS: storeBucket() }, "", serveObject, gate);
const PAID_FILES = [`/api/stories/${BOOK}/download?v=1`, `/api/stories/${BOOK}/audio/en?v=1`, `/api/stories/${BOOK}/listen/en?v=1`];

test("routes: with the switch off every file is free and needs no proof", async () => {
  fresh();
  const { gate } = gateWith({ enabled: false });
  for (const path of PAID_FILES) assert.equal((await callStories(path, gate)).status, 200, path);
});

// Off or unreadable: exactly origin/main's answer and cache header, the same as with no gate at all.
const MAIN_CACHE = { [PAID_FILES[0]]: "public, max-age=86400", [PAID_FILES[1]]: "public, max-age=86400", [PAID_FILES[2]]: "public, max-age=86400" };
const unreadable = () => createPaidGate({ enabled: async () => { throw new Error("r2"); }, env: ENV, fetcher: async () => json({}) });

test("routes: switch off or unreadable, paid books' files answer byte for byte as without a gate (no 503, no no-store)", async () => {
  fresh();
  for (const gate of [gateWith({ enabled: false }).gate, unreadable()]) {
    for (const path of [...PAID_FILES, `/api/stories/${BOOK}/download`]) {
      const plain = await callStories(path, undefined);
      const gated = await callStories(path, gate);
      assert.equal(gated.status, plain.status, path);
      assert.equal(gated.headers.get("Cache-Control"), plain.headers.get("Cache-Control"), path);
      assert.deepEqual(Buffer.from(await gated.arrayBuffer()), Buffer.from(await plain.arrayBuffer()), path);
    }
    assert.equal((await callStories(PAID_FILES[0], gate)).headers.get("Cache-Control"), MAIN_CACHE[PAID_FILES[0]]);
  }
});

test("routes: a paid book's package, audio pack and listening track are 402 without proof, 403 with a bad one, 200 with a good one", async () => {
  fresh();
  const { gate } = gateWith();
  for (const path of PAID_FILES) {
    assert.equal((await callStories(path, gate)).status, 402, path);
    assert.equal((await callStories(path, gate, { "X-Purchase-Proof": "nonsense" })).status, 403, path);
    assert.equal((await callStories(path, gate, { "X-Purchase-Proof": `android:${OTHER}:t` })).status, 403, path);
  }
  fresh();
  for (const path of PAID_FILES) {
    const response = await callStories(path, gateWith().gate, { "X-Purchase-Proof": `android:${PRODUCT}:t` });
    assert.equal(response.status, 200, path);
  }
});

test("routes: a free book, the cover and the list never need proof, and the list says what is paid", async () => {
  fresh();
  const { gate } = gateWith();
  assert.equal((await callStories(`/api/stories/${FREE_BOOK}/download?v=1`, gate)).status, 200);
  assert.equal((await callStories(`/api/stories/${BOOK}/cover?v=1`, gate)).status, 200);
  const list = await (await callStories("/api/stories", gate)).json();
  const paid = list.stories.find((story) => story.id === BOOK);
  const free = list.stories.find((story) => story.id === FREE_BOOK);
  assert.equal(paid.access, "paid");
  assert.equal(paid.productId, PRODUCT);
  assert.deepEqual(paid.unlockedBy, [PRODUCT, ...SUBSCRIPTION_PRODUCTS]);
  assert.equal(free.access, "free");
  assert.deepEqual(free.unlockedBy, []);
});

test("a meta without access is free (an old listing stays open), a wrong value is paid, a bad product id is dropped", () => {
  assert.equal(parseMeta({ schemaVersion: 1, title: "t", language: "en" }).access, "free");
  assert.equal(parseMeta({ schemaVersion: 1, title: "t", language: "en", access: null }).access, "free");
  assert.equal(parseMeta({ schemaVersion: 1, title: "t", language: "en", access: "paid" }).access, "paid");
  assert.equal(parseMeta({ schemaVersion: 1, title: "t", language: "en", access: "FREE" }).access, "paid");
  assert.equal(parseMeta({ schemaVersion: 1, title: "t", language: "en", access: "free" }).access, "free");
  assert.equal(parseMeta({ schemaVersion: 1, title: "t", language: "en", productId: "no spaces!" }).productId, null);
  const item = toListItem({ id: BOOK, meta: parseMeta({ schemaVersion: 1, title: "t", language: "en", access: "free" }), version: 1, hasCover: false }, "");
  assert.equal(item.access, "free");
});

test("routes: a paid book's files are private, no-store; a free book's keep their unchanged public rule", async () => {
  fresh();
  const proof = { "X-Purchase-Proof": `android:${PRODUCT}:t` };
  for (const path of PAID_FILES) {
    const response = await callStories(path, gateWith().gate, proof);
    assert.equal(response.headers.get("Cache-Control"), "private, no-store", path);
  }
  const free = await callStories(`/api/stories/${FREE_BOOK}/download?v=1`, gateWith().gate);
  assert.equal(free.headers.get("Cache-Control"), "public, max-age=86400"); // the unchanged rule for a versioned free file
  const unversioned = await callStories(`/api/stories/${BOOK}/download`, gateWith().gate, proof);
  assert.equal(unversioned.headers.get("Cache-Control"), "private, no-store");
});

test("gate: a client over its limit never reaches a store and is never owned; cached proofs do not count", async () => {
  fresh();
  const asked = [];
  const checker = { async check(proof) { asked.push(proof.token); return checked([proof.productId]); } };
  const checkers = { android: checker, ios: checker, windows: checker };
  let allowed = 1;
  const limit = async () => { allowed -= 1; return allowed >= 0; };
  const gate = createPaidGate({ enabled: async () => true, env: ENV, fetcher: async () => json({}), checkers, limit });
  const book = { id: BOOK, productId: PRODUCT };
  assert.equal(await gate(`android:${PRODUCT}:one`, book, "1.2.3.4"), GateAnswer.Allowed);
  assert.equal(await gate(`android:${PRODUCT}:one`, book, "1.2.3.4"), GateAnswer.Allowed); // remembered: no store call, no limit used
  assert.equal(await gate(`android:${PRODUCT}:two`, book, "1.2.3.4"), GateAnswer.RateLimited);
  assert.deepEqual(asked, ["one"]);
  const response = await callStories(PAID_FILES[0], gate, { "X-Purchase-Proof": `android:${PRODUCT}:three`, "CF-Connecting-IP": "1.2.3.4" });
  assert.equal(response.status, 429);
  assert.equal(await response.text(), ""); // Slice 357: status only
});

test("routes: the Windows ticket is served only when a ticket source has one, never cached, and 429 over the limit", async () => {
  const call = (ticket) => handleStories(new Request("https://x.test/api/stories/windows-ticket", { headers: { "CF-Connecting-IP": "1.2.3.4" } }), { DOWNLOADS: storeBucket() }, "", serveObject, undefined, ticket);
  const served = await call(async () => ({ ticket: "entra-token" }));
  assert.equal(served.status, 200);
  assert.equal(served.headers.get("Cache-Control"), "no-cache");
  assert.deepEqual(await served.json(), { ticket: "entra-token" });
  assert.equal((await call(async () => ({ none: true }))).status, 404);
  assert.equal((await call(async () => ({ limited: true }))).status, 429);
  assert.equal((await call(async () => { throw new Error("microsoft down"); })).status, 404);
  assert.equal((await call(undefined)).status, 404);
  let key = "";
  await call(async (clientKey) => { key = clientKey; return { none: true }; });
  assert.equal(key, "1.2.3.4");
});

// Slice 384 (finding 2): the subscription's state and end date for the app.
const subscriptionSource = (overrides = {}) =>
  createSubscriptionSource({ enabled: async () => true, env: ENV, fetcher: overrides.fetcher ?? (async () => json({}, 500)), limit: overrides.limit });
const askSubscription = (source, header, headers = {}) =>
  handleStories(new Request("https://x.test/api/stories/subscription", { headers: { ...(header ? { "X-Purchase-Proof": header } : {}), "CF-Connecting-IP": "1.2.3.4", ...headers } }), { DOWNLOADS: storeBucket() }, "", serveObject, undefined, undefined, source);

test("Google subscription status: active, grace and expired carry their end date; an unknown token is expired with none", async () => {
  fresh();
  const end = new Date(Date.now() + HOUR).toISOString();
  const past = new Date(Date.now() - HOUR).toISOString();
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const proof = parseProof(`android:${SUBSCRIPTION_PRODUCT}:subtok`);
  const line = (expiryTime) => ({ productId: SUBSCRIPTION_PRODUCT, expiryTime });
  for (const [state, expiry, want, renewal] of [["SUBSCRIPTION_STATE_ACTIVE", end, "active", { autoRenew: true }], ["SUBSCRIPTION_STATE_CANCELED", end, "active", { autoRenew: false }], ["SUBSCRIPTION_STATE_IN_GRACE_PERIOD", end, "grace", {}], ["SUBSCRIPTION_STATE_EXPIRED", past, "expired", {}]]) {
    const store = recorded([token, ["/subscriptionsv2/", json({ subscriptionState: state, lineItems: [line(expiry)] })]]);
    const result = await googleChecker.subscription(proof, ENV, store.fetcher);
    assert.deepEqual(result, { verdict: Verdict.Checked, status: { state: want, expiresAt: expiry, ...renewal } }, state);
  }
  const graceStore = recorded([token, ["/subscriptionsv2/", json({ subscriptionState: "SUBSCRIPTION_STATE_IN_GRACE_PERIOD", lineItems: [line(past)] })]]);
  const graceResult = await googleChecker.subscription(proof, ENV, graceStore.fetcher); // grace with a past expiryTime: still grace, ending no earlier than now
  assert.equal(graceResult.status.state, "grace");
  assert.ok(Date.parse(graceResult.status.expiresAt) > Date.now() - 60_000);
  for (const noExpiry of [{ productId: SUBSCRIPTION_PRODUCT }, { productId: SUBSCRIPTION_PRODUCT, expiryTime: "not a date" }]) {
    const missing = recorded([token, ["/subscriptionsv2/", json({ subscriptionState: "SUBSCRIPTION_STATE_IN_GRACE_PERIOD", lineItems: [noExpiry] })]]);
    assert.deepEqual(await googleChecker.check(proof, ENV, recorded([token, ["/subscriptionsv2/", json({ subscriptionState: "SUBSCRIPTION_STATE_IN_GRACE_PERIOD", lineItems: [noExpiry] })]]).fetcher), checked([SUBSCRIPTION_PRODUCT])); // the gate serves it ...
    const missingResult = await googleChecker.subscription(proof, ENV, missing.fetcher); // ... so the status route says grace, not expired
    assert.equal(missingResult.status.state, "grace");
    assert.ok(Date.parse(missingResult.status.expiresAt) > Date.now() - 60_000);
  }
  const gone = recorded([token, ["/subscriptionsv2/", json({}, 410)]]);
  assert.deepEqual((await googleChecker.subscription(proof, ENV, gone.fetcher)).status, { state: "expired", expiresAt: null }); // only a 410 says expired
  for (const code of [400, 404, 503]) {
    const unsure = recorded([token, ["/subscriptionsv2/", json({}, code)]]);
    assert.equal((await googleChecker.subscription(proof, ENV, unsure.fetcher)).verdict, Verdict.CannotVerify, String(code)); // not yet propagated, a bad token, a store outage: the app keeps its record
  }
});

test("Apple subscription status: grace ends at the renewal info's grace date, a revoked one is revoked, the best of several plans wins", async () => {
  fresh();
  const proof = parseProof(`ios:${SUBSCRIPTION_MONTHLY_PRODUCT}:2000000777`);
  const tx = (extra) => signedTransaction({ bundleId: APP_PACKAGE_ID, productId: SUBSCRIPTION_MONTHLY_PRODUCT, environment: "Production", expiresDate: Date.now() + HOUR, ...extra });
  const body = (...lasts) => json({ data: [{ subscriptionGroupIdentifier: "g", lastTransactions: lasts }] });
  const ask = async (...lasts) => (await appleChecker.subscription(proof, ENV, recorded([["api.storekit.apple.com", body(...lasts)]]).fetcher)).status;
  const activeEnd = Date.now() + HOUR;
  assert.deepEqual(await ask({ status: 1, signedTransactionInfo: tx({ expiresDate: activeEnd }) }), { state: "active", expiresAt: new Date(activeEnd).toISOString(), trial: false });
  const graceEnd = Date.now() + 2 * HOUR;
  assert.deepEqual(await ask({ status: 4, signedTransactionInfo: tx({ expiresDate: Date.now() - HOUR }), signedRenewalInfo: signedTransaction({ gracePeriodExpiresDate: graceEnd }) }), { state: "grace", expiresAt: new Date(graceEnd).toISOString() });
  for (const renewal of [{}, { signedRenewalInfo: "garbage" }, { signedRenewalInfo: signedTransaction({}) }]) { // no renewal info, undecodable, or no gracePeriodExpiresDate: grace counts from now, not the past expiresDate
    const lapsed = await ask({ status: 4, signedTransactionInfo: tx({ expiresDate: Date.now() - 5 * 24 * HOUR }), ...renewal });
    assert.equal(lapsed.state, "grace");
    assert.ok(Date.parse(lapsed.expiresAt) > Date.now() - 60_000);
  }
  for (const badGrace of ["not a number", Date.now() - 3 * HOUR]) { // a non-numeric or already-past grace date: still grace, ending no earlier than now
    const odd = await ask({ status: 4, signedTransactionInfo: tx({ expiresDate: Date.now() - 5 * 24 * HOUR }), signedRenewalInfo: signedTransaction({ gracePeriodExpiresDate: badGrace }) });
    assert.equal(odd.state, "grace");
    assert.ok(Date.parse(odd.expiresAt) > Date.now() - 60_000);
  }
  assert.equal((await ask({ status: 5, signedTransactionInfo: tx({}) })).state, "revoked");
  assert.equal((await ask({ status: 1, signedTransactionInfo: tx({ revocationDate: 1 }) })).state, "revoked");
  assert.equal((await ask({ status: 2, signedTransactionInfo: tx({ expiresDate: Date.now() - HOUR }) })).state, "expired");
  assert.equal((await ask({ status: 1, signedTransactionInfo: tx({ expiresDate: Date.now() - HOUR }) })).state, "expired"); // a status the transaction contradicts is not paid
  assert.equal((await ask({ status: 2, signedTransactionInfo: tx({ expiresDate: Date.now() - HOUR }) }, { status: 1, signedTransactionInfo: tx({ expiresDate: activeEnd }) })).state, "active");
  assert.deepEqual(await ask({ status: 1, signedTransactionInfo: tx({ bundleId: "other.app" }) }), { state: "expired", expiresAt: null });
  for (const code of [400, 404, 500]) {
    assert.equal((await appleChecker.subscription(proof, ENV, recorded([["api.storekit.apple.com", json({}, code)]]).fetcher)).verdict, Verdict.CannotVerify, String(code)); // only the status values say expired
  }
});

// Slice 777 part B: the two flags the trial reminder needs, each left out when the store did not say.
const flagsOf = ({ trial, autoRenew }) => ({ trial, autoRenew });

test("Google subscription flags: trial from the line item's phase, autoRenew from the state, nothing when Play did not say", async () => {
  fresh();
  const expiryTime = new Date(Date.now() + HOUR).toISOString();
  const proof = parseProof(`android:${SUBSCRIPTION_PRODUCT}:subtok`);
  const ask = async (subscriptionState, offerPhase, others = []) => {
    const body = json({ subscriptionState, lineItems: [...others, { productId: SUBSCRIPTION_PRODUCT, expiryTime, ...(offerPhase === undefined ? {} : { offerPhase }) }] });
    return (await googleChecker.subscription(proof, ENV, recorded([["oauth2.googleapis.com", json({ access_token: "at" })], ["/subscriptionsv2/", body]]).fetcher)).status;
  };
  const trialPhase = { freeTrial: {}, basePrice: null, introductoryPrice: null }; // Play's own sample writes the unset phases as null
  assert.deepEqual(flagsOf(await ask("SUBSCRIPTION_STATE_ACTIVE", { freeTrial: {} })), { trial: true, autoRenew: true });
  assert.deepEqual(flagsOf(await ask("SUBSCRIPTION_STATE_ACTIVE", trialPhase)), { trial: true, autoRenew: true });
  assert.deepEqual(flagsOf(await ask("SUBSCRIPTION_STATE_CANCELED", { freeTrial: {} })), { trial: true, autoRenew: false });
  for (const paid of [{ basePrice: {} }, { introductoryPrice: {} }, { prorationPeriod: {} }, { freeTrial: null, basePrice: {} }]) {
    assert.deepEqual(flagsOf(await ask("SUBSCRIPTION_STATE_ACTIVE", paid)), { trial: false, autoRenew: true }, JSON.stringify(paid));
  }
  for (const unsaid of [undefined, null, {}, { freeTrial: null }, "freeTrial", []]) {
    assert.equal("trial" in (await ask("SUBSCRIPTION_STATE_ACTIVE", unsaid)), false, JSON.stringify(unsaid));
  }
  assert.equal((await ask("SUBSCRIPTION_STATE_ACTIVE", { basePrice: {} }, [{ productId: "other.sub", expiryTime, offerPhase: { freeTrial: {} } }])).trial, false); // another product's trial is not ours
  for (const state of ["SUBSCRIPTION_STATE_IN_GRACE_PERIOD", "SUBSCRIPTION_STATE_ON_HOLD", "SUBSCRIPTION_STATE_EXPIRED"]) {
    assert.deepEqual(Object.keys(await ask(state, { freeTrial: {} })).sort(), ["expiresAt", "state"], state); // the flags describe a running plan only
  }
});

test("Apple subscription flags: trial from the verified transaction, autoRenew from the renewal info", async () => {
  fresh();
  const proof = parseProof(`ios:${SUBSCRIPTION_MONTHLY_PRODUCT}:2000000777`);
  const ask = async (transaction, renewal) => {
    const signedTransactionInfo = signedTransaction({ bundleId: APP_PACKAGE_ID, productId: SUBSCRIPTION_MONTHLY_PRODUCT, environment: "Production", expiresDate: Date.now() + HOUR, ...transaction });
    const last = { status: 1, signedTransactionInfo, ...(renewal === undefined ? {} : { signedRenewalInfo: signedTransaction(renewal) }) };
    return (await appleChecker.subscription(proof, ENV, recorded([["api.storekit.apple.com", json({ data: [{ subscriptionGroupIdentifier: "g", lastTransactions: [last] }] })]]).fetcher)).status;
  };
  const trial = { offerType: 1, offerDiscountType: "FREE_TRIAL" };
  assert.deepEqual(flagsOf(await ask(trial, { autoRenewStatus: 1 })), { trial: true, autoRenew: true });
  assert.deepEqual(flagsOf(await ask(trial, { autoRenewStatus: 0 })), { trial: true, autoRenew: false });
  for (const paid of [{}, { offerType: 1, offerDiscountType: "PAY_UP_FRONT" }, { offerType: 3, offerDiscountType: "FREE_TRIAL" }]) {
    assert.deepEqual(flagsOf(await ask(paid, { autoRenewStatus: 1 })), { trial: false, autoRenew: true }, JSON.stringify(paid));
  }
  for (const unsaid of [undefined, {}, { autoRenewStatus: "1" }, { autoRenewStatus: 7 }]) {
    assert.equal("autoRenew" in (await ask(trial, unsaid)), false, JSON.stringify(unsaid));
  }
  assert.deepEqual(Object.keys(await ask({ ...trial, expiresDate: Date.now() - HOUR }, { autoRenewStatus: 1 })).sort(), ["expiresAt", "state"]);
});

test("subscription route: carries the trial and renewal flags, also from its short cache, and no id", async () => {
  fresh();
  resetSubscriptionCache();
  const expiresAt = new Date(Date.now() + HOUR).toISOString();
  const body = json({ subscriptionState: "SUBSCRIPTION_STATE_CANCELED", latestOrderId: "GPA.1", lineItems: [{ productId: SUBSCRIPTION_PRODUCT, expiryTime: expiresAt, offerPhase: { freeTrial: {} } }] });
  const store = recorded([["oauth2.googleapis.com", json({ access_token: "at" })], ["/subscriptionsv2/", body]]);
  const source = subscriptionSource({ fetcher: store.fetcher });
  for (const read of ["first", "cached"]) {
    const answer = await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:subtok`);
    assert.deepEqual(await answer.json(), { state: "active", expiresAt, trial: true, autoRenew: false }, read);
  }
  assert.equal(store.calls.filter((call) => call.url.includes("subscriptionsv2")).length, 1);
});

test("subscription route: 200 with state and end date, never cached; same error codes as the paid gate", async () => {
  fresh();
  resetSubscriptionCache();
  const end = new Date(Date.now() + HOUR).toISOString();
  const fetcher = recorded([["oauth2.googleapis.com", json({ access_token: "at" })], ["/subscriptionsv2/", json({ subscriptionState: "SUBSCRIPTION_STATE_ACTIVE", lineItems: [{ productId: SUBSCRIPTION_PRODUCT, expiryTime: end }] })]]).fetcher;
  const source = subscriptionSource({ fetcher });
  const good = await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:subtok`);
  assert.equal(good.status, 200);
  assert.equal(good.headers.get("Cache-Control"), "no-cache");
  assert.deepEqual(await good.json(), { state: "active", expiresAt: end, autoRenew: true });
  assert.equal((await askSubscription(source, null)).status, 402);
  assert.equal((await askSubscription(source, "garbage")).status, 403);
  assert.equal((await askSubscription(source, `android:${PRODUCT}:tok`)).status, 403); // a book's proof is not a subscription's
  assert.equal((await askSubscription(source, "windows::tok")).status, 403); // Windows keeps its local end date
  assert.equal((await askSubscription(undefined, `android:${SUBSCRIPTION_PRODUCT}:tok`)).status, 404);
  const off = createSubscriptionSource({ enabled: async () => false, env: ENV, fetcher: async () => json({}) });
  assert.equal((await askSubscription(off, `android:${SUBSCRIPTION_PRODUCT}:tok`)).status, 404);
});

test("subscription route: a store that cannot be asked is 503 with no body; the limiter answers 429 and a cached proof skips it", async () => {
  fresh();
  resetSubscriptionCache();
  const down = subscriptionSource({ fetcher: recorded([["oauth2.googleapis.com", json({ access_token: "at" })], ["/subscriptionsv2/", json({}, 503)]]).fetcher });
  const unavailable = await askSubscription(down, `android:${SUBSCRIPTION_PRODUCT}:down`);
  assert.equal(unavailable.status, 503);
  assert.equal(await unavailable.text(), "");
  const fetcher = recorded([["oauth2.googleapis.com", json({ access_token: "at" })], ["/subscriptionsv2/", json({}, 410)]]).fetcher;
  let allowed = 1;
  const source = subscriptionSource({ fetcher, limit: async () => { allowed -= 1; return allowed >= 0; } });
  assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:one`)).status, 200);
  assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:one`)).status, 200); // remembered: no store call, no limit used
  assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:two`)).status, 429);
});

test("subscription route: a cannot-verify answer is remembered briefly (so retries spend no limiter slot or store call); a rate-limited one never is", async () => {
  fresh();
  resetSubscriptionCache();
  const store = recorded([["oauth2.googleapis.com", json({ access_token: "at" })], ["/subscriptionsv2/", json({}, 503)]]);
  let slots = 0;
  const source = subscriptionSource({ fetcher: store.fetcher, limit: async () => { slots += 1; return slots <= 2; } });
  for (let i = 0; i < 3; i += 1) assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:out`)).status, 503);
  assert.equal(slots, 1);
  assert.equal(store.calls.filter((call) => call.url.includes("subscriptionsv2")).length, 1);
  const real = Date.now;
  try {
    Date.now = () => real() + SUBSCRIPTION_REFUSAL_CACHE_MS + 1;
    assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:out`)).status, 503); // asked again after the time
    assert.equal(slots, 2);
    assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:out`)).status, 503); // cached again
    Date.now = () => real() + 2 * SUBSCRIPTION_REFUSAL_CACHE_MS + 2;
    assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:out`)).status, 429); // limit spent
    assert.equal((await askSubscription(source, `android:${SUBSCRIPTION_PRODUCT}:out`)).status, 429);
    assert.equal(slots, 4); // a 429 is never cached: each call asked the limiter
  } finally {
    Date.now = real;
  }
});

test("subscription route: HEAD answers without a store lookup or a limiter slot; a check that throws is 503 and logged by name", async () => {
  fresh();
  resetSubscriptionCache();
  let asked = 0;
  const counting = async () => { asked += 1; return { kind: "status" }; };
  const head = await handleStories(new Request("https://x.test/api/stories/subscription", { method: "HEAD", headers: { "X-Purchase-Proof": `android:${SUBSCRIPTION_PRODUCT}:tok` } }), { DOWNLOADS: storeBucket() }, "", serveObject, undefined, undefined, counting);
  assert.equal(head.status, 200);
  assert.equal(asked, 0);
  const warnings = [];
  const warn = console.warn;
  console.warn = (line) => warnings.push(String(line));
  try {
    const broken = await askSubscription(async () => { throw new TypeError("secret detail"); }, `android:${SUBSCRIPTION_PRODUCT}:tok`);
    assert.equal(broken.status, 503);
  } finally {
    console.warn = warn;
  }
  assert.deepEqual(warnings, ["subscription check threw TypeError"]);
});

// Slice 502: a Play test purchase (license tester) is told apart from a real one.
test("Google: a subscription with a testPurchase object is a test, a null or absent one is real", async () => {
  fresh();
  const proof = parseProof(`android:${SUBSCRIPTION_PRODUCT}:subtok`);
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const line = { productId: SUBSCRIPTION_PRODUCT, expiryTime: new Date(Date.now() + HOUR).toISOString() };
  const body = (extra) => json({ subscriptionState: "SUBSCRIPTION_STATE_ACTIVE", lineItems: [line], ...extra });
  assert.equal((await googleChecker.subscription(proof, ENV, recorded([token, ["/subscriptionsv2/", body({ testPurchase: {} })]]).fetcher)).status.test, true);
  assert.equal((await googleChecker.check(proof, ENV, recorded([token, ["/subscriptionsv2/", body({ testPurchase: {} })]]).fetcher)).test, true);
  assert.equal((await googleChecker.subscription(proof, ENV, recorded([token, ["/subscriptionsv2/", body({ testPurchase: null })]]).fetcher)).status.test, undefined);
  assert.equal((await googleChecker.subscription(proof, ENV, recorded([token, ["/subscriptionsv2/", body({})]]).fetcher)).status.test, undefined);
});

test("Google: a one-time product with purchaseType 0 is a test, any other purchase is real", async () => {
  fresh();
  const proof = parseProof(`android:${PRODUCT}:tok123`);
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const answer = (extra) => googleChecker.check(proof, ENV, recorded([token, ["/tokens/tok123", json({ purchaseState: 0, ...extra })]]).fetcher);
  assert.deepEqual(await answer({ purchaseType: 0 }), { ...checked([PRODUCT]), test: true });
  assert.deepEqual(await answer({ purchaseType: 1 }), checked([PRODUCT]));
  assert.deepEqual(await answer({}), checked([PRODUCT]));
});

const testSource = (overrides = {}) =>
  createTestSource({ enabled: overrides.enabled ?? (async () => true), env: ENV, fetcher: overrides.fetcher ?? (async () => json({}, 500)), limit: overrides.limit });
const askTest = (source, header) =>
  handleStories(new Request("https://x.test/api/stories/purchase-test", { headers: { ...(header ? { "X-Purchase-Proof": header } : {}), "CF-Connecting-IP": "1.2.3.4" } }), { DOWNLOADS: storeBucket() }, "", serveObject, undefined, undefined, undefined, undefined, source);

test("the purchase-test route answers { test } for a plan and for a book, and refuses what it cannot check", async () => {
  fresh();
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const plan = recorded([token, ["/subscriptionsv2/", json({ subscriptionState: "SUBSCRIPTION_STATE_ACTIVE", lineItems: [{ productId: SUBSCRIPTION_PRODUCT, expiryTime: new Date(Date.now() + HOUR).toISOString() }], testPurchase: {} })]]);
  const planResponse = await askTest(testSource({ fetcher: plan.fetcher }), `android:${SUBSCRIPTION_PRODUCT}:subtok`);
  assert.equal(planResponse.status, 200);
  assert.deepEqual(await planResponse.json(), { test: true });
  fresh();
  const book = recorded([token, ["/tokens/", json({ purchaseState: 0, purchaseType: 0 })]]);
  assert.deepEqual(await (await askTest(testSource({ fetcher: book.fetcher }), `android:${PRODUCT}:tok`)).json(), { test: true });
  fresh();
  const real = recorded([token, ["/tokens/", json({ purchaseState: 0 })]]);
  assert.deepEqual(await (await askTest(testSource({ fetcher: real.fetcher }), `android:${PRODUCT}:tok`)).json(), { test: false });
  assert.equal((await askTest(testSource({ enabled: async () => false }), `android:${PRODUCT}:tok`)).status, 404);
  assert.equal((await askTest(testSource(), undefined)).status, 402);
  assert.equal((await askTest(testSource(), `ios:${PRODUCT}:tok`)).status, 403);
  assert.equal((await askTest(testSource(), "garbage")).status, 403);
  assert.equal((await askTest(testSource({ limit: async () => false }), `android:${PRODUCT}:tok`)).status, 429);
  fresh();
  assert.equal((await askTest(testSource({ fetcher: recorded([token, ["/tokens/", json({}, 503)]]).fetcher }), `android:${PRODUCT}:tok`)).status, 503);
  assert.equal((await askTest(undefined, `android:${PRODUCT}:tok`)).status, 404);
});

test("the purchase-test route: HEAD is 404 with the switch off, 200 with it on, and never asks a store or spends a limiter slot", async () => {
  let fetched = 0;
  let limited = 0;
  const counting = { fetcher: async () => { fetched += 1; return json({}, 500); }, limit: async () => { limited += 1; return true; } };
  const head = (source) => handleStories(new Request("https://x.test/api/stories/purchase-test", { method: "HEAD" }), { DOWNLOADS: storeBucket() }, "", serveObject, undefined, undefined, undefined, undefined, source);
  assert.equal((await head(testSource({ ...counting, enabled: async () => false }))).status, 404);
  assert.equal((await head(testSource(counting))).status, 200);
  assert.equal(fetched + limited, 0);
});

test("the purchase-test route never answers test:false for a token Play says does not exist", async () => {
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  fresh();
  const bookGone = recorded([token, ["/tokens/", json({}, 404)]]);
  assert.equal((await askTest(testSource({ fetcher: bookGone.fetcher }), `android:${PRODUCT}:tok`)).status, 503, "a book token Play does not know is unknown");
  fresh();
  const planGone = recorded([token, ["/subscriptionsv2/", json({}, 410)]]);
  assert.equal((await askTest(testSource({ fetcher: planGone.fetcher }), `android:${SUBSCRIPTION_PRODUCT}:tok`)).status, 503, "a plan token Play does not know is unknown");
});

test("the subscription route carries test: true only for a Play test purchase", async () => {
  fresh();
  resetSubscriptionCache();
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const line = { productId: SUBSCRIPTION_PRODUCT, expiryTime: new Date(Date.now() + HOUR).toISOString() };
  const store = recorded([token, ["/subscriptionsv2/", json({ subscriptionState: "SUBSCRIPTION_STATE_ACTIVE", lineItems: [line], testPurchase: {} })]]);
  const body = await (await askSubscription(subscriptionSource({ fetcher: store.fetcher }), `android:${SUBSCRIPTION_PRODUCT}:testtok`)).json();
  assert.equal(body.test, true);
});

// Slice 408: the print app's own products, print-access, the print ticket reference.
const PRINT_PRODUCT = printProductIdFor("goldilocks");
const PRINT_BOOK = "7d0e5a4e000040008000000000000003";

function printBucket(access = "paid") {
  const folder = `dinoreader/stories/${PRINT_BOOK}/`;
  const meta = { schemaVersion: 1, title: "Goldilocks", language: "en", version: 1, access, productId: access === "paid" ? PRODUCT : undefined };
  const objects = new Map([[`${folder}meta.json`, Buffer.from(JSON.stringify(meta))], [`${folder}story-v1.dino`, Buffer.from("pkg")]]);
  return {
    async list({ prefix }) { return { objects: [...objects.keys()].filter((key) => key.startsWith(prefix)).map((key) => ({ key })), truncated: false }; },
    async head(key) { const body = objects.get(key); return body ? { size: body.length, httpEtag: '"e"' } : null; },
    async get(key) {
      const body = objects.get(key);
      return body ? { size: body.length, httpEtag: '"e"', body: new Response(body).body, json: async () => JSON.parse(body.toString()) } : null;
    },
  };
}

const callBook = (path, gate, proof, bucket = printBucket()) => handleStories(new Request(`https://x.test/api/stories/${PRINT_BOOK}/${path}`, { headers: proof ? { "X-Purchase-Proof": proof } : {} }), { DOWNLOADS: bucket }, "", serveObject, gate);

test("print products: one per paid book, hyphens as underscores, derived from the reading product", () => {
  assert.equal(PRINT_PRODUCT, "uk.sirous.printthedamnbook.print.goldilocks");
  assert.equal(printProductIdFor("red-riding-hood"), "uk.sirous.printthedamnbook.print.red_riding_hood");
  assert.equal(printProductOf(`${APP_PACKAGE_ID}.book.red_riding_hood`), "uk.sirous.printthedamnbook.print.red_riding_hood");
  assert.equal(printProductOf(null), null);
  assert.equal(printProductOf("uk.other.book.x"), null);
});

test("print family: only the book's print product unlocks it; reading, bundle and subscription products do not", () => {
  const bundles = { [BUNDLE]: [BOOK] };
  assert.deepEqual(productsUnlocking(BOOK, PRODUCT, bundles, "print"), [PRINT_PRODUCT]);
  assert.deepEqual(productsUnlocking(BOOK, null, bundles, "print"), []);
  assert.equal(unlocksBook([PRINT_PRODUCT], BOOK, PRODUCT, bundles, "print"), true);
  for (const refused of [PRODUCT, BUNDLE, SUBSCRIPTION_PRODUCT, SUBSCRIPTION_YEARLY_PRODUCT, printProductIdFor("red-riding-hood")]) assert.equal(unlocksBook([refused], BOOK, PRODUCT, bundles, "print"), false, refused);
  assert.equal(unlocksBook([PRINT_PRODUCT], BOOK, PRODUCT, bundles), true); // the download accepts the print product too
  assert.equal(unlocksBook([PRODUCT], BOOK, PRODUCT, bundles), true); // and still the reading product
  assert.ok(!productsUnlocking(BOOK, PRODUCT, bundles).includes(PRINT_PRODUCT)); // unlockedBy never lists it
});

test("print-access: a print product opens it and the download; the other families are 403", async () => {
  fresh();
  const owns = (products) => gateWith({ owned: products }).gate;
  assert.equal((await callBook("print-access", owns([PRINT_PRODUCT]), `windows:print:KEY`)).status, 200);
  assert.equal((await callBook("download?v=1", owns([PRINT_PRODUCT]), `windows:print:KEY`)).status, 200);
  for (const [index, other] of [PRODUCT, BUNDLE, SUBSCRIPTION_MONTHLY_PRODUCT, SUBSCRIPTION_PRODUCT].entries()) {
    fresh();
    const response = await callBook("print-access", owns([other]), `windows:print:KEY${index}`);
    assert.equal(response.status, 403, other);
    assert.equal(await response.text(), "");
  }
});

test("print-access: a free book and the switch off are 200; no proof 402, 429 and a store that cannot answer 503 as on download", async () => {
  fresh();
  assert.equal((await callBook("print-access", gateWith().gate, undefined, printBucket("free"))).status, 200); // free: no store asked
  assert.equal((await callBook("print-access", gateWith({ enabled: false }).gate, undefined)).status, 200);
  assert.equal((await callBook("print-access", gateWith().gate, undefined)).status, 402);
  assert.equal((await callBook("print-access", gateWith({ verdict: CANNOT_VERIFY }).gate, "windows:print:K")).status, 503);
  const limited = createPaidGate({ enabled: async () => true, env: ENV, fetcher: async () => json({}), limit: async () => false, checkers: { android: { check: async () => checked([]) }, ios: { check: async () => checked([]) }, windows: { check: async () => checked([]) } } });
  assert.equal((await callBook("print-access", limited, "windows:print:LIM")).status, 429);
  assert.equal((await callBook("print-access/extra", gateWith().gate, undefined)).status, 404);
});

test("the list carries printProductId on a paid book only, outside unlockedBy", () => {
  const paid = toListItem({ id: BOOK, meta: parseMeta({ schemaVersion: 1, title: "t", language: "en", access: "paid", productId: `${APP_PACKAGE_ID}.book.goldilocks` }), version: 1, hasCover: false }, "");
  assert.equal(paid.printProductId, PRINT_PRODUCT);
  assert.ok(!paid.unlockedBy.includes(PRINT_PRODUCT));
  const free = toListItem({ id: BOOK, meta: parseMeta({ schemaVersion: 1, title: "t", language: "en", access: "free" }), version: 1, hasCover: false }, "");
  assert.equal(free.printProductId, null);
});

test("windows-ticket: ?app=print asks for the print reference; missing or another value is dino", async () => {
  const seen = [];
  const source = async (_key, reference) => { seen.push(reference); return { ticket: "t" }; };
  for (const query of ["?app=print", "", "?app=dino", "?app=other"]) await handleStories(new Request(`https://x.test/api/stories/windows-ticket${query}`), { DOWNLOADS: printBucket() }, "", serveObject, undefined, source);
  assert.deepEqual(seen, ["print", "dino", "dino", "dino"]);
});

test("Microsoft: both proof forms parse, and the collections query and ticket carry the reference", async () => {
  fresh();
  assert.deepEqual(parseProof("windows:print:KEYKEY"), { store: "windows", productId: "print", token: "KEYKEY" });
  assert.equal(windowsReferenceOf(parseProof("windows:print:K")), "print");
  assert.equal(windowsReferenceOf(parseProof("windows::K")), "dino"); // an old proof stays dino
  assert.equal(windowsReferenceOf(parseProof(`windows:${OTHER}:K`)), "dino");
  const store = recorded([["login.microsoftonline.com", (_url, init) => json({ access_token: `tok-${new URLSearchParams(init.body).get("client_id")}` })], ["collections.mp.microsoft.com", json({ items: [{ productType: "Durable", status: "Active", inAppOfferToken: PRINT_PRODUCT }] })]]);
  for (const text of ["windows:print:K1", "windows::K2"]) {
    const result = await microsoftChecker.check(parseProof(text), ENV, store.fetcher);
    assert.deepEqual(result.owned, [PRINT_PRODUCT]);
  }
  const references = store.calls.filter((call) => call.url.includes("collections.mp")).map((call) => JSON.parse(call.init.body).beneficiaries[0].localTicketReference);
  assert.deepEqual(references, ["print", "dino"]);
  // the print app's own Entra keys are used for the print reference only when all three are set
  fresh();
  const own = { ...ENV, MS_STORE_PRINT_TENANT_ID: "pt", MS_STORE_PRINT_CLIENT_ID: "print-client", MS_STORE_PRINT_CLIENT_SECRET: "ps" };
  assert.equal(await serviceTicket(own, store.fetcher, "print"), "tok-print-client");
  assert.equal(await serviceTicket(own, store.fetcher), "tok-client");
  assert.equal(await serviceTicket(ENV, store.fetcher, "print"), "tok-client");
});

test("Slice 603: a Google check that cannot ask logs the failed step, never the key, token or proof", async () => {
  const proof = parseProof(`android:${PRODUCT}:tok123`);
  const token = ["oauth2.googleapis.com", json({ access_token: "at" })];
  const warnings = [];
  const original = console.warn;
  console.warn = (...args) => warnings.push(args.join(" "));
  const stepOf = async (env, fetcher, subscription = false) => {
    fresh();
    warnings.length = 0;
    const result = await (subscription ? googleChecker.subscription(proof, env, fetcher) : googleChecker.check(proof, env, fetcher));
    assert.equal(result.verdict, Verdict.CannotVerify);
    assert.equal(warnings.length, 1);
    return warnings[0];
  };
  try {
    const never = recorded([]).fetcher;
    assert.match(await stepOf({}, never), /\(no service account\)/);
    assert.match(await stepOf({ PLAY_SERVICE_ACCOUNT_JSON: "D:/secrets/readthestupidtext/key.json" }, never), /\(service account not JSON\)/);
    assert.match(await stepOf({ PLAY_SERVICE_ACCOUNT_JSON: "{}" }, never, true), /\(service account not JSON\)/);
    assert.match(await stepOf(ENV, recorded([["oauth2.googleapis.com", json({}, 401)]]).fetcher), /\(token refused 401\)/);
    assert.match(await stepOf(ENV, recorded([["oauth2.googleapis.com", json({})]]).fetcher), /\(token reply without access_token\)/);
    assert.match(await stepOf(ENV, recorded([token, ["/tokens/", json({}, 503)]]).fetcher), /\(purchases api 503\)/);
    assert.match(await stepOf(ENV, recorded([token, ["/subscriptionsv2/", json({}, 500)]]).fetcher, true), /\(purchases api 500\)/);
    const throwing = async () => { throw new TypeError("boom tok123 at"); };
    const threw = await stepOf(ENV, throwing);
    assert.match(threw, /\(threw TypeError\)/);
    for (const secret of ["tok123", "BEGIN", "svc@x.iam", "boom"]) assert.ok(!threw.includes(secret), secret);
  } finally {
    console.warn = original;
  }
});
