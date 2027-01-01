// Slice 447: the true-size line-up script and the accepted-page save guard, run for real (python -I with Pillow; pwsh).
// Run: node --test ".claude/skills/create-dino-story/*.test.mjs"
import test, { after as afterFile } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const LINEUP = path.join(HERE, 'true-size-lineup.py');
const AFTER = path.join(HERE, 'after-save.ps1');   // Slice 694 part D: the book-only steps after the global drawer's save

const has = (cmd, args) => spawnSync(cmd, args, { encoding: 'utf8' }).status === 0;
const PIL = has('python', ['-I', '-c', 'import PIL']);
const PWSH = has('pwsh', ['-NoProfile', '-Command', '$PSVersionTable.PSVersion.Major']);
const madeFolders = [];   // Slice 798: every folder `tmp` makes, removed by the `after` hook below
const tmp = prefix => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), prefix));
  madeFolders.push(dir);
  return dir;
};
afterFile(() => { for (const dir of madeFolders) fs.rmSync(dir, { recursive: true, force: true, maxRetries: 5 }); });
const py = (...args) => spawnSync('python', ['-I', ...args], { encoding: 'utf8' });

// Three same-height figures (the first has an ear detached by a 6 px gap) on a white row, then the script rescales them.
const MAKE_ROW = `
import sys
from PIL import Image, ImageDraw
im = Image.new("RGB", (1200, 400), "white")
d = ImageDraw.Draw(im)
d.rectangle((50, 60, 250, 350), fill=(200, 80, 20))
d.rectangle((130, 40, 170, 54), fill=(200, 80, 20))
d.rectangle((400, 50, 500, 350), fill=(200, 80, 20))
d.rectangle((700, 50, 900, 350), fill=(20, 80, 200))
im.save(sys.argv[1])
`;

test('line-up: three figures found, each rescaled to its height in Carrot units', { skip: !PIL && 'Pillow not installed' }, () => {
  const dir = tmp('lineup-');
  const row = path.join(dir, 'row.png');
  const out = path.join(dir, 'out.png');
  assert.equal(py('-c', MAKE_ROW, row).status, 0);
  const run = py(LINEUP, row, out, '--names', 'Carrot,Mouse,Owl', '--heights', '1,0.5,0.25', '--carrot-px', '400');
  assert.equal(run.status, 0, run.stderr);
  const measure = py('-c', `
from PIL import Image, ImageChops
im = Image.open(${JSON.stringify(out)}).convert("RGB")
import sys
cols = [x for x in range(im.width) if any(im.getpixel((x, y)) != (255, 255, 255) for y in range(0, im.height, 4))]
runs, start = [], cols[0]
for a, b in zip(cols, cols[1:] + [None]):
    if b is None or b - a > 3:
        runs.append((start, a)); start = b
heights = []
for l, r in runs:
    ys = [y for y in range(im.height) if im.getpixel(((l + r) // 2, y)) != (255, 255, 255)]
    heights.append(max(ys) - min(ys) + 1)
print(heights)
`);
  assert.equal(measure.stdout.trim(), '[400, 200, 100]', measure.stderr);
});

test('line-up: a wrong figure count writes nothing and exits 2', { skip: !PIL && 'Pillow not installed' }, () => {
  const dir = tmp('lineup-');
  const row = path.join(dir, 'row.png');
  const out = path.join(dir, 'out.png');
  assert.equal(py('-c', MAKE_ROW, row).status, 0);
  const run = py(LINEUP, row, out, '--names', 'A,B', '--heights', '1,1');
  assert.equal(run.status, 2);
  assert.match(run.stderr, /found 3 figures, expected 2/);
  assert.equal(fs.existsSync(out), false);
});

function book() {
  const dir = tmp('book-');
  fs.mkdirSync(path.join(dir, 'high-res'));
  fs.writeFileSync(path.join(dir, 'art.md'),
    '# Art\n\n## Accepted by the user\n\n| Page | File | Bytes |\n| --- | --- | --- |\n| 3 | high-res/3.jpg | 5 |\n\n## Next\n\n| 4 | high-res/4.jpg | 5 |\n');
  fs.writeFileSync(path.join(dir, 'high-res', '3.jpg'), 'ACCEPTED');
  return dir;
}

