import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import {
    EVERYTHING, jobVerdict, runsOfPullRequest, findPassedRun, makeGit, changedOwnFiles, pathsRun, readPullRequestPaths, canSkip, filesSincePass, filesSincePassOfJobs, listChanged, parseArgs, decideSkip, speaksAgainst, neverStarted,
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

test('filesSincePass: a failed newest attempt on the second page of job records is seen', async () => {
    const env = { GITHUB_REPOSITORY: 'o/r', PR_NUMBER: '5', GITHUB_RUN_ID: '9', PR_HEAD_SHA: 'HEAD' };
    const apiGet = async (path) => {
        if (!path.includes('/jobs')) return { workflow_runs: [run(2, 2)] };
        return path.endsWith('&page=1') ? { total_count: 2, jobs: [job('build', 'success')] } : { total_count: 2, jobs: [job('build', 'failure')] };
    };
    const result = await filesSincePass({ workflow: 'x.yml', job: 'build', env, git: () => '', apiGet, guard: true });
    assert.deepEqual(result.files, [EVERYTHING]);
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
        assert.deepEqual(readPullRequestPaths(`on:\n  pull_request:\n    paths:\n      - 'a/**'\n${bad}\n      - 'c/**'\n`), []);
    }
});

test('readPullRequestPaths reads every item of the real dinoreader-*.yml workflows', () => {
    const dir = new URL('../workflows/', import.meta.url);
    const files = ['dinoreader-android.yml', 'dinoreader-ios.yml', 'dinoreader-windows.yml'];
    assert.equal(files.length, 3);
    for (const f of files) {
        const text = readFileSync(new URL(f, dir), 'utf8');
        // Counted apart from the reader: cut the pull_request trigger and its paths block out with regular expressions, count every list dash at any indent.
        const trigger = /\n {2}pull_request:[^\n]*\n((?: {3,}[^\n]*\n|\s*\n)*)/.exec(text)[1];
        const block = /\n? {4}paths:[^\n]*\n((?: {5,}[^\n]*\n|\s*\n)*)/.exec(`\n${trigger}`)[1];
        const dashes = block.split('\n').filter((l) => /^\s*-(\s|$)/.test(l));
        assert.ok(dashes.length > 0, f);
        assert.ok(dashes.every((l) => /^ {6}- '/.test(l)), `${f}: an item is not indented 6 spaces and single-quoted`);
        assert.equal(readPullRequestPaths(text).length, dashes.length, f);
    }
});

test('readPullRequestPaths ignores a push trigger\'s paths above pull_request and reads only the pull_request list', () => {
    const text = "on:\n  push:\n    paths:\n      - 'push/**'\n  pull_request:\n    branches: [main]\n    paths:\n      - 'pr/**'\n  workflow_dispatch:\n";
    assert.deepEqual(readPullRequestPaths(text), ['pr/**']);
    assert.deepEqual(readPullRequestPaths("on:\n  push:\n    paths:\n      - 'push/**'\n  pull_request:\n    branches: [main]\n"), []);
    assert.deepEqual(readPullRequestPaths("on:\n  pull_request:\n    branches: [main]\n  push:\n    paths:\n      - 'push/**'\n"), []);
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
const passRun = (id, number, sha) => ({ id, run_number: number, head_sha: sha, status: 'completed', conclusion: 'success', pull_requests: [{ number: 5 }] }); // a run as the API lists it: status and conclusion always there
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

// ---- Slice 742: the picker counts an earlier pass by the merge check's rule (calls with --guard-lists only) ----
const GUARD_JOBS = 'test,test-windows,suite';
const jobsOfRun = (...pairs) => pairs.map(([name, conclusion]) => job(name, conclusion));
const apiOf = (runs, jobsByRun) => async (path) => (path.includes('/jobs') ? { jobs: jobsByRun[/runs\/(\d+)\/jobs/.exec(path)[1]] } : { workflow_runs: runs });
const dinoRun = (id, number, sha, status = 'completed', conclusion = 'success', pr = 5) => ({ id, run_number: number, head_sha: sha, status, conclusion, pull_requests: [{ number: pr }] });
const since = (repo, head, apiGet, guard, jobs = GUARD_JOBS) => filesSincePassOfJobs({ workflow: '.github/workflows/dinoreader.yml', jobs, env: envOf(head), git: makeGit(repo.dir), guard, apiGet });

test('Slice 742: speaksAgainst follows the merge check (runVerdict, skippedInBadRun, QUIET)', () => {
    const ok = { status: 'completed', conclusion: 'success' };
    assert.equal(speaksAgainst(ok, [job('suite', 'success')], 'suite'), false);
    assert.equal(speaksAgainst(ok, [job('suite', 'skipped')], 'suite'), false);
    assert.equal(speaksAgainst(ok, [], 'suite'), false, 'absent in a run that ended well says nothing');
    assert.equal(speaksAgainst({ ...ok, conclusion: 'neutral' }, [job('suite', 'skipped')], 'suite'), false);
    assert.equal(speaksAgainst({ ...ok, status: 'in_progress', conclusion: null }, [job('suite', 'success')], 'suite'), true, 'not completed');
    assert.equal(speaksAgainst(ok, [job('suite', 'cancelled')], 'suite'), true);
    assert.equal(speaksAgainst(ok, [job('suite', 'failure')], 'suite'), true);
    assert.equal(speaksAgainst(ok, [job('suite', 'action_required')], 'suite'), true, 'a conclusion it does not know');
    assert.equal(speaksAgainst({ ...ok, conclusion: 'cancelled' }, [job('suite', 'skipped')], 'suite'), true, 'skipped in a cancelled run');
    assert.equal(speaksAgainst({ ...ok, conclusion: 'failure' }, [], 'suite'), true, 'absent in a failed run');
    assert.equal(speaksAgainst({ ...ok, conclusion: 'cancelled' }, [job('suite (x)', 'success'), job('suite (y)', 'skipped')], 'suite'), true, 'a matrix leg');
});

test('Slice 742: PR #2523 at bc5d37a78: suite was cancelled in the run of 9e2fe78df, so the Dino jobs are asked about everything (the old call skipped them)', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        // The runs and jobs are those of PR #2523 (branch feat/s701b), read with `gh api` and cut to what the picker saw. GitHub returns an empty `pull_requests` list for a merged PR: the number 2523 is put back here.
        // 51817343250 is the run of 9e2fe78df as the picker saw it: attempt 1, `suite` cancelled (a later rerun made it succeed, which the API now shows for `filter=latest`).
        const runs = [dinoRun(51817343250, 1267, passed, 'completed', 'cancelled', 2523), dinoRun(51799790372, 1257, repo.git('rev-parse', `${passed}~1`), 'completed', 'success', 2523)];
        const jobsByRun = { 51817343250: jobsOfRun(['select', 'success'], ['test', 'success'], ['test-windows', 'success'], ['suite', 'cancelled']), 51799790372: jobsOfRun(['select', 'success'], ['test', 'success'], ['test-windows', 'success'], ['suite', 'success']) };
        repo.write('notes/n.md', 'notes only, as in bc5d37a78'); const head = repo.commit('notes');
        const env = { ...envOf(head), PR_NUMBER: '2523' };
        const ask = (jobs, guard) => filesSincePassOfJobs({ workflow: '.github/workflows/dinoreader.yml', jobs, env, git, guard, apiGet: apiOf(runs, jobsByRun) });
        assert.deepEqual((await ask(GUARD_JOBS, true)).files, [EVERYTHING], 'now');
        assert.deepEqual((await ask('test,test-windows', true)).files, ['notes/n.md'], 'asked about only the two jobs that passed, a cancelled suite does not count: this is what the old call did');
        assert.deepEqual((await ask('test,test-windows', false)).files, ['notes/n.md'], 'old behaviour: a file list, so a skip');
        assert.deepEqual((await ask(GUARD_JOBS, false)).files, ['notes/n.md', 'src/a.cs'], 'without --guard-lists the cancelled suite is passed over to the older pass, as before (the old call, `*` is not printed)');
    });
});

/** A feature branch that passed, with `main` moving on and merged into it by hand (conflict on src/a.cs, resolved to the branch's own version). */
async function mergeRepo(body, { mergeBeforePass = false, clean = false } = {}) {
    const repo = makeRepo();
    const merge = () => {
        try { repo.git('merge', '--no-commit', '--no-ff', 'main'); } catch { /* a conflict stops the merge here */ }
        if (!clean) { repo.git('checkout', '--ours', 'src/a.cs'); }
        repo.git('add', '-A'); repo.git('commit', '-q', '-m', 'merge main');
    };
    try {
        repo.git('switch', '-q', '-c', 'feat'); repo.write('src/a.cs', 'feat'); repo.commit('feat a');
        repo.git('switch', '-q', 'main'); repo.write(clean ? 'src/b.cs' : 'src/a.cs', 'main side'); repo.commit('main moves');
        repo.git('switch', '-q', 'feat');
        if (mergeBeforePass) merge();
        repo.write('notes/n.md', 'n2'); const passed = repo.commit('pass here');
        if (!mergeBeforePass) merge();
        return await body(repo, passed, repo.git('rev-parse', 'HEAD'));
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
}
const passedApi = (sha) => apiOf([dinoRun(1, 1, sha)], { 1: jobsOfRun(['test', 'success'], ['test-windows', 'success'], ['suite', 'success']) });

test('Slice 742: a conflict resolved to the branch\'s own version is listed with --guard-lists, after the pass; without it nothing (as before)', async () => {
    await mergeRepo(async (repo, passed, head) => {
        { const r = await since(repo, head, passedApi(passed), true); assert.deepEqual(r.files, ['src/a.cs'], r.reason); }
        assert.deepEqual((await since(repo, head, passedApi(passed), false)).files, []);
    });
});

test('Slice 742: a conflict resolved by hand BEFORE the pass is listed too (the merge check asks again on every later commit)', async () => {
    await mergeRepo(async (repo, passed, head) => {
        { const r = await since(repo, head, passedApi(passed), true); assert.deepEqual(r.files, ['src/a.cs'], r.reason); }
        assert.deepEqual((await since(repo, head, passedApi(passed), false)).files, []);
    }, { mergeBeforePass: true });
});

test('Slice 742: a clean merge adds nothing, before or after the pass', async () => {
    for (const mergeBeforePass of [false, true]) {
        await mergeRepo(async (repo, passed, head) => {
            assert.deepEqual((await since(repo, head, passedApi(passed), true)).files, [], `before the pass: ${mergeBeforePass}`);
            assert.deepEqual((await since(repo, head, passedApi(passed), false)).files, []);
        }, { mergeBeforePass, clean: true });
    }
});

test('Slice 742: a merge of three parents, or of a commit not on main, prints everything with --guard-lists and is ignored without it', async () => {
    const repo = makeRepo();
    try {
        repo.git('switch', '-q', '-c', 'feat'); repo.write('src/a.cs', 'feat'); repo.commit('feat a');
        repo.git('switch', '-q', '-c', 'side'); repo.write('src/b.cs', 'side'); const side = repo.commit('side b');
        repo.git('switch', '-q', 'feat'); repo.write('notes/n.md', 'n2'); const passed = repo.commit('pass here');
        repo.git('merge', '-q', '--no-ff', '-m', 'merge side', side);
        const head = repo.git('rev-parse', 'HEAD');
        assert.deepEqual((await since(repo, head, passedApi(passed), true)).files, [EVERYTHING], 'the second parent is not on main');
        assert.deepEqual((await since(repo, head, passedApi(passed), false)).files, ['src/b.cs']);
        repo.git('switch', '-q', 'main'); repo.write('notes/m.md', 'm'); repo.commit('main moves');
        repo.git('switch', '-q', 'feat'); repo.git('switch', '-q', '-c', 'octo');
        repo.git('branch', 'x1', 'main'); repo.git('switch', '-q', 'x1'); repo.write('notes/x1.md', 'x'); repo.commit('x1');
        repo.git('switch', '-q', 'octo'); repo.git('branch', 'x2', 'main'); repo.git('switch', '-q', 'x2'); repo.write('notes/x2.md', 'x'); repo.commit('x2');
        repo.git('switch', '-q', 'octo'); repo.git('merge', '-q', '--no-ff', '-m', 'octopus', 'x1', 'x2');
        const octo = repo.git('rev-parse', 'HEAD');
        assert.deepEqual((await since(repo, octo, passedApi(passed), true)).files, [EVERYTHING], 'three parents (and one not on main)');
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('Slice 742: a run cancelled or still going gives everything with --guard-lists, and is passed over without it', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        repo.write('notes/n.md', 'n2'); const head = repo.commit('notes');
        const older = dinoRun(1, 1, passed);
        const olderJobs = jobsOfRun(['test', 'success'], ['test-windows', 'success'], ['suite', 'success']);
        const cases = {
            'a cancelled job': [dinoRun(2, 2, head, 'completed', 'cancelled'), jobsOfRun(['test', 'cancelled'], ['test-windows', 'skipped'], ['suite', 'skipped'])],
            'a cancelled run that lacks the job': [dinoRun(2, 2, head, 'completed', 'cancelled'), jobsOfRun(['select', 'success'])],
            'a failed run that lists the job as skipped': [dinoRun(2, 2, head, 'completed', 'failure'), jobsOfRun(['test', 'skipped'], ['test-windows', 'skipped'], ['suite', 'skipped'])],
            'a run in progress': [dinoRun(2, 2, head, 'in_progress', null), jobsOfRun(['test', 'in_progress'], ['test-windows', 'queued'], ['suite', 'queued'])],
            'a conclusion nobody knows': [dinoRun(2, 2, head, 'completed', 'success'), jobsOfRun(['test', 'action_required'], ['test-windows', 'success'], ['suite', 'success'])],
        };
        for (const [name, [newer, jobs]] of Object.entries(cases)) {
            const apiGet = apiOf([newer, older], { 1: olderJobs, 2: jobs });
            assert.deepEqual((await since({ dir: repo.dir }, head, apiGet, true)).files, [EVERYTHING], name);
        }
        // A newer run that really says nothing is passed over: skipped jobs in a run that ended well, or the jobs absent from it.
        for (const jobs of [jobsOfRun(['test', 'skipped'], ['test-windows', 'skipped'], ['suite', 'skipped']), jobsOfRun(['select', 'success'])]) {
            const apiGet = apiOf([dinoRun(2, 2, head), older], { 1: olderJobs, 2: jobs });
            assert.deepEqual((await since({ dir: repo.dir }, head, apiGet, true)).files, ['notes/n.md']);
        }
        // Without --guard-lists the same cancelled job is passed over, as before.
        const apiGet = apiOf([dinoRun(2, 2, head, 'completed', 'cancelled'), older], { 1: olderJobs, 2: cases['a cancelled job'][1] });
        assert.deepEqual((await since({ dir: repo.dir }, head, apiGet, false)).files, ['notes/n.md']);
    });
});

// ClaudeSkills Slice 601 item 5: `cancel-in-progress` is false for pull requests (the three app builds and the gate aside), so a push's run waits behind the running one and a pending run a newer push replaces is cancelled with no job.
test('Slice 601: runsOfPullRequest leaves out a run newer than the current one, and keeps every run when no number is given', () => {
    const runs = [run(1, 1), run(3, 3), run(4, 4), run(5, 5)];
    assert.deepEqual(runsOfPullRequest(runs, 5, 4, 4).map((r) => r.id), [3, 1], 'run 5 is a later push: not looked at');
    assert.deepEqual(runsOfPullRequest(runs, 5, 4, '4').map((r) => r.id), [3, 1], 'the number comes from the environment as text');
    assert.deepEqual(runsOfPullRequest(runs, 5, 4).map((r) => r.id), [5, 3, 1], 'no number: as before');
    assert.deepEqual(runsOfPullRequest(runs, 5, 4, 'x').map((r) => r.id), [5, 3, 1], 'an unreadable number leaves nothing out');
});

test('Slice 601: a run cancelled with no job at all says nothing; with one job it still counts against', () => {
    const cancelled = { status: 'completed', conclusion: 'cancelled' };
    assert.equal(neverStarted(cancelled, []), true);
    assert.equal(neverStarted(cancelled, [job('select', 'success')]), false);
    assert.equal(neverStarted({ status: 'completed', conclusion: 'failure' }, []), false, 'a failed run with no job (a broken workflow file) is not "never started"');
    assert.equal(neverStarted({ status: 'in_progress', conclusion: null }, []), false);
    assert.equal(speaksAgainst(cancelled, [], 'suite'), false);
    assert.equal(speaksAgainst(cancelled, [job('select', 'success')], 'suite'), true, 'as today: a cancelled run with jobs, the job absent');
    assert.equal(speaksAgainst(cancelled, [job('suite', 'cancelled')], 'suite'), true);
    assert.equal(speaksAgainst({ status: 'completed', conclusion: 'failure' }, [], 'suite'), true, 'a failed run with no job still counts against');
});

test('Slice 601: a pending run a newer push replaced (cancelled, no job) is passed over to the older pass, with --guard-lists too; a cancelled run with jobs still gives everything', async () => {
    await withPassedRepo(async (repo, passed) => {
        repo.write('notes/n.md', 'n2'); const mid = repo.commit('notes');
        repo.write('notes/n.md', 'n3'); const head = repo.commit('more notes');
        const older = dinoRun(1, 1, passed);
        const olderJobs = jobsOfRun(['test', 'success'], ['test-windows', 'success'], ['suite', 'success']);
        const replaced = dinoRun(2, 2, mid, 'completed', 'cancelled');
        const noJobs = apiOf([replaced, older], { 1: olderJobs, 2: [] });
        assert.deepEqual((await since({ dir: repo.dir }, head, noJobs, true)).files, ['notes/n.md'], 'guard: the replaced run says nothing, the older pass counts');
        assert.deepEqual((await since({ dir: repo.dir }, head, noJobs, false)).files, ['notes/n.md']);
        const started = apiOf([replaced, older], { 1: olderJobs, 2: jobsOfRun(['select', 'success']) });
        assert.deepEqual((await since({ dir: repo.dir }, head, started, true)).files, [EVERYTHING], 'a cancelled run that did start still counts against');
    });
});

test('Slice 601: a newer run (higher run number) is not looked at by the current run', async () => {
    await withPassedRepo(async (repo, passed) => {
        repo.write('notes/n.md', 'n2'); const head = repo.commit('notes');
        const older = dinoRun(1, 1, passed);
        const olderJobs = jobsOfRun(['test', 'success'], ['test-windows', 'success'], ['suite', 'success']);
        const later = dinoRun(3, 3, head, 'in_progress', null); // a later push, still running
        const apiGet = apiOf([later, older], { 1: olderJobs, 3: jobsOfRun(['test', 'in_progress'], ['test-windows', 'queued'], ['suite', 'queued']) });
        const ask = (number) => filesSincePassOfJobs({ workflow: '.github/workflows/dinoreader.yml', jobs: GUARD_JOBS, env: { ...envOf(head), ...(number ? { GITHUB_RUN_NUMBER: number } : {}) }, git: makeGit(repo.dir), guard: true, apiGet });
        assert.deepEqual((await ask('2')).files, ['notes/n.md'], 'run 2 does not look at run 3');
        assert.deepEqual((await ask(null)).files, [EVERYTHING], 'with no run number the running run counts against, as before');
    });
});

// ---- Slice 750 part K ----
test('Slice 750 K1: a failed attempt 1 and a skipped attempt 2 in a run that ended well still speaks against the job (as runVerdict does); a passing attempt 2 does not', () => {
    const ok = { status: 'completed', conclusion: 'success' };
    const at = (name, conclusion, run_attempt) => ({ name, conclusion, run_attempt });
    assert.equal(speaksAgainst(ok, [at('suite', 'failure', 1), at('suite', 'skipped', 2)], 'suite'), true);
    assert.equal(speaksAgainst(ok, [at('suite', 'failure', 1), at('suite', 'success', 2)], 'suite'), false);
    assert.equal(speaksAgainst(ok, [at('suite', 'skipped', 1), at('suite', 'skipped', 2)], 'suite'), false);
});

test('Slice 750 K1: a skipped matrix leg is looked up by its plain job name', () => {
    const ok = { status: 'completed', conclusion: 'cancelled' };
    assert.equal(speaksAgainst(ok, [job('selftests', 'skipped')], 'selftests (pwsh)'), true, 'skipped in a cancelled run');
    assert.equal(speaksAgainst({ ...ok, conclusion: 'success' }, [job('selftests', 'skipped')], 'selftests (pwsh)'), false);
    assert.equal(speaksAgainst({ ...ok, conclusion: 'success' }, [job('selftests', 'failure')], 'selftests (pwsh)'), true, 'a plain name that failed');
});

test('Slice 750 K1: with --guard-lists an older attempt that failed ends the search even when the newest attempt skipped the job', async () => {
    await withPassedRepo(async (repo, passed, git) => {
        const jobs = [{ name: 'shared', conclusion: 'failure', run_attempt: 1 }, { name: 'shared', conclusion: 'skipped', run_attempt: 2 }];
        const apiGet = async (path) => (path.includes('/jobs') ? { jobs } : { workflow_runs: [passRun(1, 1, passed)] });
        const result = await filesSincePass({ workflow: WORKFLOW, job: 'shared', env: envOf(passed), git, guard: true, apiGet });
        assert.deepEqual(result.files, [EVERYTHING]);
    });
});

// The whole script, as the workflow runs it: a real git repository and a fake GitHub API over HTTP.
async function runDecide(repoDir, head, passedSha) {
    const { createServer } = await import('node:http');
    const { spawn } = await import('node:child_process');
    const server = createServer((request, response) => {
        const body = request.url.includes('/jobs') ? { jobs: [job('build', 'success')] } : { workflow_runs: [passRun(1, 1, passedSha)] };
        response.setHeader('content-type', 'application/json');
        response.end(JSON.stringify(body));
    });
    await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
    const outFile = join(repoDir, '..', `out-${Date.now()}.txt`);
    const summary = `${outFile}.summary`;
    writeFileSync(outFile, ''); writeFileSync(summary, '');
    const env = { ...process.env, ...envOf(head), GITHUB_API_URL: `http://127.0.0.1:${server.address().port}`, GITHUB_TOKEN: 't', GITHUB_OUTPUT: outFile, GITHUB_STEP_SUMMARY: summary };
    const script = fileURLToPath(new URL('./changed-since-pass.mjs', import.meta.url));
    const child = spawn(process.execPath, [script, '.github/workflows/wf.yml', 'build', '--decide'], { cwd: repoDir, env });
    let stdout = '';
    child.stdout.on('data', (d) => { stdout += d; });
    await new Promise((resolve) => child.on('close', resolve));
    server.close();
    const result = { stdout, output: readFileSync(outFile, 'utf8'), summary: readFileSync(summary, 'utf8') };
    rmSync(outFile, { force: true }); rmSync(summary, { force: true });
    return result;
}

test('Slice 750 K1: --decide end to end: a notes-only push gives build=false, an app edit gives build=true', async () => {
    const repo = makeRepo();
    try {
        repo.write('.github/workflows/wf.yml', "on:\n  pull_request:\n    paths:\n      - 'src/**'\n");
        repo.git('add', '-A'); repo.git('commit', '-q', '-m', 'wf');
        repo.git('switch', '-q', '-c', 'feat');
        repo.write('src/a.cs', 'a2');
        const passed = repo.commit('app');
        repo.write('notes/n.md', 'n2');
        const notes = repo.commit('notes');
        const skipped = await runDecide(repo.dir, notes, passed);
        assert.equal(skipped.output, 'build=false\n');
        assert.match(skipped.stdout, /^Build skipped: /);
        assert.match(skipped.summary, /Build skipped/);
        repo.write('src/b.cs', 'b2');
        const code = repo.commit('code');
        const built = await runDecide(repo.dir, code, passed);
        assert.equal(built.output, 'build=true\n');
        assert.match(built.stdout, /^Build runs: /);
    } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});
