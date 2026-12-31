// Slice 786 part B4: a READ-ONLY comparison of the list built from the BUCKET (today's way) and from the database TABLES, for the app list
// (toListItem), the Sonos tracks and the Alexa tracks. It prints each difference with the book id and the field, and exits 1 on any
// difference but `authors` (decision 11: the tables hold every writer, the bucket's meta rarely lists them). Nothing is written anywhere:
// the bucket adapter can only list and get (HTTP GET), the database adapter only runs one SELECT at a time.
//
// How the PC runs it (a session never runs it: it reads the live bucket and database):
//   CLOUDFLARE_API_TOKEN=<token> CLOUDFLARE_ACCOUNT_ID=<id> node worker/compare-book-lists.mjs
// The token reads R2 objects and D1 (wrangler's own login also works for the database part). Credentials come from the environment only and are
// never printed; neither is any book text: a string value is shown as its length, a number or flag as it is.
// Exit 0: the same books, order and fields (writers aside). Exit 1: a difference. Exit 2: one side could not be read.
import { spawnSync } from "node:child_process";
import { pathToFileURL } from "node:url";

import { BUCKET_NAME, wranglerCommand } from "../.github/scripts/r2-wrangler.mjs";
import { readTableList } from "./book-list.ts";
import { trackOf } from "./sonos/catalogue.ts";
import { listedFrom, readEntries, toListItem } from "./stories.ts";