// after-save.ps1 with a temp backup folder. With no staged picture of its own the call fails after the guards, never at them,
// so "not refused" shows as a "No staged picture" error.
const after = (target, ...flags) =>
  spawnSync('pwsh', ['-NoProfile', '-File', AFTER, '-Staged', path.join(tmp('staging-'), 'cand.jpg'), '-Path', target, '-BackupFolder', tmp('backups-'), ...flags], { encoding: 'utf8' });
const take = after;

test('save guard: an accepted page is refused without -UserAskedRedo and the file is unchanged', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', '3.jpg');
  const run = take(target);
  assert.notEqual(run.status, 0);
  assert.match(run.stderr + run.stdout, /REFUSED/);
  assert.equal(fs.readFileSync(target, 'utf8'), 'ACCEPTED');
  assert.equal(fs.existsSync(path.join(dir, 'high-res', 'previous')), false);
});

test('save guard: the same page under another extension is refused too', { skip: !PWSH && 'pwsh not installed' }, () => {
  const run = take(path.join(book(), 'high-res', '3.png'));
  assert.notEqual(run.status, 0);
  assert.match(run.stderr + run.stdout, /REFUSED/);
});

test('save guard: a page below the accepted list is not refused (it only fails for want of a staged picture)', { skip: !PWSH && 'pwsh not installed' }, () => {
  const run = take(path.join(book(), 'high-res', '4.jpg'));
  assert.notEqual(run.status, 0);
  assert.doesNotMatch(run.stderr + run.stdout, /REFUSED/);
  assert.match(run.stderr + run.stdout, /No staged picture/);
});

test('save guard: -UserAskedRedo passes the guard', { skip: !PWSH && 'pwsh not installed' }, () => {
  const run = take(path.join(book(), 'high-res', '3.jpg'), '-UserAskedRedo');
  assert.doesNotMatch(run.stderr + run.stdout, /REFUSED/);
});

function bookWith(artText) {
  const dir = book();
  fs.writeFileSync(path.join(dir, 'art.md'), artText);
  return dir;
}

test('save guard: a dated heading and a bullet list still count as the accepted list', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = bookWith('# Art\n\n## Accepted by the user (2026-11-20)\n\n- page 3: high-res/3.jpg, 3196433 bytes\n');
  const run = take(path.join(dir, 'high-res', '3.jpg'));
  assert.match(run.stderr + run.stdout, /REFUSED/);
});

test('save guard: an accepted section that cannot be parsed refuses the save (fails closed)', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = bookWith('# Art\n\n## Accepted by the user\n\nPage three is fine, page five too.\n');
  const target = path.join(dir, 'high-res', '3.jpg');
  const run = take(target);
  assert.notEqual(run.status, 0);
  assert.match(run.stderr + run.stdout, /REFUSED[^]*picture\s+file\s+name/);
  assert.equal(fs.readFileSync(target, 'utf8'), 'ACCEPTED');
});

test('save guard: an empty or "none yet" accepted section refuses nothing', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = bookWith('# Art\n\n## Accepted by the user\n\nNone yet.\n');
  const run = take(path.join(dir, 'high-res', '3.jpg'));
  assert.doesNotMatch(run.stderr + run.stdout, /REFUSED/);
});

const afterStaged = (staged, target, ...flags) =>
  spawnSync('pwsh', ['-NoProfile', '-File', AFTER, '-Staged', staged, '-Path', target, ...flags], { encoding: 'utf8' });

test('failed redo: a staged file that is not a picture leaves the page and the staged file where they were', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', '3.jpg');
  const staged = path.join(tmp('staging-'), 'cand.jpg');
  const backups = tmp('backups-');
  fs.writeFileSync(staged, 'not a picture');
  const run = afterStaged(staged, target, '-UserAskedRedo', '-BackupFolder', backups);
  assert.notEqual(run.status, 0);
  assert.equal(fs.readFileSync(target, 'utf8'), 'ACCEPTED');
  assert.equal(fs.readFileSync(staged, 'utf8'), 'not a picture');
  assert.equal(fs.readFileSync(path.join(backups, '3.jpg'), 'utf8'), 'ACCEPTED');
});

