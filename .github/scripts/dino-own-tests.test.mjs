import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { declarations, inheritors, main, ownTests, testCommand } from './dino-own-tests.mjs';

const CORE = 'src/Dino/DinoReader.Core/';
const TESTS = 'tests/Dino/DinoReader.Tests/';
const SHARED = 'tests/Shared/Shared.Tests/';
const src = (body) => `namespace DinoReader.Core;\n\n${body}\n`;
const testClass = (name, body, namespace = 'DinoReader.Tests') => `namespace ${namespace};\n\npublic class ${name}\n{\n    [Fact]\n    public void Works() { ${body} }\n}\n`;

/** In-memory repo: `sources` maps a source file to its text, `tests` maps a Dino test class to its body. */
function repo(sources, tests, shared = {}) {
    const files = {
        ...Object.fromEntries(Object.entries(sources).map(([f, text]) => [`${CORE}${f}`, src(text)])),
        ...Object.fromEntries(Object.entries(tests).map(([name, body]) => [`${TESTS}${name}.cs`, testClass(name, body)])),
        ...Object.fromEntries(Object.entries(shared).map(([name, body]) => [`${SHARED}${name}.cs`, testClass(name, body, 'ReadTheStupidText.Tests')])),
    };
    return { files: Object.keys(files), read: (f) => files[f] };
}
const pick = (changed, r, readOld) => ownTests({ changed: changed.map((f) => `${CORE}${f}`), files: r.files, read: r.read, readOld });
const dino = (result) => result.dino.map((n) => n.replace('DinoReader.Tests.', ''));

test('a changed file runs the tests that name its type, and not the tests of a file that uses it', () => {
    const r = repo(
        { 'Used.cs': 'public static class Used { }', 'User.cs': 'public static class User { public static void Go() => Used.Go(); }' },
        { UsedTests: 'Used.Go();', UserTests: 'User.Go();', OtherTests: '' },
    );
    assert.deepEqual(dino(pick(['Used.cs'], r)), ['UsedTests']);
    assert.deepEqual(dino(pick(['User.cs'], r)), ['UserTests']);
});

test('a name in a comment or a string is not a use of the type, a file name in a string is a read of the file', () => {
    const r = repo({ 'Used.cs': 'public static class Used { }' }, { CommentTests: '// Used\n var s = "Used";', PathTests: 'Read("Used.cs");', CommentPathTests: '// Used.cs' });
    assert.deepEqual(dino(pick(['Used.cs'], r)), ['PathTests']);
});

test('a base class also runs the tests of a subclass and of a subclass of that', () => {
    const r = repo(
        { 'Base.cs': 'public abstract class Base { }', 'Mid.cs': 'public class Mid : Base { }', 'Leaf.cs': 'public sealed class Leaf : Mid, IDisposable { }', 'Lone.cs': 'public class Lone { }' },
        { BaseTests: 'Base.X();', MidTests: 'new Mid();', LeafTests: 'new Leaf();', LoneTests: 'new Lone();' },
    );
    assert.deepEqual(dino(pick(['Base.cs'], r)), ['BaseTests', 'LeafTests', 'MidTests']);
    assert.deepEqual(dino(pick(['Mid.cs'], r)), ['LeafTests', 'MidTests']);
    assert.deepEqual(dino(pick(['Leaf.cs'], r)), ['LeafTests']);
});

test('a generic base, a record with a primary constructor and a base with arguments are followed', () => {
    const r = repo(
        { 'Base.cs': 'public abstract class Base<T> { }', 'A.cs': 'public record A(int X) : Base<int>;', 'B.cs': 'public class B(string s) : A(1) { }' },
        { ATests: 'new A(1);', BTests: 'new B("");' },
    );
    assert.deepEqual(dino(pick(['Base.cs'], r)), ['ATests', 'BTests']);
});

test('a base class declared in the same file as a subclass still brings the subclass tests', () => {
    const r = repo({ 'Pages.cs': 'public abstract class SubPage { }\npublic class AboutPage : SubPage { }' }, { AboutTests: 'new AboutPage();' });
    assert.deepEqual(dino(pick(['Pages.cs'], r)), ['AboutTests']);
});

