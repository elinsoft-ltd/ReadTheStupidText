// Slice 671 C7 (Decision 28): the 24-hour reuse rule of the saved recordings.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { check, parseActions, withEntry, loadIndex, ageHours, MAX_HOURS } from './recordings.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const at = (iso) => new Date(iso);
const index = { recordings: [{ id: 'shelf', recordedAt: '2026-12-18T10:35:00Z' }, { id: 'lion', recordedAt: '2026-12-17T08:00:00Z' }] };

test('a recording under 24 hours old is fresh and is reused', () => {
  const v = check(index, 'shelf', at('2026-12-19T10:34:00Z'));
  assert.equal(v.status, 'fresh');
  assert.ok(v.ageHours < MAX_HOURS);
});

test('a recording of exactly 24 hours or more is stale and is recorded again', () => {
  assert.equal(check(index, 'shelf', at('2026-12-19T10:35:00Z')).status, 'stale');
  assert.equal(check(index, 'lion', at('2026-12-18T11:00:00Z')).status, 'stale');
});

test('a page with no recording is missing; the limit can be changed by the owner\'s word', () => {
  assert.equal(check(index, 'jack', at('2026-12-18T11:00:00Z')).status, 'missing');
  assert.equal(check(index, 'lion', at('2026-12-18T11:00:00Z'), 48).status, 'fresh');
});

test('age is in hours', () => {
  assert.equal(ageHours({ recordedAt: '2026-12-18T00:00:00Z' }, at('2026-12-18T06:00:00Z')), 6);
});

test('actions parse as name:from-to and a bad one throws', () => {
  assert.deepEqual(parseActions('scroll:5.3-11.4,untick:22.4-23'), [{ name: 'scroll', from: 5.3, to: 11.4 }, { name: 'untick', from: 22.4, to: 23 }]);
  assert.deepEqual(parseActions(undefined), []);
  assert.throws(() => parseActions('scroll'));
});

test('adding a recording replaces an older one of the same page and keeps the index sorted', () => {
  const next = withEntry(index, { id: 'lion', recordedAt: '2026-12-18T11:00:00Z' });
  assert.deepEqual(next.recordings.map((r) => r.id), ['lion', 'shelf']);
  assert.equal(next.recordings[0].recordedAt, '2026-12-18T11:00:00Z');
});

test('every entry of the saved index has its file, a screen size and the seconds of its actions', () => {
  for (const r of loadIndex().recordings) {
    assert.ok(existsSync(join(HERE, r.file)), `${r.id} file ${r.file}`);
    assert.match(r.screen, /^\d+x\d+$/);
    assert.ok(Array.isArray(r.actions), r.id);
    assert.ok(!Number.isNaN(new Date(r.recordedAt).getTime()), r.id);
  }
});

// Review fixes (part C review, findings 1, 2 and 5).
import { mkdirSync, mkdtempSync, readFileSync, writeFileSync, rmSync } from 'node:fs';
import { add, normaliseRecorded, validateIndex } from './recordings.mjs';

const ROOT_TMP = join(HERE, '..', '..', '..', '..', 'tmp');
function scratch() {
  mkdirSync(ROOT_TMP, { recursive: true });
  return mkdtempSync(join(ROOT_TMP, 'rec-test-'));
}
const flags = { flow: 'f', screen: '1080x1920', language: 'en', app: 'a' };

test('an entry whose mp4 is not on disk is missing, never fresh', () => {
  const v = check(index, 'shelf', at('2026-12-18T11:00:00Z'), MAX_HOURS, () => false);
  assert.equal(v.status, 'missing');
  assert.match(v.reason, /not on disk/);
});

test('a recorded time in the future or one that does not parse is never fresh', () => {
  const bad = { recordings: [{ id: 'future', file: 'f.mp4', recordedAt: '2027-12-18T10:00:00Z' }, { id: 'nan', file: 'n.mp4', recordedAt: 'yesterday' }] };
  assert.equal(check(bad, 'future', at('2026-12-18T11:00:00Z')).status, 'stale');
  assert.equal(check(bad, 'nan', at('2026-12-18T11:00:00Z')).status, 'stale');
});

test('--recorded must parse and must not be in the future; it is written as an ISO time', () => {
  const now = at('2026-12-18T11:00:00Z');
  assert.throws(() => normaliseRecorded('2027-12-18T10:00:00Z', now), /future/);
  assert.throws(() => normaliseRecorded('last tuesday', now), /not a time/);
  assert.equal(normaliseRecorded('2026-12-18T10:00:00+01:00', now), '2026-12-18T09:00:00.000Z');
});

