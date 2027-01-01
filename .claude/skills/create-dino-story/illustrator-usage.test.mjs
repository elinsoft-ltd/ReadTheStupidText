// Run: node --test ".claude/skills/create-dino-story/*.test.mjs"
import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { isGrabResult, isSendResult, roleOf } from './illustrator-usage.mjs';

const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), 'illustrator-usage.mjs');

test('a grab result is the blob list __grab returns', () => {
  assert.equal(isGrabResult('image/jpeg 2654604'), true);
  assert.equal(isGrabResult('image/png 10,image/jpeg 20'), true);
  assert.equal(isGrabResult('no blob'), false);
  assert.equal(isGrabResult('no such picture: 0 on the page'), false);
  assert.equal(isGrabResult('1792x2400'), false);
  assert.equal(isGrabResult('ready'), false);
});

test('only a real send counts as the first send', () => {
  assert.equal(isSendResult('ok: create-image, 3:4, 1 attachment, prompt 81 chars, sent'), true);
  assert.equal(isSendResult('SENT'), true);
  assert.equal(isSendResult('dry-run ok: create-image, 3:4, 0 attachment, prompt 31 chars, not sent'), false);
  assert.equal(isSendResult('SENT WITHOUT TEXT: the sent message shows ""'), false);
  assert.equal(isSendResult('REFUSED: no prompt box'), false);
  assert.equal(isSendResult('MISSING: Aspect ratio 3:4'), false);
  assert.equal(isSendResult('UNCONFIRMED: no new message within 30 s'), false);
});

function transcript(steps) {
  const lines = [];
  let t = Date.parse('2026-11-13T10:00:00Z');
  steps.forEach(([script, result], i) => {
    const id = `tu${i}`;
    t += 10000;
    lines.push({ type: 'assistant', timestamp: new Date(t).toISOString(), message: { id: `m${i}`, usage: { input_tokens: 1, cache_read_input_tokens: 100 },
      content: [{ type: 'tool_use', id, name: 'mcp__claude-in-chrome__javascript_tool', input: { text: script } }] } });
    t += 10000;
    lines.push({ type: 'user', timestamp: new Date(t).toISOString(), message: { content: [{ type: 'tool_result', tool_use_id: id,
      content: [{ type: 'text', text: result }, { type: 'text', text: '\n\nTab Context:\n- Executed on tabId: 1' }] }] } });
  });
  return lines.map(l => JSON.stringify(l)).join('\n');
}

const madeFolders = [];   // Slice 798: every folder this file makes, removed by the `after` hook below
const usageFolder = () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'usage-'));
  madeFolders.push(dir);
  return dir;
};
after(() => { for (const dir of madeFolders) fs.rmSync(dir, { recursive: true, force: true, maxRetries: 5 }); });

function measure(steps) {
  const file = path.join(usageFolder(), 'run.jsonl');
  fs.writeFileSync(file, transcript(steps));
  return execFileSync(process.execPath, [SCRIPT, file], { encoding: 'utf8' });
}

test('counts saved pictures and the first send from results, not from script text', () => {
  const injected = '// `await window.__grab(1)`\nconst re = /["\'*_`]/g; window.__grab = async () => 1; window.__sendChecked = async () => 1; window.__setupPicture(p, 1); "ready"';
  const out = measure([
    [injected, 'ready'],
    ['await window.__setupPicture(p, 1, {dryRun:true})', 'dry-run ok: create-image, 3:4, 1 attachment, prompt 5 chars, not sent'],
    ['await window.__setupPicture(p, 1)', 'ok: create-image, 3:4, 1 attachment, prompt 5 chars, sent'],
    ['await window.__grab(1)', 'image/jpeg 2654604'],
    ['await window.__grab(1, {clipboard:true})', 'image/jpeg 2654604'],
    ['window.__clipResult', '1792x2400'],
    ['await window.__grab(1)', 'no blob'],
  ]);
  assert.match(out, /pictures saved 1\b/); // the clipboard retry grabbed the same bytes: one picture (Slice 516 item 6)
  assert.match(out, /set-up before the first picture: \d+ s, 2 turns/);
});

test('distinct byte sizes are distinct pictures, and SAVED lines count instead of grabs when present (Slice 516 item 6)', () => {
  const grabs = measure([['await window.__grab(1)', 'image/jpeg 100'], ['await window.__grab(1)', 'image/jpeg 100'], ['await window.__grab(1)', 'image/jpeg 200']]);
  assert.match(grabs, /pictures saved 2\b/);
  const draw = modelRun('claude-haiku', 'GEMINI-DRAW BRIEF\nowner: demo-3', 1, ['image/jpeg 100', 'image/jpeg 200', 'SAVED C:/w/cand-3.jpg 1792x2400 200 | small x']);
  const out = execFileSync(process.execPath, [SCRIPT, draw], { encoding: 'utf8' });
  assert.match(out, /pictures saved by gemini-draw 1\b/); // two grabs, one SAVED line: one picture
});