// A real 3:4 JPEG for the success path (Pillow), so the small copy and the line-70 overlay really run.
function stagedJpeg() {
  const staged = path.join(tmp('staging-'), 'cand.jpg');
  assert.equal(py('-c', 'import sys\nfrom PIL import Image\nImage.new("RGB", (900, 1200), (10, 120, 60)).save(sys.argv[1], "JPEG")', staged).status, 0);
  return staged;
}

test('redo: the staged picture replaces the page, the old one is backed up, the small copy and overlay exist, one SAVED line', { skip: (!PWSH && 'pwsh not installed') || (!PIL && 'Pillow not installed') }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', '3.jpg');
  const staged = stagedJpeg();
  const backups = tmp('backups-');
  const run = afterStaged(staged, target, '-UserAskedRedo', '-BackupFolder', backups);
  assert.equal(run.status, 0, run.stdout + run.stderr);
  const saved = run.stdout.split(/\r?\n/).filter((line) => line.startsWith('SAVED '));
  assert.equal(saved.length, 1, run.stdout);
  assert.match(saved[0], /^SAVED .*3\.jpg 900x1200 \d+ bytes \| small .*3\.small\.jpg \| line70 .*\.png$/);
  assert.equal(fs.existsSync(staged), false);
  assert.equal(fs.existsSync(path.join(dir, 'high-res', '3.small.jpg')), true);
  assert.equal(fs.readFileSync(path.join(backups, '3.jpg'), 'utf8'), 'ACCEPTED');
  assert.deepEqual(fs.readdirSync(path.join(dir, 'high-res')).filter((f) => f.includes('.new-')), []);
});

const SKIP_PICS = (!PWSH && 'pwsh not installed') || (!PIL && 'Pillow not installed');
const savedRow = (file, tryNumber) => JSON.stringify({ time: 't', stem: 's', page: 3, try: tryNumber, event: 'saved', file, reason: '', by: 'drawer' });

test('log row (finding 1): one saved row, pointed at the final file, with a tries/ copy that exists', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const staged = stagedJpeg();
  const logFolder = tmp('log-');
  const other = savedRow(path.join(tmp('elsewhere-'), 'cand-9.jpg'), 1);
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${other}\n${savedRow(staged, 2)}\n`);
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 0, run.stdout + run.stderr);
  const rows = fs.readFileSync(path.join(logFolder, 'picture-log.jsonl'), 'utf8').trim().split('\n').map((l) => JSON.parse(l));
  assert.equal(rows.length, 2);
  assert.equal(rows.filter((r) => r.event === 'saved' && r.try === 2).length, 1);
  assert.equal(rows[1].file, target);
  assert.equal(rows[1].kept, 'tries/3-try2.jpg');
  assert.equal(fs.existsSync(rows[1].file), true);
  assert.equal(fs.existsSync(path.join(dir, 'high-res', rows[1].kept)), true);
  assert.equal(fs.existsSync(path.join(dir, 'high-res', 'tries', '3-try2.small.jpg')), true);
  assert.equal(rows[0].kept, undefined);
});

test('log row (check pass 1): a failed small copy still points the saved row at the final file and keeps the try, exit 2', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  fs.mkdirSync(path.join(dir, 'high-res', 'cand-3.small.jpg'));   // the small copy cannot be written over a folder
  const staged = stagedJpeg();
  const logFolder = tmp('log-');
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${savedRow(staged, 2)}\n`);
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stdout, /small copy failed/);
  const row = JSON.parse(fs.readFileSync(path.join(logFolder, 'picture-log.jsonl'), 'utf8').trim());
  assert.equal(row.file, target);
  assert.equal(row.kept, 'tries/3-try2.jpg');
  assert.equal(fs.existsSync(path.join(dir, 'high-res', row.kept)), true);
});

