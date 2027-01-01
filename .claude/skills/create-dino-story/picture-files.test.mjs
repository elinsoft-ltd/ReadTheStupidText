// Slice 499: picture-files.ps1 run for real (pwsh) against a temp working folder and a temp book root.
// Run: node --test ".claude/skills/create-dino-story/*.test.mjs"
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SCRIPT = path.join(HERE, 'picture-files.ps1');
const PWSH = spawnSync('pwsh', ['-NoProfile', '-Command', '$PSVersionTable.PSVersion.Major'], { encoding: 'utf8' }).status === 0;
const skip = !PWSH && 'pwsh not installed';

const madeFolders = [];   // Slice 798: every folder `setUp` makes, removed by the `after` hook below
after(() => { for (const dir of madeFolders) fs.rmSync(dir, { recursive: true, force: true, maxRetries: 5 }); });

function setUp() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'picture-files-'));
  madeFolders.push(root);
  const folder = path.join(root, 'work');
  fs.mkdirSync(folder);
  // line70.ps1 names an overlay <picture leaf>.line70.png
  for (const file of ['cand-5.jpg', 'cand-5.small.jpg', 'cand-5.jpg.line70.png', 'cand-5.small.jpg.line70.png', 'cand-55.jpg.line70.png']) fs.writeFileSync(path.join(folder, file), file);
  return { root, folder };
}
const run = (root, folder, extra) => spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', 'cand-5.jpg', '-Stem', 'demo', '-Root', root, ...extra], { encoding: 'utf8' });
const rows = root => fs.readFileSync(path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl'), 'utf8').split('\n').filter(Boolean).map(line => JSON.parse(line));
const names = folder => fs.readdirSync(folder).sort();

test('pass renames the picture and its small copy together, drops the overlay and logs check-pass', { skip }, () => {
  const { root, folder } = setUp();
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', '5', '-Reason', 'matches the plan']);
  assert.equal(result.status, 0, result.stdout + result.stderr);
  assert.match(result.stdout, /^KEPT 5\.jpg \| logged check-pass/);
  assert.deepEqual(names(folder), ['5.jpg', '5.small.jpg', 'cand-55.jpg.line70.png']); // both overlays of cand-5 gone, another picture's kept
  const [row] = rows(root);
  assert.equal(row.event, 'check-pass');
  assert.equal(String(row.page), '5');
  assert.equal(row.reason, 'matches the plan');
});

test('-HiresOf only logs the Real-ESRGAN copy: model, group <g>-hires, attachment = the ChatGPT file, nothing renamed (Slice 535)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, 'cand-5-chatgpt.jpg'), 'chatgpt');
  const before = names(folder);
  for (const [verdict, event] of [['pass', 'check-pass'], ['fail', 'check-fail']]) {
    const result = run(root, folder, ['-Verdict', verdict, '-Page', '5', '-Group', 'g1', '-HiresOf', 'cand-5-chatgpt.jpg', '-Reason', 'no halos']);
    assert.equal(result.status, 0, result.stdout + result.stderr);
    assert.match(result.stdout, new RegExp(`^LOGGED-HIRES cand-5\\.jpg \\| logged ${event}`));
  }
  assert.deepEqual(names(folder), before);
  const [pass, fail] = rows(root);
  assert.equal(pass.event, 'check-pass');
  assert.equal(fail.event, 'check-fail');
  assert.equal(pass.model, 'Real-ESRGAN x4plus');
  assert.equal(pass.group, 'g1-hires');
  assert.deepEqual(pass.attachments, ['cand-5-chatgpt.jpg']);
});

