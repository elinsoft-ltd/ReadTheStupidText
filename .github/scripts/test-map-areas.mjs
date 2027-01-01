#!/usr/bin/env node
// Slice 699 part E2: holds the area groups of the test list (the groups whose command filters one .NET test project by class) to the source.
//   (no flag)   print only the problem lines; exit 1 on a problem
//   --report    first print each area group's source files and test classes (about 51 KB)
//   --write     add to the area groups the classes problems (b) and (c) name, then check again
// Fails when (a) a test class of DinoReader.Tests is in no area group, (b) a test class names a type declared in a source file under
// src/, or the file itself, and the file's line does not run that class, or (c) a test class that reads source files is not in
// dino-scanners. One step only: what a type uses in turn is not followed. It also fails when a filter value matches no test class
// (the runner would report zero tests), when a quoted filter value is glued to the next argument, or (d) when a `dotnet test` group
// chains a second command.
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { posix, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';
import { SCANNER_READS } from './dino-own-tests.mjs';
import { CHAINS_COMMANDS } from './ship-targets.mjs';
import { LIST_PATH, lineKind, readList, resolveFile } from './test-map.mjs';

export const PROJECTS = { dino: 'tests/Dino/DinoReader.Tests/', shared: 'tests/Shared/Shared.Tests/' };
/** Slice 743: the groups whose test classes are worked out from the changed file at each run (dino-own-tests.mjs), so no class list can be held to the source here. */
export const OWN_GROUPS = ['dino-own', 'shared-own'];
/** The project whose every test class must be run by some group (check a). */
const COVERED_PROJECT = PROJECTS.dino;
const SOURCE_ROOT = 'src/';
const SKIPPED_SOURCE = 'src/Rtst/';
const FILTER = /--filter(-not)?-class "([^"]+)"/g;
/** A quoted filter value with no space after it: the shell joins it and the next argument into one value. */
const GLUED_FILTER = /--filter[\w-]* "[^"]*"(?=\S)/g;
const TYPE_DECLARATION = /\b(?:class|interface|enum|struct|record(?:\s+(?:class|struct))?)\s+([A-Z]\w*)/;
const TEST_ATTRIBUTE = /^\s*\[(?:\w+)?(?:Fact|Theory)\b/m;

/**
 * A comment, a raw string, a verbatim string, an interpolated string whose holes may hold strings (`{string.Join(", ", Foo.Names)}`),
 * any other plain string or a char; groups 1, 3, 4 and 5 hold the `$` signs of a string.
 */
const PROSE = /\/\/[^\n]*|\/\*[\s\S]*?\*\/|(\$*)("{3,})[\s\S]*?\2|(\$*@\$*)"(?:""|[^"])*"|(\$)"(?:\\.|\{\{|\{(?:[^{}"\n]|"(?:\\.|[^"\\\n])*")*\}|[^"\\\n{])*"|(\$*)"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])'/g;
/** One character of a hole's code, or a whole string literal in it. */
const HOLE_CODE = '[^{}"]|"(?:\\\\.|[^"\\\\\\n])*"';

/** The expressions of an interpolated string, which are code: what follows as many `{` as the string has `$`, up to the next brace. */
function holes(literal, dollars) {
    const text = dollars === 1 ? literal.replaceAll('{{', ' ') : literal;
    const hole = new RegExp(`\\{{${dollars}}((?:${HOLE_CODE})*)`, 'g');
    return [...text.matchAll(hole)].map((m) => stripProse(m[1])).join(' ');
}

/** C# without comments and string or char literals, so a name in prose or in a path is not a use of a type. Interpolation holes stay. */
export function stripProse(text) {
    return text.replace(PROSE, (literal, raw, _quotes, verbatim, interpolated, plain) => {
        const dollars = (raw ?? verbatim ?? interpolated ?? plain ?? '').split('$').length - 1;
        return dollars ? ` ${holes(literal, dollars)} ` : ' ';
    });
}

/** C# without comments only: the strings stay, so the files a test reads are still named. */
export const stripComments = (text) => text.replace(PROSE, (literal) => (literal.startsWith('//') || literal.startsWith('/*') ? ' ' : literal));

