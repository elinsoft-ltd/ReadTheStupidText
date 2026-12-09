// Slice 535: chatgpt-png-to-jpg.ps1 run for real (pwsh) on a generated PNG.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SCRIPT = path.join(HERE, 'chatgpt-png-to-jpg.ps1');
const probe = spawnSync('pwsh', ['-NoProfile', '-Command', 'Add-Type -AssemblyName System.Drawing; [System.Drawing.Bitmap]::new(1,1) | Out-Null'], { encoding: 'utf8' });
const skip = probe.status !== 0 && 'pwsh or System.Drawing not available';

function makePng(file) {
  const make = `Add-Type -AssemblyName System.Drawing; $b = [System.Drawing.Bitmap]::new(30, 40); $b.Save('${file}', [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose()`;
  assert.equal(spawnSync('pwsh', ['-NoProfile', '-Command', make], { encoding: 'utf8' }).status, 0);
}

test('a png becomes a jpg beside it, the original moves to chatgpt-png/, and the jpg path is the last line', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'png2jpg-'));
  const png = path.join(folder, 'cand-5.png');
  makePng(png);
  const run = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, png], { encoding: 'utf8' });
  assert.equal(run.status, 0, run.stderr + run.stdout);
  const jpg = path.join(folder, 'cand-5.jpg');
  assert.equal(run.stdout.trim().split(/\r?\n/).pop(), jpg);
  const head = fs.readFileSync(jpg).subarray(0, 3);
  assert.deepEqual([...head], [0xff, 0xd8, 0xff]);
  assert.deepEqual(fs.readdirSync(path.join(folder, 'chatgpt-png')).filter(f => /^cand-5-\d{8}-\d{9}\.png$/.test(f)).length, 1);
  assert.ok(!fs.existsSync(png));
});

test('a redo never overwrites the earlier original: each run keeps its own timestamped png (finding 4)', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'png2jpg-'));
  const png = path.join(folder, 'cand-5.png');
  for (let round = 0; round < 2; round++) {
    makePng(png);
    const run = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, png], { encoding: 'utf8' });
    assert.equal(run.status, 0, run.stderr + run.stdout);
  }
  assert.equal(fs.readdirSync(path.join(folder, 'chatgpt-png')).length, 2);
});

test('a broken picture fails and leaves the download and any existing jpg alone (finding 6)', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'png2jpg-'));
  const png = path.join(folder, 'cand-5.png');
  const jpg = path.join(folder, 'cand-5.jpg');
  fs.writeFileSync(png, 'not a picture');
  fs.writeFileSync(jpg, 'OLD');
  const run = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, png], { encoding: 'utf8' });
  assert.notEqual(run.status, 0);
  assert.ok(fs.existsSync(png));
  assert.equal(fs.readFileSync(jpg, 'utf8'), 'OLD');
  assert.deepEqual(fs.readdirSync(folder).filter(f => f.includes('.new-')), []);
});

test('the take step finds a ChatGPT download (chatgpt-*) only with -Model ChatGPT (finding 1)', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'take-'));
  const downloads = path.join(folder, 'downloads');
  fs.mkdirSync(downloads);
  makePng(path.join(downloads, 'chatgpt-123.png'));
  const take = (...extra) => spawnSync('pwsh', ['-NoProfile', '-File', path.join(HERE, 'gemini-take-download.ps1'), path.join(folder, 'cand-5.jpg'), '-WaitSeconds', '2', '-Untouched', '-DownloadsFolder', downloads, '-BackupFolder', path.join(folder, 'previous'), ...extra], { encoding: 'utf8' });
  const gemini = take();
  assert.notEqual(gemini.status, 0);
  assert.ok(fs.existsSync(path.join(downloads, 'chatgpt-123.png')));
  const chatgpt = take('-Model', 'ChatGPT');
  assert.equal(chatgpt.status, 0, chatgpt.stderr + chatgpt.stdout);
  assert.ok(fs.existsSync(path.join(folder, 'cand-5.png')));
});

test('a transparent png becomes a white jpg, never black (finding 8)', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'png2jpg-'));
  const png = path.join(folder, 'cand-5.png');
  makePng(png);   // a new 32-bit bitmap is fully transparent
  const run = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, png], { encoding: 'utf8' });
  assert.equal(run.status, 0, run.stderr + run.stdout);
  const jpg = path.join(folder, 'cand-5.jpg');
  const read = `Add-Type -AssemblyName System.Drawing; $b = [System.Drawing.Bitmap]::new('${jpg}'); $c = $b.GetPixel(10, 10); $b.Dispose(); "$($c.R),$($c.G),$($c.B)"`;
  const pixel = spawnSync('pwsh', ['-NoProfile', '-Command', read], { encoding: 'utf8' }).stdout.trim().split(',').map(Number);
  assert.ok(pixel.every(v => v >= 250), `pixel was ${pixel}`);
});

test('a file that is not a png is refused and left alone', { skip }, () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'png2jpg-'));
  const jpg = path.join(folder, 'a.jpg');
  fs.writeFileSync(jpg, 'x');
  const run = spawnSync('pwsh', ['-NoProfile', '-File', SCRIPT, jpg], { encoding: 'utf8' });
  assert.notEqual(run.status, 0);
  assert.ok(fs.existsSync(jpg));
});