test('-HiresOf fails with a clear error when the ChatGPT file does not exist and logs nothing (Slice 535 review #6)', { skip }, () => {
  const { root, folder } = setUp();
  const result = run(root, folder, ['-Verdict', 'pass', '-Page', '5', '-Group', 'g1', '-HiresOf', 'missing-chatgpt.png']);
  assert.equal(result.status, 1, result.stdout + result.stderr);
  assert.match(result.stdout, /^FAILED: no ChatGPT file 'missing-chatgpt\.png'/);
  assert.equal(fs.existsSync(path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl')), false);
});

test('-HiresOf refuses a ChatGPT file of another page and logs nothing (Slice 535 review #5)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, 'cand-5-20261210-153012345.png'), 'chatgpt');
  const wrong = run(root, folder, ['-Verdict', 'pass', '-Page', '7', '-Group', 'g1', '-HiresOf', 'cand-5-20261210-153012345.png']);
  assert.equal(wrong.status, 1, wrong.stdout + wrong.stderr);
  assert.match(wrong.stdout, /^FAILED: the ChatGPT file 'cand-5-20261210-153012345\.png' does not name page '7'/);
  assert.equal(fs.existsSync(path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl')), false);
  const right = run(root, folder, ['-Verdict', 'pass', '-Page', '5', '-Group', 'g1', '-HiresOf', 'cand-5-20261210-153012345.png']);
  assert.equal(right.status, 0, right.stdout + right.stderr);
});

test('-HiresOf matches the page token right after cand-: cover is not back-cover, 10 is not a timestamp digit run (Slice 535 review #2)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, 'cand-back-cover-20261210-153012345.png'), 'chatgpt');
  const cover = run(root, folder, ['-Verdict', 'pass', '-Page', 'cover', '-Group', 'g1', '-HiresOf', 'cand-back-cover-20261210-153012345.png']);
  assert.equal(cover.status, 1, cover.stdout + cover.stderr);
  assert.match(cover.stdout, /does not name page 'cover'/);
  fs.writeFileSync(path.join(folder, 'cand-5-20261210-153012345.png'), 'chatgpt');
  const ten = run(root, folder, ['-Verdict', 'pass', '-Page', '10', '-Group', 'g1', '-HiresOf', 'cand-5-20261210-153012345.png']);
  assert.equal(ten.status, 1, ten.stdout + ten.stderr);
  assert.equal(fs.existsSync(path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl')), false);
});

test('pass over an earlier accepted copy keeps the old one in previous/', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, '5.jpg'), 'old');
  fs.writeFileSync(path.join(folder, '5.small.jpg'), 'old small');
  assert.equal(run(root, folder, ['-Verdict', 'pass', '-Name', '5']).status, 0);
  assert.equal(fs.readFileSync(path.join(folder, 'previous', '5.jpg'), 'utf8'), 'old');
  assert.equal(fs.readFileSync(path.join(folder, '5.jpg'), 'utf8'), 'cand-5.jpg');
});

test('fail deletes the candidate, its small copy and its overlay and logs check-fail', { skip }, () => {
  const { root, folder } = setUp();
  const result = run(root, folder, ['-Verdict', 'fail', '-Page', '5', '-Reason', 'a scarf']);
  assert.equal(result.status, 0, result.stdout + result.stderr);
  assert.match(result.stdout, /^DELETED cand-5\.jpg \| logged check-fail/);
  assert.deepEqual(names(folder), ['cand-55.jpg.line70.png']);
  assert.equal(rows(root)[0].event, 'check-fail');
});

test('fail refuses an installed picture such as 3.jpg and deletes nothing (review #1)', { skip }, () => {
  const { root, folder } = setUp();
  for (const file of ['3.jpg', '3.small.jpg', 'cover.jpg', 'back-cover.jpg', 'lineup.jpg', 'prompt-5.txt']) fs.writeFileSync(path.join(folder, file), file);
  const before = names(folder);
  for (const candidate of ['3.jpg', 'cover.jpg', 'back-cover.jpg', 'lineup.jpg', 'prompt-5.txt']) {
    const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', candidate, '-Stem', 'demo', '-Root', root, '-Verdict', 'fail', '-Page', '3'], { encoding: 'utf8' });
    assert.equal(result.status, 1);
    assert.match(result.stdout, /^FAILED: .* is not a candidate/m);
  }
  assert.deepEqual(names(folder), before);
});

test('pass accepts -Name back-cover (review check2 #1)', { skip }, () => {
  const { root, folder } = setUp();
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', 'back-cover']);
  assert.equal(result.status, 0, result.stdout + result.stderr);
  assert.match(result.stdout, /^KEPT back-cover\.jpg/);
  assert.ok(fs.existsSync(path.join(folder, 'back-cover.jpg')));
});

test('-Name and -Stem that are not a page or a book stem are refused (review #3)', { skip }, () => {
  const { root, folder } = setUp();
  const call = (...extra) => spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', 'cand-5.jpg', '-Root', root, '-Verdict', 'pass', ...extra], { encoding: 'utf8' });
  const badName = call('-Stem', 'demo', '-Name', '../../x');
  assert.equal(badName.status, 1);
  assert.match(badName.stdout, /^FAILED: -Name must be/m);
  const badStem = call('-Stem', '..\\evil', '-Name', '5');
  assert.equal(badStem.status, 1);
  assert.match(badStem.stdout, /^FAILED: -Stem may hold only/m);
  assert.equal(names(folder).includes('cand-5.jpg'), true);
});

test('a candidate already named <Name>.jpg is a FAILED line, not a PowerShell error (check3 #3)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, '5.jpg'), 'installed');
  fs.writeFileSync(path.join(folder, '5.small.jpg'), 'installed small');
  const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', '5.jpg', '-Stem', 'demo', '-Root', root, '-Verdict', 'pass', '-Name', '5'], { encoding: 'utf8' });
  assert.equal(result.status, 1, result.stdout + result.stderr);
  assert.match(result.stdout, /^FAILED: 5\.jpg is already named 5/);
  assert.equal(fs.readFileSync(path.join(folder, '5.jpg'), 'utf8'), 'installed');
});

