// Slice 614: the ChatGPT drawing tool's own memory of which account is blocked, judged only by what happened (an attachment upload answered 4xx/5xx,
// a picture request answered with a limit), never by a name a caller gave. Names here are always the ones the tool read itself from the
// profile menu (`__chatgptAccounts()`); plan tier and "free or not" are never stored. A name, a banner or a warning never blocks or stops anything.
//   node chatgpt-accounts.mjs pick --need attachments,pictures --accounts "<the ACCOUNTS line of __chatgptAccounts()>"
//        -> `USE <name> [<key>]` (the current account is not blocked for what the picture needs; an empty or unreadable list is `USE unknown`, a picture is still tried)
//        -> `SWITCH tried=["key",...]` (pass that array to __chatgptSwitchNext: it lands on the first account that is not blocked)
//        -> `NONE LEFT: <name>: blocked <kind> since <time>, <evidence>, resets <time> / ...` (every account really failed: the only stop)
//        A block whose reset ChatGPT never gave (assumed) is tried once more before NONE LEFT (the answer then is a USE or SWITCH for that account).
//   node chatgpt-accounts.mjs mark --account "<name> [<key>] | <bare name>" [--accounts "<ACCOUNTS line>"] --kind attachments|pictures --evidence "<HTTP 429 claim_and_finish | ChatGPT's reply>" [--reset-text "<words>"] [--reset-at <ISO, future>]
//   node chatgpt-accounts.mjs ok --account "<name> [<key>] | <bare name>" [--accounts "<ACCOUNTS line>"] [--kind attachments|pictures]   (a success clears the block; no --kind clears both)
//        An account is found by its [key], else by its name (case and spaces ignored) in the ACCOUNTS line or the state file, else it is the current row of the line;
//        with no readable list it is `unknown-<n>` (n = the failures counted so far), and two such failures end the picture.
//   node chatgpt-accounts.mjs list        one line per account the file knows (expired blocks show as ok)
//   node chatgpt-accounts.mjs report --accounts "<ACCOUNTS line>" [--need attachments,pictures]   the final `LIMIT <kind> <name>: <evidence>, resets <time> / ...` line the illustrator relays word for word
// The state file is one per user, shared by every worktree (they share one ChatGPT session): --file, else $CHATGPT_ACCOUNTS_FILE, else ~/.dino/chatgpt-accounts.json.
// It is never inside a primary checkout. An expired block counts as ok. Dependency-free Node (node:fs, node:os, node:path).
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { isPrimaryCheckout } from './check-chatgpt-brief.mjs';

export const KINDS = ['attachments', 'pictures'];
const KIND_ALIASES = { uploads: 'attachments', upload: 'attachments', attachment: 'attachments', picture: 'pictures' };
const DEFAULT_RESET_MS = { attachments: 60 * 60 * 1000, pictures: 12 * 60 * 60 * 1000 };   // when ChatGPT named no time
const DAY_MS = 24 * 60 * 60 * 1000;
const UNKNOWN = 'unknown';
const UNKNOWN_PREFIX = 'unknown-';
const UNREADABLE_CAP = 2;   // failed actions allowed on an account list that could not be read, per kind
const squash = text => String(text ?? '').toLowerCase().replace(/\s+/g, '');
export const DEFAULT_STATE_FILE = path.join(os.homedir(), '.dino', 'chatgpt-accounts.json');

export const normalKind = kind => KIND_ALIASES[String(kind ?? '').trim().toLowerCase()] ?? String(kind ?? '').trim().toLowerCase();

// `*Name [key]` -> { name, key, current, hasKey }. A row with no [key] is keyed by its squashed name. A trailing ` (...)` note is dropped.
export function parseAccountRow(text) {
  const raw = String(text ?? '').trim();
  const current = raw.startsWith('*');
  const body = raw.replace(/^\*\s*/, '').replace(/\s*\([^()]*\)\s*$/, '');
  const m = /^(.*?)\s*\[([^\]]*)\]\s*$/.exec(body);
  const name = (m ? m[1] : body).trim();
  const hasKey = Boolean(m && m[2].trim());
  const key = hasKey ? squash(m[2]) : squash(name);
  return { name, key, current, hasKey };
}

