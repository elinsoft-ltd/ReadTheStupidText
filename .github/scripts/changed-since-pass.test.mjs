import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import {
    EVERYTHING, jobVerdict, runsOfPullRequest, findPassedRun, makeGit, changedOwnFiles, pathsRun, readPullRequestPaths, canSkip, filesSincePass, filesSincePassOfJobs, listChanged, parseArgs, decideSkip,
} from './changed-since-pass.mjs';

const job = (name, conclusion) => ({ name, conclusion });

test('jobVerdict: ran and passed, skipped, cancelled, failed, missing', () => {
    assert.equal(jobVerdict([job('build', 'success')], 'build'), 'success');
    assert.equal(jobVerdict([job('build', 'skipped')], 'build'), null);
    assert.equal(jobVerdict([job('build', 'cancelled')], 'build'), null);
    assert.equal(jobVerdict([job('build', 'failure')], 'build'), 'failure');
    assert.equal(jobVerdict([job('build', 'timed_out')], 'build'), 'failure');
    assert.equal(jobVerdict([job('other', 'success')], 'build'), null);
});

test('jobVerdict: a matrix job passes only when every leg passed; any failed leg fails', () => {
    assert.equal(jobVerdict([job('build (x64)', 'success'), job('build (arm64)', 'success')], 'build'), 'success');
    assert.equal(jobVerdict([job('build (x64)', 'success'), job('build (arm64)', 'cancelled')], 'build'), null);
    assert.equal(jobVerdict([job('build (x64)', 'success'), job('build (arm64)', 'failure')], 'build'), 'failure');
    assert.equal(jobVerdict([job('builder', 'success')], 'build'), null);
});

const run = (id, number, pr = 5) => ({ id, run_number: number, head_sha: `sha${id}`, pull_requests: [{ number: pr }] });

test('runsOfPullRequest: this pull request only, not the current run, newest first', () => {
    const runs = [run(1, 1), run(2, 2, 9), run(3, 3), run(4, 4)];
    assert.deepEqual(runsOfPullRequest(runs, 5, 4).map((r) => r.id), [3, 1]);
});

test('findPassedRun: passes over skipped and cancelled runs to the run that really ran', async () => {
    const jobs = { 3: [job('build', 'skipped')], 2: [job('build', 'cancelled')], 1: [job('build', 'success')] };
    const found = await findPassedRun([run(3, 3), run(2, 2), run(1, 1)], async (r) => jobs[r.id], 'build');
    assert.deepEqual(found, { sha: 'sha1', runId: 1 });
});

test('findPassedRun: fail, then a notes-only push (skipped) must run: the newest verdict is a failure', async () => {
    const jobs = { 3: [job('build', 'skipped')], 2: [job('build', 'failure')], 1: [job('build', 'success')] };
    assert.equal(await findPassedRun([run(3, 3), run(2, 2), run(1, 1)], async (r) => jobs[r.id], 'build'), null);
});

test('findPassedRun: no run at all gives null', async () => {
    assert.equal(await findPassedRun([], async () => [], 'build'), null);
});

// ---- git: a real repository ----
function makeRepo() {
    const dir = mkdtempSync(join(tmpdir(), 'csp-'));
    const git = (...args) => execFileSync('git', ['-c', 'user.email=t@t', '-c', 'user.name=t', ...args], { cwd: dir, encoding: 'utf8' }).trim();
    const write = (file, text) => { mkdirSync(dirname(join(dir, file)), { recursive: true }); writeFileSync(join(dir, file), text); };
    git('init', '-q', '-b', 'main');
    write('src/a.cs', 'a'); write('notes/n.md', 'n'); write('src/b.cs', 'b');
    git('add', '.'); git('commit', '-q', '-m', 'base');
    return { dir, git, write, commit: (message) => { git('add', '-A'); git('commit', '-q', '-m', message); return git('rev-parse', 'HEAD'); } };
}

