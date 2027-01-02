#!/usr/bin/env node
// Slice 776 part A1: show, add and change an original writer's name in every language (table `author_names`, worker/schema/books.sql). It writes only that table.
//   node tools/dino/authors/author-names.mjs show
//   node tools/dino/authors/author-names.mjs add "<writer>" (--file names.json | --stdin) [--new-writer] [--dry-run]  all 22 languages, for a writer with no names yet
//   node tools/dino/authors/author-names.mjs change "<writer>" (--file names.json | --stdin) [--dry-run]             any of the languages; the rows of those languages are replaced
// The names are JSON: {"en": "...", "fa": "...", ...}. They live only in the database: never commit them.
// The writer must be one the live list knows (a book of theirs is live, or `writerNames` holds them); the list's own spelling is used, so a spelling difference never makes a second writer.
// A new writer's first book is not live yet: `add --new-writer` creates the `authors` row with the names.
// Network and database are injected (tests use fakes); the same live-list and wrangler helpers as tools/dino/paperbacks/paperbacks.mjs. No secret is read or printed.

import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { readList, waitForList, writeSql } from '../paperbacks/paperbacks.mjs';

/** The 22 app languages (the apps' resource files, worker/stories.ts). */
export const LANGUAGES = ['en', 'ar', 'da', 'de', 'es', 'fa', 'fi', 'fr', 'hi', 'it', 'ja', 'ko', 'nb', 'nl', 'pl', 'pt', 'ro', 'ru', 'sv', 'tr', 'uk', 'zh'];
export const TRADITIONAL = 'traditional';
const MAX_NAME = 100;

/** The writers of a book as the list gives them: `authors`, else the combined line split at "&"; "Traditional" is nobody. */
export function writersOf(story) {
    const listed = story.authors ?? (story.author ? String(story.author).split(/\s*&\s*/) : []);
    return listed.map((name) => String(name).trim()).filter((name) => name !== '' && name.toLowerCase() !== TRADITIONAL);
}

/** Every writer of the live list once (first spelling seen), in order. */
export function writersOfList(stories) {
    const seen = new Map();
    for (const story of stories) for (const name of writersOf(story)) if (!seen.has(name.toLowerCase())) seen.set(name.toLowerCase(), name);
    return [...seen.values()];
}

/** Every writer the live list knows: of a live book, then those with names and no live book yet (`writerNames`). */
export function knownWriters(stories, writerNames = {}) {
    return writersOfList([...stories, { authors: Object.keys(writerNames) }]);
}

/** The writer the words mean: the list's own spelling, letter case ignored. Throws for "Traditional", for no writer and for a writer the list does not know. */
export function findWriter(stories, wanted, writerNames = {}) {
    const key = String(wanted ?? '').trim().toLowerCase();
    if (key === TRADITIONAL) throw new Error('"Traditional" is not a writer and has no names');
    const known = knownWriters(stories, writerNames);
    const found = known.find((name) => name.toLowerCase() === key);
    if (!found) throw new Error(`"${wanted}" is not a writer the live list knows (${known.join(', ')}): a second spelling is never made; a writer with no live book yet is added with add --new-writer`);
    return found;
}

/** The writer of `add --new-writer`: the typed name, or the list's own spelling when it knows them already. One writer at a time. */
export function newWriter(stories, wanted, writerNames = {}) {
    const name = String(wanted ?? '').trim();
    if (name === '' || name.toLowerCase() === TRADITIONAL) throw new Error('say the new writer\'s name ("Traditional" is not a writer)');
    if (name.length > MAX_NAME || name.includes('&')) throw new Error(`add one writer at a time, at most ${MAX_NAME} characters and without "&"`);
    return knownWriters(stories, writerNames).find((known) => known.toLowerCase() === name.toLowerCase()) ?? name;
}

/** The writer's row in `authors`; the name is unique whatever the letter case, so an existing row is kept. */
export function newWriterSql(writer) {
    return `INSERT INTO authors (name) VALUES (${quoted(writer)}) ON CONFLICT (name) DO NOTHING`;
}

/** The names of an input object, checked: known languages only, no empty name. `all` demands every language. Throws with the reason in words. */
export function checkNames(input, { all }) {
    if (input === null || typeof input !== 'object' || Array.isArray(input)) throw new Error('the names must be a JSON object of language to name');
    const entries = Object.entries(input);
    if (entries.length === 0) throw new Error('no names were given');
    for (const [language, name] of entries) {
        if (!LANGUAGES.includes(language)) throw new Error(`"${language}" is not an app language`);
        if (typeof name !== 'string' || name.trim() === '') throw new Error(`the name in ${language} is empty`);
        if (name.trim().length > MAX_NAME) throw new Error(`the name in ${language} is over ${MAX_NAME} characters`);
    }
    const missing = LANGUAGES.filter((language) => !(language in input));
    if (all && missing.length > 0) throw new Error(`add needs all ${LANGUAGES.length} languages; missing: ${missing.join(', ')}`);
    return Object.fromEntries(entries.map(([language, name]) => [language, name.trim()]));
}

function quoted(value) {
    return `'${String(value).replaceAll("'", "''")}'`;
}

/** Slice 789 B2: dates every book of the writer (every reader), so the books API hands the new names out. Equal to `STAMP_WRITER_BOOKS_SQL` of worker/book-changes.ts with the writer in place of `?` (a test compares them). */
export function stampSql(writer) {
    return `INSERT INTO book_changes (book_id, reader_schema, changed_at) SELECT ba.book_id, 0, strftime('%Y-%m-%dT%H:%M:%fZ', 'now') FROM book_authors ba JOIN authors a ON a.author_id = ba.author_id WHERE a.name = ${quoted(writer)} COLLATE NOCASE ON CONFLICT (book_id, reader_schema) DO UPDATE SET changed_at = excluded.changed_at WHERE excluded.changed_at > book_changes.changed_at`;
}

