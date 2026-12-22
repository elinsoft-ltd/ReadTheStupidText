#!/usr/bin/env node
// Slice 559: the tests to run are chosen by this program from the changed files and the repo's list
// (.claude/test-map.json), never by an agent. One file, Node built-ins only, so a repo whose CI cannot
// reach this private repo can keep a copy (a drift test guards it).
//   pick  [--base origin/main] [--files a,b] [--list <path>] [--json]   what a change needs
//   check [--list <path>]                                                the list covers every tracked file
// Part B adds `run` and `verify` by adding entries to COMMANDS below.
import { readFileSync, realpathSync, writeFileSync, renameSync, mkdirSync, mkdtempSync, rmSync, existsSync, lstatSync } from 'node:fs';
import { execFileSync, spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { tmpdir } from 'node:os';
import { resolve, join, dirname, basename } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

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
  return [];
}

function lineProblems(line, i, list) {
  const label = `line ${i + 1} (${line?.path ?? '?'})`;
  if (!isText(line?.path)) return [`${label}: no "path"`];
  const kind = lineKind(line);
  if (!kind) return [`${label}: needs exactly one of run, add, only, none`];
  if (kind === 'none') return line.none === true && isText(line.why) ? [] : [`${label}: a "none" line is \`none: true\` with a one-line "why"`];
  const names = line[kind];
  if (!Array.isArray(names) || !names.length) return [`${label}: replace/folder/add line names no test group${kind === 'only' ? ' (use "none": true for no tests)' : ''}`];
  const out = names.filter((n) => !(n in (list.groups ?? {}))).map((n) => `${label}: names the unknown group ${n}`);
  if (kind === 'only' && !isText(line.why)) out.push(`${label}: a replace line ("only") needs a one-line "why"`);
  return out;
}

// Structural problems of the list itself (the check command adds the coverage ones).
export function listProblems(list) {
  if (!list || typeof list !== 'object' || !Array.isArray(list.rules)) return ['the list has no "rules" array'];
  const groups = Object.entries(list.groups ?? {}).flatMap(([n, g]) => groupProblems(n, g));
  return [...groups, ...list.rules.flatMap((line, i) => lineProblems(line, i, list))];
}

// ---- pick ----
// For each file: the most specific folder, replace or "none" line sets its groups (equal scores combine); add lines
// add on top. A file no such line matches is unknown, and an unknown file selects every group.
export function resolveFile(rules, file) {
  const hits = rules.filter((l) => matches(l.path, file));
  const base = hits.filter((l) => BASE_KINDS.includes(lineKind(l)));
  const top = Math.max(-1, ...base.map((l) => specificity(l.path)));
  const chosen = base.filter((l) => specificity(l.path) === top);
  const added = hits.filter((l) => lineKind(l) === 'add');
  if (!chosen.length) return { unknown: true, lines: [] };
  return { unknown: false, lines: [...chosen, ...added] };
}

const lineLabel = (l) => ({ path: l.path, kind: lineKind(l), ...(l.why ? { why: l.why } : {}) });

export function pick(list, files) {
  const rules = list.rules ?? [];
  const byGroup = new Map();
  const unknown = [];
  const noTests = [];
  const take = (group, file, line, reason) => {
    const entry = byGroup.get(group) ?? { group, files: [], lines: [] };
    if (!entry.files.includes(file)) entry.files.push(file);
    const label = line ? lineLabel(line) : { path: '', kind: 'unknown', why: reason };
    if (!entry.lines.some((l) => l.path === label.path && l.kind === label.kind)) entry.lines.push(label);
    byGroup.set(group, entry);
  };
  for (const file of files) {
    const r = resolveFile(rules, file);
    if (r.unknown) {
      unknown.push(file);
      continue;
    }
    const names = r.lines.flatMap((l) => (lineKind(l) === 'none' ? [] : l[lineKind(l)].map((g) => [g, l])));
    if (!names.length) noTests.push({ file, line: lineLabel(r.lines[0]) });
    for (const [g, l] of names) take(g, file, l);
  }
  if (unknown.length) for (const g of groupNames(list).filter((n) => !isManual(list, n))) for (const f of unknown) take(g, f, null, 'no line matches this file: every group runs');
  const groups = [...byGroup.values()].map((e) => ({ ...e, kind: kindOf(list, e.group), ...(isManual(list, e.group) ? { manual: true } : {}) }));
  return { files, unknown, noTests, groups: groups.sort((a, b) => a.group.localeCompare(b.group)) };
}

