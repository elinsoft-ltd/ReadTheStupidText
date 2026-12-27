// Slice 728 item D1. Run: node --test ".github/scripts/mac-minutes.test.mjs"
import test from 'node:test';
import assert from 'node:assert/strict';
import { formatReport, minutesPerDay, minutesPerWeek, readRange, readUsage } from './mac-minutes.mjs';

const mac = (date, quantity, other = {}) => ({ date: `${date}T13:55:49Z`, quantity, sku: 'Actions macOS 3-core', unitType: 'Minutes', repositoryName: 'ReadTheStupidText', ...other });
// The bill of 9 to 22 December 2026, read 2026-12-24 (docs/plan/notes/2026-12-24-mac-runners.md).
const BASELINE = [471, 409, 481, 653, 308, 366, 566, 374, 336, 118, 720, 759, 364, 680].map((n, i) => mac(`2026-12-${String(i + 9).padStart(2, '0')}`, n));
const RANGE = { from: '2026-12-09', to: '2026-12-22' };

test('the baseline fortnight adds up to 6,605 minutes, split into weeks from Monday', () => {
    const perDay = minutesPerDay([mac('2026-12-08', 43), ...BASELINE, mac('2026-12-23', 29)], RANGE);
    assert.deepEqual(minutesPerWeek(perDay), [
        { monday: '2026-12-07', days: 5, minutes: 2322 }, { monday: '2026-12-14', days: 7, minutes: 3239 }, { monday: '2026-12-21', days: 2, minutes: 1044 }]);
    assert.match(formatReport(perDay), /2026-12-07 {2}2322 {2}\(5 of 7 days\)\n2026-12-14 {2}3239\n[^]*: 6605 minutes, 7\.9 hours a day$/);
});

test('rows of one day add up, a day with no row is 0, and other machines, units and repos are left out', () => {
    const items = [mac('2026-12-09', 5), mac('2026-12-09', 7), mac('2026-12-09', 9, { sku: 'Actions Linux' }), mac('2026-12-09', 9, { unitType: 'GigabyteHours' }), mac('2026-12-09', 9, { repositoryName: 'other' })];
    assert.deepEqual(minutesPerDay(items, { from: '2026-12-09', to: '2026-12-10' }), [{ day: '2026-12-09', minutes: 12 }, { day: '2026-12-10', minutes: 0 }]);
});

test('without dates the range is the 14 full days up to yesterday; a bad date or order is refused', () => {
    assert.deepEqual(readRange({}, Date.parse('2026-12-23T19:00:00Z')), RANGE);
    for (const bad of [{ from: '2026-12-32' }, { to: '2026-02-30' }, { from: '2026-12-10', to: '2026-12-09' }]) assert.throws(() => readRange(bad, Date.now()));
});

test('a range over new year asks the bill for both months', () => {
    const asked = [];
    readUsage({ from: '2026-12-31', to: '2027-01-01' }, (args) => { asked.push(args[1].split('?')[1]); return '{"usageItems":[]}'; });
    assert.deepEqual(asked, ['year=2026&month=12', 'year=2027&month=1']);
});

test('a --to of today or later is refused: an unfinished day would count as a whole one', () => {
    const now = Date.parse('2026-12-23T19:00:00Z');
    assert.deepEqual(readRange({ to: '2026-12-22' }, now), { from: '2026-12-09', to: '2026-12-22' });
    for (const to of ['2026-12-23', '2026-12-27']) assert.throws(() => readRange({ from: '2026-12-09', to }, now), /not a finished day.*latest is 2026-12-22/);
});