test('a candidate outside -Folder is refused and nothing moves (check3 #3)', { skip }, () => {
  const { root, folder } = setUp();
  const other = path.join(root, 'other');
  fs.mkdirSync(other);
  fs.writeFileSync(path.join(other, 'cand-7.jpg'), 'x');
  fs.writeFileSync(path.join(other, 'cand-7.small.jpg'), 'x');
  const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', path.join(other, 'cand-7.jpg'), '-Stem', 'demo', '-Root', root, '-Verdict', 'pass', '-Name', '7'], { encoding: 'utf8' });
  assert.equal(result.status, 1, result.stdout + result.stderr);
  assert.match(result.stdout, /^FAILED: the candidate .* is not in -Folder/);
  assert.deepEqual(names(other), ['cand-7.jpg', 'cand-7.small.jpg']);
});

test('-BackupFolder puts the replaced picture in the one previous folder the brief names (check3 #4)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, '5.jpg'), 'old');
  const backup = path.join(root, 'previous');
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', '5', '-BackupFolder', backup]);
  assert.equal(result.status, 0, result.stdout + result.stderr);
  assert.equal(fs.readFileSync(path.join(backup, '5.jpg'), 'utf8'), 'old');
  assert.equal(fs.existsSync(path.join(folder, 'previous')), false);
});

test('an older copy that cannot be backed up and removed is a FAILED line naming the installed new picture (review #5)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, '5.png'), 'older');
  const notAFolder = path.join(root, 'file-not-folder');
  fs.writeFileSync(notAFolder, 'x');
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', '5', '-BackupFolder', path.join(notAFolder, 'sub')]);
  assert.equal(result.status, 1, result.stdout + result.stderr);
  assert.match(result.stdout, /^FAILED: the new picture is installed as .*5\.jpg, but an older copy could not be removed/m);
});

test('pass without a small copy changes nothing',{ skip }, () => {
  const { root, folder } = setUp();
  fs.rmSync(path.join(folder, 'cand-5.small.jpg'));
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', '5']);
  assert.equal(result.status, 1);
  assert.match(result.stdout, /^FAILED: no small copy/);
  assert.equal(names(folder).includes('cand-5.jpg'), true);
});

test('with -PageCount the contact sheet waits until every picture is in the folder', { skip }, () => {
  const { root, folder } = setUp();
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', '5', '-PageCount', '5']);
  assert.match(result.stdout, /\| contact sheet waits for cover,1,2,3,4$/m);
});

test('a log error is one warning and the files are still renamed', { skip }, () => {
  const { root, folder } = setUp();
  const result = run(root, folder, ['-Verdict', 'pass', '-Name', '5', '-Page', 'bad page!']);
  assert.equal(result.status, 0);
  assert.match(result.stdout, /LOG WARNING/);
  assert.deepEqual(names(folder), ['5.jpg', '5.small.jpg', 'cand-55.jpg.line70.png']);
});

test('a second replacement keeps the first backup in previous/ (review #3)', { skip }, () => {
  const { root, folder } = setUp();
  fs.writeFileSync(path.join(folder, '5.jpg'), 'v1');
  assert.equal(run(root, folder, ['-Verdict', 'pass', '-Name', '5']).status, 0);
  for (const file of ['cand-5.jpg', 'cand-5.small.jpg']) fs.writeFileSync(path.join(folder, file), 'v3');
  assert.equal(run(root, folder, ['-Verdict', 'pass', '-Name', '5']).status, 0);
  const kept = fs.readdirSync(path.join(folder, 'previous')).filter(f => !f.includes('small'));
  assert.deepEqual(kept.map(f => fs.readFileSync(path.join(folder, 'previous', f), 'utf8')).sort(), ['cand-5.jpg', 'v1']);
});

