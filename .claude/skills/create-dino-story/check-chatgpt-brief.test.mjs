// Slice 602: check-chatgpt-brief.mjs against a temp repo root (a demo book with high-res pages, sheets, covers, a picture log).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { checkBrief, parseBrief, templateFirstSentence, attachList, isPrimaryCheckout } from './check-chatgpt-brief.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SCRIPT = path.join(HERE, 'check-chatgpt-brief.mjs');
const PROMPTS = fs.readFileSync(path.join(HERE, 'prompts.md'), 'utf8');
const FIRST = templateFirstSentence(PROMPTS);
const GOOD_PROMPT = `${FIRST} Paint it the way the book's own illustrator would.\n\nThe picture: portrait 3:4.\n`;
// The two Ali Baba cover briefs of 2026-12-10.
const G9_PROMPT = `${FIRST} Soft watercolour and coloured pencil, transparent watercolour washes, pencil lines.\n`;

function write(file, text) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, text);
}

function makeRoot() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'chatgpt-brief-'));
  const book = path.join(root, 'content', 'dino', 'demo');
  write(path.join(book, 'high-res', '2.jpg'), 'gemini page two');
  write(path.join(book, 'high-res', '3.jpg'), 'chatgpt page three');
  write(path.join(book, 'cover.jpg'), 'the approved cover');
  write(path.join(book, 'high-res', 'cover.jpg'), 'the approved cover hires');
  write(path.join(book, 'back-cover.jpg'), 'the back cover');
  write(path.join(book, 'characters', 'sheet-a.jpg'), 'sheet a');
  write(path.join(book, 'characters', 'sheet-b.jpg'), 'sheet b');
  write(path.join(book, 'characters', 'place-cave.jpg'), 'place cave');
  write(path.join(root, 'work', 'cand-cover.jpg'), 'rough chatgpt cover');
  write(path.join(root, 'upload', 'copy-of-page2.jpg'), 'gemini page two');
  write(path.join(root, 'upload', 'not-in-book.jpg'), 'something else');
  const rows = [
    { event: 'saved', page: '2', try: 1, model: 'Hydrogen' },
    { event: 'saved', page: '3', try: 1, model: 'Hydrogen' },
    { event: 'saved', page: '3', try: 2, model: 'ChatGPT' },
  ];
  write(path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl'), rows.map(r => JSON.stringify(r)).join('\n') + '\n');
  write(path.join(root, 'work', 'prompt.txt'), GOOD_PROMPT);
  return root;
}

function brief(root, over = {}) {
  const f = {
    owner: 'demo-5', 'prompt file': path.join(root, 'work', 'prompt.txt'),
    attach: ['content/dino/demo/high-res/2.jpg', 'content/dino/demo/characters/sheet-a.jpg', 'content/dino/demo/characters/place-cave.jpg'].join(', '),
    'upload folder': path.join(root, 'upload'), out: path.join(root, 'work', 'cand-5.jpg'),
    worktree: root, stem: 'demo', page: '5', group: 'g1', ...over,
  };
  return 'CHATGPT-DRAW BRIEF\n' + Object.entries(f).map(([k, v]) => `${k}: ${v}`).join('\n') + '\n';
}

const run = (root, over, prompt) => {
  if (prompt !== undefined) write(path.join(root, 'work', 'prompt.txt'), prompt);
  return checkBrief(brief(root, over), PROMPTS).fails;
};

test('a Gemini page + sheets + template prompt passes', () => {
  assert.deepEqual(run(makeRoot()), []);
});

