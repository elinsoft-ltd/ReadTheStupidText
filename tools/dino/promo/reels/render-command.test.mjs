// Slice 671 C4: the render command must keep the software-capture flag (host-GPU capture blinks).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const files = ['README.md', '../../../../.claude/skills/dino-reel/SKILL.md'];

for (const f of files) {
  test(`${f} render command carries --no-browser-gpu`, () => {
    const text = readFileSync(new URL(f, import.meta.url), 'utf8');
    const lines = text.split('\n').filter((l) => /render\b.*-o <pack>\/video\.mp4/.test(l));
    assert.ok(lines.length > 0, 'no render command line found');
    for (const l of lines) assert.match(l, /--no-browser-gpu/);
  });
}
