import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync, spawnSync } from 'node:child_process';

import { trackedBookFiles, trackedBookNoteFiles, trackedMarketingFiles, reportLines, MOVED_MARKETING_PATHS } from './check-no-tracked-books.mjs';

const script = join(dirname(fileURLToPath(import.meta.url)), 'check-no-tracked-books.mjs');
const root = mkdtempSync(join(tmpdir(), 'no-books-'));
after(() => rmSync(root, { recursive: true, force: true }));

const git = (cwd, ...args) => execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
const repoWith = (name, files) => {
    const dir = join(root, name);
    mkdirSync(dir);
    git(dir, 'init', '-q');
    for (const file of files) {
        mkdirSync(dirname(join(dir, file)), { recursive: true });
        writeFileSync(join(dir, file), 'x');
    }
    git(dir, 'add', '-A');
    return dir;
};

test('a repo with a tracked file under content/dino fails with the push instruction; one without passes', () => {
    const bad = repoWith('bad', ['content/dino/b1/story.json', 'README.md']);
    assert.deepEqual(trackedBookFiles(bad), ['content/dino/b1/story.json']);
    const refused = spawnSync(process.execPath, [script, bad], { encoding: 'utf8' });
    assert.equal(refused.status, 1);
    assert.match(refused.stdout, /content\.mjs push/);
    assert.match(refused.stdout, /content\.lock/);
    assert.match(refused.stdout, /content\/dino\/b1\/story\.json/);

    const good = repoWith('good', ['README.md', 'content.lock']);
    assert.deepEqual(trackedBookFiles(good), []);
    assert.equal(spawnSync(process.execPath, [script, good], { encoding: 'utf8' }).status, 0);
});

test('an untracked (ignored) content/dino folder is fine, and a long list is cut after five files', () => {
    const dir = repoWith('ignored', ['.gitignore', 'README.md']);
    mkdirSync(join(dir, 'content', 'dino'), { recursive: true });
    writeFileSync(join(dir, 'content', 'dino', 'x.json'), 'x');
    assert.deepEqual(trackedBookFiles(dir), []);
    const lines = reportLines(Array.from({ length: 8 }, (_, i) => `content/dino/b/${i}.json`));
    assert.equal(lines.length, 7);
    assert.match(lines[6], /3 more/);
    assert.deepEqual(reportLines([]), []);
});

test('Slice 694: a pull request that adds a moved marketing path fails; the three icon files and other paths pass', () => {
    const bad = repoWith('moved-bad', ['docs/marketing/x.png', 'tools/dino/promo/reels/a.mjs', '.claude/skills/ad-builder/SKILL.md', 'README.md']);
    assert.deepEqual(trackedMarketingFiles(bad).sort(), ['.claude/skills/ad-builder/SKILL.md', 'docs/marketing/x.png', 'tools/dino/promo/reels/a.mjs']);
    const refused = spawnSync(process.execPath, [script, bad], { encoding: 'utf8' });
    assert.equal(refused.status, 1);
    assert.match(refused.stdout, /dino-marketing/);
    assert.match(refused.stdout, /docs\/marketing\/x\.png/);

    const icons = ['a-deleted-feature', 'b-bedtime', 'c-five-weeks'].map((film) => `tools/dino/promo/linkedin/${film}/assets/images/dino-icon.png`);
    const good = repoWith('moved-good', [...icons, 'tools/dino/promo/store/index.html', 'docs/store-listings/dino/en.md', 'docs/design/dino-reader/a.html']);
    assert.deepEqual(trackedMarketingFiles(good), []);
    assert.equal(spawnSync(process.execPath, [script, good], { encoding: 'utf8' }).status, 0);

    const youtube = repoWith('moved-youtube', ['tools/dino/promo/youtube/lib/pages.mjs']);
    assert.deepEqual(trackedMarketingFiles(youtube), ['tools/dino/promo/youtube/lib/pages.mjs']);

    const otherLinkedin = repoWith('moved-linkedin', [...icons, 'tools/dino/promo/linkedin/b-bedtime/index.html']);
    assert.deepEqual(trackedMarketingFiles(otherLinkedin), ['tools/dino/promo/linkedin/b-bedtime/index.html']);
});

test('Slice 694 part E: every moved marketing path is caught, one file in each', () => {
    const files = MOVED_MARKETING_PATHS.map((folder) => `${folder}/x.txt`);
    const bad = repoWith('moved-all', files);
    assert.equal(MOVED_MARKETING_PATHS.length, 13);
    assert.deepEqual(trackedMarketingFiles(bad).sort(), [...files].sort());
});

test('Slice 694 part C: a pull request that adds a file under docs/books fails with the store message; other docs pass', () => {
    const bad = repoWith('notes-bad', ['docs/books/x/picture-log.jsonl', 'docs/books/fa-glossary.md', 'README.md']);
    assert.deepEqual(trackedBookNoteFiles(bad).sort(), ['docs/books/fa-glossary.md', 'docs/books/x/picture-log.jsonl']);
    const refused = spawnSync(process.execPath, [script, bad], { encoding: 'utf8' });
    assert.equal(refused.status, 1);
    assert.match(refused.stdout, /private content store/);
    assert.match(refused.stdout, /docs\/books\/x\/picture-log\.jsonl/);

    const good = repoWith('notes-good', ['docs/plan/slices/1-x.md', 'docs/store-listings/dino/en.md']);
    assert.deepEqual(trackedBookNoteFiles(good), []);
    assert.equal(spawnSync(process.execPath, [script, good], { encoding: 'utf8' }).status, 0);
});

test('Slice 694 part B: a store picture, header art or store-landscape file fails; the feature graphic, captions and frame-info files pass', () => {
    const moved = [
        'docs/store-listings/screenshots/dino/phone/store-dino-phone-1-shelf.png',
        'docs/store-listings/screenshots/rtst/tablet/a.png',
        'docs/store-listings/creative/dino/header-3840x1646.png',
        'tools/dino/promo/store-landscape/index.html',
    ];
    const bad = repoWith('store-bad', [...moved, 'README.md']);
    assert.deepEqual(trackedMarketingFiles(bad).sort(), [...moved].sort());
    const refused = spawnSync(process.execPath, [script, bad], { encoding: 'utf8' });
    assert.equal(refused.status, 1);
    assert.match(refused.stdout, /creative\/dino\/header-3840x1646\.png/);

    const stays = ['docs/store-listings/screenshots/dino/play-feature-graphic.png', 'docs/store-listings/screenshots/captions.json',
        'docs/store-listings/screenshots/dino/phone/frame-info.json', 'docs/store-listings/screenshots/dino/tablet/frame-info.json',
        'docs/store-listings/dino/en.md', 'tools/dino/promo/store/index.html'];
    const good = repoWith('store-good', stays);
    assert.deepEqual(trackedMarketingFiles(good), []);
    assert.equal(spawnSync(process.execPath, [script, good], { encoding: 'utf8' }).status, 0);

    const otherShot = repoWith('store-other', [...stays, 'docs/store-listings/screenshots/dino/play-feature-graphic-old.png']);
    assert.deepEqual(trackedMarketingFiles(otherShot), ['docs/store-listings/screenshots/dino/play-feature-graphic-old.png']);
});