/** The statement that writes a writer's names (replacing the row of each language), then the one that dates the writer's books. The writer is found by name in `authors`; no row is made for an unknown one. */
export function upsertSql(writer, names) {
    const values = Object.entries(names).map(([language, name]) => `(${quoted(language)}, ${quoted(name)})`).join(', ');
    return `WITH v(l, n) AS (VALUES ${values}) INSERT INTO author_names (author_id, language_code, name) SELECT a.author_id, v.l, v.n FROM authors a, v WHERE a.name = ${quoted(writer)} COLLATE NOCASE ON CONFLICT (author_id, language_code) DO UPDATE SET name = excluded.name; ${stampSql(writer)}`;
}

/** The names the live list holds for a writer (language to name), of a live book or in `writerNames`, or {}. */
export function namesInList(stories, writer, writerNames = {}) {
    for (const held of [...stories.map((story) => story.authorNames), writerNames]) {
        const hit = Object.entries(held ?? {}).find(([name]) => name.toLowerCase() === writer.toLowerCase());
        if (hit) return hit[1];
    }
    return {};
}

/** The lines `show` prints: one writer per line group, a line per language; writers with no names or no live book are marked. */
export function showLines(stories, writerNames = {}) {
    const live = new Set(writersOfList(stories).map((name) => name.toLowerCase()));
    return knownWriters(stories, writerNames).flatMap((writer) => {
        const names = namesInList(stories, writer, writerNames);
        const languages = LANGUAGES.filter((language) => names[language] !== undefined);
        if (languages.length === 0) return [`${writer}\t(no names)`];
        const missing = languages.length < LANGUAGES.length ? `, missing ${LANGUAGES.filter((l) => !languages.includes(l)).join(' ')}` : '';
        const noBook = live.has(writer.toLowerCase()) ? '' : ' (no live book)';
        return [`${writer}\t${languages.length} of ${LANGUAGES.length} languages${missing}${noBook}`, ...languages.map((language) => `  ${language}\t${names[language]}`)];
    });
}

/** The command and the writer among the arguments; a name typed without quotes is refused, not cut to its first word. */
function commandOf(args) {
    const words = args.filter((arg, index) => !arg.startsWith('--') && args[index - 1] !== '--file');
    if (words.length > 2) throw new Error('put the writer\'s name in quotes');
    const [command, writerWords] = words;
    return { command, writerWords, flags: new Set(args.filter((arg) => arg.startsWith('--'))) };
}

/** Runs one command; `deps` = { readList (the list's whole answer), readInput, runSql, sleep, say }. Returns the exit code. */
export async function run(args, deps) {
    const { command, writerWords, flags } = commandOf(args);
    const { stories, writerNames } = await deps.readList();
    if (command === 'show') return (showLines(stories, writerNames).forEach(deps.say), 0);
    if (command !== 'add' && command !== 'change') throw new Error('say add, change or show');
    const isNew = flags.has('--new-writer');
    if (isNew && command !== 'add') throw new Error('--new-writer goes with add only');
    const writer = (isNew ? newWriter : findWriter)(stories, writerWords, writerNames);
    const before = namesInList(stories, writer, writerNames);
    if (command === 'add' && Object.keys(before).length > 0) throw new Error(`${writer} already has names: use change`);
    const names = checkNames(await deps.readInput(args), { all: command === 'add' });
    Object.entries(names).forEach(([language, name]) => deps.say(`${writer} ${language}: ${before[language] ?? '(none)'} -> ${name}`));
    if (flags.has('--dry-run')) return (deps.say('dry run: nothing written'), 0);
    if (isNew) await deps.runSql(newWriterSql(writer));
    await deps.runSql(upsertSql(writer, names));
    return confirmed(deps, writer, names);
}

/** Reads the live list until it shows the names just written (exit 2 when it does not yet). */
async function confirmed(deps, writer, names) {
    const same = (list) => Object.entries(names).every(([language, name]) => namesInList(list.stories, writer, list.writerNames)[language] === name);
    const seen = await waitForList({ readList: deps.readList, done: same, sleep: deps.sleep });
    deps.say(seen ? 'done: the live list shows the names' : 'written, but the live list does not show the change yet (the list is kept for a few minutes): run show later');
    return seen ? 0 : 2;
}

async function readStdin() {
    const chunks = [];
    for await (const chunk of process.stdin) chunks.push(chunk);
    return Buffer.concat(chunks).toString('utf8');
}

/** The names from `--file <path>` or `--stdin`, parsed. */
export async function readInput(args, readFile = (path) => readFileSync(path, 'utf8'), stdin = readStdin) {
    const fileFlag = args.indexOf('--file');
    if (fileFlag === -1 && !args.includes('--stdin')) throw new Error('give the names with --file <names.json> or --stdin');
    const text = fileFlag !== -1 ? readFile(args[fileFlag + 1]) : await stdin();
    try { return JSON.parse(text); } catch { throw new Error('the names are not valid JSON'); }
}

export const realDeps = {
    readList: () => readList(),
    readInput,
    runSql: async (sql) => writeSql(sql),
    sleep: (ms) => new Promise((resolve) => setTimeout(resolve, ms)),
    say: (line) => console.log(line),
};

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    run(process.argv.slice(2), realDeps).then((code) => { process.exitCode = code; }, (error) => { console.error(error.message); process.exitCode = 1; });
}
