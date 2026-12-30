import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { additions as addedTo, areaProblems as problemsOf, classesIn, declaredTypes, filterOf, main, matchesClass, stripProse, testClasses, workingFiles, PROJECTS } from './test-map-areas.mjs';
import { SCANNER_READS } from './dino-own-tests.mjs';
import { hashesFor, LIST_PATH, readList, resolveFile } from './test-map.mjs';

/** The made-up lists here hold no SCANNER_READS entry: the real table names classes of the real project. */
const areaProblems = (l, f, r, table = {}) => problemsOf(l, f, r, table);
const additions = (l, f, r, table = {}) => addedTo(l, f, r, table);

const ROOT = resolve(fileURLToPath(new URL('../..', import.meta.url)));
const DINO = PROJECTS.dino;
const SHARED = PROJECTS.shared;
const run = (project, ...names) => `dotnet test ${project}X.csproj ${names.map((n) => `--filter-class "${n}"`).join(' ')}`;
const testFile = (name, body, namespace = 'DinoReader.Tests') => `namespace ${namespace};\n\npublic class ${name}\n{\n    [Fact]\n    public void Works() { ${body} }\n}\n`;
/** A `dotnet test` of a project with no class filter, whatever other arguments follow. */
const isWholeProject = (command) => /dotnet test\s+\S+\.csproj(?!.*--filter)/.test(command ?? '');
const source = (type) => `namespace DinoReader.Core;\n\npublic static class ${type}\n{\n}\n`;

/** A tiny repo: one store source file, one other source file, and the Dino test classes. */
function repo(classes, extra = {}) {
    const files = {
        'src/Dino/DinoReader.Core/StoreThing.cs': source('StoreThing'),
        'src/Dino/DinoReader.Core/Other.cs': source('Other'),
        ...Object.fromEntries(Object.entries(classes).map(([name, body]) => [`${DINO}${name}.cs`, testFile(name, body)])),
        ...extra,
    };
    return { files: Object.keys(files), read: (f) => files[f] };
}

const list = (lines, groups) => ({
    groups: Object.fromEntries(Object.entries(groups).map(([g, command]) => [g, { command }])),
    rules: [{ path: 'src/**', run: ['all'] }, ...lines],
});
const groups = (areaNames) => ({ all: `dotnet test ${DINO}X.csproj`, 'dino-store': run(DINO, ...areaNames) });
/** Only the area group: with no whole-project group beside it, a class the filters leave out is run by nothing. */
const narrow = (names) => ({ 'dino-store': run(DINO, ...names) });
const storeLine = { path: 'src/Dino/**/Store*.cs', run: ['dino-store'] };

test('a finished list has no problems', () => {
    const { files, read } = repo({ StoreTests: 'StoreThing.Go();' });
    assert.deepEqual(areaProblems(list([storeLine], groups(['DinoReader.Tests.Store*'])), files, read), []);
});

test('a test class in no area group is named', () => {
    const { files, read } = repo({ StoreTests: '', LonelyTests: '' });
    const problems = areaProblems(list([storeLine], narrow(['DinoReader.Tests.Store*'])), files, read);
    assert.deepEqual(problems, ['DinoReader.Tests.LonelyTests is run by no group']);
});

test('a class that names a type of a file whose line does not run it is named', () => {
    const { files, read } = repo({ StoreTests: '', ShelfTests: 'StoreThing.Go();' });
    const two = { ...groups(['DinoReader.Tests.Store*']), 'dino-shelf': run(DINO, 'DinoReader.Tests.Shelf*') };
    const problems = areaProblems(list([storeLine], two), files, read);
    assert.equal(problems.length, 1);
    assert.match(problems[0], /ShelfTests names StoreThing of src\/Dino\/DinoReader\.Core\/StoreThing\.cs/);
    assert.deepEqual([...additions(list([storeLine], two), files, read).get('dino-store')], ['DinoReader.Tests.ShelfTests']);
});

test('a name in a comment or a string is not a use of the type', () => {
    const { files, read } = repo({ StoreTests: '', ShelfTests: '// StoreThing\n var s = "StoreThing";' });
    const two = { ...groups(['DinoReader.Tests.Store*']), 'dino-shelf': run(DINO, 'DinoReader.Tests.Shelf*') };
    assert.deepEqual(areaProblems(list([storeLine], two), files, read), []);
});

