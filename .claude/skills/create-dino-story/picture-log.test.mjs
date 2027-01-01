// Slice 495: tools/dino/picture-log.ps1 run for real (pwsh) against a temp book root.
// Run: node --test ".claude/skills/create-dino-story/*.test.mjs"
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawn, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SCRIPT = path.join(HERE, '..', '..', '..', 'tools', 'dino', 'picture-log.ps1');
const PWSH = spawnSync('pwsh', ['-NoProfile', '-Command', '$PSVersionTable.PSVersion.Major'], { encoding: 'utf8' }).status === 0;
const skip = !PWSH && 'pwsh not installed';

const madeFolders = [];   // Slice 798: every folder this file makes, removed by the `after` hook below
const makeFolder = prefix => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), prefix));
  madeFolders.push(dir);
  return dir;
};
after(() => { for (const dir of madeFolders) fs.rmSync(dir, { recursive: true, force: true, maxRetries: 5 }); });
const newRoot = () => makeFolder('picture-log-');
const logPath = root => path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl');
const argsFor = (root, verb, extra) => ['-NoProfile', '-File', SCRIPT, verb, '-Stem', 'demo', '-Root', root, ...extra];
const run = (root, verb, extra) => spawnSync('pwsh', argsFor(root, verb, extra), { encoding: 'utf8' });
const add = (root, page, event) => run(root, 'add', ['-Page', page, '-Event', event]);
const rows = root => fs.readFileSync(logPath(root), 'utf8').split('\n').filter(Boolean).map(line => JSON.parse(line));

test('append: a log with no final LF gets the next record on its own line', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), '{"page":9,"try":1}');
  assert.equal(add(root, '9', 'saved').status, 0);
  const text = fs.readFileSync(logPath(root), 'utf8');
  assert.match(text, /^\{"page":9,"try":1\}\n\{/);
  assert.equal(text.endsWith('\n'), true);
});

test('append: a log with a final LF is not given an extra blank line', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), '{"page":9,"try":1}\n');
  assert.equal(add(root, '9', 'saved').status, 0);
  assert.equal(fs.readFileSync(logPath(root), 'utf8').includes('\n\n'), false);
  assert.equal(rows(root).length, 2);
});

test('page "01" and "1" are one page, so try numbering continues', { skip }, () => {
  const root = newRoot();
  assert.equal(add(root, '01', 'saved').status, 0);
  assert.equal(add(root, '1', 'saved').status, 0);
  assert.equal(add(root, '01', 'check-pass').status, 0);
  assert.deepEqual(rows(root).map(row => [row.page, row.try]), [[1, 1], [1, 2], [1, 2]]);
});

test('a bad line is skipped with a warning and logging goes on', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), 'garbage\n{"page":2,"try":3}\n');
  const added = add(root, '2', 'saved');
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.match(added.stdout, /skipped unreadable line 1/);
  assert.equal(JSON.parse(fs.readFileSync(logPath(root), 'utf8').split('\n')[2]).try, 4);
  const shown = run(root, 'show', ['-Page', '2']);
  assert.equal(shown.status, 0);
  assert.match(shown.stdout, /page 2 try 4/);
});

test('an unreadable -PromptFile still logs the line, with an empty prompt and a warning', { skip }, () => {
  const root = newRoot();
  const added = run(root, 'add', ['-Page', '3', '-Event', 'saved', '-Reason', 'r', '-PromptFile', path.join(root, 'missing.txt')]);
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.match(added.stdout, /WARNING could not read -PromptFile/);
  const [row] = rows(root);
  assert.equal(row.prompt, '');
  assert.equal(row.event, 'saved');
  assert.equal(row.reason, 'r; prompt-unreadable');
});

test('an unreadable -PromptFile keeps the -Prompt that was given', { skip }, () => {
  const root = newRoot();
  const added = run(root, 'add', ['-Page', '3', '-Event', 'saved', '-Prompt', 'given text', '-PromptFile', path.join(root, 'missing.txt')]);
  assert.equal(added.status, 0, added.stdout + added.stderr);
  const [row] = rows(root);
  assert.equal(row.prompt, 'given text');
  assert.equal(row.reason, 'prompt-unreadable');
});

test('a relative -PromptFile is resolved against the PowerShell location after Set-Location', { skip }, () => {
  const root = newRoot();
  const folder = path.join(root, 'work');
  fs.mkdirSync(folder);
  fs.writeFileSync(path.join(folder, 'p.txt'), 'from the file');
  const command = `Set-Location -LiteralPath '${folder}'; & '${SCRIPT}' add -Stem demo -Root '${root}' -Page 3 -Event saved -PromptFile p.txt`;
  const added = spawnSync('pwsh', ['-NoProfile', '-Command', command], { encoding: 'utf8' });
  assert.equal(added.status, 0, added.stdout + added.stderr);
  const [row] = rows(root);
  assert.equal(row.prompt, 'from the file');
  assert.equal(row.reason, '');
});

