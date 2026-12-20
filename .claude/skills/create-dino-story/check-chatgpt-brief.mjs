// Slice 602: refuses a ChatGPT book-picture brief whose prompt or attached pictures break prompts.md *Draw with ChatGPT*.
// Usage: node check-chatgpt-brief.mjs <brief file>   -> `OK` (exit 0) or one `FAIL <reason>` line per problem (exit 1).
// Brief lines are `key: value` (the `CHATGPT-DRAW BRIEF` format of .claude/agents/chatgpt-draw.md): `prompt file`, `attach`
// (comma-separated files, or 0), `upload folder`, `out`, `worktree`, `stem`. A `kind: non-book` brief is not checked.
// Dependency-free Node (node:fs, node:crypto, node:path).
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const PROMPTS_MD = path.join(HERE, 'prompts.md');
const TEMPLATE_HEADING = '## Draw with ChatGPT';
const MAX_ATTACHMENTS = 6;
const MEDIUM_WORDS = ['watercolour', 'watercolor', 'pencil', 'paper texture', 'wash', 'washes', 'crayon', 'gouache'];
const MEDIUM_REGEX = new RegExp(`\\b(${MEDIUM_WORDS.join('|')})\\b`, 'gi');
const ALLOWED_PHRASE_REGEX = /almost no paper texture/gi;
const NON_BOOK ='non-book';
const CHATGPT_MODEL = 'chatgpt';
const SAVED_EVENT = 'saved';
const SHEET_NAME = /^refsheet-.+\.jpe?g$/i;
const COVER_PAGES =['cover', 'back-cover'];

const LFS_POINTER = /^version https:\/\/git-lfs[^\n]*\r?\n(?:[^\n]*\r?\n)*?oid sha256:([0-9a-f]{64})/;
// The sha256 of a file's real bytes; for a Git LFS pointer (an unsmudged checkout) the oid it names, which is that same hash.
const sha = file => {
  const bytes = fs.readFileSync(file);
  const pointer = bytes.length < 1024 ? LFS_POINTER.exec(bytes.toString('utf8')) : null;
  return pointer ? pointer[1] : crypto.createHash('sha256').update(bytes).digest('hex');
};
const listFiles = dir => (fs.existsSync(dir) ? fs.readdirSync(dir, { recursive: true, withFileTypes: true }) : [])
  .filter(e => e.isFile()).map(e => path.join(e.parentPath ?? e.path, e.name));

export function parseBrief(text) {
  const fields = {};
  for (const line of text.split(/\r?\n/)) {
    // Slice 614: `avoid-account:` and `avoid  account:` are the same key as `avoid account:`.
    const m = /^([A-Za-z][A-Za-z ]*?|avoid[_-]account):\s*(.*)$/i.exec(line.trim());
    if (m) fields[m[1].toLowerCase().replace(/[\s_-]+/g, ' ')] = m[2].trim();
  }
  return fields;
}

export function templateFirstSentence(rawPromptsText) {
  const promptsText = rawPromptsText.replace(/^﻿/, '').replace(/\r\n/g, '\n');
  const at = promptsText.indexOf(TEMPLATE_HEADING);
  const fence = promptsText.indexOf('```\n', promptsText.indexOf('Before writing the prompt, check', at));
  if (at < 0 || fence < 0) throw new Error('template not found in prompts.md');
  const body = promptsText.slice(fence + 4).trimStart();
  const end = body.search(/[.!?](\s|$)/);
  const sentence = end < 0 ? '' : body.slice(0, end + 1);
  if (!sentence) throw new Error('template sentence is empty in prompts.md');
  return sentence;
}

export function attachList(value) {
  if (!value || value === '0') return [];
  return value.split(',').map(s => s.trim()).filter(Boolean);
}

function resolveAttach(name, fields, root) {
  const bases = [fields['upload folder'], root, process.cwd()].filter(Boolean);
  if (path.isAbsolute(name)) return name;
  return bases.map(b => path.resolve(b, name)).find(p => fs.existsSync(p)) ?? path.resolve(bases[0], name);
}