test('a subclass in another project folder (src/Shared) counts', () => {
    const r = repo({ 'Base.cs': 'public abstract class Base { }' }, { SharedKidTests: 'new SharedKid();' });
    r.files.push('src/Shared/Sirous.Reading.Application/SharedKid.cs');
    const read = r.read;
    r.read = (f) => (f === 'src/Shared/Sirous.Reading.Application/SharedKid.cs' ? 'namespace X;\npublic class SharedKid : Base { }\n' : read(f));
    assert.deepEqual(dino(pick(['Base.cs'], r)), ['SharedKidTests']);
});

test('a partial class has the same own tests in each of its files', () => {
    const r = repo(
        { 'Page.cs': 'public partial class Page { }', 'Page.Parts.cs': 'public partial class Page { void M() { } }' },
        { PageTests: 'new Page();', OtherTests: '' },
    );
    assert.deepEqual(dino(pick(['Page.cs'], r)), ['PageTests']);
    assert.deepEqual(dino(pick(['Page.Parts.cs'], r)), ['PageTests']);
});

test('an interface without a method body runs no implementer tests, one with a body does', () => {
    const files = {
        'IPlain.cs': 'public interface IPlain { void Go(); int Size { get; set; } }',
        'IBody.cs': 'public interface IBody { void Go(); void Stop() { Cleanup(); } }',
        'IExpr.cs': 'public interface IExpr { int Size => 3; }',
        'Impl.cs': 'public class Impl : IPlain, IBody, IExpr { }',
    };
    const r = repo(files, { ImplTests: 'new Impl();', PlainTests: 'IPlain p;' });
    assert.deepEqual(dino(pick(['IPlain.cs'], r)), ['PlainTests']);
    assert.deepEqual(dino(pick(['IBody.cs'], r)), ['ImplTests']);
    assert.deepEqual(dino(pick(['IExpr.cs'], r)), ['ImplTests']);
    const [plain, body] = ['IPlain', 'IBody'].map((n) => declarations(files[`${n}.cs`])[0]);
    assert.deepEqual([plain.hasBody, body.hasBody], [false, true]);
});

test('an interface body inherited by another interface reaches the types that implement the child', () => {
    const r = repo(
        { 'IBase.cs': 'public interface IBase { void Stop() { } }', 'IChild.cs': 'public interface IChild : IBase { }', 'Impl.cs': 'public class Impl : IChild { }' },
        { ImplTests: 'new Impl();' },
    );
    assert.deepEqual(dino(pick(['IBase.cs'], r)), ['ImplTests']);
});

test('a deleted file is read from the merge base, and a rename is a delete plus an add', () => {
    const r = repo({ 'Kept.cs': 'public class Kept { }', 'Renamed.cs': 'public class Moved { }' }, { GoneTests: 'Gone.Go();', MovedTests: 'new Moved();', KeptTests: 'new Kept();' });
    const old = { [`${CORE}Gone.cs`]: src('public class Gone { }'), [`${CORE}Old.cs`]: src('public class Moved { }') };
    const readOld = (f) => old[f] ?? null;
    assert.deepEqual(dino(pick(['Gone.cs'], r, readOld)), ['GoneTests']);
    assert.deepEqual(dino(pick(['Old.cs', 'Renamed.cs'], r, readOld)), ['MovedTests']);
    const unreadable = pick(['Nowhere.cs'], r, () => null);
    assert.deepEqual(unreadable.dino, []);
    assert.deepEqual(unreadable.noOwn, [`${CORE}Nowhere.cs`], 'a file nobody can read is named, not dropped');
    assert.match(unreadable.reasons.get(`${CORE}Nowhere.cs`), /unreadable/);
});

test('a file with no test of its own is named, and picks nothing', () => {
    const r = repo({ 'Quiet.cs': 'public class Quiet { }', 'Loud.cs': 'public class Loud { }' }, { LoudTests: 'new Loud();' });
    const result = pick(['Quiet.cs', 'Loud.cs'], r);
    assert.deepEqual(result.noOwn, [`${CORE}Quiet.cs`]);
    assert.deepEqual(dino(result), ['LoudTests']);
    assert.deepEqual(pick(['Quiet.cs'], r).dino, []);
});

