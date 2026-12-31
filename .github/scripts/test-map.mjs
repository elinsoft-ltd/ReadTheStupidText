#!/usr/bin/env node
// Slice 559: the tests to run are chosen by this program from the changed files and the repo's list
// (.claude/test-map.json), never by an agent. One file, Node built-ins only, so a repo whose CI cannot
// reach this private repo can keep a copy (a drift test guards it).
//   pick  [--base origin/main] [--files a,b] [--list <path>] [--json]   what a change needs
//   check [--list <path>]                                                the list covers every tracked file
// Part B adds `run` and `verify` by adding entries to COMMANDS below.
import { readFileSync, realpathSync, writeFileSync, renameSync, mkdirSync, mkdtempSync, rmSync, existsSync, lstatSync, linkSync, readdirSync } from 'node:fs';
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { constants, cpus, homedir, tmpdir, getPriority, setPriority } from 'node:os';
import { resolve, join, dirname, basename } from 'node:path';
import { fileURLToPath } from 'node:url';

// Built from parts: a full file name in this source would make every importer (the merge gate) depend on the list, which names tests (Slice 559 part G).
export const LIST_PATH = ['.claude', `test-map${'.json'}`].join('/');
export const DEFAULT_BASE = 'origin/main';
const KINDS = ['run', 'add', 'only', 'none']; // folder line, add line, replace line, explicit "no tests" line
const BASE_KINDS = ['run', 'only', 'none']; // kinds that set a file's groups; `add` only adds on top

export function lineKind(line) {
  const present = KINDS.filter((k) => k in line);
  return present.length === 1 ? present[0] : null;
}

// ---- globs: * stays in one folder level, ** crosses folders, ? is one character ----
const globCache = new Map();
export function globRegex(pattern) {
  if (!globCache.has(pattern)) {
    let source = '';
    for (let i = 0; i < pattern.length; i++) {
      const c = pattern[i];
      if (c === '*' && pattern[i + 1] === '*') {
        const slash = pattern[i + 2] === '/';
        source += slash ? '(?:.*/)?' : '.*';
        i += slash ? 2 : 1;
      } else if (c === '*') source += '[^/]*';
      else if (c === '?') source += '[^/]';
      else source += c.replace(/[.+^${}()|[\]\\]/g, '\\$&');
    }
    globCache.set(pattern, new RegExp(`^${source}$`));
  }
  return globCache.get(pattern);
}

export const matches = (pattern, file) => globRegex(pattern).test(file);

// Most specific wins, line order never matters: a file pattern beats a folder pattern (one ending in **),
// an exact path beats a wildcard file pattern, then more literal path segments (a deeper folder), then more literal characters.
export function specificity(pattern) {
  const segments = pattern.split('/');
  const folder = segments[segments.length - 1] === '**';
  const exact = !/[*?]/.test(pattern);
  const literal = segments.filter((s) => s && !/^\*+$/.test(s));
  const chars = literal.join('').replace(/[*?]/g, '').length;
  return (folder ? 0 : 1e7) + (exact ? 1e6 : 0) + literal.length * 1e3 + Math.min(chars, 999);
}

// ---- the list ----
export function readList(path) {
  let list;
  try {
    list = JSON.parse(readFileSync(path, 'utf8'));
  } catch (e) {
    throw new Error(`cannot read the test list ${path}: ${e.message}`);
  }
  return list;
}

const groupNames = (list) => Object.keys(list.groups ?? {});
const isText = (v) => typeof v === 'string' && v.trim() !== '';

function groupProblems(name, group) {
  const kinds = ['command', 'picker'].filter((k) => k in (group ?? {}));
  if (kinds.length !== 1 || !isText(group[kinds[0]])) return [`group ${name}: needs exactly one non-empty "command" or "picker" (the two allowed keys; "manual", "why" and the like do not count)`];
  if ('short' in group && group.short !== true) return [`group ${name}: "short" is \`true\` or left out`];
  if ('manual' in group && group.manual !== true) return [`group ${name}: "manual" is \`true\` or left out`]; // Slice 597 C57
  if (group.short === true && group.manual === true) return [`group ${name}: "short" and "manual" do not go together (a manual group has its own lock)`];
  if ('pairs' in group && !(isText(group.pairs) && 'picker' in group)) return [`group ${name}: "pairs" needs a command that prints one "<test file><tab><changed file>" line per picked test, and a "picker" beside it`];
  if ('reads' in group && !isText(group.reads)) return [`group ${name}: "reads" needs a command that prints the files its tests read, one per line`];
  if ('github' in group && !(isText(group.github?.workflow) && isText(group.github?.job))) return [`group ${name}: "github" needs a non-empty "workflow" (the workflow file's path) and "job" (the job name as GitHub shows it)`];
  return [];
}

function lineProblems(line, i, list) {
  const label = `line ${i + 1} (${line?.path ?? '?'})`;
  if (!isText(line?.path)) return [`${label}: no "path"`];
  const kind = lineKind(line);
  if (!kind) return [`${label}: needs exactly one of run, add, only, none`];
  if ('optional' in line && line.optional !== true) return [`${label}: "optional" is \`true\` or left out`]; // Slice 597 C57
  if (kind === 'none') return line.none === true && isText(line.why) ? [] : [`${label}: a "none" line is \`none: true\` with a one-line "why"`];
  const names = line[kind];
  if (!Array.isArray(names) || !names.length) return [`${label}: replace/folder/add line names no test group${kind === 'only' ? ' (use "none": true for no tests)' : ''}`];
  const out = names.filter((n) => !(n in (list.groups ?? {}))).map((n) => `${label}: names the unknown group ${n}`);
  if (kind === 'only' && !isText(line.why)) out.push(`${label}: a replace line ("only") needs a one-line "why"`);
  return out;
}

// Slice 590: `checks`, the quick commands `run` starts before any test.
function checksProblems(list) {
  if (!('checks' in list)) return [];
  if (!Array.isArray(list.checks)) return ['"checks" is not an array of { "name", "command" }'];
  return list.checks.flatMap((c, i) => (isText(c?.name) && isText(c?.command) ? [] : [`check ${i + 1}: needs a non-empty "name" and "command"`]));
}

// Structural problems of the list itself (the check command adds the coverage ones).
export function listProblems(list) {
  if (!list || typeof list !== 'object' || !Array.isArray(list.rules)) return ['the list has no "rules" array'];
  const groups = Object.entries(list.groups ?? {}).flatMap(([n, g]) => groupProblems(n, g));
  const text = 'textNeedsTests' in list && typeof list.textNeedsTests !== 'boolean' ? ['"textNeedsTests" is not true or false (a text is read as off): write true or false'] : []; // Slice 597 C83
  return [...text, ...checksProblems(list), ...groups, ...list.rules.flatMap((line, i) => lineProblems(line, i, list))];
}

// ---- files that need no test in any repo (Slice 564b) ----
const TEXT_TYPE = 'plain text';
const FILE_TYPES = [
  ['log', /\.log$/i],
  ['image', /\.(png|jpe?g|gif|bmp|webp|svg|ico|tiff?|avif|heic|psd)$/i],
  ['video', /\.(mp4|m4v|mov|avi|mkv|webm)$/i],
  ['audio', /\.(mp3|wav|ogg|m4a|flac|aac|opus)$/i],
  ['font', /\.(ttf|otf|woff2?|eot)$/i],
  [TEXT_TYPE, /\.(md|txt)$/i],
];
// Whole names only: a source folder such as CacheRules or ImageCache is tested (Slice 586).
const CACHE_FOLDERS = new Set(['.cache', '__pycache__', 'obj', 'bin', 'Cache', 'Caches', 'Code Cache', 'GPUCache', 'ShaderCache', 'GrShaderCache', 'DawnCache', 'INetCache', 'DawnGraphiteCache', 'DawnWebGPUCache', 'ScriptCache', 'CachedData', 'CacheStorage']);
// A cache written as one file with no extension, such as PowerShell's ModuleAnalysisCache.
const CACHE_FILE = /^[^.]*Cache$/;
const IN_CACHE_FOLDER = 'in a cache folder';
const IS_CACHE_FILE = 'cache file';

// Why this file needs no test by its type, or null. `.md` and `.txt` do not count with "textNeedsTests" in the list.
export function unneededType(file, textNeedsTests) {
  const parts = file.split('/');
  const name = parts.pop();
  if (parts.some((p) => CACHE_FOLDERS.has(p))) return IN_CACHE_FOLDER;
  if (CACHE_FILE.test(name)) return IS_CACHE_FILE;
  const found = FILE_TYPES.find(([type, pattern]) => pattern.test(name) && !(type === TEXT_TYPE && textNeedsTests));
  return found ? `${found[0]} file` : null;
}

// A line over a whole folder (its last part is only stars): it does not beat the file-type rule, any other line does.
const isFolderLine = (pattern) => /(^|\/)\*+$/.test(pattern);

// ---- pick ----
// For each file: a file of a type that needs no test is left out unless a line more exact than a whole folder matches it.
// Else the most specific folder, replace or "none" line sets its groups (equal scores combine); add lines add on top.
// A file no such line matches is unknown: it selects no group, and nothing runs until it has a line (Slice 581).
export function resolveFile(rules, file, textNeedsTests = false) {
  const hits = rules.filter((l) => matches(l.path, file));
  const type = unneededType(file, textNeedsTests);
  const named = hits.some((l) => !isFolderLine(l.path));
  if (type && !named) return { unknown: false, leftOut: type, chosen: [], lines: [] };
  const base = hits.filter((l) => BASE_KINDS.includes(lineKind(l)));
  const top = Math.max(-1, ...base.map((l) => specificity(l.path)));
  const chosen = base.filter((l) => specificity(l.path) === top);
  const added = hits.filter((l) => lineKind(l) === 'add');
  if (!chosen.length && !(type && added.length)) return { unknown: true, chosen, lines: [] };
  return { unknown: false, chosen, lines: [...chosen, ...added] };
}

const resolveIn = (list, file) => resolveFile(list.rules ?? [], file, list.textNeedsTests === true);
const testable = (list, files) => files.filter((f) => !resolveIn(list, f).leftOut);

const lineLabel = (l) => ({ path: l.path, kind: lineKind(l), ...(l.why ? { why: l.why } : {}) });

export function pick(list, files) {
  const byGroup = new Map();
  const unknown = [];
  const noTests = [];
  const leftOut = [];
  const take = (group, file, line) => {
    const entry = byGroup.get(group) ?? { group, files: [], lines: [] };
    if (!entry.files.includes(file)) entry.files.push(file);
    const label = lineLabel(line);
    if (!entry.lines.some((l) => l.path === label.path && l.kind === label.kind)) entry.lines.push(label);
    byGroup.set(group, entry);
  };
  for (const file of files) {
    const r = resolveIn(list, file);
    if (r.leftOut) {
      leftOut.push({ file, reason: r.leftOut });
      continue;
    }
    if (r.unknown) {
      unknown.push(file);
      continue;
    }
    const names = r.lines.flatMap((l) => (lineKind(l) === 'none' ? [] : l[lineKind(l)].map((g) => [g, l])));
    if (!names.length) noTests.push({ file, line: lineLabel(r.lines[0]) });
    for (const [g, l] of names) take(g, file, l);
  }
  const groups = [...byGroup.values()].map((e) => ({ ...e, kind: kindOf(list, e.group), ...(isManual(list, e.group) ? { manual: true } : {}) }));
  return { files, unknown, noTests, leftOut, groups: groups.sort((a, b) => a.group.localeCompare(b.group)) };
}

// An untracked file needs `git add` too: `check` refuses a line that matches no tracked file (Slice 597 C26).
const unknownLine = (unknown, untracked = []) => `UNKNOWN files (nothing runs for them: add a line to ${LIST_PATH} saying which tests each needs): ${unknown.join(', ')}${untracked.length ? `\nuntracked, so also git add: ${untracked.join(', ')}` : ''}`;
function untrackedAmong(root, files) {
  try {
    const tracked = new Set(execFileSync('git', ['-C', root, 'ls-files'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: 64 * 1024 * 1024 }).split(/\r?\n/).filter(Boolean));
    return files.filter((f) => !tracked.has(f));
  } catch {
    return [];
  }
}

// An unknown file the branch deleted needs no line (`check` refuses a line that matches no tracked file): it moves from
// `unknown` to `deleted`, and its groups are those the list at the merge base gave it, limited to groups still in today's
// list (Slice 577b B29). An old list that is missing or unreadable adds no group. `head` null: the tree tested is the working tree.
function pickBranch(list, files, root, base, head = null) {
  const picked = pick(list, files);
  const gone = picked.unknown.length ? deletedFiles(root, base, head) : new Set();
  const deleted = picked.unknown.filter((f) => gone.has(f));
  const groups = deleted.length ? [...picked.groups, ...oldGroups(list, deleted, root, base, head)] : picked.groups;
  const merged = new Map();
  for (const g of groups) {
    const e = merged.get(g.group);
    if (!e) merged.set(g.group, { ...g, files: [...g.files], lines: [...g.lines] });
    else {
      for (const f of g.files) if (!e.files.includes(f)) e.files.push(f);
      for (const l of g.lines) if (!e.lines.some((x) => x.path === l.path && x.kind === l.kind)) e.lines.push(l);
    }
  }
  return { ...picked, groups: [...merged.values()].sort((a, b) => a.group.localeCompare(b.group)), unknown: picked.unknown.filter((f) => !gone.has(f)), deleted };
}

