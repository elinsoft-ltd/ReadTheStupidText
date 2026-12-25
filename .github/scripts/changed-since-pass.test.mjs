import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import {
    EVERYTHING, jobVerdict, runsOfPullRequest, findPassedRun, makeGit, changedOwnFiles, pathsRun, readPullRequestPaths, canSkip, filesSincePass,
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
