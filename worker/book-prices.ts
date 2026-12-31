// Slice 786 part E: the prices of the paid books per store and country. The daily job (.github/scripts/book-prices.mjs) reads the stores and posts here;
// the Worker only checks and stores. GET ?store=<store> answers the product ids and that store's stored rows; POST writes one store and one product.
// Same key header as the book update (BOOK_SYNC_TOKEN). A POST with any wrong field answers 400 and writes nothing; a row is never deleted.

import { keyMatches, SYNC_KEY_HEADER } from "./book-sync.ts";
import type { BookSyncEnv } from "./book-sync.ts";

export const BOOK_PRICES_PATH = "/api/stories/prices";
const HTTP_BAD_REQUEST = 400;
const HTTP_UNAUTHORIZED = 401;
const HTTP_METHOD_NOT_ALLOWED = 405;
const HTTP_CONFLICT = 409;
const HTTP_TOO_LARGE = 413;
const HTTP_FAILED = 500;
const HTTP_UNAVAILABLE = 503;
const MAX_BODY_CHARS = 1_000_000;
const MAX_ROWS = 5000;
const MAX_MICROS = 1_000_000_000_000;
const STORES = ["apple", "google", "microsoft"] as const;
const PRICE_TYPES = ["normal", "offer"] as const;
const COUNTRY = /^[A-Z]{2}$/;
const CURRENCY = /^[A-Z]{3}$/;
const WHEN = /^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}:\d{2}(\.\d+)?Z)?$/;
const MAX_PRODUCT_ID_CHARS = 200;

interface PriceRow {
  readonly country_code: string;
  readonly price_type: string;
  readonly valid_from: string;
  readonly valid_to: string | null;
  readonly amount_micros: number;
}
interface CountryRow {
  readonly country_code: string;
  readonly currency_code: string;
}
interface PricePost {
  readonly store: string;
  readonly product_id: string;
  readonly countries: readonly CountryRow[];
  readonly prices: readonly PriceRow[];
}

const json = (body: unknown, status = 200): Response =>
  new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json", "Cache-Control": "no-store" } });
const bad = (reason: string): Response => json({ error: reason }, HTTP_BAD_REQUEST);
const isObject = (value: unknown): value is Record<string, unknown> => typeof value === "object" && value !== null && !Array.isArray(value);
const isStore = (value: unknown): value is string => typeof value === "string" && (STORES as readonly string[]).includes(value);

function priceRowProblem(row: unknown, countries: ReadonlySet<string>): string | null {
  if (!isObject(row)) return "a price row is not an object";
  const { country_code: country, price_type: type, valid_from: from, valid_to: to, amount_micros: amount } = row;
  if (typeof country !== "string" || !countries.has(country)) return "a price row has a country the post does not list";
  if (typeof type !== "string" || !(PRICE_TYPES as readonly string[]).includes(type)) return "a price row has a wrong price_type";
  if (typeof from !== "string" || !WHEN.test(from)) return "a price row has a wrong valid_from";
  if (to !== null && (typeof to !== "string" || !WHEN.test(to) || to < from)) return "a price row has a wrong valid_to";
  if (typeof amount !== "number" || !Number.isInteger(amount) || amount < 0 || amount > MAX_MICROS) return "a price row has a wrong amount_micros";
  return null;
}

function countryProblem(row: unknown): string | null {
  if (!isObject(row) || typeof row["country_code"] !== "string" || !COUNTRY.test(row["country_code"])) return "a country code is not two capital letters";
  if (typeof row["currency_code"] !== "string" || !CURRENCY.test(row["currency_code"])) return "a currency code is not three capital letters";
  return null;
}

/** The post as a typed value, or the first problem found as text. Checks every field before anything is written. */
export function parsePricePost(body: unknown): PricePost | string {
  if (!isObject(body)) return "the body is not an object";
  if (!isStore(body["store"])) return "store is not apple, google or microsoft";
  const product = body["product_id"];
  if (typeof product !== "string" || product === "" || product.length > MAX_PRODUCT_ID_CHARS) return "product_id is missing";
  const { countries, prices } = body;
  if (!Array.isArray(countries) || !Array.isArray(prices)) return "countries and prices must be lists";
  if (prices.length > MAX_ROWS || countries.length > MAX_ROWS) return "too many rows";
  const seen = new Map<string, string>();
  for (const row of countries) {
    const problem = countryProblem(row);
    if (problem !== null) return problem;
    const { country_code: code, currency_code: currency } = row as CountryRow;
    if (seen.has(code) && seen.get(code) !== currency) return `country ${code} has two currencies in one post`;
    seen.set(code, currency);
  }
  const codes = new Set(seen.keys());
  for (const row of prices) {
    const problem = priceRowProblem(row, codes);
    if (problem !== null) return problem;
  }
  return { store: body["store"], product_id: product, countries: [...seen].map(([country_code, currency_code]) => ({ country_code, currency_code })), prices: prices as PriceRow[] };
}