// The groups the list at the merge base picked for the deleted files that still exist in today's list.
function oldGroups(list, deleted, root, base, head) {
  try {
    const mergeBase = execFileSync('git', ['-C', root, 'merge-base', base, head ?? 'HEAD'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim();
    const text = execFileSync('git', ['-C', root, 'show', `${mergeBase}:${LIST_PATH}`], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: 64 * 1024 * 1024 });
    const old = JSON.parse(text);
    if (!Array.isArray(old?.rules)) return [];
    const now = new Set(groupNames(list));
    return pick(old, deleted).groups.filter((g) => now.has(g.group)).map((g) => ({ ...g, kind: kindOf(list, g.group), ...(isManual(list, g.group) ? { manual: true } : {}) }));
  } catch {
    return [];
  }
}

const deletedLines = (result) => (result.deleted?.length ? [`deleted, no line needed: ${result.deleted.join(', ')}`] : []);

// `run` picks through this, at its start and again after every wait or group: an unknown file stops the whole run, exit 1.
function pickOrStop(opts, list, files) {
  const picked = pickBranch(list, files, opts.root, opts.base);
  if (picked.unknown.length) throw Object.assign(new Error(unknownLine(picked.unknown, untrackedAmong(opts.root, picked.unknown))), { exit: 1 });
  return picked;
}

// F1: a manual group needs a PC run (a VM, a device): never part of `pick --tests`, `verify` or a plain `run`.
export const isManual = (list, name) => list.groups?.[name]?.manual === true;
export const PC_RUN = 'needs a PC run';
// Slice 594: a group marked "short" (seconds, no load on the PC) takes the short lock, not the host lock.
export const isShort = (list, name) => list.groups?.[name]?.short === true;

function kindOf(list, name) {
  return 'picker' in (list.groups?.[name] ?? {}) ? 'picker' : 'command';
}

// ---- the GitHub job a group names (Slice 567b B1) ----
// Jobs of a workflow file, read by indentation (no YAML library: this file has no dependencies).
const indentOf = (line) => line.length - line.trimStart().length;
const isBlank = (line) => !line.trim() || line.trimStart().startsWith('#');
const yamlText = (value) => /^(["'])(.*?)\1/.exec(value)?.[2] ?? value.replace(/\s+#.*$/, '').trim();

export function workflowJobs(text) {
  const lines = String(text).split(/\r?\n/).filter((l) => !isBlank(l));
  const start = lines.findIndex((l) => /^jobs:\s*(#.*)?$/.test(l));
  if (start < 0) return [];
  const jobs = [];
  for (const line of lines.slice(start + 1)) {
    if (!indentOf(line)) break;
    if (!jobs.length || indentOf(line) <= jobs[0].indent) jobs.push({ id: line.trim().split(':')[0], indent: indentOf(line), lines: [] });
    else jobs[jobs.length - 1].lines.push(line);
  }
  return jobs.map(readJob);
}

function readJob({ id, lines }) {
  const own = lines.length ? indentOf(lines[0]) : 0;
  const nameLine = lines.find((l) => indentOf(l) === own && l.trim().startsWith('name:'));
  const block = lines.filter((l) => l !== nameLine).join('\n');
  const matrix = /^\s*matrix:/m.test(block);
  return { id, label: nameLine ? yamlText(nameLine.trim().slice('name:'.length).trim()) : id, block, matrix, dynamic: /fromJSON\s*\(/i.test(block) };
}

const escapeRegex = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const hasValue = (block, value) => new RegExp(`(^|[\\s\\[{,:'"-])${escapeRegex(value)}($|[\\s\\]},'"#])`, 'm').test(block);

// The matrix values `wanted` carries for this job: [] for an exact plain name, null when the name is not this job's.
function matrixValues(job, wanted) {
  if (job.label.includes('${{')) {
    const pattern = job.label.split(/\$\{\{.*?\}\}/).map(escapeRegex).join('(.+?)');
    return new RegExp(`^${pattern}$`).exec(wanted)?.slice(1) ?? null;
  }
  if (!job.matrix) return wanted === job.label ? [] : null;
  if (!wanted.startsWith(`${job.label} (`) || !wanted.endsWith(')')) return null;
  return wanted.slice(job.label.length + 2, -1).split(', ');
}

export function namesJob(job, wanted) {
  const values = matrixValues(job, wanted);
  return !!values && (job.dynamic || values.every((v) => hasValue(job.block, v)));
}

function githubProblems(list, tracked, readText) {
  // Slice 597 C70: with no way to read a workflow only its existence is checked; an empty text would name "no job" for every line.
  const jobsOf = (file) => workflowJobs(readText(file));
  return Object.entries(list.groups ?? {}).filter(([, g]) => g?.github).flatMap(([name, { github }]) => {
    if (!tracked.includes(github.workflow)) return [`group ${name}: the workflow ${github.workflow} does not exist`];
    if (!readText || jobsOf(github.workflow).some((job) => namesJob(job, github.job))) return [];
    return [`group ${name}: no job "${github.job}" in ${github.workflow} (a matrix job is named with its value, as in "build (x64)")`];
  });
}

// ---- check ----
export function check(list, tracked, readText) {
  const problems = listProblems(list);
  if (problems.length && !Array.isArray(list?.rules)) return problems;
  const rules = list.rules;
  // A line that is null or has no text `path` is listed above; the coverage rules below cannot read it (Slice 597 C48).
  if (rules.some((l) => !l || typeof l !== 'object' || !isText(l.path))) return problems;
  const used = new Set(rules.flatMap((l) => (lineKind(l) && lineKind(l) !== 'none' && Array.isArray(l[lineKind(l)]) ? l[lineKind(l)] : [])));
  const clashes = new Set();
  for (const file of tracked) {
    const r = resolveIn(list, file);
    if (r.unknown) problems.push(`no line matches the file ${file}`);
    if (new Set(r.chosen.map(lineKind)).size > 1) clashes.add(r.chosen.map((l) => `${l.path} (${lineKind(l)})`).join(' and '));
  }
  for (const pair of clashes) problems.push(`lines of different kinds match the same file with equal rank: ${pair}`);
  for (const l of rules) if (isText(l.path) && l.optional !== true && !tracked.some((f) => matches(l.path, f))) problems.push(`the line ${l.path} matches no tracked file`);
  for (const g of groupNames(list)) if (!used.has(g)) problems.push(`no line uses the group ${g}`);
  return [...problems, ...githubProblems(list, tracked, readText)];
}

// ---- git ----
const git = (root, ...args) => execFileSync('git', ['-C', root, ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split(/\r?\n/).filter(Boolean);
export const trackedFiles = (root) => git(root, 'ls-files');
const gitZ = (root, ...args) => execFileSync('git', ['-C', root, ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split('\0').filter(Boolean);
// Against the merge base (as run-suite.mjs does), no rename detection, NUL-separated so odd names stay whole.
export function changedFiles(root, base) {
  const mergeBase = git(root, 'merge-base', base, 'HEAD')[0];
  const committedAndEdited = gitZ(root, 'diff', '--name-only', '--no-renames', '-z', mergeBase);
  const untracked = gitZ(root, 'ls-files', '-o', '--exclude-standard', '-z');
  return [...new Set([...committedAndEdited, ...untracked])].sort();
}

const isThere = (path) => { try { lstatSync(path); return true; } catch { return false; } };

// Files in the merge base and not in the tree being tested: commit `head`, or with `head` null the working tree. Empty
// when git can't say (no repository, no base), so such a file stays unknown.
function deletedFiles(root, base, head) {
  const quiet = (...args) => execFileSync('git', ['-C', root, ...args], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: 64 * 1024 * 1024 }).split('\0').filter(Boolean);
  const namesIn = (commit) => quiet('ls-tree', '-r', '-z', '--name-only', commit);
  try {
    const before = namesIn(quiet('merge-base', base, head ?? 'HEAD')[0].trim());
    const now = new Set(head ? namesIn(head) : [...quiet('ls-files', '-z'), ...othersIn(root)].filter((f) => isThere(join(root, f))));
    return new Set(before.filter((f) => !now.has(f)));
  } catch {
    return new Set();
  }
}

// ---- which tree (Slice 567d D9) ----
// One `rev-parse` answer for a folder, or null (no repository, no git). Paths are made real, so two spellings compare equal.
function repoPath(dir, what) {
  try {
    const out = execFileSync('git', ['-C', dir, 'rev-parse', '--path-format=absolute', what], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
    return realpathSync.native(out.trim());
  } catch {
    return null;
  }
}

// Without --root: the working folder's worktree when it belongs to the program's own repository, else the worktree the
// program file is in, so `node <worktree>/skills/test-map/test-map.mjs run` tests that worktree from any folder.
function defaultRoot(cwd = process.cwd(), program = fileURLToPath(import.meta.url)) {
  const own = dirname(realpathSync.native(program));
  const ownRepo = repoPath(own, '--git-common-dir');
  if (!ownRepo) return cwd;
  const home = repoPath(cwd, '--git-common-dir') === ownRepo ? cwd : own;
  return repoPath(home, '--show-toplevel') ?? cwd;
}

// The first line `run` prints: what it is testing, and that it is not the working folder when it is not.
function whereLine(root, cwd = process.cwd()) {
  const top = repoPath(root, '--show-toplevel') ?? resolve(root);
  const common = repoPath(root, '--git-common-dir');
  const repo = basename(common && basename(common) === '.git' ? dirname(common) : common ?? top);
  let branch = 'unknown';
  try { [branch = 'unknown'] = git(root, 'rev-parse', '--abbrev-ref', 'HEAD'); } catch { /* no commit yet */ }
  const elsewhere = top === realpathSync.native(cwd) ? '' : `, not the working folder ${cwd}`;
  return `testing repo ${repo}, worktree ${top}, branch ${branch}${elsewhere}`;
}

// ---- command line ----
// F3: one path per line from a file, or from stdin for `-`; a comma stays part of the path.
export function readFileList(source) {
  const bytes = readFileSync(source === '-' ? 0 : source);
  // A list PowerShell wrote can start with a byte order mark, or be UTF-16 (Slice 597 C56).
  const utf16 = bytes[0] === 0xff && bytes[1] === 0xfe;
  const text = (utf16 ? bytes.toString('utf16le') : bytes.toString('utf8')).replace(/^\uFEFF/, '');
  return text.split(/\r?\n/).map((f) => f.trim().replace(/\\/g, '/')).filter(Boolean);
}

export function parseArgs(argv) {
  const opts = { base: DEFAULT_BASE, files: null, list: null, json: false, root: null, head: null, record: null, tests: false, os: null, group: null, force: false, times: false };
  const value = (i, name) => {
    if (i + 1 >= argv.length) throw new Error(`${name} needs a value`);
    return argv[i + 1];
  };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--json') opts.json = true;
    else if (a === '--base') opts.base = value(i++, a);
    else if (a === '--list') opts.list = value(i++, a);
    else if (a === '--head') opts.head = value(i++, a);
    else if (a === '--record') opts.record = resolve(value(i++, a));
    else if (a === '--tests') opts.tests = true;
    else if (a === '--force') opts.force = true;
    else if (a === '--times') opts.times = true;
    else if (OS_FLAGS.includes(a)) opts.os = a.slice(2);
    else if (a === '--root') opts.root = resolve(value(i++, a));
    else if (a === '--group') opts.group = value(i++, a);
    else if (a === '--files' || a === '--files-from') {
      if (opts.files) throw new Error('--files and --files-from cannot be given together (nor twice): one list of changed files');
      opts.files = a === '--files' ? value(i++, a).split(',').map((f) => f.trim().replace(/\\/g, '/')).filter(Boolean) : readFileList(value(i++, a));
    }
    else throw new Error(`unknown argument ${a}`);
  }
  opts.root = opts.root ?? defaultRoot();
  opts.list = opts.list ?? resolve(opts.root, LIST_PATH);
  return opts;
}

const leftOutLines = (result) => result.leftOut.map((l) => `left out: ${l.file} (${l.reason}, needs no test)`);

export function formatPick(result, untracked = []) {
  const out = [];
  if (result.unknown.length) out.push(unknownLine(result.unknown, untracked));
  for (const g of result.groups) {
    const why = g.lines.map((l) => `${l.path} (${l.kind})`).join('; ');
    out.push(`${g.group} [${g.kind}${g.manual ? `, ${PC_RUN}` : ''}] <- ${why}: ${g.files.join(', ')}`);
  }
  for (const n of result.noTests) out.push(`no tests: ${n.file} <- ${n.line.path}${n.line.why ? ` (${n.line.why})` : ''}`);
  out.push(...deletedLines(result), ...leftOutLines(result));
  if (!result.files.length) out.push('no changed files: nothing to run');
  return out.join('\n');
}

// Slice 577b B15: the last recorded minutes of each group, from the folder's run log (the newest run that ran the group).
export function lastMinutes(logFile) {
  const minutes = new Map();
  let text = '';
  try { text = readFileSync(logFile, 'utf8'); } catch { return minutes; }
  for (const line of text.split('\n').filter((l) => l.trim())) {
    try {
      for (const row of JSON.parse(line).groups ?? []) if (row.status === RAN && row.seconds > 0) minutes.set(row.group, row.seconds / 60);
    } catch { /* an unreadable line is left out */ }
  }
  return minutes;
}

// `pick --times` runs nothing: each group the change needs with its last recorded minutes, and how many have none.
export function timesListing(groups, minutes) {
  const lines = groups.map((g) => `${g.group}: ${minutes.has(g.group) ? `${minutes.get(g.group).toFixed(1)} minutes (last recorded run)` : 'no recorded time'}`);
  const known = groups.filter((g) => minutes.has(g.group));
  const none = groups.length - known.length;
  const total = known.reduce((sum, g) => sum + minutes.get(g.group), 0);
  lines.push(`total: ${total.toFixed(1)} minutes recorded for ${known.length} of ${groups.length} group(s); ${none} group(s) with no recorded time${none ? ' (the total leaves them out)' : ''}`);
  return lines;
}

// Slice 597 C58: `--group` names a group to run; every other command refuses it instead of ignoring it.
function parseArgsNoGroup(argv, command) {
  const opts = parseArgs(argv);
  if (opts.group) throw new Error(`${command}: --group works only with run`);
  return opts;
}

function cmdPick(argv, io) {
  const opts = parseArgsNoGroup(argv, 'pick');
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  const files = opts.files ?? changedFiles(opts.root, opts.base);
  if (opts.tests) return printTests(opts, list, pickOrStop(opts, list, files), testable(list, files), io);
  const result = pickBranch(list, files, opts.root, opts.base);
  if (opts.times) {
    for (const line of timesListing(result.groups.filter((g) => !g.manual), lastMinutes(runLogPath(opts.record ?? recordPath(opts.root))))) io.out(line);
    return result.unknown.length ? 1 : 0;
  }
  io.out(opts.json ? JSON.stringify(result, null, 2) : formatPick(result, untrackedAmong(opts.root, result.unknown)));
  return result.unknown.length ? 1 : 0;
}

// Slice 597 C47: what `run` sees, not the index: a tracked file deleted but not committed is gone, a new untracked file that
// is not ignored is there before `git add`.
function workingFiles(root) {
  const here = [...trackedFiles(root).filter((f) => isThere(join(root, f))), ...othersIn(root)];
  return [...new Set(here)].sort();
}

function cmdCheck(argv, io) {
  const opts = parseArgsNoGroup(argv, 'check');
  const problems = check(readList(opts.list), workingFiles(opts.root), (file) => readFileSync(join(opts.root, file), 'utf8'));
  for (const p of problems) io.out(p);
  if (problems.length) io.out(`${problems.length} problem(s) in ${LIST_PATH}`);
  return problems.length ? 1 : 0;
}

// ---- pick --tests (B6): the test files the picked groups' pickers select, for a workflow ----
// A picker group may carry per-OS commands (`linux`, `windows`, `windowsAll`); `--windows` falls back to `windowsAll` when
// the windows commands print nothing, as tests-windows.yml did by hand. Only picker commands run, never tests.
const OS_FLAGS = ['--linux', '--windows', '--windows-all'];
export const NO_TESTS = 'NONE';
const PICKER_OPTS = { shell: true, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 };

function pickerLines(root, command, files, base, tmpDir) {
  const listFile = join(tmpDir, 'changed.txt');
  writeFileSync(listFile, files.join('\n') + '\n');
  const mergeBase = command.includes('{base}') ? git(root, 'merge-base', base, 'HEAD')[0] : '';
  const cmd = command.replaceAll('{changed}', `"${listFile}"`).replaceAll('{base}', mergeBase);
  const r = spawnSync(cmd, { ...PICKER_OPTS, cwd: root });
  if (r.status !== 0) throw new Error(`picker failed (exit ${r.status}): ${cmd}\n${r.stderr ?? ''}`);
  return r.stdout.split(/\r?\n/).map((s) => s.trim()).filter(Boolean);
}

export function pickerCommand(def, os, which) {
  if (!os) return def.picker;
  const key = which === 'all' ? 'windowsAll' : os === 'windows-all' ? 'windowsAll' : os;
  return def[key] ?? (which === 'all' ? null : def.picker);
}

// A held temp folder refuses a new folder in it and the removal of one (Slice 593): the first is tried again, the second
// never replaces a run's result.
const makeTmpDir = () => mkdtempSync(join(tmpdir(), 'test-map-'));
function removeTmpDir(dir) {
  try { retryWhileHeld(() => rmSync(dir, { recursive: true, force: true })); } catch { /* left in the temp folder */ }
}

export function testFiles(opts, list, result, files) {
  const auto = result.groups.filter((g) => !g.manual);
  const pickers = auto.filter((g) => g.kind === 'picker');
  const others = auto.filter((g) => g.kind !== 'picker').map((g) => g.group);
  if (others.length) throw new Error(`pick --tests: group(s) ${others.join(', ')} have no picker command, so their test files cannot be listed; run them with \`run\``);
  const tmpDir = retryHeldFor(makeTmpDir, HELD_LIMIT_MS, console.error, 'a temporary folder');
  const collect = (which) => pickers.flatMap((g) => {
    const cmd = pickerCommand(list.groups[g.group], opts.os, which);
    return cmd ? pickerLines(opts.root, cmd, files, opts.base, tmpDir) : [];
  });
  try {
    const lines = opts.os === 'windows-all' ? collect('all') : collect('plain');
    if (opts.os === 'windows' && lines.every((l) => l === NO_TESTS) && lines.length) return [NO_TESTS];
    const real = lines.filter((l) => l !== NO_TESTS);
    if (opts.os === 'windows' && !real.length && pickers.length) return [...new Set(collect('all'))];
    return [...new Set(real)];
  } finally {
    removeTmpDir(tmpDir);
  }
}

// Slice 597 C61: "only" is true only when no automatic group matched; otherwise the manual ones matched too.
const manualNote = (result) => {
  const names = result.groups.filter((g) => g.manual).map((g) => g.group);
  const lead = result.groups.some((g) => !g.manual) ? 'manual groups matched too' : 'only manual groups matched';
  return names.length ? `${lead} (${PC_RUN}): ${names.join(', ')}; run each with \`run --group <name>\`` : '';
};

function printTests(opts, list, result, files, io) {
  for (const line of [...deletedLines(result), ...leftOutLines(result)]) io.err(line); // stdout is the list of test files
  const tests = result.groups.some((g) => !g.manual) ? testFiles(opts, list, result, files) : [];
  io.out(tests.length ? tests.join('\n') : NO_TESTS);
  if (manualNote(result)) io.err(manualNote(result)); // Slice 597 C60: also when automatic groups matched
  return 0;
}

// ---- run and verify (Slice 559 part B) ----
// The record: <worktree>/../reviews/<worktree name>-tests.json (+ .md twin), written after every group. Per group: exit
// code, ms, the head and time of that group's own run, and a hash of the files that feed it (every file whose resolved
// lines name the group, plus the group's optional `tests` globs). The hash is built from git blob ids, so
// `verify --head <sha>` recomputes the same value from the commit alone.
export const GROUP_TIMEOUT_MS = 10 * 60 * 1000;
export const FILE_TIMEOUT_MS = 20 * 60 * 1000; // run-suite.mjs gives each test file 20 minutes; a group gets that per test file
export const groupTimeoutMs = (testCount) => Math.max(GROUP_TIMEOUT_MS, testCount * FILE_TIMEOUT_MS);
export const TIMEOUT_EXIT = 124;
const sha1 = (text) => createHash('sha1').update(text).digest('hex');

export function recordPath(root) {
  const abs = resolve(root);
  // Slice 576 item 24: a primary checkout (its `.git` is a folder) sits beside other repos; its record goes to `<repo>-worktrees/reviews`, never `<parent>/reviews`.
  const primary = (() => { try { return lstatSync(join(abs, '.git')).isDirectory(); } catch { return false; } })();
  if (primary) return join(`${abs}-worktrees`, 'reviews', `${basename(abs)}-tests.json`);
  return join(dirname(abs), 'reviews', `${basename(abs)}-tests.json`);
}

// Only a missing record is empty: one that can't be read (held by another program) is tried again, then an error. A damaged
// one never heals, since records are written whole, so it is warned about and started anew (Slice 586).
export function readRecord(file, warn = console.error) {
  let text;
  try {
    text = retryWhileHeld(() => readFileSync(file, 'utf8'));
  } catch (error) {
    if (error.code === 'ENOENT') return { groups: {} };
    throw new Error(`the test record can't be read (${error.code ?? error.message}): ${file}`, { cause: error });
  }
  try {
    const record = JSON.parse(text);
    if (record?.groups && typeof record.groups === 'object') return record;
  } catch { /* damaged: warned about below */ }
  warn(`test-map: the test record is damaged, starting a new one: ${file}`);
  return { groups: {} };
}

// path -> blob id for the working tree (tracked and untracked, not ignored); hash-object applies the same filters as a commit.
// NUL-separated, so a name with non-ASCII characters stays whole. Symlinks (mode 120000), submodules (160000) and names with a
// newline are left out here and in commitBlobs alike, so `run` and `verify` hash the same set of files.
const SKIPPED_MODES = ['120000', '160000'];
const hashable = (f) => !f.includes('\n');
const othersIn = (root) => gitZ(root, 'ls-files', '-z', '-o', '--exclude-standard');
const untrackedFiles = (root) => othersIn(root).filter((f) => hashable(f) && isPlainFile(join(root, f)));
export function workingBlobs(root) {
  const tracked = gitZ(root, 'ls-files', '-z', '-s').filter((e) => !SKIPPED_MODES.includes(e.slice(0, 6))).map((e) => e.slice(e.indexOf('\t') + 1));
  const files = [...new Set([...tracked, ...othersIn(root)])].filter((f) => hashable(f) && isPlainFile(join(root, f)));
  return blobIds(root, files);
}

function blobIds(root, files) {
  if (!files.length) return new Map();
  const ids = execFileSync('git', ['-C', root, 'hash-object', '--stdin-paths'], { input: files.join('\n') + '\n', encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split(/\r?\n/).filter(Boolean);
  return new Map(files.map((f, i) => [f, ids[i]]));
}

function isPlainFile(path) {
  try { const s = lstatSync(path); return s.isFile() && !s.isSymbolicLink(); } catch { return false; }
}

export function commitBlobs(root, sha) {
  const out = gitZ(root, 'ls-tree', '-r', '-z', sha).filter((e) => !SKIPPED_MODES.includes(e.slice(0, 6)));
  return new Map(out.map((e) => [e.slice(e.indexOf('\t') + 1), e.split(/\s/)[2]]).filter(([f]) => hashable(f)));
}

export function groupHash(list, name, fed, blobs) {
  const globs = list.groups?.[name]?.tests ?? [];
  const own = testable(list, [...blobs.keys()].filter((f) => globs.some((g) => matches(g, f))));
  const files = [...new Set([...(fed.files ?? []), ...own])].sort();
  return sha1(files.map((f) => `${f}\0${blobs.get(f) ?? 'deleted'}\n`).join(''));
}

// Files that feed each group: every file in the tree whose resolved lines name it (not only the changed ones).
export function hashesFor(list, groups, blobs) {
  const all = new Map(pick(list, [...blobs.keys()]).groups.map((g) => [g.group, g]));
  return new Map(groups.map((g) => [g.group, groupHash(list, g.group, all.get(g.group) ?? { files: [] }, blobs)]));
}

// A group is covered when the record holds a pass (exit 0) for this very hash. Anything else runs.
// The pass also stores the changed files it ran for, and counts only for a diff whose files for the group it contains
// (a record with no file set, or from `run --files a`, never covers a diff that also changes b).
const passesFor = (r, hash, files) => r?.exit === 0 && r.hash === hash && Array.isArray(r.files) && files.every((f) => r.files.includes(f));
// An entry with an `os` is one half of a group (Slice 107b), never the whole group.
export function isCovered(record, group, hash, files = []) {
  const r = record.groups?.[group];
  return !r?.os && passesFor(r, hash, files);
}

// ---- halves of a group (Slice 107b): its Linux tests and its Windows tests, each run where they can ----
const HALF_OSES = ['linux', 'windows'];
export const hasHalves = (def) => !!def && 'picker' in def && isText(def.linux) && isText(def.windows) && !def.github;
export const halfCovered = (record, group, hash, files, os) => record.groups?.[group]?.os === os && passesFor(record.groups[group], hash, files);
// The half a `run --linux` / `run --windows` runs for this group; null runs the group whole.
const halfOf = (def, os) => (HALF_OSES.includes(os) && hasHalves(def) ? os : null);
const halfDef = (def, half) => (half ? { ...def, picker: def[half] } : def);

export function missingGroups(record, groups, hashes) {
  return groups.filter((g) => !isCovered(record, g.group, hashes.get(g.group), g.files)).map((g) => g.group);
}

// Slice 567d D7: this file is also the second `node --test` reporter: one line per test file that ran to the end and passed,
// written as each file finishes, so a run stopped at its time limit still knows which files are done.
export default async function* passedFilesReporter(events) {
  const slashed = (name) => name.replace(/\\/g, '/');
  for await (const { type, data } of events) {
    const isFile = type === 'test:complete' && data.nesting === 0 && data.file && resolve(data.file) === resolve(data.name);
    if (isFile) yield `${data.details.passed ? '' : FAILED_MARK}${slashed(data.name)}\n`;
  }
}

const FAILED_MARK = 'failed\t'; // a tab, which no test file name holds, so a failed line never reads as a passed one
export const ONE_COMMAND = 'one command, not a list of files';
const OUTPUT_MAX = 64 * 1024 * 1024;

const KILL_TREE_TIMEOUT_MS = 15 * 1000;

// Every process started by `pid`, directly or not, or null when `ps` gave no list. Not on Windows, where taskkill finds them itself.
export function descendantsOf(pid) {
  const run = spawnSync('ps', ['-A', '-o', 'pid=,ppid='], { encoding: 'utf8', timeout: KILL_TREE_TIMEOUT_MS });
  if (run.error || run.status !== 0) return null;
  const rows = (run.stdout ?? '').split('\n').map((line) => line.trim().split(/\s+/).map(Number));
  const found = [pid];
  for (const parent of found) found.push(...rows.filter(([, ppid]) => ppid === parent).map(([id]) => id));
  return found.slice(1);
}

// Stops `child` and what it started, nothing else. A child that has ended is left alone: its pid may be another process's now.
// Where there is no taskkill the list is read once and the shell is killed first, so it cannot start its next command while the
// rest are being killed; when `ps` gives no list that is said (Slice 597 C22). The seams are for tests.
export function killTree(child, { platform = process.platform, kill = process.kill, list = descendantsOf, log = console.error } = {}) {
  if (!(child.pid && child.exitCode === null && child.signalCode === null)) { child.kill(); return; }
  if (platform === 'win32') {
    spawnSync('taskkill', ['/PID', String(child.pid), '/T', '/F'], { stdio: 'ignore', timeout: KILL_TREE_TIMEOUT_MS });
    child.kill();
    return;
  }
  const found = list(child.pid);
  child.kill('SIGKILL');
  if (found === null) log(`test-map: the processes of the test command could not be listed (ps failed), so only its shell (pid ${child.pid}) is stopped`);
  for (const pid of found ?? []) {
    try { kill(pid, 'SIGKILL'); } catch { /* already gone */ }
  }
}

// spawnSync, but the program stays free while the group runs, so a signal it gets is written down at once (Slice 564 I4).
export function spawnWhileListening(command, args, { timeout, beforeKill, ...opts }) {
  return new Promise((done) => {
    const child = spawn(command, args, opts);
    const out = { stdout: '', stderr: '' };
    let error;
    const timer = setTimeout(() => {
      error = { code: 'ETIMEDOUT' };
      try { beforeKill?.(); } catch { /* a read that fails now must not stop the kill (Slice 597 C23) */ }
      killTree(child);
      // A process that got away can hold the pipes open long after the shell is gone.
      child.stdout.destroy();
      child.stderr.destroy();
    }, timeout);
    for (const name of ['stdout', 'stderr']) {
      child[name].setEncoding('utf8');
      child[name].on('data', (text) => { out[name] = `${out[name]}${text}`.slice(-OUTPUT_MAX); });
    }
    child.stdin.on('error', () => {});
    child.stdin.end();
    child.on('error', (e) => { error ??= e; });
    child.on('close', (status) => {
      clearTimeout(timer);
      done({ ...out, status, error });
    });
  });
}

// ---- the list's quick commands (Slice 590): `checks`, and a group's `reads` ----
export const QUICK_TIMEOUT_MS = 5 * 60 * 1000;
// TEST_MAP_QUICK_TIMEOUT_MS is a test seam.
const quickTimeout = () => Number(process.env.TEST_MAP_QUICK_TIMEOUT_MS) || QUICK_TIMEOUT_MS;
const runQuick = (root, command) => spawnWhileListening(command, [], { cwd: root, shell: true, timeout: quickTimeout() });

// Every check runs, so one `run` names all that fail. Inside a GitHub job the workflow has its own step for them.
async function checksPass(opts, list, io) {
  if ((io.env ?? process.env).GITHUB_ACTIONS === 'true') return true;
  let failed = 0;
  for (const { name, command } of list.checks ?? []) {
    io.out(`check ${name}: running, ${Math.ceil(quickTimeout() / 1000)} s at most`);
    const r = await runQuick(opts.root, command);
    const ok = r.status === 0 && !r.error;
    io.out(`check ${name}: ${ok ? 'passed' : 'FAILED'}${r.error?.code === 'ETIMEDOUT' ? ' (time limit reached)' : ''}`);
    if (ok) continue;
    failed += 1;
    io.out(tailOf(`${r.stdout}${r.stderr}`.trimEnd()));
  }
  if (failed) io.out(`${failed} check(s) failed, so no test was run: fix what they name, then run again`);
  return !failed;
}

// A hash of the files a group's `reads` command prints, or null when they can't be known (no command, it failed, it named none).
async function readsHash(root, def) {
  if (!def.reads) return null;
  const r = await runQuick(root, def.reads);
  const files = [...new Set(r.stdout.split(/\r?\n/).map((f) => f.trim().replace(/\\/g, '/')).filter(Boolean))].sort();
  if (r.status !== 0 || r.error || !files.length) return null;
  const blobs = blobIds(root, files.filter((f) => isPlainFile(resolve(root, f))));
  return sha1(files.map((f) => `${f}\0${blobs.get(f) ?? 'missing'}\n`).join(''));
}

// Slice 604 C3: test files run at once, fewer on a machine with fewer processors, never below 1.
export const TEST_CONCURRENCY = 6;
export const testConcurrency = (cpuCount = cpus().length) => Math.max(1, Math.min(TEST_CONCURRENCY, cpuCount));
// Slice 604 C4: the run lowers its own priority once, never raises one already lower; a failure is logged, the run goes on.
export function lowerPriority(log = () => {}, set = setPriority, get = getPriority) {
  try {
    if (get() < constants.priority.PRIORITY_BELOW_NORMAL) set(constants.priority.PRIORITY_BELOW_NORMAL);
  } catch (e) { log(`could not lower the run's priority: ${e.message}`); }
}
const REPORTERS = (passedFile) => ['--test-reporter=spec', '--test-reporter-destination=stdout', `--test-reporter=${import.meta.url}`, `--test-reporter-destination=${passedFile}`];
export const nodeTestArgs = (passedFile, wanted) => ['--test', `--test-concurrency=${testConcurrency()}`, ...REPORTERS(passedFile), ...wanted];
const resultLines = (passedFile) => (existsSync(passedFile) ? readFileSync(passedFile, 'utf8').split('\n').filter(Boolean) : []);

// ---- no test file twice in one run (Slice 592) ----
// What the tree holds, as one id. An untracked cache file is left out: the tests themselves write those.
const CACHE_REASONS = [IN_CACHE_FOLDER, IS_CACHE_FILE];
function treeId(blobs, untracked) {
  const caches = new Set(untracked.filter((f) => CACHE_REASONS.includes(unneededType(f, true))));
  return sha1([...blobs].filter(([f]) => !caches.has(f)).map(([f, id]) => `${f}\0${id}\n`).sort().join(''));
}

// test file -> the earlier group of this run in which it passed on this very tree.
const passedInRun = (run, tree) => new Map([...run.passes].filter(([, pass]) => pass.tree === tree).map(([file, pass]) => [file, pass.group]));

// Keeps the files a group ran and passed, only when the tree is after the group what it was before it. A tree that can't be
// read keeps none: the finished group's result still has to be saved.
function keepPasses(run, group, tree, passed, root) {
  if (!passed?.length) return;
  try {
    if (treeId(workingBlobs(root), untrackedFiles(root)) !== tree) return;
  } catch {
    return;
  }
  for (const file of passed) run.passes.set(file, { group, tree });
}

// `passedBefore` (the test files that passed on this very code) leaves only the rest of a picker group to run, and so does
// `inThisRun` (test file -> the earlier group of this run that passed it on this tree).
async function runCommand(root, def, files, tmpDir, env, { passedBefore = [], inThisRun = new Map(), log = () => {}, limitMs = 0, keep: keepIn = {} } = {}) {
  const t0 = Date.now();
  // TEST_MAP_GROUP_TIMEOUT_MS is a test seam: the limit counts from this start, never from the wait for the lock.
  const spawnOpts = { cwd: root, env, encoding: 'utf8', timeout: limitMs || Number(env.TEST_MAP_GROUP_TIMEOUT_MS) || GROUP_TIMEOUT_MS, maxBuffer: 64 * 1024 * 1024 };
  const done = (r, ran) => {
    const tooSlow = r.error?.code === 'ETIMEDOUT' || r.status === TIMEOUT_EXIT;
    return { exit: tooSlow ? TIMEOUT_EXIT : r.status ?? TIMEOUT_EXIT, tooSlow, ms: Date.now() - t0, tail: `${r.stdout ?? ''}${r.stderr ?? ''}`, ran };
  };
  const oneCommand = (r) => ({ ...r, failedFiles: ONE_COMMAND, slowFiles: ONE_COMMAND });
  if (!('picker' in def)) {
    const command = def.command.replaceAll('{changed}', files.map((f) => `"${f}"`).join(' '));
    return { ...oneCommand(done(await spawnWhileListening(command, [], { ...spawnOpts, shell: true }), 1)), totals: testCommandsIn(def.command) };
  }
  const listFile = join(tmpDir, 'changed.txt');
  writeFileSync(listFile, files.join('\n') + '\n');
  const picked = await spawnWhileListening(def.picker.replaceAll('{changed}', `"${listFile}"`), [], { ...spawnOpts, shell: true });
  const tests = (picked.stdout ?? '').split(/\r?\n/).map((s) => s.trim()).filter((s) => s && s !== NO_TESTS);
  if (picked.status !== 0 || picked.error) return { ...done(picked, 0), failedFiles: [], slowFiles: [] };
  if (picked.stderr?.trim()) log(picked.stderr.trim()); // what the picker says beside its list, such as a changed file with no test of its own
  if (!tests.length) return { exit: 0, ms: Date.now() - t0, tail: '', ran: 0, failedFiles: [], slowFiles: [] };
  const slashed = tests.map((t) => t.replace(/\\/g, '/'));
  const keep = await keepStage(def, files, listFile, spawnOpts, slashed, { root, ...keepIn });
  if (keep.kept.size) log(`${keep.kept.size} of ${slashed.length} test file(s) not run again, passed ${keep.since} with the same changed files and the same test file: ${[...keep.kept].join(', ')}`);
  const unkept = slashed.filter((t) => !keep.kept.has(t));
  if (!unkept.length) return { exit: 0, ms: Date.now() - t0, tail: '', ran: 0, failedFiles: [], slowFiles: [], per: keep.next([], []) };
  const left = unkept.filter((t) => !passedBefore.includes(t));
  const due = left.length ? left : unkept;
  if (due.length < unkept.length) log(`rerunning only the ${due.length} of ${unkept.length} test file(s) that did not pass on this code: ${due.join(', ')}`);
  const wanted = due.filter((t) => !inThisRun.has(t));
  const taken = Object.fromEntries(due.filter((t) => inThisRun.has(t)).map((t) => [t, inThisRun.get(t)]));
  if (wanted.length < due.length) log(`${due.length - wanted.length} of ${due.length} test file(s) not run again, passed earlier in this run on the same files: ${Object.entries(taken).map(([t, group]) => `${t} (${group})`).join(', ')}`);
  if (!wanted.length) return { exit: 0, ms: Date.now() - t0, tail: '', ran: 0, failedFiles: [], slowFiles: [], taken, per: keep.next(due, due) };
  const passedFile = join(tmpDir, 'passed.txt');
  rmSync(passedFile, { force: true });
  const limit = limitMs || Number(env.TEST_MAP_GROUP_TIMEOUT_MS) || groupTimeoutMs(wanted.length);
  // At the time limit, read before the tree kill: a file the kill ends is written as failed while `node --test` still runs.
  let atLimit;
  const beforeKill = () => { atLimit = resultLines(passedFile); };
  const r = done(await spawnWhileListening('node', nodeTestArgs(passedFile, wanted), { ...spawnOpts, timeout: limit, beforeKill }), wanted.length);
  const now = atLimit ?? resultLines(passedFile);
  const passedTests = slashed.filter((t) => now.includes(t) || !wanted.includes(t));
  const failedTests = wanted.filter((t) => !now.includes(t));
  // Over the time limit, a file with no result was too slow; otherwise every file that did not pass failed.
  const slowFiles = r.tooSlow ? failedTests.filter((t) => !now.includes(`${FAILED_MARK}${t}`)) : [];
  const failedFiles = r.exit === 0 ? [] : failedTests.filter((t) => !slowFiles.includes(t));
  const passedHere = wanted.filter((t) => now.includes(t));
  return { ...r, passedTests, failedTests, failedFiles, slowFiles, taken, passedHere, per: keep.next(wanted, passedHere) };
}

// ---- a pass kept per test file (Slice 596) ----
// A test file's pass counts in a later run while the changed files that picked it, their blobs and the test file's own blob are
// all the same. Only for a group with a `pairs` command (one `<test><tab><changed file>` line per pick). Everything reruns on
// `run --force`, without `pairs`, when `pairs` fails or leaves a picked test out, and when a file that decides the picks changed.
// Named from parts: a script's full name in a source makes every test that reaches this file depend on it (select-tests.mjs).
const PICK_DECIDERS = ['folder-groups', 'test-map'].map((name) => `skills/test-map/${name}.mjs`);
const noKeep = { kept: new Set(), since: '', next: () => undefined };
const blobOf = (blobs, f) => blobs.get(f) ?? 'deleted';

async function readPairs(def, listFile, spawnOpts, slashed) {
  const r = await spawnWhileListening(def.pairs.replaceAll('{changed}', `"${listFile}"`), [], { ...spawnOpts, shell: true });
  if (r.status !== 0 || r.error) return null;
  const by = new Map();
  for (const line of (r.stdout ?? '').split(/\r?\n/)) {
    const [test, changed] = line.split('\t').map((s) => s?.trim().replace(/\\/g, '/'));
    if (test && changed) by.set(test, [...(by.get(test) ?? []), changed]);
  }
  return slashed.every((t) => by.has(t)) ? by : null;
}

// Slice 614: the system this run is on, as a half is named; TEST_MAP_PLATFORM is a seam for tests (`linux`, `windows`).
export const platformOf = (env = process.env, platform = process.platform) => env.TEST_MAP_PLATFORM || (platform === 'win32' ? 'windows' : platform);

// A recorded pass counts when it was taken by the same half; a whole run (os null) also counts the half passes of its own system
// (a Windows-half pass on Windows, a Linux-half pass on Linux), never those of the other one.
const passCounts = (p, os, platform) => p.os === os || (os === null && HALF_OSES.includes(p.os) && p.os === platform);

async function keepStage(def, files, listFile, spawnOpts, slashed, { root, perTest, blobs, os = null, force = false, platform = platformOf() } = {}) {
  if (!def.pairs || files.some((f) => PICK_DECIDERS.includes(f))) return noKeep;
  const by = await readPairs(def, listFile, spawnOpts, slashed);
  if (!by) return noKeep;
  const have = blobs ?? workingBlobs(root);
  const passFor = (t) => ({ os, by: Object.fromEntries([...new Set(by.get(t))].sort().map((f) => [f, blobOf(have, f)])), own: blobOf(have, t) });
  const same = (t) => { const p = perTest?.[t]; const now = passFor(t); return !!p && passCounts(p, now.os, platform) && p.own === now.own && JSON.stringify(p.by) === JSON.stringify(now.by); };
  const kept = new Set(force || !perTest ? [] : slashed.filter(same));
  const at = [...kept].map((t) => perTest[t].at).sort()[0];
  const next = (ran, passed) => {
    // Every earlier pass stays, the other half's too (each is checked by its blobs when used), except a test run again now.
    const carried = Object.entries(perTest ?? {}).filter(([t]) => kept.has(t) || !ran.includes(t));
    return { ...Object.fromEntries(carried), ...Object.fromEntries(passed.map((t) => [t, { ...passFor(t), at: new Date().toISOString() }])) };
  };
  return { kept, since: at ? `at ${at}` : '', next };
}

// Slice 567d D4, D7: what a failed or too slow group leaves in the record for the next run of the same code.
function failureNotes(r, prior) {
  if (r.exit === 0) return {};
  const tooSlow = (prior?.tooSlow ?? 0) + (r.tooSlow ? 1 : 0);
  return { ...(tooSlow ? { tooSlow } : {}), ...(r.passedTests ? { passedTests: r.passedTests, failedTests: r.failedTests } : {}) };
}

function outcomeLine(r, tooSlowCount) {
  if (r.exit === 0) return 'passed';
  if (!r.tooSlow) return `FAILED (exit ${r.exit})`;
  return tooSlowCount > 1
    ? 'too slow a second time on the same code (time limit reached): stop rerunning it and fix what is slow'
    : 'too slow (time limit reached): one more try, `run` again with no other test run on the PC';
}

// The record's entry for this group, only when it failed on the files and code this run has.
const failedOnSameCode = (entry, hash, files) => (entry && entry.exit !== 0 && entry.hash === hash && Array.isArray(entry.files) && files.every((f) => entry.files.includes(f)) ? entry : null);

const tailOf = (text, n = 40) => text.split(/\r?\n/).slice(-n).join('\n');

export function recordMarkdown(record) {
  const ranAt = (r) => (r.head ? `, ran at head ${r.head.slice(0, 12)} on ${r.at}` : '');
  const state = (r) => (r.exit === null ? 'not finished' : `${r.tooSlow && r.exit === TIMEOUT_EXIT ? 'too slow, ' : ''}exit ${r.exit}`);
  const rows = Object.entries(record.groups).map(([g, r]) => `- ${g}: ${state(r)}, ${r.ms} ms, hash ${r.hash.slice(0, 12)}${ranAt(r)}${r.skipped ? ' (passed earlier, files unchanged)' : ''}${r.taken ? `; passed in an earlier group of the run: ${Object.entries(r.taken).map(([file, group]) => `${file} (${group})`).join(', ')}` : ''}`);
  return `# Tests run by test-map.mjs\n\nhead ${record.head}, written ${record.at}\n\n${rows.join('\n') || '- no groups ran'}\n`;
}

// Written to a sibling temp file and renamed over the target, so a run killed during a write leaves the earlier record whole.
export function writeAtomic(file, text, fsOps = { writeFileSync, renameSync }) {
  const tmp = `${file}.${process.pid}.tmp`;
  try {
    fsOps.writeFileSync(tmp, text);
    renameRetrying(tmp, file, fsOps);
  } catch (error) {
    try { rmSync(tmp, { force: true }); } catch { /* the write's own error is the one to report (Slice 597 C69) */ }
    throw error;
  }
}

// Windows refuses a rename over a file another program holds open without delete sharing.
const HELD_CODES = ['EPERM', 'EACCES', 'EBUSY'];
const HELD_WAITS_MS = [50, 100, 200, 400];
const sleepSync = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);

export function retryWhileHeld(action) {
  for (const wait of HELD_WAITS_MS) {
    try {
      return action();
    } catch (error) {
      if (!HELD_CODES.includes(error.code)) throw error;
      sleepSync(wait);
    }
  }
  return action();
}

// The same for a step that cannot wait asynchronously (`pick --tests`): tries every 250 ms for up to `limitMs`, says once after
// HELD_QUIET_MS that it waits, then throws the last error (Slice 597 C8).
export function retryHeldFor(action, limitMs, log = console.error, what = 'a held file or folder', pollMs = 250) {
  const since = Date.now();
  let said = false;
  for (;;) {
    try {
      return action();
    } catch (error) {
      if (!HELD_CODES.includes(error.code)) throw error;
      const waited = Date.now() - since;
      if (waited >= limitMs) throw new Error(`gave up waiting for ${what} after ${Math.round(waited / 1000)} s (${error.code}): another program holds it`, { cause: error });
      if (!said && waited >= HELD_QUIET_MS) { said = true; log(`waiting for ${what}: another program holds it (${error.code}); it tries again for up to ${Math.round(limitMs / 60000)} min`); }
      sleepSync(pollMs);
    }
  }
}

const renameRetrying = (from, to, fsOps) => retryWhileHeld(() => fsOps.renameSync(from, to));

// A record that stays held is warned about, not thrown: the run goes on and the next save writes every group again.
// Returns whether the record was saved; its .md twin, which nothing reads back, only warns.
export function writeRecord(file, record, fsOps = { writeFileSync, renameSync }, warn = console.error) {
  mkdirSync(dirname(file), { recursive: true });
  try {
    writeAtomic(file, JSON.stringify(record, null, 2), fsOps);
  } catch (error) {
    if (!HELD_CODES.includes(error.code)) throw error;
    warn(`test-map: the record was not saved (${error.code}, another program holds it open): ${file}`);
    return false;
  }
  try {
    writeAtomic(file.replace(/\.json$/, '.md'), recordMarkdown(record), fsOps);
  } catch (error) {
    warn(`test-map: the record's .md copy was not saved (${error.code ?? error.message}); the record itself was: ${file}`);
  }
  return true;
}

// The record as it is now with this run's entries, saved. One that can't be read is not written over: it may hold
// another run's passes.
function saveRecord(root, file, latestRecord, warn, fsOps) {
  let record;
  try {
    record = latestRecord();
  } catch (error) {
    warn(`test-map: the record was not saved: ${error.message}`);
    return false;
  }
  record.head = headSha(root);
  record.at = new Date().toISOString();
  return writeRecord(file, record, fsOps, warn);
}

// ---- the run log (Slice 564a): one line per `run`, beside the record ----
export const NOT_COUNTED = 'not counted';
export const RAN = 'ran';
export const PASSED_EARLIER = 'passed earlier';
export const LEFT_TO_GITHUB = 'left to GitHub';
export const WAITS_FOR_PUSH = 'waits for the push'; // not tested, so its row has no exit code
// The summary lines `node --test` and `dotnet test` print (the slice file, A1). A chain of commands prints one per command.
const CASE_LINES = [/^ℹ tests (\d+)\r?\nℹ suites /gm, /^Test run summary:.*\r?\n[ \t]+total: (\d+)/gm];

// The parts of a shell command that are sure to print a count line each: the ones that start `node --test` or `dotnet test`.
// What any other part prints (a script, a wrapper) can't be known, so it asks for no line (Slice 597 C78).
const TEST_COMMAND = /^\s*(?:node(?:\.exe)?\s+(?:-\S+\s+)*--test(?![\w-])|dotnet(?:\.exe)?\s+test(?![\w-]))/;
export const testCommandsIn = (command) => command.split(/[;&|\n]+/).filter((part) => TEST_COMMAND.test(part)).length;

// `commands`: how many count lines the output should hold (a picker's `node --test` prints one, however many files); fewer is
// a partial sum, which says nothing true, so it is `not counted` (Slice 597 C78).
export function countCases(output, commands = 0) {
  const found = CASE_LINES.flatMap((line) => [...output.matchAll(line)].map((m) => Number(m[1])));
  return found.length && found.length >= commands ? found.reduce((sum, n) => sum + n, 0) : NOT_COUNTED;
}

export const runLogPath = (recordFile) => `${recordFile.replace(/\.json$/, '')}.log.jsonl`;

// One line per run, found again by its id and replaced, so a run stopped partway has its finished groups on record.
// Returns the line's number, or null when the log can't be written (the run itself still counts).
function writeRunLog(file, entry, warn) {
  try {
    mkdirSync(dirname(file), { recursive: true });
    const lines = existsSync(file) ? readFileSync(file, 'utf8').split('\n').filter(Boolean) : [];
    const own = lines.findIndex((l) => l.startsWith(`{"id":"${entry.id}"`));
    const at = own < 0 ? lines.length : own;
    lines[at] = JSON.stringify(entry);
    writeAtomic(file, `${lines.join('\n')}\n`, { writeFileSync, renameSync });
    return at + 1;
  } catch (error) {
    warn(`test-map: the run log was not written (${error.code ?? error.message}): ${file}`);
    return null;
  }
}

const unrunRow = (group, status, exit) => ({ group, status, exit, seconds: 0, commands: 0, cases: 0 });

// `queuedMs`: the time waited in line, which is not run time; said apart when a tenth of a minute or more (Slice 597 C39).
export function runTotals(rows, ms, queuedMs = 0) {
  const ran = rows.filter((r) => r.status === RAN);
  const counted = ran.filter((r) => r.cases !== NOT_COUNTED);
  const uncounted = ran.length - counted.length;
  const sum = counted.reduce((total, r) => total + r.cases, 0);
  const note = uncounted ? ` (${uncounted} group(s) ${NOT_COUNTED})` : '';
  const cases = uncounted && !counted.length ? `test cases ${NOT_COUNTED}` : `${sum} test cases${note}`;
  return `this run: ${ran.length} group(s) run, ${rows.length - ran.length} skipped, ${cases}, ${(Math.max(0, ms - queuedMs) / 60000).toFixed(1)} minutes${queuedMs >= 6000 ? `, plus ${(queuedMs / 60000).toFixed(1)} minutes in line` : ''}`;
}

// Slice 564c C2, from a folder's third run on: how many runs it has had and the groups of this run whose files differ
// from what the earlier runs logged. It only says so.
function repeatRunLine(logFile, number, hashes) {
  const seen = new Map();
  for (const line of readFileSync(logFile, 'utf8').split('\n').slice(0, number - 1)) {
    try { for (const [group, hash] of Object.entries(JSON.parse(line).hashes ?? {})) seen.set(group, hash); } catch { /* a damaged line */ }
  }
  const changed = [...hashes].filter(([group, hash]) => seen.get(group) !== hash).map(([group]) => group);
  const since = seen.size ? changed.join(', ') || 'none' : 'not known';
  return `this folder has had ${number} runs; groups whose files changed since the last run: ${since}`;
}

// ---- what the log says about a run (Slice 564 part I) ----
export const FIRST_RUN = 'first run';
export const CHANGES_NOT_KNOWN = 'not known: the run before kept no file list';
const NAMES_KEPT = 20;
const STOP_SIGNALS = ['SIGINT', 'SIGTERM', 'SIGHUP', 'SIGBREAK'];

const capped = (files) => ({ files: files.slice(0, NAMES_KEPT), ...(files.length > NAMES_KEPT ? { more: files.length - NAMES_KEPT } : {}) });

// The tree of the folder's last logged run, to name what changed since.
const treeFile = (recordFile) => `${recordFile.replace(/\.json$/, '')}.tree.json`;

function savedTree(recordFile) {
  try { return JSON.parse(readFileSync(treeFile(recordFile), 'utf8')); } catch { return null; }
}

function saveTree(recordFile, blobs, warn) {
  try {
    writeAtomic(treeFile(recordFile), JSON.stringify(Object.fromEntries(blobs)), { writeFileSync, renameSync });
  } catch (error) {
    warn(`test-map: the file list for the next run was not saved (${error.code ?? error.message})`);
  }
}

// Every file whose content differs, added and deleted ones too.
function differing(before, blobs) {
  const names = new Set([...Object.keys(before), ...blobs.keys()]);
  return [...names].filter((f) => before[f] !== blobs.get(f)).sort();
}

function loggedRuns(logFile) {
  let lines;
  try { lines = readFileSync(logFile, 'utf8').split('\n').filter((l) => l.trim()); } catch { return []; }
  return lines.flatMap((line) => { try { return [JSON.parse(line)]; } catch { return []; /* a damaged line */ } });
}

const lastLogged = (logFile) => loggedRuns(logFile).at(-1) ?? null;

// Slice 597 C105: the newest run that did not finish and is not still going, unless a finished run of everything came after it;
// a line another run logged after it (a `--group` run, a run that is still going) does not hide it.
function lastUnfinished(logFile) {
  const runs = loggedRuns(logFile);
  const full = runs.findLastIndex((r) => r.finished !== false && r.how !== '--group');
  return runs.slice(full + 1).findLast((r) => r.finished === false && !(r.pid !== process.pid && lockIsLive(r, recentStartTime))) ?? null;
}

// How a run that did not finish ended, as far as its log line says.
export const causeText = (run) => run.ended ?? `cause not recorded${run.running ? ` (it was ${run.running})` : ''}`;

function unfinishedLine(last) {
  if (last?.finished !== false) return null;
  if (last.pid !== process.pid && lockIsLive(last, recentStartTime)) return null; // still going
  return `the run before this one (started ${last.at}, head ${String(last.head).slice(0, 12)}) did not finish: ${causeText(last)}`;
}

const cpuTimes = () => cpus().reduce((sum, { times }) => ({
  idle: sum.idle + times.idle,
  all: sum.all + Object.values(times).reduce((a, b) => a + b, 0),
}), { idle: 0, all: 0 });

// Percent of the PC's processors busy over `ms`; os.loadavg() is always 0 on Windows.
export async function processorLoad(ms = 1000) {
  const before = cpuTimes();
  await new Promise((done) => setTimeout(done, ms));
  const after = cpuTimes();
  const all = after.all - before.all;
  return all > 0 ? Math.min(100, Math.max(0, Math.round(100 * (1 - (after.idle - before.idle) / all)))) : 0;
}

function waitingRuns() {
  try { return waitingLine(lockPath(), recentStartTime, {}).length; } catch { return 0; }
}

// TEST_MAP_LOAD_MS is a test seam: how long the load is measured.
async function measureLoad(run) {
  run.load = await processorLoad(Number(process.env.TEST_MAP_LOAD_MS) || 1000);
  run.waiting = waitingRuns();
}

// Returns the call that stops listening.
function onStopSignal(stop) {
  const listening = STOP_SIGNALS.map((signal) => [signal, () => stop(signal)]);
  for (const [signal, listener] of listening) process.on(signal, listener);
  return () => listening.forEach(([signal, listener]) => process.off(signal, listener));
}

// Seconds this run has waited for its turn, a wait still going included, so a run stopped while waiting keeps it.
export const queuedSeconds = (run, now = Date.now()) => Math.round((run.queuedMs + (run.askedAt ? now - run.askedAt : 0)) / 100) / 10;

// `finished` stays false in the line of a run that was stopped or threw.
function logRun(opts, run, file, io, finished) {
  const entry = {
    id: run.id, at: new Date(run.started).toISOString(), head: run.head ?? headSha(opts.root), how: run.how,
    pid: process.pid, processStart: recentStartTime(process.pid), finished, running: run.running, ended: run.ended,
    load: run.load, waiting: run.waiting, queued: queuedSeconds(run), changed: run.changed, hashes: run.hashes, groups: run.rows,
  };
  run.logged = true;
  return writeRunLog(runLogPath(file), entry, io.err);
}

// A run stopped by a signal writes which one before it goes. Its tests are not killed, as without a listener.
function stopRun(opts, run, file, io, signal) {
  run.ended = `signal ${signal}`; // Slice 597 C79, C103: a line even when the run had not logged yet, and the groups left to GitHub
  for (const name of run.dueGitHub ?? []) if (!run.rows.some((r) => r.group === name)) run.rows.push(unrunRow(name, LEFT_TO_GITHUB, null));
  logRun(opts, run, file, io, false);
  io.err(`test-map: stopped by ${signal}`);
  process.exit(128 + (constants.signals[signal] ?? 0));
}

function logThrown(opts, run, file, io, error) {
  run.ended = `error: ${String(error.message).split('\n')[0]}`;
  try { logRun(opts, run, file, io, false); } catch { /* the error itself is thrown on */ }
}

function reportRun(opts, run, file, io) {
  const number = logRun(opts, run, file, io, true);
  if (run.refused) { // Slice 597 C96: a refused run tested nothing
    io.out(`run ${number ?? '(not logged)'} for this folder`);
    io.out('this run was refused: no group was tested and nothing was recorded, which is not a pass');
    return;
  }
  io.out(run.saved === false ? `the record was not saved, so \`verify\` will not see these passes: run again (${file})` : `record: ${file}`);
  io.out(`run ${number ?? '(not logged)'} for this folder`);
  io.out(runTotals(run.rows, Date.now() - run.started, run.queuedMs));
  const waiting = run.rows.filter((r) => r.status === WAITS_FOR_PUSH).map((r) => r.group);
  if (waiting.length) io.out(`${waiting.length} group(s) not tested, which is not a pass: ${waiting.join(', ')}: ${run.behind ? 'pull the pull request\'s newer commits, then run again' : 'commit and push, then GitHub runs them'}`);
}

// Slice 597 C38, C76: a bare `run --linux` or `--windows`, or `--files`, is not `plain` either.
const howStarted = (argv) => ['--group', '--base', '--files', '--files-from', '--linux', '--windows-all', '--windows'].find((flag) => argv.includes(flag)) ?? 'plain';

// ---- GitHub's finished jobs (Slice 567b B2 to B4; what a job looks like: the slice file, part A1) ----
// One budget for every call of one command, under the merge gate's 60 s, so an unreachable GitHub is answered here as
// "can't be read" rather than cut off by the gate.
export const GH_BUDGET_MS = 45_000;
const FAILED_CONCLUSIONS = ['failure', 'timed_out'];
const COMPLETED = 'completed';

const runGh = (args, { cwd, timeout }) => execFileSync('gh', args, { cwd, encoding: 'utf8', timeout, stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 64 * 1024 * 1024 });

// Every call is a read, so one that failed is asked once more, within the same budget. The same question is asked of GitHub once per budget
// (Slice 595 item 5: every call costs seconds on a loaded PC); an answer that failed is never kept.
export function budgetedGh(root, gh) {
  const end = Date.now() + GH_BUDGET_MS;
  const answers = new Map();
  const ask = (args) => {
    const left = end - Date.now();
    if (left <= 0) throw new Error(`no answer within ${GH_BUDGET_MS} ms`);
    return gh(args, { cwd: root, timeout: left });
  };
  return (args) => {
    const key = JSON.stringify(args);
    if (answers.has(key)) return answers.get(key);
    let answer;
    try { answer = ask(args); } catch { answer = ask(args); }
    answers.set(key, answer);
    return answer;
  };
}

// Every page of a list endpoint; --jq prints one JSON object per line. gh fills {owner}/{repo} from the cwd's repository.
const ghRead = (call, route, jq, flags) => call(['api', ...flags, `repos/{owner}/{repo}/${route}`, '--jq', jq]).split(/\r?\n/).filter(Boolean).map((l) => JSON.parse(l));
const ghItems = (call, route, jq) => ghRead(call, route, jq, ['--paginate']);
const ghPage = (call, route, jq) => ghRead(call, route, jq, []); // the first page only

const ghError = (e) => String(e.stderr || e.message).trim().split(/\r?\n/)[0];

// A re-run run is read with every attempt: GitHub's default shows the latest only, which may have reached no verdict.
function runJobs(call, run) {
  const all = run.run_attempt > 1 ? 'filter=all&' : '';
  return ghItems(call, `actions/runs/${run.id}/jobs?${all}per_page=100`, '.jobs[] | {name, status, conclusion, html_url, run_attempt}');
}

const namedJobs = (run, job) => run.jobs.filter((j) => j.name === job)
  .map((j) => ({ ...j, runId: run.id, attempt: j.run_attempt ?? run.run_attempt ?? 1, event: run.event, runDone: run.status === COMPLETED }));
const newestFirst = (jobs) => [...jobs].sort((a, b) => b.runId - a.runId || b.attempt - a.attempt);
const hasFailed = (j) => FAILED_CONCLUSIONS.includes(j.conclusion);

// The job that speaks for one attempt, over ALL its jobs of that name: a failed one, else a success only when all succeeded.
const attemptVerdict = (jobs) => jobs.find(hasFailed) ?? (jobs.every((j) => j.conclusion === 'success') ? jobs[0] : undefined);

// The newest attempt per event that reached a verdict: a later skipped or cancelled run or attempt does not hide it.
// Exception (Slice 597 C17): the newest attempt of an older run that was re-run (attempt 2 or more) and failed still speaks, for
// the order of run ids does not say which came last.
function verdicts(jobs) {
  const byEvent = new Map();
  const rerun = new Map();
  const seen = new Set(); // runs whose newest attempt that reached a verdict is already looked at
  for (const j of newestFirst(jobs)) {
    const verdict = attemptVerdict(jobs.filter((o) => o.runId === j.runId && o.attempt === j.attempt));
    if (!verdict) continue;
    if (!byEvent.has(j.event)) { byEvent.set(j.event, verdict); seen.add(j.runId); continue; }
    if (seen.has(j.runId)) continue; // a later attempt of this run decided already
    seen.add(j.runId);
    if (j.attempt > 1 && hasFailed(verdict)) rerun.set(j.runId, verdict);
  }
  return [...byEvent.values(), ...rerun.values()];
}

// A finished run adds nothing when newer runs of its workflow and event already gave every named job a verdict.
function isAnswered(read, run, lines) {
  if (run.status !== COMPLETED) return false;
  if (run.run_attempt > 1) return false; // a re-run is newer than runs with a higher id, so those do not answer for it (C17)
  const newer = read.filter((r) => r.path === run.path && r.event === run.event);
  return lines.filter((l) => l.workflow === run.path).every((l) => verdicts(newer.flatMap((r) => namedJobs(r, l.job))).length > 0);
}

const withPlainPath = (run) => ({ ...run, path: String(run.path).split('@')[0] });

// The head's runs of the named workflows, newest first, each with its jobs. One `gh` call per run shares the time
// budget, so a run that cannot change the answer is not read.
function headRuns(call, sha, lines) {
  const runs = ghItems(call, `actions/runs?head_sha=${sha}&per_page=100`, '.workflow_runs[] | {id, path, event, status, conclusion, run_attempt}')
    .map(withPlainPath)
    .filter((r) => lines.some((l) => l.workflow === r.path))
    .sort((a, b) => b.id - a.id);
  const read = [];
  for (const run of runs) {
    if (!isAnswered(read, run, lines)) read.push({ ...run, jobs: runJobs(call, run) });
  }
  return read;
}

// state: success | failed | running | missing | the conclusion of a job that reached no verdict (skipped, cancelled, neutral).
// A `needs:` job appears late, so a run still going counts as running when it does not list the job yet, and also when the
// job succeeded in it: a second job of that name may still come. A failed job reads as failed at once.
export function jobState(runs, { workflow, job }) {
  const own = runs.filter((r) => r.path === workflow);
  const jobs = own.flatMap((r) => namedJobs(r, job));
  const decided = verdicts(jobs);
  // Slice 597 C71: a failure of an attempt that GitHub is re-running now is not final: the job reads as running.
  const reRunning = (j) => own.some((r) => r.id === j.runId && r.status !== COMPLETED && (r.run_attempt ?? 1) > j.attempt);
  const failed = decided.find((j) => hasFailed(j) && !reRunning(j));
  if (failed) return { state: 'failed', url: failed.html_url };
  const open = jobs.find((j) => j.status !== COMPLETED);
  const pending = own.find((r) => r.status !== COMPLETED && !namedJobs(r, job).some((j) => j.attempt === (r.run_attempt ?? 1)));
  const early = decided.find((j) => !j.runDone);
  const rerun = decided.find((j) => hasFailed(j) && reRunning(j));
  if (open || pending || early || rerun) return { state: 'running', url: (open ?? early ?? rerun)?.html_url };
  if (decided.length) return { state: 'success', url: decided[0].html_url };
  // A skip in a run that is still going is not final (a failed `needs:` job skips the rest too): GitHub is not done (Slice 597 C16).
  const skippedInOpenRun = own.find((r) => r.status !== COMPLETED && namedJobs(r, job).some((j) => j.conclusion === 'skipped'));
  if (skippedInOpenRun) return { state: 'running', url: namedJobs(skippedInOpenRun, job)[0].html_url };
  const last = newestFirst(jobs).find((j) => j.conclusion !== 'success'); // never a sibling's success for an undecided group
  return last ? { state: last.conclusion ?? 'missing', url: last.html_url } : { state: 'missing' };
}

// ---- a skipped job that passed earlier on the same pull request (Slice 588) ----
// A repo's jobs may skip themselves when they passed on an earlier commit and nothing on their list changed since. Such a
// job counts as passed only when all of it can be proven here again; any doubt leaves the head's state as it was.
const SKIPPED = 'skipped';
const CANCELLED = 'cancelled';
const PULL_REQUEST = 'pull_request';
const QUIET = ['success', SKIPPED]; // a run or job that ended in anything else speaks against the job
const RUN_FIELDS = '{id, path, event, status, conclusion, run_attempt, head_sha, pulls: [.pull_requests[]?.number]}';

// Reads each key once; a key that could not be read throws the same error each time, without another try.
function remember(read) {
  const kept = new Map();
  const attempt = (key) => { try { return { value: read(key) }; } catch (error) { return { error }; } };
  return (key) => {
    if (!kept.has(key)) kept.set(key, attempt(key));
    const { value, error } = kept.get(key);
    if (error) throw error;
    return value;
  };
}

// GitHub lists a skipped matrix job without its leg: `selftests` for `selftests (pwsh)`.
const matrixName = (job) => /^(.+) \([^()]*\)$/.exec(job)?.[1];
const jobsAbout = (run, job) => [...namedJobs(run, job), ...namedJobs(run, matrixName(job))];

// GitHub also lists a job as skipped when a job it needs failed or the run was cancelled first, so only a skip in a run
// that ended well counts.
const CALM_RUNS = [...QUIET, 'neutral'];
const skippedInBadRun = (run, jobs) => jobs.some((j) => j.conclusion === SKIPPED) && !CALM_RUNS.includes(run.conclusion);

function isSkippedOnHead(runs, { state, workflow, job }) {
  if (state !== SKIPPED && state !== 'missing') return false;
  const listing = runs.filter((r) => r.path === workflow).map((run) => ({ run, jobs: jobsAbout(run, job) }));
  const jobs = listing.flatMap((l) => l.jobs);
  if (listing.some((l) => skippedInBadRun(l.run, l.jobs))) return false;
  return jobs.length > 0 && jobs.every((j) => j.conclusion === SKIPPED);
}

// What one run says about the job, its newest attempt first: the job that passed, null for a refusal, undefined for nothing.
function runVerdict(run, job) {
  if (run.status !== COMPLETED) return null;
  const jobs = newestFirst(jobsAbout(run, job));
  // Slice 601: a run cancelled before it got any job says nothing; a cancelled run with jobs still refuses.
  if (!jobs.length) return QUIET.includes(run.conclusion) || (run.conclusion === CANCELLED && !run.jobs?.length) ? undefined : null;
  for (const attempt of new Set(jobs.map((j) => j.attempt))) {
    const own = jobs.filter((j) => j.attempt === attempt);
    if (!own.every((j) => QUIET.includes(j.conclusion)) || skippedInBadRun(run, own)) return null;
    const named = own.filter((j) => j.name === job);
    if (named.some((j) => j.conclusion === 'success')) return attemptVerdict(named) ?? null;
  }
  return undefined;
}

// The one open pull request whose head is `sha`, with its branch's runs, newest first; null when there is not exactly one.
// Only one page of runs: a pass further back is not found, so it does not count.
function pullRequestRuns(call, sha) {
  const pulls = ghItems(call, `commits/${sha}/pulls`, '.[] | {number, state, sha: .head.sha, branch: .head.ref}');
  const open = pulls.filter((p) => p.state === 'open' && p.sha === sha);
  if (open.length !== 1) return null;
  const route = `actions/runs?branch=${encodeURIComponent(open[0].branch)}&event=${PULL_REQUEST}&per_page=100`;
  const runs = ghPage(call, route, `.workflow_runs[] | ${RUN_FIELDS}`).map(withPlainPath);
  return { number: open[0].number, runs: runs.sort((a, b) => b.id - a.id) };
}

// { sha, url } of the pass the newest run that says anything about the job holds, else null. A run of a commit no longer on
// the branch, of another pull request, or of a commit where the job's work differs from the head's (`sameAt`) ends the walk;
// that is asked of git before the run's jobs are asked of GitHub, as one `gh` call takes over half a second.
function earlierPass({ pull, commits, jobsOf }, { workflow, job }, sameAt) {
  for (const run of pull.runs.filter((r) => r.path === workflow)) {
    if (run.event !== PULL_REQUEST || !run.pulls.includes(pull.number) || !commits.has(run.head_sha)) return null;
    if (!sameAt(run.head_sha)) return null;
    const verdict = runVerdict({ ...run, jobs: jobsOf(run) }, job);
    if (verdict !== undefined) return verdict && { sha: run.head_sha, url: verdict.html_url };
  }
  return null;
}

// The head's own jobs were read already; they are read again only when their run was still going then.
function jobReader(call, headRead) {
  const done = new Map(headRead.filter((r) => r.status === COMPLETED).map((r) => [`${r.id}/${r.run_attempt}`, r.jobs]));
  const read = remember((key) => runJobs(call, JSON.parse(key)));
  return ({ id, run_attempt }) => done.get(`${id}/${run_attempt}`) ?? read(JSON.stringify({ id, run_attempt }));
}

const listAt = (root, sha) => JSON.stringify(JSON.parse(git(root, 'show', `${sha}:${LIST_PATH}`).join('\n')));
// A changed list, workflow or runner can make the same job do something else.
const steersJobs = (file) => file === LIST_PATH || (file.startsWith('.github/') && !file.endsWith('.md'));

// (group, commit) -> whether the group's job would do the same work at that commit as at the head. Only the files that
// differ are looked at (deleted ones too): git's work counts against the time budget, so whole trees are not read.
function sameWork(list, root, sha) {
  const changedSince = remember((commit) => changedBetween(root, commit, sha));
  return (name, commit) => {
    const files = changedSince(commit);
    return !files.some(steersJobs) && !feeding(list, name, files).length;
  };
}

// The names among `names` that no merge of base..sha asks to be tested again, by the rule a kept pass obeys (Slice 564g):
// a job may run a narrowed set of groups, so its pass does not prove a group ran on what a merge brought in before it. A
// merge after the pass counts too: files equal to those of the pass do not undo a resolution by hand.
function keptAcrossMerges(list, root, base, sha, names) {
  const merges = git(root, 'rev-list', '--merges', '--parents', `${base}..${sha}`);
  if (!merges.length) return new Set(names);
  const state = { list, root, pending: new Set(names), asked: new Map() };
  for (const [merge, first, second, third] of merges.map((line) => line.split(' '))) {
    if (third || !isAncestor(root, second, base)) return new Set();
    askForMerge(state, merge, first, second);
  }
  return state.pending;
}

// The skipped groups a merge leaves open to an earlier pass, and what the walk for it needs; null when none can have one.
function passWalk(call, headRead, skipped, { list, sha, root, base }) {
  if (listAt(root, sha) !== JSON.stringify(list)) return null;
  const commits = new Set(git(root, 'rev-list', `${base}..${sha}`));
  const kept = keptAcrossMerges(list, root, base, sha, skipped.map(([name]) => name));
  const open = skipped.filter(([name]) => kept.has(name));
  const pull = open.length ? pullRequestRuns(call, sha) : null;
  if (!pull) return null;
  return { open, history: { pull, commits, jobsOf: jobReader(call, headRead) }, same: sameWork(list, root, sha) };
}

// Whatever GitHub or git does not answer, or not in time, proves nothing: the head's state stays, with the error.
const unreadPass = (s, error) => ({ ...s, unread: ghError(error) });

// The group's state with the earlier pass, or with `unread`; null when there is no pass that counts.
function carriedPass({ history, same }, name, s) {
  try {
    const pass = earlierPass(history, s, (commit) => same(name, commit));
    return pass && { ...s, state: 'success', url: pass.url, passedOn: pass.sha };
  } catch (error) {
    return unreadPass(s, error);
  }
}

// group name -> the new state of a skipped group: passed earlier, or not to be read. No entry: the head's state stands.
function carriedPasses(call, headRead, skipped, at) {
  if (!at.base || !skipped.length) return new Map();
  let walk;
  try {
    walk = passWalk(call, headRead, skipped, at);
  } catch (error) {
    return new Map(skipped.map(([name, s]) => [name, unreadPass(s, error)]));
  }
  const found = (walk?.open ?? []).map(([name, s]) => [name, carriedPass(walk, name, s)]);
  return new Map(found.filter(([, state]) => state));
}

const unreadLine = (name, s) => `${name}: GitHub can't be read (${s.unread}): ${jobLabel(s)} is skipped on this commit and its earlier pass is not proven, so it is not a pass`;

// group name -> {state, url, ...the github line}; {state: 'unreadable', error} when GitHub does not answer. `passedOn`: the
// earlier commit whose pass counts for a job skipped on this one; needs `base`, the ref the branch is compared with.
// `unread`: the job is skipped on this commit and whether it passed earlier could not be read.
export function githubStates(list, names, sha, root, gh = runGh, base = null, noWalk = new Set()) {
  const named = names.filter((n) => list.groups?.[n]?.github);
  if (!named.length) return new Map();
  const line = (n) => list.groups[n].github;
  const call = budgetedGh(root, gh);
  try {
    const runs = headRuns(call, sha, named.map(line));
    const states = new Map(named.map((n) => [n, { ...line(n), ...jobState(runs, line(n)) }]));
    // A group whose pass the PC record already holds needs no walk through the branch's history (Slice 597 C13).
    const skipped = [...states].filter(([n, s]) => !noWalk.has(n) && isSkippedOnHead(runs, s));
    return new Map([...states, ...carriedPasses(call, runs, skipped, { list, sha, root, base })]);
  } catch (e) {
    return new Map(named.map((n) => [n, { ...line(n), state: 'unreadable', error: ghError(e) }]));
  }
}

const jobLabel = (s) => `GitHub job "${s.job}" (${s.workflow})`;
const jobLink = (s) => `${s.passedOn ? ` (skipped on this commit, passed on commit ${short(s.passedOn)}, its files unchanged since)` : ''}${s.url ? ` ${s.url}` : ''}`;

// Starts the line printed before a wait on `gh`; the merge gate leaves that line out of its refusal.
export const ASKING_GITHUB = 'asking GitHub';

// States in which GitHub has the group: it is running there or has answered for this commit.
const GITHUB_HAS_IT = ['success', 'failed', 'running'];

// The branch's open pull request as { head }, or null: without one everything runs on the PC.
function openPullRequest(root, gh) {
  const branch = git(root, 'rev-parse', '--abbrev-ref', 'HEAD')[0];
  if (branch === 'HEAD') return null;
  const [pull] = JSON.parse(budgetedGh(root, gh)(['pr', 'list', '--head', branch, '--state', 'open', '--json', 'number,headRefOid', '--limit', '1']));
  return pull ? { head: pull.headRefOid } : null;
}

// Slice 597 C29: the pull request's head holds this commit, so the worktree needs a pull, not a push.
function isBehind(root, head, pullHead) {
  return spawnSync('git', ['-C', root, 'merge-base', '--is-ancestor', head, pullHead], { stdio: 'ignore' }).status === 0;
}

// Slice 582: the `github` groups whose code GitHub does not have yet, each with the reason. `pull` null: none.
function waitingForPush(list, root, groups, hashes, pull) {
  const named = pull ? groups.filter((g) => list.groups[g.group].github) : [];
  if (!named.length) return new Map();
  const committed = hashesFor(list, named, commitBlobs(root, 'HEAD'));
  const head = headSha(root);
  const unpushed = head === pull.head ? null : isBehind(root, head, pull.head) ? `commit ${short(head)} is behind the pull request's head: pull first` : `commit ${short(head)} is not the pull request's head`;
  const why = (g) => (committed.get(g.group) === hashes.get(g.group) ? unpushed : 'its files have uncommitted changes');
  return new Map(named.map((g) => [g.group, why(g)]).filter(([, reason]) => reason));
}

// What GitHub does for this run: `onGitHub`, the groups it runs for this head, and `waits`, those it gets with the next push.
// Inside a GitHub job nothing is left out: that job is the one running the group.
function askGitHub(opts, list, groups, hashes, io) {
  const nothing = { onGitHub: new Map(), waits: new Map(), pull: null };
  const named = groups.filter((g) => list.groups[g.group].github);
  if (opts.group || !named.length || (io.env ?? process.env).GITHUB_ACTIONS === 'true') return nothing;
  const gh = io.gh ?? runGh;
  io.out(`${ASKING_GITHUB} which groups it runs...`);
  let pull;
  try {
    pull = openPullRequest(opts.root, gh);
  } catch (e) {
    io.out(`GitHub can't be read (${ghError(e)}): every group runs here`);
  }
  if (!pull) return nothing;
  const waits = waitingForPush(list, opts.root, named, hashes, pull);
  const pushed = named.map((g) => g.group).filter((name) => !waits.has(name));
  const states = githubStates(list, pushed, headSha(opts.root), opts.root, gh, opts.base);
  for (const [name, s] of states) if (s.state === 'unreadable') io.out(`${name}: GitHub can't be read (${s.error}): it runs here`);
  for (const [name, s] of states) if (s.unread) io.out(`${unreadLine(name, s)}: it runs here`);
  return { onGitHub: new Map([...states].filter(([, s]) => GITHUB_HAS_IT.includes(s.state))), waits, pull };
}

// Returns false for a job that already failed, so `run` does not end green over it.
function reportGitHubRun(name, s, io) {
  io.out(`${name}: GitHub runs this, ${jobLabel(s)} is ${s.state === 'success' ? 'passed' : s.state}${jobLink(s)}`);
  return s.state !== 'failed';
}

// ---- the host test lock (Slice 560a): one test run at a time on this PC, for every repo that holds this file ----
// The lock file is shared with run-suite.mjs, which imports these. Each waiter has its own ticket file beside it
// (`<lock>.wait-<time>-<pid>-...`), so the line is first come, first served. A gone holder or waiter is skipped.
export const LOCK_ENV = 'RUN_SUITE_LOCK_FILE';
// The holder's pid, handed to the processes it starts: a run-suite.mjs inside a group uses that lock, never waits for it.
export const HELD_ENV = 'RUN_SUITE_LOCK_HELD';
const LOCK_POLL_MS = 500;
const LOCK_REPORT_MS = 60 * 1000;
const PROCESS_READ_TTL_MS = 30 * 1000;

// First line a run prints: wait-log.mjs reads it from the log to tell this run from the others in the line.
export const runPidLine = () => `this run is pid ${process.pid}`;

export function lockPath() {
  return process.env[LOCK_ENV] || join(tmpdir(), 'run-suite.lock');
}

// Slice 594: the short lock and its own line sit beside the host lock (`run-suite-short.lock`).
const SHORT_SUFFIX = '-short.lock';
export const hostLockOf = (file) => (file.endsWith(SHORT_SUFFIX) ? `${file.slice(0, -SHORT_SUFFIX.length)}.lock` : file);
export const shortLockPath = (file = lockPath()) => (file.endsWith(SHORT_SUFFIX) ? file : `${file.replace(/\.lock$/, '')}${SHORT_SUFFIX}`);
export const SHORT_LIMIT_MS = 2 * 60 * 1000;
export const shortLimitMs = (env = process.env) => Number(env.TEST_MAP_SHORT_LIMIT_MS) || SHORT_LIMIT_MS;

// 'gone', 'refused' (the pid is in use by a process this one may not open: elevated, protected or another user's) or 'open'.
export function pidAnswer(pid) {
  try { process.kill(pid, 0); return 'open'; } catch (error) { return error.code === 'EPERM' ? 'refused' : 'gone'; }
}

const pidAlive = (pid) => pidAnswer(pid) !== 'gone';

// What a run's process is called on Windows, the only OS where programName answers.
const RUN_PROGRAM = 'node.exe';

// The program name of a process, or null when it cannot be read. `tasklist` also names processes this one may not open.
// Windows only: elsewhere the answer is always null.
export function programName(pid) {
  if (process.platform !== 'win32') return null;
  const run = spawnSync('tasklist', ['/FI', `PID eq ${Number(pid)}`, '/FO', 'CSV', '/NH'], { encoding: 'utf8', timeout: 15000 });
  const row = /^"([^"]+)","(\d+)"/.exec((run.stdout ?? '').trim());
  return run.status === 0 && row && Number(row[2]) === Number(pid) ? row[1] : null;
}

// When the process with this pid started (an ISO string, whole seconds), or null when it cannot be read. A reused pid has
// another start time, so the pid alone never proves the run that wrote the lock is still running.
export function processStartTime(pid) {
  const win = process.platform === 'win32';
  const command = win ? 'powershell' : 'ps';
  const args = win
    ? ['-NoProfile', '-Command', `(Get-Process -Id ${Number(pid)}).StartTime.ToUniversalTime().ToString('s')`]
    : ['-o', 'lstart=', '-p', String(Number(pid))];
  const run = spawnSync(command, args, { encoding: 'utf8', timeout: 15000 });
  const text = (run.stdout ?? '').trim();
  return run.status === 0 && text ? text : null;
}

// A waiter asks twice a second: reading a start time or a name starts a process, so an answer is kept for a while.
function keptForAWhile(read) {
  const answers = new Map();
  return (pid) => {
    const known = answers.get(pid);
    if (known && (pid === process.pid || Date.now() - known.read < PROCESS_READ_TTL_MS)) return known.value;
    const value = read(pid);
    answers.set(pid, { value, read: Date.now() });
    return value;
  };
}
export const recentStartTime = keptForAWhile(processStartTime);
const recentProgramName = keptForAWhile(programName);

// A lock or ticket is stale when its pid is gone, when both start times are known and differ (a reused pid), or when the
// start time is unknown, the pid refuses to be opened and its program is read and is not node (a reused pid too: a
// protected process). An elevated run also refuses, but is named node, so it stays live; so does an unreadable name.
// `probe` is a test seam.
export function lockIsLive(holder, startOf, { answer = pidAnswer, name = recentProgramName, log = console.error } = {}) {
  // pid 0 (an unparsable file) would answer as alive: it names this process group.
  if (!holder || !Number.isInteger(holder.pid) || holder.pid <= 0) return false;
  const answered = answer(holder.pid);
  if (answered === 'gone') return false;
  const now = holder.processStart ? startOf(holder.pid) : null;
  if (now !== null) return now === holder.processStart;
  if (answered !== 'refused') return true;
  const program = name(holder.pid);
  if (program === null || program.toLowerCase() === RUN_PROGRAM) return true;
  log(`dropping a left-over host test lock entry: pid ${holder.pid} is now ${program}`);
  return false;
}

const uniqueSibling = (file, label) => `${file}.${label}-${process.pid}-${Date.now()}-${Math.random().toString(36).slice(2)}`;

function parseHolder(text) {
  try { return JSON.parse(text); } catch { return { pid: 0, started: 'unknown' }; }
}

// ---- a held folder or file (Slice 593) ----
// Windows can refuse a rename, a link or a read for minutes while another program holds the lock's folder or a file in it.
// That says nothing about who has the lock: such an error is never read as "free", "stale" or "taken".
export const isHeld = (error) => HELD_CODES.includes(error.code);

// One temp name per process and use, so tries that fail for minutes leave at most one file each.
const OWN_ID = `${process.pid}-${randomUUID()}`;
export const ownTmp = (file, use) => `${file}.tmp-${use}-${OWN_ID}`;

// This process's own files that could not be deleted yet. A left-behind ticket is no longer in the line for this process.
export const leftBehind = new Set();
const isLeftBehind = (path) => [...leftBehind].some((left) => basename(left) === basename(path));

function removeOwn(path) {
  try { rmSync(path, { force: true }); leftBehind.delete(path); } catch { leftBehind.add(path); }
}

function sweepOwn() {
  for (const path of [...leftBehind]) {
    try { retryWhileHeld(() => rmSync(path, { force: true })); leftBehind.delete(path); } catch { /* tried again at the next sweep */ }
  }
}

// Writes the lock content to a temp file, then hard-links it to the lock path: the link is atomic, so the lock never exists
// half-written. Returns true when taken, false when the lock exists (EEXIST).
// The temp name is reused, so a leftover that is still hard-linked to the lock must not be written through: it is deleted
// first, and when that is refused a fresh name is used (Slice 597 C2).
export function tryCreateLock(file, content, ops = { rmSync, linkSync, writeFileSync }) {
  let tmp = ownTmp(file, 'lock');
  if (existsSync(tmp)) {
    try { ops.rmSync(tmp, { force: true }); } catch { tmp = uniqueSibling(file, 'lock'); }
  }
  try {
    ops.writeFileSync(tmp, content);
    ops.linkSync(tmp, file);
    return true;
  } catch (error) {
    if (error.code === 'EEXIST') return false;
    throw error;
  } finally {
    removeOwn(tmp);
  }
}

// Moves the stale lock aside in one atomic rename, so only one of two racing runs takes it over. Returns null when the file
// moved was the stale content read (the caller retries the acquire); else the file moved was a newer lock: it is linked back
// (when that fails someone holds a newer one still) and its holder is returned. A rename refused because the file is held
// throws: nothing was moved.
export function takeStaleLock(file, staleText, ops = { linkSync, limitMs: 60 * 1000 }) {
  const aside = uniqueSibling(file, 'stale');
  ops.before?.(); // a test seam: a newer lock appears between the read and the move
  try { renameSync(file, aside); } catch (error) { if (isHeld(error)) throw error; return null; }
  let movedText = null; // null: could not be read, so never taken for the stale one
  try { movedText = retryWhileHeld(() => readFileSync(aside, 'utf8')); } catch { /* gone or held */ }
  if (movedText === staleText) { removeOwn(aside); return null; }
  // Only a link that worked or found a newer lock (EEXIST) lets the moved file go; a link refused as held keeps it (Slice 597 C1).
  try {
    retryHeldFor(() => ops.linkSync(aside, file), ops.limitMs ?? 60 * 1000, console.error, 'the lock file to be linked back');
    removeOwn(aside);
  } catch (error) {
    const held = isHeld(error.cause ?? error);
    if (error.code === 'EEXIST') removeOwn(aside); // another run already holds a new lock
    else if (held) throw Object.assign(new Error(`a newer host test lock is kept at ${aside}: ${error.message}`), { code: (error.cause ?? error).code, keptAside: aside }); // acquireLock must not take the lock meanwhile
    else removeOwn(aside);
  }
  return parseHolder(movedText) ?? { pid: 0, started: 'unknown' };
}

// A lock this process holds already gets what it is held for now. One held open by another program keeps the old text.
function renewLock(file, content) {
  try {
    writeAtomic(file, content);
  } catch (error) {
    removeOwn(`${file}.${process.pid}.tmp`); // writeAtomic's own delete may have been refused too
    if (!isHeld(error)) throw error;
  }
}

// Takes the host-wide lock without waiting; returns null when taken, else the live holder (a stale lock is replaced).
// The lock holds the pid, the process start time and `info` (the worktree and what runs); startOf and probe are test seams.
// A lock another program holds open cannot be judged: it is not taken, and the holder returned (pid 0) carries the error.
export function acquireLock(file = lockPath(), pid = process.pid, startOf = processStartTime, info = {}, probe = {}) {
  const content = JSON.stringify({ pid, started: new Date().toISOString(), processStart: startOf(pid), ...info });
  let heldError = null;
  for (let attempt = 0; attempt < 2; attempt += 1) {
    if (tryCreateLock(file, content)) return null;
    let staleText = '';
    let holder = null;
    try {
      staleText = readFileSync(file, 'utf8');
      holder = JSON.parse(staleText);
    } catch (error) { // text that does not parse is treated as stale
      if (isHeld(error)) { heldError = error; continue; }
      if (error.code === 'ENOENT') continue; // released in between
    }
    // A live lock of this very process is one its release could not delete: taken, or the run waits for itself.
    if (lockIsLive(holder, startOf, probe)) {
      if (holder.pid !== pid) return holder;
      renewLock(file, content);
      return null;
    }
    try {
      const raced = takeStaleLock(file, staleText, probe.takeOps);
      if (raced) return raced;
    } catch (error) {
      heldError = error;
      if (error.keptAside) break; // a newer live lock waits aside: no second lock is made over it (Slice 597 C1)
    }
  }
  return { pid: 0, started: 'unknown', ...(heldError ? { heldError } : {}) };
}

// The delete is retried: another program may hold the file for a moment. `remove` is a test seam.
export function releaseLock(file = lockPath(), pid = process.pid, remove = rmSync) {
  try {
    if (retryWhileHeld(() => readHolder(file))?.pid === pid) retryWhileHeld(() => remove(file, { force: true }));
  } catch { /* still held: the next acquire by this process takes it */ }
}

// null when there is no lock or it does not parse; throws while another program holds the file.
function readHolder(file) {
  try { return JSON.parse(readFileSync(file, 'utf8')); } catch (error) { if (isHeld(error)) throw error; return null; }
}

// The live run holding the host test lock, or null; pc-lock.mjs asks it before it gives a step the whole PC. A lock file that
// stays held open is no proof that no test runs, so it answers with a holder it cannot name.
export function testLockHolder(file = lockPath()) {
  let holder;
  try { holder = retryWhileHeld(() => readHolder(file)); } catch (error) { return { pid: 0, what: `the lock file cannot be read, ${error.code}` }; }
  return lockIsLive(holder, recentStartTime) ? holder : null;
}

// ---- the PC lock (Slice 572 part D): one step has the whole PC, so no other test run starts ----
// pc-lock.mjs writes the file and frees it; this file only reads it, and does not import that script: a repo's copy of this
// file has none beside it. The file is beside the test lock, so a test that moves the test lock moves this one too.
export const PC_LOCK_ENV = 'PC_LOCK_FILE';
// The token of the lock's holder, handed to the step it runs: that step's own test runs pass.
export const PC_TOKEN_ENV = 'PC_LOCK_TOKEN';
const PC_LOCK_STATES = ['pending', 'locked'];
const PC_CHECK_TIMEOUT_MS = 60 * 1000;
const PC_LOCK_SCRIPT = ['pc-lock', `pc-lock${'.mjs'}`]; // built from parts, as LIST_PATH is

export const pcLockPath = (env = process.env, testLock = lockPath()) => env[PC_LOCK_ENV] || join(dirname(testLock), 'pc-lock.json');

// The pending or locked state, or null for free: no file, or one that is not a lock's.
export function readPcLock(file = pcLockPath()) {
  try { return pcLockNow(file); } catch { return null; }
}

// The same, but throws when the file is there and can't be read: only a missing file is free. pc-lock.mjs reads it this way too.
export function pcLockNow(file) {
  try {
    const lock = JSON.parse(retryWhileHeld(() => readFileSync(file, 'utf8')));
    return PC_LOCK_STATES.includes(lock?.state) && Number.isInteger(lock.pid) && lock.token ? lock : null;
  } catch (error) {
    if (error.code === 'ENOENT' || error instanceof SyntaxError) return null;
    throw error;
  }
}

// Frees the lock of a dead or over-time holder. No script on this PC means no check.
function checkPcLock(file, env) {
  const skills = [join(dirname(fileURLToPath(import.meta.url)), '..'), join(env.CLAUDE_CONFIG_DIR || join(homedir(), '.claude'), 'skills')];
  const script = skills.map((dir) => join(dir, ...PC_LOCK_SCRIPT)).find((path) => existsSync(path));
  if (script) spawnSync(process.execPath, [script, 'check'], { env: { ...env, [PC_LOCK_ENV]: file }, stdio: 'ignore', timeout: PC_CHECK_TIMEOUT_MS });
}

// Returns a function that reads the PC lock: { own } when this run belongs to the holder's step, { other } with the lock when
// it stands in the way, {} when free. Past its latest end a lock holds nobody, also where no script can free it.
function pcLockReader(file, env) {
  let checked = 0;
  const expired = (lock) => Date.now() >= Date.parse(lock.freeBy);
  return () => {
    let lock = pcLockNow(file);
    if (lock && lock.token === env[PC_TOKEN_ENV]) return { own: true };
    if (lock && (expired(lock) || Date.now() - checked >= PROCESS_READ_TTL_MS)) {
      checkPcLock(file, env);
      checked = Date.now();
      lock = pcLockNow(file);
    }
    return lock && !expired(lock) ? { other: lock } : {};
  };
}

function pcLockText(lock) {
  const wanted = lock.state === 'pending' ? 'asked for' : 'held';
  return `the PC lock is ${wanted} by slice ${lock.slice}, step ${lock.step} (pid ${lock.pid}) for ${heldFor(lock.lockedAt ?? lock.requestedAt)}, free at the latest at ${lock.freeBy}`;
}

// Written under another name first, so no other waiter reads half a ticket.
function addTicket(file, entry) {
  const ticket = `${file}.wait-${String(Date.now()).padStart(15, '0')}-${process.pid}-${randomUUID()}`;
  const tmp = ownTmp(file, 'ticket');
  try {
    writeFileSync(tmp, JSON.stringify(entry));
    renameSync(tmp, ticket);
  } catch (error) {
    removeOwn(tmp);
    throw error;
  }
  return ticket;
}

// Whether the ticket's run still waits; a ticket whose process is gone is removed.
function ticketWaits(ticket, startOf, probe) {
  if (isLeftBehind(ticket)) return false; // this process's own, from an earlier turn: waiting behind it would never end
  let text;
  try { text = readFileSync(ticket, 'utf8'); } catch (error) { return error.code !== 'ENOENT'; }
  // A ticket is renamed into place whole, so one that does not parse (a power cut) is dead, never waited behind.
  if (lockIsLive(parseHolder(text), startOf, probe)) return true;
  try { rmSync(ticket, { force: true }); } catch { /* held: dead all the same, the next look deletes it */ }
  return false;
}

// The waiting line, oldest first.
function waitingLine(file, startOf, probe) {
  const prefix = `${basename(file)}.wait-`;
  const tickets = readdirSync(dirname(file)).filter((n) => n.startsWith(prefix)).sort().map((n) => join(dirname(file), n));
  return tickets.filter((ticket) => ticketWaits(ticket, startOf, probe));
}

// Returns a function that gives this ticket's place in the line. Listing the folder is slow (the OS temp folder can hold
// tens of thousands of files), so it is listed only when the lock is free to take, its holder changed or a progress line is
// due (Slice 586). In between only the tickets known to be ahead are looked at: a new one always goes behind.
function placeReader(file, ticket, probe) {
  let ahead = [];
  let listed = { holder: null, at: 0 };
  return (holder, free) => {
    if (free || holder !== listed.holder || Date.now() - listed.at >= LOCK_REPORT_MS) {
      const line = waitingLine(file, recentStartTime, probe);
      // By name: join() rewrites the folder's slashes on Windows, so the whole paths may differ.
      ahead = line.slice(0, Math.max(line.findIndex((t) => basename(t) === basename(ticket)), 0));
      listed = { holder, at: Date.now() };
    } else {
      ahead = ahead.filter((t) => ticketWaits(t, recentStartTime, probe));
    }
    return ahead.length + 1;
  };
}

function heldFor(started) {
  const ms = Date.now() - Date.parse(started);
  if (Number.isNaN(ms)) return 'an unknown time';
  return ms < 60000 ? `${Math.max(0, Math.round(ms / 1000))} s` : `${Math.round(ms / 60000)} min`;
}

const WAITING_FOR_LOCK = 'waiting for the host test lock';

function holderText(holder) {
  if (!holder) return 'being handed to the next in line';
  return `held by pid ${holder.pid} (${holder.root ?? 'unknown worktree'}, ${holder.what ?? 'unknown run'}) for ${heldFor(holder.started)}`;
}

function waitingText(holder, pcLock, place, file) {
  const who = pcLock ? pcLockText(pcLock) : holderText(holder);
  return `${WAITING_FOR_LOCK}: ${who}; you are number ${place} in line. It starts by itself: do not stop it or start it again. Lock: ${file}`;
}

// The holder of either the host lock or the short lock that started this process.
function inheritedHolder(file, env) {
  const pid = Number(env[HELD_ENV]);
  if (!pid || !pidAlive(pid)) return 0;
  const host = hostLockOf(file);
  return [host, shortLockPath(host)].some((f) => readHolder(f)?.pid === pid) ? pid : 0;
}

const HELD_LIMIT_MS = 15 * 60 * 1000;
const HELD_QUIET_MS = 500; // a lock file is held for a moment whenever it is deleted: not worth a line (a wait over 500 ms says so)

// Runs a file step of the queue until it is no longer refused because a file or the folder is held, for at most `limitMs` in
// one stretch; any other error is thrown at once. `waited()` says whether it ever had to wait.
function heldPatience(file, log, limitMs, pollMs, what = WAITING_FOR_LOCK, where = `Lock: ${file}`) {
  let ever = false;
  const cause = (error) => `another program holds its folder or a file in it (${error.code}${error.syscall ? `, ${error.syscall}` : ''})`;
  return {
    waited: () => ever,
    async until(step) {
      const since = Date.now();
      for (let saidAt = since + HELD_QUIET_MS - LOCK_REPORT_MS; ;) {
        try {
          return step();
        } catch (error) {
          if (!isHeld(error)) throw error;
          ever = true;
          const now = Date.now();
          if (now - since >= limitMs) sweepOwn();
          if (now - since >= limitMs) throw new Error(`gave up ${what} after ${heldFor(new Date(since).toISOString())}: ${cause(error)}. The tests did not run; start the run again. ${where}`, { cause: error });
          if (now - saidAt >= LOCK_REPORT_MS) {
            log(`${what}: ${cause(error)} for ${heldFor(new Date(since).toISOString())}. It tries again for up to ${Math.round(limitMs / 60000)} min and starts by itself: do not stop it or start it again. ${where}`);
            saidAt = now;
          }
        }
        await delay(pollMs);
      }
    },
  };
}

// Waits for this run's turn. `info` is { root, what }. Returns { holderPid, waited, release() }; under a holder that
// started this process it returns at once and releases nothing.
// While another step has or wants the PC lock, no turn comes; a run of the step that has it goes before the whole line,
// which waits for that step.
// A file step refused because another program holds the folder or a file is tried again for up to `heldLimitMs` (Slice 593).
export async function waitForLock(info, { file = lockPath(), log = console.error, env = process.env, probe = {}, pcFile = pcLockPath(env, file), heldLimitMs = HELD_LIMIT_MS, pollMs = LOCK_POLL_MS, pcReader = pcLockReader } = {}) {
  probe = { log, ...probe }; // the dropped-entry message goes where the other lines go (Slice 597 C44)
  let reported = { key: '', at: 0 };
  // After such a wait the holder's line is printed again.
  const patience = heldPatience(file, (text) => { reported = { key: '', at: 0 }; log(text); }, heldLimitMs, pollMs);
  sweepOwn();
  const inherited = await patience.until(() => inheritedHolder(file, env));
  if (inherited) return { holderPid: inherited, waited: patience.waited(), release() {} };
  const readPc = pcReader(pcFile, env);
  const ticket = await patience.until(() => addTicket(file, { pid: process.pid, processStart: recentStartTime(process.pid), ...info }));
  const readPlace = placeReader(file, ticket, probe);
  try {
    // One look at the line: the turn when it is this run's, else null.
    const look = (waited) => {
      // A ticket of an earlier turn that could not be deleted then: a run queued behind it waits until it goes.
      sweepOwn();
      let pc = readPc();
      const held = readHolder(file);
      const mine = held?.pid === process.pid;
      const free = !pc.other && (mine || !lockIsLive(held, recentStartTime, probe));
      const place = readPlace(`${pc.other?.token} ${held?.pid} ${held?.started}`, free);
      // A left-over lock of this process is taken at any place: those ahead wait for it, so waiting behind them never ends.
      const mayTake = free && (pc.own || place === 1 || mine);
      const holder = mayTake ? acquireLock(file, process.pid, recentStartTime, info, probe) : held;
      if (holder?.heldError) throw holder.heldError;
      if (mayTake && !holder) {
        // Read again with the lock in hand: a step that asked for the PC in between looks for a holder only after asking, so
        // either it sees this run or this run sees it.
        try { pc = readPc(); } catch (error) { releaseLock(file); throw error; } // never keep the lock while the PC lock cannot be read
        if (!pc.other) return { holderPid: process.pid, waited: waited || patience.waited(), release: () => { releaseLock(file); sweepOwn(); } };
      }
      if (pc.other) releaseLock(file); // only ever this process's own
      const key = `${pc.other?.token} ${pc.other?.state} ${holder?.pid} ${holder?.what} ${place}`;
      if (key !== reported.key || Date.now() - reported.at >= LOCK_REPORT_MS) {
        log(waitingText(holder, pc.other, place, file));
        reported = { key, at: Date.now() };
      }
      return null;
    };
    for (let waited = false; ; waited = true) {
      const turn = await patience.until(() => look(waited));
      if (turn) return turn;
      await delay(pollMs);
    }
  } catch (error) {
    releaseLock(file); // a run that gives up keeps no lock; only ever this process's own
    throw error;
  } finally {
    leftBehind.add(ticket);
    sweepOwn();
  }
}

// ---- one run at a time per folder (Slice 564c) ----
// While it runs, a run keeps `<record name>.running-<id>.json` beside the record. A second run at the same head whose
// groups and files that run already has starts nothing: it waits and prints that run's result from `.last-run.json`.
// This is not the host lock, which takes turns between folders.
const besideRecord = (recordFile, suffix) => `${recordFile.replace(/\.json$/, '')}.${suffix}`;
const runningPath = (recordFile, id) => besideRecord(recordFile, `running-${id}.json`);
const resultPath = (recordFile) => besideRecord(recordFile, 'last-run.json');
const writeJson = (file, value) => writeAtomic(file, JSON.stringify(value), { writeFileSync, renameSync });
const delay = (ms) => new Promise((done) => setTimeout(done, ms));

// The live runs noted beside the record; the file of a run whose process is gone is removed.
function runningRuns(recordFile) {
  const prefix = basename(runningPath(recordFile, '')).replace(/\.json$/, '');
  const dir = dirname(recordFile);
  return readdirSync(dir).filter((n) => n.startsWith(prefix) && n.endsWith('.json')).flatMap((n) => {
    const file = join(dir, n);
    let text;
    try { text = readFileSync(file, 'utf8'); } catch { return []; }
    const other = parseHolder(text);
    if (lockIsLive(other, recentStartTime)) return [{ ...other, file }];
    rmSync(file, { force: true });
    return [];
  });
}

// The PC lock's token when this run is part of its holder's step, else null.
function heldPcToken(env = process.env) {
  const token = env[PC_TOKEN_ENV];
  return token && readPcLock(pcLockPath(env))?.token === token ? token : null;
}

// Whether to wait for that run: the same head, and each group with at least these changed files. Never for a run that may
// be waiting for this one: a run this process was started by, or, from the step that has the PC lock, a run outside that
// step (it waits for the step to end).
function willCover(other, wanted) {
  if (wanted.alone) return false;
  if (other.head !== wanted.head || other.pid === Number(process.env[HELD_ENV])) return false;
  const token = heldPcToken();
  if (token && other.pcToken !== token) return false;
  return wanted.groups.every((g) => other.groups?.[g.group] && g.files.every((f) => other.groups[g.group].includes(f)));
}

// Whether its result is this run's too: it tested exactly the files as they are now. A `--group` run asks for the group
// on this PC, so one left to GitHub does not answer it.
function answers({ first, result }, wanted) {
  return !!result && first.head === wanted.head && wanted.groups.every((g) => result.tested?.[g.group] === wanted.hashes.get(g.group) && !(wanted.named && result.github?.includes(g.group)));
}

// Under a short lock of its own, so two starts at the same moment can't both find nothing. Returns the run to wait for,
// or null after writing this run's file.
// The guard is held only for a moment, so waiting for it says so after HELD_QUIET_MS and gives up after `limitMs` (Slice 597 C4).
export async function findOrNote(recordFile, note, wanted, { log = console.error, limitMs = HELD_LIMIT_MS, pollMs = LOCK_POLL_MS / 5 } = {}) {
  mkdirSync(dirname(recordFile), { recursive: true });
  const guard = besideRecord(recordFile, 'running.lock');
  const since = Date.now();
  let said = false;
  for (let holder; (holder = acquireLock(guard, process.pid, recentStartTime)); await delay(pollMs)) {
    const waited = Date.now() - since;
    if (waited >= limitMs) throw new Error(`gave up waiting for the run guard after ${Math.round(waited / 1000)} s: pid ${holder.pid} holds it. The tests did not run; start the run again. Guard: ${guard}`);
    if (!said && waited >= HELD_QUIET_MS) {
      said = true;
      log(`waiting for the run guard held by pid ${holder.pid}: it tries again for up to ${Math.round(limitMs / 60000)} min and starts by itself. Guard: ${guard}`);
    }
  }
  try {
    const first = runningRuns(recordFile).find((other) => willCover(other, wanted));
    if (!first) writeJson(runningPath(recordFile, note.id), note);
    return first ?? null;
  } finally {
    releaseLock(guard);
  }
}

// The result of the run waited for, or null when it was stopped before it could write one.
async function resultOf(recordFile, first, io) {
  io.out(`this folder is already being tested at this head by pid ${first.pid}, started ${first.started}, groups ${Object.keys(first.groups).join(', ')}: nothing is started here. Waiting for its result: do not stop it or start it again.`);
  while (existsSync(first.file) && lockIsLive(first, recentStartTime)) await delay(LOCK_POLL_MS);
  let result = null;
  try { result = retryWhileHeld(() => readHolder(resultPath(recordFile))); } catch { /* stays held: this run tests here */ }
  return result?.id === first.id ? result : null;
}

// Slice 597 C84: the other run's exit code only when a group this run asked for failed there; its `failed` lists the groups
// that did. A result without that list (an older run) gives its exit as before.
function exitFor(result, wanted) {
  if (result.exit === 0 || !Array.isArray(result.failed) || !result.failed.length) return result.exit;
  return wanted.groups.some((g) => result.failed.includes(g.group)) ? result.exit : 0;
}

function printShared({ first, result }, io) {
  for (const line of result.lines) io.out(line);
  if (result.error) io.out(`that run stopped with an error: ${result.error}`);
  io.out(`that was the run of pid ${first.pid}, exit code ${result.exit}`);
}

// `read` gives the tree as it is now; it is called again after every wait, so nothing read before a wait is used.
// Returns that reading with { exit } when another run answered for this one, else with the { note } to finish with
// (null: nothing was noted).
async function shareRun(recordFile, run, read, io) {
  let waited;
  for (;;) {
    const now = read();
    const { wanted } = now;
    if (waited && wanted.groups.length && answers(waited, wanted)) { // C89: nothing wanted is not an answer
      printShared(waited, io);
      return { ...now, exit: exitFor(waited.result, wanted) };
    }
    if (waited?.result) io.out(`that run (pid ${waited.first.pid}) did not test what this one needs: not using its result`);
    else if (waited) io.out('that run ended without a result: testing here');
    if (!wanted.groups.length) return { ...now, note: null };
    const note = {
      id: run.id, pid: process.pid, processStart: recentStartTime(process.pid), started: new Date(run.started).toISOString(), head: wanted.head,
      groups: Object.fromEntries(wanted.groups.map((g) => [g.group, g.files])), pcToken: heldPcToken(),
    };
    let first;
    try {
      first = await findOrNote(recordFile, note, wanted);
    } catch (error) {
      io.err(`test-map: this run could not be noted beside the record (${error.code ?? error.message}): running anyway`);
      return { ...now, note: null };
    }
    if (!first) return { ...now, note };
    waited = { first, result: await resultOf(recordFile, first, io) };
  }
}

// The result is written before the running file goes, so a waiter that sees it gone finds the result.
function endRun(recordFile, note, result, io) {
  tryNote(() => writeJson(resultPath(recordFile), { id: note.id, ...result }), io);
  tryNote(() => retryWhileHeld(() => rmSync(runningPath(recordFile, note.id), { force: true })), io);
}

// These files only serve a waiting run, so failing to write one never fails the run that tests.
function tryNote(write, io) {
  try {
    write();
  } catch (error) {
    io.err(`test-map: a note for a waiting run was not saved (${error.code ?? error.message})`);
  }
}

// Slice 577b B2: the program cannot read the brief, so it warns only on what it knows for certain: no --root was given, the root
// is a primary checkout (its git dir is the common dir), linked worktrees exist, and nothing changed there. A run with --root,
// in a linked worktree, in a CI or cloud checkout (no linked worktree), or with changes in the primary checkout stays quiet.
const safeChanged = (opts) => { try { return changedFiles(opts.root, opts.base); } catch { return ['?']; } };

export function primaryCheckoutWarning(argv, root, files) {
  if (argv.includes('--root') || files.length) return null;
  try {
    const dir = repoPath(root, '--git-dir');
    const common = repoPath(root, '--git-common-dir');
    if (!dir || dir !== common) return null;
    const trees = git(root, 'worktree', 'list', '--porcelain').filter((l) => l.startsWith('worktree '));
    if (trees.length < 2) return null;
    return `test-map: WARNING: this run tests the primary checkout ${repoPath(root, '--show-toplevel') ?? root}, which has no changes, while ${trees.length - 1} linked worktree(s) exist. If a worktree was meant, run again with --root <worktree>.`;
  } catch {
    return null;
  }
}

async function cmdRun(argv, io) {
  const opts = parseArgs(argv);
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  lowerPriority((t) => io.err(t));
  io.out(whereLine(opts.root));
  const primary = primaryCheckoutWarning(argv, opts.root, opts.files ?? safeChanged(opts));
  if (primary) io.err(primary);
  if (!(await checksPass(opts, list, io))) return 1;
  return runGroups(opts, list, io, howStarted(argv));
}

// F1: a plain `run` leaves manual groups out; `run --group <name>` runs exactly that group, manual or not.
function groupsToRun(opts, list, result) {
  if (!opts.group) return result.groups.filter((g) => !g.manual);
  if (!(opts.group in (list.groups ?? {}))) throw new Error(`run --group: no group named ${opts.group}`);
  const named = result.groups.find((g) => g.group === opts.group);
  return [named ?? { group: opts.group, files: [], lines: [], kind: kindOf(list, opts.group) }];
}

function nothingReason(files, picked) {
  if (!files.length) return 'no changed files';
  return manualNote(picked) || `every changed file has a "no tests" line${picked.deleted.length ? ', is deleted' : ''} or needs no test by its type`;
}

// The groups the whole branch needs, whatever this run was narrowed to: the committed head (what `verify` reads) and the
// working tree, both against the trunk. null when that diff can't be read.
function branchGroups(list, root) {
  try {
    git(root, 'rev-parse', '--verify', '--quiet', `${DEFAULT_BASE}^{commit}`);
    const files = [...headFiles(root, DEFAULT_BASE, 'HEAD'), ...changedFiles(root, DEFAULT_BASE)];
    return pick(list, [...new Set(files)]).groups;
  } catch {
    return null;
  }
}

// A group that neither the branch, the diff's pick nor this run names keeps no line (its old result would show beside a
// passing run), except a pass of the files as they are now (Slice 590). With no branch diff to go by, every line stays.
function dropUnpicked(groups, branch, picked, run, list, blobs) {
  if (!branch) return groups;
  const named = new Set([...branch, ...picked, ...run].map((g) => g.group));
  const passed = Object.keys(groups).filter((name) => !named.has(name) && list.groups?.[name] &&groups[name].exit === 0);
  const now = passed.length ? hashesFor(list, passed.map((group) => ({ group })), blobs) : new Map();
  return Object.fromEntries(Object.entries(groups).filter(([name, entry]) => named.has(name) || (now.has(name) && now.get(name) === entry.hash)));
}

// What this run would test, from the tree as it is now.
function readTree(opts, list) {
  const files = opts.files ?? changedFiles(opts.root, opts.base);
  const picked = pickOrStop(opts, list, files);
  const result = { ...picked, groups: groupsToRun(opts, list, picked) };
  const blobs = workingBlobs(opts.root);
  const hashes = hashesFor(list, result.groups, blobs);
  const alone = opts.force || !!(opts.group && list.groups[opts.group].reads); // takes no other run's result (Slice 590)
  return { files, picked, result, blobs, hashes, untracked: untrackedFiles(opts.root), wanted: { head: headSha(opts.root), groups: result.groups, hashes, named: !!opts.group, alone } };
}

// stale: a group has waited or run since `files` and the hashes were read, so later groups read the tree again.
// tested and github: what a waiting run compares with its own reading. saved: whether the last save of the record worked.
// passes: test file -> the group and tree it passed on in this run (Slice 592); several: whether a later group can use them.
const newRun = (how) => ({ id: randomUUID(), started: Date.now(), how, rows: [], queuedMs: 0, stale: false, tested: {}, github: [], halves: new Map(), passes: new Map(), several: false, saved: undefined });

// `io` that also keeps its lines, for a waiting run to print again.
function keepingLines(io) {
  const lines = [];
  const keep = (print) => (line) => { if (!line.startsWith(WAITING_FOR_LOCK)) lines.push(line); print(line); };
  return { lines, heard: { ...io, out: keep(io.out), err: keep(io.err) } };
}

async function runGroups(opts, list, io, how) {
  io.out(runPidLine());
  const run = newRun(how);
  run.head = headSha(opts.root); // Slice 597 C77: the head this run started at, whatever is committed while it runs
  const file = opts.record ?? recordPath(opts.root);
  const shared = await shareRun(file, run, () => readTree(opts, list), io);
  for (const line of [...deletedLines(shared.picked), ...leftOutLines(shared.picked)]) io.out(line);
  if ('exit' in shared) return shared.exit;
  run.hashes = {}; // Slice 597 C86: a group's hash is logged when the run deals with it, so the third-run line names the right groups
  const { lines, heard } = shared.note ? keepingLines(io) : { lines: [], heard: io };
  let exit = 2;
  let error;
  const stopListening = onStopSignal((signal) => stopRun(opts, run, file, io, signal));
  try {
    exit = await runPicked(opts, list, { ...shared, run, file }, heard);
    return exit;
  } catch (e) {
    error = e.message;
    exit = e.exit ?? exit;
    logThrown(opts, run, file, io, e);
    throw e;
  } finally {
    stopListening();
    if (shared.note) endRun(file, shared.note, { exit, lines, error, tested: run.tested, github: run.github, failed: run.rows.filter((r) => r.status !== WAITS_FOR_PUSH && r.exit !== 0).map((r) => r.group) }, io);
  }
}

// Before the first log line: the folder's run before this one, what changed since it, and the load now.
async function startLog(run, file, blobs, io) {
  const previous = lastLogged(runLogPath(file));
  const before = savedTree(file);
  const changedNames = previous && before ? differing(before, blobs) : null;
  run.before = changedNames ? before : null;
  run.tree = new Map(blobs); // what saveTree holds for the next run
  run.allChanged = changedNames;
  if (!previous) run.changed = FIRST_RUN;
  else run.changed = changedNames ? capped(changedNames) : CHANGES_NOT_KNOWN;
  const unfinished = unfinishedLine(lastUnfinished(runLogPath(file)));
  if (unfinished) io.out(unfinished);
  await measureLoad(run);
}

// A group reads the tree again after a wait or an earlier group: the log names what it saw (I3). The saved tree keeps the
// old content of a file that feeds a group already dealt with, so the next run still names that change.
function noteReread(run, list, file, blobs, io) {
  const dealt = Object.keys(run.tested);
  if (run.before) {
    const seen = differing(run.before, blobs);
    run.allChanged = dealt.length ? [...new Set([...run.allChanged, ...seen])].sort() : seen;
    run.changed = capped(run.allChanged);
  }
  const moved = differing(Object.fromEntries(run.tree), blobs);
  const held = new Set(dealt.flatMap((name) => feeding(list, name, moved)));
  const taken = moved.filter((f) => !held.has(f));
  if (!taken.length) return;
  for (const f of taken) {
    if (blobs.has(f)) run.tree.set(f, blobs.get(f));
    else run.tree.delete(f);
  }
  saveTree(file, run.tree, io.err);
}

// ---- untracked files in a pass (Slice 564h) ----
// `run` hashes the files on disk, `verify` the commit's: an untracked file that feeds a group makes its pass not count.
function untrackedLines(list, groups, untracked) {
  const fed = new Map();
  for (const { group } of groups) for (const f of feeding(list, group, untracked)) fed.set(f, [...(fed.get(f) ?? []), group]);
  return [...fed].map(([f, names]) => `untracked file ${f} feeds ${names.join(', ')}: a pass taken with it does not count for a commit without it: add it to git, ignore it or delete it`);
}

function passedWith(name, files) {
  const many = files.length > 1;
  const it = many ? 'them' : 'it';
  return `${name}: passed with ${files.join(', ')}, which ${many ? 'are' : 'is'} not in the commit: add ${it} to git, ignore ${it} or delete ${it}, then run again (a file added to git counts only once it is committed)`; // Slice 597 C100
}

// Slice 597 C97: a submodule's own changes are in no hash, so they do not count as an uncommitted change here.
const trackedEqualHead = (root) => !git(root, 'status', '--porcelain', '--untracked-files=no', '--ignore-submodules=all').length;

// The untracked files for which `verify` would refuse a recorded pass at HEAD, else null. While a tracked file is
// uncommitted there is no commit to judge it against.
function uncommittedCause(opts, list, { g, hash, untracked }, record) {
  const name = g.group;
  if (isManual(list, name) || !isCovered(record, name, hash, g.files)) return null;
  const cause = feeding(list, name, untracked);
  if (!cause.length || !trackedEqualHead(opts.root)) return null;
  return hashesFor(list, [g], commitBlobs(opts.root, 'HEAD')).get(name) === hash ? null : { name, cause };
}

// The lines refusing those passes; GitHub is asked once for all of them, since a pass there counts.
function refusedPasses(opts, list, io, entries, record) {
  const found = entries.map((e) => uncommittedCause(opts, list, e, record)).filter(Boolean);
  if (!found.length) return [];
  const names = found.map((f) => f.name);
  const head = headSha(opts.root);
  if (names.some((n) => list.groups[n].github)) io.out(`${ASKING_GITHUB} about the jobs of ${head}...`);
  const states = githubStates(list, names, head, opts.root, io.gh ?? runGh, opts.base);
  for (const [name, s] of states) {
    if (s.unread) io.out(unreadLine(name, s));
    else if (s.state === 'unreadable') io.out(githubVerdict(name, s).note); // Slice 597 C101: the refusal says GitHub could not be asked
  }
  return found.filter((f) => states.get(f.name)?.state !== 'success').map((f) => passedWith(f.name, f.cause));
}

async function runPicked(opts, list, { run, files, picked, result, blobs, hashes, untracked, file }, io) {
  const before = readRecord(file, io.err).groups ?? {};
  const kept = dropUnpicked(before, branchGroups(list, opts.root), picked.groups, result.groups, list, blobs);
  const dropped = Object.keys(before).filter((name) => !(name in kept));
  const own = new Map(); // this run's entries; every save puts all of them in, so one lost to a held file is written later
  const latestRecord = () => mergeRecord(readRecord(file, io.err), before, dropped, own);
  // While the record can't be read, what this run knows of it still tells which groups passed.
  const knownRecord = () => {
    try { return latestRecord(); } catch { return mergeRecord({ groups: before }, before, dropped, own); }
  };
  await startLog(run, file, blobs, io);
  run.noteDoing = (doing) => { run.running = doing; logRun(opts, run, file, io, false); };
  run.noteReread = (now) => noteReread(run, list, file, now, io);
  const number = logRun(opts, run, file, io, false);
  saveTree(file, blobs, io.err);
  if (number >= 3) io.out(repeatRunLine(runLogPath(file), number, hashes));
  for (const line of untrackedLines(list, result.groups, untracked)) io.out(line);
  const entries = result.groups.map((g) => ({ g, hash: hashes.get(g.group), untracked }));
  const refused = opts.force ? [] : refusedPasses(opts, list, io, entries, { groups: before });
  if (refused.length) {
    for (const line of refused) io.out(line);
    run.refused = true;
    reportRun(opts, run, file, io);
    return 1;
  }
  const { onGitHub, waits, pull } = askGitHub(opts, list, result.groups, hashes, io);
  run.dueGitHub = [...onGitHub.keys()];
  // Once waiting, a group waits for the whole run, also when its code is pushed meanwhile: GitHub runs it then.
  run.pushWait = (g, hash) => waits.get(g.group) ?? waitingForPush(list, opts.root, [g], new Map([[g.group, hash]]), pull).get(g.group);
  run.halves = halvesToRun(opts, list, result.groups, hashes, { groups: before }, io);
  // A temp folder that cannot be made is no lock wait: its own words and place. After a wait the tree is read again (C6).
  const tmpWait = heldPatience(tmpdir(), io.out, HELD_LIMIT_MS, LOCK_POLL_MS, 'waiting for a temporary folder', `Folder: ${tmpdir()}`);
  const tmpDir = await tmpWait.until(io.makeTmp ?? makeTmpDir); // makeTmp: a test seam
  if (tmpWait.waited()) run.stale = true;
  const open = result.groups.filter((g) => !opts.force && !onGitHub.has(g.group) && !isCovered({ groups: before }, g.group, hashes.get(g.group), g.files));
  run.cover = mergeCover(list, opts.root, { base: opts.base, head: 'HEAD', record: { groups: before }, groups: open });
  for (const line of mergeLines(run.cover)) io.out(line);
  const save = () => { run.saved = saveRecord(opts.root, file, latestRecord, io.err, io.fsOps); }; // the last one counts: each writes every group; io.fsOps and io.heldLimitMs are test seams
  // Slice 590: a run stopped during a group's tests leaves no older pass of it to be skipped on.
  run.unfinished = (name, entry) => { own.set(name, entry); save(); return run.saved; };
  run.several = result.groups.length > 1;
  const tree = treeId(blobs, untracked);
  let failed = 0;
  try {
    for (const g of result.groups) {
      const job = onGitHub.get(g.group);
      if (job) {
        const ok = reportGitHubRun(g.group, job, io);
        run.tested[g.group] = hashes.get(g.group);
        run.hashes[g.group] = hashes.get(g.group);
        run.github.push(g.group);
        run.rows.push(unrunRow(g.group, LEFT_TO_GITHUB, ok ? 0 : 1));
        failed += ok ? 0 : 1;
        continue;
      }
      const start = { g, files, hash: hashes.get(g.group), untracked, tree };
      const { row, entry, tested = entry?.hash } = await runOneGroup(opts, list, start, run, knownRecord, tmpDir, io);
      const waiting = row.status === WAITS_FOR_PUSH;
      if (!waiting) { // a waiting group keeps the entry it had, and never counts as tested
        own.set(g.group, entry);
        run.tested[g.group] = tested;
        run.hashes[g.group] = tested;
      }
      if (row.status === RAN && run.allChanged) row.changed = capped(feeding(list, g.group, run.allChanged));
      run.rows.push(row);
      run.running = undefined;
      failed += waiting || row.exit === 0 ? 0 : 1;
      save(); // after every group, so a run stopped partway keeps what it had
      logRun(opts, run, file, io, false);
    }
  } finally {
    removeTmpDir(tmpDir);
  }
  if (!result.groups.length) io.out(`nothing to run: ${nothingReason(files, picked)}`);
  // Nothing ran here (no groups, or all left to GitHub): the record is still written.
  if (result.groups.every((g) => onGitHub.has(g.group))) save();
  reportRun(opts, run, file, io);
  return failed || run.saved === false ? 1 : 0;
}

const headSha = (root) => git(root, 'rev-parse', 'HEAD')[0];

// Another run in this worktree may have saved since this one started, so a save goes onto the record as it is now: only
// this run's own entries are put in (a newer one from another run stays), and only an unchanged old entry is dropped.
function mergeRecord(latest, before, dropped, own) {
  const groups = { ...latest.groups };
  for (const name of dropped) if (groups[name]?.at === before[name].at) delete groups[name];
  for (const [name, entry] of own) if (!(groups[name]?.at > entry.at)) groups[name] = entry;
  return { ...latest, groups };
}

// The group as the tree is now (its changed files and their hash), so a pass is recorded for what was tested.
function groupNow(opts, list, group) {
  const files = opts.files ?? changedFiles(opts.root, opts.base);
  const g = groupsToRun(opts, list, pickOrStop(opts, list, files)).find((x) => x.group === group.group) ?? { ...group, files: [] };
  const blobs = workingBlobs(opts.root);
  const untracked = untrackedFiles(opts.root);
  return { g, files, blobs, hash: hashesFor(list, [g], blobs).get(g.group), untracked, tree: treeId(blobs, untracked) };
}

function leftForPush(name, why, io) {
  io.out(`${name}: waits for the push, not tested here (${why})`);
  return { row: unrunRow(name, WAITS_FOR_PUSH, null) };
}

// Slice 590: whether `run --group` may skip on this pass. The list's lines do not name every file a group's tests read, so
// the files its `reads` command prints must be as they were too. A plain run goes by the lines alone.
async function sameReads(opts, list, entry, name, io) {
  if (!opts.group || !list.groups[name].reads) return true;
  if (entry.reads && entry.reads === (await readsHash(opts.root, list.groups[name]))) return true;
  io.out(`${name}: passed ${entry.at}, but the files its tests read changed since or are not known: running it again`);
  return false;
}

// The answer for a group that needs no test here as the tree and the record are now: it passed earlier, or it waits for the
// push. null: it has to run.
async function answeredWithoutTest(opts, list, now, run, record, io) {
  const name = now.g.group;
  const half = run.halves.get(name) ?? null;
  const inRecord = half ? halfCovered(record, name, now.hash, now.g.files, half) : isCovered(record, name, now.hash, now.g.files);
  // Kept across a merge of main: only while the group's files are as committed, which is what was judged.
  const inMerge = !half && run.cover.kept.has(name) && run.cover.hashes.get(name) === now.hash && record.groups?.[name]?.exit === 0;
  const usable = !opts.force && (inRecord || inMerge) && (await sameReads(opts, list, record.groups[name], name, io));
  const passedAt = `(passed ${record.groups?.[name]?.at})`;
  if (usable && inRecord) {
    // A file that appeared since the run started (an earlier group's test) can refuse it too.
    const [refused] = refusedPasses(opts, list, io, [now], record);
    if (refused) {
      io.out(refused);
      return { row: unrunRow(name, PASSED_EARLIER, 1), entry: record.groups[name], tested: now.hash };
    }
    io.out(`${name}: passed earlier, files unchanged ${passedAt}`);
    return { row: unrunRow(name, PASSED_EARLIER, 0), entry: skippedEntry(record.groups[name]) };
  }
  if (usable) {
    io.out(`${name}: passed before a merge of main, its files not touched by it ${passedAt}`);
    return { row: unrunRow(name, PASSED_EARLIER, 0), entry: skippedEntry(record.groups[name]), tested: now.hash };
  }
  const why = run.pushWait(now.g, now.hash);
  if (why && why.includes('behind the pull request')) run.behind = true;
  if (!why && run.cover.kept.has(name)) io.out(`${name}: was listed as kept across a merge of main, but its files or the record changed since: running it`); // Slice 597 C92
  return why ? leftForPush(name, why, io) : null;
}

// The entry of a group skipped on an old pass: what an earlier run took from another group of its own run is not this run's (C10).
const skippedEntry = ({ taken, ...entry }) => ({ ...entry, skipped: true });

// Slice 597 C19: the group's old pass is replaced by an unfinished entry before its tests run. When another program holds the record
// that save fails and the old pass would stay on disk, so a stopped run would leave a pass to be skipped on: the save is tried
// again for up to HELD_LIMIT_MS, then the group does not run.
async function markUnfinished(run, name, io, entry) {
  const limit = io.heldLimitMs ?? HELD_LIMIT_MS;
  const since = Date.now();
  let said = false;
  while (!run.unfinished(name, entry)) {
    const waited = Date.now() - since;
    if (waited >= limit) throw new Error(`${name}: the record could not be saved for ${Math.round(waited / 1000)} s (another program holds it), so the group was not run: a stopped run would leave its old pass to be skipped on. Start the run again.`);
    if (!said && waited >= HELD_QUIET_MS) { said = true; io.out(`${name}: waiting to save the record before the tests (another program holds it); it tries again for up to ${Math.round(limit / 60000)} min`); }
    await delay(LOCK_POLL_MS / 5);
  }
}

// Returns the group's run-log row and its record entry (none for a group that waits for the push); exit 0 means covered
// (skipped or passed).
async function runOneGroup(opts, list, start, run, latestRecord, tmpDir, io, ordinary = false) {
  const name = start.g.group;
  let now = run.stale ? groupNow(opts, list, start.g) : start;
  let record = latestRecord();
  const answered = await answeredWithoutTest(opts, list, now, run, record, io);
  if (answered) {
    if (now.blobs) run.noteReread(now.blobs); // Slice 597 C106: a re-read that skipped the group is logged too
    return answered;
  }
  // A manual group (a VM, a device) keeps its own lock. Every other group takes the host lock for its own run only, so
  // a waiting run gets its turn between two groups; the group's time limit starts after the wait.
  // A short group (Slice 594) has its own lock and line, for at most `shortLimitMs` of running; over the limit, in the record or
  // in this run, it joins the ordinary line.
  const asShort = !ordinary && isShort(list, name) && !(record.groups[name]?.ms > shortLimitMs());
  const lockFile = asShort ? shortLockPath() : lockPath();
  if (!isManual(list, name)) run.noteDoing(`waiting for the ${asShort ? 'short' : 'host'} test lock before group ${name}`);
  run.askedAt = Date.now();
  if (isManual(list, name)) sweepOwn(); // a manual group never waits in the line, so a ticket left by an earlier group is deleted here (Slice 597 C9)
  const lock = isManual(list, name) ? null :await waitForLock({ root: resolve(opts.root), what: `group ${name}` }, { log: io.out, file: lockFile });
  run.queuedMs += Date.now() - run.askedAt;
  run.askedAt = undefined;
  run.stale = true;
  // Files may have changed during a wait, and another run may have passed the group.
  if (lock?.waited) {
    let answeredNow;
    try {
      now = groupNow(opts, list, start.g);
      record = latestRecord();
      answeredNow = await answeredWithoutTest(opts, list, now, run, record, io);
    } catch (e) { lock.release(); throw e; }
    if (answeredNow) {
      lock.release();
      if (now.blobs) run.noteReread(now.blobs);
      return answeredNow; // a group answered after a wait is not tested: it neither measures the load nor sets run.testing (Slice 597 C21)
    }
  }
  // The load is the one just before the first test; after a wait, the one measured before it is old.
  if (!run.testing && lock?.waited) await measureLoad(run);
  run.testing = true;
  if (now.blobs) run.noteReread(now.blobs);
  run.noteDoing(`testing group ${name}`);
  const { files, hash } = now;
  const half = run.halves.get(name) ?? null;
  const env = lock ? { ...process.env, [HELD_ENV]: String(lock.holderPid) } : process.env;
  const head = headSha(opts.root);
  const fed = feeding(list, name, now.untracked);
  // Slice 597 C95: a file made by an earlier group's tests is named before this group's tests, as at the start of the run
  for (const line of untrackedLines(list, [now.g], now.untracked.filter((f) => !start.untracked.includes(f)))) io.out(`${name}: ${line}`);
  const prior = failedOnSameCode(record.groups[name], hash, now.g.files);
  const tested = { hash, files: [...files].sort(), head, ...(half ? { os: half } : {}), ...(fed.length ? { untracked: fed } : {}) };
  let r;
  let reads;
  let onSameCode;
  try {
    if (record.groups[name]?.exit === 0) await markUnfinished(run, name, io, { exit: null, ms: 0, ran: 0, at: new Date().toISOString(), ...tested, ...(record.groups[name].perTest ? { perTest: record.groups[name].perTest } : {}) });
    reads = await readsHash(opts.root, list.groups[name]); // before the tests, so a file changed while they run is not in the pass
    // A failure over other read files is not on this code: neither its passed test files nor its time-outs count.
    onSameCode = !list.groups[name].reads || (reads && prior?.reads === reads) ? prior : null;
    const known = { passedBefore: opts.force ? [] : onSameCode?.passedTests, inThisRun: passedInRun(run, now.tree), log: (line) => io.out(`${name}: ${line}`), limitMs: asShort ? shortLimitMs() : 0, keep: { perTest: record.groups[name]?.perTest, blobs: now.blobs, os: half, force: opts.force, platform: platformOf(io.env ?? process.env) } };
    r = await runCommand(opts.root, halfDef(list.groups[name], half), testable(list, files), tmpDir, env, known);
  } finally {
    lock?.release();
  }
  if (asShort && r.tooSlow) {
    io.out(`${name}: marked short but over ${Math.round(shortLimitMs() / 1000)} s of running; stopped, and it runs again in the ordinary line`);
    return runOneGroup(opts, list, start, run, latestRecord, tmpDir, io, true);
  }
  if (run.several) keepPasses(run, name, now.tree, r.passedHere, opts.root);
  const notes = failureNotes(r, onSameCode);
  const entry = { exit: r.exit, ms: r.ms, ran: r.ran, at: new Date().toISOString(), ...tested, ...(reads ? { reads } : {}), ...(r.per ? { perTest: r.per } : {}), ...(Object.keys(r.taken ?? {}).length ? { taken: r.taken } : {}), ...notes };
  io.out(`${name}: ${outcomeLine(r, notes.tooSlow)} in ${r.ms} ms, ${r.ran} test command(s)`);
  if (r.exit !== 0) io.out(tailOf(r.tail));
  const row = { group: name, status: RAN, exit: r.exit, seconds: Math.round(r.ms / 100) / 10, commands: r.ran, cases: r.ran === 0 ? 0 : countCases(r.tail, r.totals ?? 1), failed: r.failedFiles, slow: r.slowFiles };
  return { row, entry };
}

function headFiles(root, base, head) {
  const mergeBase = git(root, 'merge-base', base, head)[0];
  return gitZ(root, 'diff', '--name-only', '--no-renames', '-z', mergeBase, head).sort();
}

// ---- a merge of `main` keeps the passes it did not touch (Slice 564g) ----
// A group with no pass at the head is still covered when it passed before a merge of the base branch and neither that
// merge (by hand) nor a later commit changed a file that feeds it. Anything git can't answer counts as not covered.
// A file both sides changed that git merged by itself asks for nothing, in every repo (Slice 592 item 6).
const short = (sha) => sha.slice(0, 7);
const changedBetween = (root, from, to) => gitZ(root, 'diff', '--name-only', '--no-renames', '-z', from, to);

function isAncestor(root, commit, base) {
  const r = spawnSync('git', ['-C', root, 'merge-base', '--is-ancestor', commit, base], { encoding: 'utf8' });
  if (r.status !== 0 && r.status !== 1) throw new Error(`git merge-base --is-ancestor failed: ${(r.stderr ?? '').trim()}`);
  return r.status === 0;
}

// Files whose content in the merge commit differs from what git makes by itself, conflicted files included.
function handResolved(root, merge, first, second) {
  const r = spawnSync('git', ['-C', root, 'merge-tree', '--write-tree', '--name-only', '--no-messages', '-z', first, second], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const [tree, ...conflicted] = (r.stdout ?? '').split('\0').filter(Boolean);
  // Exit 1 is a conflict; with no file named (a directory rename) there is no telling what was resolved.
  if (!tree || !(r.status === 0 || (r.status === 1 && conflicted.length))) throw new Error(`git merge-tree can't redo the merge ${short(merge)}: ${(r.stderr ?? '').trim()}`);
  return [...new Set([...conflicted, ...changedBetween(root, tree, merge)])];
}

// The files among `files` that feed the group: by their lines, or by the group's own `tests` globs.
function feeding(list, name, files) {
  const byLine = pick(list, files).groups.find((g) => g.group === name)?.files ?? [];
  const own = testable(list, files.filter((f) => (list.groups[name].tests ?? []).some((g) => matches(g, f))));
  return [...new Set([...byLine, ...own])].sort();
}

// Drops the groups that have a file among `files`, noting which one and why.
function askAgain(state, files, why) {
  for (const name of [...state.pending]) {
    const hit = feeding(state.list, name, files);
    if (!hit.length) continue;
    state.asked.set(name, `${hit[0]} ${why}`);
    state.pending.delete(name);
  }
}

// What one merge of the base branch asks to be tested again: what was resolved by hand in it.
const askForMerge = (state, commit, first, second) => askAgain(state, handResolved(state.root, commit, first, second), `resolved by hand in merge ${short(commit)}`);

// Across one merge of the base branch: what it asks for again, then what passed just before it.
function stepOverMerge(state, commit, first, second) {
  const { list, root, base, record } = state;
  askForMerge(state, commit, first, second);
  if (!state.pending.size) return;
  const filesThen = new Map(pick(list, headFiles(root, base, first)).groups.map((g) => [g.group, g.files]));
  const hashes = hashesFor(list, [...state.pending].map((group) => ({ group })), commitBlobs(root, first));
  for (const name of [...state.pending]) {
    if (!isCovered(record, name, hashes.get(name), filesThen.get(name))) continue;
    state.kept.add(name);
    state.pending.delete(name);
  }
}

// Walks first parents from the head while a group is still open. A commit on the base branch ends the walk.
// `onBranch`: commit -> its parents, from one `rev-list --parents` (Slice 597 C94: one git call, not one per commit).
function walkBranch(state, head, onBranch) {
  for (let commit = head; state.pending.size && onBranch.has(commit);) {
    const [first, second, third] = onBranch.get(commit);
    if (!first || third) return;
    if (second) {
      if (!isAncestor(state.root, second, state.base)) return;
      stepOverMerge(state, commit, first, second);
    } else {
      askAgain(state, changedBetween(state.root, first, commit), `changed in commit ${short(commit)}`);
    }
    commit = first;
  }
}

// Which of `groups` (no pass at `head`) are kept across a merge of the base branch, and which are asked for again
// because of which file. Only a group the record holds a pass for is considered; `hashes` are those at `head`.
export function mergeCover(list, root, { base, head, record, groups }) {
  const names = groups.map((g) => g.group).filter((n) => record.groups?.[n]?.exit === 0);
  const state = { list, root, base, record, pending: new Set(names), kept: new Set(), asked: new Map(), hashes: new Map() };
  if (!names.length) return state;
  try {
    const onBranch = new Map(git(root, 'rev-list', '--parents', `${base}..${head}`).map((l) => { const [c, ...parents] = l.split(' '); return [c, parents]; }));
    if (!git(root, 'rev-list', '--merges', '--first-parent', `${base}..${head}`).length) return state;
    state.hashes = hashesFor(list, groups, commitBlobs(root, head));
    walkBranch(state, git(root, 'rev-parse', '--verify', `${head}^{commit}`)[0], onBranch);
  } catch (e) {
    state.unread = e.message.split('\n')[0];
  }
  return state;
}

function mergeLines(cover) {
  const lines = [];
  if (cover.kept.size) lines.push(`kept across a merge of main: ${[...cover.kept].join(', ')}`);
  for (const [name, why] of cover.asked) lines.push(`${name}: asked again after a merge of main (${why})`);
  if (cover.unread) lines.push(`a merge of main could not be read, so nothing more is kept across it: ${cover.unread}`);
  return lines;
}

// What GitHub's state says about a required group: `passed` covers it, `blocked` refuses it whatever the PC record holds,
// neither leaves it to the PC record (no job line, or the job did not run here: missing, cancelled, neutral, or skipped with
// no earlier pass that still counts).
function githubVerdict(name, s) {
  if (!s) return {};
  if (s.state === 'success') return { passed: true, note: `${name}: passed on GitHub, ${jobLabel(s)}${jobLink(s)}` };
  if (s.state === 'failed') return { blocked: true, note: `${name}: ${jobLabel(s)} failed:${jobLink(s)} (a PC pass does not replace it)` };
  if (s.state === 'running') return { blocked: true, note: `${name}: ${jobLabel(s)} is still running, not a pass${jobLink(s)}` };
  if (s.state === 'unreadable') return { blocked: true, note: `${name}: GitHub can't be read (${s.error}), so ${jobLabel(s)} is not counted as covered` };
  if (s.unread) return { note: unreadLine(name, s) }; // not blocked: a PC pass covers a skipped job
  return { note: `${name}: ${jobLabel(s)} is ${s.state}, not a pass` };
}

// ---- the cloud's test passes (Slice 107b): a PR comment `CLOUD CHECKS <head sha>` with a fenced json block ----
export const CLOUD_MARKER = 'CLOUD CHECKS';
const FENCE = '`'.repeat(3);
const CLOUD_BLOCK = new RegExp(`${FENCE}json\\s*\\n([\\s\\S]*?)\\n\\s*${FENCE}`);
const filesCover = (entry, files) => Array.isArray(entry.files) && files.every((f) => entry.files.includes(f));

export function cloudBody(head, groups) {
  const lines = Object.entries(groups).map(([n, e]) => `- ${n} ${e.exit === 0 ? 'pass' : `fail exit ${e.exit}`} ${e.hash} ran=${e.ran}`);
  return [`${CLOUD_MARKER} ${head}`, '', ...lines, '', `${FENCE}json`, JSON.stringify({ head, groups }, null, 2), FENCE].join('\n');
}

// Only these authors' comments count: anyone else who can comment on the pull request could forge a pass.
const CLOUD_AUTHORS = ['OWNER', 'MEMBER', 'COLLABORATOR'];

// Slice 614: the commits of `<base>..<head>`, newest first (a pass may come from any of them); only the head with no base.
const branchCommits = (root, base, head) => (base ? git(root, 'rev-list', `${base}..${head}`) : [head]);

// The pull requests of the head. The head may be a commit GitHub does not know yet (the run often starts before the push), so
// its answer may fail or be empty: then the newest commit of the branch that is the head of an open pull request is used,
// found with one list call whatever the number of commits. An unreadable answer ends the search (no pass).
function cloudPulls(call, head, commits) {
  try {
    const prs = ghItems(call, `commits/${head}/pulls`, '.[] | {number, state}');
    if (prs.length || commits.length < 2) return prs;
  } catch (e) {
    if (e instanceof SyntaxError || commits.length < 2) throw e;
  }
  const open = ghItems(call, 'pulls?state=open&per_page=100', '.[] | {number, sha: .head.sha}');
  const newest = commits.find((c) => open.some((p) => p.sha === c));
  return open.filter((p) => p.sha === newest);
}

// The comments of the head's pull requests by an allowed author whose first line is the marker with a commit, on the branch or
// no longer on it, newest first. The comment id is the age (ids only grow); the order of the list says nothing.
function cloudComments(call, head, commits) {
  const prs = cloudPulls(call, head, commits);
  const all = prs.flatMap((pr) => ghItems(call, `issues/${pr.number}/comments?per_page=100`, '.[] | {id, body, html_url, author_association}'));
  const named = (c) => /^CLOUD CHECKS ([0-9a-f]{40})$/.exec(String(c.body ?? '').split(/\r?\n/)[0].trim())?.[1];
  return all.filter((c) => CLOUD_AUTHORS.includes(c.author_association) && named(c)).map((c) => ({ ...c, sha: named(c) })).sort((a, b) => b.id - a.id);
}

function cloudBlock(comment, head) {
  const data = JSON.parse(CLOUD_BLOCK.exec(comment.body)[1]);
  if (data.head !== head || typeof data.groups !== 'object' || !data.groups) throw new Error('the block is not for this head');
  return data.groups;
}

// Slice 614: the newest comment that has the group decides it, from any commit of `<base>..<head>`. A comment on such a commit
// that can't be read ends the search: no group still open gets a pass from an older one. A comment naming a commit no longer
// on the branch (amended or rebased away) never gives a pass; the hashes it failed, newer than the deciding comment, are kept
// in `failed` (group name -> set of hashes), for they still veto.
function newestEntries(comments, wanted, commits) {
  const found = new Map();
  const failed = new Map();
  for (const c of comments) {
    const onBranch = commits.includes(c.sha);
    let groups;
    try { groups = cloudBlock(c, c.sha); } catch { if (onBranch) break; continue; }
    for (const n of wanted.filter((w) => !found.has(w) && groups[w])) {
      if (onBranch) found.set(n, { ...groups[n], url: c.html_url, sha: c.sha });
      else if (groups[n].exit !== 0) failed.set(n, new Set([...(failed.get(n) ?? []), groups[n].hash]));
    }
  }
  return { found, failed };
}

// How a Linux pass of an earlier commit still counts at the head: the group's hash is the head's (`same`), or a merge of the base
// branch between them did not ask for it again (the walk of *A merge of main keeps passes*).
function passHow(list, root, base, head, n, e, hash) {
  if (e.os !== 'linux' || e.exit !== 0) return null;
  if (e.hash === hash) return e.sha === head ? 'head' : 'same';
  if (!base) return null;
  const record = { groups: { [n]: { exit: 0, hash: e.hash, files: e.files } } };
  return mergeCover(list, root, { base, head, record, groups: [{ group: n }] }).kept.has(n) ? 'merge' : null;
}

// group name -> its Linux pass (with `url`, `sha` of the commit it came from and `how`); only a group with halves.
// Nothing GitHub can't answer, or a comment that can't be read, is a cloud pass: the PC runs the group whole.
// Nothing GitHub can't answer, or a comment that can't be read, is a cloud pass: the PC runs the group whole.
export function cloudPasses(list, names, head, root, gh = runGh, base = null) {
  const wanted = names.filter((n) => hasHalves(list.groups?.[n]));
  if (!wanted.length) return new Map();
  try {
    const commits = branchCommits(root, base, head);
    const { found: entries, failed } = newestEntries(cloudComments(budgetedGh(root, gh), head, commits), wanted, commits);
    const hashes = hashesFor(list, wanted.map((group) => ({ group })), commitBlobs(root, head));
    const vetoed = (n) => [entries.get(n).hash, hashes.get(n)].some((hash) => failed.get(n)?.has(hash));
    const how = (n) => (entries.has(n) && !vetoed(n) ? passHow(list, root, base, head, n, entries.get(n), hashes.get(n)) : null);
    return new Map(wanted.filter(how).map((n) => [n, { ...entries.get(n), how: how(n) }]));
  } catch {
    return new Map();
  }
}

// A pass of the head's own commit, or one kept across a merge of main (judged by the walk), needs the group's changed files
// within the comment's. One of an earlier commit with the same hash needs the very same changed files of the group: `pass.files`
// is every changed file of that commit's diff, so the group's are picked from it by its lines, as `files` was.
export function passCoversFiles(pass, files, list, name) {
  if (pass.how !== 'same') return filesCover(pass, files);
  if (!Array.isArray(pass.files)) return false;
  const passed = pick(list, pass.files).groups.find((g) => g.group === name)?.files ?? [];
  return passed.length === files.length && files.every((f) => passed.includes(f));
}

const cloudLine = (name, pass, rest) => `${name}: Linux tests passed in the cloud (${pass.url}), ${rest} (cloud pass from commit ${short(pass.sha)})`;

// The groups of this run whose Linux half the cloud passed for this very commit, so only the Windows half runs here.
function cloudHalves(opts, list, groups, hashes, record, io) {
  const open = groups.filter((g) => hasHalves(list.groups[g.group]) && !isCovered(record, g.group, hashes.get(g.group), g.files));
  if (opts.force || opts.group || !open.length || (io.env ?? process.env).GITHUB_ACTIONS === 'true') return new Map();
  const committed = hashesFor(list, open, commitBlobs(opts.root, 'HEAD'));
  const same = open.filter((g) => committed.get(g.group) === hashes.get(g.group));
  if (!same.length) return new Map();
  io.out(`${ASKING_GITHUB} for the cloud's test passes...`);
  const passes = cloudPasses(list, same.map((g) => g.group), headSha(opts.root), opts.root, io.gh ?? runGh, opts.base);
  const taken = same.filter((g) => passes.has(g.group) && passCoversFiles(passes.get(g.group), g.files, list, g.group));
  for (const g of taken) io.out(cloudLine(g.group, passes.get(g.group), 'only the Windows tests run here'));
  return new Map(taken.map((g) => [g.group, 'windows']));
}

// group name -> the half it runs: all of them by --linux / --windows, else the Windows half of what the cloud passed.
function halvesToRun(opts, list, groups, hashes, record, io) {
  if (!opts.os) return cloudHalves(opts, list, groups, hashes, record, io);
  return new Map(groups.filter((g) => halfOf(list.groups[g.group], opts.os)).map((g) => [g.group, opts.os]));
}

// verify: the groups with no whole pass whose Windows half the record holds and whose Linux half the cloud passed.
// group name -> the line saying so.
function halvesCovered(opts, list, c, io) {
  const open = c.required.filter((g) => hasHalves(list.groups[g.group]) && c.unrecorded.includes(g.group) && !c.verdict.get(g.group).passed && !c.verdict.get(g.group).blocked);
  const windows = open.filter((g) => halfCovered(c.record, g.group, c.hashes.get(g.group), g.files, 'windows'));
  if (!windows.length) return new Map();
  io.out(`${ASKING_GITHUB} for the cloud's test passes of ${c.head}...`);
  const passes = cloudPasses(list, windows.map((g) => g.group), c.head, opts.root, io.gh ?? runGh, opts.base);
  const both = windows.filter((g) => passes.has(g.group) && passCoversFiles(passes.get(g.group), g.files, list, g.group));
  return new Map(both.map((g) => [g.group, cloudLine(g.group, passes.get(g.group), 'Windows tests on this PC')]));
}

// Prints the comment the cloud session posts: its Linux passes from the record, for a clean tree at the commit named.
function cmdCloudComment(argv, io) {
  const opts = parseArgsNoGroup(argv, 'cloud-comment');
  if (!opts.head) throw new Error('cloud-comment needs --head <sha>');
  const head = git(opts.root, 'rev-parse', '--verify', `${opts.head}^{commit}`)[0];
  const refuse = (why) => { io.err(`cloud-comment: ${why}`); return 1; };
  if (head !== headSha(opts.root)) return refuse(`HEAD is ${headSha(opts.root)}, not ${head}`);
  if (git(opts.root, 'status', '--porcelain').length) return refuse('the tree has an uncommitted change, so the passes are not those of the commit');
  const linux = Object.entries(readRecord(opts.record ?? recordPath(opts.root)).groups ?? {}).filter(([, e]) => e.os === 'linux');
  io.out(cloudBody(head, Object.fromEntries(linux.map(([n, e]) => [n, { exit: e.exit, hash: e.hash, files: e.files, os: e.os, ran: e.ran ?? 0, at: e.at }]))));
  return 0;
}

const runThemLine = (opts, first = '') => `${first}run them with: node ${fileURLToPath(import.meta.url)} run --root "${opts.root}" --base ${opts.base}`;

// The record for `verify`, which never throws over it: merge-gate.mjs lets a merge through when `verify` gives no verdict.
// One that can't be read covers nothing, so the groups that need it are refused.
function recordToVerify(file, io) {
  try {
    return readRecord(file, io.err);
  } catch (error) {
    io.out(`${error.message}; it counts as empty`);
    return { groups: {} };
  }
}

// The list without `checks`, `reads` and `textNeedsTests`, which verify never refuses over. A bad one is for `run` and
// `check` to refuse: the merge gate lets a merge through when verify gives no verdict (Slice 590; Slice 597 C83). verify
// still reads `textNeedsTests` from the whole list, where only `true` is on.
function withoutRunKeys(list) {
  const { checks, groups, textNeedsTests, ...rest } = list ?? {};
  const bare = Object.entries(groups ?? {}).map(([name, group]) => {
    const { reads, ...def } = group ?? {};
    return [name, def];
  });
  return { ...rest, groups: Object.fromEntries(bare) };
}

// The one check the merge gate and CI both call: exit 0 only when GitHub or the record covers every group the head's diff needs.
function cmdVerify(argv, io) {
  const opts = parseArgsNoGroup(argv, 'verify');
  if (!opts.head) throw new Error('verify needs --head <sha>');
  const list = readList(opts.list);
  const problems = listProblems(withoutRunKeys(list));
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  const result = pickBranch(list, opts.files ?? headFiles(opts.root, opts.base, opts.head), opts.root, opts.base, opts.head);
  for (const line of deletedLines(result)) io.out(line);
  if (result.unknown.length) {
    io.out(unknownLine(result.unknown, untrackedAmong(opts.root, result.unknown)));
    // merge-gate.mjs refuses only on the words "missing or stale test groups"; any other answer lets the merge through.
    io.out(`missing or stale test groups for ${opts.head}: not known until each file above has a line`);
    io.out(runThemLine(opts, 'first add a line for each file above, since a run stops on the same file; then ')); // Slice 597 C25
    return 1;
  }
  const manual = result.groups.filter((g) => g.manual);
  const required = result.groups.filter((g) => !g.manual);
  // GitHub matches full commit ids only: a short id or HEAD would read every job as missing.
  const head = git(opts.root, 'rev-parse', '--verify', `${opts.head}^{commit}`)[0];
  if (required.some((g) => list.groups[g.group].github)) io.out(`${ASKING_GITHUB} about the jobs of ${head}...`);
  const committed = commitBlobs(opts.root, opts.head);
  const hashes = hashesFor(list, required, committed);
  const record = recordToVerify(opts.record ?? recordPath(opts.root), io);
  const unrecorded = missingGroups(record, required, hashes);
  const states = githubStates(list, required.map((g) => g.group), head, opts.root, io.gh ?? runGh, opts.base, new Set(required.map((g) => g.group).filter((n) => !unrecorded.includes(n))));
  const verdict = new Map(required.map((g) => [g.group, githubVerdict(g.group, states.get(g.group))]));
  const halves = halvesCovered(opts, list, { required, unrecorded, verdict, hashes, record, head }, io);
  const open = required.filter((g) => unrecorded.includes(g.group) && !halves.has(g.group) && !verdict.get(g.group).passed && !verdict.get(g.group).blocked);
  const cover = mergeCover(list, opts.root, { base: opts.base, head: opts.head, record, groups: open });
  const uncovered = required.map((g) => g.group).filter((n) => verdict.get(n).blocked || (!verdict.get(n).passed && unrecorded.includes(n) && !halves.has(n) && !cover.kept.has(n)));
  for (const g of manual) io.out(`${g.group}: ${PC_RUN} (not required here)`);
  if (!uncovered.length) {
    for (const v of verdict.values()) if (v.passed) io.out(v.note);
    for (const note of halves.values()) io.out(note);
    for (const line of mergeLines(cover)) io.out(line);
    io.out(`verified: ${required.length} group(s) covered for ${opts.head}`);
    return 0;
  }
  io.out(`missing or stale test groups for ${opts.head}: ${uncovered.join(', ')}`);
  for (const line of mergeLines(cover)) io.out(line);
  for (const n of uncovered) if (verdict.get(n).note) io.out(verdict.get(n).note);
  // Slice 597 C98: only a file that is still there, untracked and not ignored, is named as the cause; one already deleted or ignored is not.
  let here;
  const stillUntracked = (f) => (here ??= new Set(othersIn(opts.root))).has(f);
  for (const n of uncovered) {
    const entry = record.groups?.[n];
    const left = entry?.exit === 0 ? (entry.untracked ?? []).filter((f) => !committed.has(f) && stillUntracked(f)) : [];
    if (left.length) io.out(passedWith(n, left));
  }
  if (uncovered.some((n) => !verdict.get(n).blocked)) io.out(runThemLine(opts));
  return 1;
}

export const COMMANDS = { pick: cmdPick, check: cmdCheck, run: cmdRun, verify: cmdVerify, 'cloud-comment': cmdCloudComment };

export async function main(argv, io = { out: (s) => console.log(s), err: (s) => console.error(s) }) {
  const [name, ...rest] = argv;
  if (!COMMANDS[name]) {
    io.err(`usage: test-map.mjs ${Object.keys(COMMANDS).join(' | ')} [options]`);
    return 2;
  }
  try {
    return await COMMANDS[name](rest, io);
  } catch (e) {
    io.err(e.message);
    return e.exit ?? 2;
  }
}

// Compares real paths: ~/.claude/skills/<name> is a symlink into the repo. Kept inline (not imported) so this file has no dependencies.
function isEntryPoint(argvPath, moduleUrl) {
  if (!argvPath) return false;
  const self = fileURLToPath(moduleUrl);
  try { return realpathSync.native(argvPath) === realpathSync.native(self); } catch { return resolve(argvPath) === resolve(self); }
}

if (isEntryPoint(process.argv[1], import.meta.url)) process.exit(await main(process.argv.slice(2)));
