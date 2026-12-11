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

test('WaitClear never answers CLEAR while another owner is in flight: BUSY with exit 3 at the limit (Slice 608)', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'other', '-Tab', '2', '-Account', 'a');
  const result = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '2');
  assert.equal(result.status, 3);
  assert.match(result.stdout, /^BUSY \(waited [2-9] s; still in flight: other\)/);
  assert.doesNotMatch(result.stdout, /CLEAR/);
});

test('WaitClear still counts a marker 4.5 minutes old (a picture can take that long; Slice 612)', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'slow', '-Tab', '4', '-Account', 'a');
  const old = new Date(Date.now() - 4.5 * 60 * 1000);
  fs.utimesSync(markerOf(dir, 'slow'), old, old);
  const result = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '1');
  assert.equal(result.status, 3);
});

test('WaitClear ignores a marker older than 5 minutes (a dead agent; Slice 612), and honours one of 4 minutes', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'ghost', '-Tab', '3', '-Account', 'a');
  const old = new Date(Date.now() - 6 * 60 * 1000);
  fs.utimesSync(markerOf(dir, 'ghost'), old, old);
  const result = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '5');
  assert.equal(result.stdout.trim(), 'CLEAR');
  const recent = new Date(Date.now() - 4 * 60 * 1000);
  fs.utimesSync(markerOf(dir, 'ghost'), recent, recent);
  assert.equal(run(dir, 'Check', 'me').status, 3);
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

test('Check answers CLEAR at once with nobody else in flight, ignoring the caller\'s own marker, and writes nothing (Slice 608)', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'me', '-Tab', '1', '-Account', 'a');
  const result = run(dir, 'Check', 'me');
  assert.equal(result.status, 0);
  assert.equal(result.stdout.trim(), 'CLEAR');
  assert.deepEqual(fs.readdirSync(dir), ['.chatgpt-inflight-me.json']);
});

test('Check answers BUSY with exit 3 at once while another owner is in flight (Slice 608)', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'other', '-Tab', '2', '-Account', 'a');
  const started = Date.now();
  const result = run(dir, 'Check', 'me');
  assert.equal(result.status, 3);
  assert.match(result.stdout, /^BUSY \(still in flight: other\)/);
  assert.ok(Date.now() - started < 20000, 'Check must not wait');
});

test('WaitClear on CLEAR writes the caller\'s own marker with its account, so a later Check by another owner is BUSY (Slice 608)', { skip }, () => {
  const dir = folder();
  const result = run(dir, 'WaitClear', 'me', '-Account', 'Elinsoft', '-MaxWaitSeconds', '5');
  assert.equal(result.status, 0);
  assert.equal(result.stdout.trim(), 'CLEAR');
  assert.equal(JSON.parse(fs.readFileSync(markerOf(dir, 'me'), 'utf8')).account, 'Elinsoft');
  const other = run(dir, 'Check', 'other');
  assert.equal(other.status, 3);
  assert.match(other.stdout, /still in flight: me/);
});

test('a second Mark refreshes the marker age: an 11-minute-old marker counts again (Slice 608)', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'slow', '-Tab', '4', '-Account', 'a');
  const old = new Date(Date.now() - 11 * 60 * 1000);
  fs.utimesSync(markerOf(dir, 'slow'), old, old);
  assert.equal(run(dir, 'Check', 'me').status, 0, 'a dead marker is ignored');
  run(dir, 'Mark', 'slow', '-Tab', '4', '-Account', 'a');
  assert.equal(run(dir, 'Check', 'me').status, 3);
});

