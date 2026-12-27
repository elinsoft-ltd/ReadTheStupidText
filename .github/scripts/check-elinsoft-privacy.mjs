// Slice 737: the privacy page the stores link (elinsoft.co.uk/dino/privacy) must say what site/dino/privacy.html says.
// Compares the effective date and the visible body text, paragraph by paragraph; the first difference is named and exits 1.
// Usage: node .github/scripts/check-elinsoft-privacy.mjs [live-url-or-local-html-file]
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

export const LIVE_URL = 'https://elinsoft.co.uk/dino/privacy';
const OUR_FILE = 'site/dino/privacy.html';
const SHOW = 160;
// The job limit is 5 minutes; one signal covers the wait for the answer and the reading of the body (AbortSignal.timeout, Node docs).
export const LIVE_TIMEOUT_MS = 30_000;
const NAMED = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: ' ', mdash: '—', ndash: '–', rsquo: '’', lsquo: '‘', ldquo: '“', rdquo: '”', hellip: '…', copy: '©' };

export function decodeEntities(text) {
    return text.replace(/&(#x[0-9a-f]+|#\d+|[a-z][a-z0-9]*);/gi, (all, name) => {
        if (name[0] === '#') {
            const code = name[1].toLowerCase() === 'x' ? parseInt(name.slice(2), 16) : parseInt(name.slice(1), 10);
            return Number.isFinite(code) ? String.fromCodePoint(code) : all;
        }
        return NAMED[name.toLowerCase()] ?? all;
    });
}

function tidy(html) {
    return decodeEntities(html.replace(/<[^>]*>/g, '')).replace(/\s+/g, ' ').trim();
}

function dropNonText(html) {
    return html.replace(/<!--[\s\S]*?-->/g, '').replace(/<(script|style|footer|nav|header)\b[\s\S]*?<\/\1>/gi, '');
}

function ourRegion(html) {
    const body = /<body\b[^>]*>([\s\S]*?)<\/body>/i.exec(html);
    return body ? body[1] : html;
}

// The text of the div with class "prose": from its open tag to its matching close tag.
function proseRegion(html) {
    const open = /<div\b[^>]*\bclass="[^"]*\bprose\b[^"]*"[^>]*>/i.exec(html);
    if (!open) return null;
    const tags = /<(\/?)div\b[^>]*>/gi;
    tags.lastIndex = open.index + open[0].length;
    for (let depth = 1, m; (m = tags.exec(html)); ) {
        depth += m[1] ? -1 : 1;
        if (depth === 0) return html.slice(open.index + open[0].length, m.index);
    }
    return html.slice(open.index + open[0].length);
}

export function extractPolicy(html, { prose = false } = {}) {
    const region = prose ? proseRegion(html) : ourRegion(html);
    if (region === null) return { date: null, paragraphs: [] };
    const cleaned = dropNonText(region).replace(/<h1\b[\s\S]*?<\/h1>/gi, ' ');
    const blocks = cleaned.split(/<\/?(?:h[1-6]|p|li|ul|ol|div|section|article|br|hr|blockquote|table|tr)\b[^>]*>/i).map(tidy).filter(Boolean);
    const dateRow = blocks.findIndex((b) => /^effective date:/i.test(b));
    const date = dateRow < 0 ? null : blocks[dateRow].replace(/^effective date:\s*/i, '');
    return { date, paragraphs: blocks.filter((_, i) => i !== dateRow) };
}

// Astro drops the line break before some links, so whitespace alone never counts as a difference.
const squash = (text) => text?.replace(/\s+/g, '');
const shorten = (text) => (text === undefined ? '(none)' : text.length > SHOW ? `${text.slice(0, SHOW)}…` : text);

export function comparePolicies(ours, live) {
    if (ours.paragraphs.length === 0) return { ok: false, message: 'no policy text found in the repo page' };
    if (live.paragraphs.length === 0) return { ok: false, message: 'no policy text found in the live page' };
    if (squash(ours.date) !== squash(live.date)) return { ok: false, message: `effective date differs: repo "${ours.date}", live "${live.date}"` };
    const count = Math.max(ours.paragraphs.length, live.paragraphs.length);
    for (let i = 0; i < count; i++) {
        if (squash(ours.paragraphs[i]) !== squash(live.paragraphs[i])) {
            return { ok: false, message: `paragraph ${i + 1} differs:\n  repo: ${shorten(ours.paragraphs[i])}\n  live: ${shorten(live.paragraphs[i])}` };
        }
    }
    return { ok: true, message: `in step: ${ours.paragraphs.length} paragraphs, effective date ${ours.date}` };
}

async function loadLive(source, timeoutMs) {
    if (!/^https?:\/\//i.test(source)) return readFileSync(source, 'utf8');
    try {
        const response = await fetch(source, { signal: AbortSignal.timeout(timeoutMs) });
        if (response.status !== 200) throw new Error(`${source} answered ${response.status}`);
        return await response.text();
    } catch (error) {
        if (error?.name === 'TimeoutError') throw new Error(`${source} did not finish answering within ${timeoutMs} ms`);
        throw error;
    }
}

export async function main(argv, timeoutMs = LIVE_TIMEOUT_MS) {
    const source = argv[0] ?? LIVE_URL;
    try {
        const ours = extractPolicy(readFileSync(OUR_FILE, 'utf8'));
        const live = extractPolicy(await loadLive(source, timeoutMs), { prose: true });
        const result = comparePolicies(ours, live);
        console.log(result.ok ? result.message : `privacy page out of step with ${source}: ${result.message}`);
        return result.ok ? 0 : 1;
    } catch (error) {
        console.error(`privacy check failed: ${error.message}`);
        return 1;
    }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) process.exitCode = await main(process.argv.slice(2));
