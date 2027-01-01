#!/usr/bin/env node
// Slice 743 part A: the test classes a changed Dino source file needs, worked out from the source at each run.
//   node dino-own-tests.mjs [--root <dir>] [--base <ref>] [--project dino|shared] [--run] [--configuration <c>] [<changed file>...]
// The rule (owner, 2026-12-25): a changed file runs its own tests; being used by another file is no reason to run that file's tests;
// a changed base class (or an interface with a method body) also runs the tests of every type that inherits from it, directly or not.
//   own tests   = the test classes that name a type the file declares, or read the file by its name (a class split over files
//                 has the same own tests in each file);
//   no changed files given: --base is needed, and the files that differ from the merge base with it are used, deleted ones read from there.
//   Neither, an unfilled `{changed}` or an unknown option is an error: a run that silently picks nothing would look like a pass.
// Prints one full class name per line; a file with no test of its own is named on stderr (never silent). With --run it starts one
// `dotnet test` of the project with exactly those classes, and starts nothing when no class is picked (an empty filter runs everything).
import { execFileSync, spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { posix, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { PROJECTS, classesIn, declaredTypes, filterOf, identifiers, stripComments, stripProse, testClasses, workingFiles } from './test-map-areas.mjs';
import { LIST_PATH, matches, readList } from './test-map.mjs';

const DINO_SOURCE = 'src/Dino/';
/** Slice 743 part B: the changed files the program picks for: Dino's own, and the shared code Dino is built from. */
const OWN_SOURCES = [DINO_SOURCE, 'src/Shared/'];
/** The three test projects the program picks classes in; `Shared.Windows.Tests` is its own project (it runs on Windows only). */
// Written out, not spread from PROJECTS: test-map-areas.mjs imports this file and this file imports PROJECTS from it (a spread would read it before it exists).
export const PICK_PROJECTS = { dino: 'tests/Dino/DinoReader.Tests/', shared: 'tests/Shared/Shared.Tests/', sharedwindows: 'tests/Shared/Shared.Windows.Tests/' };
const PROJECT_KEYS = Object.fromEntries(Object.entries(PICK_PROJECTS).map(([key, path]) => [path, key]));
/** The shared projects Shared.Windows.Tests references (Domain, Application, Infrastructure's Windows target): a type of any other file cannot be named there. */
const WINDOWS_TEST_SOURCES = ['Domain', 'Application', 'Infrastructure'].map((name) => `src/Shared/Sirous.Reading.${name}/`);
const isOwnSource = (file) => OWN_SOURCES.some((root) => file.startsWith(root));
/** Can a class of `project` compile a type declared in `file`? Shared.Tests no Dino file; Shared.Windows.Tests only the three projects it references. */
export function canCompileType(project, file) {
    if (project === PICK_PROJECTS.shared) return !file.startsWith(DINO_SOURCE);
    if (project === PICK_PROJECTS.sharedwindows) return WINDOWS_TEST_SOURCES.some((root) => file.startsWith(root));
    return true;
}
const INHERITANCE_ROOTS = ['src/Dino/', 'src/Shared/'];
const APP = 'src/Dino/DinoReader.App/';
/** The group of the list whose classes stay on every Dino pull request: the scanners that read every source file, or that are not listed in SCANNER_READS. */
const SCANNER_GROUP = 'dino-scanners';

/**
 * Slice 743 A4: the scanner classes (they read source files as text) that read only some files, and which. Such a class runs for a changed file that
 * one of its globs names, never for another. A scanner NOT listed here runs on every pull request that changes a Dino file (when it is unclear what
 * a class reads, it stays there). An empty list: the class reads no file under src/Dino (the worker's event lists, the repo's solution file), so a
 * Dino source change never needs it; the lines of the files it does read start it. Checked each run by `test-map-areas.mjs`.
 */
export const SCANNER_READS = {
    'DinoReader.Tests.AndroidResourceShrinkTests': [`${APP}**`, 'src/Shared/Sirous.Reading.Mobile.Shared/**'],
    'DinoReader.Tests.ClientLabelTests': [`${APP}**`, 'src/Shared/Sirous.Reading.Mobile.Shared/Usage/**', 'src/Shared/Sirous.Reading.Mobile.Shared/Crashes/**'], // Slice 786 F: scans every client of our server
    'DinoReader.Tests.AspectRatioViewSourceGuardTests': [`${APP}AspectRatioView.cs`],
    'DinoReader.Tests.AnimalFromBookTests': [`${APP}StoryVoicing.cs`, `${APP}SettingsRows.cs`],
    'DinoReader.Tests.IosFirebasePlistTests': [`${APP}Platforms/iOS/GoogleService-Info.plist`],
    'DinoReader.Tests.LeanSharedSwitchesTests': [`${APP}DinoReader.App.csproj`],
    'DinoReader.Tests.NotifyAskWaitCountTests': [`${APP}OnboardingNotifyPage.cs`, `${APP}Resources/Strings/Features/NewBooksPush*.resx`],
    'DinoReader.Tests.ShelfTileChangeTests': [`${APP}StoryTile.cs`, `${APP}ShelfTileSync.cs`],
    'DinoReader.Tests.StoreEveryFieldFixtureTests': [`${APP}StoreTagBadge.cs`],
    'DinoReader.Tests.StoreFreeFirstTests': [`${APP}StorePage.xaml.cs`],
    'DinoReader.Tests.RecordTitleEndingTests': [`${APP}RecordPage.cs`],
    'DinoReader.Tests.BookTextCurrencyTests': [],
    'DinoReader.Tests.AudioPackUsageTests': [],
    'DinoReader.Tests.PurchaseStoreCodeTests': [],
    'DinoReader.Tests.PurchaseUsageTests': [],
    'DinoReader.Tests.ReorderUsageTests': [],
    'DinoReader.Tests.StoreContractTests': [],
    'DinoReader.Tests.StoreUsageCallFactsTests': [],
    'DinoReader.Tests.StoreUsageVisitTests': [],
    'DinoReader.Tests.UsageFallbackTests': [],
    'DinoReader.Tests.UsageEventTests': [],
    'DinoReader.Tests.UsageContextTests': [],
};

const KEYWORD = /\b(class|struct|interface|record)\s+(?:(?:class|struct)\s+)?([A-Za-z_]\w*)/g;

/** The index just after the bracket that closes the one at `open` (code holds no strings or comments), or the end of the text. */
function closing(code, open, up, down) {
    let depth = 0;
    for (let i = open; i < code.length; i++) {
        if (code[i] === up) depth++;
        else if (code[i] === down && --depth === 0) return i + 1;
    }
    return code.length;
}

/** The text after `from` up to the first top-level `{`, `;` or `where`, skipping generic parameters and a primary constructor. */
function headerAfterName(code, from) {
    let i = from;
    while (/\s/.test(code[i] ?? '')) i++;
    if (code[i] === '<') i = closing(code, i, '<', '>');
    while (/\s/.test(code[i] ?? '')) i++;
    if (code[i] === '(') i = closing(code, i, '(', ')');
    const rest = code.slice(i);
    const end = rest.search(/[{;]|\bwhere\b/);
    return { bases: rest.slice(0, end < 0 ? undefined : end), bodyAt: i + (rest.search(/[{;]/) < 0 ? rest.length : rest.search(/[{;]/)) };
}

/** `Foo<int>, Ns.IBar, Base(x)` -> the simple names. */
function baseNames(text) {
    const trimmed = text.trim();
    if (!trimmed.startsWith(':')) return [];
    const names = [];
    let depth = 0;
    let current = '';
    for (const c of trimmed.slice(1)) {
        if (c === '<' || c === '(') depth++;
        else if (c === '>' || c === ')') depth--;
        else if (c === ',' && depth === 0) { names.push(current); current = ''; } else if (depth === 0) current += c;
    }
    names.push(current);
    return names.map((n) => n.trim().split('.').pop()).filter((n) => /^[A-Za-z_]\w*$/.test(n));
}

/** A member with a body in an interface: a default method or property (`=>` or a block), not `Foo();` and not `{ get; set; }`. */
function interfaceHasBody(code, bodyAt) {
    if (code[bodyAt] !== '{') return false;
    const end = closing(code, bodyAt, '{', '}');
    const inside = code.slice(bodyAt + 1, end - 1);
    let depth = 0;
    let header = '';
    for (let i = 0; i < inside.length; i++) {
        const c = inside[i];
        if (c === '{') {
            if (depth === 0) {
                const block = inside.slice(i, closing(inside, i, '{', '}'));
                if (/=>/.test(header) || !/^\{\s*(?:(?:private\s+|protected\s+|internal\s+)?(?:get|set|init)\s*;\s*)+\}$/.test(block)) return true;
                header = '';
                i += block.length - 1;
                continue;
            }
            depth++;
        } else if (c === '}') depth--;
        else if (c === ';' && depth === 0) {
            if (/=>/.test(header)) return true;
            header = '';
        } else if (depth === 0) header += c;
    }
    return false;
}

/** Every type declared in a file's code (nested ones too): { name, kind, bases, hasBody }. */
export function declarations(code) {
    const found = [];
    for (const m of code.matchAll(KEYWORD)) {
        const { bases, bodyAt } = headerAfterName(code, m.index + m[0].length);
        found.push({ name: m[2], kind: m[1], bases: baseNames(bases), hasBody: m[1] === 'interface' && interfaceHasBody(code, bodyAt) });
    }
    return found;
}

/** The types that inherit from any of `roots`, directly or indirectly, with the files that declare them. `parts`: file -> declarations. */
export function inheritors(roots, parts, rootDeclarations) {
    const reach = new Set();
    const queue = [];
    // An interface without a method body cannot change a type that implements it: only the compiler checks that.
    const startsFrom = new Set(rootDeclarations.filter((d) => d.kind !== 'interface' || d.hasBody).map((d) => d.name));
    for (const name of roots) if (startsFrom.has(name)) queue.push(name);
    const files = new Set();
    while (queue.length) {
        const base = queue.shift();
        for (const [file, declared] of parts) {
            for (const d of declared.filter((x) => x.bases.includes(base) && !reach.has(x.name) && !roots.includes(x.name))) {
                reach.add(d.name);
                files.add(file);
                queue.push(d.name);
            }
        }
    }
    return { types: reach, files };
}

const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/** Is the file named as text (`"Foo.cs"` in a path or a comment-free string) in the test class? */
const readsFile = (entry, base) => new RegExp(`\\b${escapeRegExp(base)}`).test(stripComments(entry.raw));

/**
 * What the changed files need, by the rule above.
 * `files`: every tracked file; `read(file)` its text; `readOld(file)` the text of a file deleted on this branch (null when unknown).
 * Returns { dino, shared, sharedwindows: [full class names], noOwn: [files], reasons: Map(file -> text) }.
 */
export function ownTests({ changed, files, read, readOld = () => null, scannerReads = SCANNER_READS }) {
    const sources = changed.filter(isOwnSource);
    const tracked = new Set(files);
    const inherit = files.filter((f) => INHERITANCE_ROOTS.some((r) => f.startsWith(r)) && !f.startsWith('src/Rtst/') && f.endsWith('.cs'));
    const parts = new Map(inherit.map((f) => [f, declarations(stripProse(read(f)))]));
    const classes = new Map(Object.values(PICK_PROJECTS).flatMap((p) => [...testClasses(files, read, p)]));
    const used = new Map([...classes].map(([name, c]) => [name, identifiers(c.code)]));
    const picked = Object.fromEntries(Object.keys(PICK_PROJECTS).map((key) => [key, new Set()]));
    const noOwn = [];
    const reasons = new Map();
    for (const file of sources) {
        // Only C# declares types; any other file (xaml, resx, csproj, plist) is found by the tests that read it by name and by SCANNER_READS.
        const isCode = file.endsWith('.cs');
        const code = !isCode ? '' : tracked.has(file) ? read(file) : readOld(file);
        if (code == null) { noOwn.push(file); reasons.set(file, 'unreadable: no text at the head or the merge base'); continue; }
        const stripped = stripProse(code);
        const types = declaredTypes(stripped);
        const sub = inheritors(types, parts, declarations(stripped));
        const own = [];
        const named = (typeSet, fileNames) => [...classes].filter(([name, c]) => {
            const byType = canCompileType(c.project, file) && [...typeSet].some((t) => used.get(name).has(t));
            return byType || fileNames.some((b) => readsFile(c, b));
        });
        for (const [name, c] of named(new Set(types), [posix.basename(file)])) own.push([name, c.project]);
        const reached = named(sub.types, [...sub.files].map((f) => posix.basename(f)));
        const scanners = Object.entries(scannerReads).filter(([name, globs]) => classes.has(name) && globs.some((g) => matches(g, file)));
        for (const [name] of scanners) own.push([name, PROJECTS.dino]);
        for (const [name, project] of [...own, ...reached.map(([n, c]) => [n, c.project])]) picked[PROJECT_KEYS[project]].add(name);
        if (!own.length) noOwn.push(file);
        reasons.set(file, `types ${types.join(', ') || '(none)'}; own tests ${own.length}; inheriting types ${[...sub.types].join(', ') || '(none)'}; their tests ${reached.length}`);
    }
    return { ...Object.fromEntries(Object.entries(picked).map(([key, set]) => [key, [...set].sort()])), noOwn, reasons };
}

/** The classes of the list's scanner group: the ones every Dino pull request runs (the ones in SCANNER_READS are taken out of that group). */
export function everyLineScanners(root, files, read, list = readList(resolve(root, LIST_PATH))) {
    const filter = filterOf(list.groups?.[SCANNER_GROUP]?.command);
    if (!filter) return [];
    return classesIn(filter, testClasses(files, read, PROJECTS.dino)).filter((name) => !(name in SCANNER_READS));
}

const git = (root, ...args) => execFileSync('git', ['-C', root, ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });

/** The merge base of HEAD with `base`; a shallow checkout (the `shared` job's) is deepened once, and no merge base at all is an error, never an empty pick. */
export function mergeBaseOf(root, base) {
    const find = () => git(root, 'merge-base', base, 'HEAD').trim();
    try {
        return find();
    } catch (first) {
        if (git(root, 'rev-parse', '--is-shallow-repository').trim() !== 'true') throw first;
        git(root, 'fetch', '--no-tags', '--unshallow', 'origin', `+refs/heads/${base.replace(/^origin\//, '')}:refs/remotes/${base}`);
        return find();
    }
}

/** The files that differ from the merge base with `base`, as git sees them without rename detection (a rename is a delete and an add). */
export function changedAgainst(root, base) {
    const mergeBase = mergeBaseOf(root, base);
    return { mergeBase, changed: git(root, 'diff', '--name-only', '--no-renames', mergeBase, 'HEAD').split(/\r?\n/).filter(Boolean) };
}

/** For files given by name (the PC): the merge base when there is one, so a file deleted on the branch can still be read from it. */
const mergeBaseOrNull = (root, base) => {
    try { return mergeBaseOf(root, base); } catch { return null; }
};

export function parseArgs(argv) {
    const opts = { root: resolve(fileURLToPath(new URL('../..', import.meta.url))), base: '', project: 'dino', run: false, scanners: false, configuration: '', files: [] };
    for (let i = 0; i < argv.length; i++) {
        const a = argv[i];
        if (a === '--run') opts.run = true;
        else if (a === '--scanners') opts.scanners = true;
        else if (['--root', '--base', '--project', '--configuration'].includes(a)) opts[a.slice(2)] = argv[++i];
        else if (a.startsWith('-')) throw new Error(`unknown option ${a} (PowerShell passes an unquoted {changed} as -encodedCommand: name the changed files, or --base <ref>)`);
        else opts.files.push(a.replaceAll('\\', '/'));
    }
    if (!Object.keys(PICK_PROJECTS).includes(opts.project)) throw new Error(`--project is dino, shared or sharedwindows, not ${opts.project}`);
    if (opts.files.includes('{changed}')) throw new Error('{changed} was not filled in: name the changed files instead, or --base <ref>');
    if (!opts.files.length && !opts.base) throw new Error('nothing to pick from: name the changed files, or --base <ref>');
    opts.base ||= 'origin/main';
    return opts;
}

const CSPROJ = { dino: 'tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj', shared: 'tests/Shared/Shared.Tests/Shared.Tests.csproj', sharedwindows: 'tests/Shared/Shared.Windows.Tests/Shared.Windows.Tests.csproj' };

/** The arguments of the one `dotnet test` start for these classes; null when there are none (an empty filter would run the whole project). */
export function testArgs(project, classNames, configuration = '') {
    if (!classNames.length) return null;
    return ['test', CSPROJ[project], ...classNames.flatMap((n) => ['--filter-class', n]), ...(configuration ? ['--configuration', configuration] : [])];
}

export function main(argv, io = { out: (s) => console.log(s), err: (s) => console.error(s) }) {
    const opts = parseArgs(argv);
    const { mergeBase, changed } = opts.files.length ? { mergeBase: mergeBaseOrNull(opts.root, opts.base), changed: opts.files } : changedAgainst(opts.root, opts.base);
    const files = workingFiles(opts.root);
    const cache = new Map();
    const read = (f) => cache.get(f) ?? cache.set(f, readFileSync(resolve(opts.root, f), 'utf8')).get(f);
    const readOld = (f) => {
        try { return mergeBase ? git(opts.root, 'show', `${mergeBase}:${f}`) : null; } catch { return null; }
    };
    const result = ownTests({ changed, files, read, readOld });
    for (const file of result.noOwn) io.err(`no test of its own: ${file}`);
    for (const [file, why] of result.reasons) io.err(`${file}: ${why}`);
    const names = [...new Set([...result[opts.project], ...(opts.scanners && opts.project === 'dino' && changed.some(isOwnSource) ? everyLineScanners(opts.root, files, read) : [])])].sort();
    if (!opts.run) {
        for (const name of names) io.out(name);
        return 0;
    }
    const args = testArgs(opts.project, names, opts.configuration);
    if (!args) {
        io.out(`dino-own: no test class picked in ${opts.project} for ${changed.filter(isOwnSource).length} changed Dino or shared file(s), nothing run`);
        return 0;
    }
    // Shared.Windows.Tests targets Windows: on another system its classes are never run and never counted as passed (the Windows job `shared-windows` runs the project).
    if (opts.project === 'sharedwindows' && process.platform !== 'win32') {
        io.err(`windows-only: ${names.join(', ')} run in the Windows job or on the PC, not here`);
        return 1;
    }
    io.out(`> dotnet ${args.join(' ')}`);
    // No shell: cmd.exe takes at most 8191 characters, and a large change picks more classes than that ("The command line is too long", Slice 801).
    const run = spawnSync('dotnet', args, { cwd: opts.root, stdio: 'inherit' });
    if (run.error) io.err(`dotnet did not start: ${run.error.message}`);
    return run.status ?? 1;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
