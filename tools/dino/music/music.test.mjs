import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync, mkdtempSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { selectTracks, isCandidate, creditLine, ALLOWED_LICENSES, readLicences, selectedTracks, PICKS_FILE, licenceVersionAllowed, trackId, publishedTrackName, trackListName, reusableTracks, sha256File, trackFileName } from './music-lib.mjs';
import { parseExtendCount, notYetKnown } from './find-candidates.mjs';
import { filterChain, probeSeconds, isEncoded, needsEncode, tempName } from './encode-tracks.mjs';
import { validatePicks, buildManifest, buildTrackList, readPrevious, sourceFor } from './build-pack.mjs';
import { pageNamesLicence, isFetched } from './fetch-tracks.mjs';
import { createHash } from 'node:crypto';
import { utimesSync } from 'node:fs';

let counter = 0;
const r = (o) => ({ id: `id${String(++counter).padStart(6, '0')}`, title: 'Soft', creator: 'a', license: 'cc0', duration: 200000, url: 'u', mature: false, ...o });

test('licences: never sa, nc or nd', () => {
  assert.deepEqual(ALLOWED_LICENSES, ['cc0', 'pdm', 'by']);
  for (const l of ['by-sa', 'by-nc', 'by-nd', 'by-nc-sa']) assert.equal(isCandidate(r({ license: l })), false);
});
test('length 2-6 minutes only', () => {
  assert.equal(isCandidate(r({ duration: 60000 })), false);
  assert.equal(isCandidate(r({ duration: 400000 })), false);
});
test('select: CC0 first, at most 3 per author, count honoured', () => {
  const rs = [...Array(6).fill(0).map(() => r({ license: 'by', license_version: '4.0', creator: 'b' })), ...Array(5).fill(0).map(() => r({ creator: 'c' }))];
  const out = selectTracks(rs, 20);
  assert.equal(out[0].license, 'cc0');
  assert.equal(out.filter((t) => t.creator === 'c').length, 3);
  assert.equal(out.filter((t) => t.creator === 'b').length, 3);
});
test('fade out starts two seconds before the end', () => {
  assert.match(filterChain(100), /afade=t=out:st=98\.000:d=2/);
});
test('picks need exactly 9 known distinct ids', () => {
  const lic = Array.from({ length: 12 }, (_, i) => ({ id: 't' + i }));
  const order = lic.slice(0, 9).map((t) => t.id);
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
test('Slice 656a: each track is its own file, named by id and sha8, and the track list pins every field', () => {
  const sha = 'abcdef0123456789'.repeat(4);
  assert.equal(publishedTrackName({ id: 'dunes-1' }, sha), 'dino-music-dunes-1-abcdef01.m4a');
  assert.equal(trackListName('2'), 'dino-music-tracks-2.json');
  const manifest = { version: '2', defaultLoudness: 0.45, credits: ['c'], tracks: [{ id: 'dunes-1', title: 'Dunes', author: 'A', file: 'dunes-1.m4a', seconds: 200, sha256: sha, order: 1 }] };
  const lic = [{ id: 'dunes-1', license: 'cc0' }];
  const list = buildTrackList(manifest, lic, { 'dunes-1': 1234 });
  assert.equal(list.id, 'dino-music-tracks');
  assert.deepEqual(list.tracks, [{ id: 'dunes-1', title: 'Dunes', author: 'A', file: 'dino-music-dunes-1-abcdef01.m4a', seconds: 200, sha256: sha, sizeBytes: 1234, order: 1 }]);
  assert.deepEqual(list.licences, lic);
  assert.deepEqual([list.version, list.defaultLoudness, list.credits], ['2', 0.45, ['c']]);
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
test('CC BY: only versions 3.0 and 4.0 are taken; CC0 needs no version', () => {
  assert.equal(isCandidate(r({ license: 'by', license_version: '4.0' })), true);
  assert.equal(isCandidate(r({ license: 'by', license_version: '3.0' })), true);
  for (const v of ['2.0', '2.5', undefined]) assert.equal(isCandidate(r({ license: 'by', license_version: v })), false, String(v));
  assert.equal(isCandidate(r({ license: 'cc0', license_version: '1.0' })), true);
});
test('MIDI is refused: by extension, with a query string, and by Openverse filetype', () => {
  assert.equal(isCandidate(r({ url: 'https://x/a.mid' })), false);
  assert.equal(isCandidate(r({ url: 'https://x/a.midi?download=1' })), false);
  assert.equal(isCandidate(r({ url: 'https://x/a.mp3?name=b.mid' })), true);
  assert.equal(isCandidate(r({ url: 'https://x/download/42', filetype: 'mid' })), false);
  assert.equal(isCandidate(r({ url: 'https://x/a.mp3', filetype: 'mp3' })), true);
});
test('--extend: existing entries count toward the creator cap and are not picked twice by id', () => {
  const fresh = [...Array(5).fill(0).map((_, i) => r({ creator: 'A', title: `A${i}` })), r({ creator: 'B', title: 'B0' })];
  const existing = [{ id: 'old-1', author: 'A' }, { id: 'old-2', author: 'A' }];
  const out = selectTracks(fresh, 10, 3, existing);
  assert.equal(out.filter((t) => t.creator === 'A').length, 1); // cap 3, two already kept
  assert.equal(out.length, 2);
  const same = r({ creator: 'C', title: 'Again' });
  assert.deepEqual(selectTracks([same], 5, 3, [{ id: trackId(same), author: 'C' }]), []);
});
test('--extend needs a whole number above 0', () => {
  assert.equal(parseExtendCount(['--extend', '5']), 5);
  for (const argv of [['--extend'], ['--extend', '--dry-run'], ['--extend', '0'], ['--extend', 'x'], ['--extend', '-3']]) assert.throws(() => parseExtendCount(argv), /usage/, argv.join(' '));
});
test('--missing: an absent, empty or unreadable output is encoded again; a whole one is skipped', () => {
  const dir = mkdtempSync(join(tmpdir(), 'music-'));
  try {
    const whole = join(dir, 'whole.m4a'); const empty = join(dir, 'empty.m4a'); const bad = join(dir, 'bad.m4a');
    writeFileSync(whole, 'abc'); writeFileSync(empty, ''); writeFileSync(bad, 'abc');
    const probe = (p) => { if (p === bad) throw new Error('cannot read'); return 10; };
    assert.equal(isEncoded(whole, probe), true);
    assert.equal(isEncoded(empty, probe), false);
    assert.equal(isEncoded(bad, probe), false);
    assert.equal(isEncoded(join(dir, 'none.m4a'), probe), false);
  } finally { rmSync(dir, { recursive: true, force: true }); }
});
test('--picks fails at once with a clear error when picks.json is missing or wrong', () => {
  assert.equal(selectedTracks([]).length, readLicences().length);
  if (!existsSync(PICKS_FILE)) assert.throws(() => selectedTracks(['--picks']), /picks\.json is missing/);
  const lic = [{ id: 'a' }];
  assert.throws(() => selectedTracks(['--picks'], lic));
});
test('licences.json: every record carries source, author, licence text and date, and no restricted licence', () => {
  const ts = readLicences();
  assert.ok(ts.length >= 20);
  assert.equal(new Set(ts.map((t) => t.id)).size, ts.length, 'ids are unique');
  assert.equal(new Set(ts.map((t) => t.sourcePageUrl)).size, ts.length, 'source pages are unique');
  for (const t of ts) {
    for (const k of ['sourcePageUrl', 'downloadUrl', 'author', 'licenseText', 'licenseUrl', 'dateFound']) assert.ok(t[k], `${t.id} ${k}`);
    assert.ok(ALLOWED_LICENSES.includes(t.license));
    assert.ok(licenceVersionAllowed(t.license, t.licenseVersion), `${t.id} licence version ${t.licenseVersion}`);
    if (t.license === 'by') assert.ok(creditLine(t), t.id);
  }
});
test('a missing ffprobe is reported as not found, not as an unreadable file', () => {
  assert.throws(() => probeSeconds('no-such-ffprobe-binary', 'x.m4a'), /not found/);
});
test('--extend never adds an author who already has 3 or more kept entries, and keeps none out of the list', () => {
  const existing = [1, 2, 3].map((n) => ({ id: `kept-${n}`, author: 'full' }));
  const out = selectTracks([r({ creator: 'full' }), r({ creator: 'full' }), r({ creator: 'new' })], 5, 3, existing);
  assert.deepEqual(out.map((t) => t.creator), ['new']);
  const four = [1, 2, 3, 4].map((n) => ({ id: `kept-${n}`, author: 'over' })); // round-1 tracks may already exceed the cap
  assert.deepEqual(selectTracks([r({ creator: 'over' })], 5, 3, four), []);
});
test('--extend skips a result whose download URL is already in licences.json', () => {
  const existing = [{ sourcePageUrl: 'p1', downloadUrl: 'd1' }];
  const results = [{ foreign_landing_url: 'p2', url: 'd1' }, { foreign_landing_url: 'p1', url: 'd9' }, { foreign_landing_url: 'p3', url: 'd3' }];
  assert.deepEqual(notYetKnown(results, existing).map((x) => x.url), ['d3']);
});
test('fetch --missing: skip only a file on disk that matches its pin; a pin with no file is downloaded', () => {
  const dir = mkdtempSync(join(tmpdir(), 'fetched-'));
  try {
    writeFileSync(join(dir, 'a.src'), 'abc');
    const sha = createHash('sha256').update('abc').digest('hex');
    assert.equal(isFetched({ id: 'a', sourceSha256: sha }, dir), true);
    assert.equal(isFetched({ id: 'a', sourceSha256: 'other' }, dir), false);
    assert.equal(isFetched({ id: 'a' }, dir), false);
    assert.equal(isFetched({ id: 'b', sourceSha256: sha }, dir), false);
  } finally { rmSync(dir, { recursive: true, force: true }); }
});
test('encode --missing: encode again when the source is newer than the output', () => {
  const dir = mkdtempSync(join(tmpdir(), 'newer-'));
  try {
    const src = join(dir, 'a.src'); const dest = join(dir, 'a.m4a');
    writeFileSync(src, 'x'); writeFileSync(dest, 'abc');
    utimesSync(src, 1000, 1000); utimesSync(dest, 2000, 2000);
    assert.equal(needsEncode(src, dest, () => 10), false);
    utimesSync(src, 3000, 3000);
    assert.equal(needsEncode(src, dest, () => 10), true);
    assert.equal(needsEncode(src, join(dir, 'none.m4a'), () => 10), true);
  } finally { rmSync(dir, { recursive: true, force: true }); }
});
test('Slice 655: the real picks start with Dunes and leave out Esta tarde', () => {
  const picks = JSON.parse(readFileSync(PICKS_FILE, 'utf8'));
  assert.equal(picks.order[0], 'dunes-0ce95b3a');
  assert.ok(!picks.order.some((id) => id.startsWith('esta-tarde')));
  validatePicks(picks, readLicences());
});
test('encode writes to a temp name that ffmpeg still reads as m4a, never over the output', () => {
  assert.equal(tempName('out/a.m4a'), 'out/a.tmp.m4a');
});

// Slice 656e: a fresh rebuild reuses the previous release's file and sha for an unchanged pick.
function previousRelease(dir) {
  const lic = (id, sourceSha256) => ({ id, title: id, author: 'x', license: 'cc0', sourceSha256 });
  const bytes = { a: 'old-a', b: 'old-b' };
  const sha = (s) => createHash('sha256').update(s).digest('hex');
  const tracks = ['a', 'b'].map((id) => ({ id, file: publishedTrackName({ id }, sha(bytes[id])), sha256: sha(bytes[id]) }));
  for (const t of tracks) writeFileSync(join(dir, t.file), bytes[t.id.slice(0, 1)]);
  const list = { tracks, licences: [lic('a', '1'), lic('b', '2')] };
  writeFileSync(join(dir, trackListName(3)), JSON.stringify(list));
  return { list, lic, sha };
}
test('Slice 656e: an unchanged id keeps its file name and sha; a new or changed id is encoded again', () => {
  const dir = mkdtempSync(join(tmpdir(), 'reuse-'));
  try {
    const { list, lic, sha } = previousRelease(dir);
    const current = [lic('a', '1'), lic('b', 'changed'), lic('c', '3')];
    const reuse = reusableTracks(['a', 'b', 'c'], current, list);
    assert.deepEqual([...reuse.keys()], ['a']);
    const kept = sourceFor(current[0], 'encoded', dir, reuse);
    assert.equal(kept.reused, true);
    assert.equal(sha256File(kept.path), sha('old-a'));
    assert.equal(reuse.get('a').file, publishedTrackName({ id: 'a' }, sha('old-a')));
    for (const t of [current[1], current[2]]) assert.deepEqual(sourceFor(t, 'encoded', dir, reuse), { path: join('encoded', trackFileName(t)), reused: false });
    assert.deepEqual(readPrevious(dir), list);
    assert.equal(readPrevious(null), null);
  } finally { rmSync(dir, { recursive: true, force: true }); }
});
test('Slice 656e: no previous list reuses nothing, and a damaged previous file is refused', () => {
  assert.equal(reusableTracks(['a'], [{ id: 'a' }], null).size, 0);
  const dir = mkdtempSync(join(tmpdir(), 'reuse-bad-'));
  try {
    const { list, lic } = previousRelease(dir);
    writeFileSync(join(dir, list.tracks[0].file), 'tampered');
    const reuse = reusableTracks(['a'], [lic('a', '1')], list);
    assert.throws(() => sourceFor(lic('a', '1'), 'encoded', dir, reuse), /hashes to/);
    assert.throws(() => readPrevious(mkdtempSync(join(tmpdir(), 'reuse-empty-'))), /no dino-music-tracks/);
  } finally { rmSync(dir, { recursive: true, force: true }); }
});