test('log row (finding 1, Slice 694 part E): a log with no row for the staged picture warns, keeps the picture, prints SAVED and exits 2', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const logFolder = tmp('log-');
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${savedRow(path.join(tmp('elsewhere-'), 'x.jpg'), 1)}\n`);
  const run = afterStaged(stagedJpeg(), target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stdout, /LOG WARNING/);
  assert.match(run.stdout, /^SAVED .*cand-3\.jpg 900x1200/m);
  assert.match(run.stderr, /picture log row was not updated/);
  assert.equal(fs.existsSync(target), true);
});

test('log row (check pass 2, finding 1): a log-row failure together with a failed small copy still names the row on stderr', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  fs.mkdirSync(path.join(dir, 'high-res', 'cand-3.small.jpg'));   // the small copy cannot be written over a folder
  const logFolder = tmp('log-');
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${savedRow(path.join(tmp('elsewhere-'), 'x.jpg'), 1)}\n`);   // no row for the staged picture
  const run = afterStaged(stagedJpeg(), target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stderr, /no small copy/);
  assert.match(run.stderr, /picture log row was not updated/);
});

test('log row (check pass 2, finding 1): a log-row failure together with a failed line-70 overlay still names the row on stderr', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  fs.mkdirSync(path.join(dir, 'high-res', 'cand-3.small.jpg.line70.png'));   // the overlay cannot be written over a folder
  const logFolder = tmp('log-');
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${savedRow(path.join(tmp('elsewhere-'), 'x.jpg'), 1)}\n`);
  const run = afterStaged(stagedJpeg(), target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stderr, /line-70 overlay failed/);
  assert.match(run.stderr, /picture log row was not updated/);
});

test('log row (Slice 694 part E): other rows stay byte-identical, the saved row keeps its other fields as written, no temp file is left', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const staged = stagedJpeg();
  const logFolder = tmp('log-');
  const other = `{"time":"t","page":9,"try":1,"event":"refused","reason":"a <b> & 'quote' \\u00e9 é","by":"drawer"}`;
  const saved = `{"time":"t","stem":"s","page":3,"try":2,"event":"saved","file":${JSON.stringify(staged)},"reason":"x <y> 'z' é","by":"drawer"}`;
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${other}\n${saved}\n`);
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 0, run.stdout + run.stderr);
  const lines = fs.readFileSync(path.join(logFolder, 'picture-log.jsonl'), 'utf8').split('\n');
  assert.equal(lines[0], other);
  assert.match(lines[1], /"reason":"x <y> 'z' é"/);
  const row = JSON.parse(lines[1]);
  assert.equal(row.file, target);
  assert.equal(row.kept, 'tries/3-try2.jpg');
  assert.deepEqual(fs.readdirSync(logFolder).filter((f) => f.includes('.new-')), []);
});

