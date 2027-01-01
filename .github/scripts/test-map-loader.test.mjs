// ClaudeSkills Slice 601 part C: test-map.mjs is a loader. It is copied into a throwaway repo here, with small fake programs in the places it looks in.
// node --test .github/scripts/test-map-loader.test.mjs
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, realpathSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath, pathToFileURL } from 'node:url';

const LOADER = join(dirname(fileURLToPath(import.meta.url)), 'test-map.mjs');
const NAMES = [...readFileSync(LOADER, 'utf8').matchAll(/^export const (\w+) = exported\('(\w+)'\);/gm)].map((m) => { assert.equal(m[1], m[2]); return m[1]; });

/** A program that says where it was found and which path it was given. */
const fakeProgram = (place, without = '') => [
  ...NAMES.filter((name) => name !== 'main' && name !== without).map((name) => `export const ${name} = () => '${name} of ${place}';`),
  `export const main = async (args, options) => { console.log(JSON.stringify({ place: '${place}', args, program: options.program })); return 7; };`,
].join('\n');

function sandbox(t) {
  const root = realpathSync.native(mkdtempSync(join(tmpdir(), 'picker-loader-')));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const repo = join(root, 'repo');
  const loader = join(repo, '.github', 'scripts', 'test-map.mjs');
  mkdirSync(dirname(loader), { recursive: true });
  copyFileSync(LOADER, loader);
  const env = { ...process.env, HOME: join(root, 'home'), USERPROFILE: join(root, 'home') };
  for (const name of ['TEST_PICKER_DIR', 'CLAUDE_CONFIG_DIR', 'NODE_TEST_CONTEXT']) delete env[name];
  const put = (folder, text) => { mkdirSync(folder, { recursive: true }); writeFileSync(join(folder, 'test-map.mjs'), text); };
  const run = (args, extra = {}) => spawnSync(process.execPath, args, { cwd: repo, encoding: 'utf8', env: { ...env, ...extra } });
  return { root, repo, loader, put, run };
}

const importer = (loader, body) => ['--input-type=module', '-e', `import * as picker from '${pathToFileURL(loader)}'; ${body}`];

test('the places are tried in order: TEST_PICKER_DIR, .test-picker, CLAUDE_CONFIG_DIR, the home folder, beside the repo', (t) => {
  const { root, repo, loader, put, run } = sandbox(t);
  const extra = { TEST_PICKER_DIR: join(root, 'named'), CLAUDE_CONFIG_DIR: join(root, 'config') };
  const places = [['beside', join(root, 'test-picker')], ['home', join(root, 'home', '.claude', 'test-picker')], ['config', join(root, 'config', 'test-picker')], ['job', join(repo, '.test-picker')], ['named', join(root, 'named')]];
  for (const [name, folder] of places) {
    put(folder, fakeProgram(name));
    const result = run([loader, 'pick', '--json'], extra);
    const skipped = `TEST_PICKER_DIR (${extra.TEST_PICKER_DIR}) holds no test-map.mjs: using ${folder} instead\n`;
    assert.equal(result.stderr, name === 'named' ? '' : skipped, 'a named folder without the program is said, never passed over in silence');
    assert.deepEqual(JSON.parse(result.stdout), { place: name, args: ['pick', '--json'], program: loader });
    assert.equal(result.status, 7, 'the exit code is what the program returned');
  }
});

test('an import hands on every name and runs no command', (t) => {
  const { repo, loader, put, run } = sandbox(t);
  put(join(repo, '.test-picker'), fakeProgram('job'));
  const result = run(importer(loader, 'console.log(Object.keys(picker).sort().join())'));
  assert.equal(result.stderr, '');
  assert.equal(result.stdout.trim(), [...NAMES].sort().join());
});

test('no program: a command stops with exit 2 and names every place', (t) => {
  const { root, repo, loader, run } = sandbox(t);
  const result = run([loader, 'check']);
  assert.equal(result.status, 2);
  assert.match(result.stderr, /the test picker was not found/);
  for (const place of [join(repo, '.test-picker'), join(root, 'home', '.claude', 'test-picker'), join(root, 'test-picker')]) assert.ok(result.stderr.includes(place), place);
});

test('no program: verify refuses the merge in the words the merge check reads', (t) => {
  const { loader, run } = sandbox(t);
  const result = run([loader, 'verify', '--head', 'abc123']);
  assert.equal(result.status, 1);
  assert.equal(result.stdout, 'missing or stale test groups for abc123: the test picker was not found\n');
});

test('no program: an import throws', (t) => {
  const { loader, run } = sandbox(t);
  const result = run(importer(loader, "console.log('went on')"));
  assert.equal(result.status, 1);
  assert.match(result.stderr, /Error: the test picker was not found/);
  assert.equal(result.stdout, '');
});

test('a program without one of the names stops the importer with that name, never a silent undefined', (t) => {
  const { repo, loader, put, run } = sandbox(t);
  put(join(repo, '.test-picker'), fakeProgram('job', 'resolveFile'));
  const result = run(importer(loader, "console.log('went on')"));
  assert.equal(result.status, 1);
  assert.match(result.stderr, /does not export resolveFile/);
});