test('a class that only names the file counts too, on a replace line and on a folder line', () => {
    const { files, read } = repo({ StoreTests: '', PathTests: 'Read("StoreThing.cs");' });
    const two = { ...groups(['DinoReader.Tests.Store*']), 'dino-path': run(DINO, 'DinoReader.Tests.PathTests') };
    const replace = { path: 'src/Dino/DinoReader.Core/StoreThing.cs', only: ['dino-store'], why: 'x' };
    for (const line of [replace, storeLine]) {
        assert.match(areaProblems(list([line], two), files, read)[0], /PathTests names StoreThing\.cs/);
    }
});

test('a file name in a comment is not a read of the file', () => {
    const { files, read } = repo({ StoreTests: '', PathTests: '// see StoreThing.cs' });
    const two = { ...groups(['DinoReader.Tests.Store*']), 'dino-path': run(DINO, 'DinoReader.Tests.PathTests') };
    assert.deepEqual(areaProblems(list([storeLine], two), files, read), []);
});

test('a shared class that names a Dino file is missed when the line does not run it', () => {
    const shared = { [`${SHARED}ATests.cs`]: testFile('ATests', 'Read("StoreThing.cs");', 'ReadTheStupidText.Tests') };
    const { files, read } = repo({ StoreTests: '' }, shared);
    const problems = areaProblems(list([storeLine], groups(['DinoReader.Tests.Store*'])), files, read);
    assert.equal(problems.length, 1);
    assert.match(problems[0], /ATests names StoreThing\.cs/);
});

test('a class that reads source files, directly or through ReadingSources, must be a scanner', () => {
    const classes = { StoreTests: '', PathTests: 'Read("src", "x");', PageTests: 'ReadingSources.Page();', ScanTests: '' };
    const { files, read } = repo(classes);
    const wanted = list([storeLine], {
        ...groups(['DinoReader.Tests.Store*', 'DinoReader.Tests.P*']),
        'dino-scanners': run(DINO, 'DinoReader.Tests.ScanTests'),
    });
    assert.deepEqual(areaProblems(wanted, files, read).map((p) => p.split(' ')[0]).sort(),
        ['DinoReader.Tests.PageTests', 'DinoReader.Tests.PathTests']);
    assert.equal(additions(wanted, files, read).get('dino-scanners').size, 2);
});

test('the code in an interpolation hole stays, the text around it goes', () => {
    const code = stripProse('var a = $$"""{ "Gone": "{{Kept.One}}" }"""; var b = $"Lost {Kept.Two(\'x\')} {{Braced}}"; var c = @$"{Kept.Three}";');
    for (const name of ['One', 'Two', 'Three']) assert.ok(code.includes(`Kept.${name}`), name);
    for (const name of ['Gone', 'Lost', 'Braced']) assert.ok(!code.includes(name), name);
});

test('a type after a nested string literal in an interpolation hole stays (Slice 719)', () => {
    const code = stripProse('var a = $"Lost {string.Join(", ", Kept.One)} Gone {Kept.Two("}")}"; var b = $$"""Lost {{string.Join("; ", Kept.Three)}}"""; Kept.Four();');
    for (const name of ['One', 'Two', 'Three', 'Four']) assert.ok(code.includes(`Kept.${name}`), `${name}: ${code}`);
    for (const name of ['Lost', 'Gone', '"']) assert.ok(!code.includes(name), `${name}: ${code}`);
});

test('a shared class cannot compile a Dino file, so it is never missed there', () => {
    const shared = { [`${SHARED}ATests.cs`]: testFile('ATests', 'StoreThing.Go();', 'ReadTheStupidText.Tests') };
    const { files, read } = repo({ StoreTests: '' }, shared);
    assert.deepEqual(areaProblems(list([storeLine], groups(['DinoReader.Tests.Store*'])), files, read), []);
});

test('a filter that matches no test class is named', () => {
    const { files, read } = repo({ StoreTests: '' });
    const problems = areaProblems(list([storeLine], groups(['DinoReader.Tests.Store*', 'DinoReader.Tests.Gone*'])), files, read);
    assert.deepEqual(problems, ['group dino-store: the filter DinoReader.Tests.Gone* matches no test class']);
});

test('a quoted filter value glued to the next argument is named', () => {
    const { files, read } = repo({ StoreTests: '', ShelfTests: '' });
    const command = run(DINO, 'DinoReader.Tests.Store*', 'DinoReader.Tests.Shelf*').replace('" --filter', '"--filter');
    const problems = areaProblems(list([storeLine], { all: `dotnet test ${DINO}X.csproj`, 'dino-store': command }), files, read);
    assert.deepEqual(problems, ['group dino-store: --filter-class "DinoReader.Tests.Store*" is glued to the next argument']);
});