test('log row (Slice 694 part E): a saved row with no page is refused for its kept copy, the picture stays and the row is unchanged, exit 2', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const staged = stagedJpeg();
  const logFolder = tmp('log-');
  const row = JSON.stringify({ time: 't', stem: 's', try: 2, event: 'saved', file: staged, by: 'drawer' });
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${row}\n`);
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stdout, /no page or no try/);
  assert.equal(fs.readFileSync(path.join(logFolder, 'picture-log.jsonl'), 'utf8'), `${row}\n`);
  assert.equal(fs.existsSync(path.join(dir, 'high-res', 'tries', '-try2.jpg')), false);
  assert.equal(fs.existsSync(target), true);
});

test('log row (Slice 694 part E): a row with an illegal path character does not fail the lookup of the right row', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const staged = stagedJpeg();
  const logFolder = tmp('log-');
  const bad = savedRow('C:/w/bad|name?.jpg', 1);
  fs.writeFileSync(path.join(logFolder, 'picture-log.jsonl'), `${savedRow(staged, 2)}\n${bad}\n`);
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'), '-LogFolder', logFolder);
  assert.equal(run.status, 0, run.stdout + run.stderr);
  const rows = fs.readFileSync(path.join(logFolder, 'picture-log.jsonl'), 'utf8').trim().split('\n').map((l) => JSON.parse(l));
  assert.equal(rows[0].kept, 'tries/3-try2.jpg');
  assert.equal(rows[1].kept, undefined);
});

test('log row (Slice 694 part E): a failed small copy removes the page\'s stale small copy', { skip: SKIP_PICS || (process.platform !== 'win32' && 'read-only attribute needs Windows') }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const stale = path.join(dir, 'high-res', 'cand-3.small.jpg');
  fs.writeFileSync(stale, 'OLD SMALL');
  fs.chmodSync(stale, 0o444);   // the new small copy cannot overwrite a read-only file
  const run = afterStaged(stagedJpeg(), target, '-BackupFolder', tmp('backups-'));
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stdout, /small copy failed/);
  assert.equal(fs.existsSync(stale), false);
});

test('log folder (Slice 694 part E): `\\foo` and `C:foo` are not absolute and are refused', { skip: SKIP_PICS }, () => {
  for (const relative of ['\\foo', 'C:foo']) {
    const staged = stagedJpeg();
    const run = afterStaged(staged, path.join(book(), 'high-res', 'cand-3.jpg'), '-BackupFolder', tmp('backups-'), '-LogFolder', relative);
    assert.equal(run.status, 1, run.stdout + run.stderr);
    assert.match(run.stderr + run.stdout, /REFUSED[^]*absolute/);
    assert.equal(fs.existsSync(staged), true);
  }
});

test('content/dino clone (Slice 694 part E): a log folder in a worktree\'s clone is allowed, in the primary checkout\'s clone it is refused', { skip: SKIP_PICS }, () => {
  const worktree = tmp('wt-');
  fs.writeFileSync(path.join(worktree, '.git'), 'gitdir: elsewhere');   // a worktree's .git is a file
  fs.mkdirSync(path.join(worktree, 'content', 'dino', '.git'), { recursive: true });
  const primary = tmp('pri-');
  fs.mkdirSync(path.join(primary, '.git'));   // a primary checkout's .git is a folder
  fs.mkdirSync(path.join(primary, 'content', 'dino', '.git'), { recursive: true });
  for (const root of [worktree, primary]) fs.writeFileSync(path.join(root, 'content.lock'), 'x\n');   // a pulled clone sits beside the pin file
  const dino = (root) => path.join(root, 'content', 'dino', 's');
  const ok = afterStaged(stagedJpeg(), path.join(book(), 'high-res', 'cand-3.jpg'), '-BackupFolder', tmp('backups-'), '-LogFolder', dino(worktree));
  assert.doesNotMatch(ok.stderr + ok.stdout, /REFUSED: the log folder/);
  const staged = stagedJpeg();
  const refused = afterStaged(staged, path.join(book(), 'high-res', 'cand-3.jpg'), '-BackupFolder', tmp('backups-'), '-LogFolder', dino(primary));
  assert.equal(refused.status, 1, refused.stdout + refused.stderr);
  assert.match(refused.stderr + refused.stdout, /REFUSED: the log folder/);
  assert.equal(fs.existsSync(staged), true);
});

test('line-70 failure (finding 2): the picture is in place, the SAVED line is printed with the failure, exit 2 not 1', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  fs.mkdirSync(path.join(dir, 'high-res', 'cand-3.small.jpg.line70.png'));   // the overlay cannot be written over a folder
  const staged = stagedJpeg();
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'));
  assert.equal(run.status, 2, run.stdout + run.stderr);
  assert.match(run.stdout, /^SAVED .*cand-3\.jpg 900x1200 \d+ bytes \| small .* \| line70 FAILED\(/m);
  assert.equal(fs.existsSync(target), true);
  assert.equal(fs.existsSync(staged), false);
});

test('log folder (finding 6): a relative -LogFolder is refused before anything is replaced', { skip: SKIP_PICS }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', 'cand-3.jpg');
  const staged = stagedJpeg();
  const run = afterStaged(staged, target, '-BackupFolder', tmp('backups-'), '-LogFolder', 'content/dino/s');
  assert.equal(run.status, 1, run.stdout + run.stderr);
  assert.match(run.stderr + run.stdout, /REFUSED[^]*absolute/);
  assert.equal(fs.existsSync(staged), true);
  assert.equal(fs.existsSync(target), false);
});

test('log folder and picture (finding 6): a path inside the primary checkout is refused', { skip: SKIP_PICS }, () => {
  const primary = tmp('primary-');
  fs.mkdirSync(path.join(primary, '.git'));   // a primary checkout's .git is a folder
  fs.mkdirSync(path.join(primary, 'content'));
  const staged = stagedJpeg();
  const inLog = afterStaged(staged, path.join(book(), 'high-res', 'cand-3.jpg'), '-BackupFolder', tmp('backups-'), '-LogFolder', path.join(primary, 'content', 's'));
  assert.equal(inLog.status, 1, inLog.stdout + inLog.stderr);
  assert.match(inLog.stderr + inLog.stdout, /REFUSED: the log folder/);
  const inPicture = afterStaged(staged, path.join(primary, 'content', 'cand-3.jpg'), '-BackupFolder', tmp('backups-'));
  assert.equal(inPicture.status, 1, inPicture.stdout + inPicture.stderr);
  assert.match(inPicture.stderr + inPicture.stdout, /REFUSED: the picture path/);
  assert.equal(fs.existsSync(staged), true);
});

test('-Copy (Slice 496): installs a copy of an earlier saved try and never touches the source', { skip: (!PWSH && 'pwsh not installed') || (!PIL && 'Pillow not installed') }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', '3.jpg');
  const source = stagedJpeg();
  const before = fs.readFileSync(source);
  const run = afterStaged(source, target, '-Copy', '-UserAskedRedo', '-BackupFolder', tmp('backups-'));
  assert.equal(run.status, 0, run.stdout + run.stderr);
  assert.deepEqual(fs.readFileSync(source), before);
  assert.deepEqual(fs.readFileSync(target), before);
});

test('-Copy (Slice 496): an accepted page is refused without -UserAskedRedo, the file and the source stay', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = book();
  const source = path.join(tmp('saved-'), 'try-1.jpg');
  fs.writeFileSync(source, 'TRY');
  const target = path.join(dir, 'high-res', '3.jpg');
  const run = afterStaged(source, target, '-Copy', '-BackupFolder', tmp('backups-'));
  assert.notEqual(run.status, 0);
  assert.match(run.stderr + run.stdout, /REFUSED/);
  assert.equal(fs.readFileSync(target, 'utf8'), 'ACCEPTED');
  assert.equal(fs.existsSync(source), true);
});

test('backup: a save into book content without -BackupFolder is refused before anything is touched', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', '3.jpg');
  const staged = path.join(tmp('staging-'), 'cand.jpg');
  fs.writeFileSync(staged, 'x');
  const run = afterStaged(staged, target, '-UserAskedRedo');
  assert.notEqual(run.status, 0);
  assert.match(run.stderr + run.stdout, /REFUSED[^]*BackupFolder/);
  assert.equal(fs.readFileSync(target, 'utf8'), 'ACCEPTED');
  assert.equal(fs.existsSync(path.join(dir, 'high-res', 'previous')), false);
  assert.equal(fs.existsSync(staged), true);
});

test('backup: two replacements in the same second keep both copies', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = tmp('backup-');
  const target = path.join(dir, 'cand-1.jpg');
  fs.writeFileSync(target, 'ONE');
  const script = `. '${path.join(HERE, 'accepted-pages.ps1')}'; 1..3 | ForEach-Object { Backup-ReplacedFiles '${target}' | Out-Null }`;
  assert.equal(spawnSync('pwsh', ['-NoProfile', '-Command', script], { encoding: 'utf8' }).status, 0);
  assert.equal(fs.readdirSync(path.join(dir, 'previous')).length, 3);
});

test('line-up: an even --gap is rounded up, not a traceback', { skip: !PIL && 'Pillow not installed' }, () => {
  const dir = tmp('lineup-');
  const row = path.join(dir, 'row.png');
  assert.equal(py('-c', MAKE_ROW, row).status, 0);
  const run = py(LINEUP, row, path.join(dir, 'out.png'), '--names', 'A,B,C', '--heights', '1,1,1', '--gap', '10');
  assert.equal(run.status, 0, run.stderr);
  assert.match(run.stderr, /even; using 11/);
});

test('backup: a replaced file is copied to previous/ and an earlier copy is never overwritten', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = tmp('backup-');
  const target = path.join(dir, 'cand-1.jpg');
  fs.writeFileSync(target, 'ONE');
  const script = `. '${path.join(HERE, 'accepted-pages.ps1')}'; Backup-ReplacedFiles '${target}' | Out-Null; Set-Content '${target}' TWO; Backup-ReplacedFiles '${target}' | Out-Null`;
  assert.equal(spawnSync('pwsh', ['-NoProfile', '-Command', script], { encoding: 'utf8' }).status, 0);
  const kept = fs.readdirSync(path.join(dir, 'previous')).sort();
  assert.equal(kept.length, 2);
  assert.equal(fs.readFileSync(path.join(dir, 'previous', 'cand-1.jpg'), 'utf8'), 'ONE');
});

test('save guard: a bare file name or a repo-relative path in the list still matches the page', { skip: !PWSH && 'pwsh not installed' }, () => {
  for (const entry of ['- page 3: 3.jpg, 3196433 bytes', '| 3 | content/dino/foo/high-res/3.jpg | 5 |']) {
    const dir = bookWith(`# Art\n\n## Accepted by the user\n\n${entry}\n`);
    const target = path.join(dir, 'high-res', '3.jpg');
    const run = take(target);
    assert.match(run.stderr + run.stdout, /REFUSED/, entry);
    assert.equal(fs.readFileSync(target, 'utf8'), 'ACCEPTED');
  }
});

