// Slice 671 part C review: every scene clip in assets/video/ is cut again from the SAVED recordings (../recordings/, Decision 28), never from a new run.
//   node build-clips.mjs [id ...]      all clips in clips.json, or the named ones
// A recording is turned once into a constant 30 fps copy (raw/<id>.cfr.mp4, git-ignored): the recorder writes a frame only where the screen changed,
// so a held page is one frame and must be repeated, not stretched. Segments are cut from that copy by frame number, speed 1, joined by hard cuts
// (the reel covers each join with a transition), the last frame of a segment held for `hold` seconds, and the Debug countdown chip painted over.
// The shelf is stitched from the real frames of its scroll (stitch-scroll.mjs).
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const RECORDINGS = join(HERE, '..', 'recordings');
export const FPS = 30;
const ENCODE = ['-c:v', 'libx264', '-crf', '16', '-pix_fmt', 'yuv420p', '-an'];

export const loadClips = () => JSON.parse(readFileSync(join(HERE, 'clips.json'), 'utf8'));
const frames = (seconds) => Math.round(seconds * FPS);

// Pure: the frames a segment gives: its cut plus its hold.
export function segmentFrames(seg) {
  return frames(seg.to) - frames(seg.from) + frames(seg.hold ?? 0);
}

// Pure: the frames of a whole clip; it must match the scene's length.
export const clipFrames = (clip) => (clip.segments ?? []).reduce((sum, s) => sum + segmentFrames(s), 0);

// Pure: one segment's filter chain on input `n`: cut by frame number, hold the last frame, paint the cover box.
export function segmentFilter(seg, n, label, cover) {
  const parts = [`[${n}:v]trim=start_frame=${frames(seg.from)}:end_frame=${frames(seg.to)}`, 'setpts=PTS-STARTPTS', 'scale=1080:1920'];
  if (seg.hold) parts.push(`tpad=stop_mode=clone:stop=${frames(seg.hold)}`);
  if (seg.cover) {
    // `cover: true` uses the file's default box (the countdown chip); an object is that segment's own box (the Jack player's "no sound" label).
    const box = typeof seg.cover === 'object' ? seg.cover : cover;
    parts.push(`drawbox=x=${box.x}:y=${box.y}:w=${box.w}:h=${box.h}:color=${box.color}:t=fill`);
  }
  return `${parts.join(',')}[${label}]`;
}

// Pure: the whole filter graph for a clip's segments (inputs are its recordings' constant-rate copies, in order).
export function clipFilter(clip, cover) {
  const parts = clip.segments.map((seg, i) => segmentFilter(seg, i, `s${i}`, cover));
  const labels = clip.segments.map((_, i) => `[s${i}]`).join('');
  return `${parts.join(';')};${labels}concat=n=${clip.segments.length}:v=1:a=0,fps=${FPS}[out]`;
}

function run(cmd, args) {
  const r = spawnSync(cmd, args, { encoding: 'utf8', maxBuffer: 1 << 26 });
  if (r.status !== 0) throw new Error(`${cmd} failed: ${r.stderr || r.error}`);
}

// Pure: a recording of one page that never changes has no length at all (one frame, no duration): it is a still picture, not a video.
export const isStill = (durationText) => !Number.isFinite(Number(durationText)) || Number(durationText) < 0.1;

function probeDuration(file) {
  const r = spawnSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file], { encoding: 'utf8' });
  return r.stdout.trim();
}

// Pure: a cached constant-rate copy is reused only when it is not older than the recording it was made from (a replaced recording is newer).
export const cacheIsFresh = (cacheMtimeMs, recordingMtimeMs) => Number.isFinite(cacheMtimeMs) && Number.isFinite(recordingMtimeMs) && cacheMtimeMs >= recordingMtimeMs;

function constantRate(id) {
  const out = join(HERE, 'raw', `${id}.cfr.mp4`);
  const file = join(RECORDINGS, `${id}.mp4`);
  mkdirSync(dirname(out), { recursive: true });
  if (existsSync(out) && cacheIsFresh(statSync(out).mtimeMs, statSync(file).mtimeMs)) return out;
  if (isStill(probeDuration(file))) {
    const png = join(HERE, 'raw', `${id}.png`);
    run('ffmpeg', ['-hide_banner', '-v', 'error', '-y', '-i', file, '-frames:v', '1', png]);
    run('ffmpeg', ['-hide_banner', '-v', 'error', '-y', '-loop', '1', '-i', png, '-t', '2', '-r', String(FPS), '-c:v', 'libx264', '-crf', '10', '-pix_fmt', 'yuv420p', '-an', out]);
    return out;
  }
  run('ffmpeg', ['-hide_banner', '-v', 'error', '-y', '-i', file, '-vf', `fps=${FPS}`, '-fps_mode', 'cfr', '-c:v', 'libx264', '-crf', '10', '-pix_fmt', 'yuv420p', '-an', out]);
  return out;
}

function cut(clip, cover) {
  const inputs = clip.segments.flatMap((s) => ['-i', constantRate(s.recording)]);
  const out = join(HERE, 'assets', 'video', `${clip.id}.mp4`);
  run('ffmpeg', ['-hide_banner', '-v', 'error', '-y', ...inputs, '-filter_complex', clipFilter(clip, cover), '-map', '[out]', '-frames:v', String(frames(clip.duration)), ...ENCODE, out]);
  return out;
}

function stitch(clip) {
  const s = clip.stitch;
  const out = join(HERE, 'assets', 'video', `${clip.id}.mp4`);
  const args = [join(HERE, 'stitch-scroll.mjs'), join(RECORDINGS, `${s.recording}.mp4`), out, '--duration', String(clip.duration), '--lead', String(s.lead), '--tail', String(s.tail), '--ramp', String(s.ramp)];
  if (s.scrollBar) args.push('--scroll-bar', s.scrollBar);
  run('node', args);
  return out;
}

function main(ids) {
  const { clips, cover } = loadClips();
  for (const clip of clips.filter((c) => !ids.length || ids.includes(c.id))) {
    if (clip.segments && clipFrames(clip) !== frames(clip.duration)) throw new Error(`${clip.id}: its segments give ${clipFrames(clip)} frames, the scene needs ${frames(clip.duration)}`);
    console.log(`${clip.stitch ? stitch(clip) : cut(clip, cover)}`);
  }
  return 0;
}

if (isEntryPoint(import.meta.url)) {
  try { process.exitCode = main(process.argv.slice(2)); } catch (e) { console.error(e.message); process.exitCode = 2; }
}