export function parseAccountsLine(line) {
  const body = String(line ?? '').trim().replace(/^ACCOUNTS\s*/i, '').replace(/\s*\((?:menu still open|[^()]*)\)\s*$/i, '');
  if (!body || /^MISSING|^FAILED/i.test(body)) return [];
  return body.split(/\s\|\s/).map(parseAccountRow).filter(r => r.name || r.key);
}

const UNIT = /(days?|hours?|hrs?|minutes?|mins?|[dhm])\b/i;
const unitMs = unit => ({ d: DAY_MS, h: 3600e3, m: 60e3 }[unit[0].toLowerCase()]);

// A reset time from ChatGPT's own reset words ("try again tomorrow at 3:41 PM", "in 2 hours", "after 1 hour 30 minutes"), as a Date; null when the words hold none.
export function parseReset(text, now = new Date()) {
  const words = String(text ?? '');
  const span = new RegExp(`\\b(?:in|after|within)\\s+((?:about\\s+|around\\s+|~\\s*)?\\d+\\s*${UNIT.source}(?:[\\s,]*(?:and\\s+)?\\d+\\s*${UNIT.source})*)`, 'i').exec(words);
  if (span) {
    const total = [...span[1].matchAll(new RegExp(`(\\d+)\\s*${UNIT.source}`, 'gi'))].reduce((sum, p) => sum + Number(p[1]) * unitMs(p[2]), 0);
    return new Date(now.getTime() + total);
  }
  const clock = /\b(\d{1,2})(?::(\d{2}))?\s*(am|pm)\b/i.exec(words) ?? /\b(?:at|until|by)\s+(\d{1,2}):(\d{2})\b()/i.exec(words);
  if (!clock) return null;
  const hour = clock[3] ? Number(clock[1]) % 12 + (/pm/i.test(clock[3]) ? 12 : 0) : Number(clock[1]);
  const at = new Date(now);
  at.setHours(hour, Number(clock[2] ?? 0), 0, 0);
  if (/tomorrow/i.test(words)) at.setDate(now.getDate() + 1);
  else if (at <= now) at.setDate(at.getDate() + 1);
  return at;
}

export function loadState(file) {
  if (!fs.existsSync(file)) return { accounts: {} };
  try { return { accounts: {}, ...JSON.parse(fs.readFileSync(file, 'utf8')) }; }
  catch { return { accounts: {} }; } // no-fallback: an unreadable state file means "nothing known"; the tool then simply tries the action
}

// Written to a temp file and renamed, so another agent never reads half a file.
export function saveState(file, state) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  const temp = `${file}.${process.pid}.tmp`;
  fs.writeFileSync(temp, JSON.stringify(state, null, 2) + '\n');
  fs.renameSync(temp, file);
}

const stillBlocked = (block, now) => block && new Date(block.resetAt).getTime() > now.getTime();

// The blocks of one account that have not reset yet.
export function activeBlocks(entry, now = new Date()) {
  return KINDS.filter(kind => stillBlocked(entry?.blocks?.[kind], now));
}

const isUnknownKey = key => !key || key === UNKNOWN || key.startsWith(UNKNOWN_PREFIX);

// The key an unreadable-list failure is stored under: the first `unknown-<n>` with no active block (an expired one is reused).
function nextUnknownKey(state, now) {
  for (let n = 1; ; n++) {
    const key = UNKNOWN_PREFIX + n;
    if (!activeBlocks(state.accounts[key], now).length) return key;
  }
}

function futureDate(value, now) {
  const date = value ? new Date(value) : null;
  return date && !Number.isNaN(date.getTime()) && date > now ? date : null;
}

export function markBlocked(state, account, kind, { evidence = '', resetText = '', resetAt = '' } = {}, now = new Date()) {
  kind = normalKind(kind);
  if (!KINDS.includes(kind)) throw new Error(`kind must be one of ${KINDS.join(', ')}`);
  const row = typeof account === 'object' && account ? account : parseAccountRow(account);
  const key = isUnknownKey(row.key) ? nextUnknownKey(state, now) : row.key;
  const entry = state.accounts[key] ?? { name: row.name || UNKNOWN, blocks: {} };
  const parsed = futureDate(resetAt, now) ?? parseReset(resetText, now);
  const until = parsed ?? new Date(now.getTime() + DEFAULT_RESET_MS[kind]);
  const before = entry.blocks[kind];
  // A block with an assumed reset that is marked again was tried again and failed again: it is not tried a third time.
  const triedAgain = Boolean(before && !before.resetKnown && stillBlocked(before, now)) && !parsed;
  entry.name = row.name || entry.name;
  entry.blocks[kind] = { at: now.toISOString(), evidence, resetText, resetAt: until.toISOString(), resetKnown: Boolean(parsed), ...(triedAgain ? { triedAgain: true } : {}) };
  state.accounts[key] = entry;
  return entry;
}

