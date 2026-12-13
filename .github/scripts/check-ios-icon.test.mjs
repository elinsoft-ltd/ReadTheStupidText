import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, writeFileSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

import { sha256, parseOldHashes, findOldIconPictures, findCatalogProblems, main } from './check-ios-icon.mjs';

const OLD = Buffer.from('old book hug icon');
const NEW = Buffer.from('new dino icon');
const OLD_LIST = `# comment\n${sha256(OLD)}  src/old/AppIcon-1024-light.png\n`;
const rendition = (digest) => ({ Name: 'AppIcon', SHA1Digest: digest, PixelWidth: 1024, PixelHeight: 1024 });
const THREE = [rendition('a'.repeat(40)), rendition('b'.repeat(40)), rendition('c'.repeat(40))];

test('an old icon picture is named, a new one passes', () => {
    const old = parseOldHashes(OLD_LIST);
    assert.equal(old.size, 1);
    assert.deepEqual(findOldIconPictures([{ name: 'AppIcon-1024-light.png', bytes: NEW }], old), []);
    const problems = findOldIconPictures([{ name: 'AppIcon-1024-light.png', bytes: OLD }], old);
    assert.equal(problems.length, 1);
    assert.match(problems[0], /AppIcon-1024-light\.png is the old icon/);
});

test('the built catalog needs three distinct AppIcon renditions and none recorded as old', () => {
    assert.deepEqual(findCatalogProblems(THREE), []);
    assert.match(findCatalogProblems([rendition('a'.repeat(40)), rendition('a'.repeat(40))])[0], /1 distinct AppIcon/);
    assert.match(findCatalogProblems([{ Name: 'Other', SHA1Digest: 'd'.repeat(40) }])[0], /0 distinct AppIcon/);
    assert.match(findCatalogProblems(THREE, new Set(['b'.repeat(40)]))[0], /recorded as the old icon/);
});

function setup(pictureBytes, { digests = `${'e'.repeat(40)} old rendition\n`, infoJson = THREE } = {}) {
    const dir = mkdtempSync(join(tmpdir(), 'ios-icon-'));
    const icons = join(dir, 'AppIcon.appiconset');
    mkdirSync(icons);
    pictureBytes.forEach((bytes, i) => writeFileSync(join(icons, `AppIcon-1024-${i}.png`), bytes));
    writeFileSync(join(dir, 'old.txt'), OLD_LIST);
    writeFileSync(join(dir, 'info.json'), JSON.stringify(infoJson));
    writeFileSync(join(dir, 'digests.txt'), digests);
    return { icons, old: join(dir, 'old.txt'), info: join(dir, 'info.json'), digests: join(dir, 'digests.txt'), missing: join(dir, 'none.txt') };
}

test('main passes on new pictures and fails on a file holding the old icon', () => {
    const quiet = { log: console.log, error: console.error };
    console.log = () => {}; console.error = () => {};
    try {
        const good = setup([NEW, Buffer.from('dark'), Buffer.from('tinted')]);
        assert.equal(main([good.icons, good.old, good.info, good.digests]), 0);
        const bad = setup([NEW, OLD, Buffer.from('tinted')]);
        assert.equal(main([bad.icons, bad.old, bad.info, bad.digests]), 10);
        assert.equal(main([]), 2);
        // Item 34 review #3: no recorded old-icon digests (file missing, empty, or not given) never passes: exit 3.
        assert.equal(main([good.icons, good.old, good.info, good.missing]), 3);
        assert.equal(main([good.icons, good.old, good.info]), 3);
        const empty = setup([NEW, Buffer.from('dark'), Buffer.from('tinted')], { digests: '# nothing recorded\n' });
        assert.equal(main([empty.icons, empty.old, empty.info, empty.digests]), 3);
        // A catalog with no readable AppIcon rendition (wrong JSON keys) is also exit 3, not a pass.
        const blind = setup([NEW, Buffer.from('dark'), Buffer.from('tinted')], { infoJson: [{ x: 1 }] });
        assert.equal(main([blind.icons, blind.old, blind.info, blind.digests]), 3);
        writeFileSync(good.info, 'not json');
        assert.equal(main([good.icons, good.old, good.info, good.digests]), 2);
        // Review #2: fewer than 3 distinct renditions (guessed JSON shape) is exit 3, a warning, never exit 1.
        const two = setup([NEW, Buffer.from('dark'), Buffer.from('tinted')], { infoJson: [rendition('a'.repeat(40)), rendition('b'.repeat(40))] });
        assert.equal(main([two.icons, two.old, two.info, two.digests]), 3);
        // Check-pass #1: an empty or missing icon folder is exit 3 (warning), never exit 10 (old icon).
        const none = setup([]);
        assert.equal(main([none.icons, none.old, none.info, none.digests]), 3);
        assert.equal(main([join(none.icons, 'gone'), none.old, none.info, none.digests]), 3);
        // A rendition recorded as the old icon fails with exit 1.
        const stale = setup([NEW, Buffer.from('dark'), Buffer.from('tinted')], { digests: `${'b'.repeat(40)}\n` });
        assert.equal(main([stale.icons, stale.old, stale.info, stale.digests]), 10);
    } finally {
        console.log = quiet.log; console.error = quiet.error;
    }
});

test('the assetutil JSON is read as a top-level array or as an object holding the array', async () => {
    const { appIconRenditions } = await import('./check-ios-icon.mjs');
    assert.equal(appIconRenditions(THREE).length, 3);
    assert.equal(appIconRenditions({ Renditions: THREE }).length, 3);
    assert.equal(appIconRenditions({ assets: [{ name: 'AppIcon', sha1Digest: 'd'.repeat(40) }] }).length, 1);
    assert.equal(appIconRenditions({ other: 1 }).length, 0);
});
