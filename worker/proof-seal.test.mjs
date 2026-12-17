// Run: node --test worker/proof-seal.test.mjs (Slice 469 item 14: the Sonos subscription proof is stored AES-GCM sealed).
import test from "node:test";
import assert from "node:assert/strict";

import { PROOF_SEAL_SECRET_NAME, SEALED_PREFIX, openStoredProof, proofSealFor, sealForStorage } from "./proof-seal.ts";

const KEY = Buffer.alloc(32, 3).toString("base64");
const OTHER_KEY = Buffer.alloc(32, 9).toString("base64");
const PROOF = "ios:uk.sirous.dinoreader.sub.monthly:txn-100001";

test("the secret name is the one the Worker env type carries", () => {
  assert.equal(PROOF_SEAL_SECRET_NAME, "SONOS_PROOF_KEY");
});

test("seal then open returns the proof; each seal uses a fresh iv and hides the token", async () => {
  const seal = await proofSealFor({ SONOS_PROOF_KEY: KEY });
  const first = await seal.seal(PROOF);
  const second = await seal.seal(PROOF);
  assert.ok(first.startsWith(SEALED_PREFIX));
  assert.notEqual(first, second);
  assert.ok(!first.includes("txn-100001"));
  assert.equal(await seal.open(first), PROOF);
});

test("a plain stored value is read as it is", async () => {
  const seal = await proofSealFor({ SONOS_PROOF_KEY: KEY });
  assert.equal(await seal.open(PROOF), PROOF);
  assert.equal(await openStoredProof(null, PROOF), PROOF);
  assert.equal(await openStoredProof(seal, null), null);
});

test("another key, a damaged value or no seal opens a sealed value as null, never a fault", async () => {
  const seal = await proofSealFor({ SONOS_PROOF_KEY: KEY });
  const other = await proofSealFor({ SONOS_PROOF_KEY: OTHER_KEY });
  const stored = await seal.seal(PROOF);
  assert.equal(await other.open(stored), null);
  // Change one full base64 character well inside the ciphertext (the last character can hold unused bits, so changing only it may decode to the same bytes); it always differs.
  const at = stored.length - 6;
  const changed = stored[at] === "A" ? "B" : "A";
  assert.equal(await seal.open(`${stored.slice(0, at)}${changed}${stored.slice(at + 1)}`), null);
  assert.equal(await seal.open(`${SEALED_PREFIX}nodot`), null);
  assert.equal(await seal.open(`${SEALED_PREFIX}a.b.c`), null);
  assert.equal(await openStoredProof(null, stored), null);
});

test("a missing, empty or malformed secret gives no seal, so rows stay plain", async () => {
  assert.equal(await proofSealFor({}), null);
  assert.equal(await proofSealFor({ SONOS_PROOF_KEY: "" }), null);
  assert.equal(await proofSealFor({ SONOS_PROOF_KEY: "not-a-key" }), null);
  assert.equal(await proofSealFor({ SONOS_PROOF_KEY: Buffer.alloc(16, 1).toString("base64") }), null);
  assert.equal(await sealForStorage(null, PROOF), PROOF);
  assert.equal(await sealForStorage(null, null), null);
});

async function warningsOf(run) {
  const lines = [];
  const original = console.warn;
  console.warn = (line) => lines.push(String(line));
  try {
    await run();
  } finally {
    console.warn = original;
  }
  return lines;
}

test("a set but unusable secret logs its cause (never the key) and still gives no seal", async () => {
  const badLength = Buffer.alloc(16, 1).toString("base64");
  const lines = await warningsOf(async () => {
    assert.equal(await proofSealFor({ SONOS_PROOF_KEY: badLength }), null);
    assert.equal(await proofSealFor({ SONOS_PROOF_KEY: "%%%not base64%%%" }), null);
  });
  assert.equal(lines.length, 2);
  assert.match(lines[0], /problem=key-not-32-bytes/);
  assert.match(lines[1], /problem=key-not-base64/);
  assert.ok(lines.every((line) => !line.includes(badLength)));
});

test("a missing secret logs nothing (rows are plain by design)", async () => {
  assert.deepEqual(await warningsOf(() => proofSealFor({})), []);
});

test("a sealed row that cannot be opened logs its cause (never the proof) and reads as null", async () => {
  const seal = await proofSealFor({ SONOS_PROOF_KEY: KEY });
  const other = await proofSealFor({ SONOS_PROOF_KEY: OTHER_KEY });
  const stored = await seal.seal(PROOF);
  const lines = await warningsOf(async () => {
    assert.equal(await other.open(stored), null);
    assert.equal(await openStoredProof(null, stored), null);
  });
  assert.equal(lines.length, 2);
  assert.match(lines[0], /problem=sealed-row-cannot-be-decrypted/);
  assert.match(lines[1], /problem=sealed-row-but-no-usable-key/);
  assert.ok(lines.every((line) => !line.includes("txn-100001") && !line.includes(stored)));
});
