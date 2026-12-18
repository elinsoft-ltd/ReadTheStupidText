import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import { findConditionalEnvReads, findLowerDefaults, findStaleRetiredPacks, readCatalogUrl, readDefaults, INPUT_PACKS, RETIRED_PACKS, UNVERSIONED_INPUT_PACKS } from './check-packs-defaults.mjs';

const CATALOG = [
    { id: 'supertonic-3', version: '4' },
    { id: 'piper-fa', version: '2' },
    { id: 'piper-nb', version: '2' },
    { id: 'melo-zh-en', version: '1' },
    { id: 'ocr-latin', version: '1' },
    { id: 'translation-en-de', version: '1' },
];

const workflow = (norwegian) => `on:
  workflow_dispatch:
    inputs:
      pack_version:
        description: 'x'
        required: true
        default: '4'
        type: string
      piper_pack_version:
        description: 'x'
        required: true
        default: '2'
        type: string
      norwegian_pack_version:
        description: 'x'
        required: true
        default: '${norwegian}'
        type: string
      melo_pack_version:
        default: '1'
      ocr_pack_version:
        default: '1'
      translation_pack_version:
        default: '1'
`;

test('defaults equal to the catalog pass', () => {
    const defaults = readDefaults(workflow('2'));
    assert.equal(Object.keys(defaults).length, 6);
    assert.deepEqual(findLowerDefaults(defaults, CATALOG), []);
});

test('a default above the catalog passes (a planned bump)', () => {
    assert.deepEqual(findLowerDefaults(readDefaults(workflow('3')), CATALOG), []);
});

test('a lower default fails and names the input and pack', () => {
    const problems = findLowerDefaults(readDefaults(workflow('1')), CATALOG);
    assert.equal(problems.length, 1);
    assert.match(problems[0], /norwegian_pack_version defaults to 1 but piper-nb is version 2/);
});

test('an unmapped input and a pack-less input are reported', () => {
    assert.equal(findLowerDefaults({ new_pack_version: 1 }, CATALOG).length, 1);
    assert.equal(findLowerDefaults({ melo_pack_version: 1 }, []).length, 1);
});

test('a catalog pack matched by no input and a non-numeric version fail', () => {
    const defaults = readDefaults(workflow('2'));
    const extra = findLowerDefaults(defaults, [...CATALOG, { id: 'piper-xx', version: '1' }]);
    assert.match(extra.join('\n'), /piper-xx: catalog pack matches no packs.yml version input/);
    const bad = findLowerDefaults(defaults, [{ id: 'piper-nb', version: '2a' }]);
    assert.match(bad.join('\n'), /piper-nb: catalog version "2a" is not a whole number/);
});

test('a re-indented inputs block reads zero defaults', () => {
    assert.deepEqual(readDefaults(workflow('2').replace(/^ {6}/gm, '    ')), {});
});

test('an input without a numeric default throws', () => {
    assert.throws(() => readDefaults("      pack_version:\n        description: 'x'\n"));
});

test('the catalog url is read from PackConstants', () => {
    const cs = 'public const string CatalogUrl =\n  "https://github.com/o/r/releases/download/packs-11/packs.json";';
    assert.equal(readCatalogUrl(cs), 'https://github.com/o/r/releases/download/packs-11/packs.json');
    assert.throws(() => readCatalogUrl('nothing'));
});

test('every version input in the real packs.yml is mapped and parsed', () => {
    const defaults = readDefaults(readFileSync('.github/workflows/packs.yml', 'utf8'));
    assert.deepEqual(Object.keys(defaults).sort(), Object.keys(INPUT_PACKS).sort());
});

const CONDITIONAL_WRITE = `case "$P" in *@*) echo "CARRY=\${P#*@}" >> "$GITHUB_ENV" ;; esac\n`;