test('changedOwnFiles: a notes-only push changes nothing the app list holds; an app edit shows; a deletion shows', () => {
    const repo = makeRepo();
    try {
        repo.git('switch', '-q', '-c', 'feat');
        repo.write('src/a.cs', 'a2');
        const passed = repo.commit('app');
        repo.write('notes/n.md', 'n2');
        const notes = repo.commit('notes');
        const gitFn = makeGit(repo.dir);
        assert.deepEqual(changedOwnFiles(gitFn, 'main', passed, notes), ['notes/n.md']);
        repo.write('src/a.cs', 'a3');
        const edit = repo.commit('edit');
        assert.deepEqual(changedOwnFiles(gitFn, 'main', passed, edit), ['notes/n.md', 'src/a.cs']);
        repo.git('rm', '-q', 'src/b.cs');
        const deleted = repo.commit('delete');
        assert.deepEqual(changedOwnFiles(gitFn, 'main', edit, deleted), ['src/b.cs']);
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('changedOwnFiles: work merged in from main does not count, a file both sides changed does', () => {
    const repo = makeRepo();
    try {
        repo.git('switch', '-q', '-c', 'feat');
        repo.write('src/a.cs', 'mine');
        const passed = repo.commit('mine');
        repo.git('switch', '-q', 'main');
        repo.write('src/b.cs', 'main-b'); repo.write('src/a.cs', 'main-a');
        repo.commit('main work');
        repo.git('switch', '-q', 'feat');
        repo.git('merge', '-q', '-X', 'ours', 'main', '-m', 'merge main');
        const merged = repo.git('rev-parse', 'HEAD');
        const gitFn = makeGit(repo.dir);
        assert.deepEqual(changedOwnFiles(gitFn, 'main', passed, merged), []);
        repo.write('src/a.cs', 'mine2');
        const again = repo.commit('mine again');
        assert.deepEqual(changedOwnFiles(gitFn, 'main', passed, again), ['src/a.cs']);
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('changedOwnFiles: an unreadable earlier commit throws (the caller prints everything)', () => {
    const repo = makeRepo();
    try {
        assert.throws(() => changedOwnFiles(makeGit(repo.dir), 'main', 'f'.repeat(40), 'HEAD'));
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

// ---- list matching ----
const LIST = ['src/Dino/DinoReader.App/**', 'global.json', 'src/Shared/Mobile/**', '!src/Shared/Mobile/Platforms/**', 'src/Shared/Mobile/Platforms/iOS/**', '!**/*.md'];

test('pathsRun: last matching pattern decides, markdown and other platforms excluded', () => {
    assert.equal(pathsRun(LIST, 'src/Dino/DinoReader.App/MauiProgram.cs'), true);
    assert.equal(pathsRun(LIST, 'src/Dino/DinoReader.App/README.md'), false);
    assert.equal(pathsRun(LIST, 'README.md'), false);
    assert.equal(pathsRun(LIST, 'global.json'), true);
    assert.equal(pathsRun(LIST, 'src/Shared/Mobile/Platforms/Android/x.cs'), false);
    assert.equal(pathsRun(LIST, 'src/Shared/Mobile/Platforms/iOS/x.cs'), true);
    assert.equal(pathsRun(LIST, 'docs/x.txt'), false);
});

test('readPullRequestPaths reads the items under on.pull_request.paths', () => {
    const text = "on:\n  pull_request:\n    paths:\n      - 'a/**'\n      - '!**/*.md'\n  workflow_dispatch:\n";
    assert.deepEqual(readPullRequestPaths(text), ['a/**', '!**/*.md']);
});

test('canSkip: only a real list with nothing on the app list skips; everything or one relevant file builds', () => {
    assert.equal(canSkip(['notes/n.md', 'docs/x.txt'], LIST), true);
    assert.equal(canSkip([], LIST), true);
    assert.equal(canSkip([EVERYTHING], LIST), false);
    assert.equal(canSkip(['docs/x.txt', 'src/Dino/DinoReader.App/a.cs'], LIST), false);
});

// ---- the whole step, with the API faked ----
test('filesSincePass: an API error prints everything; a failed newest run prints everything', async () => {
    const env = { GITHUB_REPOSITORY: 'o/r', PR_NUMBER: '5', GITHUB_RUN_ID: '9', PR_HEAD_SHA: 'HEAD' };
    const broken = await filesSincePass({ workflow: 'x.yml', job: 'build', env, git: () => '', apiGet: async () => { throw new Error('HTTP 500'); } });
    assert.deepEqual(broken.files, [EVERYTHING]);
    const apiGet = async (path) => (path.includes('/jobs')
        ? { jobs: [job('build', 'failure')] }
        : { workflow_runs: [run(2, 2)] });
    const failed = await filesSincePass({ workflow: 'x.yml', job: 'build', env, git: () => '', apiGet });
    assert.deepEqual(failed.files, [EVERYTHING]);
});

test('filesSincePass: a commit that is gone (force-push) prints everything', async () => {
    const env = { GITHUB_REPOSITORY: 'o/r', PR_NUMBER: '5', GITHUB_RUN_ID: '9', PR_HEAD_SHA: 'HEAD' };
    const apiGet = async (path) => (path.includes('/jobs') ? { jobs: [job('build', 'success')] } : { workflow_runs: [run(2, 2)] });
    const result = await filesSincePass({ workflow: 'x.yml', job: 'build', env, git: () => { throw new Error('bad object'); }, apiGet });
    assert.deepEqual(result.files, [EVERYTHING]);
});

test('readPullRequestPaths skips blank lines, comment lines and a trailing comment', () => {
    const text = "on:\n  pull_request:\n    paths:\n      - 'a/**'\n\n      # note\n      - 'b/**' # why\n      - '!**/*.md'\n    branches: [main]\n";
    assert.deepEqual(readPullRequestPaths(text), ['a/**', 'b/**', '!**/*.md']);
});

test('readPullRequestPaths gives no list (so the build runs) on an item it cannot read', () => {
    for (const bad of ['      - "b/**"', '      - b/**', '      -   ']) {
        assert.deepEqual(readPullRequestPaths(`    paths:\n      - 'a/**'\n${bad}\n      - 'c/**'\n`), []);
    }
});

test('readPullRequestPaths reads every item of the real dinoreader-*.yml workflows', () => {
    const dir = new URL('../workflows/', import.meta.url);
    const files = ['dinoreader-android.yml', 'dinoreader-ios.yml', 'dinoreader-windows.yml'];
    assert.equal(files.length, 3);
    for (const f of files) {
        const text = readFileSync(new URL(f, dir), 'utf8');
        const lines = text.split(/\r?\n/);
        const at = lines.findIndex((l) => l === '    paths:');
        let count = 0;
        for (const l of lines.slice(at + 1)) { if (/^ {0,5}\S/.test(l)) break; if (/^ {6}- /.test(l)) count++; }
        assert.ok(count > 0, f);
        assert.equal(readPullRequestPaths(text).length, count, f);
    }
});

// ---- Slice 734 part C: the same rule for every other check ----
const WORKFLOW = '.github/workflows/tests.yml';

/** A pull request branch: base commit on main, then `feat` with commits; the API says `passes` (job -> run id and its sha) passed. */
function apiFor(passes, skippedNewer = []) {
    const runs = [...skippedNewer, ...Object.values(passes).map((p) => p.run)];
    return async (path) => {
        if (!path.includes('/jobs')) return { workflow_runs: runs };
        const id = Number(/runs\/(\d+)\/jobs/.exec(path)[1]);
        return { jobs: [...Object.entries(passes).filter(([, p]) => p.run.id === id).map(([name]) => job(name, 'success')), ...skippedNewer.filter((r) => r.id === id).flatMap((r) => r.jobs ?? [])] };
    };
}
const passRun = (id, number, sha) => ({ id, run_number: number, head_sha: sha, pull_requests: [{ number: 5 }] });
const envOf = (head) => ({ GITHUB_REPOSITORY: 'o/r', PR_NUMBER: '5', GITHUB_RUN_ID: '99', PR_HEAD_SHA: head, BASE_REF: 'main' });

async function withPassedRepo(body) {
    const repo = makeRepo();
    try {
        repo.write('.claude/test-map.json', '{}'); repo.write('.github/workflows/tests.yml', 'a'); repo.write('.github/actions/x/action.yml', 'a');
        repo.git('add', '-A'); repo.git('commit', '-q', '-m', 'lists');
        repo.git('switch', '-q', '-c', 'feat');
        repo.write('src/a.cs', 'a2');
        const passed = repo.commit('app');
        return await body(repo, passed, makeGit(repo.dir));
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
}

test('part C: a notes-only push after a pass lists only the notes; a code push lists the code; nothing changed lists nothing', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const apiGet = apiFor({ shared: { run: passRun(1, 1, passed) } });
        repo.write('notes/n.md', 'n2');
        const notes = repo.commit('notes');
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(notes), git, guard: true, apiGet })).files, ['notes/n.md']);
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(passed), git, guard: true, apiGet })).files, []);
        repo.write('src/b.cs', 'b2');
        const code = repo.commit('code');
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(code), git, guard: true, apiGet })).files, ['notes/n.md', 'src/b.cs']);
    });
});