const ORIGIN = "https://compare.test";
const ALEXA_LANGUAGE = "en";
const ABSENT = "(absent)";
const CLOUDFLARE_API = "https://api.cloudflare.com/client/v4";
const DATABASE = "dino-stats";
const LIST_PAGE = 1000;
const EXIT = { Same: 0, Different: 1, Unreadable: 2 };
/** The one allowed difference (decision 11 of Slice 786): the writers of a book. */
const ALLOWED_FIELD = /^app\.authors(\[|$)/;

const isObject = (value) => typeof value === "object" && value !== null && !Array.isArray(value);

/** What each of the three outputs makes of one book. */
function outputOf(entry) {
  const item = toListItem(entry, "");
  const sonos = Object.fromEntries(Object.keys(item.audio ?? {}).map((language) => [language, trackOf(item, language, ORIGIN)]));
  return { app: item, sonos, alexa: trackOf(item, ALEXA_LANGUAGE, ORIGIN) };
}

/** The three outputs of every entry, by book id, and the ids in list order. */
export function outputsOf(entries) {
  return { order: entries.map((entry) => entry.id), books: new Map(entries.map((entry) => [entry.id, outputOf(entry)])) };
}

/** A value for the report without book text: a string is its length, a number, flag or null as it is. */
export function shownOf(value) {
  if (value === undefined) return ABSENT;
  if (typeof value === "string") return `string(${value.length})`;
  if (Array.isArray(value)) return `list(${value.length})`;
  return isObject(value) ? "object" : String(value);
}

function diffValue(path, left, right, out) {
  if (isObject(left) && isObject(right)) {
    for (const key of [...new Set([...Object.keys(left), ...Object.keys(right)])].sort()) diffValue(`${path}.${key}`, left[key], right[key], out);
  } else if (Array.isArray(left) && Array.isArray(right)) {
    for (let index = 0; index < Math.max(left.length, right.length); index += 1) diffValue(`${path}[${index}]`, left[index], right[index], out);
  } else if (JSON.stringify(left) !== JSON.stringify(right)) {
    out.push({ field: path, left: shownOf(left), right: shownOf(right) });
  }
}

function orderDifference(bucketSide, tableSide) {
  const left = bucketSide.order.filter((id) => tableSide.books.has(id));
  const right = tableSide.order.filter((id) => bucketSide.books.has(id));
  const at = left.findIndex((id, index) => id !== right[index]);
  return at < 0 ? [] : [{ book: left[at], field: "(order)", left: `place ${at}`, right: `place ${right.indexOf(left[at])}` }];
}

/** Every difference between the two outputs: `{ book, field, left, right }`, `left` the bucket and `right` the tables. Same books, same order, every field. */
export function differencesOf(bucketSide, tableSide) {
  const found = [];
  for (const id of new Set([...bucketSide.order, ...tableSide.order])) {
    const left = bucketSide.books.get(id);
    const right = tableSide.books.get(id);
    if (left === undefined || right === undefined) {
      found.push({ book: id, field: "(book)", left: left === undefined ? "missing" : "listed", right: right === undefined ? "missing" : "listed" });
      continue;
    }
    const own = [];
    for (const name of ["app", "sonos", "alexa"]) diffValue(name, left[name], right[name], own);
    found.push(...own.map((item) => ({ book: id, ...item })));
  }
  return [...found, ...orderDifference(bucketSide, tableSide)];
}

/** The differences that stop the switch (every one but the writers) and the allowed ones. */
export function verdictOf(found) {
  return { blocking: found.filter((item) => !ALLOWED_FIELD.test(item.field)), allowed: found.filter((item) => ALLOWED_FIELD.test(item.field)) };
}

/** Compares two entry lists (the bucket's and the tables'); the printed lines and the exit code. */
export function reportOf(bucketEntries, tableEntries) {
  const { blocking, allowed } = verdictOf(differencesOf(outputsOf(bucketEntries), outputsOf(tableEntries)));
  const line = (item) => `${item.book} ${item.field} bucket=${item.left} tables=${item.right}`;
  const lines = [
    `books: bucket ${bucketEntries.length}, tables ${tableEntries.length}`,
    ...blocking.map((item) => `DIFFERENT ${line(item)}`),
    ...allowed.map((item) => `allowed (writers, decision 11) ${line(item)}`),
    blocking.length === 0 ? "SAME: the same books, order and fields (writers aside)" : `STOP: ${blocking.length} difference(s)`,
  ];
  return { lines, exitCode: blocking.length === 0 ? EXIT.Same : EXIT.Different };
}

// ---- the two read-only adapters ----

function credentialsOf(env) {
  if (!env.CLOUDFLARE_API_TOKEN || !env.CLOUDFLARE_ACCOUNT_ID) throw new Error("CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID are needed to read the bucket.");
  return { headers: { Authorization: `Bearer ${env.CLOUDFLARE_API_TOKEN}` }, base: `${CLOUDFLARE_API}/accounts/${env.CLOUDFLARE_ACCOUNT_ID}/r2/buckets/${BUCKET_NAME}/objects` };
}

/** The downloads bucket through the Cloudflare API: only `list` and `get`, both HTTP GET. A non-2xx answer (a missing object, 404, aside) throws. */
export function readOnlyBucket(env, fetchFn = fetch) {
  const { headers, base } = credentialsOf(env);
  return {
    async list({ prefix, cursor, limit = LIST_PAGE }) {
      const query = `prefix=${encodeURIComponent(prefix)}&per_page=${limit}${cursor ? `&cursor=${encodeURIComponent(cursor)}` : ""}`;
      const response = await fetchFn(`${base}?${query}`, { method: "GET", headers });
      if (!response.ok) throw new Error(`listing the bucket answered ${response.status}`);
      const body = await response.json();
      const next = body?.result_info?.cursor;
      return { objects: (body?.result ?? []).map((object) => ({ key: object.key })), truncated: body?.result_info?.is_truncated === true, cursor: typeof next === "string" && next !== "" ? next : undefined };
    },
    async get(key) {
      const response = await fetchFn(`${base}/${encodeURIComponent(key)}`, { method: "GET", headers });
      if (response.status === 404) return null;
      if (!response.ok) throw new Error(`reading an object answered ${response.status}`);
      const text = await response.text();
      return { json: async () => JSON.parse(text) };
    },
  };
}

const SELECT_ONLY = /^\s*SELECT\b[^;]*;?\s*$/i;

function wranglerQuery(sql) {
  const { command, args } = wranglerCommand(["d1", "execute", DATABASE, "--remote", "--command", sql, "--json"]);
  const result = spawnSync(command, args, { encoding: "utf8", env: process.env, maxBuffer: 64 * 1024 * 1024 });
  if (result.status !== 0) throw new Error(`wrangler d1 execute exited with status ${result.status}`);
  return JSON.parse(result.stdout)[0]?.results ?? [];
}

/** The database through wrangler: a session whose `prepare` takes one SELECT with no bound value (anything else throws before wrangler runs) and whose `batch` runs them one by one. */
export function readOnlyDatabase(query = wranglerQuery) {
  const prepare = (sql) => {
    if (!SELECT_ONLY.test(sql) || sql.includes("?")) throw new Error("the comparison only runs a plain SELECT");
    return { sql, bind: () => { throw new Error("the comparison binds no value"); } };
  };
  const batch = async (statements) => statements.map((statement) => ({ results: query(statement.sql) }));
  return { withSession: () => ({ prepare, batch }) };
}

async function main(env) {
  let sides;
  try {
    const tables = await readTableList(readOnlyDatabase());
    const bucketEntries = listedFrom(await readEntries(readOnlyBucket(env)), tables.saved);
    sides = { bucketEntries, tableEntries: listedFrom(tables.entries, tables.saved) };
  } catch (error) {
    console.error(`could not read one side: ${error instanceof Error ? error.message : String(error)}`);
    return EXIT.Unreadable;
  }
  const report = reportOf(sides.bucketEntries, sides.tableEntries);
  for (const line of report.lines) console.log(line);
  return report.exitCode;
}

if (process.argv[1] !== undefined && import.meta.url === pathToFileURL(process.argv[1]).href) process.exitCode = await main(process.env);
