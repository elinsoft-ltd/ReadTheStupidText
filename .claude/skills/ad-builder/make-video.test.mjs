import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  GAP, END, TEASER_TAIL, TEASER_MIN, FREE_END_LINE, SOLD_END_LINE, FREE_BOOKS_LINE, CAPTION_TOLERANCE,
  layoutPieces, pageSpansOf, pickSentenceCount, groupBySentence, teaserPieces, endLines, wrapText, speechStarts, checkCaptionTimes, parseJob, silenceLogOf, teaserTailOf,
} from './make-video.mjs';

const piece = (page, sentence, text, dur) => ({ page, sentence, text, dur, clip: `${text}.m4a` });
const durOf = (e) => e.dur;

test('sentence pick: the most whole sentences that fit the target with the tail and end card', () => {
  const sentences = [6, 6, 6, 6, 6];
  // 3.5 end + 2 tail = 5.5; each sentence adds 6: 4 sentences = 29.5 fits 30, 5 do not
  assert.equal(pickSentenceCount(sentences, 30), 4);
  assert.equal(pickSentenceCount(sentences, 29), 3);
});

test('sentence pick rejects a target outside 20 to 30 s and an opening too short for 20 s', () => {
  assert.throws(() => pickSentenceCount([5, 5], 19), /--target/);
  assert.throws(() => pickSentenceCount([5, 5], 31), /--target/);
  assert.throws(() => pickSentenceCount([2, 2], 25), /too short/);
});

test('teaser cuts only at a sentence end: pieces of one sentence stay together', () => {
  const pieces = [piece(0, 0, 'a', 5), piece(0, 1, 'b', 3), piece(0, 1, 'said', 1), piece(1, 2, 'c', 5), piece(1, 3, 'd', 8)];
  // sentence seconds (each piece + GAP): 5.2, 4.4 (two pieces), 5.2, 8.2. 5.5 + 5.2 + 4.4 + 5.2 = 20.3 fits 21; "d" does not
  const picked = teaserPieces(pieces, durOf, 21);
  assert.deepEqual(picked.map((p) => p.text), ['a', 'b', 'said', 'c']);
  assert.equal(TEASER_MIN <= 20.3, true);
});

test('a piece with no sentence number cannot be cut at a sentence end', () => {
  assert.throws(() => groupBySentence([{ page: 0, text: 'x' }]), /sentence number/);
});

test('caption times: each caption runs from the start to the end of its own clip, with GAP between clips', () => {
  const { segs, storyEnd } = layoutPieces([piece(0, 0, 'a', 2), piece(0, 1, 'b', 1.5)], durOf);
  assert.deepEqual(segs.map((s) => [s.start, s.end]), [[0, 2], [2 + GAP, 3.5 + GAP]]);
  assert.ok(Math.abs(storyEnd - (3.5 + 2 * GAP)) < 1e-9);
});

test('page spans: a page lasts from its first piece to the next page first piece, the last to the story end', () => {
  const { segs, storyEnd } = layoutPieces([piece(0, 0, 'a', 2), piece(1, 1, 'b', 1)], durOf);
  const spans = pageSpansOf(segs, 2, storyEnd);
  assert.deepEqual(spans.map((s) => [s.p, s.start, s.end]), [[0, 0, 2 + GAP], [1, 2 + GAP, storyEnd]]);
  assert.throws(() => pageSpansOf(segs, 3, storyEnd), /page 3 has no narrated piece/);
});

test('end line: free promises the rest free; sold says Hear and names the free books; neither has a QR line', () => {
  assert.deepEqual(endLines('free'), { main: FREE_END_LINE, sub: null, link: 'link in bio' });
  assert.deepEqual(endLines('sold'), { main: SOLD_END_LINE, sub: FREE_BOOKS_LINE, link: 'link in bio' });
  assert.match(FREE_END_LINE, /free/);
  assert.doesNotMatch(SOLD_END_LINE, /free/);
  assert.throws(() => endLines('paid'), /--sale/);
});

test('wrapText breaks at spaces within the width', () => {
  assert.equal(wrapText('one two three four', 8), 'one two\nthree\nfour');
});