test('part C: when the list itself changed since the pass, nothing is narrowed (each list file, the workflow file, an action)', async () => {
    for (const file of ['.claude/test-map.json', '.github/scripts/ship-targets.mjs', '.github/scripts/changed-since-pass.mjs', '.github/scripts/test-map.mjs', WORKFLOW, '.github/actions/x/action.yml', '.github/actions/y/new.yml']) {
        await withPassedRepo(async (repo, passed, git) => {
            const apiGet = apiFor({ shared: { run: passRun(1, 1, passed) } });
            repo.write(file, 'changed');
            const head = repo.commit('list');
            const result = await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(head), git, guard: true, apiGet });
            assert.deepEqual(result.files, [EVERYTHING], file);
            // without the guard (the app builds) the same push is only a file list
            assert.notDeepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(head), git, apiGet })).files, [EVERYTHING], file);
        });
    }
});

test('part C: a list file DELETED since the pass also counts as a change of the list', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const apiGet = apiFor({ shared: { run: passRun(1, 1, passed) } });
        repo.git('rm', '-q', '.claude/test-map.json');
        const head = repo.commit('delete the list');
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(head), git, guard: true, apiGet })).files, [EVERYTHING]);
    });
});

test('part C: a list change merged in from main also counts (whole tree, not only the pull request\'s own files)', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const apiGet = apiFor({ shared: { run: passRun(1, 1, passed) } });
        repo.git('switch', '-q', 'main');
        repo.write('.claude/test-map.json', '{"new": 1}');
        repo.commit('main changes the list');
        repo.git('switch', '-q', 'feat');
        repo.git('merge', '-q', 'main', '-m', 'merge main');
        const merged = repo.git('rev-parse', 'HEAD');
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(merged), git, guard: true, apiGet })).files, [EVERYTHING]);
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(merged), git, apiGet })).files, [], 'the app builds still ignore work merged in from main (Decision 2)');
    });
});

