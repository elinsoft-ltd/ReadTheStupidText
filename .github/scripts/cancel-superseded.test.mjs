// ClaudeSkills Slice 601 item 5, problem B: cancel-superseded.mjs cancels an older open run of a pull request only when the push changed something that run tests; any doubt cancels nothing.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { makeGit } from './changed-since-pass.mjs';
import {
  OPEN_STATUSES, PROTECTED_WORKFLOWS, cancelDecided, decideAll, isCurrentHead, judgeRun, listOpenRuns, olderOpenRuns, pushChangesWhatItTests, workflowPath,
} from './cancel-superseded.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const WORKFLOWS = join(HERE, '..', 'workflows');
const WITH_PATHS = "on:\n  pull_request:\n    branches: [main]\n    paths:\n      - 'src/**'\n      - '!**/*.md'\n  workflow_dispatch:\n";
const NO_PATHS = 'on:\n  pull_request:\n    branches: [main]\n';
const WORKFLOW = '.github/workflows/dinoreader.yml';
const openRun = (id, over = {}) => ({ id, name: 'dinoreader', event: 'pull_request', status: 'in_progress', head_sha: `old${id}`, path: `${WORKFLOW}@refs/pull/5/merge`, pull_requests: [{ number: 5 }], ...over });
const CONTEXT = { prNumber: 5, headSha: 'newhead', ownRunId: 77 };

// ---- which runs are looked at ----
test('workflowPath drops the @ref the API appends', () => {
  assert.equal(workflowPath({ path: '.github/workflows/tests.yml@refs/pull/5/merge' }), '.github/workflows/tests.yml');
  assert.equal(workflowPath({ path: '.github/workflows/tests.yml' }), '.github/workflows/tests.yml');
  assert.equal(workflowPath({}), '');
});

test('olderOpenRuns: open pull_request runs of this pull request on an older head; never the gate, itself, the new head, another pull request, a completed run or a hand run', () => {
  const runs = [
    openRun(1), openRun(2, { status: 'queued' }), openRun(3, { status: 'pending' }), openRun(4, { status: 'waiting' }),
    openRun(5, { status: 'completed' }), openRun(6, { head_sha: 'newhead' }), openRun(7, { pull_requests: [{ number: 9 }] }), openRun(8, { pull_requests: [] }),
    openRun(9, { event: 'workflow_dispatch' }), openRun(10, { path: '.github/workflows/pr-gate.yml@refs/pull/5/merge', name: 'pr-gate' }),
    openRun(11, { path: '.github/workflows/cancel-superseded.yml@refs/pull/5/merge', name: 'cancel-superseded' }), openRun(77), openRun(1),
  ];
  assert.deepEqual(olderOpenRuns(runs, CONTEXT).map((r) => r.id), [1, 2, 3, 4]);
  assert.ok(PROTECTED_WORKFLOWS.includes('.github/workflows/pr-gate.yml') && PROTECTED_WORKFLOWS.includes('.github/workflows/cancel-superseded.yml'));
  assert.deepEqual(OPEN_STATUSES.includes('pending') && OPEN_STATUSES.includes('queued') && OPEN_STATUSES.includes('in_progress'), true);
});

