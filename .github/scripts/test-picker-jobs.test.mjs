// ClaudeSkills Slice 601 part C: the jobs that run the test picker fetch it first, a public repo shows nothing of it, and a fork's pull request starts every test job instead.
// node --test .github/scripts/test-picker-jobs.test.mjs
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { needsPicker, scriptsByNeed } from './tests-without-picker.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const GIT_BASH = 'C:/Program Files/Git/bin/bash.exe';
const BASH = process.platform === 'win32' && existsSync(GIT_BASH) ? GIT_BASH : 'bash';
const read = (file) => readFileSync(join(ROOT, file), 'utf8').replaceAll('\r\n', '\n');
const WORKFLOWS = Object.fromEntries(readdirSync(join(ROOT, '.github/workflows')).filter((f) => /\.ya?ml$/.test(f)).map((f) => [f, read(`.github/workflows/${f}`)]));
const ACTION = read('.github/actions/test-picker/action.yml');
const withoutComments = (text) => text.split('\n').filter((line) => !/^\s*#/.test(line)).join('\n');
const escaped = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

const FETCH = /uses: \.\/\.github\/actions\/test-picker$/m;
const CHECKOUT = /uses: actions\/checkout@/;
const KEY = 'ssh-key: ${{ secrets.TEST_PICKER_KEY }}';

// What runs the program: a script that imports the loader, a glob over the script tests (some import it), the picked groups (`dino-own`, `shared-own`), and the PowerShell scripts that call it.
// A path may be quoted and may have a front part (`./`, `"$GITHUB_WORKSPACE/`). A composite action that runs the program is not read: none does.
const SCRIPTS_FOLDER = String.raw`["']?(?:[^\s"']+/)?\.github/scripts/`;
const RUNS_PICKER = new RegExp([
  ...scriptsByNeed().needing.map((name) => `node (?:--test )?(?:\\S+ )*${SCRIPTS_FOLDER}${escaped(name)}`),
  String.raw`node --test (?:\S+ )*${SCRIPTS_FOLDER}\*`,
  String.raw`ship-targets\.mjs --run-groups`,
  String.raw`test(?:-test)?-targets\.ps1`,
  String.raw`run-flows\.ps1 [^\n]*-App auto\b`,
].join('|'));

/** The steps of each job of a workflow, as text. */
function jobsOf(text) {
  const jobs = {};
  let job;
  for (const line of withoutComments(text.slice(text.search(/^jobs:/m))).split('\n').slice(1)) {
    const start = /^ {2}([\w-]+):/.exec(line);
    if (start) jobs[(job = start[1])] = [];
    else if (/^ {6}- /.test(line)) jobs[job].push(line);
    else if (job && jobs[job].length) jobs[job][jobs[job].length - 1] += `\n${line}`;
  }
  return jobs;
}
const condition = (step) => /^ {8}if: (.*)$/m.exec(step)?.[1] ?? '';

/** Why a workflow breaks the rule; empty when each job that runs the program fetches it after its last checkout and before the first use. */
function fetchProblems(text) {
  return Object.entries(jobsOf(text)).flatMap(([job, steps]) => {
    const uses = steps.findIndex((step) => RUNS_PICKER.test(step));
    if (uses < 0) return [];
    const fetch = steps.findIndex((step) => FETCH.test(step));
    if (fetch < 0) return [`${job}: no fetch step`];
    if (fetch > uses) return [`${job}: fetched after it is used`];
    if (steps.findLastIndex((step) => CHECKOUT.test(step)) > fetch) return [`${job}: a checkout after the fetch removes it`];
    if (!steps[fetch].includes(KEY)) return [`${job}: the key is not passed`];
    if (condition(steps[fetch]) && condition(steps[fetch]) !== condition(steps[uses])) return [`${job}: fetched on another condition than it is used on`];
    return [];
  });
}
const jobsWith = (test) => Object.entries(WORKFLOWS).flatMap(([file, text]) => Object.entries(jobsOf(text)).filter(([, steps]) => steps.some(test)).map(([job]) => `${file} ${job}`)).sort();

test('every job that runs the program, or a script importing it, fetches it after its checkout', () => {
  assert.deepEqual(Object.entries(WORKFLOWS).flatMap(([file, text]) => fetchProblems(text).map((p) => `${file} ${p}`)), []);
});

test('these jobs run the program, and no other job fetches it', () => {
  const expected = ['dinoreader.yml select', 'dinoreader.yml test', 'pr-gate.yml test-map-check', 'release-scripts.yml test', 'tests.yml select', 'tests.yml shared', 'tools-selftests.yml scope', 'tools-selftests.yml selftests'];
  assert.deepEqual(jobsWith((step) => RUNS_PICKER.test(step)), expected);
  assert.deepEqual(jobsWith((step) => FETCH.test(step)), expected);
});

test('the rule sees a job without the step, with the step too late, and with another condition', () => {
  const steps = (...list) => `jobs:\n  a:\n    steps:\n      - uses: actions/checkout@v7\n${list.join('')}`;
  const fetch = (extra = '') => `      - name: Fetch\n${extra}        uses: ./.github/actions/test-picker\n        with:\n          ${KEY}\n`;
  const use = '      - run: node .github/scripts/test-map.mjs check\n';
  assert.deepEqual(fetchProblems(steps(fetch(), use)), []);
  assert.deepEqual(fetchProblems(steps(use)), ['a: no fetch step']);
  assert.deepEqual(fetchProblems(steps(use, fetch())), ['a: fetched after it is used']);
  assert.deepEqual(fetchProblems(steps(fetch("        if: github.actor == 'x'\n"), use)), ['a: fetched on another condition than it is used on']);
  assert.deepEqual(fetchProblems(steps('      - run: node .github/scripts/test-map-areas.mjs\n')), ['a: no fetch step']);
});

test('the rule sees the program behind a front part, in quotes and through run-flows.ps1 -App auto', () => {
  const problems = (command) => fetchProblems(`jobs:\n  a:\n    steps:\n      - run: ${command}\n`);
  const runs = ['node ./.github/scripts/test-map.mjs check', 'node "$GITHUB_WORKSPACE/.github/scripts/test-map.mjs" check', "node '.github/scripts/test-map.mjs' check", 'node --test "./.github/scripts/*.test.mjs"', 'pwsh -File tools/emulator/run-flows.ps1 -App auto'];
  for (const command of runs) assert.deepEqual(problems(command), ['a: no fetch step'], command);
  for (const command of ['node ./.github/scripts/cancel-superseded.mjs', 'pwsh -File tools/emulator/run-flows.ps1 -App dino']) assert.deepEqual(problems(command), [], command);
});

// ---- C3: a public repo shows nothing ----
test('the key is only ever the ssh-key input of the action, and of its checkout', () => {
  for (const [file, text] of Object.entries(WORKFLOWS)) {
    for (const line of text.split('\n').filter((l) => l.includes('TEST_PICKER_KEY'))) assert.equal(line.trim(), KEY, file);
    for (const [job, steps] of Object.entries(jobsOf(text))) for (const step of steps.filter((s) => s.includes('TEST_PICKER_KEY'))) assert.match(step, FETCH, `${file} ${job}`);
  }
  const uses = withoutComments(ACTION).split('\n').filter((line) => line.includes('inputs.ssh-key')).map((line) => line.trim());
  assert.deepEqual(uses, ["if: steps.source.outputs.fork != 'true' && inputs.ssh-key == ''", 'ssh-key: ${{ inputs.ssh-key }}']);
  assert.match(ACTION, /persist-credentials: false/);
  assert.match(ACTION, /fetch-depth: 1/);
});

test('nothing lists, prints, traces, caches or uploads the fetched program', () => {
  for (const [file, text] of Object.entries(WORKFLOWS)) assert.ok(!withoutComments(text).includes('.test-picker'), `${file} names .test-picker`);
  assert.deepEqual(withoutComments(ACTION).split('\n').filter((line) => line.includes('.test-picker')).map((line) => line.trim()).filter((line) => !line.startsWith('ClaudeSkills Slice') && !line.startsWith('This repo is public')), ['path: .test-picker']);
  assert.doesNotMatch(ACTION, /set -\w*x|actions\/cache|upload-artifact/);
  for (const [file, text] of Object.entries(WORKFLOWS)) {
    for (const [job, steps] of Object.entries(jobsOf(text))) {
      if (!steps.some((step) => FETCH.test(step))) continue;
      for (const step of steps) assert.doesNotMatch(step, /set -\w*x|bash -x|uses: actions\/(?:cache|upload-artifact)|\bls -\w*[aR]|git add/, `${file} ${job}`);
    }
  }
  assert.match(read('.gitignore'), /^\/\.test-picker\/$/m);
});

test('no workflow uses pull_request_target', () => {
  for (const [file, text] of Object.entries(WORKFLOWS)) assert.doesNotMatch(withoutComments(text), /pull_request_target/, file);
});

// ---- C4: a fork's pull request, and the repo's own ----
/** The shell text of the step whose text matches `name`, unindented. */
function runText(text, name) {
  const lines = text.split('\n');
  const from = lines.findIndex((line, i) => i > lines.findIndex((l) => l.includes(`- name: ${name}`)) && /^\s+run: \|$/.test(line));
  assert.ok(from > 0, name);
  const indent = /^\s+/.exec(lines[from + 1])[0];
  const body = [];
  for (const line of lines.slice(from + 1)) { if (line.trim() && !line.startsWith(indent)) break; body.push(line.slice(indent.length)); }
  return body.join('\n');
}

/** Runs a step in bash with its own runner files; answers its exit code, log and the outputs and variables it set. */
function runStep(t, script, env = {}, prepare = () => {}) {
  const dir = mkdtempSync(join(tmpdir(), 'picker-fork-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  for (const name of ['output', 'env']) writeFileSync(join(dir, name), '');
  prepare(dir);
  writeFileSync(join(dir, 'step.sh'), script);
  const slash = (path) => path.replaceAll('\\', '/');
  const base = { ...process.env, TEST_PICKER_FORK: '', RUNNER_TEMP: slash(dir), GITHUB_OUTPUT: slash(join(dir, 'output')), GITHUB_ENV: slash(join(dir, 'env')) };
  const result = spawnSync(BASH, ['--noprofile', '--norc', '-eo', 'pipefail', slash(join(dir, 'step.sh'))], { cwd: dir, encoding: 'utf8', env: { ...base, ...env } });
  const pairs = (name) => Object.fromEntries(readFileSync(join(dir, name), 'utf8').split('\n').filter(Boolean).map((line) => [line.slice(0, line.indexOf('=')), line.slice(line.indexOf('=') + 1)]));
  return { status: result.status, log: `${result.stdout}${result.stderr}`, outputs: pairs('output'), variables: pairs('env') };
}

test('a fork is known by the head repository, never by an empty key', () => {
  assert.match(ACTION, /FORK: \$\{\{ github\.event_name == 'pull_request' && github\.event\.pull_request\.head\.repo\.full_name != github\.repository \}\}/);
  assert.equal(ACTION.match(/if: steps\.source\.outputs\.fork != 'true'/g).length, 3, 'the key check, the fetch and the commit line all run unless it is a fork');
  assert.doesNotMatch(withoutComments(ACTION), /continue-on-error/);
});

test('the action on a fork prints one notice, tells the later steps and goes on', (t) => {
  const { status, log, outputs, variables } = runStep(t, runText(ACTION, 'Is this a pull request from a fork'), { FORK: 'true' });
  assert.equal(status, 0);
  assert.equal(log.match(/::notice::/g).length, 1);
  assert.deepEqual([outputs, variables], [{ fork: 'true' }, { TEST_PICKER_FORK: 'true' }]);
});

test("the action in the repo's own and Dependabot's pull requests: no notice, and a missing key stops the job", (t) => {
  const own = runStep(t, runText(ACTION, 'Is this a pull request from a fork'), { FORK: 'false' });
  assert.deepEqual([own.status, own.log, own.outputs, own.variables], [0, '', { fork: 'false' }, {}]);
  const stopped = runStep(t, runText(ACTION, 'Stop without the key'));
  assert.equal(stopped.status, 1);
  assert.match(stopped.log, /::error::The TEST_PICKER_KEY secret is missing/);
});

test('select on a fork starts every test job, whole; otherwise it asks the picker', (t) => {
  const cases = [['tests.yml', { shared: 'true', shared_groups: '', sharedwindows: 'true', dinocontent: 'true' }], ['dinoreader.yml', { dinotests: 'true', dinotests_groups: '' }]];
  for (const [file, expected] of cases) {
    const script = runText(WORKFLOWS[file], 'Pick the suites');
    const fork = runStep(t, script, { TEST_PICKER_FORK: 'true' });
    assert.deepEqual([fork.status, fork.outputs], [0, expected], file);
    const own = runStep(t, script); // the folder holds no scripts, so asking the picker fails
    assert.notEqual(own.status, 0, file);
    assert.deepEqual(own.outputs, {}, file);
  }
});

test('every output of select is set on a fork', () => {
  for (const file of ['tests.yml', 'dinoreader.yml']) {
    const block = WORKFLOWS[file].slice(WORKFLOWS[file].indexOf('\n  select:'));
    const names = [...block.slice(0, block.indexOf('\n    steps:')).matchAll(/steps\.pick\.outputs\.(\w+)/g)].map((m) => m[1]);
    const forkLine = /printf '%s\\n' (.*) >> "\$GITHUB_OUTPUT"/.exec(runText(WORKFLOWS[file], 'Pick the suites'))[1];
    assert.deepEqual(forkLine.split(' ').map((pair) => pair.split('=')[0]).sort(), names.sort(), file);
  }
});

const SCOPE_JOBS = ['reader-schema-selftest', 'audio-alignment', 'content-from-bucket', 'flow-lint', 'selftests', 'selftests-slow', 'tool-tests'];
/** The files the scope step reads: one changed file per job and the test list. */
const scopeFiles = (changed) => (dir) => {
  for (const job of SCOPE_JOBS) writeFileSync(join(dir, `files-${job}.txt`), `${changed}\n`);
  mkdirSync(join(dir, '.claude'));
  copyFileSync(join(ROOT, '.claude/test-map.json'), join(dir, '.claude/test-map.json'));
};

test('scope on a fork starts every test job with every group; otherwise it asks the picker', (t) => {
  const script = `git() { :; }\n${runText(WORKFLOWS['tools-selftests.yml'], 'Decide which checks apply')}`;
  const fork = runStep(t, script, { TEST_PICKER_FORK: 'true', BASE: 'b', GITHUB_SHA: 'h' }, scopeFiles('README.md'));
  assert.equal(fork.status, 0, fork.log);
  const block = WORKFLOWS['tools-selftests.yml'].slice(WORKFLOWS['tools-selftests.yml'].indexOf('\n  scope:'));
  const names = [...block.slice(0, block.indexOf('\n    steps:')).matchAll(/steps\.scope\.outputs\.(\w+)/g)].map((m) => m[1]);
  assert.deepEqual(Object.keys(fork.outputs).sort(), [...names].sort());
  const groups = Object.keys(JSON.parse(read('.claude/test-map.json')).groups).map((name) => name.replace(/-(pwsh|powershell)$/, ''));
  for (const name of names) {
    if (name.endsWith('groups')) for (const group of groups) assert.ok(fork.outputs[name].includes(` ${group} `), `${name} ${group}`);
    else assert.equal(fork.outputs[name], name === 'lock' ? 'false' : 'true', name);
  }
  assert.equal(runStep(t, script, { TEST_PICKER_FORK: 'true', BASE: 'b', GITHUB_SHA: 'h' }, scopeFiles('content.lock')).outputs.lock, 'true');
  const own = runStep(t, script, { BASE: 'b', GITHUB_SHA: 'h' }, scopeFiles('README.md')); // no program in the folder: the job ends red
  assert.notEqual(own.status, 0);
  assert.equal(own.outputs.tooling, undefined);
});

test('the checks that need the program are skipped on a fork, with a notice, and only there', () => {
  const steps = jobsOf(WORKFLOWS['pr-gate.yml'])['test-map-check'];
  const checks = steps.filter((step) => RUNS_PICKER.test(step));
  assert.equal(checks.length, 3);
  for (const step of checks) assert.equal(condition(step), "env.TEST_PICKER_FORK != 'true'");
  const notice = steps.filter((step) => condition(step) === "env.TEST_PICKER_FORK == 'true'");
  assert.equal(notice.length, 1);
  assert.match(notice[0], /::notice::/);
  const scripts = jobsOf(WORKFLOWS['release-scripts.yml']).test;
  assert.equal(condition(scripts.find((step) => step.includes('node --test .github/scripts/*.test.mjs'))), "env.TEST_PICKER_FORK != 'true'");
  assert.equal(condition(scripts.find((step) => step.includes('tests-without-picker.mjs'))), "env.TEST_PICKER_FORK == 'true'");
  assert.match(read('tools/test-test-targets.ps1'), /if \(\$env:TEST_PICKER_FORK -eq 'true'\) \{ Write-Host '::notice::[^']+'; exit 0 \}/);
});

test('tests-without-picker.mjs prints every script test but those that import the program, and names those', () => {
  const result = spawnSync(process.execPath, [join(ROOT, '.github/scripts/tests-without-picker.mjs')], { encoding: 'utf8' });
  const printed = result.stdout.trim().split('\n').map((line) => line.trim().replace('.github/scripts/', ''));
  const skipped = ['dino-own-tests.test.mjs', 'scan-tests-picked.test.mjs', 'ship-targets.test.mjs', 'test-map-areas.test.mjs', 'test-map-selftests.test.mjs'];
  assert.equal(result.status, 0);
  assert.ok(result.stderr.startsWith('::notice::') && skipped.every((name) => result.stderr.includes(name)), result.stderr);
  assert.deepEqual([...printed, ...skipped].sort(), readdirSync(join(ROOT, '.github/scripts')).filter((name) => name.endsWith('.test.mjs')).sort());
  assert.equal(needsPicker(join(ROOT, '.github/scripts/test-map-areas.mjs')), true, 'through another script too');
  assert.equal(needsPicker(join(ROOT, '.github/scripts/ship-targets.mjs')), false, 'the releases run it with no picker; only its pickGroups needs one');
});
