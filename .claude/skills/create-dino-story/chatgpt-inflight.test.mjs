// Slice 541 review #3: chatgpt-inflight.ps1 (in-flight draw markers that hold back an account switch), run for real with pwsh in a temp folder.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), 'chatgpt-inflight.ps1');
const skip = spawnSync('pwsh', ['-NoProfile', '-Command', '1']).status === 0 ? false : 'pwsh not available';
const folder = () => fs.mkdtempSync(path.join(os.tmpdir(), 'inflight-'));
const run = (dir, ...args) => spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, ...args, '-Folder', dir], { encoding: 'utf8' });
const markerOf = (dir, owner) => path.join(dir, `.chatgpt-inflight-${owner}.json`);

test('Mark writes owner, tab, account and start time; Clear removes it', { skip }, () => {
  const dir = folder();
  assert.equal(run(dir, 'Mark', 'pigs-3', '-Tab', '77', '-Account', 'Elinsoft').status, 0);
  const marker = JSON.parse(fs.readFileSync(markerOf(dir, 'pigs-3'), 'utf8'));
  assert.deepEqual([marker.owner, marker.tab, marker.account], ['pigs-3', '77', 'Elinsoft']);
  assert.ok(!Number.isNaN(Date.parse(marker.start)));
  assert.equal(run(dir, 'Clear', 'pigs-3').status, 0);
  assert.equal(fs.existsSync(markerOf(dir, 'pigs-3')), false);
  assert.equal(run(dir, 'Clear', 'pigs-3').status, 0, 'clearing twice is fine');
});

test('WaitClear answers CLEAR at once when only the caller (or nobody) is in flight', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'me', '-Tab', '1', '-Account', 'a');
  const result = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '5');
  assert.equal(result.status, 0);
  assert.equal(result.stdout.trim(), 'CLEAR');
});

test('WaitClear waits for another owner, switches anyway at the limit, and says who was still in flight', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'other', '-Tab', '2', '-Account', 'a');
  const result = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '2');
  assert.equal(result.status, 0);
  assert.match(result.stdout, /^CLEAR \(waited [2-9] s; still in flight: other, switching anyway\)/);
});

test('WaitClear ignores a marker older than 4 minutes (a dead agent)', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'ghost', '-Tab', '3', '-Account', 'a');
  const old = new Date(Date.now() - 5 * 60 * 1000);
  fs.utimesSync(markerOf(dir, 'ghost'), old, old);
  const result = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '5');
  assert.equal(result.stdout.trim(), 'CLEAR');
});

test('WaitClear returns CLEAR as soon as the other owner clears', { skip }, async () => {
  const dir = folder();
  run(dir, 'Mark', 'other', '-Tab', '2', '-Account', 'a');
  setTimeout(() => fs.rmSync(markerOf(dir, 'other'), { force: true }), 1500);
  const child = spawn('pwsh', ['-NoProfile', '-File', SCRIPT, 'WaitClear', 'me', '-MaxWaitSeconds', '30', '-Folder', dir]);
  let out = '';
  child.stdout.on('data', chunk => { out += chunk; });
  const started = Date.now();
  const code = await new Promise(resolve => child.on('close', resolve));
  assert.equal(code, 0);
  assert.equal(out.trim(), 'CLEAR');
  assert.ok(Date.now() - started < 25000, 'it waited the whole limit');
});