test('part C: listChanged is false when no list file differs and reads an unreadable commit as changed', async () => {
    await withPassedRepo((repo, passed, git) => {
        repo.write('notes/x.md', 'x');
        const head = repo.commit('notes');
        assert.equal(listChanged(git, passed, head, WORKFLOW), false);
        assert.equal(listChanged(git, 'f'.repeat(40), head, WORKFLOW), true, 'an unreadable commit reads as changed');
    });
});

test('part C: several jobs give the union of what changed since each passed; one without a pass gives everything', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        repo.write('src/b.cs', 'b2');
        const second = repo.commit('second');
        repo.write('notes/n.md', 'n2');
        const head = repo.commit('third');
        const both = apiFor({ shared: { run: passRun(1, 1, passed) }, 'shared-windows': { run: passRun(2, 2, second) } });
        const result = await filesSincePassOfJobs({ workflow: WORKFLOW, jobs: 'shared,shared-windows', env: envOf(head), git, guard: true, apiGet: both });
        assert.deepEqual(result.files, ['notes/n.md', 'src/b.cs']);
        const onlyOne = apiFor({ shared: { run: passRun(1, 1, passed) } });
        const missing = await filesSincePassOfJobs({ workflow: WORKFLOW, jobs: 'shared,shared-windows', env: envOf(head), git, guard: true, apiGet: onlyOne });
        assert.deepEqual(missing.files, [EVERYTHING]);
        assert.deepEqual((await filesSincePassOfJobs({ workflow: WORKFLOW, jobs: '', env: envOf(head), git, apiGet: onlyOne })).files, [EVERYTHING]);
    });
});