test('a non-numeric or missing try on an old line is skipped for numbering with a warning', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.dirname(logPath(root)), { recursive: true });
  fs.writeFileSync(logPath(root), '{"page":4,"try":"x"}\n{"page":4,"try":null}\n{"page":4}\n{"page":4,"try":2}\n');
  const added = add(root, '4', 'saved');
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.match(added.stdout, /ignored a non-numeric try/);
  assert.equal(rows(root).at(-1).try, 3);
});

test('concurrent adds give consecutive tries and whole lines', { skip }, async () => {
  const root = newRoot();
  const count = 6;
  const codes = await Promise.all(Array.from({ length: count }, () => new Promise(resolve => {
    const child = spawn('pwsh', argsFor(root, 'add', ['-Page', '5', '-Event', 'saved']), { stdio: 'ignore' });
    child.on('close', resolve);
  })));
  assert.deepEqual(codes, Array(count).fill(0));
  assert.deepEqual(rows(root).map(row => row.try).sort((a, b) => a - b), [1, 2, 3, 4, 5, 6]);
});

test('Slice 496: a saved line keeps this try\'s own copy (and small copy) as `kept`, so a later try at the same path cannot replace it', { skip }, () => {
  const root = newRoot();
  const work = makeFolder('picture-work-');
  const file = path.join(work, 'cand-7.jpg');
  for (const [tryNo, text] of [[1, 'FIRST'], [2, 'SECOND']]) {
    fs.writeFileSync(file, text);
    fs.writeFileSync(path.join(work, 'cand-7.small.jpg'), `${text}-small`);
    const added = run(root, 'add', ['-Page', '7', '-Event', 'saved', '-File', file]);
    assert.equal(added.status, 0, added.stdout + added.stderr);
    assert.equal(rows(root).at(-1).try, tryNo);
  }
  const [one, two] = rows(root);
  // Check #3: `kept` is relative to the saved picture's folder, never a machine path.
  assert.equal(one.kept, 'tries/7-try1.jpg');
  assert.equal(two.kept, 'tries/7-try2.jpg');
  const at = row => path.join(work, row.kept);
  assert.equal(fs.readFileSync(at(one), 'utf8'), 'FIRST');
  assert.equal(fs.readFileSync(at(one).replace(/\.jpg$/, '.small.jpg'), 'utf8'), 'FIRST-small');
  assert.equal(fs.readFileSync(at(two), 'utf8'), 'SECOND');
  // Review #5: the copy is made before the log lock to a temp name and renamed inside it; no temp copy is left behind.
  assert.deepEqual(fs.readdirSync(path.dirname(at(one))).filter(name => name.includes('pending')), []);
});

test('Slice 496 check #2: when the log line cannot be written, the pending copy in tries/ is removed', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(logPath(root), { recursive: true });   // a folder where the log file should be: the write fails
  const work = makeFolder('picture-work-');
  const file = path.join(work, 'cand-8.jpg');
  fs.writeFileSync(file, 'PICTURE');
  fs.writeFileSync(path.join(work, 'cand-8.small.jpg'), 'small');
  run(root, 'add', ['-Page', '8', '-Event', 'saved', '-File', file]);
  assert.deepEqual(fs.readdirSync(path.join(work, 'tries')), []);
});

test('Slice 496: a saved line for a file that is gone is still logged, without `kept`', { skip }, () => {
  const root = newRoot();
  const added = run(root, 'add', ['-Page', '7', '-Event', 'saved', '-File', path.join(os.tmpdir(), 'no-such-picture-496.jpg')]);
  assert.equal(added.status, 0, added.stdout + added.stderr);
  assert.equal('kept' in rows(root)[0], false);
});

test('Slice 610: -Chat takes new, same and a real chatgpt.com chat address (also inside a project), and refuses another text', { skip }, () => {
  const root = newRoot();
  const chats = ['new', 'same', 'https://chatgpt.com/c/abc-123', 'https://chatgpt.com/g/g-p-1-book/c/abc-123'];
  for (const chat of chats) {
    const added = run(root, 'add', ['-Page', '7', '-Event', 'saved', '-Chat', chat]);
    assert.equal(added.status, 0, added.stdout + added.stderr);
  }
  assert.deepEqual(rows(root).map(r => r.chat), chats);
  assert.notEqual(run(root, 'add', ['-Page', '7', '-Event', 'saved', '-Chat', 'https://example.com/c/x']).status, 0);
});