test('Slice 610: one refsheet-<page>.jpg attachment passes; extras, a missing, empty or cover sheet, and bad prompts still fail', () => {
  const root = makeRoot();
  const jpeg = text => Buffer.concat([Buffer.from([0xff, 0xd8, 0xff, 0xe0]), Buffer.from(text)]);
  write(path.join(root, 'work', 'refsheet-5.jpg'), jpeg('a made reference sheet'));
  const sheet = path.join(root, 'work', 'refsheet-5.jpg');
  assert.deepEqual(run(root, { attach: sheet }), []);
  assert.deepEqual(run(root, { attach: 'work/refsheet-5.jpg' }), []);
  assert.match(run(root, { attach: `${sheet}, content/dino/demo/characters/sheet-a.jpg` }).join(), /only attachment/);
  assert.match(run(root, { attach: 'work/refsheet-9.jpg' }).join(), /attach file not found/);
  write(path.join(root, 'work', 'refsheet-6.jpg'), '');
  assert.match(run(root, { attach: 'work/refsheet-6.jpg' }).join(), /is empty/);
  // the cover's own bytes under a sheet name: the cover guard still runs
  write(path.join(root, 'content', 'dino', 'demo', 'cover.jpg'), jpeg('the approved cover'));
  write(path.join(root, 'work', 'refsheet-5.jpg'), jpeg('the approved cover'));
  assert.match(run(root, { attach: sheet }).join(), /cover or back cover/);
  write(path.join(root, 'work', 'refsheet-5.jpg'), jpeg('a made reference sheet'));
  assert.match(run(root, { attach: sheet }, G9_PROMPT).join(), /medium words/);
  assert.match(run(root, { attach: sheet }, 'Paint a page.\n').join(), /template's first sentence/);
});

test('Slice 610 review: a sheet that is not a JPEG, for another page, or outside the out and book folders fails', () => {
  const root = makeRoot();
  write(path.join(root, 'work', 'refsheet-5.jpg'), 'plain text, no JPEG header');
  assert.match(run(root, { attach: 'work/refsheet-5.jpg' }).join(), /not a JPEG/);
  const jpeg = Buffer.concat([Buffer.from([0xff, 0xd8, 0xff, 0xe0]), Buffer.from('sheet')]);
  write(path.join(root, 'work', 'refsheet-12.jpg'), jpeg);
  assert.match(run(root, { attach: 'work/refsheet-12.jpg' }).join(), /not this brief's sheet \(refsheet-5\.jpg\)/);
  write(path.join(root, 'upload', 'refsheet-5.jpg'), jpeg);
  assert.match(run(root, { attach: 'upload/refsheet-5.jpg' }).join(), /out folder or the book's folder/);
});

test('Slice 610 review: a back-cover sheet passes with no page line, and two loose character files with no sheet fail', () => {
  const root = makeRoot();
  const jpeg = Buffer.concat([Buffer.from([0xff, 0xd8, 0xff, 0xe0]), Buffer.from('back sheet')]);
  write(path.join(root, 'work', 'refsheet-back-cover.jpg'), jpeg);
  const noPage = { attach: 'work/refsheet-back-cover.jpg', owner: 'demo-back-cover', page: undefined };
  const text = brief(root, noPage).replace(/^page: undefined\n/m, '');
  assert.deepEqual(checkBrief(text, PROMPTS).fails, []);
  const loose = run(root, { attach: 'content/dino/demo/characters/sheet-a.jpg, content/dino/demo/characters/place-cave.jpg' });
  assert.match(loose.join(), /first attach .* is not a picture in/);
});

const CHAT_URL = 'https://chatgpt.com/c/abc-123';
const FOLLOW_UP = 'Another page for the same book, as in the pictures above. The picture: portrait 3:4.\n';

test('chat: same with no attachments and a follow-up prompt passes (Slice 610)', () => {
  assert.deepEqual(run(makeRoot(), { attach: '0', chat: `same ${CHAT_URL}`, account: 'Alpha' }, FOLLOW_UP), []);
});

test('chat: same accepts a project or custom GPT chat address, and needs no account line (Slice 614: a name never stops a picture)', () => {
  const root = makeRoot();
  const project = 'https://chatgpt.com/g/g-p-123-book/c/abc-123';
  assert.deepEqual(run(root, { attach: '0', chat: `same ${project}`, account: 'Alpha' }, FOLLOW_UP), []);
  assert.deepEqual(run(root, { attach: '0', chat: `same ${CHAT_URL}` }, FOLLOW_UP), []);
});

test('chat: same needs the chat address, attaches nothing, and still refuses medium words (Slice 610)', () => {
  const root = makeRoot();
  assert.match(run(root, { attach: '0', chat: 'same', account: 'Alpha' }, FOLLOW_UP).join(), /needs the chat address/);
  assert.match(run(root, { chat: `same ${CHAT_URL}`, account: 'Alpha' }, FOLLOW_UP).join(), /attaches nothing/);
  assert.match(run(root, { attach: '0', chat: `same ${CHAT_URL}`, account: 'Alpha' }, 'Another page, soft watercolour washes.\n').join(), /medium words/);
});

test('without chat: same, no attach file and a prompt without the template still fail (Slice 610)', () => {
  const root = makeRoot();
  assert.match(run(root, { attach: '0' }, GOOD_PROMPT).join(), /no attach file/);
  assert.match(run(root, {}, FOLLOW_UP).join(), /does not start with the template/);
});

test('a copy of the Gemini page in the upload folder still passes (by hash)', () => {
  assert.deepEqual(run(makeRoot(), { attach: 'copy-of-page2.jpg, content/dino/demo/characters/sheet-b.jpg' }), []);
});

test('first attach not in high-res fails', () => {
  const fails = run(makeRoot(), { attach: 'not-in-book.jpg, content/dino/demo/characters/sheet-a.jpg' });
  assert.equal(fails.length, 1);
  assert.match(fails[0], /not a picture in content\/dino\/demo\/high-res/);
});

test('first attach whose latest saved picture is ChatGPT fails', () => {
  const fails = run(makeRoot(), { attach: 'content/dino/demo/high-res/3.jpg' });
  assert.match(fails.join('\n'), /page 3.*ChatGPT/);
});

test('g10: the approved cover attached as a reference fails', () => {
  const root = makeRoot();
  const fails = run(root, { attach: 'content/dino/demo/high-res/2.jpg, content/dino/demo/cover.jpg, content/dino/demo/characters/sheet-a.jpg' });
  assert.ok(fails.some(f => /cover or back cover/.test(f)));
  assert.ok(fails.some(f => /cover\.jpg is not a file under .*characters/.test(f)));
});

test('the back cover and the high-res cover copy fail too', () => {
  const fails = run(makeRoot(), { attach: 'content/dino/demo/high-res/2.jpg, content/dino/demo/back-cover.jpg, content/dino/demo/high-res/cover.jpg' });
  assert.equal(fails.filter(f => /cover or back cover/.test(f)).length, 2);
});

test('a cand-*.jpg from the out folder fails', () => {
  const fails = run(makeRoot(), { attach: 'content/dino/demo/high-res/2.jpg, work/cand-cover.jpg' });
  assert.ok(fails.some(f => /cand-cover\.jpg is a cand-/.test(f)));
});

test('a later attach outside characters/ fails', () => {
  const fails = run(makeRoot(), { attach: 'content/dino/demo/high-res/2.jpg, not-in-book.jpg' });
  assert.ok(fails.some(f => /not-in-book\.jpg is not a file under/.test(f)));
});

test('g9: medium words in the prompt fail', () => {
  const fails = run(makeRoot(), {}, G9_PROMPT);
  assert.equal(fails.length, 1);
  assert.match(fails[0], /watercolour, pencil, washes/);
});

test('medium words match whole words only', () => {
  assert.deepEqual(run(makeRoot(), {}, `${FIRST} The seagull washed ashore; a pencilled sign is not here.\n`), []);
  assert.match(run(makeRoot(), {}, `${FIRST} Gouache and PAPER TEXTURE, a Wash.\n`).join(), /gouache, paper texture, wash/);
});

test('a prompt that does not start with the template sentence fails', () => {
  const fails = run(makeRoot(), {}, 'Draw a nice picture of a camel.\n');
  assert.match(fails[0], /does not start with the template's first sentence/);
});

test('more than 6 attachments fails', () => {
  const sheets = Array(6).fill('content/dino/demo/characters/sheet-a.jpg').join(', ');
  const fails = run(makeRoot(), { attach: `content/dino/demo/high-res/2.jpg, ${sheets}` });
  assert.ok(fails.some(f => /7 attachments, at most 6/.test(f)));
});

test('no attach and a missing attach file fail', () => {
  assert.match(run(makeRoot(), { attach: '0' }).join(), /no attach file/);
  assert.match(run(makeRoot(), { attach: 'content/dino/demo/high-res/2.jpg, nope.jpg' }).join(), /attach file not found/);
});

test('a non-book brief is not checked', () => {
  const root = makeRoot();
  const res = checkBrief(brief(root, { kind: 'non-book', attach: '0' }), PROMPTS);
  assert.equal(res.skipped, true);
  assert.deepEqual(res.fails, []);
});

test('Slice 614: avoid account is refused, and account: only with chat: same', () => {
  const root = makeRoot();
  assert.match(run(root, { 'avoid account': 'Elinsoft' }).join(), /avoid account: is not allowed/);
  assert.match(run(root, { account: 'Elinsoft' }).join(), /account: is only allowed with chat: same/);
  assert.deepEqual(run(root, { attach: '0', chat: `same ${CHAT_URL}`, account: 'Alpha' }, FOLLOW_UP), []);
  const nonBook = checkBrief(brief(root, { kind: 'non-book', attach: '0', 'avoid account': 'X' }), PROMPTS);
  assert.equal(nonBook.skipped, false);
  assert.match(nonBook.fails.join(), /avoid account/);
  for (const spelling of ['avoid-account', 'avoid  account', 'Avoid_Account']) assert.match(run(root, { [spelling]: 'Elinsoft' }).join(), /avoid account: is not allowed/, spelling);
});

test('Slice 614: a non-book brief with no log folder and no stem in a primary checkout is not refused; with a stem it is', () => {
  const root = makeRoot();
  fs.mkdirSync(path.join(root, '.git'));
  const plain = checkBrief(brief(root, { kind: 'non-book', attach: '0', stem: undefined }).replace(/^stem: undefined\n/m, ''), PROMPTS);
  assert.deepEqual(plain.fails, []);
  assert.match(checkBrief(brief(root, { kind: 'non-book', attach: '0' }), PROMPTS).fails.join(), /primary checkout/);
});

test('Slice 614: a brief whose worktree (or log folder) is the primary checkout is refused', () => {
  const root = makeRoot();
  fs.mkdirSync(path.join(root, '.git'));
  assert.match(run(root, {}).join(), /primary checkout/);
  const work = path.join(root, 'work');
  assert.match(run(root, { 'log folder': work }).join(), /primary checkout/);
  assert.match(run(root, { 'log folder': 'work' }).join(), /primary checkout/);
  fs.rmSync(path.join(root, '.git'), { recursive: true });
  fs.writeFileSync(path.join(root, '.git'), 'gitdir: elsewhere');
  assert.deepEqual(run(root, {}), []);
  // review #6: a relative log folder is judged against the brief's worktree (where the logger runs), not the checker's cwd
  assert.deepEqual(run(root, { 'log folder': 'work' }), []);
  // review #8: a prose line with an underscored word is not a brief field
  assert.deepEqual(parseBrief('Some_Note: x\nlog-folder: y'), {});
  assert.equal(isPrimaryCheckout(path.join(os.tmpdir(), 'no-such-folder-614')), false);
});

test('the template sentence is read from prompts.md', () => {
  assert.match(FIRST, /^This is a new page for an existing children's picture book\.$/);
  assert.deepEqual(attachList('0'), []);
  assert.equal(parseBrief('a b: c\nx: y').x, 'y');
});

test('CLI prints OK / FAIL lines with the exit code', () => {
  const root = makeRoot();
  const ok = path.join(root, 'ok.txt');
  write(ok, brief(root));
  const pass = spawnSync('node', [SCRIPT, ok], { encoding: 'utf8' });
  assert.equal(pass.status, 0);
  assert.equal(pass.stdout.trim(), 'OK');
  write(path.join(root, 'work', 'prompt.txt'), G9_PROMPT);
  const fail = spawnSync('node', [SCRIPT, ok], { encoding: 'utf8' });
  assert.equal(fail.status, 1);
  assert.match(fail.stdout, /^FAIL prompt contains medium words/);
});

const IMAGE1_LINE = PROMPTS.split('\n').find(l => /almost no paper texture/.test(l));

test('the template\'s own "almost no paper texture" line passes, a bare "paper texture" still fails', () => {
  assert.ok(IMAGE1_LINE, 'prompts.md has the Image 1 line');
  assert.deepEqual(run(makeRoot(), {}, `${GOOD_PROMPT}${IMAGE1_LINE}\n`), []);
  assert.match(run(makeRoot(), {}, `${GOOD_PROMPT}Add paper texture.\n`).join(), /paper texture/);
});

test('a ChatGPT page whose newest saved row has an empty model still fails; bad log lines are skipped', () => {
  const root = makeRoot();
  const log = path.join(root, 'content', 'dino', 'demo', 'picture-log.jsonl');
  fs.appendFileSync(log, `${JSON.stringify({ event: 'saved', page: '3', try: 3, model: '' })}\n{"event":"saved","pa\n`);
  assert.match(run(root, { attach: 'content/dino/demo/high-res/3.jpg' }).join(), /page 3.*ChatGPT/);
});

test('a Git LFS pointer in high-res matches the real bytes of the attached copy', () => {
  const root = makeRoot();
  const oid = crypto.createHash('sha256').update('gemini page two').digest('hex');
  write(path.join(root, 'content', 'dino', 'demo', 'high-res', '2.jpg'), `version https://git-lfs.github.com/spec/v1\noid sha256:${oid}\nsize 15\n`);
  assert.deepEqual(run(root, { attach: 'copy-of-page2.jpg, content/dino/demo/characters/sheet-a.jpg' }), []);
  assert.deepEqual(run(root), []);
  assert.match(run(root, { attach: 'not-in-book.jpg' }).join(), /not a picture in/);
});

test('an empty template sentence throws instead of passing every prompt', () => {
  const noEnd = PROMPTS.replace(/^This is a new page[^\n]*\n/m, '').split('```\n').slice(0, 2).join('```\n') + '```\nno terminator here';
  assert.throws(() => templateFirstSentence(noEnd), /empty|not found/);
  const bare = PROMPTS.slice(0, PROMPTS.indexOf('```\n', PROMPTS.indexOf('Before writing the prompt, check')) + 4);
  assert.throws(() => templateFirstSentence(bare), /empty/);
});

test('a missing prompts.md makes the CLI print a FAIL line, never a stack trace', () => {
  const root = makeRoot();
  const briefFile = path.join(root, 'b.txt');
  write(briefFile, brief(root));
  const copy = path.join(root, 'copy', 'check-chatgpt-brief.mjs');
  write(copy, fs.readFileSync(SCRIPT, 'utf8'));
  const res = spawnSync('node', [copy, briefFile], { encoding: 'utf8' });
  assert.equal(res.status, 1);
  assert.match(res.stdout, /^FAIL internal error/);
});