async function handleGet(url: URL, db: D1Database): Promise<Response> {
  const store = url.searchParams.get("store");
  if (!isStore(store)) return bad("store is not apple, google or microsoft");
  const [products, prices, countries] = await db.batch<Record<string, unknown>>([
    db.prepare("SELECT product_id FROM products WHERE kind = 'book' ORDER BY product_id"),
    db.prepare("SELECT product_id, country_code, price_type, valid_from, valid_to, amount_micros FROM product_prices WHERE store_code = ? ORDER BY product_id, country_code, price_type, valid_from").bind(store),
    db.prepare("SELECT country_code, currency_code FROM store_countries WHERE store_code = ? ORDER BY country_code").bind(store),
  ]);
  return json({ products: (products?.results ?? []).map((row) => row["product_id"]), prices: prices?.results ?? [], countries: countries?.results ?? [] });
}

/** Refuses (409) a country whose stored currency differs from the posted one: old rows would then be read in a wrong currency. */
async function currencyClash(db: D1Database, post: PricePost): Promise<string | null> {
  const { results } = await db.prepare("SELECT country_code, currency_code FROM store_countries WHERE store_code = ?").bind(post.store).all<CountryRow>();
  const stored = new Map(results.map((row) => [row.country_code, row.currency_code]));
  const clash = post.countries.find((row) => stored.has(row.country_code) && stored.get(row.country_code) !== row.currency_code);
  return clash === undefined ? null : clash.country_code;
}

async function productIsBook(db: D1Database, productId: string): Promise<boolean> {
  const row = await db.prepare("SELECT product_id FROM products WHERE product_id = ? AND kind = 'book'").bind(productId).first();
  return row !== null;
}

const SQL_COUNTRIES = `INSERT INTO store_countries (store_code, country_code, currency_code)
  SELECT ?, json_extract(value, '$.country_code'), json_extract(value, '$.currency_code') FROM json_each(?) WHERE true
  ON CONFLICT (store_code, country_code) DO UPDATE SET currency_code = excluded.currency_code`;
const SQL_PRICES = `INSERT INTO product_prices (product_id, store_code, country_code, price_type, valid_from, valid_to, amount_micros)
  SELECT ?, ?, json_extract(value, '$.country_code'), json_extract(value, '$.price_type'), json_extract(value, '$.valid_from'), json_extract(value, '$.valid_to'), json_extract(value, '$.amount_micros')
  FROM json_each(?) WHERE true
  ON CONFLICT (product_id, store_code, country_code, price_type, valid_from) DO UPDATE SET valid_to = excluded.valid_to, amount_micros = excluded.amount_micros`;

async function handlePost(request: Request, db: D1Database): Promise<Response> {
  const text = await request.text();
  if (text.length > MAX_BODY_CHARS) return json({ error: "the body is too large" }, HTTP_TOO_LARGE);
  let body: unknown;
  try {
    body = JSON.parse(text);
  } catch {
    // no-fallback: a body that is not JSON is a 400 answer, not a fallback
    return bad("the body is not JSON");
  }
  const post = parsePricePost(body);
  if (typeof post === "string") return bad(post);
  if (!(await productIsBook(db, post.product_id))) return bad("product_id is not a book product");
  const clash = await currencyClash(db, post);
  if (clash !== null) return json({ error: `country ${clash} is stored with another currency` }, HTTP_CONFLICT);
  await db.batch([db.prepare(SQL_COUNTRIES).bind(post.store, JSON.stringify(post.countries)), db.prepare(SQL_PRICES).bind(post.product_id, post.store, JSON.stringify(post.prices))]);
  return json({ written: post.prices.length });
}

/** `/api/stories/prices`: 401 without the key, 405 for another method, 503 without the database, 500 when the database refuses. */
export async function handleBookPrices(request: Request, env: BookSyncEnv): Promise<Response> {
  if (request.method !== "GET" && request.method !== "POST") return new Response(null, { status: HTTP_METHOD_NOT_ALLOWED, headers: { Allow: "GET, POST" } });
  if (!(await keyMatches(request.headers.get(SYNC_KEY_HEADER), env.BOOK_SYNC_TOKEN))) return new Response(null, { status: HTTP_UNAUTHORIZED });
  if (env.STATS === undefined) return new Response(null, { status: HTTP_UNAVAILABLE });
  try {
    return request.method === "GET" ? await handleGet(new URL(request.url), env.STATS) : await handlePost(request, env.STATS);
  } catch (error) {
    console.warn(`book prices: the database refused the call (${error instanceof Error ? error.name : "error"})`);
    return new Response(null, { status: HTTP_FAILED });
  }
}
