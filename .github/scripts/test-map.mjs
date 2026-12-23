#!/usr/bin/env node
// Slice 559: the tests to run are chosen by this program from the changed files and the repo's list
// (.claude/test-map.json), never by an agent. One file, Node built-ins only, so a repo whose CI cannot
// reach this private repo can keep a copy (a drift test guards it).
//   pick  [--base origin/main] [--files a,b] [--list <path>] [--json]   what a change needs
//   check [--list <path>]                                                the list covers every tracked file
// Part B adds `run` and `verify` by adding entries to COMMANDS below.
import { readFileSync, realpathSync, writeFileSync, renameSync, mkdirSync, mkdtempSync, rmSync, existsSync, lstatSync, linkSync, readdirSync } from 'node:fs';
import { execFileSync, spawnSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { tmpdir } from 'node:os';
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
  if ('github' in group && !(isText(group.github?.workflow) && isText(group.github?.job))) return [`group ${name}: "github" needs a non-empty "workflow" (the workflow file's path) and "job" (the job name as GitHub shows it)`];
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
  return Object.entries(list.groups ?? {}).filter(([, g]) => g?.github).flatMap(([name, { github }]) => {
    if (!tracked.includes(github.workflow)) return [`group ${name}: the workflow ${github.workflow} does not exist`];
    if (workflowJobs(readText(github.workflow)).some((job) => namesJob(job, github.job))) return [];
    return [`group ${name}: no job "${github.job}" in ${github.workflow} (a matrix job is named with its value, as in "build (x64)")`];
  });
}

