// Slice 614: chatgpt-accounts.mjs, the tool's own account state (blocked only by a failed action, expired blocks count as ok).
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { parseAccountRow, parseAccountsLine, parseReset, markBlocked, clearBlock, resolveAccount, pick, report, activeBlocks, run, saveState, loadState, DEFAULT_STATE_FILE } from './chatgpt-accounts.mjs';

const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), 'chatgpt-accounts.mjs');
const LINE = 'ACCOUNTS *Elinsoft Support [ab12] | Ashkan Sirous [cd34]';
const NOW = new Date('2026-12-11T10:00:00');
const fresh = () => ({ accounts: {} });
const hoursLater = h => new Date(NOW.getTime() + h * 3600e3);
const ATT = ['attachments'];
const ALL = ['attachments', 'pictures'];

test('parseAccountsLine reads the name and row key the tool sees, and the current mark', () => {
  const rows = parseAccountsLine(LINE);
  assert.deepEqual(rows.map(r => [r.name, r.key, r.current]), [['Elinsoft Support', 'ab12', true], ['Ashkan Sirous', 'cd34', false]]);
  assert.deepEqual(parseAccountsLine('MISSING: no menu'), []);
  assert.deepEqual(parseAccountRow('Just A Name').key, 'justaname');
});

test('a "(menu still open)" note after the last row does not spoil its key (review #6)', () => {
  const rows = parseAccountsLine(`${LINE} (menu still open)`);
  assert.deepEqual(rows.map(r => [r.name, r.key]), [['Elinsoft Support', 'ab12'], ['Ashkan Sirous', 'cd34']]);
  assert.equal(parseAccountRow('*Elinsoft Support [ab12] (menu still open)').key, 'ab12');
});

test('nothing is blocked until an action failed: the current account is used whatever its name', () => {
  assert.equal(pick(fresh(), LINE, ALL, NOW).text, 'USE Elinsoft Support [ab12]');
});

test('an empty or unreadable account list never stops a picture before a failed action', () => {
  assert.equal(pick(fresh(), '', ['pictures'], NOW).text, 'USE unknown');
  assert.equal(pick(fresh(), 'MISSING: current account', ['pictures'], NOW).text, 'USE unknown');
});

test('an unreadable list: a repeated failed action is marked each time and ends the picture, never looping (review #2, #4)', () => {
  const state = fresh();
  markBlocked(state, 'unknown', 'attachments', { evidence: 'HTTP 429 claim_and_finish', resetText: 'try again in 2 hours' }, NOW);
  assert.equal(pick(state, '', ATT, NOW).text, 'USE unknown');
  markBlocked(state, 'unknown', 'attachments', { evidence: 'HTTP 429 claim_and_finish', resetText: 'try again in 2 hours' }, NOW);
  assert.deepEqual(Object.keys(state.accounts).sort(), ['unknown-1', 'unknown-2']);
  assert.match(pick(state, '', ATT, NOW).text, /^NONE LEFT: unknown \(unknown-1\): blocked attachments/);
  assert.equal(pick(state, '', ['pictures'], NOW).text, 'USE unknown');
  assert.equal(pick(state, '', ATT, hoursLater(3)).text, 'USE unknown');
});

test('an upload block on the current account switches to the other one, passing the blocked row keys', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('Elinsoft Support [ab12]'), 'attachments', { evidence: 'HTTP 429 claim_and_finish' }, NOW);
  assert.equal(pick(state, LINE, ATT, NOW).text, 'SWITCH tried=["ab12"]');
});

test('a block on attachments does not stop a picture that attaches nothing', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('Elinsoft Support [ab12]'), 'attachments', { evidence: 'HTTP 429 claim_and_finish' }, NOW);
  assert.equal(pick(state, LINE, ['pictures'], NOW).text, 'USE Elinsoft Support [ab12]');
});

