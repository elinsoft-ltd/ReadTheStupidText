// Slice 633 item 13: which releases the clean-up deletes. Made-up data only; nothing here calls GitHub.
import test from 'node:test';
import assert from 'node:assert/strict';
import { selectOldDrafts, listAllReleases, MAX_AGE_MS } from './ios-sim-shot-drafts.mjs';

const NOW = Date.parse('2026-12-27T12:00:00Z');
const ago = (ms) => new Date(NOW - ms).toISOString();
const draft = (tag, created_at, extra = {}) => ({ id: 1, tag_name: tag, draft: true, created_at, ...extra });
const tags = (list) => list.map((release) => release.tag_name);

test('an old matching draft is chosen', () => {
    const old = draft('ios-sim-shots-dino-100-1', ago(MAX_AGE_MS + 1000));
    assert.deepEqual(selectOldDrafts([old], NOW, '999'), [old]);
});

test('a published release is kept', () => {
    assert.deepEqual(selectOldDrafts([draft('ios-sim-shots-dino-100-1', ago(MAX_AGE_MS * 3), { draft: false })], NOW), []);
});

test('another prefix is kept', () => {
    const others = ['store-shots-dino-ipad-1-1', 'dino-v1.2.3', 'ios-sim-shots-rtst-1-1', 'x-ios-sim-shots-dino-1-1'];
    assert.deepEqual(selectOldDrafts(others.map((tag) => draft(tag, ago(MAX_AGE_MS * 3))), NOW), []);
});

test('a draft younger than 7 days is kept', () => {
    assert.deepEqual(selectOldDrafts([draft('ios-sim-shots-dino-100-1', ago(MAX_AGE_MS - 1000))], NOW), []);
});

test('a draft exactly at the 7-day edge is kept', () => {
    assert.deepEqual(selectOldDrafts([draft('ios-sim-shots-dino-100-1', ago(MAX_AGE_MS))], NOW), []);
});

test('a missing or unreadable date keeps the draft', () => {
    const list = [draft('ios-sim-shots-dino-1-1', undefined), draft('ios-sim-shots-dino-2-1', ''), draft('ios-sim-shots-dino-3-1', 'not a date'), draft('ios-sim-shots-dino-4-1', null)];
    assert.deepEqual(selectOldDrafts(list, NOW), []);
});

test('the draft of the current run is kept, any attempt', () => {
    const list = [draft('ios-sim-shots-dino-555-1', ago(MAX_AGE_MS * 9)), draft('ios-sim-shots-dino-555-2', ago(MAX_AGE_MS * 9)), draft('ios-sim-shots-dino-5555-1', ago(MAX_AGE_MS * 9))];
    assert.deepEqual(tags(selectOldDrafts(list, NOW, 555)), ['ios-sim-shots-dino-5555-1']);
});

test('a release without a tag, or null, is kept', () => {
    assert.deepEqual(selectOldDrafts([{ draft: true, created_at: ago(MAX_AGE_MS * 3) }, null], NOW), []);
});

test('the list reads every page until a short one', () => {
    const page = (n) => Array.from({ length: n }, (_, i) => ({ id: i }));
    const asked = [];
    const all = listAllReleases('o/r', (p) => { asked.push(p); return p < 3 ? page(100) : page(7); });
    assert.deepEqual(asked, [1, 2, 3]);
    assert.equal(all.length, 207);
});

test('an old Duo store-shot draft is chosen, the current run\'s is kept', () => {
    const list = [draft('store-shots-dino-iphone-duo-outer-100-1', ago(MAX_AGE_MS * 2)), draft('store-shots-dino-iphone-duo-inner-555-2', ago(MAX_AGE_MS * 2))];
    assert.deepEqual(tags(selectOldDrafts(list, NOW, 555)), ['store-shots-dino-iphone-duo-outer-100-1']);
});

test('the oldest drafts come first, so a cut-off backlog loses the newest', () => {
    const list = [draft('ios-sim-shots-dino-3-1', ago(MAX_AGE_MS * 2)), draft('ios-sim-shots-dino-1-1', ago(MAX_AGE_MS * 4)), draft('ios-sim-shots-dino-2-1', ago(MAX_AGE_MS * 3))];
    assert.deepEqual(tags(selectOldDrafts(list, NOW)), ['ios-sim-shots-dino-1-1', 'ios-sim-shots-dino-2-1', 'ios-sim-shots-dino-3-1']);
});