// ---- check ----
export function check(list, tracked, readText = () => '') {
  const problems = listProblems(list);
  if (problems.length && !Array.isArray(list?.rules)) return problems;
  const rules = list.rules;
  const used = new Set(rules.flatMap((l) => (lineKind(l) && lineKind(l) !== 'none' && Array.isArray(l[lineKind(l)]) ? l[lineKind(l)] : [])));
  for (const file of tracked) if (resolveFile(rules, file).unknown) problems.push(`no line matches the file ${file}`);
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
  const problems = check(readList(opts.list), trackedFiles(opts.root), (file) => readFileSync(join(opts.root, file), 'utf8'));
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

function runCommand(root, def, files, tmpDir, env) {
  const t0 = Date.now();
  // TEST_MAP_GROUP_TIMEOUT_MS is a test seam: the limit counts from this start, never from the wait for the lock.
  const spawnOpts = { cwd: root, env, encoding: 'utf8', timeout: Number(env.TEST_MAP_GROUP_TIMEOUT_MS) || GROUP_TIMEOUT_MS, maxBuffer: 64 * 1024 * 1024 };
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
const HELD_WAITS_MS = [50, 100, 200, 400];
const sleepSync = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);

function retryWhileHeld(action) {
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

const renameRetrying = (from, to, fsOps) => retryWhileHeld(() => fsOps.renameSync(from, to));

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

// ---- the run log (Slice 564a): one line per `run`, beside the record ----
export const NOT_COUNTED = 'not counted';
export const RAN = 'ran';
export const PASSED_EARLIER = 'passed earlier';
export const LEFT_TO_GITHUB = 'left to GitHub';
// The summary lines `node --test` and `dotnet test` print (the slice file, A1). A chain of commands prints one per command.
const CASE_LINES = [/^ℹ tests (\d+)\r?\nℹ suites /gm, /^Test run summary:.*\r?\n[ \t]+total: (\d+)/gm];

export function countCases(output) {
  const found = CASE_LINES.flatMap((line) => [...output.matchAll(line)].map((m) => Number(m[1])));
  return found.length ? found.reduce((sum, n) => sum + n, 0) : NOT_COUNTED;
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

export function runTotals(rows, ms) {
  const ran = rows.filter((r) => r.status === RAN);
  const counted = ran.filter((r) => r.cases !== NOT_COUNTED);
  const uncounted = ran.length - counted.length;
  const sum = counted.reduce((total, r) => total + r.cases, 0);
  const note = uncounted ? ` (${uncounted} group(s) ${NOT_COUNTED})` : '';
  const cases = uncounted && !counted.length ? `test cases ${NOT_COUNTED}` : `${sum} test cases${note}`;
  return `this run: ${ran.length} group(s) run, ${rows.length - ran.length} skipped, ${cases}, ${(ms / 60000).toFixed(1)} minutes`;
}

// `finished` stays false in the line of a run that was stopped or threw.
function logRun(opts, run, file, io, finished) {
  const entry = { id: run.id, at: new Date(run.started).toISOString(), head: headSha(opts.root), how: run.how, finished, groups: run.rows };
  return writeRunLog(runLogPath(file), entry, io.err);
}

function reportRun(opts, run, file, io) {
  const number = logRun(opts, run, file, io, true);
  io.out(`record: ${file}`);
  io.out(`run ${number ?? '(not logged)'} for this folder`);
  io.out(runTotals(run.rows, Date.now() - run.started));
}

const howStarted = (argv) => ['--group', '--base'].find((flag) => argv.includes(flag)) ?? 'plain';

// ---- GitHub's finished jobs (Slice 567b B2 to B4; what a job looks like: the slice file, part A1) ----
// One budget for every call of one command, under the merge gate's 15 s, so an unreachable GitHub is answered here as
// "can't be read" rather than cut off by the gate.
export const GH_BUDGET_MS = 9000;
const FAILED_CONCLUSIONS = ['failure', 'timed_out'];
const COMPLETED = 'completed';

const runGh = (args, { cwd, timeout }) => execFileSync('gh', args, { cwd, encoding: 'utf8', timeout, stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 64 * 1024 * 1024 });

function budgetedGh(root, gh) {
  const end = Date.now() + GH_BUDGET_MS;
  return (args) => {
    const left = end - Date.now();
    if (left <= 0) throw new Error(`no answer within ${GH_BUDGET_MS} ms`);
    return gh(args, { cwd: root, timeout: left });
  };
}

// Every page of a list endpoint; --jq prints one JSON object per line. gh fills {owner}/{repo} from the cwd's repository.
const ghItems = (call, route, jq) => call(['api', '--paginate', `repos/{owner}/{repo}/${route}`, '--jq', jq]).split(/\r?\n/).filter(Boolean).map((l) => JSON.parse(l));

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
function verdicts(jobs) {
  const byEvent = new Map();
  for (const j of newestFirst(jobs)) {
    if (byEvent.has(j.event)) continue;
    const verdict = attemptVerdict(jobs.filter((o) => o.runId === j.runId && o.attempt === j.attempt));
    if (verdict) byEvent.set(j.event, verdict);
  }
  return [...byEvent.values()];
}

// A finished run adds nothing when newer runs of its workflow and event already gave every named job a verdict.
function isAnswered(read, run, lines) {
  if (run.status !== COMPLETED) return false;
  const newer = read.filter((r) => r.path === run.path && r.event === run.event);
  return lines.filter((l) => l.workflow === run.path).every((l) => verdicts(newer.flatMap((r) => namedJobs(r, l.job))).length > 0);
}

// The head's runs of the named workflows, newest first, each with its jobs. One `gh` call per run shares the time
// budget, so a run that cannot change the answer is not read.
function headRuns(call, sha, lines) {
  const runs = ghItems(call, `actions/runs?head_sha=${sha}&per_page=100`, '.workflow_runs[] | {id, path, event, status, run_attempt}')
    .map((r) => ({ ...r, path: String(r.path).split('@')[0] }))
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
  const failed = decided.find(hasFailed);
  if (failed) return { state: 'failed', url: failed.html_url };
  const open = jobs.find((j) => j.status !== COMPLETED);
  const pending = own.find((r) => r.status !== COMPLETED && !namedJobs(r, job).some((j) => j.attempt === (r.run_attempt ?? 1)));
  const early = decided.find((j) => !j.runDone);
  if (open || pending || early) return { state: 'running', url: (open ?? early)?.html_url };
  if (decided.length) return { state: 'success', url: decided[0].html_url };
  const last = newestFirst(jobs).find((j) => j.conclusion !== 'success'); // never a sibling's success for an undecided group
  return last ? { state: last.conclusion ?? 'missing', url: last.html_url } : { state: 'missing' };
}

// group name -> {state, url, ...the github line}; {state: 'unreadable', error} when GitHub does not answer.
export function githubStates(list, names, sha, root, gh = runGh) {
  const named = names.filter((n) => list.groups?.[n]?.github);
  if (!named.length) return new Map();
  const line = (n) => list.groups[n].github;
  try {
    const runs = headRuns(budgetedGh(root, gh), sha, named.map(line));
    return new Map(named.map((n) => [n, { ...line(n), ...jobState(runs, line(n)) }]));
  } catch (e) {
    return new Map(named.map((n) => [n, { ...line(n), state: 'unreadable', error: ghError(e) }]));
  }
}

const jobLabel = (s) => `GitHub job "${s.job}" (${s.workflow})`;
const jobLink = (s) => (s.url ? ` ${s.url}` : '');

// Starts the line printed before a wait on `gh`; the merge gate leaves that line out of its refusal.
export const ASKING_GITHUB = 'asking GitHub';

// States in which GitHub has the group: it is running there or has answered for this commit.
const GITHUB_HAS_IT = ['success', 'failed', 'running'];

// The branch has an open pull request: without one everything runs on the PC.
function hasPullRequest(root, gh) {
  const branch = git(root, 'rev-parse', '--abbrev-ref', 'HEAD')[0];
  if (branch === 'HEAD') return false;
  return JSON.parse(budgetedGh(root, gh)(['pr', 'list', '--head', branch, '--state', 'open', '--json', 'number', '--limit', '1'])).length > 0;
}

// The groups GitHub runs for this head, so `run` leaves them out. Only a group whose files equal the commit's (GitHub never
// saw an uncommitted edit). Inside a GitHub job nothing is left out: that job is the one running the group.
function leftToGitHub(opts, list, groups, hashes, io) {
  const named = groups.filter((g) => list.groups[g.group].github);
  if (opts.group || !named.length || (io.env ?? process.env).GITHUB_ACTIONS === 'true') return new Map();
  const committed = hashesFor(list, named, commitBlobs(opts.root, 'HEAD'));
  const same = named.filter((g) => committed.get(g.group) === hashes.get(g.group)).map((g) => g.group);
  if (!same.length) return new Map();
  const gh = io.gh ?? runGh;
  io.out(`${ASKING_GITHUB} which groups it runs...`);
  try {
    if (!hasPullRequest(opts.root, gh)) return new Map();
  } catch (e) {
    io.out(`GitHub can't be read (${ghError(e)}): every group runs here`);
    return new Map();
  }
  const states = githubStates(list, same, headSha(opts.root), opts.root, gh);
  for (const [name, s] of states) if (s.state === 'unreadable') io.out(`${name}: GitHub can't be read (${s.error}): it runs here`);
  return new Map([...states].filter(([, s]) => GITHUB_HAS_IT.includes(s.state)));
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
const START_TIME_TTL_MS = 30 * 1000;

// First line a run prints: wait-log.mjs reads it from the log to tell this run from the others in the line.
export const runPidLine = () => `this run is pid ${process.pid}`;

export function lockPath() {
  return process.env[LOCK_ENV] || join(tmpdir(), 'run-suite.lock');
}

function pidAlive(pid) {
  try { process.kill(pid, 0); return true; } catch (error) { return error.code === 'EPERM'; }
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

// A waiter asks twice a second: reading a start time starts a process, so an answer is kept for a while.
const startTimes = new Map();
function recentStartTime(pid) {
  const known = startTimes.get(pid);
  if (known && (pid === process.pid || Date.now() - known.read < START_TIME_TTL_MS)) return known.value;
  const value = processStartTime(pid);
  startTimes.set(pid, { value, read: Date.now() });
  return value;
}

// A lock is stale when its pid is gone, or both start times are known and differ (a reused pid). A live pid with an unknown
// start time counts as live: a documented limit, since the start time cannot always be read.
function lockIsLive(holder, startOf) {
  // pid 0 (an unparsable file) would answer as alive: it names this process group.
  if (!holder || !Number.isInteger(holder.pid) || holder.pid <= 0 || !pidAlive(holder.pid)) return false;
  if (!holder.processStart) return true;
  const now = startOf(holder.pid);
  return now === null || now === holder.processStart;
}

const uniqueSibling = (file, label) => `${file}.${label}-${process.pid}-${Date.now()}-${Math.random().toString(36).slice(2)}`;

function parseHolder(text) {
  try { return JSON.parse(text); } catch { return { pid: 0, started: 'unknown' }; }
}

// Writes the lock content to a temp file, then hard-links it to the lock path: the link is atomic, so the lock never exists
// half-written. Returns true when taken, false when the lock exists (EEXIST).
function tryCreateLock(file, content) {
  const tmp = uniqueSibling(file, 'tmp');
  writeFileSync(tmp, content);
  try {
    linkSync(tmp, file);
    return true;
  } catch (error) {
    if (error.code === 'EEXIST') return false;
    throw error;
  } finally {
    rmSync(tmp, { force: true });
  }
}

// Moves the stale lock aside in one atomic rename, so only one of two racing runs takes it over. Returns null when the file
// moved was the stale content read (the caller retries the acquire); else the file moved was a newer lock: it is linked back
// (when that fails someone holds a newer one still) and its holder is returned.
function takeStaleLock(file, staleText) {
  const aside = uniqueSibling(file, 'stale');
  try { renameSync(file, aside); } catch { return null; }
  let movedText = '';
  try { movedText = readFileSync(aside, 'utf8'); } catch { /* gone */ }
  if (movedText === staleText) { rmSync(aside, { force: true }); return null; }
  try { linkSync(aside, file); } catch { /* another run already holds a new lock */ }
  rmSync(aside, { force: true });
  return parseHolder(movedText);
}

// Takes the host-wide lock without waiting; returns null when taken, else the live holder (a stale lock is replaced).
// The lock holds the pid, the process start time and `info` (the worktree and what runs); startOf is a test seam.
export function acquireLock(file = lockPath(), pid = process.pid, startOf = processStartTime, info = {}) {
  const content = JSON.stringify({ pid, started: new Date().toISOString(), processStart: startOf(pid), ...info });
  for (let attempt = 0; attempt < 2; attempt += 1) {
    if (tryCreateLock(file, content)) return null;
    let staleText = '';
    let holder = null;
    try { staleText = readFileSync(file, 'utf8'); holder = JSON.parse(staleText); } catch { /* unreadable: treated as stale */ }
    // A live lock of this very process is one its release could not delete: taken, or the run waits for itself.
    if (lockIsLive(holder, startOf)) return holder.pid === pid ? null : holder;
    const raced = takeStaleLock(file, staleText);
    if (raced) return raced;
  }
  return { pid: 0, started: 'unknown' };
}

// The delete is retried: another program may hold the file for a moment. `remove` is a test seam.
export function releaseLock(file = lockPath(), pid = process.pid, remove = rmSync) {
  try {
    if (JSON.parse(readFileSync(file, 'utf8')).pid === pid) retryWhileHeld(() => remove(file, { force: true }));
  } catch { /* already gone, or still held: the next acquire by this process takes it */ }
}

function readHolder(file) {
  try { return JSON.parse(readFileSync(file, 'utf8')); } catch { return null; }
}

// Written under another name first, so no other waiter reads half a ticket.
function addTicket(file, entry) {
  const ticket = `${file}.wait-${String(Date.now()).padStart(15, '0')}-${process.pid}-${randomUUID()}`;
  const tmp = uniqueSibling(file, 'tmp');
  writeFileSync(tmp, JSON.stringify(entry));
  renameSync(tmp, ticket);
  return ticket;
}

// The waiting line, oldest first; a ticket whose process is gone is removed.
function waitingLine(file, startOf) {
  const prefix = `${basename(file)}.wait-`;
  const tickets = readdirSync(dirname(file)).filter((n) => n.startsWith(prefix)).sort().map((n) => join(dirname(file), n));
  return tickets.filter((ticket) => {
    let text;
    try { text = readFileSync(ticket, 'utf8'); } catch (error) { return error.code !== 'ENOENT'; }
    // A ticket is renamed into place whole, so one that does not parse (a power cut) is dead, never waited behind.
    if (lockIsLive(parseHolder(text), startOf)) return true;
    rmSync(ticket, { force: true });
    return false;
  });
}

function heldFor(started) {
  const ms = Date.now() - Date.parse(started);
  if (Number.isNaN(ms)) return 'an unknown time';
  return ms < 60000 ? `${Math.max(0, Math.round(ms / 1000))} s` : `${Math.round(ms / 60000)} min`;
}

function waitingText(holder, place, file) {
  const who = holder
    ? `held by pid ${holder.pid} (${holder.root ?? 'unknown worktree'}, ${holder.what ?? 'unknown run'}) for ${heldFor(holder.started)}`
    : 'being handed to the next in line';
  return `waiting for the host test lock: ${who}; you are number ${place} in line. It starts by itself: do not stop it or start it again. Lock: ${file}`;
}

function inheritedHolder(file, env) {
  const pid = Number(env[HELD_ENV]);
  return pid && readHolder(file)?.pid === pid && pidAlive(pid) ? pid : 0;
}

// Waits for this run's turn. `info` is { root, what }. Returns { holderPid, waited, release() }; under a holder that
// started this process it returns at once and releases nothing.
export async function waitForLock(info, { file = lockPath(), log = console.error, env = process.env } = {}) {
  const inherited = inheritedHolder(file, env);
  if (inherited) return { holderPid: inherited, waited: false, release() {} };
  const ticket = addTicket(file, { pid: process.pid, processStart: recentStartTime(process.pid), ...info });
  let reported = { key: '', at: 0 };
  try {
    for (let waited = false; ; waited = true) {
      // By name: join() rewrites the folder's slashes on Windows, so the whole paths may differ.
      const place = Math.max(waitingLine(file, recentStartTime).map((t) => basename(t)).indexOf(basename(ticket)), 0) + 1;
      // A left-over lock of this process is taken at any place: those ahead wait for it, so waiting behind them never ends.
      const mayTake = place === 1 || readHolder(file)?.pid === process.pid;
      const holder = mayTake ? acquireLock(file, process.pid, recentStartTime, info) : readHolder(file);
      if (mayTake && !holder) return { holderPid: process.pid, waited, release: () => releaseLock(file) };
      const key = `${holder?.pid} ${holder?.what} ${place}`;
      if (key !== reported.key || Date.now() - reported.at >= LOCK_REPORT_MS) {
        log(waitingText(holder, place, file));
        reported = { key, at: Date.now() };
      }
      await new Promise((done) => setTimeout(done, LOCK_POLL_MS));
    }
  } finally {
    rmSync(ticket, { force: true });
  }
}

async function cmdRun(argv, io) {
  const opts = parseArgs(argv);
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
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
  return manualNote(picked) || 'every changed file has a "no tests" line';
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

// A group that neither the branch, the diff's pick nor this run names keeps no line: its old result would show beside a
// passing run. With no branch diff to go by, every line stays.
function dropUnpicked(groups, branch, picked, run) {
  if (!branch) return groups;
  const named = new Set([...branch, ...picked, ...run].map((g) => g.group));
  return Object.fromEntries(Object.entries(groups).filter(([name]) => named.has(name)));
}

async function runGroups(opts, list, io, how) {
  io.out(runPidLine());
  // stale: a group has waited or run since `files` and the hashes were read, so later groups read the tree again.
  const run = { id: randomUUID(), started: Date.now(), how, rows: [], stale: false };
  const files = opts.files ?? changedFiles(opts.root, opts.base);
  let result = pick(list, files);
  const picked = result;
  result = { ...result, groups: groupsToRun(opts, list, result) };
  const hashes = hashesFor(list, result.groups, workingBlobs(opts.root));
  const file = opts.record ?? recordPath(opts.root);
  const before = readRecord(file).groups ?? {};
  const kept = dropUnpicked(before, branchGroups(list, opts.root), picked.groups, result.groups);
  const dropped = Object.keys(before).filter((name) => !(name in kept));
  const own = new Map(); // this run's entries; every save puts all of them in, so one lost to a held file is written later
  const latestRecord = () => mergeRecord(readRecord(file), before, dropped, own);
  logRun(opts, run, file, io, false);
  const onGitHub = leftToGitHub(opts, list, result.groups, hashes, io);
  const tmpDir = mkdtempSync(join(tmpdir(), 'test-map-'));
  const save = () => {
    const record = latestRecord();
    record.head = headSha(opts.root);
    record.at = new Date().toISOString();
    writeRecord(file, record, undefined, io.err);
  };
  let failed = 0;
  try {
    for (const g of result.groups) {
      const job = onGitHub.get(g.group);
      if (job) {
        const ok = reportGitHubRun(g.group, job, io);
        run.rows.push(unrunRow(g.group, LEFT_TO_GITHUB, ok ? 0 : 1));
        failed += ok ? 0 : 1;
        continue;
      }
      const start = { g, files, hash: hashes.get(g.group) };
      const { row, entry } = await runOneGroup(opts, list, start, run, latestRecord(), tmpDir, io);
      own.set(g.group, entry);
      run.rows.push(row);
      failed += row.exit === 0 ? 0 : 1;
      save(); // after every group, so a run stopped partway keeps what it had
      logRun(opts, run, file, io, false);
    }
  } finally {
    rmSync(tmpDir, { recursive: true, force: true });
  }
  if (!result.groups.length) io.out(`nothing to run: ${nothingReason(files, picked)}`);
  // Nothing ran here (no groups, or all left to GitHub): the record is still written.
  if (result.groups.every((g) => onGitHub.has(g.group))) save();
  reportRun(opts, run, file, io);
  return failed ? 1 : 0;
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
  const g = groupsToRun(opts, list, pick(list, files)).find((x) => x.group === group.group) ?? { ...group, files: [] };
  return { g, files, hash: hashesFor(list, [g], workingBlobs(opts.root)).get(g.group) };
}

// Returns the group's run-log row and its record entry; exit 0 means covered (skipped or passed).
async function runOneGroup(opts, list, start, run, record, tmpDir, io) {
  const name = start.g.group;
  let now = run.stale ? groupNow(opts, list, start.g) : start;
  if (isCovered(record, name, now.hash, now.g.files)) {
    io.out(`${name}: passed earlier, files unchanged`);
    return { row: unrunRow(name, PASSED_EARLIER, 0), entry: { ...record.groups[name], skipped: true } };
  }
  // A manual group (a VM, a device) keeps its own lock. Every other group takes the host lock for its own run only, so
  // a waiting run gets its turn between two groups; the group's time limit starts after the wait.
  const lock = isManual(list, name) ? null : await waitForLock({ root: resolve(opts.root), what: `group ${name}` }, { log: io.out });
  // Files may have changed during a wait.
  if (lock?.waited) now = groupNow(opts, list, start.g);
  run.stale = true;
  const { files, hash } = now;
  const env = lock ? { ...process.env, [HELD_ENV]: String(lock.holderPid) } : process.env;
  const head = headSha(opts.root);
  let r;
  try {
    r = runCommand(opts.root, list.groups[name], files, tmpDir, env);
  } finally {
    lock?.release();
  }
  const entry = { exit: r.exit, ms: r.ms, hash, ran: r.ran, files: [...files].sort(), head, at: new Date().toISOString() };
  io.out(`${name}: ${r.exit === 0 ? 'passed' : `FAILED (exit ${r.exit})`} in ${r.ms} ms, ${r.ran} test command(s)`);
  if (r.exit !== 0) io.out(tailOf(r.tail));
  return { row: { group: name, status: RAN, exit: r.exit, seconds: Math.round(r.ms / 100) / 10, commands: r.ran, cases: countCases(r.tail) }, entry };
}

function headFiles(root, base, head) {
  const mergeBase = git(root, 'merge-base', base, head)[0];
  return gitZ(root, 'diff', '--name-only', '--no-renames', '-z', mergeBase, head).sort();
}

// What GitHub's state says about a required group: `passed` covers it, `blocked` refuses it whatever the PC record holds,
// neither leaves it to the PC record (no job line, or the job did not run here: missing, skipped, cancelled, neutral).
function githubVerdict(name, s) {
  if (!s) return {};
  if (s.state === 'success') return { passed: true, note: `${name}: passed on GitHub, ${jobLabel(s)}${jobLink(s)}` };
  if (s.state === 'failed') return { blocked: true, note: `${name}: ${jobLabel(s)} failed:${jobLink(s)} (a PC pass does not replace it)` };
  if (s.state === 'running') return { blocked: true, note: `${name}: ${jobLabel(s)} is still running, not a pass${jobLink(s)}` };
  if (s.state === 'unreadable') return { blocked: true, note: `${name}: GitHub can't be read (${s.error}), so ${jobLabel(s)} is not counted as covered` };
  return { note: `${name}: ${jobLabel(s)} is ${s.state}, not a pass` };
}

// The one check the merge gate and CI both call: exit 0 only when GitHub or the record covers every group the head's diff needs.
function cmdVerify(argv, io) {
  const opts = parseArgs(argv);
  if (!opts.head) throw new Error('verify needs --head <sha>');
  const list = readList(opts.list);
  const problems = listProblems(list);
  if (problems.length) throw new Error(`the test list is invalid:\n${problems.join('\n')}`);
  const result = pick(list, opts.files ?? headFiles(opts.root, opts.base, opts.head));
  const manual = result.groups.filter((g) => g.manual);
  const required = result.groups.filter((g) => !g.manual);
  // GitHub matches full commit ids only: a short id or HEAD would read every job as missing.
  const head = git(opts.root, 'rev-parse', '--verify', `${opts.head}^{commit}`)[0];
  if (required.some((g) => list.groups[g.group].github)) io.out(`${ASKING_GITHUB} about the jobs of ${head}...`);
  const states = githubStates(list, required.map((g) => g.group), head, opts.root, io.gh ?? runGh);
  const verdict = new Map(required.map((g) => [g.group, githubVerdict(g.group, states.get(g.group))]));
  const hashes = hashesFor(list, required, commitBlobs(opts.root, opts.head));
  const unrecorded = missingGroups(readRecord(opts.record ?? recordPath(opts.root)), required, hashes);
  const uncovered = required.map((g) => g.group).filter((n) => verdict.get(n).blocked || (!verdict.get(n).passed && unrecorded.includes(n)));
  for (const g of manual) io.out(`${g.group}: ${PC_RUN} (not required here)`);
  if (!uncovered.length) {
    for (const v of verdict.values()) if (v.passed) io.out(v.note);
    io.out(`verified: ${required.length} group(s) covered for ${opts.head}`);
    return 0;
  }
  io.out(`missing or stale test groups for ${opts.head}: ${uncovered.join(', ')}`);
  for (const n of uncovered) if (verdict.get(n).note) io.out(verdict.get(n).note);
  if (uncovered.some((n) => !verdict.get(n).blocked)) io.out(`run them with: node ${fileURLToPath(import.meta.url)} run --base ${opts.base}`);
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