test('a conditionally exported env var read bare is reported, one read with a default is not', () => {
    const bare = findConditionalEnvReads(`${CONDITIONAL_WRITE}if [ -n "$CARRY" ]; then x; fi\n`);
    assert.equal(bare.length, 1);
    assert.match(bare[0], /CARRY is exported only conditionally/);
    assert.deepEqual(findConditionalEnvReads(`${CONDITIONAL_WRITE}if [ -n "\${CARRY:-}" ]; then x; fi\n`), []);
});

const bareRead = '\nset -u\necho "$CARRY"\n';
const WRITE_FORMS = {
    'multi-line if': 'if [ -n "$A" ]; then\n  echo "CARRY=1" >> "$GITHUB_ENV"\nfi',
    'multi-line case': 'case "$A" in\n  *@*)\n    echo "CARRY=1" >> "$GITHUB_ENV" ;;\nesac',
    printf: 'test -n "$A" && printf "CARRY=1\\n" >> "$GITHUB_ENV"',
    'single quotes': "test -n \"$A\" && echo 'CARRY=1' >> \"$GITHUB_ENV\"",
    'braced GITHUB_ENV': 'test -n "$A" && echo "CARRY=1" >> "${GITHUB_ENV}"',
    tee: 'test -n "$A" && echo "CARRY=1" | tee -a "$GITHUB_ENV"',
};

for (const [form, write] of Object.entries(WRITE_FORMS)) {
    test(`a conditional write (${form}) read bare is reported`, () => {
        assert.equal(findConditionalEnvReads(write + bareRead).length, 1);
    });
}

test('a variable also written unconditionally is not reported', () => {
    const text = 'echo "CARRY=" >> "$GITHUB_ENV"\n' + WRITE_FORMS['multi-line if'] + bareRead;
    assert.deepEqual(findConditionalEnvReads(text), []);
});

test('dino-music in the catalog is mapped by music_pack', () => {
    const catalog = [...CATALOG, { id: 'dino-music', version: '1' }];
    assert.deepEqual(findLowerDefaults(readDefaults(workflow('2')), catalog), []);
});

test('dino-music-tracks in the catalog is mapped by music_pack', () => {
    const catalog = [...CATALOG, { id: 'dino-music', version: '1' }, { id: 'dino-music-tracks', version: '1' }];
    assert.deepEqual(findLowerDefaults(readDefaults(workflow('2')), catalog), []);
    assert.ok(UNVERSIONED_INPUT_PACKS.music_pack('dino-music-tracks'));
});

test('a retired pack in the pinned catalog is not reported, an unknown one still is', () => {
    const defaults = readDefaults(workflow('2'));
    const withRetired = [...CATALOG, { id: 'old-pack', version: '1' }];
    assert.equal(findLowerDefaults(defaults, withRetired).length, 1);
    assert.deepEqual(findLowerDefaults(defaults, withRetired, ['old-pack']), []);
    assert.equal(findLowerDefaults(defaults, [...CATALOG, { id: 'mystery-pack', version: '1' }], ['old-pack']).length, 1);
});

test('a retired pack the pinned catalog no longer lists is reported so its RETIRED_PACKS entry is dropped', () => {
    const listed = [...CATALOG, { id: 'old-pack', version: '1' }];
    assert.deepEqual(findStaleRetiredPacks(listed, ['old-pack']), []);
    const problems = findStaleRetiredPacks(CATALOG, ['old-pack']);
    assert.equal(problems.length, 1);
    assert.match(problems[0], /old-pack.*drop it from RETIRED_PACKS/);
});

test('the real RETIRED_PACKS is clean against a catalog shaped like packs-14 (no kokoro-en)', () => {
    assert.ok(!CATALOG.some((pack) => pack.id === 'kokoro-en'));
    assert.deepEqual(findStaleRetiredPacks(CATALOG), []);
    assert.deepEqual(findLowerDefaults(readDefaults(workflow('2')), CATALOG), []);
    assert.ok(Array.isArray(RETIRED_PACKS));
});

test('the real packs.yml reads no conditionally exported env var bare', () => {
    assert.deepEqual(findConditionalEnvReads(readFileSync('.github/workflows/packs.yml', 'utf8')), []);
});
