// Slice 621 item 35: a fast static check that every id and text a Maestro flow asserts or taps exists in the app code
// or the test-store fixture, so a new flow that names a missing id fails here in a second, before any review round or device run.
//   node tools/phone/check-flow-ids.mjs [flow.yaml ...] [--all] [--root <repo>]
// With no file it checks the flows added or changed against origin/main under .maestro; --all checks every flow.
// Exit 0 = every checked id/text found, 1 = something is missing (each printed as file:line kind value), 2 = bad usage.
// What counts as found: an id appears as a whole word in src (an `AutomationId`, a constant) or the fixtures, or is the
// `<prefix>-<suffix>` form of a built id whose `<prefix>-` is in the code; a text appears as a substring of src, the fixtures or content strings.
// Values that hold regex syntax, a Maestro variable (`${...}`) or are empty are skipped and counted, never guessed at.
import { readFileSync, readdirSync, statSync, existsSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { join, relative, resolve, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../dino/music/music-lib.mjs';

export const SOURCE_DIRS = ['src', 'content', 'tools/emulator/fixtures', 'tools/phone/fixtures'];
export const SOURCE_EXTENSIONS = ['.cs', '.xaml', '.json', '.resx', '.strings', '.txt', '.md'];
const FLOW_DIR = '.maestro';
const SKIP_DIRS = new Set(['node_modules', 'bin', 'obj', '.git']);
const TEXT_COMMANDS = ['tapOn', 'assertVisible', 'assertNotVisible', 'scrollUntilVisible', 'longPressOn', 'doubleTapOn'];   // not inputText: typed text is never on-screen text in the app code
const REGEX_CHARS = /[.*+?^${}()|[\]\\]/;
const KEY_VALUE = /^\s*(?:-\s*)?(id|text):\s*(.*?)\s*$/;
const SCALAR_COMMAND = new RegExp(`^\\s*-\\s*(${TEXT_COMMANDS.join('|')}):\\s*(\\S.*?)\\s*$`);

function unquote(raw) {
  const value = raw.replace(/\s+#.*$/, '').trim();
  const quoted = value.match(/^(["'])(.*)\1$/);
  return quoted ? quoted[2] : value;
}

// A system id (`android:id/button2`) or a log marker (`pack:pack_failed`) is not app code; a regex or variable value cannot be looked up.
// A `<Something>NeverShown`, `VideoHold` or `HoldForShot` id is the flows' own sentinel for a timed wait that must run out.
const SENTINEL_ID = /(?:NeverShown|^VideoHold|^HoldForShot)$/;

function isCheckable(value) {
  return value.length > 0 && !REGEX_CHARS.test(value) && !value.includes(':') && !SENTINEL_ID.test(value);
}

// Slice 703 C3: an absence check on an id no code defines can never fail, so ids under notVisible are looked up too. These ids may be absent from the code and still be checked for absence.
export const ALLOWED_ABSENT_IDS = new Set([
  // Removed on purpose; a flow asserts they stay gone.
  'BookSheetEdit',
  'ShelfNewBadge', 'ShelfLockMark',   // the shelf's "New" badge and lock mark (Slice 775 C1), removed by Slice 805: shelf-new-books.yaml asserts they stay gone
  'OnboardingLanguage-en', 'OnboardingLanguage-sv',   // the listen step's language bar (Slice 418)
]);

/** Every `id:` / `text:` entry and every `- tapOn: Some text` scalar of a flow, with its line. A comment line gives nothing. Under notVisible only ids are kept, marked `absent`. */
export function parseFlow(yamlText) {
  const entries = [];
  let negativeIndent = -1;
  yamlText.split(/\r?\n/).forEach((line, index) => {
    if (/^\s*#/.test(line) || !line.trim()) return;
    const indent = line.search(/\S/);
    if (negativeIndent >= 0 && indent > negativeIndent) {   // inside a notVisible block: a text is meant to be absent, an id must still exist
      const absent = line.match(KEY_VALUE);
      if (absent?.[1] === 'id') entries.push({ kind: 'id', value: unquote(absent[2]), line: index + 1, absent: true });
      return;
    }
    negativeIndent = -1;
    if (/^\s*(?:-\s*)?(?:notVisible|assertNotVisible):/.test(line)) { negativeIndent = indent; return; }
    const pair = line.match(KEY_VALUE);
    const scalar = pair ? null : line.match(SCALAR_COMMAND);
    if (pair) entries.push({ kind: pair[1], value: unquote(pair[2]), line: index + 1 });
    else if (scalar && !/^(?:point|id|text|visible|notVisible|element)$/.test(scalar[2])) entries.push({ kind: 'text', value: unquote(scalar[2]), line: index + 1 });
  });
  return entries;
}

function wordPattern(value) {
  return new RegExp(`(?<![A-Za-z0-9_])${value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}(?![A-Za-z0-9_])`);
}

/**
 * `FilterChipKidsFavourite` from `AutomationId = "FilterChip" + name`: the literal must be the start of an AutomationId, the added part starts a new word
 * (a capital or a digit) and is a value the code can really add: it stands in the corpus as a whole word (a string literal, an enum member or a name passed
 * there), so a misspelled ending is reported (Slice 750 part F).
 */
function isBuiltFromName(id, corpus) {
  const cuts = [...id.matchAll(/(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Za-z])(?=\d)/g)].map((match) => match.index);
  // The literal may be one arm of a condition, `AutomationId = (panel ? "FilterPanel" : "FilterSheet") + name` (Slice 750 part P).
  const literal = (prefix) => `(?:"${prefix}"|\\([^()"]*\\?\\s*"${prefix}"\\s*:\\s*"[^"]*"\\s*\\)|\\([^()"]*\\?\\s*"[^"]*"\\s*:\\s*"${prefix}"\\s*\\))`;
  return cuts.some((cut) => new RegExp(`AutomationId\\s*=\\s*${literal(id.slice(0, cut))}\\s*\\+`).test(corpus) && wordPattern(id.slice(cut)).test(corpus));
}

/** `NewBooksCover-4` from `const string CoverId = "NewBooksCover-"` and `CoverId + index`. */
function isBuiltFromConstant(prefix, corpus) {
  return [...corpus.matchAll(new RegExp(`(\\w+)\\s*=\\s*"${prefix}"`, 'g'))].some((match) => new RegExp(`\\b${match[1]}\\s*\\+`).test(corpus));
}

/**
 * True when the id is a whole word in the corpus. The one exception is an id the code builds (`ShelfAudioCard-sv`): its
 * `ShelfAudioCard-` prefix must be a string literal that the code then extends (`"ShelfAudioCard-" + code`, `$"ShelfAudioCard-{code}"`,
 * `"ShelfAudioCard-{0}"`, or one of the two forms above), so a misspelled or removed id whose prefix merely appears somewhere is still reported.
 */
export function idExists(id, corpus) {
  if (wordPattern(id).test(corpus) || isBuiltFromName(id, corpus)) return true;
  const cut = Math.max(id.lastIndexOf('-'), id.lastIndexOf('_'));
  if (cut <= 0) return false;
  const prefix = id.slice(0, cut + 1).replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  if (new RegExp(`${prefix}(?:"\\s*\\+|\\{|"\\s*,)|Prefix\\s*=\\s*\\$?"${prefix}"`).test(corpus)) return true;   // the last form: a `const string CardIdPrefix = "ShelfAudioCard-"` the code appends to
  return isBuiltFromConstant(prefix, corpus);
}

// Case-insensitive (a label may be upper-cased on screen) and with curly quotes folded to straight ones.
const foldText = (value) => value.toLowerCase().replace(/[‘’]/g, "'");

let foldedCache = { source: null, folded: '', formats: [] };

// A resource value with a placeholder ("Save {0}%") reaches the screen filled in ("Save 37%"): such a value is kept as a pattern.
const RESOURCE_FORMAT = /<value>([^<]*\{\d+\}[^<]*)<\/value>/g;

function formatPatterns(folded) {
  return [...folded.matchAll(RESOURCE_FORMAT)].map((match) => new RegExp(`^${match[1].replace(/[.*+?^$()|[\]\\]/g, '\\$&').replace(/\{\d+\}/g, '.+')}$`));
}

export function textExists(text, corpus) {
  if (foldedCache.source !== corpus) { const folded = foldText(corpus); foldedCache = { source: corpus, folded, formats: formatPatterns(folded) }; }
  const { folded, formats } = foldedCache;
  if (formats.some((pattern) => pattern.test(foldText(text)))) return true;   // Slice 668 item 17: "Save 37%" matches `Save {0}%`
  return [text, text.replace(/&/g, '&amp;'), text.replace(/'/g, '&apos;')].some((variant) => folded.includes(foldText(variant)));
}

/** The entries of one flow that are missing from the corpus, plus how many were skipped (regex or variable values). An id under notVisible is looked up in `absentCorpus`. */
export function checkFlow(yamlText, corpus, absentCorpus = corpus) {
  const missing = [];
  let skipped = 0;
  for (const entry of parseFlow(yamlText)) {
    if (!isCheckable(entry.value)) { skipped++; continue; }
    if (entry.absent && ALLOWED_ABSENT_IDS.has(entry.value)) continue;
    const found = entry.kind === 'id' ? idExists(entry.value, entry.absent ? absentCorpus : corpus) : textExists(entry.value, corpus);
    if (!found) missing.push(entry);
  }
  return { missing, skipped };
}

function walk(dir, files) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) { if (!SKIP_DIRS.has(name)) walk(path, files); continue; }
    if (SOURCE_EXTENSIONS.some((ext) => name.endsWith(ext))) files.push(path);
  }
}

// A `//` inside a string has no space before it (`"https://…"`), so an address stays.
const withoutComments = (code) => code.replace(/(^|\s)\/\/.*$/gm, '$1').replace(/<!--[\s\S]*?-->/g, '');

function sourceFiles(root, dirs = SOURCE_DIRS) {
  const files = [];
  for (const dir of dirs) if (existsSync(join(root, dir))) walk(join(root, dir), files);
  return files.map((path) => ({ path, text: readFileSync(path, 'utf8') }));
}

/**
 * `corpus`: every source file. `absentCorpus`: the same without documents and comments, for an id under notVisible (Slice 719): a removed id is
 * often still named in a comment or a CLAUDE.md, and an absence check on an id no code sets can never fail.
 */
export function buildCorpora(root) {
  const files = sourceFiles(root);
  return {
    corpus: files.map((file) => file.text).join('\n'),
    absentCorpus: files.filter((file) => !file.path.endsWith('.md')).map((file) => withoutComments(file.text)).join('\n'),
  };
}

function allFlows(root) {
  const files = [];
  const base = join(root, FLOW_DIR);
  if (!existsSync(base)) return files;
  const stack = [base];
  while (stack.length) {
    const dir = stack.pop();
    for (const name of readdirSync(dir)) {
      const path = join(dir, name);
      if (statSync(path).isDirectory()) stack.push(path); else if (name.endsWith('.yaml')) files.push(path);
    }
  }
  return files.sort();
}

function changedFlows(root) {
  const out = execFileSync('git', ['-C', root, 'diff', '--name-only', '--diff-filter=AMR', 'origin/main', '--', FLOW_DIR], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
  const untracked = execFileSync('git', ['-C', root, 'ls-files', '-o', '--exclude-standard', '--', FLOW_DIR], { encoding: 'utf8' });
  return `${out}\n${untracked}`.split(/\r?\n/).filter((name) => name.endsWith('.yaml')).map((name) => join(root, name));
}

export function parseArgs(argv) {
  const options = { files: [], all: false, root: resolve(dirname(fileURLToPath(import.meta.url)), '..', '..') };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--all') options.all = true;
    else if (argv[i] === '--root') options.root = resolve(argv[++i] ?? '');
    else options.files.push(argv[i]);
  }
  return options;
}

/** Runs the check over the chosen flows; returns the exit code and prints one line per missing id/text. */
export function run(argv, log = console.log) {
  const options = parseArgs(argv);
  let flows;
  try { flows = options.files.length ? options.files.map((file) => resolve(file)) : options.all ? allFlows(options.root) : changedFlows(options.root); }
  catch (error) { log(`check-flow-ids: cannot list the changed flows against origin/main (${String(error.stderr || error.message).trim().split(/\r?\n/)[0]}); pass flow files or --all`); return 2; }
  const { corpus, absentCorpus } = buildCorpora(options.root);
  let missingCount = 0;
  for (const flow of flows) {
    const { missing } = checkFlow(readFileSync(flow, 'utf8'), corpus, absentCorpus);
    for (const entry of missing) log(`MISSING ${relative(options.root, flow)}:${entry.line} ${entry.absent ? 'notVisible ' : ''}${entry.kind} '${entry.value}' is not in the app code or the test-store fixture`);
    missingCount += missing.length;
  }
  log(`check-flow-ids: ${flows.length} flow(s), ${missingCount} missing`);
  return missingCount ? 1 : 0;
}

if (isEntryPoint(import.meta.url)) process.exitCode = run(process.argv.slice(2));
