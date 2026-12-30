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
const URL_RE = /https?:\/\/\S*/gi;
const PARTIAL_SCHEME_AT_END = /\bhttps?:?\/{0,2}$/i;
const SECRET_NAMES = 'sig|sv|se|sp|sr|st|spr|skoid|sktid|token|access_token|accesstoken|sastoken|key|secret|client_secret|clientsecret|password|pwd|authorization|fileuploadurl|x-amz-signature|x-amz-credential';
const SECRET_PAIR_RE = new RegExp(`(\\b(?:${SECRET_NAMES})["']?\\s*[:=]\\s*)(["']?)[^\\s"'&,{\\[]+`, 'gi');
const BEARER_RE = /\b(Bearer|Basic)\s+[A-Za-z0-9._~+/=-]{8,}/gi;
const JWT_RE = /\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]+(?:\.[A-Za-z0-9_-]*)?/g;
const KEY_LINE_RE = /Ingestion API|can only update|in-progress submission|"?(?:message|details|code|target)"?\s*:/i;
const GENERIC_LINE_RE = /exception|error|fail/i;
const ADDRESS_MATERIAL_RE = /:\/\/|[?&]\w+=|%[0-9A-Fa-f]{2}|[A-Za-z0-9%+/=_-]{30,}/;
const SUBMISSION_ID_RE = /[0-9A-Z]{12}\/submissions\/\d+/g;

/** True when the line's last word is an address that does not end in a closing quote (a JSON value `"https://...",` is complete; a wrapped one is cut mid-word). */
function endsInsideAddress(line) {
  const token = /\S*https?:\/\/\S*\s*$/i.exec(line);
  return token !== null && !/["'],?\s*$/.test(token[0]);
}

/** Removes every address, also one wrapped over several lines: after a line that ends inside an address, every line up to the next blank line is dropped (a wrapped tail can hold spaces or be cut inside a key). */
export function redactUrls(text) {
  const out = [];
  let inUrl = false;
  for (const line of text.split(/\r?\n/)) {
    if (inUrl && line.trim() !== '') continue;
    const replaced = line.replace(URL_RE, LINK_REMOVED);
    inUrl = replaced !== line ? endsInsideAddress(line) : PARTIAL_SCHEME_AT_END.test(line);
    out.push(replaced);
  }
  return out.join('\n');
}

/** Removes colours, addresses, bearer tokens, web tokens and `name=value` / `"name": "value"` pairs of secret-like names. */
export function cleanOutput(text) {
  const plain = text.replace(new RegExp(`${ESC}\\[[0-9;]*[A-Za-z]`, 'g'), '');
  return redactUrls(plain)
    .replace(BEARER_RE, `$1 ${VALUE_REMOVED}`)
    .replace(JWT_RE, VALUE_REMOVED)
    .replace(SECRET_PAIR_RE, `$1$2${VALUE_REMOVED}`);
}

const clip = (s) => (s.length > 300 ? `${s.slice(0, 300)}...` : s);
const unique = (xs) => [...new Set(xs)];

/**
 * The lines the reason is picked from. The log cleaner drops whole blocks after an address; the reason must still find its lines there, so it reads
 * the raw lines one by one and skips any that can hold address material (an address, a query pair, a percent code, a long opaque word), then cleans the rest.
 */
function reasonCandidates(raw) {
  const plain = raw.replace(new RegExp(`${ESC}\\[[0-9;]*[A-Za-z]`, 'g'), '');
  return plain.split(/\r?\n/).map((l) => l.trim()).filter((l) => !ADDRESS_MATERIAL_RE.test(l)).map(cleanOutput);
}

/** { reason, links }: the lines that name the real reason (cleaned, at most 6) then a few generic error lines (at most 4); `links` are the submission ids the CLI printed. */
export function publishReason(raw) {
  const lines = reasonCandidates(raw);
  const key = unique(lines.filter((l) => KEY_LINE_RE.test(l))).slice(0, 6);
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
