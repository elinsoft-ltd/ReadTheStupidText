import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { selectTracks, isCandidate, creditLine, ALLOWED_LICENSES, readLicences, selectedTracks, PICKS_FILE } from './music-lib.mjs';
import { filterChain, probeSeconds } from './encode-tracks.mjs';
import { validatePicks, buildManifest } from './build-pack.mjs';
import { pageNamesLicence } from './fetch-tracks.mjs';

const r = (o) => ({ id: 'x' + Math.random(), title: 'Soft', creator: 'a', license: 'cc0', duration: 200000, url: 'u', mature: false, ...o });

test('licences: never sa, nc or nd', () => {
  assert.deepEqual(ALLOWED_LICENSES, ['cc0', 'pdm', 'by']);
  for (const l of ['by-sa', 'by-nc', 'by-nd', 'by-nc-sa']) assert.equal(isCandidate(r({ license: l })), false);
});
test('length 2-6 minutes only', () => {
  assert.equal(isCandidate(r({ duration: 60000 })), false);
  assert.equal(isCandidate(r({ duration: 400000 })), false);
});
test('select: CC0 first, at most 3 per author, count honoured', () => {
  const rs = [...Array(6).fill(0).map(() => r({ license: 'by', creator: 'b' })), ...Array(5).fill(0).map(() => r({ creator: 'c' }))];
  const out = selectTracks(rs, 20);
  assert.equal(out[0].license, 'cc0');
  assert.equal(out.filter((t) => t.creator === 'c').length, 3);
  assert.equal(out.filter((t) => t.creator === 'b').length, 3);
});
test('fade out starts two seconds before the end', () => {
  assert.match(filterChain(100), /afade=t=out:st=98\.000:d=2/);
});
test('picks need exactly 10 known distinct ids', () => {
  const lic = Array.from({ length: 12 }, (_, i) => ({ id: 't' + i }));
  const order = lic.slice(0, 10).map((t) => t.id);
  validatePicks({ order, defaultLoudness: 0.4 }, lic);
  assert.throws(() => validatePicks({ order: order.slice(1), defaultLoudness: 0.4 }, lic));
  assert.throws(() => validatePicks({ order: [...order.slice(1), 't0', ], defaultLoudness: 2 }, lic));
  assert.throws(() => validatePicks({ order: [...order.slice(1), 'zz'], defaultLoudness: 0.4 }, lic));
});
test('credits only for CC BY', () => {
  assert.equal(creditLine({ license: 'cc0', attribution: 'a' }), null);
  const by = { id: 'a', title: 'Calm', author: 'Ann', license: 'by', licenseText: 'Creative Commons Attribution (CC BY)', licenseVersion: '4.0', licenseUrl: 'https://creativecommons.org/licenses/by/4.0/' };
  const line = creditLine(by);
  for (const part of ['Calm', 'Ann', '4.0', 'https://creativecommons.org/licenses/by/4.0/', 'Adapted']) assert.ok(line.includes(part), part);
  const m = buildManifest({ order: ['a', 'b'], defaultLoudness: 0.3 }, [by, { id: 'b', license: 'cc0' }], [], '1');
  assert.deepEqual(m.credits, [line]);
});
test('a CC BY track with no author or licence URL cannot be credited', () => {
  assert.throws(() => creditLine({ id: 'a', license: 'by', attribution: null, licenseUrl: 'u' }), /cannot be credited/);
  assert.throws(() => creditLine({ id: 'a', license: 'by', author: 'A' }), /cannot be credited/);
});
test('page check: the exact deed URL only', () => {
  const cc0 = { license: 'cc0', licenseUrl: 'https://creativecommons.org/publicdomain/zero/1.0/' };
  const by = { license: 'by', licenseUrl: 'https://creativecommons.org/licenses/by/4.0/' };
  assert.equal(pageNamesLicence('<a href="https://creativecommons.org/publicdomain/zero/1.0/">', cc0), true);
  assert.equal(pageNamesLicence('<a href="https://creativecommons.org/publicdomain/zero/1.0/deed.en">', { ...cc0, licenseUrl: cc0.licenseUrl + 'deed.en/' }), true);
  assert.equal(pageNamesLicence('nothing', by), false);
  assert.equal(pageNamesLicence('<a href="https://creativecommons.org/licenses/by-nc/4.0/">Attribution-NonCommercial</a>', by), false);
  assert.equal(pageNamesLicence('<a href="https://creativecommons.org/licenses/by-sa/4.0/">Attribution</a>', by), false);
  assert.equal(pageNamesLicence('<a href="https://creativecommons.org/licenses/by/3.0/">Attribution</a>', by), false);
  assert.equal(pageNamesLicence('<p>Filter: CC0, Creative Commons 0</p>', cc0), false);
  assert.equal(pageNamesLicence('<a href="https://creativecommons.org/licenses/by/4.0/">', by), true);
});
test('titles: whole words only, so calm tracks are not dropped', () => {
  for (const title of ['Passing Clouds', 'Window Light', 'Lullaby for a Sleeping Childhood', 'Rock-a-bye Moon', 'Bassoon Dream']) assert.equal(isCandidate(r({ title })), true, title);
  for (const title of ['Vocal Mix', 'Forest Rain', 'Dark Drums']) assert.equal(isCandidate(r({ title })), false, title);
});
test('--picks fails at once with a clear error when picks.json is missing or wrong', () => {
  assert.equal(selectedTracks([]).length, 40);
  if (!existsSync(PICKS_FILE)) assert.throws(() => selectedTracks(['--picks']), /picks\.json is missing/);
  const lic = [{ id: 'a' }];
  assert.throws(() => selectedTracks(['--picks'], lic));
});
test('licences.json: every record carries source, author, licence text and date, and no restricted licence', () => {
  const ts = readLicences();
  assert.equal(ts.length, 40); // 20 from round 1 plus 20 added in round 2 (Slice 483)
  for (const t of ts) {
    for (const k of ['sourcePageUrl', 'downloadUrl', 'author', 'licenseText', 'licenseUrl', 'dateFound']) assert.ok(t[k], `${t.id} ${k}`);
    assert.ok(ALLOWED_LICENSES.includes(t.license));
  }
});
test('a missing ffprobe is reported as not found, not as an unreadable file', () => {
  assert.throws(() => probeSeconds('no-such-ffprobe-binary', 'x.m4a'), /not found/);
});