// F1: a manual group needs a PC run (a VM, a device): never part of the unknown-file fallback, `pick --tests`, `verify` or a plain `run`.
export const isManual = (list, name) => list.groups?.[name]?.manual === true;
export const PC_RUN = 'needs a PC run';

function kindOf(list, name) {
  return 'picker' in (list.groups?.[name] ?? {}) ? 'picker' : 'command';
}

// ---- check ----
export function check(list, tracked) {
  const problems = listProblems(list);
  if (problems.length && !Array.isArray(list?.rules)) return problems;
  const rules = list.rules;
  const used = new Set(rules.flatMap((l) => (lineKind(l) && lineKind(l) !== 'none' && Array.isArray(l[lineKind(l)]) ? l[lineKind(l)] : [])));
  for (const file of tracked) if (resolveFile(rules, file).unknown) problems.push(`no line matches the file ${file}`);
  for (const l of rules) if (isText(l.path) && l.optional !== true && !tracked.some((f) => matches(l.path, f))) problems.push(`the line ${l.path} matches no tracked file`);
  for (const g of groupNames(list)) if (!used.has(g)) problems.push(`no line uses the group ${g}`);
  return problems;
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

// ---- command line ----
// F3: one path per line from a file, or from stdin for `-`; a comma stays part of the path.
export function readFileList(source) {
  const text = readFileSync(source === '-' ? 0 : source, 'utf8');
  return text.split(/\r?\n/).map((f) => f.trim().replace(/\\/g, '/')).filter(Boolean);
}

export function parseArgs(argv) {
  const opts = { base: DEFAULT_BASE, files: null, list: null, json: false, root: process.cwd(), head: null, record: null, tests: false, os: null, group: null };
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
    else if (OS_FLAGS.includes(a)) opts.os = a.slice(2);
    else if (a === '--root')opts.root = resolve(value(i++, a));
    else if (a === '--group') opts.group = value(i++, a);
    else if (a === '--files') opts.files = value(i++, a).split(',').map((f) => f.trim().replace(/\\/g, '/')).filter(Boolean);
    else if (a === '--files-from') opts.files = readFileList(value(i++, a));
    else throw new Error(`unknown argument ${a}`);
  }
  opts.list = opts.list ?? resolve(opts.root, LIST_PATH);
  return opts;
}

export function formatPick(result) {
  const out = [];
  if (result.unknown.length) out.push(`UNKNOWN files (every group runs, add a line to ${LIST_PATH}): ${result.unknown.join(', ')}`);
  for (const g of result.groups) {
    const why = g.lines.map((l) => `${l.path || 'unknown file'} (${l.kind})`).join('; ');
    out.push(`${g.group} [${g.kind}${g.manual ? `, ${PC_RUN}` : ''}] <- ${why}: ${g.files.join(', ')}`);
  }
  for (const n of result.noTests) out.push(`no tests: ${n.file} <- ${n.line.path}${n.line.why ? ` (${n.line.why})` : ''}`);
  if (!result.files.length) out.push('no changed files: nothing to run');
  return out.join('\n');
}

function cmdPick(argv, io) {
  const opts = parseArgs(argv);
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  const files = opts.files ?? changedFiles(opts.root, opts.base);
  const result = pick(list, files);
  if (opts.tests) return printTests(opts, list, result, files, io);
  io.out(opts.json ? JSON.stringify(result, null, 2) : formatPick(result));
  return 0;
}

