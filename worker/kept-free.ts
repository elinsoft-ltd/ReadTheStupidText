// Slice 773 part B: the four books that were free and stay open to the phones that already hold them (owner, 2026-12-30, Decision 181).
// There are no accounts, so the Worker cannot prove the claim: the app sends `X-Kept-Free: 1` only for a book it holds a `Free` record for,
// and the Worker lets it through for exactly these ids and for the book's own files, never for the print files.
export const KEPT_FREE_HEADER = "X-Kept-Free";
/** Only this exact value counts. */
export const KEPT_FREE_VALUE = "1";

/** The Gingerbread Man, The Three Little Pigs, The Lion and the Mouse, X Marks the Treasure! (a closed list, the same in the app's `KeptFreeBooks`). */
export const KEPT_FREE_BOOK_IDS: readonly string[] = [
  "bee62232085d4c1ab50cdf574530f473",
  "966400017c494fb5b045786f53852c9e",
  "1ca50c6936cc44788b992726784e8132",
  "a02c0731b7ac475a896e9184f3575e7b",
];

/** True when the request claims the kept-free pass (exact value `1`) for a book on the closed list. */
export function claimsKeptFree(request: Request, bookId: string): boolean {
  return request.headers.get(KEPT_FREE_HEADER) === KEPT_FREE_VALUE && KEPT_FREE_BOOK_IDS.includes(bookId);
}