test('pass over a page the book lists as accepted is refused unless -UserAskedRedo (review #8)', { skip }, () => {
  const { root, folder } = setUp();
  const book = path.join(root, 'content', 'dino', 'demo');
  fs.mkdirSync(path.join(book, 'high-res'), { recursive: true });
  fs.writeFileSync(path.join(book, 'high-res', '5.jpg'), 'accepted');
  fs.writeFileSync(path.join(book, 'art.md'), '# Art\n\n## Accepted by the user\n\n| 5 | high-res/5.jpg | 100 |\n');
  const refused = run(root, folder, ['-Verdict', 'pass', '-Name', '5']);
  assert.equal(refused.status, 1);
  assert.match(refused.stdout, /^FAILED: REFUSED: .*Accepted by the user/m);
  assert.equal(names(folder).includes('cand-5.jpg'), true);
  assert.equal(run(root, folder, ['-Verdict', 'pass', '-Name', '5', '-UserAskedRedo']).status, 0);
});

test('pass without -Stem is refused, so the accepted-page guard cannot be skipped (medium #2)', { skip }, () => {
  const { root, folder } = setUp();
  const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', 'cand-5.jpg', '-Root', root, '-Verdict', 'pass', '-Name', '5'], { encoding: 'utf8' });
  assert.equal(result.status, 1);
  assert.match(result.stdout, /^FAILED: -Stem is required for pass/m);
  assert.equal(names(folder).includes('cand-5.jpg'), true);
});

test('a png candidate replaces an older 5.jpg, which goes to previous/ (medium #3)', { skip }, () => {
  const { root, folder } = setUp();
  fs.renameSync(path.join(folder, 'cand-5.jpg'), path.join(folder, 'cand-5.png'));
  fs.writeFileSync(path.join(folder, '5.jpg'), 'stale');
  const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', 'cand-5.png', '-Stem', 'demo', '-Root', root, '-Verdict', 'pass', '-Name', '5'], { encoding: 'utf8' });
  assert.equal(result.status, 0, result.stdout + result.stderr);
  assert.equal(names(folder).includes('5.jpg'), false);
  assert.equal(names(folder).includes('5.png'), true);
  assert.equal(fs.readFileSync(path.join(folder, 'previous', '5.jpg'), 'utf8'), 'stale');
});

// Slice 516 item 2: pass renames only cand-* files, as fail deletes only cand-* files.
test('pass refuses an installed picture as the candidate: -Candidate 3.jpg -Name 4 renames nothing', { skip }, () => {
  const { root, folder } = setUp();
  for (const file of ['3.jpg', '3.small.jpg']) fs.writeFileSync(path.join(folder, file), file);
  const before = names(folder);
  const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', '3.jpg', '-Stem', 'demo', '-Root', root, '-Verdict', 'pass', '-Name', '4'], { encoding: 'utf8' });
  assert.equal(result.status, 1, result.stdout + result.stderr);
  assert.match(result.stdout, /^FAILED: 3\.jpg is not a candidate/);
  assert.deepEqual(names(folder), before);
});

// Slice 516 item 1: the older <Name>.<other extension> is backed up and removed only once the candidate has moved.
test('when the candidate cannot move, the older picture with another extension stays and nothing is backed up', { skip }, async () => {
  const { root, folder } = setUp();
  fs.renameSync(path.join(folder, 'cand-5.jpg'), path.join(folder, 'cand-5.png'));
  fs.writeFileSync(path.join(folder, '5.jpg'), 'stale');
  const holder = spawn('pwsh', ['-NoProfile', '-Command', `$f = [System.IO.File]::Open('${path.join(folder, 'cand-5.png')}', 'Open', 'Read', 'None'); Write-Host LOCKED; Start-Sleep -Seconds 60`], { stdio: ['ignore', 'pipe', 'ignore'] });
  try {
    await new Promise(resolve => holder.stdout.on('data', data => { if (String(data).includes('LOCKED')) resolve(); }));
    const result = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, '-Folder', folder, '-Candidate', 'cand-5.png', '-Stem', 'demo', '-Root', root, '-Verdict', 'pass', '-Name', '5'], { encoding: 'utf8' });
    assert.equal(result.status, 1, result.stdout + result.stderr);
    assert.match(result.stdout, /^FAILED: could not move the picture/);
    assert.equal(fs.readFileSync(path.join(folder, '5.jpg'), 'utf8'), 'stale');
    assert.equal(fs.existsSync(path.join(folder, 'cand-5.small.jpg')), true); // the small copy was put back
  } finally { holder.kill(); }
});