// The state key for a name or row text a caller gave: its [key]; else the row (or state entry) with that name; else the current row; else an unknown one.
export function resolveAccount(state, rows, account) {
  const row = typeof account === 'object' && account ? account : parseAccountRow(account);
  if (row.hasKey) return row;
  const wanted = squash(row.name);
  const named = wanted && wanted !== UNKNOWN ? rows.find(r => squash(r.name) === wanted) : null;
  if (named) return named;
  const known = wanted && wanted !== UNKNOWN ? Object.entries(state.accounts).find(([, e]) => squash(e.name) === wanted) : null;
  if (known) return { name: known[1].name, key: known[0], current: false, hasKey: true };
  // A readable list and a name it does not hold: a stale or misspelled name never blocks or clears the current account.
  if (wanted && wanted !== UNKNOWN && rows.length) throw new Error(`unknown account ${row.name}`);
  const current = rows.find(r => r.current);
  return current ?? { name: row.name || UNKNOWN, key: '', current: false, hasKey: false };
}

export function clearBlock(state, account, kind = '', rows = []) {
  const row = resolveAccount(state, rows, account);
  const keys = isUnknownKey(row.key) ? Object.keys(state.accounts).filter(isUnknownKey) : [row.key];
  for (const key of keys) {
    const entry = state.accounts[key];
    if (!entry) continue;
    for (const k of kind ? [normalKind(kind)] : KINDS) delete entry.blocks[k];
    if (!Object.keys(entry.blocks).length) delete state.accounts[key];
  }
}

const describeBlock = (kind, block) =>
  `blocked ${kind} since ${block.at}, ${block.evidence || 'no message'}, resets ${block.resetText || block.resetAt}${block.resetKnown ? '' : ' (time not given, assumed)'}`;

export function describeAccount(row, entry, now = new Date()) {
  const kinds = activeBlocks(entry, now);
  return `${row.name || UNKNOWN}: ${kinds.length ? kinds.map(k => describeBlock(k, entry.blocks[k])).join('; ') : 'ok'}`;
}

const blockedFor = (entry, need, now) => activeBlocks(entry, now).some(kind => need.includes(kind));

// Blocks that are only assumed (ChatGPT gave no time) and have not been tried again yet: the account is tried once more before the picture stops.
function retryCandidate(rows, state, need, now) {
  const retriable = rows.filter(r => {
    const blocks = activeBlocks(state.accounts[r.key], now).filter(kind => need.includes(kind)).map(kind => state.accounts[r.key].blocks[kind]);
    return blocks.length && blocks.every(b => !b.resetKnown && !b.triedAgain);
  });
  const oldest = block => Math.min(...need.filter(k => stillBlocked(block?.[k], now)).map(k => new Date(block[k].at).getTime()));
  return retriable.sort((a, b) => oldest(state.accounts[a.key].blocks) - oldest(state.accounts[b.key].blocks))[0];
}

// An account list that could not be read: the failures so far, kept under `unknown-<n>`; two of them end the picture.
function pickUnreadable(state, need, now) {
  const failed = Object.entries(state.accounts).filter(([key, e]) => key.startsWith(UNKNOWN_PREFIX) && blockedFor(e, need, now));
  if (failed.length < UNREADABLE_CAP) return { action: 'USE', text: `USE ${UNKNOWN}` };
  return { action: 'NONE', text: `NONE LEFT: ${failed.map(([key, e]) => describeAccount({ name: `${UNKNOWN} (${key})` }, e, now)).join(' / ')}` };
}