test('retries of one page (same SAVED path, different bytes) are separate pictures; loose SAVED text is not a save (review #2, #3)', () => {
  const draw = modelRun('claude-haiku', 'GEMINI-DRAW BRIEF\nowner: demo-3', 1, [
    'SAVED C:/w/cand-3.jpg 1792x2400 200 bytes | small a', 'SAVED C:/w/cand-3.jpg 1792x2400 300 bytes | small a',
    'SAVED C:/w/cand-3.jpg 1792x2400 300 bytes | small a', 'SAVED notes about the picture log', 'SAVED C:/w/x.jpg']);
  const out = execFileSync(process.execPath, [SCRIPT, draw], { encoding: 'utf8' });
  assert.match(out, /pictures saved by gemini-draw 2\b/);
});

test('the chatgpt-draw brief marker is a draw run, and the after-save.ps1 SAVED shape counts one picture per distinct byte size (Slice 694 part E)', () => {
  assert.equal(roleOf('CHATGPT-DRAW BRIEF\nowner: demo-3'), 'draw');
  const draw = modelRun('claude-haiku', 'CHATGPT-DRAW BRIEF\nowner: demo-3', 1, [
    'SAVED C:/w/cand-3.jpg 900x1200 200 bytes | small C:/w/cand-3.small.jpg | line70 C:/w/o.png',
    'SAVED C:/w/cand-3.jpg 900x1200 300 bytes | small C:/w/cand-3.small.jpg | line70 C:/w/o.png',
    'SAVED C:/w/staging/cand-3.jpg 4000 | png x | account a | chat u']);
  const out = execFileSync(process.execPath, [SCRIPT, draw], { encoding: 'utf8' });
  assert.match(out, /pictures saved by gemini-draw 2\b/); // the staging line (no WxH) is not counted
});

test('a run with no brief marker defaults to the illustrator role', () => {
  const file = modelRun('claude-sonnet', 'Draw page 3', 1, ['image/jpeg 100']);
  const out = execFileSync(process.execPath, [SCRIPT, file], { encoding: 'utf8' });
  assert.doesNotMatch(out, /gemini-draw/);
});

// Slice 499: the cost per picture adds up the illustrator and every gemini-draw run it started, by model.
function modelRun(model, brief, turns, grabResults = []) {
  const lines = [{ type: 'user', timestamp: '2026-12-05T10:00:00Z', message: { content: brief } }];
  for (let i = 0; i < turns; i++) {
    lines.push({ type: 'assistant', timestamp: '2026-12-05T10:00:10Z', message: { id: `${model}-${i}`, model, usage: { input_tokens: 1, cache_read_input_tokens: 99, output_tokens: 10 }, content: [] } });
  }
  grabResults.forEach((text, i) => {
    lines.push({ type: 'assistant', timestamp: '2026-12-05T10:00:20Z', message: { id: `${model}-g${i}`, model, usage: { input_tokens: 1, output_tokens: 0 }, content: [{ type: 'tool_use', id: `g${i}`, name: 'mcp__claude-in-chrome__javascript_tool', input: {} }] } });
    lines.push({ type: 'user', timestamp: '2026-12-05T10:00:21Z', message: { content: [{ type: 'tool_result', tool_use_id: `g${i}`, content: [{ type: 'text', text }] }] } });
  });
  const file = path.join(usageFolder(), `${model}.jsonl`);
  fs.writeFileSync(file, lines.map(l => JSON.stringify(l)).join('\n'));
  return file;
}

test('a draw run is told apart by its brief marker, and the cost is added up by model', () => {
  assert.equal(roleOf('GEMINI-DRAW BRIEF\nprompt file: p.txt'), 'draw');
  assert.equal(roleOf([{ type: 'text', text: 'Draw pages 1-5 of the book' }]), 'illustrator');
  const illustrator = modelRun('claude-sonnet', 'Draw page 3', 4);
  const draw = modelRun('claude-haiku', 'GEMINI-DRAW BRIEF\nowner: demo-3', 2, ['image/jpeg 2654604']);
  const out = execFileSync(process.execPath, [SCRIPT, illustrator, draw], { encoding: 'utf8' });
  assert.match(out, /all runs together: 2 runs \(1 gemini-draw\), pictures saved by gemini-draw 1/);
  assert.match(out, /claude-sonnet: 1 runs, 4 turns, 440 tokens, 440 tokens and 4\.0 turns per picture/);
  assert.match(out, /claude-haiku: 1 runs, 3 turns, \d+ tokens, \d+ tokens and 3\.0 turns per picture/);
});

test('a draw run whose first user entry is a tool result or reminder is still a draw run', () => {
  const file = modelRun('claude-haiku', 'GEMINI-DRAW BRIEF\nowner: demo-4', 2, ['image/jpeg 2654604']);
  const lines = fs.readFileSync(file, 'utf8').split('\n');
  const reminder = JSON.stringify({ type: 'user', timestamp: '2026-12-05T09:59:00Z', message: { content: [{ type: 'tool_result', tool_use_id: 'x', content: [{ type: 'text', text: 'meta' }] }] } });
  fs.writeFileSync(file, [reminder, ...lines].join('\n'));
  const out = execFileSync(process.execPath, [SCRIPT, file], { encoding: 'utf8' });
  assert.match(out, /1 gemini-draw/);
});

test('a run with only a dry run and an injected script saves no picture', () => {
  const out = measure([
    ['window.__grab = async () => 1; await window.__grab(1)', 'ready'],
    ['await window.__setupPicture(p, 0, {dryRun:true})', 'dry-run ok: x'],
  ]);
  assert.match(out, /pictures saved 0\b/);
  assert.match(out, /set-up before the first picture: \d+ s, 0 turns/);
});