test('a base class with no test of its own is named even when a subclass has tests', () => {
    const r = repo({ 'Base.cs': 'public abstract class Base { }', 'Kid.cs': 'public class Kid : Base { }' }, { KidTests: 'new Kid();' });
    const result = pick(['Base.cs'], r);
    assert.deepEqual(result.noOwn, [`${CORE}Base.cs`]);
    assert.deepEqual(dino(result), ['KidTests']);
});

test('a shared class that reads the file by name is picked for the shared project, one that names its type is not (it cannot compile it)', () => {
    const r = repo({ 'Used.cs': 'public static class Used { }' }, { UsedTests: 'Used.Go();' }, { ScanTests: 'Read("Used.cs");', TypeTests: 'Used.Go();' });
    const result = pick(['Used.cs'], r);
    assert.deepEqual(result.shared, ['ReadTheStupidText.Tests.ScanTests']);
    assert.deepEqual(dino(result), ['UsedTests']);
});

test('a changed file outside src/Dino picks nothing here', () => {
    const r = repo({ 'Used.cs': 'public class Used { }' }, { UsedTests: 'new Used();' });
    const result = ownTests({ changed: ['README.md', 'tools/x.cs'], files: r.files, read: r.read });
    assert.deepEqual(result, { dino: [], shared: [], noOwn: [], reasons: new Map() });
});

test('a file that is not C# (xaml, resx) is found by the tests that read it by name and by the scanner table, and is named when no test reads it', () => {
    const r = repo({ 'Used.cs': 'public class Used { }' }, { PageTests: 'Read("Page.xaml");', NoteTests: 'Read("Used.cs");', TableTests: '' });
    const scannerReads = { 'DinoReader.Tests.TableTests': [`${CORE}Strings/Note*.resx`] };
    const call = (file) => ownTests({ changed: [`${CORE}${file}`], files: r.files, read: r.read, scannerReads });
    assert.deepEqual(dino(call('Page.xaml')), ['PageTests']);
    assert.deepEqual(dino(call('Strings/NoteZz.resx')), ['TableTests']);
    const quiet = call('Quiet.resx');
    assert.deepEqual([quiet.dino, quiet.noOwn], [[], [`${CORE}Quiet.resx`]]);
});

test('inheritors ignores a type that only has the same name as a root', () => {
    const parts = new Map([['a.cs', [{ name: 'Base', kind: 'class', bases: [], hasBody: false }, { name: 'Kid', kind: 'class', bases: ['Base'], hasBody: false }]]]);
    assert.deepEqual([...inheritors(['Base'], parts, [{ name: 'Base', kind: 'class', bases: [], hasBody: false }]).types], ['Kid']);
});

test('no class means no dotnet test command, never an empty filter', () => {
    assert.equal(testCommand('dino', []), null);
    assert.equal(testCommand('dino', ['DinoReader.Tests.A'], 'Release'),
        'dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj --filter-class "DinoReader.Tests.A" --configuration Release');
    assert.match(testCommand('shared', ['N.A']), /Shared\.Tests\.csproj --filter-class "N\.A"$/);
});

/** A real git folder, to run the program the way CI and the PC do. */
function gitRepo(t, files) {
    const root = mkdtempSync(join(tmpdir(), 'dino-own-'));
    t.after(() => rmSync(root, { recursive: true, force: true }));
    const put = (file, text) => { mkdirSync(dirname(join(root, file)), { recursive: true }); writeFileSync(join(root, file), text); };
    for (const [file, text] of Object.entries(files)) put(file, text);
    const git = (...args) => execFileSync('git', ['-C', root, '-c', 'user.email=a@b.c', '-c', 'user.name=t', ...args], { stdio: 'ignore' });
    git('init', '-q', '-b', 'main');
    git('add', '.');
    git('commit', '-qm', 'base');
    return { root, put, git };
}

test('--run starts nothing when no class is picked, and the file with no test is named', (t) => {
    const { root } = gitRepo(t, { [`${CORE}Quiet.cs`]: src('public class Quiet { }'), [`${TESTS}OtherTests.cs`]: testClass('OtherTests', '') });
    const out = [];
    const err = [];
    const code = main(['--root', root, '--run', `${CORE}Quiet.cs`], { out: (s) => out.push(s), err: (s) => err.push(s) });
    assert.equal(code, 0);
    assert.match(out.join('\n'), /no test class picked for 1 changed Dino file\(s\), nothing run/);
    assert.ok(err.some((l) => l === `no test of its own: ${CORE}Quiet.cs`));
});