// ---- what a push changes for one workflow ----
test('pushChangesWhatItTests: the workflow list decides; a changed list or workflow always counts; no list starts on any file; a list it cannot read is a doubt', () => {
  assert.equal(pushChangesWhatItTests({ files: ['src/a.cs'], listsChanged: false, workflowText: WITH_PATHS }), true);
  assert.equal(pushChangesWhatItTests({ files: ['notes/n.txt', 'docs/x.md'], listsChanged: false, workflowText: WITH_PATHS }), false);
  assert.equal(pushChangesWhatItTests({ files: ['src/readme.md'], listsChanged: false, workflowText: WITH_PATHS }), false, 'the markdown exclusion');
  assert.equal(pushChangesWhatItTests({ files: [], listsChanged: false, workflowText: WITH_PATHS }), false, 'an empty commit');
  assert.equal(pushChangesWhatItTests({ files: [], listsChanged: true, workflowText: WITH_PATHS }), true);
  assert.equal(pushChangesWhatItTests({ files: [], listsChanged: true, workflowText: null }), true, 'a changed list needs no workflow text');
  assert.equal(pushChangesWhatItTests({ files: ['notes/n.txt'], listsChanged: false, workflowText: NO_PATHS }), true);
  assert.equal(pushChangesWhatItTests({ files: [], listsChanged: false, workflowText: NO_PATHS }), false);
  assert.equal(pushChangesWhatItTests({ files: ['src/a.cs'], listsChanged: false, workflowText: null }), null);
  assert.equal(pushChangesWhatItTests({ files: ['src/a.cs'], listsChanged: false, workflowText: "on:\n  pull_request:\n    paths:\n      - bad item\n" }), null);
});

// ---- git: a real repository ----
function makeRepo() {
  const dir = mkdtempSync(join(tmpdir(), 'cs-'));
  const git = (...args) => execFileSync('git', ['-c', 'user.email=t@t', '-c', 'user.name=t', ...args], { cwd: dir, encoding: 'utf8' }).trim();
  const write = (file, text) => { mkdirSync(dirname(join(dir, file)), { recursive: true }); writeFileSync(join(dir, file), text); };
  git('init', '-q', '-b', 'main');
  write('src/a.cs', 'a'); write('notes/n.txt', 'n'); write('src/b.cs', 'b'); write('.claude/test-map.json', '{}'); write(WORKFLOW, WITH_PATHS);
  git('add', '.'); git('commit', '-q', '-m', 'base');
  git('switch', '-q', '-c', 'feat');
  return { dir, git, write, commit: (message) => { git('add', '-A'); git('commit', '-q', '-m', message); return git('rev-parse', 'HEAD'); } };
}

const judge = (repo, oldSha, newSha, run = openRun(1)) => judgeRun({ ...run, head_sha: oldSha }, {
  git: makeGit(repo.dir), base: 'main', headSha: newSha, readWorkflow: (path) => { try { return readFileSync(join(repo.dir, path), 'utf8'); } catch { return null; } },
});