function hashIndex(files) {
  const map = new Map();
  for (const f of files) map.set(sha(f), f);
  return map;
}

function parseLogRow(line) {
  try { return JSON.parse(line); } catch { return null; } // no-fallback: a torn log line is skipped, the other rows still decide
}

// The model of the page's newest saved row that names one. A row with an empty model (older logs) is unknown, not Gemini:
// it never hides an earlier row that says ChatGPT.
function latestSavedModel(logFile, page) {
  if (!fs.existsSync(logFile)) return null;
  const rows = fs.readFileSync(logFile, 'utf8').split(/\r?\n/).filter(Boolean).map(parseLogRow).filter(Boolean);
  const named = rows.filter(r => r.event === SAVED_EVENT && String(r.page) === page && r.model);
  return named.length ? named[named.length - 1].model : null;
}

function checkFirstAttach(first, ctx) {
  const hit = ctx.highRes.get(sha(first));
  if (!hit) return [`first attach ${path.basename(first)} is not a picture in content/dino/${ctx.stem}/high-res/ (Image 1 must be an accepted page of this book)`];
  const page = path.basename(hit, path.extname(hit));
  const model = latestSavedModel(ctx.logFile, page);
  if (model && model.toLowerCase() === CHATGPT_MODEL) return [`first attach is page ${page}, whose latest saved picture was drawn by ChatGPT (Image 1 must be a Gemini page)`];
  return [];
}

function checkForbiddenAttach(files, ctx) {
  const fails = [];
  for (const f of files) {
    const h = sha(f);
    if (ctx.covers.has(h)) fails.push(`attach ${path.basename(f)} is the book's cover or back cover (never attach a cover as a reference)`);
    else if (ctx.cands.has(h)) fails.push(`attach ${path.basename(f)} is a cand-*.jpg candidate from the out folder (never attach an earlier try)`);
  }
  return fails;
}

// Slice 610: the one attachment is a reference sheet made by reference-sheet.ps1 (refsheet-<page>.jpg, panels labelled 1, 2, 3 ...);
// the pictures on it were chosen by the caller, so the page/characters checks do not apply, but nothing else may be attached with it.
// The panels' sources are not in the brief, so the content cannot be re-checked; what a file can show is checked: the sheet sits in the
// out folder or the book's folder, is named for this brief's page, starts with a JPEG header, and the cover / cand-* hash guards still run.
const JPEG_HEADER = Buffer.from([0xff, 0xd8, 0xff]);
const isInside = (dir, file) => { const rel = path.relative(dir, file); return !rel.startsWith('..') && !path.isAbsolute(rel); };

function checkSheetFile(file, ctx) {
  const name = path.basename(file);
  const fails = [];
  const folders = [ctx.outDir, ctx.bookDir].filter(Boolean);
  if (!folders.some(d => isInside(d, file))) fails.push(`reference sheet ${name} must sit in the out folder or the book's folder, not ${path.dirname(file)}`);
  if (ctx.page && name.toLowerCase() !== `refsheet-${ctx.page}.jpg`.toLowerCase()) fails.push(`reference sheet ${name} is not this brief's sheet (refsheet-${ctx.page}.jpg)`);
  const bytes = fs.readFileSync(file);
  if (bytes.length === 0) fails.push(`reference sheet ${name} is empty`);
  else if (!bytes.subarray(0, 3).equals(JPEG_HEADER)) fails.push(`reference sheet ${name} is not a JPEG`);
  return fails;
}

function checkSheetAttach(names, resolved, ctx) {
  if (names.length !== 1) return [`a reference sheet is the only attachment (got ${names.length}: attach just ${names.find(n => SHEET_NAME.test(path.basename(n)))})`];
  return fs.existsSync(resolved[0]) ? checkSheetFile(resolved[0], ctx) : [];
}

function checkLaterAttach(files, ctx) {
  return files.filter(f => !ctx.characters.has(sha(f)))
    .map(f => `attach ${path.basename(f)} is not a file under content/dino/${ctx.stem}/characters/`);
}