test('a dotnet test group that chains a second command is named on the pull request that writes it (Slice 719)', () => {
    const { files, read } = repo({ StoreTests: '' });
    for (const chain of ['&& node x.mjs', '|| exit 0', '; node x.mjs']) {
        const command = `${run(DINO, 'DinoReader.Tests.Store*')} ${chain}`;
        const problems = areaProblems(list([storeLine], { all: `dotnet test ${DINO}X.csproj`, 'dino-store': command }), files, read);
        assert.deepEqual(problems, ['group dino-store: the command must be one `dotnet test`, with nothing chained after it (CI adds the build configuration at its end)']);
    }
});

test('a whole-project command is seen with other arguments after the project, a filtered one is not (Slice 719)', () => {
    for (const rest of ['', ' ', ' --configuration Release', ' --no-build']) assert.ok(isWholeProject(`dotnet test ${DINO}X.csproj${rest}`), rest);
    for (const command of [run(DINO, 'N.A'), `dotnet test ${DINO}X.csproj --no-build --filter-not-class "N.A"`, 'node --test "a/*.mjs"', undefined]) assert.ok(!isWholeProject(command), command);
});

test('filters are read from the command, and leaving classes out inverts them', () => {
    assert.equal(filterOf(`dotnet test ${DINO}X.csproj`), null);
    assert.equal(filterOf('node --test "a/*.mjs"'), null);
    const out = filterOf(`dotnet test ${SHARED}X.csproj --filter-not-class "N.A"`);
    assert.deepEqual(out, { project: SHARED, excluding: true, patterns: ['N.A'] });
    const classes = new Map([['N.A', { project: SHARED }], ['N.B', { project: SHARED }]]);
    assert.deepEqual(classesIn(out, classes), ['N.B']);
    assert.ok(matchesClass('*Usage*', 'N.StoreUsageTests'));
    assert.ok(!matchesClass('N.Store*', 'N.UsageTests'));
});

test('only top-level types count, and only classes with tests', () => {
    assert.deepEqual(declaredTypes(stripProse('namespace A;\npublic record Outer\n{\n    public class Inner;\n}\n')), ['Outer']);
    const { files, read } = repo({ StoreTests: '' }, { [`${DINO}Helper.cs`]: 'namespace DinoReader.Tests;\nclass Helper { }\n' });
    assert.deepEqual([...testClasses(files, read, DINO).keys()], ['DinoReader.Tests.StoreTests']);
});

/** Runs the script on a real git folder and returns its exit code and what it printed. */
function runMain(t, root, argv = []) {
    const printed = [];
    const log = t.mock.method(console, 'log', (line) => printed.push(line));
    const code = main(argv, root, {});
    log.mock.restore();
    return { code, text: printed.join('\n') };
}

test('a new test class is seen before it is added to git, an ignored file is not, and a deleted one does not stop the check (ClaudeSkills Slice 590)', (t) => {
    const root = mkdtempSync(join(tmpdir(), 'test-map-areas-'));
    t.after(() => rmSync(root, { recursive: true, force: true }));
    const put = (file, text) => { mkdirSync(dirname(join(root, file)), { recursive: true }); writeFileSync(join(root, file), text); };
    put(LIST_PATH, JSON.stringify(list([storeLine], narrow(['DinoReader.Tests.Store*']))));
    put('.gitignore', 'obj/\n');
    put(`${DINO}StoreTests.cs`, testFile('StoreTests', ''));
    put(`${DINO}StoreOldTests.cs`, testFile('StoreOldTests', ''));
    execFileSync('git', ['init', '-q', root]);
    execFileSync('git', ['-C', root, 'add', '.'], { stdio: 'ignore' });
    put(`${DINO}obj/IgnoredTests.cs`, testFile('IgnoredTests', ''));
    assert.equal(runMain(t, root).code, 0);
    put(`${DINO}LonelyTests.cs`, testFile('LonelyTests', ''));
    rmSync(join(root, `${DINO}StoreOldTests.cs`));
    const { code, text } = runMain(t, root);
    assert.equal(code, 1);
    assert.match(text, /DinoReader\.Tests\.LonelyTests is run by no group\n1 problem\(s\)/);
    assert.equal(text, `DinoReader.Tests.LonelyTests is run by no group\n1 problem(s) in ${LIST_PATH}`);
    const listed = runMain(t, root, ['--report']);
    assert.equal(listed.code, 1);
    assert.match(listed.text, /^dino-store: \d+ source files, \d+ test classes\n {2}files: .*\n {2}classes: StoreTests\n/);
    assert.ok(listed.text.endsWith(text));
});

const realList = () => readList(resolve(ROOT, LIST_PATH));