test('an unreadable marker folder is BUSY, never CLEAR (fail closed, Slice 608)', { skip }, () => {
  const dir = path.join(folder(), 'missing');
  for (const action of ['Check', 'WaitClear']) {
    const result = run(dir, action, 'me', '-MaxWaitSeconds', '1');
    assert.equal(result.status, 3, action);
    assert.match(result.stdout, /^BUSY \(.*unreadable/);
    assert.doesNotMatch(result.stdout, /CLEAR/);
  }
});

const runAsync = (dir, ...args) => new Promise((resolve) => {
  const child = spawn('pwsh', ['-NoProfile', '-File', SCRIPT, ...args, '-Folder', dir]);
  let stdout = '';
  child.stdout.on('data', (chunk) => { stdout += chunk; });
  child.on('close', (status) => resolve({ status, stdout }));
});

test('a new picture waits out a switch: Mark is BUSY (nothing written) while a switching marker stands (review #1)', { skip }, () => {
  const dir = folder();
  assert.equal(run(dir, 'WaitClear', 'switcher', '-Account', 'a').stdout.trim(), 'CLEAR');
  assert.equal(JSON.parse(fs.readFileSync(markerOf(dir, 'switcher'), 'utf8')).switching, true);
  const result = run(dir, 'Mark', 'newcomer', '-Tab', '9', '-MarkWaitSeconds', '1');
  assert.equal(result.status, 3);
  assert.match(result.stdout, /^BUSY \(waited [1-9] s; switching the account: switcher\)/);
  assert.equal(fs.existsSync(markerOf(dir, 'newcomer')), false);
  run(dir, 'Mark', 'switcher', '-Tab', '1', '-Account', 'b');
  assert.equal(JSON.parse(fs.readFileSync(markerOf(dir, 'switcher'), 'utf8')).switching, false, 'the switcher rewrites a normal marker');
  assert.equal(run(dir, 'Mark', 'newcomer', '-Tab', '9', '-MarkWaitSeconds', '1').status, 0);
});

test('a refresh Mark (the caller already has a marker) never waits for a switch', { skip }, () => {
  const dir = folder();
  run(dir, 'Mark', 'drawer', '-Tab', '5');
  fs.writeFileSync(markerOf(dir, 'switcher'), JSON.stringify({ owner: 'switcher', switching: true }));
  assert.equal(run(dir, 'Mark', 'drawer', '-Tab', '5', '-Account', 'a', '-MarkWaitSeconds', '1').status, 0);
});

test('Mark -Switching refreshes the switching marker and keeps it switching (Slice 612 review #7)', { skip }, () => {
  const dir = folder();
  assert.equal(run(dir, 'WaitClear', 'switcher', '-Tab', '1', '-Account', 'a', '-MaxWaitSeconds', '2').status, 0);
  const old = new Date(Date.now() - 280 * 1000);
  fs.utimesSync(markerOf(dir, 'switcher'), old, old);
  assert.equal(run(dir, 'Mark', 'switcher', '-Switching').status, 0);
  assert.equal(JSON.parse(fs.readFileSync(markerOf(dir, 'switcher'), 'utf8')).switching, true);
  assert.ok(Date.now() - fs.statSync(markerOf(dir, 'switcher')).mtimeMs < 60000, 'the marker age restarted');
  assert.equal(run(dir, 'Check', 'newcomer').status, 3, 'another agent still sees the switch');
});

test('a fresh lock file blocks WaitClear (BUSY), a stale one (30 s) is broken (review #2)', { skip }, () => {
  const dir = folder();
  const lock = path.join(dir, '.chatgpt-inflight.lock');
  fs.writeFileSync(lock, '');
  const blocked = run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '1', '-LockWaitSeconds', '1');
  assert.equal(blocked.status, 3);
  assert.doesNotMatch(blocked.stdout, /CLEAR/);
  const old = new Date(Date.now() - 60 * 1000);
  fs.utimesSync(lock, old, old);
  assert.equal(run(dir, 'WaitClear', 'me', '-MaxWaitSeconds', '1').stdout.trim(), 'CLEAR');
  assert.equal(fs.existsSync(lock), false, 'the lock is released');
});

test('several WaitClear calls at once: exactly one CLEAR (review #2)', { skip }, async () => {
  const dir = folder();
  const owners = ['a1', 'a2', 'a3', 'a4'];
  const results = await Promise.all(owners.map((o) => runAsync(dir, 'WaitClear', o, '-MaxWaitSeconds', '1')));
  assert.equal(results.filter((r) => r.stdout.trim() === 'CLEAR').length, 1);
  assert.equal(results.filter((r) => r.status === 3).length, 3);
});