test('save guard: prose that merely contains "nothing" is not an empty list', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = bookWith('# Art\n\n## Accepted by the user\n\nPage three accepted, nothing to redo.\n');
  const run = take(path.join(dir, 'high-res', '3.jpg'));
  assert.match(run.stderr + run.stdout, /REFUSED/);
});

test('save guard: a relative -BackupFolder follows the PowerShell location', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = tmp('backup-');
  const target = path.join(dir, 'cand-1.jpg');
  fs.writeFileSync(target, 'ONE');
  const script = `. '${path.join(HERE, 'accepted-pages.ps1')}'; Set-Location '${dir}'; Backup-ReplacedFiles '${target}' 'kept' | Out-Null`;
  assert.equal(spawnSync('pwsh', ['-NoProfile', '-Command', script], { encoding: 'utf8' }).status, 0);
  assert.equal(fs.readdirSync(path.join(dir, 'kept')).length, 1);
});

test('line-up: bad --heights exit 2 with a message, not a traceback', { skip: !PIL && 'Pillow not installed' }, () => {
  const dir = tmp('lineup-');
  const row = path.join(dir, 'row.png');
  assert.equal(py('-c', MAKE_ROW, row).status, 0);
  for (const heights of ['1,0.3,', '1,0,0.6', '1,-1,2', '1,inf,2', '1,nan,2', '1,1e9,2']) {
    const run = py(LINEUP, row, path.join(dir, 'out.png'), '--names', 'A,B,C', '--heights', heights);
    assert.equal(run.status, 2, heights);
    assert.doesNotMatch(run.stderr, /Traceback/);
  }
});

test('-Copy (Slice 496): a missing source fails before anything is replaced', { skip: !PWSH && 'pwsh not installed' }, () => {
  const dir = book();
  const target = path.join(dir, 'high-res', '4.jpg');
  fs.writeFileSync(target, 'OLD');
  const run = afterStaged(path.join(dir, 'nope.jpg'), target, '-Copy', '-BackupFolder', tmp('backups-'));
  assert.notEqual(run.status, 0);
  assert.match(run.stderr + run.stdout, /No staged picture/);
  assert.equal(fs.readFileSync(target, 'utf8'), 'OLD');
});
