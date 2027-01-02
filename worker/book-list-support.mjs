// Test support (not a test file): a D1 that is a real SQLite (node:sqlite) running worker/schema/stats.sql and books.sql, with `withSession`
// like D1's, a bucket that counts what it listed and keeps the kept list file, and a helper that fills the tables through the real book update.
// Slice 786 part B. Made-up books only; no text of a real book enters this public repository.
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";

import { runBookSync } from "./book-sync.ts";

const schema = (name) => readFileSync(new URL(`./schema/${name}`, import.meta.url), "utf8");

/** A D1 over a real SQLite. `state.failRead` makes every session throw; `state.failBatch` every batch; `state.sessions` counts the sessions opened. */
export function sqliteD1() {
  const sqlite = new DatabaseSync(":memory:");
  sqlite.exec("PRAGMA foreign_keys = ON");
  sqlite.exec(schema("stats.sql"));
  sqlite.exec(schema("books.sql"));
  const state = { failRead: false, failBatch: false, sessions: 0, constraints: [] };
  const statement = (sql, args = []) => ({
    sql, args,
    bind: (...values) => statement(sql, values),
    all: async () => ({ results: sqlite.prepare(sql).all(...args) }),
    first: async () => sqlite.prepare(sql).get(...args) ?? null,
    run: async () => (sqlite.prepare(sql).run(...args), {}),
  });
  let running = Promise.resolve(); // one transaction at a time, as D1 does: node:sqlite has one connection and async statements would interleave their BEGINs
  const batch = (statements) => {
    const turn = running.then(() => runBatch(statements));
    running = turn.catch(() => undefined);
    return turn;
  };
  const runBatch = async (statements) => {
    if (state.failBatch) throw new Error("D1 down");
    const answers = [];
    sqlite.exec("BEGIN");
    try {
      for (const item of statements) answers.push(await item.all());
      sqlite.exec("COMMIT");
    } catch (error) {
      sqlite.exec("ROLLBACK");
      throw error;
    }
    return answers;
  };
  const db = {
    sqlite, state,
    prepare: (sql) => statement(sql),
    batch,
    withSession(constraint) {
      state.sessions += 1;
      state.constraints.push(constraint);
      if (state.failRead) throw new Error("D1 down");
      return { prepare: db.prepare, batch };
    },
  };
  return db;
}

const files = (id, extra) => ["meta.json", "cover.jpg", "story-v1.dino", "audio-en-v1.zip", ...extra].map((file) => `dinoreader/stories/${id}/${file}`);

/**
 * A bucket with `books` (id to meta), counting `lists`. `extraFiles(id)` names more files a folder holds. Other keys (the kept list file) live in `objects`.
 * `failGet` makes every get throw.
 */
export function fakeBucket(books, extraFiles = () => []) {
  const bucket = {
    books, lists: 0, puts: 0, failGet: false, objects: new Map(),
    async list({ prefix }) {
      bucket.lists += 1;
      const keys = [...bucket.books.keys()].flatMap((id) => files(id, extraFiles(id))).filter((key) => key.startsWith(prefix));
      return { objects: keys.map((key) => ({ key })), truncated: false };
    },
    async get(key) {
      if (bucket.failGet) throw new Error("R2 down");
      if (bucket.objects.has(key)) return { json: async () => JSON.parse(bucket.objects.get(key)) };
      const id = key.split("/")[2];
      return key.endsWith("meta.json") && bucket.books.has(id) ? { json: async () => bucket.books.get(id) } : null;
    },
    async head(key) {
      return bucket.objects.has(key) ? { size: bucket.objects.get(key).length } : null;
    },
    async put(key, body) {
      bucket.puts += 1;
      bucket.objects.set(key, String(body));
    },
  };
  return bucket;
}

/** Runs `fn` with console output held back; returns what `fn` returned and the lines. */
export async function quietly(fn) {
  const lines = [];
  const saved = { log: console.log, warn: console.warn };
  console.log = (...parts) => void lines.push(parts.join(" "));
  console.warn = (...parts) => void lines.push(parts.join(" "));
  try {
    return { value: await fn(), lines };
  } finally {
    Object.assign(console, saved);
  }
}

/** The tables filled from the bucket by the real book update (output held back). */
export async function filledTables(bucket, db = sqliteD1(), now = new Date("2026-12-31T10:00:00.000Z")) {
  await quietly(() => runBookSync({ DOWNLOADS: bucket, STATS: db }, () => now));
  return db;
}

/** An existing fake database (one that answers some other queries) given the book tables of `bucket`, so the list can be read from it. */
export async function withBookTables(db, bucket) {
  const tables = await filledTables(bucket);
  return { ...db, withSession: () => tables.withSession(), tables };
}
