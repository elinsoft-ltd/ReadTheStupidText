// Slice 643: the store tags, worked out from the books themselves (a book's files never set one). At most one tag per book, in the order
// New, Kids' favourite, Popular. Without play counts (part A) only New can be earned.

/** Slice 643: the wire name of Kids' favourite; the app's StoreContractTests reads this line, so both sides use one spelling. */
export const KIDS_FAVOURITE = "KidsFavourite";

/** The closed set of store tags, in the order a book that qualifies for more than one takes them. */
export const STORE_TAGS = ["New", KIDS_FAVOURITE, "Popular"] as const;
export type StoreTag = (typeof STORE_TAGS)[number];

/** A book is New when it is among this many most recently added ones... */
export const NEWEST_COUNT = 3;
/** ...or was added within this many days. */
export const NEW_FOR_DAYS = 30;

const DAY_MS = 86_400_000;

export interface TagCandidate {
  readonly id: string;
  /** When the book was added: meta's `addedAt`, else its date-only `added`, else null. */
  readonly added: string | null;
}

/** When the book was added, in milliseconds; null when it names no date that can be read. */
function addedTime(book: TagCandidate): number | null {
  const time = book.added === null ? Number.NaN : Date.parse(book.added);
  return Number.isNaN(time) ? null : time;
}

/** The ids that are New: the most recently added ones and every book added lately. A book with no readable date is never New. Equal dates go by id. */
function newIds(books: readonly TagCandidate[], now: number): string[] {
  const dated = books.flatMap((book) => {
    const time = addedTime(book);
    return time === null ? [] : [{ id: book.id, time }];
  });
  dated.sort((a, b) => b.time - a.time || a.id.localeCompare(b.id));
  return dated.filter((book, rank) => rank < NEWEST_COUNT || now - book.time <= NEW_FOR_DAYS * DAY_MS).map((book) => book.id);
}

/** The tag of every book that has one, by id; `now` is in milliseconds. */
export function storeTagsOf(books: readonly TagCandidate[], now: number): Map<string, StoreTag> {
  return new Map(newIds(books, now).map((id): [string, StoreTag] => [id, "New"]));
}
