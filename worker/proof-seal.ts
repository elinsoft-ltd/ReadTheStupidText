// Slice 469 item 14: the subscription proof a Sonos home links with (`<store>:<productId>:<token>`) is kept in D1 encrypted, not plain.
// AES-GCM through crypto.subtle (https://developers.cloudflare.com/workers/runtime-apis/web-crypto/: AES GCM supports encrypt, decrypt and importKey).
// The key is one Worker secret, PROOF_SEAL_SECRET_NAME: 32 random bytes as base64. Stored form: `enc1:<iv base64url>.<ciphertext base64url>`.
// A plain row (written before the secret existed) never starts with `enc1:` (a proof starts with `android:`, `ios:` or `windows:`), so it is read as it is.

export const PROOF_SEAL_SECRET_NAME = "SONOS_PROOF_KEY";
export const SEALED_PREFIX = "enc1:";
const IV_BYTES = 12;
const KEY_BYTES = 32;
const SEPARATOR = ".";

/** The Worker env a seal is built from; the secret is optional so a Worker without it keeps writing plain rows. */
export interface ProofSealEnv {
  readonly SONOS_PROOF_KEY?: string;
}

export interface ProofSeal {
  /** The stored form of a proof: encrypted. */
  seal(plain: string): Promise<string>;
  /** The proof behind a stored value: a plain row as it is, a sealed row decrypted; null when it cannot be decrypted (wrong key, damaged row), so the home has no subscription. */
  open(stored: string): Promise<string | null>;
}

const toBase64Url = (bytes: Uint8Array): string => btoa(String.fromCharCode(...bytes)).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");

function fromBase64(text: string): Uint8Array {
  const standard = text.replace(/-/g, "+").replace(/_/g, "/");
  const padded = standard + "=".repeat((4 - (standard.length % 4)) % 4);
  return Uint8Array.from(atob(padded), (character) => character.charCodeAt(0));
}

export const isSealed = (stored: string): boolean => stored.startsWith(SEALED_PREFIX);

/** The log tag and the causes a seal problem is reported with; a line names the cause only, never the key, a proof or a token. */
export const PROOF_SEAL_LOG = "[proof-seal]";
export const ProofSealProblem = {
  BadKeyLength: "key-not-32-bytes",
  BadKeyText: "key-not-base64",
  KeyUnusable: "key-import-failed",
  CannotDecrypt: "sealed-row-cannot-be-decrypted",
  NoKeyForSealedRow: "sealed-row-but-no-usable-key",
} as const;
type ProofSealProblem = (typeof ProofSealProblem)[keyof typeof ProofSealProblem];

const warnProblem = (problem: ProofSealProblem): void => console.warn(`${PROOF_SEAL_LOG} problem=${problem}`);

async function importKey(secret: string): Promise<CryptoKey | null> {
  let raw: Uint8Array;
  try {
    raw = fromBase64(secret.trim());
  } catch {
    warnProblem(ProofSealProblem.BadKeyText); // the secret is set but not base64: rows are written plain until it is fixed
    return null;
  }
  if (raw.length !== KEY_BYTES) {
    warnProblem(ProofSealProblem.BadKeyLength);
    return null;
  }
  try {
    return await crypto.subtle.importKey("raw", raw, { name: "AES-GCM" }, false, ["encrypt", "decrypt"]);
  } catch {
    warnProblem(ProofSealProblem.KeyUnusable);
    return null;
  }
}

/** A seal over the Worker secret; null when the secret is missing or not a 32-byte base64 key (rows are then written plain, and sealed rows read as "no proof"). */
export async function proofSealFor(env: ProofSealEnv): Promise<ProofSeal | null> {
  const secret = env.SONOS_PROOF_KEY;
  if (secret === undefined || secret === "") return null;
  const key = await importKey(secret);
  if (key === null) return null;
  return {
    async seal(plain) {
      const iv = crypto.getRandomValues(new Uint8Array(IV_BYTES));
      const encrypted = await crypto.subtle.encrypt({ name: "AES-GCM", iv }, key, new TextEncoder().encode(plain));
      return `${SEALED_PREFIX}${toBase64Url(iv)}${SEPARATOR}${toBase64Url(new Uint8Array(encrypted))}`;
    },
    async open(stored) {
      return isSealed(stored) ? decrypt(key, stored) : stored;
    },
  };
}

async function decrypt(key: CryptoKey, stored: string): Promise<string | null> {
  const [ivPart, bodyPart, ...extra] = stored.slice(SEALED_PREFIX.length).split(SEPARATOR);
  if (ivPart === undefined || bodyPart === undefined || extra.length > 0) return cannotDecrypt();
  try {
    const plain = await crypto.subtle.decrypt({ name: "AES-GCM", iv: fromBase64(ivPart) }, key, fromBase64(bodyPart));
    return new TextDecoder().decode(plain);
  } catch {
    return cannotDecrypt(); // another key (a rotation), or a damaged row
  }
}

/** A sealed row that does not decrypt is a home with no subscription, never a fault; the log line says why (cause only). */
function cannotDecrypt(): null {
  warnProblem(ProofSealProblem.CannotDecrypt);
  return null;
}

/** The proof of a stored column when no seal is configured: a plain row as it is, a sealed row unreadable (null, logged). */
export function openWithoutSeal(stored: string): string | null {
  if (!isSealed(stored)) return stored;
  warnProblem(ProofSealProblem.NoKeyForSealedRow);
  return null;
}

/** Reads a stored proof column through the seal (or none). */
export async function openStoredProof(seal: ProofSeal | null, stored: string | null): Promise<string | null> {
  if (stored === null) return null;
  return seal === null ? openWithoutSeal(stored) : seal.open(stored);
}

/** The value to store for a proof: sealed when a seal exists, plain otherwise. */
export async function sealForStorage(seal: ProofSeal | null, proof: string | null): Promise<string | null> {
  if (proof === null) return null;
  return seal === null ? proof : seal.seal(proof);
}