test('a corrupt or wrongly shaped index is refused and add leaves the old mp4 untouched', () => {
  assert.throws(() => validateIndex({}), /unreadable/);
  assert.throws(() => validateIndex({ recordings: [{ id: 'x' }] }), /unreadable/);
  const dir = scratch();
  try {
    writeFileSync(join(dir, 'index.json'), '');
    writeFileSync(join(dir, 'a-916.mp4'), 'old');
    writeFileSync(join(dir, 'new.mp4'), 'new');
    assert.throws(() => add('a-916', join(dir, 'new.mp4'), flags, dir), /unreadable/);
    assert.equal(readFileSync(join(dir, 'a-916.mp4'), 'utf8'), 'old');
    assert.equal(readFileSync(join(dir, 'index.json'), 'utf8'), '');
  } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('add writes the mp4 and the index together and leaves no temporary file', () => {
  const dir = scratch();
  try {
    writeFileSync(join(dir, 'index.json'), '{"recordings":[]}');
    writeFileSync(join(dir, 'in.mp4'), 'video');
    const entry = add('p-916', join(dir, 'in.mp4'), { ...flags, recorded: '2026-12-18T10:00:00Z' }, dir, at('2026-12-18T11:00:00Z'));
    assert.equal(entry.recordedAt, '2026-12-18T10:00:00.000Z');
    assert.equal(readFileSync(join(dir, 'p-916.mp4'), 'utf8'), 'video');
    assert.equal(JSON.parse(readFileSync(join(dir, 'index.json'), 'utf8')).recordings[0].id, 'p-916');
    assert.ok(!existsSync(join(dir, 'p-916.mp4.tmp')) && !existsSync(join(dir, 'index.json.tmp')));
  } finally { rmSync(dir, { recursive: true, force: true }); }
});

// Review fix 6: the 9:16 screen set and reset is a committed wrapper, with the reset in `finally`, named by the README and the skill.
test('record-reel.ps1 is committed, sets the 9:16 screen, always resets it in finally, and the README and the skill name it', () => {
  const root = join(HERE, '..', '..', '..', '..');
  const script = readFileSync(join(root, 'tools', 'emulator', 'record-reel.ps1'), 'utf8');
  const set = script.indexOf("'wm', 'size', '1080x1920'");
  const tryAt = script.indexOf('try {', script.indexOf('Enter-RecordingLock $LockWaitMinutes'));
  const finallyAt = script.lastIndexOf('} finally {');
  // check review 3: the flow run has its own cap (the 10-minute rule), run in this process so it shares the recording lock, with a watchdog that stops its children and exits 124
  assert.match(script, /\[int\]\$FlowRunMinutes = \d+/);
  assert.match(script, /\$code = Invoke-FlowRunCapped \$root \$Flows \$FlowRunMinutes/);
  assert.match(script, /taskkill \/T \/F/);
  assert.match(script, /return 124/);
  // check2 #1: the watchdog spares itself, the children that existed before the run (the emulator) and emulator/qemu/adb by name, so `finally` still reaches a live device
  assert.match(script, /\$known = @\(\$known\)|`\$known = @\(\$known\)/);
  assert.match(script, /`\$_\.ProcessId -ne `\$PID/);
  assert.match(script, /`\$known -notcontains `\$_\.ProcessId/);
  // Slice 671 D2: an adb CLIENT child (a hung `adb logcat -d`) is stopped; only the adb SERVER (fork-server / start-server) and emulator/qemu by name are spared
  assert.match(script, /-notmatch 'emulator\|qemu'/);
  assert.match(script, /CommandLine -match 'fork-server\|start-server'/);
  assert.doesNotMatch(script, /-notmatch 'emulator\|qemu\|adb'/);
  // check2 #2: a failed install stops before any push or flow, with its exit code, still through finally
  const install = script.indexOf('install-debug.ps1');
  const afterInstall = script.slice(install, script.indexOf('pm clear $pkg'));
  assert.match(afterInstall, /\$LASTEXITCODE -ne 0\) \{ \$code = \$LASTEXITCODE; \$stop = \$true/);
  assert.match(script, /if \(\$PushFrom -and -not \$stop\)/);
  assert.match(script, /if \(-not \$stop\) \{ \$code = Invoke-FlowRunCapped/);
  assert.ok(tryAt > 0 && set > tryAt && finallyAt > set, 'the screen is set inside try');
  const reset = script.slice(finallyAt);
  assert.match(reset, /'wm', 'size', 'reset'/);
  assert.match(reset, /'wm', 'density', 'reset'/);
  assert.match(reset, /Exit-RecordingLock/);
  // Slice 671 D2: the 10-minute stop covers the whole script (a second watchdog started before the lock wait), the steps after the flows too,
  // every adb call in `finally` is capped, and the `wm size` read-back is printed or reported as not reached
  assert.match(script, /\[int\]\$MaxMinutes = 10/);
  assert.ok(script.indexOf('$scriptDog = Start-CapWatchdog $MaxMinutes') > 0 && script.indexOf('$scriptDog = Start-CapWatchdog $MaxMinutes') < script.indexOf('Enter-RecordingLock $LockWaitMinutes'), 'the whole-script watchdog starts before the lock wait');
  assert.match(script, /function Invoke-AdbCapped/);
  assert.match(reset, /\$sizeText = Invoke-AdbCapped @\('shell', 'wm', 'size'\)/);
  assert.match(reset, /Write-Host \(Get-WmSizeReport \$sizeText\)/);
  assert.match(script, /WM SIZE NOT REACHED/);
  assert.match(script, /WM SIZE STILL OVERRIDDEN/);
  // Slice 671 D2 review: a size that read back still overridden, like one not reached, exits 8 (never a quiet 0 with the emulator left at 9:16)
  assert.match(script, /-match 'Override size' -and \$code -eq 0\) \{[^}]*\$code = 8/);
  assert.match(script, /not only the flow run: a second watchdog[^\n]*it stops children and sets a marker/);
  assert.doesNotMatch(reset, /& \$adb/, 'no uncapped adb call in finally');
  // D1: the push is read back, a short push stops the run
  assert.match(script, /PUSH FAILED/);
  assert.match(script, /run-flows\.ps1'\) -App dino -NoBuild/);
  // the 2026-12-18 lion run: -PushFrom pushed before the app was installed (`run-as: unknown package`), so no paid book reached the app
  assert.ok(script.indexOf('install-debug.ps1') > 0 && script.indexOf('install-debug.ps1') < script.indexOf('pm clear $pkg'), 'install before pm clear and the push');
  assert.match(readFileSync(join(root, 'tools', 'dino', 'promo', 'reels', 'README.md'), 'utf8'), /tools\/emulator\/record-reel\.ps1/);
  assert.match(readFileSync(join(root, '.claude', 'skills', 'dino-reel', 'SKILL.md'), 'utf8'), /tools\/emulator\/record-reel\.ps1/);
});