function cmdCheck(argv, io) {
  const opts = parseArgs(argv);
  const problems = check(readList(opts.list), trackedFiles(opts.root));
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

export function testFiles(opts, list, result, files) {
  const auto = result.groups.filter((g) => !g.manual);
  const pickers = auto.filter((g) => g.kind === 'picker');
  const others = auto.filter((g) => g.kind !== 'picker').map((g) => g.group);
  if (others.length) throw new Error(`pick --tests: group(s) ${others.join(', ')} have no picker command, so their test files cannot be listed; run them with \`run\``);
  const tmpDir = mkdtempSync(join(tmpdir(), 'test-map-'));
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
    rmSync(tmpDir, { recursive: true, force: true });
  }
}

const manualNote = (result) => {
  const names = result.groups.filter((g) => g.manual).map((g) => g.group);
  return names.length ? `only manual groups matched (${PC_RUN}): ${names.join(', ')}; run each with \`run --group <name>\`` : '';
};

function printTests(opts, list, result, files, io) {
  const tests = result.groups.some((g) => !g.manual) ? testFiles(opts, list, result, files) : [];
  io.out(tests.length ? tests.join('\n') : NO_TESTS);
  if (!result.groups.some((g) => !g.manual) && manualNote(result)) io.err(manualNote(result));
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
  return join(dirname(abs), 'reviews', `${basename(abs)}-tests.json`);
}

export function readRecord(file) {
  try { return JSON.parse(readFileSync(file, 'utf8')); } catch { return { groups: {} }; }
}

// path -> blob id for the working tree (tracked and untracked, not ignored); hash-object applies the same filters as a commit.
// NUL-separated, so a name with non-ASCII characters stays whole. Symlinks (mode 120000), submodules (160000) and names with a
// newline are left out here and in commitBlobs alike, so `run` and `verify` hash the same set of files.
const SKIPPED_MODES = ['120000', '160000'];
const hashable = (f) => !f.includes('\n');
export function workingBlobs(root) {
  const tracked = gitZ(root, 'ls-files', '-z', '-s').filter((e) => !SKIPPED_MODES.includes(e.slice(0, 6))).map((e) => e.slice(e.indexOf('\t') + 1));
  const untracked = gitZ(root, 'ls-files', '-z', '-o', '--exclude-standard');
  const files = [...new Set([...tracked, ...untracked])].filter((f) => hashable(f) && isPlainFile(join(root, f)));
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
  const own = [...blobs.keys()].filter((f) => globs.some((g) => matches(g, f)));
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
export function isCovered(record, group, hash, files = []) {
  const r = record.groups?.[group];
  return r?.exit === 0 && r.hash === hash && Array.isArray(r.files) && files.every((f) => r.files.includes(f));
}

export function missingGroups(record, groups, hashes) {
  return groups.filter((g) => !isCovered(record, g.group, hashes.get(g.group), g.files)).map((g) => g.group);
}

function runCommand(root, def, files, tmpDir) {
  const t0 = Date.now();
  const spawnOpts = { cwd: root, encoding: 'utf8', timeout: GROUP_TIMEOUT_MS, maxBuffer: 64 * 1024 * 1024 };
  const done = (r, ran) => ({ exit: r.status ?? TIMEOUT_EXIT, ms: Date.now() - t0, tail: `${r.stdout ?? ''}${r.stderr ?? ''}`, ran });
  if (!('picker' in def)) return done(spawnSync(def.command.replaceAll('{changed}', files.map((f) => `"${f}"`).join(' ')), { ...spawnOpts, shell: true }), 1);
  const listFile = join(tmpDir, 'changed.txt');
  writeFileSync(listFile, files.join('\n') + '\n');
  const picked = spawnSync(def.picker.replaceAll('{changed}', `"${listFile}"`), { ...spawnOpts, shell: true });
  const tests = (picked.stdout ?? '').split(/\r?\n/).map((s) => s.trim()).filter(Boolean);
  if (picked.status !== 0) return done(picked, 0);
  if (!tests.length) return { exit: 0, ms: Date.now() - t0, tail: '', ran: 0 };
  return done(spawnSync('node', ['--test', ...tests], { ...spawnOpts, timeout: groupTimeoutMs(tests.length) }), tests.length);
}

const tailOf = (text, n = 40) => text.split(/\r?\n/).slice(-n).join('\n');

export function recordMarkdown(record) {
  const ranAt = (r) => (r.head ? `, ran at head ${r.head.slice(0, 12)} on ${r.at}` : '');
  const rows = Object.entries(record.groups).map(([g, r]) => `- ${g}: exit ${r.exit}, ${r.ms} ms, hash ${r.hash.slice(0, 12)}${ranAt(r)}${r.skipped ? ' (passed earlier, files unchanged)' : ''}`);
  return `# Tests run by test-map.mjs\n\nhead ${record.head}, written ${record.at}\n\n${rows.join('\n') || '- no groups ran'}\n`;
}

// Written to a sibling temp file and renamed over the target, so a run killed during a write leaves the earlier record whole.
function writeAtomic(file, text, fsOps) {
  const tmp = `${file}.${process.pid}.tmp`;
  try {
    fsOps.writeFileSync(tmp, text);
    renameRetrying(tmp, file, fsOps);
  } catch (error) {
    rmSync(tmp, { force: true });
    throw error;
  }
}

// Windows refuses a rename over a file another program holds open without delete sharing.
const HELD_CODES = ['EPERM', 'EACCES', 'EBUSY'];
const RENAME_WAITS_MS = [50, 100, 200, 400];
const sleepSync = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);