test('part C: one job\'s pass never counts for another: only the named job\'s verdict is read (a skipped job is not a pass)', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const runs = [passRun(1, 1, passed)];
        const apiGet = async (path) => (path.includes('/jobs') ? { jobs: [job('shared', 'success'), job('shared-windows', 'skipped'), job('dino-content', 'skipped')] } : { workflow_runs: runs });
        const env = envOf(passed);
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env, git, guard: true, apiGet })).files, []);
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared-windows', env, git, guard: true, apiGet })).files, [EVERYTHING]);
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'dino-content', env, git, guard: true, apiGet })).files, [EVERYTHING]);
    });
});

test('part C: a matrix job passes only when every leg passed (a cancelled or skipped leg runs everything)', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const legs = (a, b) => async (path) => (path.includes('/jobs') ? { jobs: [job('selftests (pwsh)', a), job('selftests (powershell)', b)] } : { workflow_runs: [passRun(1, 1, passed)] });
        const env = envOf(passed);
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'selftests', env, git, guard: true, apiGet: legs('success', 'success') })).files, []);
        for (const bad of ['cancelled', 'skipped', 'failure']) {
            assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'selftests', env, git, guard: true, apiGet: legs('success', bad) })).files, [EVERYTHING], bad);
        }
    });
});

test('part C: a failed newest run, then a notes-only push (skipped), runs everything', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const jobsByRun = { 3: [job('shared', 'skipped')], 2: [job('shared', 'failure')], 1: [job('shared', 'success')] };
        const apiGet = async (path) => (path.includes('/jobs') ? { jobs: jobsByRun[/runs\/(\d+)\/jobs/.exec(path)[1]] } : { workflow_runs: [passRun(1, 1, passed), passRun(2, 2, passed), passRun(3, 3, passed)] });
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(passed), git, guard: true, apiGet })).files, [EVERYTHING]);
    });
});

test('part C: a deleted file since the pass is listed (so it selects or runs, never skips)', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const apiGet = apiFor({ shared: { run: passRun(1, 1, passed) } });
        repo.git('rm', '-q', 'src/b.cs');
        const head = repo.commit('delete');
        assert.deepEqual((await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(head), git, guard: true, apiGet })).files, ['src/b.cs']);
    });
});

test('part C: parseArgs reads repeated --match and --output values and keeps them out of the positional words', () => {
    const parsed = parseArgs(['wf.yml', 'a,b', '--decide', '--match', '.github/workflows/**', '--match', '!x/**', '--output', 'lint', '--guard-lists']);
    assert.deepEqual(parsed.positional, ['wf.yml', 'a,b']);
    assert.deepEqual(parsed.matches, ['.github/workflows/**', '!x/**']);
    assert.equal(parsed.output, 'lint');
    assert.ok(parsed.flags.has('--decide') && parsed.flags.has('--guard-lists'));
    assert.equal(parseArgs(['wf.yml', 'a']).output, 'build');
});

test('part C: decideSkip skips only for a real list of files none of which is on a readable list', () => {
    const paths = ['worker/**', 'site/**'];
    assert.equal(decideSkip(['notes/n.md', 'docs/x.txt'], paths), true);
    assert.equal(decideSkip([], paths), true);
    assert.equal(decideSkip(['worker/index.ts'], paths), false);
    assert.equal(decideSkip([EVERYTHING], paths), false);
    assert.equal(decideSkip(['notes/n.md'], []), false, 'no readable list: it runs');
    assert.equal(decideSkip(['site/index.html', 'notes/n.md'], paths), false);
    assert.equal(decideSkip(['worker/new-file-nobody-knows.ts'], paths), false);
});
