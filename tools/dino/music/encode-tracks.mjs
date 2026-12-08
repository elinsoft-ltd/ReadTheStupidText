// Slice 483 item 2: encode every downloaded track to AAC .m4a at one loudness, with a fade in and a fade out.
// Usage: node encode-tracks.mjs <srcDir> <outDir> [--picks] [--missing]     (--picks: only the owner's picks; --missing: skip outputs that are already whole; ffmpeg and ffprobe on PATH, or $FFMPEG / $FFPROBE)
import { mkdirSync, existsSync, statSync, rmSync, renameSync } from 'node:fs';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import { selectedTracks, SAMPLE_RATE, BITRATE, TARGET_LUFS, FADE_SECONDS, trackFileName, isEntryPoint } from './music-lib.mjs';

// loudnorm (EBU R128, single pass, to one integrated loudness), resampled back from its 192 kHz, then the two fades.
export function filterChain(seconds) {
  const fadeOutStart = Math.max(0, seconds - FADE_SECONDS).toFixed(3);
  return `loudnorm=I=${TARGET_LUFS}:TP=-2:LRA=11,aresample=${SAMPLE_RATE},afade=t=in:st=0:d=${FADE_SECONDS},afade=t=out:st=${fadeOutStart}:d=${FADE_SECONDS}`;
}

export function encodeArgs(src, dest, seconds) {
  return ['-hide_banner', '-loglevel', 'error', '-y', '-i', src, '-vn', '-af', filterChain(seconds),
    '-c:a', 'aac', '-b:a', BITRATE, '-ac', '2', '-movflags', '+faststart', dest];
}

export function probeSeconds(ffprobe, path) {
  const r = spawnSync(ffprobe, ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', path], { encoding: 'utf8' });
  if (r.error) throw new Error(`ffprobe not found or not runnable (${r.error.code}): install ffmpeg or set $FFPROBE`);
  const seconds = parseFloat(r.stdout);
  if (!(seconds > 0)) throw new Error(`cannot read the length of ${path}`);
  return seconds;
}

// --missing: an output counts as encoded only when it exists, is not empty and ffprobe reads a length from it
// (a truncated file left by an interrupted run is encoded again).
export function isEncoded(dest, readSeconds) {
  if (!existsSync(dest) || statSync(dest).size === 0) return false;
  try { return readSeconds(dest) > 0; } catch { return false; } // no-fallback: an unreadable file just means "encode it again"
}

// --missing encodes again when the output is not whole, or when the source is newer than the output (a re-downloaded source).
export function needsEncode(src, dest, readSeconds) {
  return !isEncoded(dest, readSeconds) || statSync(src).mtimeMs > statSync(dest).mtimeMs;
}

// The temp name keeps the .m4a extension, which ffmpeg uses to pick the container.
export function tempName(dest) {
  return dest.replace(/\.m4a$/, '.tmp.m4a');
}

export function main(argv) {
  const [srcDir, outDir] = argv;
  if (!srcDir || !outDir) throw new Error('usage: encode-tracks.mjs <srcDir> <outDir>');
  const ffmpeg = process.env.FFMPEG || 'ffmpeg';
  const ffprobe = process.env.FFPROBE || 'ffprobe';
  mkdirSync(outDir, { recursive: true });
  for (const t of selectedTracks(argv)) {
    const src = join(srcDir, `${t.id}.src`);
    const dest = join(outDir, trackFileName(t));
    if (argv.includes('--missing') && !needsEncode(src, dest, (p) => probeSeconds(ffprobe, p))) continue; // --missing: a second round encodes only the new or changed tracks
    const tmp = tempName(dest); // encode beside the output and rename on success, so a failed run keeps the previous good file
    const r = spawnSync(ffmpeg, encodeArgs(src, tmp, probeSeconds(ffprobe, src)), { encoding: 'utf8' });
    if (r.error) throw new Error(`ffmpeg not found or not runnable (${r.error.code}): install ffmpeg or set $FFMPEG`);
    if (r.status !== 0) { rmSync(tmp, { force: true }); throw new Error(`ffmpeg failed for ${t.id}: ${r.stderr}`); }
    renameSync(tmp, dest);
    console.log(`encoded ${t.id} (${probeSeconds(ffprobe, dest).toFixed(1)} s)`);
  }
}

if (isEntryPoint(import.meta.url)) main(process.argv.slice(2));