// The decision before drawing (and after a failed action, once it is marked): use the current account, switch to a not-blocked one, or stop.
export function pick(state, accountsLine, need, now = new Date()) {
  const rows = parseAccountsLine(accountsLine);
  const current = rows.find(r => r.current);
  if (!rows.length || !current) return pickUnreadable(state, need, now);
  const blocked = rows.filter(r => blockedFor(state.accounts[r.key], need, now));
  if (!blocked.includes(current)) return { action: 'USE', text: `USE ${current.name} [${current.key}]` };
  if (blocked.length < rows.length) return { action: 'SWITCH', text: `SWITCH tried=${JSON.stringify(blocked.map(r => r.key))}` };
  const again = retryCandidate(rows, state, need, now);
  if (again === current) return { action: 'USE', text: `USE ${current.name} [${current.key}]` };
  if (again) return { action: 'SWITCH', text: `SWITCH tried=${JSON.stringify(rows.filter(r => r !== again).map(r => r.key))}` };
  return { action: 'NONE', text: `NONE LEFT: ${rows.map(r => describeAccount(r, state.accounts[r.key], now)).join(' / ')}` };
}

// The line the illustrator relays word for word: one entry per listed account and each block it has (only the kinds the picture needs, when --need is given).
export function report(state, accountsLine, now = new Date(), need = KINDS) {
  const rows = parseAccountsLine(accountsLine);
  const listed = rows.length ? rows : Object.entries(state.accounts).map(([key, e]) => ({ name: e.name, key }));
  const parts = listed.flatMap(r => activeBlocks(state.accounts[r.key], now).filter(kind => need.includes(kind)).map(kind => {
    const b = state.accounts[r.key].blocks[kind];
    return `${kind} ${r.name}: ${b.evidence || 'no message'}, resets ${b.resetText || b.resetAt}`;
  }));
  return parts.length ? `LIMIT ${parts.join(' / ')}` : 'LIMIT none recorded';
}

export function listLines(state, now = new Date()) {
  const entries = Object.entries(state.accounts);
  return entries.length ? entries.map(([key, e]) => describeAccount({ name: e.name, key }, e, now)) : ['no account known yet'];
}

function parseArgs(args) {
  const out = { _: [] };
  for (let i = 0; i < args.length; i++) {
    if (args[i].startsWith('--')) out[args[i].slice(2)] = args[++i] ?? '';
    else out._.push(args[i]);
  }
  return out;
}

const needOf = value => String(value || KINDS.join(',')).split(',').map(s => normalKind(s)).filter(k => KINDS.includes(k));

function stateFile(opts) {
  const file = path.resolve(opts.file || process.env.CHATGPT_ACCOUNTS_FILE || DEFAULT_STATE_FILE);
  if (isPrimaryCheckout(path.dirname(file))) throw new Error(`the state file ${file} would be inside the primary checkout; use ${DEFAULT_STATE_FILE}`);
  return file;
}

function changeState(verb, opts, state, now) {
  const rows = parseAccountsLine(opts.accounts);
  const account = resolveAccount(state, rows, opts.account ?? '');
  if (verb === 'mark') markBlocked(state, account, opts.kind, { evidence: opts.evidence, resetText: opts['reset-text'], resetAt: opts['reset-at'] }, now);
  else clearBlock(state, account, opts.kind, rows);
  return `${verb === 'mark' ? 'MARKED' : 'CLEARED'} ${account.name || UNKNOWN}${account.hasKey ? ` [${account.key}]` : ''}`;
}

export function run(args, now = new Date()) {
  const opts = parseArgs(args);
  const file = stateFile(opts);
  const state = loadState(file);
  const verb = opts._[0];
  if (verb === 'pick') return pick(state, opts.accounts, needOf(opts.need), now).text;
  if (verb === 'report') return report(state, opts.accounts, now, needOf(opts.need));
  if (verb === 'list') return listLines(state, now).join('\n');
  if (verb === 'mark' || verb === 'ok') {
    const answer = changeState(verb, opts, state, now);
    saveState(file, state);
    return answer;
  }
  throw new Error('usage: chatgpt-accounts.mjs pick|mark|ok|list|report ...');
}

const isEntryScript = process.argv[1] && fileURLToPath(import.meta.url) === path.resolve(process.argv[1]);
if (isEntryScript) {
  try { console.log(run(process.argv.slice(2))); }
  catch (err) { console.log(`FAIL ${err.message}`); process.exit(1); }
}