test('without file arguments the files that differ from the base are used, a deleted one from the merge base', (t) => {
    const repoFiles = {
        [`${CORE}Edited.cs`]: src('public class Edited { }'),
        [`${CORE}Gone.cs`]: src('public class Gone { }'),
        [`${TESTS}EditedTests.cs`]: testClass('EditedTests', 'new Edited();'),
        [`${TESTS}GoneTests.cs`]: testClass('GoneTests', 'new Gone();'),
        [`${TESTS}UntouchedTests.cs`]: testClass('UntouchedTests', ''),
    };
    const { root, put, git } = gitRepo(t, repoFiles);
    git('switch', '-q', '-c', 'work');
    put(`${CORE}Edited.cs`, src('public class Edited { /* changed */ }'));
    rmSync(join(root, `${CORE}Gone.cs`));
    git('add', '-A');
    git('commit', '-qm', 'work');
    const out = [];
    const code = main(['--root', root, '--base', 'main'], { out: (s) => out.push(s), err: () => {} });
    assert.equal(code, 0);
    assert.deepEqual(out.sort(), ['DinoReader.Tests.EditedTests', 'DinoReader.Tests.GoneTests']);
});

test('a deleted file given by name is read from the merge base (the PC passes files this way)', (t) => {
    const { root, git } = gitRepo(t, { [`${CORE}Gone.cs`]: src('public class Gone { }'), [`${TESTS}GoneTests.cs`]: testClass('GoneTests', 'new Gone();') });
    git('switch', '-q', '-c', 'work');
    rmSync(join(root, `${CORE}Gone.cs`));
    git('add', '-A');
    git('commit', '-qm', 'delete');
    const out = [];
    main(['--root', root, '--base', 'main', `${CORE}Gone.cs`], { out: (s) => out.push(s), err: () => {} });
    assert.deepEqual(out, ['DinoReader.Tests.GoneTests']);
});

test('a checkout with no merge base is an error, never an empty pick', (t) => {
    const { root } = gitRepo(t, { [`${CORE}A.cs`]: src('public class A { }') });
    assert.throws(() => main(['--root', root, '--base', 'origin/main']));
});

/** The program as a shell starts it, in a repo where origin/main resolves and nothing changed. */
function startProgram(t, args) {
    const { root, git } = gitRepo(t, { [`${CORE}A.cs`]: src('public class A { }') });
    git('update-ref', 'refs/remotes/origin/main', 'HEAD');
    return spawnSync(process.execPath, [fileURLToPath(new URL('./dino-own-tests.mjs', import.meta.url)), '--root', root, '--run', ...args], { encoding: 'utf8' });
}

test('an unfilled {changed}, or neither files nor --base, fails the run and says why', (t) => {
    const refused = [
        [['{changed}'], /\{changed\} was not filled in/],
        [['-encodedCommand', 'YwBoAGEAbgBnAGUAZAA='], /unknown option -encodedCommand/],
        [[], /name the changed files, or --base/],
    ];
    for (const [args, message] of refused) {
        const run = startProgram(t, args);
        assert.notEqual(run.status, 0, `${args.join(' ')}: ${run.stdout}`);
        assert.match(run.stderr, message);
    }
});

test('a list of files that holds no Dino file is a normal run that starts nothing', (t) => {
    const run = startProgram(t, ['README.md', 'tools/x.ps1']);
    assert.equal(run.status, 0, run.stderr);
    assert.match(run.stdout, /no test class picked for 0 changed Dino file\(s\), nothing run/);
});

test('an unknown --project is refused', () => {
    assert.throws(() => main(['--project', 'rtst']), /--project is dino or shared/);
});

test('every `}` and `{` the type reader meets is balanced in a file with a nested type and a string-free body', () => {
    const code = 'public interface I { void A(); public class Nested { void B() { } } void C() => 1; }';
    const [outer] = declarations(code);
    assert.equal(outer.name, 'I');
    assert.equal(outer.hasBody, true);
});