test('judgeRun: a notes-only push and an empty commit keep the run; an edit of a file on its list cancels it', () => {
  const repo = makeRepo();
  try {
    repo.write('src/a.cs', 'a2'); const first = repo.commit('app');
    repo.write('notes/n.txt', 'n2'); const notes = repo.commit('notes');
    repo.git('commit', '-q', '--allow-empty', '-m', 'empty'); const empty = repo.git('rev-parse', 'HEAD');
    assert.equal(judge(repo, first, notes).cancel, false, 'notes only');
    assert.equal(judge(repo, first, empty).cancel, false, 'notes and an empty commit');
    assert.equal(judge(repo, notes, empty).cancel, false, 'only an empty commit');
    repo.write('src/b.cs', 'b2'); const edit = repo.commit('edit');
    const verdict = judge(repo, first, edit);
    assert.equal(verdict.cancel, true);
    assert.match(verdict.why, /src\/b\.cs/);
    assert.equal(judge(repo, edit, edit).cancel, false, 'nothing changed at all');
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('judgeRun: a kept run is said to keep running only when its own workflow does not cancel it', () => {
  const repo = makeRepo();
  try {
    repo.write('src/a.cs', 'a2'); const first = repo.commit('app');
    repo.write('notes/n.txt', 'n2'); const notes = repo.commit('notes');
    const why = (workflowText) => {
      const verdict = judgeRun(openRun(1, { head_sha: first }), { git: makeGit(repo.dir), base: 'main', headSha: notes, readWorkflow: () => workflowText });
      assert.equal(verdict.cancel, false);
      return verdict.why;
    };
    const group = (value) => `${WITH_PATHS}concurrency:\n  group: app\n  cancel-in-progress: ${value}\n`;
    assert.match(why(group('false')), /it keeps running/);
    for (const value of ["${{ github.event_name == 'pull_request' }}", 'true', 'true # note']) {
      assert.match(why(group(value)), /GitHub cancels it when the newer run starts/, value);
      assert.doesNotMatch(why(group(value)), /keeps running/, value);
    }
    for (const file of STILL_CANCEL) assert.match(why(readFileSync(join(WORKFLOWS, file), 'utf8')), /GitHub cancels it/, file);
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('judgeRun: a deleted file on its list cancels; a changed workflow file or list file cancels whatever else changed', () => {
  const repo = makeRepo();
  try {
    repo.write('src/a.cs', 'a2'); const first = repo.commit('app');
    repo.git('rm', '-q', 'src/b.cs'); const deleted = repo.commit('delete');
    assert.equal(judge(repo, first, deleted).cancel, true, 'a deletion');
    repo.write('notes/n.txt', 'n2'); repo.write('.claude/test-map.json', '{"x":1}'); const listed = repo.commit('list');
    assert.equal(judge(repo, deleted, listed).cancel, true, 'the list of changed-since-pass.mjs changed');
    repo.write(WORKFLOW, `${WITH_PATHS}# edited\n`); const flow = repo.commit('workflow');
    assert.equal(judge(repo, listed, flow).cancel, true, 'the workflow itself changed');
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('judgeRun: work merged in from main does not count, a file resolved by hand in the merge does', () => {
  const repo = makeRepo();
  try {
    repo.write('src/a.cs', 'feat'); const first = repo.commit('feat a');
    repo.git('switch', '-q', 'main'); repo.write('src/b.cs', 'main side'); repo.write('src/a.cs', 'main a'); repo.commit('main moves');
    repo.git('switch', '-q', 'feat');
    try { repo.git('merge', '--no-commit', '--no-ff', 'main'); } catch { /* a conflict on src/a.cs stops the merge here */ }
    repo.git('checkout', '--ours', 'src/a.cs'); repo.git('add', '-A'); repo.git('commit', '-q', '-m', 'merge main');
    const merged = repo.git('rev-parse', 'HEAD');
    const verdict = judge(repo, first, merged);
    assert.equal(verdict.cancel, true, 'the conflicted src/a.cs was resolved by hand');
    repo.git('switch', '-q', 'main'); repo.write('notes/n.txt', 'main notes'); repo.commit('main notes');
    repo.git('switch', '-q', 'feat'); repo.git('merge', '-q', '--no-ff', '-m', 'merge main again', 'main');
    assert.equal(judge(repo, merged, repo.git('rev-parse', 'HEAD')).cancel, false, 'a clean merge of main brings nothing of the pull request\'s own');
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('judgeRun: any doubt cancels nothing (a head git cannot read, a workflow it cannot read, a list it cannot read)', () => {
  const repo = makeRepo();
  try {
    repo.write('src/a.cs', 'a2'); const head = repo.commit('app');
    const gone = judge(repo, 'f'.repeat(40), head);
    assert.equal(gone.cancel, false); assert.match(gone.why, /could not tell/);
    const base = { git: makeGit(repo.dir), base: 'main', headSha: head };
    const old = repo.git('rev-parse', 'HEAD~1');
    assert.equal(judgeRun(openRun(1, { head_sha: old }), { ...base, readWorkflow: () => null }).cancel, false, 'no workflow text (the list-changed check passes, nothing else is known)');
    assert.equal(judgeRun(openRun(1, { head_sha: old }), { ...base, readWorkflow: () => "on:\n  pull_request:\n    paths:\n      - bad item\n" }).cancel, false);
    assert.equal(judgeRun(openRun(1, { head_sha: old }), { ...base, base: 'no-such-branch', readWorkflow: () => WITH_PATHS }).cancel, false, 'a base git cannot find');
    assert.equal(judgeRun(openRun(1, { head_sha: old }), { ...base, readWorkflow: () => WITH_PATHS }).cancel, true, 'and with everything readable the same edit cancels');
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('judgeRun: a run of a NEWER head (a late job for an older push) or of a head that is no ancestor is never cancelled', () => {
  const repo = makeRepo();
  try {
    repo.write('src/a.cs', 'a2'); const h2 = repo.commit('h2');
    repo.write('src/a.cs', 'a3'); const h3 = repo.commit('h3');
    assert.equal(judge(repo, h2, h3).cancel, true, 'the older head is superseded');
    const late = judge(repo, h3, h2);
    assert.equal(late.cancel, false, 'the job of h2 must not cancel the pending run of h3');
    assert.match(late.why, /not an older commit/);
    repo.git('switch', '-q', '-c', 'other', h2); repo.write('src/b.cs', 'other'); const sibling = repo.commit('sibling');
    assert.equal(judge(repo, sibling, h3).cancel, false, 'a force-pushed away head is no ancestor: nothing is cancelled');
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('isCurrentHead: only the head the pull request has right now, an error is a doubt', async () => {
  const api = (head, fail) => async () => { if (fail) throw new Error('GET: HTTP 500'); return { head: { sha: head } }; };
  assert.equal(await isCurrentHead(api('abc'), 'o/r', 5, 'abc'), true);
  assert.equal(await isCurrentHead(api('def'), 'o/r', 5, 'abc'), false, 'a newer push already replaced it');
  assert.equal(await isCurrentHead(api('abc', true), 'o/r', 5, 'abc'), false);
  assert.equal(await isCurrentHead(api(undefined), 'o/r', 5, undefined), false);
});

// ---- the API ----
const fakeApi = (pages, failCancel = []) => {
  const calls = [];
  const api = async (method, path) => {
    calls.push(`${method} ${path}`);
    if (method === 'GET') return { workflow_runs: pages[/status=(\w+)/.exec(path)[1]] ?? [] };
    if (failCancel.some((id) => path.includes(`/runs/${id}/`))) throw new Error('POST: HTTP 403');
    return null;
  };
  api.calls = calls;
  return api;
};

test('listOpenRuns asks once per open status; cancelDecided cancels only what was decided, never stops at a refused cancel', async () => {
  const api = fakeApi({ queued: [openRun(2)], in_progress: [openRun(1)], pending: [openRun(3)] });
  const runs = await listOpenRuns(api, 'o/r');
  assert.equal(api.calls.filter((c) => c.startsWith('GET')).length, OPEN_STATUSES.length);
  assert.deepEqual(runs.map((r) => r.id).sort(), [1, 2, 3]);
  const decisions = [{ run: openRun(1), cancel: true, why: 'a' }, { run: openRun(2), cancel: false, why: 'b' }, { run: openRun(3), cancel: true, why: 'c' }];
  const posting = fakeApi({}, [1]);
  const lines = await cancelDecided(decisions, posting, 'o/r');
  assert.deepEqual(posting.calls, ['POST repos/o/r/actions/runs/1/cancel', 'POST repos/o/r/actions/runs/3/cancel']);
  assert.match(lines[0], /^kept .*could not cancel it \(POST: HTTP 403\)/);
  assert.match(lines[1], /^kept .*: b$/);
  assert.match(lines[2], /^cancelled .*: c$/);
});

test('decideAll leaves the gate and itself alone even when the push changed everything', () => {
  const repo = makeRepo();
  try {
    const old = repo.git('rev-parse', 'HEAD'); repo.write('src/a.cs', 'a2'); const head = repo.commit('app');
    const context = { ...CONTEXT, headSha: head, git: makeGit(repo.dir), base: 'main', readWorkflow: () => NO_PATHS };
    const runs = [openRun(1, { head_sha: old }), openRun(2, { head_sha: old, path: '.github/workflows/pr-gate.yml@refs/pull/5/merge' }), openRun(77, { head_sha: old }),
      openRun(3, { head_sha: old, path: '.github/workflows/cancel-superseded.yml@refs/pull/5/merge' })];
    assert.deepEqual(decideAll(runs, context).map((d) => [d.run.id, d.cancel]), [[1, true]]);
  } finally { rmSync(repo.dir, { recursive: true, force: true }); }
});

test('the script never fails the job: with an API it cannot reach it prints what it did not do and exits 0', () => {
  const result = spawnSync('node', [join(HERE, 'cancel-superseded.mjs')], {
    cwd: join(HERE, '..', '..'), encoding: 'utf8',
    env: { PATH: process.env.PATH, GITHUB_TOKEN: 'x', GITHUB_REPOSITORY: 'o/r', PR_NUMBER: '5', PR_HEAD_SHA: 'abc', GITHUB_API_URL: 'http://127.0.0.1:9' },
  });
  assert.equal(result.status, 0);
  assert.match(result.stdout, /cancelled nothing/);
});

// ---- the workflows ----
test('cancel-superseded.yml: job name, trigger and permissions the brief names', () => {
  const text = readFileSync(join(WORKFLOWS, 'cancel-superseded.yml'), 'utf8');
  assert.match(text, /^name: cancel-superseded$/m);
  assert.match(text, /^ {2}cancel-superseded:$/m, 'the job is named cancel-superseded');
  assert.match(text, /pull_request:\r?\n {4}branches: \[main\]\r?\n {4}types: \[synchronize\]/);
  assert.match(text, /^permissions:\r?\n {2}actions: write.*\r?\n {2}contents: read$/m);
  assert.match(text, /node \.github\/scripts\/cancel-superseded\.mjs/);
  assert.doesNotMatch(text, /^ {4}paths:/m, 'no paths list: any push can leave an older run pointless');
});

// The three app builds still cancel: a change to them counts as an app change (ship-targets.mjs), so editing them alone would cut a
// release. Flip them with the next app change and empty this list.
const STILL_CANCEL = ['dinoreader-android.yml', 'dinoreader-ios.yml', 'dinoreader-windows.yml'];
const ONLY_PULL_REQUESTS = "${{ github.event_name == 'pull_request' }}"; // a push to main or a hand run is never cancelled

test('no pull_request workflow cancels a pull request\'s running run, except the gate and the app builds; other events keep their value', () => {
  const offenders = [];
  for (const file of readdirSync(WORKFLOWS).filter((name) => name.endsWith('.yml') && name !== 'pr-gate.yml')) {
    const text = readFileSync(join(WORKFLOWS, file), 'utf8');
    if (!/^ {2}pull_request:/m.test(text) && !/^ {2}pull_request: /m.test(text)) continue;
    for (const match of text.matchAll(/^\s*cancel-in-progress:\s*(.+?)\s*(?:#.*)?$/gm)) {
      const value = match[1];
      const cancelsPullRequests = value === 'true' || (/\$\{\{.*\}\}/.test(value) && !/event_name\s*!=\s*'pull_request'/.test(value) && !/^\$\{\{\s*false\s*\}\}$/.test(value));
      if (cancelsPullRequests) offenders.push(file);
      if (STILL_CANCEL.includes(file)) assert.equal(value, ONLY_PULL_REQUESTS, `${file} cancels a pull request's run and nothing else`);
    }
  }
  assert.deepEqual(offenders.sort(), STILL_CANCEL,'a pull request workflow must not cancel the running run of a pull request (ClaudeSkills Slice 601 item 5): cancel-superseded.yml does it when the push changed what it tests');
  const gate = readFileSync(join(WORKFLOWS, 'pr-gate.yml'), 'utf8');
  assert.match(gate, /cancel-in-progress: true/, 'the gate keeps its cancel (Slice 728)');
});
