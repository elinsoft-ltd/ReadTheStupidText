import test from 'node:test';
import assert from 'node:assert/strict';

import { siteChecksNeeded } from './site-checks-needed.mjs';

test('Slice 675 C3: a pin change of the content store needs no site checks alone, but does with a worker change', () => {
    assert.equal(siteChecksNeeded(['content.lock']), false);
    assert.equal(siteChecksNeeded(['content.lock', 'content/dino/b/story.md']), false);
    assert.equal(siteChecksNeeded(['content.lock', 'worker/stories.ts']), true);
});

test('Slice 239: a push that only touches Dino book content needs no site checks', () => {
    assert.equal(siteChecksNeeded(['content/dino/new-book/story.md', 'content/dino/new-book/pictures/1.jpg', 'content/dino/old/book.json']), false);
});

test('Slice 694: flyers and ad packs live in the private marketing repo, so a path under docs/marketing is an ordinary change', () => {
    assert.equal(siteChecksNeeded(['docs/marketing/packs/a/flyer.pdf']), true);
});

test('Slice 540: a push that only touches Claude config needs no site checks', () => {
    assert.equal(siteChecksNeeded(['.claude/merge-gate.json', '.claude/skills/store-listing/SKILL.md']), false);
    assert.equal(siteChecksNeeded(['.claude/merge-gate.json', 'worker/stories.ts']), true);
});

test('anything else, an empty or an unknown change set runs the site checks', () => {
    assert.equal(siteChecksNeeded(['content/dino/new-book/story.md', 'worker/stories.ts']), true);
    assert.equal(siteChecksNeeded(['README.md']), true);
    assert.equal(siteChecksNeeded([]), true);
    assert.equal(siteChecksNeeded(null), true);
});
