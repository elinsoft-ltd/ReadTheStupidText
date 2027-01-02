#!/usr/bin/env node
/**
 * Cleans the msstore CLI's output before any of it reaches the Actions log (Slice 783 item 1).
 * The verbose output holds the package upload address (a long address with a query string, wrapped over several lines)
 * and the submission JSON of a successful `update` holds `FileUploadUrl`; neither may be printed.
 * store-submit.yml writes the raw output to a file, never to the log, and prints it only through `clean`.
 *
 * Usage: node msstore-output.mjs clean --file <log>   prints the log with every address and secret removed
 *        node msstore-output.mjs reason --file <log>  prints line 1: the lines that name the reason (cleaned), line 2: submission ids
 * A failing cleaner prints a fixed notice, never the raw text.
 */
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

export const LINK_REMOVED = '[link removed]';
export const VALUE_REMOVED = '[removed]';
export const WITHHELD = '[output withheld: the cleaner failed, read nothing from this step]';

const ESC = String.fromCharCode(27);
const COLOUR_RE = new RegExp(`${ESC}\\[[0-9;]*[A-Za-z]`, 'g');
// The one address model: an address holds no whitespace, quote or <>. Any scheme, so one cut as `ht` / `tps://...` is caught too.
const URL_RE = /[A-Za-z0-9+.-]*:\/\/[^\s"'<>]*/g;
const ENDS_IN_ADDRESS_RE = /(?::\/\/[^\s"'<>]*|\bhttps?:?\/?)\s*$/; // case-sensitive: a line ending in the word HTTP is not a cut address
const CONTINUATION_RE = /^\s*[^\s"'<>]*/;
const WORD_RE = /[^\s"'<>]+/g;
const QUERY_PIECE_RE = /%[0-9A-Fa-f]{2}|[?&][\w-]+=/;
const LONG_RUN_RE = /[A-Za-z0-9+/=_%-]{40,}/g; // a GUID (36) stays
// Long names also match inside a longer name (`MSSTORE_CLIENT_SECRET`, `sastoken`); the short SAS names only as whole names.
const SECRET_NAME = '(?:[\\w-]*(?:secret|token|password|pwd|signature|credential|authorization|fileuploadurl)[\\w-]*|\\b(?:sig|sv|se|sp|sr|st|spr|skoid|sktid|key))';
// A value may start with { or [, but a bracket alone before the line end is JSON structure.
const SECRET_PAIR_RE = new RegExp(`(${SECRET_NAME}\\\\?["']?\\s*[:=]\\s*)(\\\\?["']?)(?![{\\[]\\s*$|\\[link removed\\])[^\\s"'&,]+`, 'gim');
const BEARER_RE = /\b(Bearer|Basic)\s+[A-Za-z0-9._~+/=-]{8,}/gi;
const JWT_RE = /\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]*)?/g;
// `API said`: an address ending on the line before takes the first word, `Ingestion`, with it.
const KEY_LINE_RE = /Ingestion API|API said|can only update|in-progress submission|"?(?:message|details|code|target)"?\s*:/i;
// Slice 839 E: a failed read of the application. Only a 4xx or 5xx status counts (a 2xx line is every good call); these lines are kept
// after the lines above and at most MAX_FAULT_LINES of them, so many of them never push out the `API said` or `Ingestion API` line.
const FAULT_LINE_RE = /HTTP response headers after \d+ms - [45]\d\d\b|Could not retrieve your application/i; // no leading "Received": an address ending the line above takes that first word (redactUrls)
const MAX_KEY_LINES = 6;
const MAX_FAULT_LINES = 2;
const GENERIC_LINE_RE =/exception|error|fail/i;
const SUBMISSION_ID_RE = /[0-9A-Z]{12}\/submissions\/\d+/g;

/**
 * Replaces every address and never drops a line. An address that reaches the end of a line goes on with exactly the leading run of
 * address characters on the next one, and further only when that run ends that line too. A blank line ends it.
 * Accepted: when an address really ended at a line end, the next line loses its first word, and only that (a one-word line is
 * emptied, so the line after it loses its first word too).
 */
export function redactUrls(text) {
  let inUrl = false;
  return text.split(/\r\n|\r|\n/).map((line) => {
    let rest = line;
    if (inUrl && line.trim() !== '') {
      rest = line.replace(CONTINUATION_RE, '');
      if (rest.trim() === '') return '';
    }
    inUrl = ENDS_IN_ADDRESS_RE.test(rest);
    return rest.replace(URL_RE, LINK_REMOVED);
  }).join('\n');
}

/** Removes colours and addresses, then (by word, never by line) query pieces, tokens, long opaque runs and values of secret-like names. */
export function cleanOutput(text) {
  return redactUrls(text.replace(COLOUR_RE, ''))
    .replace(WORD_RE, (word) => (QUERY_PIECE_RE.test(word) ? VALUE_REMOVED : word))
    .replace(BEARER_RE, `$1 ${VALUE_REMOVED}`)
    .replace(JWT_RE, VALUE_REMOVED)
    .replace(LONG_RUN_RE, VALUE_REMOVED)
    .replace(SECRET_PAIR_RE, `$1$2${VALUE_REMOVED}`);
}

const clip = (s) => (s.length > 300 ? `${s.slice(0, 300)}...` : s);
const unique = (xs) => [...new Set(xs)];

/** { reason, links }: the lines that name the real reason (cleaned, at most 6) then a few generic error lines (at most 4); `links` are the submission ids the CLI printed. */
export function publishReason(raw) {
  const lines = cleanOutput(raw).split('\n').map((l) => l.trim());
  const primary = unique(lines.filter((l) => KEY_LINE_RE.test(l)));
  const faults = unique(lines.filter((l) => FAULT_LINE_RE.test(l) && !primary.includes(l))).slice(0, MAX_FAULT_LINES);
  const key = [...primary.slice(0, MAX_KEY_LINES - faults.length), ...faults];
  const generic = unique(lines.filter((l) => GENERIC_LINE_RE.test(l) && !key.includes(l))).slice(0, 4);
  const reason = [...key, ...generic].map(clip).join(' | ');
  const links = unique(raw.match(SUBMISSION_ID_RE) ?? []).join(', ');
  return { reason: reason || 'no error line in the CLI output', links: links || 'none printed' };
}

function main(argv) {
  const [cmd, flag, file] = argv;
  try {
    if (flag !== '--file' || !file) throw new Error('usage');
    const raw = readFileSync(file, 'utf8');
    if (cmd === 'clean') console.log(cleanOutput(raw));
    else if (cmd === 'reason') { const r = publishReason(raw); console.log(r.reason); console.log(r.links); }
    else throw new Error('usage');
  } catch {
    console.log(WITHHELD);
    if (cmd === 'reason') console.log('none printed');
  }
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) main(process.argv.slice(2));