test('every listed account blocked with a given reset: the one stop, with each account, kind, evidence and reset time', () => {
  const state = fresh();
  const given = { resetText: 'try again tomorrow at 3:41 PM' };
  markBlocked(state, parseAccountRow('Elinsoft Support [ab12]'), 'attachments', { evidence: 'HTTP 429 claim_and_finish', ...given }, NOW);
  markBlocked(state, parseAccountRow('Ashkan Sirous [cd34]'), 'pictures', { evidence: "You're out of images", ...given }, NOW);
  const answer = pick(state, LINE, ALL, NOW).text;
  assert.match(answer, /^NONE LEFT: Elinsoft Support: blocked attachments since .*HTTP 429 claim_and_finish.* \/ Ashkan Sirous: blocked pictures since .*out of images.*resets try again tomorrow at 3:41 PM/);
  assert.match(report(state, LINE, NOW), /^LIMIT attachments Elinsoft Support: HTTP 429 claim_and_finish, resets try again tomorrow at 3:41 PM \/ pictures Ashkan Sirous: You're out of images, resets try again tomorrow at 3:41 PM$/);
  assert.match(report(state, LINE, NOW, ['pictures']), /^LIMIT pictures Ashkan Sirous: /);
});

test('assumed resets only: each account is tried once more before NONE LEFT (review #7)', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('Elinsoft Support [ab12]'), 'pictures', { evidence: 'out of images' }, NOW);
  markBlocked(state, parseAccountRow('Ashkan Sirous [cd34]'), 'pictures', { evidence: 'out of images' }, hoursLater(0.1));
  assert.equal(pick(state, LINE, ['pictures'], hoursLater(0.2)).text, 'USE Elinsoft Support [ab12]');   // the oldest, and it is the current one
  markBlocked(state, parseAccountRow('Elinsoft Support [ab12]'), 'pictures', { evidence: 'out of images again' }, hoursLater(0.3));
  assert.equal(pick(state, LINE, ['pictures'], hoursLater(0.4)).text, 'SWITCH tried=["ab12"]');
  markBlocked(state, parseAccountRow('Ashkan Sirous [cd34]'), 'pictures', { evidence: 'out of images again' }, hoursLater(0.5));
  assert.match(pick(state, LINE, ['pictures'], hoursLater(0.6)).text, /^NONE LEFT: .*time not given, assumed/);
});

test('a given reset time is never retried early', () => {
  const state = fresh();
  for (const name of ['Elinsoft Support [ab12]', 'Ashkan Sirous [cd34]']) markBlocked(state, parseAccountRow(name), 'pictures', { evidence: 'x', resetText: 'try again in 3 hours' }, NOW);
  assert.match(pick(state, LINE, ['pictures'], hoursLater(1)).text, /^NONE LEFT/);
});

test('an expired block counts as ok', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('Elinsoft Support [ab12]'), 'pictures', { evidence: 'out of images', resetAt: hoursLater(1).toISOString() }, NOW);
  assert.equal(pick(state, LINE, ['pictures'], hoursLater(0.5)).action, 'SWITCH');
  assert.equal(pick(state, LINE, ['pictures'], hoursLater(2)).text, 'USE Elinsoft Support [ab12]');
  assert.deepEqual(activeBlocks(state.accounts.ab12, hoursLater(2)), []);
});

test('a block with no reset time given expires by itself (attachments in 1 hour)', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('A [ab12]'), 'attachments', { evidence: 'HTTP 429 claim_and_finish' }, NOW);
  assert.equal(state.accounts.ab12.blocks.attachments.resetKnown, false);
  assert.deepEqual(activeBlocks(state.accounts.ab12, hoursLater(0.9)), ['attachments']);
  assert.deepEqual(activeBlocks(state.accounts.ab12, hoursLater(1.1)), []);
});

test('an explicit --reset-at in the past is ignored (review #8)', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('A [ab12]'), 'pictures', { evidence: 'x', resetAt: hoursLater(-2).toISOString() }, NOW);
  assert.equal(state.accounts.ab12.blocks.pictures.resetKnown, false);
  assert.deepEqual(activeBlocks(state.accounts.ab12, NOW), ['pictures']);
});

test('parseReset reads a clock time, "tomorrow at" and durations from ChatGPT words', () => {
  assert.equal(parseReset('try again at 3:41 PM', NOW).getHours(), 15);
  assert.equal(parseReset('try again at 9:00 AM', NOW).getDate(), 12);   // already past today, so the next one
  assert.equal(parseReset('try again tomorrow at 11:30 PM', NOW).getDate(), 12);
  assert.equal(parseReset('try again in 2 hours', NOW).getTime(), hoursLater(2).getTime());
  assert.equal(parseReset('try again after 3 hours', NOW).getTime(), hoursLater(3).getTime());
  assert.equal(parseReset('available again in 1 hour 30 minutes', NOW).getTime(), hoursLater(1.5).getTime());
  assert.equal(parseReset('in about 45 minutes', NOW).getTime(), NOW.getTime() + 45 * 60e3);
  assert.equal(parseReset('HTTP 429 claim_and_finish', NOW), null);
  assert.equal(parseReset('UTC 10:32:11 err', NOW), null);
});

test('the reset is read from the reset words only, never from the evidence (review #8)', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('A [ab12]'), 'pictures', { evidence: 'error at 10:32 PM on host', resetText: '' }, NOW);
  assert.equal(state.accounts.ab12.blocks.pictures.resetKnown, false);
});

