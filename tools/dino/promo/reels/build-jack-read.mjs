// Slice 671 D6: the Jack scene's read-along. Plans when each highlighted sentence's audio starts and ends (from the clips' lengths), mixes the clips into one
// voice file and writes the timing the picture is cut to.
//   node build-jack-read.mjs      writes assets/audio/jack-read.m4a and jack-read.timing.json
// The recording of the scene has no sound, so each highlight's real frame is held for as long as its sentence lasts (clips.json); a test keeps the frames and these seconds equal.
import { spawnSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../music/music-lib.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
export const FPS = 30;
export const SAMPLE_RATE = 48000;
const snap = (seconds) => Math.round(seconds * FPS) / FPS;

export const loadPlan = () => JSON.parse(readFileSync(join(HERE, 'jack-read.json'), 'utf8'));
export const loadTiming = () => JSON.parse(readFileSync(join(HERE, 'jack-read.timing.json'), 'utf8'));

// Pure: where each piece and each sentence sits on the scene clock. `lengths` maps a piece's file to its seconds. Sentence starts are snapped to a frame (the highlight changes on a frame).
// A sentence's `hold` runs from its start to the next sentence's start (the last one to `sceneEnd`): that is the seconds its frame stays on screen.
export function planRead(plan, lengths, sceneSeconds) {
  let at = snap(plan.firstStart);
  const sentences = plan.sentences.map((s) => {
    const start = at;
    let cursor = start;
    const pieces = s.pieces.map((p) => {
      const piece = { file: p.file, start: cursor, end: cursor + lengths[p.file] };
      cursor = piece.end + plan.inner;
      return piece;
    });
    const end = pieces[pieces.length - 1].end;
    at = snap(end + plan.gap);
    return { id: s.id, rec: s.rec, start, end, pieces };
  });
  sentences.forEach((s, i) => { s.holdEnd = i + 1 < sentences.length ? sentences[i + 1].start : sceneSeconds; });
  const last = sentences[sentences.length - 1];
  if (last.end + plan.tail > sceneSeconds + 1e-9) throw new Error(`the scene (${sceneSeconds} s) ends before the last sound (${last.end}) plus its tail (${plan.tail})`);
  return { sentences, voiceStart: sentences[0].start, voiceEnd: last.end };
}

// Pure: the ffmpeg filter graph that puts every piece at its second (relative to the first sentence) in one mono track.
export function mixFilter(pieces, origin) {
  const parts = pieces.map((p, i) => `[${i}:a]aresample=${SAMPLE_RATE},adelay=${Math.round((p.start - origin) * 1000)}[a${i}]`);
  const labels = pieces.map((_, i) => `[a${i}]`).join('');
  return `${parts.join(';')};${labels}amix=inputs=${pieces.length}:normalize=0:duration=longest[out]`;
}

function run(cmd, args) {
  const r = spawnSync(cmd, args, { encoding: 'utf8', maxBuffer: 1 << 26 });
  if (r.status !== 0) throw new Error(`${cmd} failed: ${r.stderr || r.error}`);
  return r.stdout;
}

const secondsOf = (file) => Number(run('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', join(HERE, file)]).trim());

export function main() {
  const plan = loadPlan();
  const sceneSeconds = JSON.parse(readFileSync(join(HERE, 'timeline.json'), 'utf8')).scenes.find((s) => s.id === plan.scene).duration;
  const files = plan.sentences.flatMap((s) => s.pieces.map((p) => p.file));
  const lengths = Object.fromEntries(files.map((f) => [f, secondsOf(f)]));
  const planned = planRead(plan, lengths, sceneSeconds);
  const pieces = planned.sentences.flatMap((s) => s.pieces);
  const out = join(HERE, 'assets', 'audio', 'jack-read.m4a');
  run('ffmpeg', ['-hide_banner', '-v', 'error', '-y', ...files.flatMap((f) => ['-i', join(HERE, f)]), '-filter_complex', mixFilter(pieces, planned.voiceStart), '-map', '[out]', '-c:a', 'aac', '-b:a', '128k', '-ar', String(SAMPLE_RATE), '-ac', '1', out]);
  const round = (x) => Math.round(x * 1000) / 1000;
  const timing = {
    comment: 'Written by build-jack-read.mjs from jack-read.json and the clips lengths; seconds on the Jack scene clock. `audioStart`/`audioEnd` are when the sentence is heard, `holdFrom`/`holdTo` the seconds its highlight frame is on screen.',
    scene: plan.scene, sceneSeconds, voiceStart: round(planned.voiceStart), voiceEnd: round(planned.voiceEnd),
    sentences: planned.sentences.map((s) => ({ id: s.id, audioStart: round(s.start), audioEnd: round(s.end), holdFrom: round(s.start), holdTo: round(s.holdEnd), rec: s.rec })),
  };
  writeFileSync(join(HERE, 'jack-read.timing.json'), `${JSON.stringify(timing, null, 2)}\n`);
  console.log(timing.sentences.map((s) => `${s.id}: audio ${s.audioStart}-${s.audioEnd} s, frame held ${s.holdFrom}-${s.holdTo} s`).join('\n'));
}

if (isEntryPoint(import.meta.url)) main();
