import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';

import { Difference, describeDifference, differingBooks, readBooks } from './compare-live-store.mjs';

const BOOKS = [
    { stem: 'a', id: 'id-a', kind: 'store', version: 3 },
    { stem: 'b', id: 'id-b', kind: 'store', version: 2 },
    { stem: 'c', id: 'id-c', kind: 'store', version: 1 },
    { stem: 'd', id: 'id-d', kind: 'starter', version: 1 },
];
const LIVE = [{ id: 'id-a', version: 3 }, { id: 'id-b', version: 5 }];

test('names a book that is not live and a book with another version, leaves equal and non-store books out', () => {
    assert.deepEqual(differingBooks(BOOKS, LIVE).map(({ stem, kind, local, live }) => ({ stem, kind, local, live })), [
        { stem: 'b', kind: Difference.Version, local: 2, live: 5 },
        { stem: 'c', kind: Difference.Missing, local: 1, live: null },
    ]);
});

test('describeDifference says which book and why', () => {
    assert.match(describeDifference({ stem: 'b', kind: Difference.Version, local: 2, live: 5 }), /^b: .*version 2.*live store says 5/);
    assert.match(describeDifference({ stem: 'c', kind: Difference.Missing, local: 1, live: null }), /^c: not in the live store list/);
});

test('readBooks reads id, kind (lower-cased) and version of each folder with a book.json', () => {
    const root = mkdtempSync(join(tmpdir(), 'compare-live-'));
    try {
        mkdirSync(join(root, 'x'));
        writeFileSync(join(root, 'x', 'book.json'), JSON.stringify({ kind: 'Store', id: 'id-x', version: 7 }));
        mkdirSync(join(root, 'nobook'));
        assert.deepEqual(readBooks(root), [{ stem: 'x', id: 'id-x', kind: 'store', version: 7 }]);
    } finally {
        rmSync(root, { recursive: true, force: true });
    }
});