function renameRetrying(from, to, fsOps) {
  for (const wait of RENAME_WAITS_MS) {
    try {
      return fsOps.renameSync(from, to);
    } catch (error) {
      if (!HELD_CODES.includes(error.code)) throw error;
      sleepSync(wait);
    }
  }
  return fsOps.renameSync(from, to);
}

// A record that stays held is warned about, not thrown: the run goes on and the next save writes every group again.
export function writeRecord(file, record, fsOps = { writeFileSync, renameSync }, warn = console.error) {
  mkdirSync(dirname(file), { recursive: true });
  try {
    writeAtomic(file, JSON.stringify(record, null, 2), fsOps);
    writeAtomic(file.replace(/\.json$/, '.md'), recordMarkdown(record), fsOps);
  } catch (error) {
    if (!HELD_CODES.includes(error.code)) throw error;
    warn(`test-map: the record was not saved (${error.code}, another program holds it open): ${file}`);
  }
}

// The host lock of run-suite.mjs is optional: this file is copied to repos that do not have it, and then runs unlocked.
async function takeHostLock() {
  const file = fileURLToPath(new URL('../../.github/scripts/run-suite.mjs', import.meta.url));
  if (!existsSync(file)) return { release() {}, holder: null };
  const lock = await import(pathToFileURL(file).href);
  const holder = lock.acquireLock();
  if (holder) return { holder, release() {}, path: lock.lockPath() };
  return { holder: null, release: () => lock.releaseLock() };
}

async function cmdRun(argv, io) {
  const opts = parseArgs(argv);
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  const lock = await takeHostLock();
  if (lock.holder) {
    io.err(`test-map: another suite already runs on this host (pid ${lock.holder.pid}, started ${lock.holder.started}); wait for it, then run again. Lock: ${lock.path}`);
    return 4;
  }
  try {
    return runGroups(opts, list, io);
  } finally {
    lock.release();
  }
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
  return manualNote(picked) || 'every changed file has a "no tests" line';
}

