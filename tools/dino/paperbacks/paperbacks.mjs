#!/usr/bin/env node
// Slice 775 part E: add, change, remove and show a book's paperback link (table `paperbacks`, worker/schema/books.sql). It writes only that table.
//   node tools/dino/paperbacks/paperbacks.mjs add <book name or id> <language> <amazon link> [--unchecked] [--dry-run]
//   node tools/dino/paperbacks/paperbacks.mjs change ...   (the same as add: the one row of that book and language is replaced)
//   node tools/dino/paperbacks/paperbacks.mjs remove <book name or id> <language>
//   node tools/dino/paperbacks/paperbacks.mjs show        (every link of the live list, for a copy)
// The database is reached the way worker/compare-book-lists.mjs reaches it: node runs wrangler's own script (no shell), `d1 execute dino-stats --remote`,
// with the owner's own wrangler login.
// No secret is read or printed. Link checking, shortening and row building are pure functions; the network and the database are injected (tests use fakes).

import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { wranglerCommand } from '../../../.github/scripts/r2-wrangler.mjs';

export const LIST_URL = 'https://dinoreader.sirous.uk/api/stories?schema=latest'; // Slice 806 A3: the newest books
export const DATABASE = 'dino-stats';
export const Page = { Open: 'open', Dead: 'dead', Unconfirmed: 'unconfirmed' };
const ASIN = /^[A-Z0-9]{10}$/;
const BOOK_ID = /^[0-9a-f]{32}$/;
const LANGUAGE = /^[a-z]{2,3}$/;
const PRODUCT_PATH = /\/(?:dp|gp\/product|product|gp\/aw\/d)\/([A-Za-z0-9]{10})(?:[/?#]|$)/;
const AMAZON_HOST = /^(?:www\.)?amazon\.(?:com|co\.uk|de|fr|it|es|nl|pl|se|ca|com\.au|co\.jp|in|com\.br|com\.mx|com\.tr|com\.be|ae|sa|sg|eg)$/;
const ROBOT_MARKERS = ['robot check', 'api-services-support@amazon', 'enter the characters you see below', 'captcha', 'automated access'];
const HTTP_OK = 200;
const HTTP_GONE = [404, 410];
const POLLS = 12;
const POLL_WAIT_MS = 10_000;

/** The product page's short address `https://<amazon host>/dp/<ASIN>` (tracking parts dropped), or null when it is not an https Amazon product page. */
export function shortenLink(link) {
    let url;
    try { url = new URL(String(link).trim()); } catch { return null; }
    if (url.protocol !== 'https:' || url.username || url.password || url.port || !AMAZON_HOST.test(url.hostname)) return null;
    const asin = PRODUCT_PATH.exec(url.pathname)?.[1]?.toUpperCase();
    return asin && ASIN.test(asin) ? `https://${url.hostname}/dp/${asin}` : null;
}

/** What a page fetch means: `open` (the product page), `dead` (Amazon says there is none) or `unconfirmed` (a robot check, an outage, anything unclear). Never "dead" or "open" from a robot check. */
export function judgePage(status, body) {
    const text = String(body ?? '').toLowerCase();
    if (ROBOT_MARKERS.some((marker) => text.includes(marker))) return Page.Unconfirmed;
    if (HTTP_GONE.includes(status)) return Page.Dead;
    return status === HTTP_OK && (text.includes('id="producttitle"') || text.includes('id="dp"') || text.includes('name="asin"')) ? Page.Open : Page.Unconfirmed;
}

/** The one book a name or id means in the live list: its id, an exact title (any language, case ignored). Throws when none or several. */
export function findBook(stories, wanted) {
    const key = String(wanted).trim().toLowerCase();
    const hits = stories.filter((story) => story.id === key || [story.title, ...Object.values(story.titles ?? {})].some((title) => String(title).toLowerCase() === key));
    if (hits.length !== 1) throw new Error(hits.length === 0 ? `no book in the live list is "${wanted}"` : `"${wanted}" names ${hits.length} books: use the book id`);
    return hits[0];
}

/** The languages a book has: its own and every one of its titles. */
export function languagesOf(story) {
    return [story.language, ...Object.keys(story.titles ?? {})];
}

function quoted(value) {
    return `'${String(value).replaceAll("'", "''")}'`;
}

/** The one statement that writes a paperback (replacing the row of that book and language). Every part is checked again here. */
export function upsertSql(bookId, language, link, now) {
    if (!BOOK_ID.test(bookId) || !LANGUAGE.test(language) || shortenLink(link) !== link) throw new Error('refusing to build a row from unchecked parts');
    return `INSERT INTO paperbacks (book_id, language_code, url, updated_at) VALUES (${quoted(bookId)}, ${quoted(language)}, ${quoted(link)}, ${quoted(now)}) ON CONFLICT (book_id, language_code) DO UPDATE SET url = excluded.url, updated_at = excluded.updated_at; ${stampSql(bookId)}`;
}

/** Slice 789 B2: dates the book (every reader), so the books API hands the new link out. Equal to `STAMP_BOOK_SQL` of worker/book-changes.ts with the id in place of `?` (a test compares them). */
export function stampSql(bookId) {
    return `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT book_id, 0, strftime('%Y-%m-%dT%H:%M:%fZ', 'now') FROM books WHERE book_id = ${quoted(bookId)} ON CONFLICT (book_id, reader_schema) DO UPDATE SET changed_at = excluded.changed_at WHERE excluded.changed_at > book_changes.changed_at`;
}

export function deleteSql(bookId, language) {
    if (!BOOK_ID.test(bookId) || !LANGUAGE.test(language)) throw new Error('refusing to build a row from unchecked parts');
    return `DELETE FROM paperbacks WHERE book_id = ${quoted(bookId)} AND language_code = ${quoted(language)}; ${stampSql(bookId)}`;
}

/** Every link of the list, one line each: id, title, language, link. */
export function showLines(stories) {
    return stories.flatMap((story) => Object.entries(story.paperbacks ?? {}).map(([language, link]) => `${story.id}\t${story.title}\t${language}\t${link}`));
}

/** The plan of an add or change, with every check: `{ book, link, page }` or throws with the reason in words. */
export async function planWrite({ stories, fetchPage, name, language, link, unchecked = false }) {
    const book = findBook(stories, name);
    if (!LANGUAGE.test(language) || !languagesOf(book).includes(language)) throw new Error(`"${language}" is not a language of "${book.title}" (${languagesOf(book).join(', ')})`);
    const short = shortenLink(link);
    if (short === null) throw new Error('that is not an https Amazon product page (https://<amazon shop>/dp/<product number>)');
    const page = judgePage(...(await fetchPage(short)));
    if (page === Page.Dead) throw new Error(`Amazon says there is no page at ${short}`);
    if (page === Page.Unconfirmed && !unchecked) throw new Error(`could not confirm the page ${short} (a robot check or no clear answer): nothing was written. Open it in a browser, then run again with --unchecked`);
    return { book, link: short, page };
}

/** Reads the live list until `done(stories)` holds; returns whether it did. */
export async function waitForList({ readList, done, sleep, polls = POLLS, waitMs = POLL_WAIT_MS }) {
    for (let attempt = 0; attempt < polls; attempt += 1) {
        const stories = await readList().catch(() => null); // a bad answer after a write is "not shown yet", never a failed write
        if (stories && done(stories)) return true;
        await sleep(waitMs);
    }
    return false;
}

/** Runs one command; `deps` = { readList, fetchPage, runSql, sleep, now, say }. Returns the exit code. */
export async function run(args, deps) {
    const [command, name, language, link] = args.filter((arg) => !arg.startsWith('--'));
    const flags = new Set(args.filter((arg) => arg.startsWith('--')));
    const stories = await deps.readList();
    if (command === 'show') return (showLines(stories).forEach(deps.say), 0);
    if (command === 'remove') return remove({ stories, name, language, deps, dry: flags.has('--dry-run') });
    if (command === 'add' || command === 'change') return write({ stories, name, language, link, deps, flags });
    throw new Error('say add, change, remove or show');
}

async function write({ stories, name, language, link, deps, flags }) {
    const plan = await planWrite({ stories, fetchPage: deps.fetchPage, name, language, link, unchecked: flags.has('--unchecked') });
    deps.say(`${plan.book.title} (${plan.book.id}) ${language}: ${plan.book.paperbacks?.[language] ?? '(none)'} -> ${plan.link}${plan.page === Page.Unconfirmed ? ' (page not confirmed)' : ''}`);
    if (flags.has('--dry-run')) return (deps.say('dry run: nothing written'), 0);
    await deps.runSql(upsertSql(plan.book.id, language, plan.link, deps.now()));
    return confirmed(deps, plan.book.id, (book) => book?.paperbacks?.[language] === plan.link, `live list shows ${plan.link}`);
}

async function remove({ stories, name, language, deps, dry }) {
    const book = findBook(stories, name);
    if (!LANGUAGE.test(language ?? '')) throw new Error('say the language to remove');
    deps.say(`${book.title} (${book.id}) ${language}: ${book.paperbacks?.[language] ?? '(none)'} -> removed`);
    if (dry) return (deps.say('dry run: nothing written'), 0);
    await deps.runSql(deleteSql(book.id, language));
    return confirmed(deps, book.id, (found) => found?.paperbacks?.[language] === undefined, 'live list no longer shows it');
}

async function confirmed(deps, bookId, test, words) {
    const seen = await waitForList({ readList: deps.readList, done: (stories) => test(stories.find((story) => story.id === bookId)), sleep: deps.sleep });
    deps.say(seen ? `done: ${words}` : 'written, but the live list does not show the change yet (the list is kept for a few minutes): run show later');
    return seen ? 0 : 2;
}

// ---- the real network and database (a test hands them a fake fetch and a stand-in for wrangler) ----

/** The live list's whole answer; no answer, an error status or an answer without stories throws with the reason in words. */
export async function readList(fetchList = fetch) {
    const unreadable = (what) => new Error(`could not read the live list ${LIST_URL} (${what}): try again in a few minutes`);
    const response = await fetchList(LIST_URL, { headers: { accept: 'application/json' } }).catch(() => { throw unreadable('no answer'); });
    if (!response.ok) throw unreadable(`it answered ${response.status}`);
    const body = await response.json().catch(() => null);
    if (!Array.isArray(body?.stories)) throw unreadable('the answer holds no books');
    return body;
}

/** The stories of the live list. */
export async function readStories(fetchList = fetch) {
    return (await readList(fetchList)).stories;
}

/** Runs one statement on the live database. Each argument reaches wrangler whole: with a shell (`npx` through cmd.exe on Windows) the SQL was split at every space. */
export function writeSql(sql, binPath) {
    const { command, args } = wranglerCommand(['d1', 'execute', DATABASE, '--remote', '--command', sql], process.execPath, binPath);
    const done = spawnSync(command, args, { stdio: 'inherit' });
    if (done.status !== 0) throw new Error('wrangler could not write the row (is wrangler logged in with d1 write?)');
}

export const realDeps = {
    readList: () => readStories(),
    fetchPage: async (url) => {
        try {
            const response = await fetch(url, { redirect: 'follow', headers: { 'user-agent': 'Mozilla/5.0 (paperback-links check)', 'accept-language': 'en' }, signal: AbortSignal.timeout(20_000) });
            return [response.status, await response.text()];
        } catch {
            return [0, '']; // no-fallback: no answer is "could not confirm", said in words by planWrite
        }
    },
    runSql: async (sql) => writeSql(sql),
    sleep: (ms) => new Promise((resolve) => setTimeout(resolve, ms)),
    now: () => new Date().toISOString(),
    say: (line) => console.log(line),
};

// The exit code is set and Node ends on its own: process.exit() right after a fetch crashes Node on Windows (a libuv assertion, exit 127).
if (process.argv[1] === fileURLToPath(import.meta.url)) {
    run(process.argv.slice(2), realDeps).then((code) => { process.exitCode = code; }, (error) => { console.error(error.message); process.exitCode = 1; });
}