test('the real list: every Dino test class is in a group and no line skips a class that names its file', () => {
    const read = (file) => readFileSync(resolve(ROOT, file), 'utf8');
    assert.deepEqual(areaProblems(realList(), workingFiles(ROOT), read, SCANNER_READS), []);
});

test('the real list: a Dino file runs dino-own, and a registration or startup file only that with the shared guards (Slice 743)', () => {
    const { rules } = realList();
    for (const file of ['src/Dino/DinoReader.App/Registration/PurchasesRegistration.cs', 'src/Dino/DinoReader.App/MauiProgram.cs']) {
        assert.deepEqual(resolveFile(rules, file).lines.flatMap((l) => l.only ?? l.run), ['dino-own', 'shared-guards', 'shared-own'], file);
    }
    const store = resolveFile(rules, 'src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs');
    assert.deepEqual(store.lines.flatMap((l) => l.run), ['dino-own', 'shared-guards', 'shared-own', 'shared-windows-tests']);
    assert.deepEqual(resolveFile(rules, 'src/Dino/DinoReader.Core/X.cs').lines.flatMap((l) => l.run), ['dino-own', 'shared-guards', 'shared-own', 'shared-windows-tests']);
});

test('a line that runs dino-own is not held to a class list: the program names the classes (Slice 743)', () => {
    const { files, read } = repo({ StoreTests: '', ShelfTests: 'StoreThing.Go();' });
    const own = { path: 'src/Dino/**', run: ['dino-own'] };
    const two = { ...groups(['DinoReader.Tests.Store*']), 'dino-own': { command: 'node x.mjs {changed}' } };
    two['dino-own'] = 'node x.mjs {changed}';
    assert.deepEqual(areaProblems(list([own], two), files, read).filter((p) => /names/.test(p)), []);
    assert.equal(areaProblems(list([storeLine], groups(['DinoReader.Tests.Store*'])), files, read).filter((p) => /names/.test(p)).length, 1);
});

test('a class that reads only some files is on the table, not in the scanner group, and may be left out of it (Slice 743)', () => {
    const { files, read } = repo({ StoreTests: '', PathTests: 'Read("src", "x");', ScanTests: 'Read("src", "y");' });
    const wanted = list([storeLine], { ...groups(['DinoReader.Tests.Store*', 'DinoReader.Tests.P*']), 'dino-scanners': run(DINO, 'DinoReader.Tests.ScanTests') });
    assert.deepEqual(areaProblems(wanted, files, read, { 'DinoReader.Tests.PathTests': ['src/Dino/DinoReader.Core/StoreThing.cs'] }), []);
    assert.deepEqual(areaProblems(wanted, files, read).map((p) => p.split(' ')[0]), ['DinoReader.Tests.PathTests']);
});

test('a table entry for a class that does not exist, or that also sits in the scanner group, is named (Slice 743)', () => {
    const { files, read } = repo({ StoreTests: '', ScanTests: 'Read("src", "y");' });
    const wanted = list([storeLine], { ...groups(['DinoReader.Tests.Store*', 'DinoReader.Tests.Scan*']), 'dino-scanners': run(DINO, 'DinoReader.Tests.ScanTests') });
    const problems = areaProblems(wanted, files, read, { 'DinoReader.Tests.GoneTests': [], 'DinoReader.Tests.ScanTests': [] });
    assert.deepEqual(problems, [
        'SCANNER_READS names DinoReader.Tests.GoneTests, which is no test class',
        'DinoReader.Tests.ScanTests is in SCANNER_READS and in dino-scanners: it would run on every line',
    ]);
});

test('the real table names real classes, none of them in the scanner group, and each reads only the files it lists (Slice 743)', () => {
    const read = (file) => readFileSync(resolve(ROOT, file), 'utf8');
    const classes = testClasses(workingFiles(ROOT), read, DINO);
    const held = new Set(classesIn(filterOf(realList().groups['dino-scanners'].command), classes));
    for (const name of Object.keys(SCANNER_READS)) {
        assert.ok(classes.has(name), name);
        assert.ok(!held.has(name), name);
    }
});

test('the real list: every line that runs the Dino scanners runs the Shared source guards', () => {
    const { rules, groups: named } = realList();
    const scanned = rules.map((r) => r.only ?? r.run ?? []).filter((names) => names.includes('dino-scanners'));
    assert.ok(scanned.length);
    for (const names of scanned) assert.ok(names.includes('shared-guards'), names.join());
    for (const guard of ['FallbackGuardTests', 'AsyncGuardTests', 'Crashes.UncleanFollowUpTests']) {
        assert.ok(filterOf(named['shared-guards'].command).patterns.includes(`ReadTheStupidText.Tests.${guard}`), guard);
    }
});