function runGroups(opts, list, io) {
  const files = opts.files ?? changedFiles(opts.root, opts.base);
  let result = pick(list, files);
  const picked = result;
  result = { ...result, groups: groupsToRun(opts, list, result) };
  const hashes = hashesFor(list, result.groups, workingBlobs(opts.root));
  const file = opts.record ?? recordPath(opts.root);
  const record = readRecord(file);
  record.groups ??= {};
  const tmpDir = mkdtempSync(join(tmpdir(), 'test-map-'));
  const save = () => {
    record.head = headSha(opts.root);
    record.at = new Date().toISOString();
    writeRecord(file, record, undefined, io.err);
  };
  let failed = 0;
  try {
    for (const g of result.groups) {
      failed += runOneGroup(opts, list, g, hashes.get(g.group), record, files, tmpDir, io) ? 0 : 1;
      save(); // after every group, so a run stopped partway keeps what it had
    }
  } finally {
    rmSync(tmpDir, { recursive: true, force: true });
  }
  if (!result.groups.length) {
    io.out(`nothing to run: ${nothingReason(files, picked)}`);
    save();
  }
  io.out(`record: ${file}`);
  return failed ? 1 : 0;
}

const headSha = (root) => git(root, 'rev-parse', 'HEAD')[0];

// Returns true when the group is covered (skipped or passed).
function runOneGroup(opts, list, g, hash, record, files, tmpDir, io) {
  if (isCovered(record, g.group, hash, g.files)) {
    io.out(`${g.group}: passed earlier, files unchanged`);
    record.groups[g.group] = { ...record.groups[g.group], skipped: true };
    return true;
  }
  const head = headSha(opts.root);
  const r = runCommand(opts.root, list.groups[g.group], files, tmpDir);
  record.groups[g.group] = { exit: r.exit, ms: r.ms, hash, ran: r.ran, files: [...files].sort(), head, at: new Date().toISOString() };
  io.out(`${g.group}: ${r.exit === 0 ? 'passed' : `FAILED (exit ${r.exit})`} in ${r.ms} ms, ${r.ran} test command(s)`);
  if (r.exit !== 0) io.out(tailOf(r.tail));
  return r.exit === 0;
}

function headFiles(root, base, head) {
  const mergeBase = git(root, 'merge-base', base, head)[0];
  return gitZ(root, 'diff', '--name-only', '--no-renames', '-z', mergeBase, head).sort();
}

// The one check the merge gate and CI both call: exit 0 only when the record covers every group the head's diff needs.
function cmdVerify(argv, io) {
  const opts = parseArgs(argv);
  if (!opts.head) throw new Error('verify needs --head <sha>');
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  const result = pick(list, opts.files ?? headFiles(opts.root, opts.base, opts.head));
  const manual = result.groups.filter((g) => g.manual);
  const required = result.groups.filter((g) => !g.manual);
  const hashes = hashesFor(list, required, commitBlobs(opts.root, opts.head));
  const missing = missingGroups(readRecord(opts.record ?? recordPath(opts.root)), required, hashes);
  for (const g of manual) io.out(`${g.group}: ${PC_RUN} (not required here)`);
  if (!missing.length) {
    io.out(`verified: ${required.length} group(s) covered for ${opts.head}`);
    return 0;
  }
  io.out(`missing or stale test groups for ${opts.head}: ${missing.join(', ')}`);
  io.out(`run them with: node ${fileURLToPath(import.meta.url)} run --base ${opts.base}`);
  return 1;
}

export const COMMANDS = { pick: cmdPick, check: cmdCheck, run: cmdRun, verify: cmdVerify };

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
    return 2;
  }
}

// Compares real paths: ~/.claude/skills/<name> is a symlink into the repo. Kept inline (not imported) so this file has no dependencies.
function isEntryPoint(argvPath, moduleUrl) {
  if (!argvPath) return false;
  const self = fileURLToPath(moduleUrl);
  try { return realpathSync.native(argvPath) === realpathSync.native(self); } catch { return resolve(argvPath) === resolve(self); }
}

if (isEntryPoint(process.argv[1], import.meta.url)) process.exit(await main(process.argv.slice(2)));
