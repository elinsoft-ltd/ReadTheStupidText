// Slice 696: a newer push closes the older open content pull requests of the same slice. An injected gh; no network.
import assert from 'node:assert/strict';
import { test } from 'node:test';

import { closeOlderOfSlice, hasSliceLine, prNumberOf, resolveSliceId, sliceIdOfBranch } from './supersede.mjs';

const NEW_URL = 'https://github.com/elinsoft-ltd/dino-content/pull/10';
const pr = (number, body) => ({ number, url: `https://github.com/elinsoft-ltd/dino-content/pull/${number}`, body });

/** A fake gh: `list` answers `open`; a close of a number in `failing` throws. Records every close. */
function fakeGh(open, { failing = [], listFails = false } = {}) {
    const closes = [];
    const gh = (args) => {
        if (args[1] === 'list') {
            if (listFails) throw new Error('list down');
            return JSON.stringify(open);
        }
        assert.equal(args[1], 'close');
        if (failing.includes(Number(args[2]))) throw new Error('close denied');
        closes.push({ number: Number(args[2]), comment: args[args.indexOf('--comment') + 1] });
        return '';
    };
    return { gh, closes };
}

const run = (open, id, extra) => {
    const fake = fakeGh(open, extra);
    const warnings = [];
    const closed = closeOlderOfSlice({ gh: fake.gh, id, newUrl: NEW_URL, warn: (line) => warnings.push(line) });
    return { ...fake, closed, warnings };
};

test('an older open pull request of the same slice is closed with a note naming the new one; its branch is not touched', () => {
    const { closes, closed } = run([pr(7, 'x\n\nSlice: 664e\n'), pr(8, 'Slice: 664e')], '664e');
    assert.deepEqual(closes, [{ number: 7, comment: `Replaced by ${NEW_URL}` }, { number: 8, comment: `Replaced by ${NEW_URL}` }]);
    assert.equal(closed.length, 2);
});

test('another slice and an unmarked pull request are never closed', () => {
    const { closes } = run([pr(7, 'Slice: 664f'), pr(8, 'no marker at all'), pr(9, null), pr(6, 'Slice: 664e')], '664e');
    assert.deepEqual(closes.map((c) => c.number), [6]);
});

test('664e never matches 664 or 664f, and 664 never matches 664e', () => {
    assert.deepEqual(run([pr(3, 'Slice: 664'), pr(4, 'Slice: 664f'), pr(5, 'Slice: 6640')], '664e').closes, []);
    assert.deepEqual(run([pr(3, 'Slice: 664e'), pr(4, 'Slice: 664 and more')], '664').closes, []);
    assert.equal(hasSliceLine('a\r\nSlice: 664e\r\n', '664e'), true);
});

test('a newer or equal pull request is left open', () => {
    const { closes } = run([pr(10, 'Slice: 664e'), pr(11, 'Slice: 664e'), pr(9, 'Slice: 664e')], '664e');
    assert.deepEqual(closes.map((c) => c.number), [9]);
});

test('no slice id: nothing is listed or closed', () => {
    const { closes, closed } = run([pr(7, 'Slice: 664e')], null);
    assert.deepEqual([closes, closed], [[], []]);
});

test('a failed close warns once with the address, the others are still closed and nothing throws', () => {
    const { closes, warnings, closed } = run([pr(7, 'Slice: 1a'), pr(8, 'Slice: 1a')], '1a', { failing: [7] });
    assert.deepEqual(closes.map((c) => c.number), [8]);
    assert.equal(closed.length, 1);
    assert.equal(warnings.length, 1);
    assert.match(warnings[0], /pull\/7/);
});

test('a failed list warns and closes nothing', () => {
    const { closes, warnings } = run([], '1a', { listFails: true });
    assert.deepEqual(closes, []);
    assert.equal(warnings.length, 1);
});

test('the slice id is read from the public branch name; --slice wins; any other branch gives none', () => {
    assert.equal(sliceIdOfBranch('feat/s664e'), '664e');
    assert.equal(sliceIdOfBranch('feat/s664e-2'), '664e');
    assert.equal(sliceIdOfBranch('feat/s696'), '696');
    for (const other of ['main', 'fix/s664e', 'feat/foo', 'feat/s', 'feat/s664e/x', '', null]) assert.equal(sliceIdOfBranch(other), null, String(other));
    assert.equal(resolveSliceId('12b', 'feat/s664e'), '12b');
    assert.equal(resolveSliceId(undefined, 'main'), null);
    assert.throws(() => resolveSliceId('x y', 'main'), /--slice must be a slice id/);
});

test('the number is read from the end of a pull request address', () => {
    assert.equal(prNumberOf(NEW_URL), 10);
    assert.equal(prNumberOf('https://example.invalid/pr/1'), 1);
    assert.equal(prNumberOf('no number'), null);
});
