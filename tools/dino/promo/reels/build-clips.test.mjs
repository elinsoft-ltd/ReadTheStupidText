// Slice 671 D9: a segment's `cover` is either `true` (the file's default box) or its own box (the Jack player's "This part has no sound" label).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { segmentFilter, loadClips } from './build-clips.mjs';

const DEFAULT = { x: 1, y: 2, w: 3, h: 4, color: '0xAAAAAA' };

test('cover true paints the default box, an object paints its own, none paints nothing', () => {
  const seg = { from: 0, to: 1 };
  assert.match(segmentFilter({ ...seg, cover: true }, 0, 's0', DEFAULT), /drawbox=x=1:y=2:w=3:h=4:color=0xAAAAAA/);
  assert.match(segmentFilter({ ...seg, cover: { x: 9, y: 8, w: 7, h: 6, color: '0xBBBBBB' } }, 0, 's0', DEFAULT), /drawbox=x=9:y=8:w=7:h=6:color=0xBBBBBB/);
  assert.doesNotMatch(segmentFilter(seg, 0, 's0', DEFAULT), /drawbox/);
});

test('the Jack clip covers the "no sound" label with its own box, below the card and above the player buttons', () => {
  const jack = loadClips().clips.find((c) => c.id === 'jack');
  const box = jack.segments[0].cover;
  assert.equal(typeof box, 'object');
  assert.ok(box.y >= 1345 && box.y + box.h <= 1510, 'the box stays between the text card (ends y 1340) and the pause button (starts y 1518)');
});
