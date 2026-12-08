import { Store } from "./types.ts";
import type { Proof, StoreName } from "./types.ts";
import { isProductId } from "../products.ts";

export const PROOF_HEADER = "X-Purchase-Proof";
const MAX_TOKEN_LENGTH = 8192;
const STORES: readonly string[] = Object.values(Store);

/** Slice 408: the Windows proof's middle field names the app the Store ID key was made for: empty (the Dino reader, `windows::<key>`) or `print` (the print app, `windows:print:<key>`); anything else counts as the Dino reader. */
export const WindowsReference = { Dino: "dino", Print: "print" } as const;
export type WindowsReferenceName = (typeof WindowsReference)[keyof typeof WindowsReference];

export function windowsReferenceOf(proof: Proof): WindowsReferenceName {
  return proof.store === Store.Windows && proof.productId === WindowsReference.Print ? WindowsReference.Print : WindowsReference.Dino;
}

/** Parses `<store>:<productId>:<token>`; null for anything malformed (the caller answers 403, never asks a store). */
export function parseProof(header: string): Proof | null {
  const first = header.indexOf(":");
  const second = header.indexOf(":", first + 1);
  if (first < 1 || second < 0) return null;
  const store = header.slice(0, first);
  const productId = header.slice(first + 1, second);
  const token = header.slice(second + 1).trim();
  const storeOk = STORES.includes(store);
  const productOk = productId === "" ? store === Store.Windows : isProductId(productId);
  if (!storeOk || !productOk || token === "" || token.length > MAX_TOKEN_LENGTH) return null;
  return { store: store as StoreName, productId, token };
}