test('the real list: a change in an area file makes a whole-project pass out of date', () => {
    const file = 'src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs';
    const whole = ['dino-tests-1', 'dino-tests-2', 'dino-tests-3', 'shared-tests', 'shared-dino', 'shared-guards', 'dino-scanners'].map((group) => ({ group }));
    const hashes = (sha) => hashesFor(realList(), whole, new Map([[file, sha]]));
    for (const { group } of whole) assert.notEqual(hashes('1').get(group), hashes('2').get(group), group);
});

test('the area check runs on every pull request', () => {
    const gate = readFileSync(resolve(ROOT, '.github/workflows/pr-gate.yml'), 'utf8');
    const job = gate.slice(gate.indexOf('\n  test-map-check:'), gate.indexOf('\n  all-checks:'));
    assert.match(job, /run: node \.github\/scripts\/test-map-areas\.mjs\r?\n/);
});

test('the real list: no command is too long for the Windows shell', () => {
    for (const [group, { command }] of Object.entries(realList().groups)) assert.ok((command ?? '').length < 8000, group);
});

test('the real list: no line for a file under .github/ names a whole test project', () => {
    const { rules, groups: named } = realList();
    const whole = (group) => isWholeProject(named[group]?.command);
    const bad = [];
    for (const rule of rules.filter((r) => r.path.startsWith('.github/') && r.path !== '.github/**')) {
        for (const group of [...(rule.run ?? []), ...(rule.only ?? []), ...(rule.add ?? [])]) if (whole(group)) bad.push(`${rule.path} -> ${group}`);
    }
    assert.deepEqual(bad, []);
});

test('the real list: dino-no-test-books holds only NoBundledBooksTests, and every workflow line that picks a Dino group runs it (Slice 707 C review)', () => {
    const { rules, groups: named } = realList();
    assert.match(named['dino-no-test-books']?.command ?? '', /^dotnet test \S+\.csproj --filter-class "DinoReader\.Tests\.NoBundledBooksTests"$/);
    for (const rule of rules.filter((r) => r.path.startsWith('.github/workflows/'))) {
        const runs = [...(rule.run ?? []), ...(rule.only ?? [])];
        if (!['.github/workflows/tools-selftests.yml', '.github/workflows/packs.yml'].includes(rule.path) && runs.includes('scripts-node')) assert.ok(runs.includes('dino-no-test-books'), rule.path);
    }
});

// Slice 718: `dino-tests` became three groups (each under the 600 s cap of one group); together they must run exactly what the one group ran.
test('the real list: dino-tests-1, -2 and -3 run every Dino test class exactly once, a class added later included', () => {
    const read = (file) => readFileSync(resolve(ROOT, file), 'utf8');
    const classes = testClasses(workingFiles(ROOT), read, DINO);
    const added = new Map([...classes, ['DinoReader.Tests.AClassAddedLaterTests', { project: DINO }], ['DinoReader.Tests.ZetaTests', { project: DINO }], ['Other.Namespace.QTests', { project: DINO }]]);
    const { groups } = realList();
    const names = ['dino-tests-1', 'dino-tests-2', 'dino-tests-3'];
    for (const name of names) assert.equal(filterOf(groups[name].command)?.project, DINO, name);
    const runs = new Map([...added.keys()].map((cls) => [cls, names.filter((name) => classesIn(filterOf(groups[name].command), added).includes(cls))]));
    const wrong = [...runs].filter(([, ran]) => ran.length !== 1).map(([cls, ran]) => `${cls}: ${ran.join(',') || 'no group'}`);
    assert.deepEqual(wrong, []);
    assert.deepEqual(runs.get('DinoReader.Tests.ZetaTests'), ['dino-tests-3']);
    assert.deepEqual(runs.get('Other.Namespace.QTests'), ['dino-tests-3']);
    assert.ok(classes.size > 100);
});

test('the real list: the three whole-project groups name the job that runs the whole Dino project, and no line still names dino-tests', () => {
    const { groups, rules } = realList();
    for (const name of ['dino-tests-1', 'dino-tests-2', 'dino-tests-3']) assert.deepEqual(groups[name].github, { workflow: '.github/workflows/dinoreader.yml', job: 'suite' });
    assert.equal(groups['dino-tests'], undefined);
    assert.deepEqual(rules.filter((rule) => [...(rule.run ?? []), ...(rule.only ?? []), ...(rule.add ?? [])].includes('dino-tests')), []);
});