test('silencedetect log: speech starts are the silence ends, plus 0 when the sound does not open with silence', () => {
  const log = '[silencedetect @ x] silence_start: 2.1\n[silencedetect @ x] silence_end: 2.45 | silence_duration: 0.35\n[silencedetect @ x] silence_start: 5\n[silencedetect @ x] silence_end: 5.3 | silence_duration: 0.3';
  assert.deepEqual(speechStarts(log), [0, 2.45, 5.3]);
  assert.deepEqual(speechStarts('silence_start: 0\nsilence_end: 0.2 | silence_duration: 0.2'), [0.2]);
});

test('caption check: a start within the tolerance of a speech start passes, one outside fails', () => {
  const [ok, late] = checkCaptionTimes([{ start: 2.4, end: 4.5 }, { start: 5.0, end: 7 }], [2.45, 5.5]);
  assert.equal(ok.ok, true);
  assert.equal(late.ok, false);
  assert.equal(CAPTION_TOLERANCE, 0.3);
  assert.equal(checkCaptionTimes([{ start: 1, end: 2 }], []).at(0).ok, false);
});

test('command line: the old call keeps working and the teaser call parses', () => {
  assert.deepEqual(parseJob(['three-little-pigs', '3', 'docs/p']), { stem: 'three-little-pigs', teaser: false, pages: 3, packFolder: 'docs/p', lang: 'en' });
  assert.deepEqual(parseJob(['goldilocks', '--teaser', 'docs/p', '--target', '25', '--sale', 'sold']), { stem: 'goldilocks', teaser: true, packFolder: 'docs/p', target: 25, sale: 'sold', lang: 'en', checkOnly: false });
  assert.equal(parseJob(['goldilocks', '--teaser', 'docs/p', '--target', '25', '--sale', 'sold', '--check-only']).checkOnly, true);
  assert.throws(() => parseJob(['goldilocks', '--teaser', 'docs/p', '--target', '25']), /--sale/);
  assert.throws(() => parseJob(['goldilocks', 'x', 'docs/p']), /whole number/);
  assert.equal(END + TEASER_TAIL, 5.5);
});

test('teaser tail: the unspoken next picture is added only when the book has it', () => {
  assert.equal(teaserTailOf(true), TEASER_TAIL);
  assert.equal(teaserTailOf(false), 0);
});

test('caption check, per clip: a pause inside the previous clip cannot stand in for a mis-timed caption', () => {
  const segs = [{ start: 0, end: 2.6 }, { start: 2.8, end: 4.8 }, { start: 5.0, end: 7 }];
  // clip 3 really starts at 5.5 (caption 0.5 s early); a pause inside clip 2 ends at 4.72, 0.28 s from the caption.
  const speech = [0, 2.8, 4.72, 5.5, 7.2];
  const [a, b, c] = checkCaptionTimes(segs, speech, 7.2);
  assert.deepEqual([a.ok, b.ok, c.ok], [true, true, false]);
  assert.equal(c.nearest, 5.5);
  // the old nearest-of-any rule would have passed it
  assert.ok(Math.abs(4.72 - 5.0) <= CAPTION_TOLERANCE);
});

test('caption check: speech starts at or after the story end (end-of-stream silence) are ignored', () => {
  const segs = [{ start: 0, end: 2 }];
  assert.equal(checkCaptionTimes(segs, [3.1], 3.0)[0].ok, false);
  assert.equal(checkCaptionTimes(segs, [0.1, 3.1], 3.0)[0].ok, true);
});

test('caption check: clips are matched one to one, so a missing speech start fails the later caption', () => {
  const segs = [{ start: 0, end: 2 }, { start: 2.2, end: 4 }];
  assert.deepEqual(checkCaptionTimes(segs, [0], 4.2).map((c) => c.ok), [true, false]);
});

test('silence log: ffmpeg missing, failing or silent output fails with a clear message', () => {
  assert.throws(() => silenceLogOf({ error: new Error('spawn ffmpeg ENOENT'), status: null, stderr: null }), /could not run ffmpeg: spawn ffmpeg ENOENT/);
  assert.throws(() => silenceLogOf({ status: 1, stderr: 'a.mp4: No such file or directory' }), /exited with 1: a\.mp4: No such file/);
  assert.throws(() => silenceLogOf({ status: 0, stderr: 'Input #0 ...' }), /no silencedetect lines/);
  assert.equal(silenceLogOf({ status: 0, stderr: 'silence_start: 2' }), 'silence_start: 2');
});