/** The area group that holds every class reading source files as text: their asserts can break on any edit of what they read. */
const SCANNER_GROUP = 'dino-scanners';
/** A test reads source as text: it builds a path under src, or goes through the reading screen's source helper. */
const READS_SOURCE = /"src["\/\\]|\bReadingSources\./;

/** The top-level types of one file: a nested type is reached through its outer type. */
export function declaredTypes(code) {
    const blockNamespace = /^\s*namespace\s+[\w.]+\s*$/m.test(code) || /^\s*namespace\s+[\w.]+\s*\{/m.test(code);
    const indent = blockNamespace ? /^(?: {4}|\t)?(?=\S)/ : /^(?=\S)/;
    const names = code.split(/\r?\n/).filter((line) => indent.test(line)).map((line) => line.match(TYPE_DECLARATION)?.[1]);
    return [...new Set(names.filter(Boolean))];
}

const namespaceOf = (code) => code.match(/^\s*namespace\s+([\w.]+)/m)?.[1] ?? '';

/** Test classes of one project: full name -> the code and raw text of every file that declares a part of it. */
export function testClasses(files, read, project) {
    const classes = new Map();
    for (const file of files.filter((f) => f.startsWith(project) && f.endsWith('.cs'))) {
        const raw = read(file);
        const code = stripProse(raw);
        for (const name of declaredTypes(code)) {
            const full = `${namespaceOf(code)}.${name}`;
            const entry = classes.get(full) ?? { project, code: '', raw: '', hasTests: false };
            entry.code += code;
            entry.raw += raw;
            entry.hasTests ||= TEST_ATTRIBUTE.test(code) && new RegExp(`\\b(?:class|record)\\s+${name}\\b`).test(code);
            classes.set(full, entry);
        }
    }
    return new Map([...classes].filter(([, entry]) => entry.hasTests));
}

export const matchesClass = (pattern, name) => {
    const start = pattern.startsWith('*');
    const end = pattern.endsWith('*');
    const text = pattern.slice(start ? 1 : 0, end ? -1 : undefined);
    if (start && end) return name.includes(text);
    if (start) return name.endsWith(text);
    return end ? name.startsWith(text) : name === text;
};

/** The class filter of a group's command, or null for a group that is not an area group (a whole project, a script). */
export function filterOf(command) {
    const project = Object.values(PROJECTS).find((p) => command?.includes(`dotnet test ${p}`));
    const found = [...(command ?? '').matchAll(FILTER)];
    if (!project || !found.length) return null;
    return { project, excluding: Boolean(found[0][1]), patterns: found.map((m) => m[2]) };
}

export function classesIn(filter, classes) {
    const names = [...classes].filter(([, c]) => c.project === filter.project).map(([name]) => name);
    return names.filter((name) => filter.patterns.some((p) => matchesClass(p, name)) !== filter.excluding);
}

/** What each group of the list runs, as far as test classes go: an area group its classes, a whole-project group every class. */
function groupContents(list, classes) {
    const contents = new Map();
    for (const [group, { command }] of Object.entries(list.groups)) {
        const filter = filterOf(command);
        if (filter) contents.set(group, new Set(classesIn(filter, classes)));
        else {
            const project = Object.values(PROJECTS).find((p) => command?.startsWith(`dotnet test ${p}`));
            if (project) contents.set(group, new Set([...classes].filter(([, c]) => c.project === project).map(([name]) => name)));
        }
    }
    return contents;
}

const groupsOfLine = (line) => (lineKind(line) === 'none' ? [] : line[lineKind(line)]);

/** For each source file: the groups its lines run, or null for a file no line names. */
function sourceLines(list, files) {
    const sources = files.filter((f) => f.startsWith(SOURCE_ROOT) && !f.startsWith(SKIPPED_SOURCE) && f.endsWith('.cs'));
    return new Map(sources.map((file) => {
        const resolved = resolveFile(list.rules, file);
        if (resolved.unknown) return [file, null]; // no line to hold to the source: `test-map.mjs check` names the file, and `pick` stops on it
        return [file, { groups: resolved.lines.flatMap(groupsOfLine) }];
    }));
}

/** Shared.Tests references no Dino project and links no Dino file, so a shared class naming a Dino type means its own type of that name. */
export const canCompile = (project, file) => !(project === PROJECTS.shared && file.startsWith('src/Dino/'));

export const identifiers = (code) => new Set(code.match(/\b[A-Za-z_]\w*\b/g) ?? []);

/**
 * Every (b) violation: a class that names a file's type, or the file itself, and is not run by the file's groups.
 * A type counts only where the class can compile it; a file name counts in any project, since a scanner reads the file as text.
 */
function missedClasses(list, files, read, classes) {
    const contents = groupContents(list, classes);
    const names = [...classes].map(([name, c]) => ({ name, project: c.project, used: identifiers(c.code), text: stripComments(c.raw) }));
    const missed = [];
    for (const [file, line] of sourceLines(list, files)) {
        if (!line || line.groups.some((g) => OWN_GROUPS.includes(g))) continue; // the program names the classes of such a file: dino-own-tests.test.mjs holds it to the rule
        const types = declaredTypes(stripProse(read(file)));
        const base = posix.basename(file);
        const fileName = new RegExp(`\\b${base.replace(/\./g, '\\.')}`);
        for (const { name, project, used, text } of names) {
            const type = canCompile(project, file) ? types.find((t) => used.has(t)) : undefined;
            const named = type ?? (fileName.test(text) ? base : null);
            if (named && !line.groups.some((g) => contents.get(g)?.has(name))) missed.push({ file, name, named, groups: line.groups });
        }
    }
    return missed;
}

/** Every (c) violation: a Dino test class that reads source as text and is not in the scanner group, in a list that has one. */
function unscanned(list, classes, table) {
    const filter = filterOf(list.groups[SCANNER_GROUP]?.command);
    if (!filter) return [];
    const held = new Set(classesIn(filter, classes));
    return [...classes]
        .filter(([name, c]) => c.project === COVERED_PROJECT && name.endsWith('Tests') && !held.has(name) && !(name in table) && READS_SOURCE.test(stripComments(c.raw)))
        .map(([name]) => name);
}

/** Every (d) violation: ship-targets.mjs refuses such a group in CI, so it must fail the pull request that writes it, not a later one that picks it. */
const chainedGroups = (list) => Object.entries(list.groups)
    .filter(([, g]) => g.command?.startsWith('dotnet test ') && CHAINS_COMMANDS.test(g.command))
    .map(([group]) => `group ${group}: the command must be one \`dotnet test\`, with nothing chained after it (CI adds the build configuration at its end)`);

/** Every SCANNER_READS entry (dino-own-tests.mjs) must name a test class, and a class on it must not also be in the scanner group (it would run on every line). */
function scannerTableProblems(list, classes, table) {
    const filter = filterOf(list.groups[SCANNER_GROUP]?.command);
    const held = new Set(filter ? classesIn(filter, classes) : []);
    return Object.keys(table).flatMap((name) => {
        if (!classes.has(name)) return [`SCANNER_READS names ${name}, which is no test class`];
        return held.has(name) ? [`${name} is in SCANNER_READS and in ${SCANNER_GROUP}: it would run on every line`] : [];
    });
}

export function areaProblems(list, files, read, table = SCANNER_READS) {
    const classes = new Map(Object.values(PROJECTS).flatMap((p) => [...testClasses(files, read, p)]));
    const filters = Object.entries(list.groups).map(([group, g]) => [group, filterOf(g.command)]).filter(([, f]) => f);
    const stale = filters.flatMap(([group, f]) => f.patterns
        .filter((p) => ![...classes].some(([name, c]) => c.project === f.project && matchesClass(p, name)))
        .map((p) => `group ${group}: the filter ${p} matches no test class`));
    const glued = Object.entries(list.groups).flatMap(([group, g]) => (g.command?.match(GLUED_FILTER) ?? [])
        .map((found) => `group ${group}: ${found} is glued to the next argument`));
    // Slice 743: a class is picked by something when some group runs it (a whole project, a class filter or the rest a `--filter-not-class` group leaves),
    // or when dino-own-tests.mjs can pick it by what it names (SCANNER_READS names its readers).
    const covered = new Set([...groupContents(list, classes).values()].flatMap((names) => [...names]));
    const ungrouped = [...classes].filter(([name, c]) => c.project === COVERED_PROJECT && !covered.has(name)).map(([name]) => `${name} is run by no group`);
    const tableProblems = scannerTableProblems(list, classes, table);
    const missed = missedClasses(list, files, read, classes)
        .map((m) => `${m.name} names ${m.named} of ${m.file}, but its line (${m.groups.join(', ') || 'no tests'}) does not run that class`);
    const readers = unscanned(list, classes, table).map((name) => `${name} reads source files, but is not in ${SCANNER_GROUP}`);
    return [...chainedGroups(list), ...glued, ...stale, ...ungrouped, ...tableProblems, ...missed, ...readers];
}

/** The class lists --write adds: each missed class goes to the first area group of the file's line that filters its project. */
export function additions(list, files, read, table = SCANNER_READS) {
    const classes = new Map(Object.values(PROJECTS).flatMap((p) => [...testClasses(files, read, p)]));
    const added = new Map();
    for (const { name, groups } of missedClasses(list, files, read, classes)) {
        const target = groups.filter((g) => {
            const filter = filterOf(list.groups[g]?.command);
            return filter && !filter.excluding && filter.project === classes.get(name).project;
        }).at(0);
        const already = groups.some((g) => added.get(g)?.has(name));
        if (target && !already) added.set(target, (added.get(target) ?? new Set()).add(name));
    }
    const readers = unscanned(list, classes, table);
    if (readers.length) added.set(SCANNER_GROUP, new Set([...(added.get(SCANNER_GROUP) ?? []), ...readers]));
    return added;
}

function write(path, list, files, read, table) {
    let text = readFileSync(path, 'utf8');
    for (const [group, names] of additions(list, files, read, table)) {
        const before = list.groups[group].command;
        const after = before + [...names].sort().map((n) => ` --filter-class "${n}"`).join('');
        text = text.replace(JSON.stringify(before), () => JSON.stringify(after));
        console.log(`added to ${group}: ${[...names].sort().join(', ')}`);
    }
    writeFileSync(path, text);
}

function report(list, files, read) {
    const classes = new Map(Object.values(PROJECTS).flatMap((p) => [...testClasses(files, read, p)]));
    const lines = sourceLines(list, files);
    for (const [group, { command }] of Object.entries(list.groups)) {
        const filter = filterOf(command);
        if (!filter) continue;
        const sources = [...lines].filter(([, line]) => line?.groups.includes(group)).map(([file]) => file);
        const names = classesIn(filter, classes).map((n) => n.slice(n.lastIndexOf('.') + 1));
        console.log(`${group}: ${sources.length} source files, ${names.length} test classes\n  files: ${sources.join(', ')}\n  classes: ${names.join(', ')}`);
    }
}

/** The files as the next commit would hold them: tracked or new (not ignored), without the ones deleted on disk, so a class is checked before it is committed. */
export function workingFiles(root) {
    const args = ['-C', root, 'ls-files', '-z', '--cached', '--others', '--exclude-standard'];
    const names = execFileSync('git', args, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split('\0').filter(Boolean);
    return [...new Set(names)].filter((file) => existsSync(resolve(root, file)));
}

export function main(argv, root = resolve(fileURLToPath(new URL('../..', import.meta.url))), table = SCANNER_READS) {
    const path = resolve(root, LIST_PATH);
    const files = workingFiles(root);
    const cache = new Map();
    const read = (file) => cache.get(file) ?? cache.set(file, readFileSync(resolve(root, file), 'utf8')).get(file);
    if (argv.includes('--write')) write(path, readList(path), files, read, table);
    const list = readList(path);
    if (argv.includes('--report')) report(list, files, read);
    const problems = areaProblems(list, files, read, table);
    for (const p of problems) console.log(p);
    if (problems.length) console.log(`${problems.length} problem(s) in ${LIST_PATH}`);
    return problems.length ? 1 : 0;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
