// Slice 610: reference-sheet.ps1 run for real (pwsh) on this repo's own Ali Baba reference pictures.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SCRIPT = path.join(HERE, 'reference-sheet.ps1');
const CHARS = path.join(HERE, '..', '..', '..', 'content', 'dino', 'ali-baba', 'characters');
const SAMPLES = ['sheet-kamal.jpg', 'sheet-cassim-captain.jpg', 'place-yard.jpg', 'lineup.jpg', 'place-street.jpg'].map(f => path.join(CHARS, f));
const probe = spawnSync('pwsh', ['-NoProfile', '-Command', 'Add-Type -AssemblyName System.Drawing; [System.Drawing.Bitmap]::new(1,1) | Out-Null'], { encoding: 'utf8' });
const skip = (probe.status !== 0 && 'pwsh or System.Drawing not available') || (!SAMPLES.every(f => fs.existsSync(f)) && 'sample pictures missing');

const run = (...args) => spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, ...args], { encoding: 'utf8' });

// Image size, and how many dark pixels sit in the strip above the first panel (the number label), read with System.Drawing.
function inspect(file) {
  const cmd = `Add-Type -AssemblyName System.Drawing; $b = [System.Drawing.Bitmap]::FromFile('${file}'); $dark = 0; for ($x = 0; $x -lt 120; $x++) { for ($y = 12; $y -lt 56; $y++) { if ($b.GetPixel($x, $y).R -lt 100) { $dark++ } } }; "$($b.Width) $($b.Height) $dark"; $b.Dispose()`;
  const out = spawnSync('pwsh', ['-NoProfile', '-Command', cmd], { encoding: 'utf8' });
  assert.equal(out.status, 0, out.stderr);
  const [width, height, dark] = out.stdout.trim().split(' ').map(Number);
  return { width, height, dark };
}

test('five pictures become one jpeg of at most 2048 px, a number written above panel 1, and the path is the last line', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'refsheet-'));
  const out = path.join(folder, 'sheet.jpg');
  const r = run(out, ...SAMPLES);
  assert.equal(r.status, 0, r.stderr + r.stdout);
  assert.equal(r.stdout.trim().split(/\r?\n/).pop(), out);
  assert.deepEqual([...fs.readFileSync(out).subarray(0, 3)], [0xff, 0xd8, 0xff]);
  const { width, height, dark } = inspect(out);
  assert.ok(Math.max(width, height) <= 2048, `${width}x${height}`);
  assert.ok(Math.min(width, height) > 600, `${width}x${height} is too small to see a face`);
  assert.ok(dark > 20, `no number found above panel 1 (${dark} dark pixels)`);
  fs.rmSync(folder, { recursive: true, force: true });
});

test('one picture gives a one-panel sheet', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'refsheet-'));
  const out = path.join(folder, 'one.jpg');
  const r = run(out, SAMPLES[0]);
  assert.equal(r.status, 0, r.stderr + r.stdout);
  assert.ok(fs.existsSync(out));
  fs.rmSync(folder, { recursive: true, force: true });
});

test('a missing picture fails and writes nothing', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'refsheet-'));
  const out = path.join(folder, 'bad.jpg');
  const r = run(out, SAMPLES[0], path.join(folder, 'nope.jpg'));
  assert.notEqual(r.status, 0);
  assert.match(r.stderr + r.stdout, /Missing picture/);
  assert.equal(fs.existsSync(out), false);
  fs.rmSync(folder, { recursive: true, force: true });
});

test('ten pictures are refused', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'refsheet-'));
  const out = path.join(folder, 'many.jpg');
  const r = run(out, ...Array(10).fill(SAMPLES[0]));
  assert.notEqual(r.status, 0);
  assert.equal(fs.existsSync(out), false);
  fs.rmSync(folder, { recursive: true, force: true });
});

test('a missing output folder fails with a clear message', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'refsheet-'));
  const r = run(path.join(folder, 'no-such-folder', 'x.jpg'), SAMPLES[0]);
  assert.notEqual(r.status, 0);
  assert.match(r.stderr + r.stdout, /Output folder not found/);
  fs.rmSync(folder, { recursive: true, force: true });
});

test('more than 6 pictures fail (prompts.md: at most 6 panels)', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'refsheet-'));
  const out = path.join(folder, 'seven.jpg');
  const r = run(out, ...SAMPLES, SAMPLES[0], SAMPLES[1]);
  assert.notEqual(r.status, 0);
  assert.match(r.stderr + r.stdout, /Give 1 to 6 pictures/);
  assert.equal(fs.existsSync(out), false);
  fs.rmSync(folder, { recursive: true, force: true });
});
