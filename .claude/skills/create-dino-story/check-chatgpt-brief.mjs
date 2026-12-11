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
const COVER_PAGES = ['cover', 'back-cover'];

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
    const m = /^([A-Za-z][A-Za-z ]*?):\s*(.*)$/.exec(line.trim());
    if (m) fields[m[1].toLowerCase()] = m[2].trim();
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

function buildContext(fields, root, stem) {
  const book = path.join(root, 'content', 'dino', stem);
  const coverFiles = COVER_PAGES.flatMap(p => [path.join(book, `${p}.jpg`), path.join(book, 'high-res', `${p}.jpg`)]).filter(f => fs.existsSync(f));
  const outDir = fields.out ? path.dirname(path.resolve(root, fields.out)) : null;
  const cands = outDir ? listFiles(outDir).filter(f => /^cand-.*\.jpg$/i.test(path.basename(f))) : [];
  return {
    stem,
    highRes: hashIndex(listFiles(path.join(book, 'high-res'))),
    covers: hashIndex(coverFiles),
    cands: hashIndex(cands),
    characters: hashIndex(listFiles(path.join(book, 'characters'))),
    logFile: path.join(root, 'docs', 'books', stem, 'picture-log.jsonl'),
  };
}

export function checkBrief(briefText, promptsText = fs.readFileSync(PROMPTS_MD, 'utf8')) {
  const fields = parseBrief(briefText);
  if (fields.kind === NON_BOOK) return { skipped: true, fails: [] };
  const root = path.resolve(fields.worktree || process.cwd());
  const stem = fields.stem || (fields.owner || '').replace(/-[^-]+$/, '');
  const names = attachList(fields.attach);
  const fails = [];
  if (names.length > MAX_ATTACHMENTS) fails.push(`${names.length} attachments, at most ${MAX_ATTACHMENTS}`);
  const resolved = names.map(n => resolveAttach(n, fields, root));
  resolved.filter(f => !fs.existsSync(f)).forEach(f => fails.push(`attach file not found: ${f}`));
  const ctx = buildContext(fields, root, stem);
  const sameChat = isSameChat(fields);
  if (sameChat && !SAME_CHAT_URL.test(fields.chat)) fails.push('chat: same needs the chat address (chat: same https://chatgpt.com/c/<id>)');
  if (sameChat && !(fields.account || '').trim()) fails.push('chat: same needs an account line: the account the first picture of the chat was drawn with');
  if (sameChat && names.length)fails.push('chat: same attaches nothing (the book chat already holds the references)');
  if (!names.length && !sameChat) fails.push('no attach file: Image 1 must be an accepted Gemini page of this book');
  else if (names.length && fs.existsSync(resolved[0])) fails.push(...checkFirstAttach(resolved[0], ctx));
  const files = resolved.filter(f => fs.existsSync(f));
  fails.push(...checkForbiddenAttach(files, ctx), ...checkLaterAttach(resolved.slice(1).filter(f => fs.existsSync(f)), ctx));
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
