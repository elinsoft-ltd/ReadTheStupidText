import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, writeFileSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

import { parseXmlPlist, parsePlist, findProblems, main } from './check-ios-firebase-plist.mjs';

const GOOD_KEYS = { GOOGLE_APP_ID: '1:2:ios:3', GCM_SENDER_ID: '2', API_KEY: 'k', PROJECT_ID: 'p', BUNDLE_ID: 'uk.sirous.dinoreader' };
const asXml = (pairs) => `<?xml version="1.0"?><plist version="1.0"><dict>${Object.entries(pairs).map(([k, v]) => `<key>${k}</key><string>${v}</string>`).join('')}</dict></plist>`;
// Made with Python plistlib (binary format): the five keys above plus F=false, T=true, N=300, U="e acute".
const BINARY_B64 = 'YnBsaXN0MDDZAQIDBAUGBwgJCgsMDQ4PEBESV0FQSV9LRVlZQlVORExFX0lEUUZdR0NNX1NFTkRFUl9JRF1HT09HTEVfQVBQX0lEUU5aUFJPSkVDVF9JRFFUUVVRa18QFHVrLnNpcm91cy5kaW5vcmVhZGVyCFEyWTE6Mjppb3M6MxEBLFFwCWEA6QgbIy0vPUtNWFpcXnV2eIKFh4gAAAAAAAABAQAAAAAAAAATAAAAAAAAAAAAAAAAAAAAiw==';

test('a complete plist has no problems', () => {
    assert.deepEqual(findProblems(parseXmlPlist(asXml(GOOD_KEYS))), []);
});

test('a plist cut short names the missing key (the 1.139.6 shape)', () => {
    const { GOOGLE_APP_ID, ...cut } = GOOD_KEYS;
    assert.deepEqual(findProblems(parseXmlPlist(asXml(cut))), ['GOOGLE_APP_ID is missing or empty.']);
});

test('a wrong BUNDLE_ID is named', () => {
    const problems = findProblems(parseXmlPlist(asXml({ ...GOOD_KEYS, BUNDLE_ID: 'com.other.app' })));
    assert.equal(problems.length, 1);
    assert.match(problems[0], /BUNDLE_ID/);
});

test('both boolean spellings parse', () => {
    const map = parseXmlPlist('<dict><key>A</key><true/><key>B</key><false></false><key>C</key><false/></dict>');
    assert.deepEqual([...map], [['A', true], ['B', false], ['C', false]]);
});

test('a binary plist is read', () => {
    const map = parsePlist(Buffer.from(BINARY_B64, 'base64'));
    assert.equal(map.get('GOOGLE_APP_ID'), '1:2:ios:3');
    assert.equal(map.get('N'), 300);
    assert.equal(map.get('T'), true);
    assert.equal(map.get('F'), false);
    assert.equal(map.get('U'), 'é');
    assert.deepEqual(findProblems(map), []);
});

test('main exits 0 for the repo plist, 1 for a cut one, 2 for no file', () => {
    const here = dirname(fileURLToPath(import.meta.url));
    const repoPlist = join(here, '..', '..', 'src', 'Dino', 'DinoReader.App', 'Platforms', 'iOS', 'GoogleService-Info.plist');
    assert.equal(main([repoPlist]), 0);
    const dir = mkdtempSync(join(tmpdir(), 'plist-gate-'));
    const cut = join(dir, 'cut.plist');
    writeFileSync(cut, readFileSync(repoPlist, 'utf8').replace(/<key>GOOGLE_APP_ID<\/key>\s*<string>[^<]*<\/string>/, ''));
    assert.equal(main([cut]), 1);
    assert.equal(main([join(dir, 'none.plist')]), 2);
});