// The template's own Image 1 line ("... almost no paper texture ...") names a medium word to deny it; that phrase is allowed.
function allowedPhrases(promptsText) {
  return [...promptsText.matchAll(ALLOWED_PHRASE_REGEX)].map(m => m[0]);
}

// Slice 610: `chat: same <url>` is a follow-up picture in the book's ChatGPT chat: no attachments are needed (the first message holds the references)
// and the prompt asks for another page "as in the pictures above", so the first-sentence and Image 1 checks do not apply; the medium-word check does.
// The address may sit inside a project or custom GPT: https://chatgpt.com/g/g-p-.../c/<id>.
const SAME_CHAT_URL = /^same\s+https:\/\/chatgpt\.com\/(?:[^\s?#]+\/)?c\/\S+$/i;
const isSameChat = fields => /^same\b/i.test(fields.chat || '');

function checkPrompt(prompt, template, allowed = [], sameChat = false) {
  const fails = [];
  if (!sameChat && !prompt.trimStart().startsWith(template)) fails.push(`prompt does not start with the template's first sentence: "${template}"`);
  const scanned = allowed.reduce((text, phrase) => text.split(phrase).join(' '), prompt);
  const words = [...new Set([...scanned.matchAll(MEDIUM_REGEX)].map(m => m[0].toLowerCase()))];
  if (words.length) fails.push(`prompt contains medium words: ${words.join(', ')}`);
  return fails;
}

// The page is what follows the stem in the owner ("ali-baba-back-cover" with stem "ali-baba" is "back-cover"); without a matching stem, the text after the last hyphen.
const pageFromOwner = (owner, stem) => (stem && owner.startsWith(`${stem}-`) ? owner.slice(stem.length + 1) : owner.replace(/^.*-/, ''));

function buildContext(fields, root, stem) {
  const book = path.join(root, 'content', 'dino', stem);
  const coverFiles = COVER_PAGES.flatMap(p => [path.join(book, `${p}.jpg`), path.join(book, 'high-res', `${p}.jpg`)]).filter(f => fs.existsSync(f));
  const outDir = fields.out ? path.dirname(path.resolve(root, fields.out)) : null;
  const cands = outDir ? listFiles(outDir).filter(f => /^cand-.*\.jpg$/i.test(path.basename(f))) : [];
  return {
    stem,
    outDir,
    bookDir: book,
    page: fields.page || pageFromOwner(fields.owner || '', stem),
    highRes: hashIndex(listFiles(path.join(book, 'high-res'))),
    covers: hashIndex(coverFiles),
    cands: hashIndex(cands),
    characters: hashIndex(listFiles(path.join(book, 'characters'))),
    logFile: path.join(root, 'content', 'dino', stem, 'picture-log.jsonl'),
  };
}

// Slice 614: no account name comes in from outside. The tool reads its accounts and their blocks itself (chatgpt-accounts.mjs);
// `avoid account` is never allowed, and `account:` only names the account a same chat was opened with (copied from that picture's SAVED line).
function checkAccountLines(fields) {
  const fails = [];
  if ('avoid account' in fields) fails.push('avoid account: is not allowed (the tool judges accounts by what happens, never by a name it is given)');
  if ('account' in fields && !isSameChat(fields)) fails.push('account: is only allowed with chat: same (the account of that chat\'s first SAVED line); never a caller-chosen account');
  return fails;
}

// Slice 614: nothing is written into the primary checkout (its .git is a folder; a worktree's .git is a file). Walks up from the first folder that exists.
export function isPrimaryCheckout(dir) {
  let at = path.resolve(dir);
  while (!fs.existsSync(at) && path.dirname(at) !== at) at = path.dirname(at);
  for (; ; at = path.dirname(at)) {
    const git = path.join(at, '.git');
    if (fs.existsSync(git)) return fs.statSync(git).isDirectory();
    if (path.dirname(at) === at) return false;
  }
}

// Only a run that logs something (a `log folder` or a `stem`) has a log target; a non-book run with neither is not refused for its worktree.
function checkLogTarget(fields, root) {
  if (!fields['log folder'] && !fields.stem) return [];
  // The logger runs from the brief's worktree, so a relative `log folder` resolves against it (the path picture-log.ps1 really writes to).
  const target = fields['log folder'] ? path.resolve(root, fields['log folder']) : root;
  return isPrimaryCheckout(target) ? [`picture-log rows would go into the primary checkout (${target}): use a worktree, or give a log folder: outside it (nothing is written to the primary)`] : [];
}

export function checkBrief(briefText, promptsText = fs.readFileSync(PROMPTS_MD, 'utf8')) {
  const fields = parseBrief(briefText);
  const root = path.resolve(fields.worktree || process.cwd());
  const early = [...checkAccountLines(fields), ...checkLogTarget(fields, root)];
  if (fields.kind === NON_BOOK) return { skipped: !early.length, fails: early };
  const stem = fields.stem || (fields.owner || '').replace(/-[^-]+$/, '');
  const names = attachList(fields.attach);
  const fails = [...early];
  if (names.length > MAX_ATTACHMENTS) fails.push(`${names.length} attachments, at most ${MAX_ATTACHMENTS}`);
  const resolved = names.map(n => resolveAttach(n, fields, root));
  resolved.filter(f => !fs.existsSync(f)).forEach(f => fails.push(`attach file not found: ${f}`));
  const ctx = buildContext(fields, root, stem);
  const sameChat = isSameChat(fields);
  if (sameChat && !SAME_CHAT_URL.test(fields.chat)) fails.push('chat: same needs the chat address (chat: same https://chatgpt.com/c/<id>)');
  if (sameChat && names.length)fails.push('chat: same attaches nothing (the book chat already holds the references)');
  // With no refsheet-*.jpg the brief is the older line-up form (allowed up to MAX_ATTACHMENTS): attach 1 must be an accepted Gemini page
  // of this book and every later attach a file under characters/, so two loose files (line-up + place sheet) with no page first still fail.
  const sheet = names.some(n => SHEET_NAME.test(path.basename(n)));
  const files = resolved.filter(f => fs.existsSync(f));
  if (sheet) fails.push(...checkSheetAttach(names, resolved, ctx));
  else if (!names.length && !sameChat) fails.push('no attach file: Image 1 must be an accepted Gemini page of this book');
  else if (names.length && fs.existsSync(resolved[0])) fails.push(...checkFirstAttach(resolved[0], ctx));
  fails.push(...checkForbiddenAttach(files, ctx));
  if (!sheet) fails.push(...checkLaterAttach(resolved.slice(1).filter(f => fs.existsSync(f)), ctx));
  const promptFile = path.resolve(root, fields['prompt file'] || '');
  if (!fields['prompt file'] || !fs.existsSync(promptFile)) fails.push(`prompt file not found: ${fields['prompt file'] || '(none)'}`);
  else fails.push(...checkPrompt(fs.readFileSync(promptFile, 'utf8'), templateFirstSentence(promptsText), allowedPhrases(promptsText), sameChat));
  return { skipped: false, fails };
}

function main(args) {
  if (!args[0] || !fs.existsSync(args[0])) {
    console.log('FAIL brief file not found');
    process.exit(1);
  }
  let result;
  try {
    result = checkBrief(fs.readFileSync(args[0], 'utf8'));
  } catch (err) {
    console.log(`FAIL internal error: ${err.message}`);
    process.exit(1);
  }
  const { skipped, fails } = result;
  if (skipped) console.log('OK (non-book brief, not checked)');
  else if (!fails.length) console.log('OK');
  else fails.forEach(f => console.log(`FAIL ${f}`));
  process.exit(fails.length ? 1 : 0);
}

const isEntryScript = process.argv[1] && fileURLToPath(import.meta.url) === path.resolve(process.argv[1]);
if (isEntryScript) main(process.argv.slice(2));
