// Slice 699 part A1: `.github/scripts/test-map.mjs` is a copy of the owner's `skills/test-map/test-map.mjs` (ClaudeSkills Slice 559).
// ClaudeSkills is a private repo and no workflow here checks out another repo, so CI runs this copy. On a machine that has the original
// (`~/.claude/skills/test-map/`, then `D:\ClaudeSkills\skills\test-map\`) the copy must be the same text; in CI neither exists and the test skips.
// Line endings are ignored: a Windows checkout turns LF into CRLF in one of the two files.
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { homedir } from 'node:os';
import path from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const COPY = path.join(path.dirname(fileURLToPath(import.meta.url)), 'test-map.mjs');
const ORIGINALS = [path.join(homedir(), '.claude', 'skills', 'test-map', 'test-map.mjs'), 'D:\\ClaudeSkills\\skills\\test-map\\test-map.mjs'];

const text = (file) => readFileSync(file, 'utf8').replace(/\r\n/g, '\n');

test('the copy of test-map.mjs is the same as the owner\'s original', (t) => {
  const original = ORIGINALS.find(existsSync);
  if (!original) return t.skip('the original test-map.mjs is not found (ClaudeSkills is not installed here); run this where it is');
  assert.equal(text(COPY), text(original), `${COPY} differs from ${original}: copy the original over it (ClaudeSkills is the source)`);
});