test('ok clears a block; clearing the last one removes the account', () => {
  const state = fresh();
  markBlocked(state, parseAccountRow('A [ab12]'), 'attachments', { evidence: 'x' }, NOW);
  clearBlock(state, 'A [ab12]', 'pictures');
  assert.ok(state.accounts.ab12);
  clearBlock(state, 'A [ab12]', 'attachments');
  assert.equal(state.accounts.ab12, undefined);
});

test('a bare name finds its row by name, case and spaces ignored; with no match it is the current row (review #5)', () => {
  const rows = parseAccountsLine(LINE);
  assert.equal(resolveAccount(fresh(), rows, ' ashkan  sirous ').key, 'cd34');
  assert.throws(() => resolveAccount(fresh(), rows, 'Somebody Else'), /unknown account Somebody Else/);
  assert.throws(() => clearBlock(fresh(), 'Somebody Else', '', rows), /unknown account/);
  assert.equal(resolveAccount(fresh(), rows, '').key, 'ab12');
  assert.equal(resolveAccount(fresh(), rows, 'Elinsoft Support [ab12]').key, 'ab12');
  assert.equal(resolveAccount(fresh(), [], 'unknown').key, '');
});

test('the CLI marks and clears by a bare name so the block really applies', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'accounts-'));
  const file = path.join(dir, 'state.json');
  const cli = (...args) => spawnSync(process.execPath, [SCRIPT, ...args, '--file', file], { encoding: 'utf8' });
  assert.equal(cli('mark', '--account', 'Elinsoft Support', '--accounts', LINE, '--kind', 'attachments', '--evidence', 'HTTP 429').stdout.trim(), 'MARKED Elinsoft Support [ab12]');
  assert.equal(cli('pick', '--need', 'attachments', '--accounts', LINE).stdout.trim(), 'SWITCH tried=["ab12"]');
  assert.equal(cli('ok', '--account', 'elinsoft support', '--accounts', LINE, '--kind', 'attachments').stdout.trim(), 'CLEARED Elinsoft Support [ab12]');
  assert.equal(cli('pick', '--need', 'attachments', '--accounts', LINE).stdout.trim(), 'USE Elinsoft Support [ab12]');
});

test('the CLI marks, lists and picks through a state file, and a bad kind fails', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'accounts-'));
  const file = path.join(dir, 'state.json');
  const cli = (...args) => spawnSync(process.execPath, [SCRIPT, ...args, '--file', file], { encoding: 'utf8' });
  assert.equal(cli('mark', '--account', 'Elinsoft Support [ab12]', '--kind', 'attachments', '--evidence', 'HTTP 429 claim_and_finish').stdout.trim(), 'MARKED Elinsoft Support [ab12]');
  assert.equal(cli('pick', '--need', 'attachments', '--accounts', LINE).stdout.trim(), 'SWITCH tried=["ab12"]');
  assert.match(cli('list').stdout, /Elinsoft Support: blocked attachments/);
  assert.equal(cli('ok', '--account', 'Elinsoft Support [ab12]').stdout.trim(), 'CLEARED Elinsoft Support [ab12]');
  assert.equal(cli('pick', '--need', 'attachments', '--accounts', LINE).stdout.trim(), 'USE Elinsoft Support [ab12]');
  const bad = cli('mark', '--account', 'A [x]', '--kind', 'warnings');
  assert.equal(bad.status, 1);
  assert.match(bad.stdout, /^FAIL kind must be/);
});

test('saving is atomic (no temp file left) and the default state file is one per user, not in a checkout (review #9)', () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'accounts-'));
  const file = path.join(dir, 'sub', 'state.json');
  saveState(file, { accounts: { x: { name: 'X', blocks: {} } } });
  assert.deepEqual(fs.readdirSync(path.dirname(file)), ['state.json']);
  assert.ok(loadState(file).accounts.x);
  assert.equal(DEFAULT_STATE_FILE, path.join(os.homedir(), '.dino', 'chatgpt-accounts.json'));
  const inPrimary = fs.mkdtempSync(path.join(os.tmpdir(), 'primary-'));
  fs.mkdirSync(path.join(inPrimary, '.git'));
  const refused = spawnSync(process.execPath, [SCRIPT, 'list', '--file', path.join(inPrimary, 'tmp', 's.json')], { encoding: 'utf8' });
  assert.equal(refused.status, 1);
  assert.match(refused.stdout, /^FAIL the state file .* inside the primary checkout/);
});

test('run() with no state file knows nothing (pick uses the current account)', () => {
  const file = path.join(fs.mkdtempSync(path.join(os.tmpdir(), 'accounts-')), 'none.json');
  assert.equal(run(['pick', '--accounts', LINE, '--file', file], NOW), 'USE Elinsoft Support [ab12]');
});
