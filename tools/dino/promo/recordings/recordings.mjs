// Slice 671 C7 (Decision 28): the shared folder of saved app recordings. Every video that needs an app page looks here first;
// a recording younger than 24 hours is reused (the page is not recorded again), an older one is recorded again and replaced.
// Only the owner's own words ("record it again", "keep using the old one") change that.
//   node recordings.mjs check <id> [--hours 24]        exit 0 fresh (prints the file), 1 stale or missing (prints why), 2 usage
//   node recordings.mjs list                            every recording with its age
//   node recordings.mjs add <id> <file.mp4> --flow <name> --screen 1080x1920 --language en --app "<version/build>" [--recorded <ISO time>] [--actions "name:from-to,..."] [--note "..."]
// The file is copied to <id>.mp4 next to index.json (the recorder's own file, kept as it came: frames only where the screen changed, so convert with fps=30 before cutting).
import { copyFileSync, existsSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
export const INDEX_FILE = join(HERE, 'index.json');
export const MAX_HOURS = 24;
export const CLOCK_SLACK_MS = 120000; // a recorded time up to 2 minutes ahead of this clock is accepted (clock drift)

// Pure: the index as parsed, or an Error saying why it cannot be used (a half-written file must never be treated as "no recordings").
export function validateIndex(index) {
  if (!index || typeof index !== 'object' || !Array.isArray(index.recordings)) throw new Error('index.json is unreadable: it has no "recordings" list');
  for (const r of index.recordings) {
    if (!r || typeof r.id !== 'string' || typeof r.file !== 'string' || typeof r.recordedAt !== 'string') throw new Error('index.json is unreadable: an entry lacks id, file or recordedAt');
  }
  return index;
}

export function loadIndex(path = INDEX_FILE) {
  if (!existsSync(path)) return { recordings: [] };
  let parsed;
  try { parsed = JSON.parse(readFileSync(path, 'utf8')); } catch (e) { throw new Error(`index.json is unreadable: ${e.message}`); }
  return validateIndex(parsed);
}

export function ageHours(entry, now = new Date()) {
  return (now.getTime() - new Date(entry.recordedAt).getTime()) / 3600000;
}

// Pure: the verdict for one page: { status: 'fresh' | 'stale' | 'missing', reason?, entry?, ageHours? }.
// A recording whose mp4 is gone is missing; a recorded time that does not parse or lies in the future is never fresh.
export function check(index, id, now = new Date(), maxHours = MAX_HOURS, fileExists = () => true) {
  const entry = index.recordings.find((r) => r.id === id);
  if (!entry) return { status: 'missing', reason: 'no recording' };
  if (!fileExists(entry)) return { status: 'missing', reason: `the file ${entry.file} is not on disk`, entry };
  const age = ageHours(entry, now);
  if (!Number.isFinite(age)) return { status: 'stale', reason: 'its recorded time does not parse', entry, ageHours: age };
  if (age * 3600000 < -CLOCK_SLACK_MS) return { status: 'stale', reason: 'its recorded time is in the future', entry, ageHours: age };
  return { status: age < maxHours ? 'fresh' : 'stale', entry, ageHours: age };
}

// Pure: the recorded time as an ISO string; an unparsable or future time throws.
export function normaliseRecorded(text, now = new Date()) {
  if (text === undefined) return now.toISOString();
  const t = new Date(text);
  if (Number.isNaN(t.getTime())) throw new Error(`--recorded "${text}" is not a time`);
  if (t.getTime() > now.getTime() + CLOCK_SLACK_MS) throw new Error(`--recorded "${text}" is in the future`);
  return t.toISOString();
}

// Pure: "scroll:5.3-11.4,untick:22.4-23" -> [{ name, from, to }].
export function parseActions(text) {
  if (!text) return [];
  return text.split(',').map((part) => {
    const m = /^([^:]+):([\d.]+)-([\d.]+)$/.exec(part.trim());
    if (!m) throw new Error(`bad action "${part}" (use name:from-to)`);
    return { name: m[1], from: Number(m[2]), to: Number(m[3]) };
  });
}

// Pure: the index with this entry added; an older entry of the same page is replaced.
export function withEntry(index, entry) {
  return { recordings: [...index.recordings.filter((r) => r.id !== entry.id), entry].sort((a, b) => a.id.localeCompare(b.id)) };
}

function parseFlags(args) {
  const flags = {};
  for (let i = 0; i < args.length; i += 2) {
    if (!args[i].startsWith('--')) throw new Error(`unexpected "${args[i]}"`);
    flags[args[i].slice(2)] = args[i + 1];
  }
  return flags;
}

// The index is read and checked first; the new mp4 and the new index are written to temporary names and renamed in place only when both are ready,
// so a bad index or a failed copy leaves every earlier recording and the index as they were.
export function add(id, file, flags, dir = HERE, now = new Date()) {
  for (const need of ['flow', 'screen', 'language', 'app']) if (!flags[need]) throw new Error(`--${need} is required`);
  const indexFile = join(dir, 'index.json');
  const index = loadIndex(indexFile);
  const entry = {
    id,
    file: `${id}.mp4`,
    flow: flags.flow,
    screen: flags.screen,
    language: flags.language,
    app: flags.app,
    recordedAt: normaliseRecorded(flags.recorded, now),
    actions: parseActions(flags.actions),
    note: flags.note ?? '',
  };
  const tmpVideo = join(dir, `${entry.file}.tmp`);
  const tmpIndex = `${indexFile}.tmp`;
  copyFileSync(file, tmpVideo);
  writeFileSync(tmpIndex, `${JSON.stringify(withEntry(index, entry), null, 2)}\n`);
  renameSync(tmpVideo, join(dir, entry.file));
  renameSync(tmpIndex, indexFile);
  return entry;
}

// The `check` command: prints the verdict, returns the exit code (0 fresh, 1 anything else).
function checkCommand(id, flags) {
  const limit = flags.hours ? Number(flags.hours) : MAX_HOURS;
  let index;
  try { index = loadIndex(); } catch (e) { console.log(`unreadable: ${e.message}; fix or restore index.json, then record again`); return 1; }
  const verdict = check(index, id, new Date(), limit, (entry) => existsSync(join(HERE, entry.file)));
  if (verdict.status === 'missing') { console.log(`missing: "${id}": ${verdict.reason}; record it`); return 1; }
  const age = verdict.ageHours.toFixed(1);
  if (verdict.status === 'stale') { console.log(`stale: "${id}" is ${age} h old${verdict.reason ? ` (${verdict.reason})` : ` (over ${limit} h)`}; record it again and replace it`); return 1; }
  console.log(`fresh: "${id}" is ${age} h old, reuse ${join(HERE, verdict.entry.file)}`);
  return 0;
}

function main(argv) {
  const [cmd, id, file, ...rest] = argv;
  if (cmd === 'check' && id) {
    return checkCommand(id, parseFlags([file, ...rest].filter((x) => x !== undefined)));
  }
  if (cmd === 'list') {
    for (const r of loadIndex().recordings) console.log(`${r.id}\t${ageHours(r).toFixed(1)} h\t${r.screen}\t${r.language}\t${r.flow}\t${r.file}`);
    return 0;
  }
  if (cmd === 'add' && id && file) {
    const entry = add(id, file, parseFlags(rest));
    console.log(`saved ${entry.file} (${entry.recordedAt})`);
    return 0;
  }
  console.error('usage: recordings.mjs check <id> | list | add <id> <file.mp4> --flow F --screen WxH --language L --app V [--recorded ISO] [--actions "name:a-b,..."] [--note T]');
  return 2;
}

if (isEntryPoint(import.meta.url)) {
  try { process.exitCode = main(process.argv.slice(2)); } catch (e) { console.error(e.message); process.exitCode = 2; }
}