// Slice 614: nothing is written into the primary checkout (its .git is a folder; a worktree's .git is a file).
test('a log root that is a primary checkout is refused, add and check, and nothing is written (Slice 614)', { skip }, () => {
  const root = newRoot();
  fs.mkdirSync(path.join(root, '.git'));
  const added = add(root, '9', 'saved');
  assert.equal(added.status, 1);
  assert.match(added.stdout, /picture-log: REFUSED: .*inside the primary checkout/);
  assert.equal(fs.existsSync(logPath(root)), false);
  const checked = run(root, 'check', []);
  assert.equal(checked.status, 1);
  assert.match(checked.stdout, /REFUSED/);
});

test('a worktree root (.git is a file) and a root under no repository are allowed; check prints the path (Slice 614)', { skip }, () => {
  const root = newRoot();
  fs.writeFileSync(path.join(root, '.git'), 'gitdir: D:/elsewhere/.git/worktrees/x');
  assert.equal(add(root, '9', 'saved').status, 0);
  const checked = run(root, 'check', []);
  assert.equal(checked.status, 0);
  assert.match(checked.stdout, /^LOG OK .*picture-log\.jsonl/);
});

test('the book-store clone content/dino/.git is skipped: the checkout holding it decides (Slice 694 part C)', { skip }, () => {
  const worktree = newRoot();
  fs.writeFileSync(path.join(worktree, '.git'), 'gitdir: D:/elsewhere/.git/worktrees/x');
  fs.mkdirSync(path.join(worktree, 'content', 'dino', '.git'), { recursive: true });
  fs.writeFileSync(path.join(worktree, 'content.lock'), 'x\n');   // a pulled clone sits in a checkout that has the pin file (Slice 694 part E)
  assert.equal(add(worktree, '9', 'saved').status, 0);
  assert.equal(run(worktree, 'check', []).status, 0);
  const primary = newRoot();
  fs.mkdirSync(path.join(primary, '.git'));
  fs.mkdirSync(path.join(primary, 'content', 'dino', '.git'), { recursive: true });
  fs.writeFileSync(path.join(primary, 'content.lock'), 'x\n');
  const refused = add(primary, '9', 'saved');
  assert.equal(fs.existsSync(logPath(primary)), false);
  const plain = newRoot();   // a folder that merely ends in content/dino, with a .git but no pin file beside it, is not a pulled clone: it counts as a checkout
  fs.mkdirSync(path.join(plain, 'content', 'dino', '.git'), { recursive: true });
  fs.mkdirSync(path.join(plain, '.git'));
  assert.equal(add(plain, '9', 'saved').status, 1);
  assert.equal(refused.status, 1);
  assert.match(refused.stdout, /REFUSED/);
  assert.equal(fs.existsSync(logPath(primary)), false);
});

test('a relative -LogFolder is judged against the PowerShell location, not the process folder (review #4)', { skip }, () => {
  const primary = newRoot();
  fs.mkdirSync(path.join(primary, '.git'));
  const command = `Set-Location -LiteralPath '${primary}'; & '${SCRIPT}' check -Stem demo -Root '${newRoot()}' -LogFolder 'tmp/work'`;
  const result = spawnSync('pwsh', ['-NoProfile', '-Command', command], { encoding: 'utf8', cwd: os.tmpdir() });
  assert.equal(result.status, 1, result.stdout + result.stderr);
  assert.match(result.stdout + result.stderr, /REFUSED/);
});

test('-LogFolder logs into the work folder, not content/dino; inside a primary checkout it is refused (Slice 614)', { skip }, () => {
  const root = newRoot();
  const work = path.join(newRoot(), 'work');
  const result = run(root, 'add', ['-Page', 'cover', '-Event', 'saved', '-LogFolder', work]);
  assert.equal(result.status, 0);
  assert.equal(fs.existsSync(logPath(root)), false);
  assert.equal(JSON.parse(fs.readFileSync(path.join(work, 'picture-log.jsonl'), 'utf8').trim()).page, 'cover');
  const primary = newRoot();
  fs.mkdirSync(path.join(primary, '.git'));
  const refused = run(root, 'add', ['-Page', 'cover', '-Event', 'saved', '-LogFolder', path.join(primary, 'tmp', 'work')]);
  assert.equal(refused.status, 1);
  assert.equal(fs.existsSync(path.join(primary, 'tmp', 'work', 'picture-log.jsonl')), false);
});
