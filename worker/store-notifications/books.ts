// Slice 458: a store names a book by its product id (`uk.sirous.dinoreader.book.<stem>`), the row by its book id. The link is the `productId` in each store book's meta.json (Slice 346).
// Read from the downloads bucket and kept in the isolate for ten minutes; a product with no match, after one refetch, is not counted (no row is better than a row for the wrong book).
import { STORY_ID_PATTERN } from "../download-keys.mjs";
import type { BookResolver } from "./types.ts";

const STORIES_PREFIX = "dinoreader/stories/";
const META_SUFFIX = "/meta.json";
const REUSE_MS = 10 * 60_000;
const LIST_LIMIT = 1000;

const cache = new WeakMap<object, { readonly at: number; readonly byProduct: ReadonlyMap<string, string> }>();
// Slice 786 B2: a book's own product, also for a book no longer listed (a refund or a renewal can come later).
const BOOK_PRODUCTS_SQL = "SELECT pb.product_id AS productId, pb.book_id AS bookId FROM product_books pb JOIN products p ON p.product_id = pb.product_id WHERE p.kind = 'book'";

/** The book id in a meta.json key (`dinoreader/stories/<id>/meta.json`), or null. */
export function bookIdOfMetaKey(key: string): string | null {
  if (!key.startsWith(STORIES_PREFIX) || !key.endsWith(META_SUFFIX)) return null;
  const id = key.slice(STORIES_PREFIX.length, key.length - META_SUFFIX.length);
  return STORY_ID_PATTERN.test(id) ? id : null;
}

async function metaKeys(bucket: R2Bucket): Promise<string[]> {
  const keys: string[] = [];
  const seen = new Set<string>();
  let cursor: string | undefined;
  for (;;) {
    const result = await bucket.list({ prefix: STORIES_PREFIX, cursor, limit: LIST_LIMIT });
    keys.push(...result.objects.map((object) => object.key).filter((key) => bookIdOfMetaKey(key) !== null));
    if (!result.truncated) return keys;
    if (!result.cursor || seen.has(result.cursor)) throw new Error("the book listing did not advance"); // a part of the folder is never returned as all of it; the caller answers with a retry
    seen.add(result.cursor);
    cursor = result.cursor;
  }
}

async function productOf(bucket: R2Bucket, key: string): Promise<[string, string] | null> {
  try {
    const object = await bucket.get(key);
    const meta = object === null ? null : ((await object.json()) as { productId?: unknown } | null);
    const id = bookIdOfMetaKey(key);
    return id !== null && meta !== null && typeof meta.productId === "string" && meta.productId !== "" ? [meta.productId, id] : null;
  } catch {
    return null; // no-fallback: one unreadable or non-JSON meta.json skips that book only; the rest of the catalogue still resolves
  }
}

async function loadProducts(bucket: R2Bucket): Promise<ReadonlyMap<string, string>> {
  const pairs = await Promise.all((await metaKeys(bucket)).map((key) => productOf(bucket, key)));
  return new Map(pairs.filter((pair): pair is [string, string] => pair !== null));
}

async function loadProductsFromTables(db: D1Database): Promise<ReadonlyMap<string, string>> {
  const { results } = await db.prepare(BOOK_PRODUCTS_SQL).all<{ productId: string; bookId: string }>();
  return new Map(results.map((row) => [row.productId, row.bookId]));
}

async function refreshed(owner: object, load: () => Promise<ReadonlyMap<string, string>>): Promise<ReadonlyMap<string, string>> {
  const byProduct = await load();
  cache.set(owner, { at: Date.now(), byProduct });
  return byProduct;
}

function resolverOver(owner: object, load: () => Promise<ReadonlyMap<string, string>>): BookResolver {
  return async (productId) => {
    const held = cache.get(owner);
    const known = held !== undefined && Date.now() - held.at < REUSE_MS ? held.byProduct.get(productId) : undefined;
    if (known !== undefined) return known;
    return (await refreshed(owner, load)).get(productId) ?? null;
  };
}

/**
 * The resolver over the downloads bucket (only where there is no database binding). A product missing from the catalogue refetches it once (a book published since the last load), so a new book's first purchase is not dropped.
 * A bucket that cannot be read rejects: the caller answers 503 and the store redelivers.
 */
export function bookResolverFor(bucket: R2Bucket): BookResolver {
  return resolverOver(bucket, () => loadProducts(bucket));
}

/** Slice 786 B2: the same rule over the tables, never listing the bucket: product to book from `product_books` and `products` (kind book), delisted books included. A database that cannot be read rejects (the store sends again). */
export function bookResolverOverTables(db: D1Database): BookResolver {
  return resolverOver(db, () => loadProductsFromTables(db));
}
