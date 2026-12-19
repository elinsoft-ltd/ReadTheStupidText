// Short vertical video pack (TikTok / Reels / Shorts), Slice 509 item 3 and Slice 669 item 1.
// Run from the repo root, in one of two modes:
//   node .claude/skills/ad-builder/make-video.mjs <book-stem> <pages> <packFolder> [lang]
//     the first <pages> story pages, 15 to 45 s, end card with the pack's QR (<packFolder>/qr.png from campaign-link.mjs qr).
//   node .claude/skills/ad-builder/make-video.mjs <book-stem> --teaser <packFolder> --target <20-30 seconds> --sale free|sold
//     a teaser: the opening sentences that fit the target (cut only at a sentence end), end card with no QR (Slice 669 Decision 8).
//     Add --check-only to skip the build and run only the caption timing check on the existing <packFolder>/video.mp4.
// Needs ffmpeg + ffprobe on PATH and the book's audio fetched (node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/<book>/audio/<lang>/**").
// Writes <packFolder>/video.mp4: 1080x1920, 25 fps, slow-zoom pages, the book's own narration, burned-in Andika Bold captions each
// shown from the start to the end of its own clip. A teaser run then checks the caption starts against the sound (silencedetect).
import { readFileSync, writeFileSync, mkdirSync, existsSync } from 'node:fs';
import { execFileSync, spawnSync } from 'node:child_process';
import { splitPages, placePieces } from '../../../tools/dino/promo/youtube/lib/pages.mjs';
import { isEntryPoint } from '../../../tools/dino/music/music-lib.mjs';

export const MIN_SECONDS = 15;
export const MAX_SECONDS = 45;
export const TEASER_MIN = 20;
export const TEASER_MAX = 30;
export const CAPTION_TOLERANCE = 0.3; // a caption may start this many seconds from where speech starts
export const SILENCE_NOISE = '-40dB';
export const SILENCE_MIN = 0.1; // the 0.2 s gap between narrated pieces is longer than this
export const GAP = 0.2; // seconds of silence after each narrated piece
export const END = 3.5; // end card length
export const TEASER_FPS = 30;
export const TEASER_TAIL = 2; // a teaser shows the next page's picture, unspoken, for this long after its last sentence (the cliff-hanger beat)
export const FREE_END_LINE = 'Read the rest free in Dino Reader';
export const SOLD_END_LINE = 'Hear the rest in Dino Reader';
export const FREE_BOOKS_LINE = '4 books free'; // the count is read from the store data of the day (each post.md cites it)
export const LINK_LINE = 'link in bio';
const CAPTION_SIZE = 48;
const CAPTION_Y = 1570;
const MAX_CAPTION_LINES = 4; // Andika Bold at 48 px has a line pitch of about 77 px: 4 lines from y=1570 end at about 1880 of 1920
const CAPTION_WIDTH = 34; // characters per caption line (about 790 of 1080 px wide in Andika Bold at 48 px)
const FONT = 'src/Dino/DinoReader.App/Resources/Fonts/Andika-Bold.ttf'; // the app's reading font, relative to the repo root (no colon to escape)
const INK = '0x3A2A1A';
const RED = '0xC0392B';
const WORK = 'tmp/video';

/** One narrated piece per entry; pieces of one sentence share `sentence`. Returns the pieces with start/end seconds in the sound track and the story's end. */
export function layoutPieces(pieces, durationOf) {
  let t = 0;
  const segs = pieces.map((e) => {
    const seg = { ...e, start: t, end: t + durationOf(e) };
    t = seg.end + GAP;
    return seg;
  });
  return { segs, storyEnd: t };
}

/** Where each page's picture is shown: from its first piece to the next page's first piece (the last page to the story's end). */
export function pageSpansOf(segs, pageCount, storyEnd) {
  const startOf = (p) => {
    const seg = segs.find((s) => s.page === p);
    if (!seg) throw new Error(`page ${p + 1} has no narrated piece (asked for ${pageCount} pages); use fewer pages`);
    return seg.start;
  };
  return Array.from({ length: pageCount }, (_, p) => ({ p, start: startOf(p), end: p === pageCount - 1 ? storyEnd : startOf(p + 1) }));
}

/** Teaser pick: how many opening sentences fit `target` seconds with the cliff-hanger beat and the end card; the most that fit. Throws below TEASER_MIN. */
export function pickSentenceCount(sentenceSeconds, target) {
  if (!(target >= TEASER_MIN && target <= TEASER_MAX)) throw new Error(`--target must be ${TEASER_MIN} to ${TEASER_MAX} seconds, got ${target}`);
  let total = END + TEASER_TAIL;
  let count = 0;
  for (const s of sentenceSeconds) {
    if (total + s > target) break;
    total += s;
    count += 1;
  }
  if (total < TEASER_MIN) throw new Error(`${count} sentences give only ${total.toFixed(1)} s; the book's opening is too short for a ${TEASER_MIN} s teaser`);
  return count;
}

/** Narrated pieces grouped by sentence number, in story order. */
export function groupBySentence(pieces) {
  const groups = [];
  for (const piece of pieces) {
    if (!Number.isInteger(piece.sentence)) throw new Error(`piece "${piece.text.slice(0, 30)}" has no sentence number: a teaser cannot cut at a sentence end`);
    if (groups.at(-1)?.sentence === piece.sentence) groups.at(-1).pieces.push(piece);
    else groups.push({ sentence: piece.sentence, pieces: [piece] });
  }
  return groups;
}

/** The opening pieces of a teaser: whole sentences only, as many as fit the target length. */
export function teaserPieces(pieces, durationOf, target) {
  const groups = groupBySentence(pieces);
  const seconds = groups.map((g) => g.pieces.reduce((sum, e) => sum + durationOf(e) + GAP, 0));
  return groups.slice(0, pickSentenceCount(seconds, target)).flatMap((g) => g.pieces);
}

/** The end card's words. A free book promises the rest free; a sold one says "Hear" and names the free books. No QR on either. */
export function endLines(sale) {
  if (sale === 'free') return { main: FREE_END_LINE, sub: null, link: LINK_LINE };
  if (sale === 'sold') return { main: SOLD_END_LINE, sub: FREE_BOOKS_LINE, link: LINK_LINE };
  throw new Error(`--sale must be "free" or "sold", got "${sale}"`);
}

export function wrapText(text, width) {
  return text.replace(new RegExp(`(.{1,${width}})(\\s+|$)`, 'g'), '$1\n').trim();
}

/** Seconds at which speech starts, from ffmpeg's silencedetect log: each silence_end, and 0 when the sound does not begin in silence. */
export function speechStarts(silenceLog) {
  const ends = [...silenceLog.matchAll(/silence_end:\s*(-?[\d.]+)/g)].map((m) => Number(m[1]));
  const first = silenceLog.match(/silence_start:\s*(-?[\d.]+)/);
  const startsSilent = first !== null && Number(first[1]) <= 0.01;
  return startsSilent ? ends : [0, ...ends];
}

/**
 * For each caption (a seg with start and end): the speech start that belongs to its own clip and whether it is within CAPTION_TOLERANCE.
 * One to one and in order: a clip's speech starts at the first speech start after the previous clip's planned end (a pause inside
 * the previous clip, or the silence at the end of the stream, never matches). Speech starts at or after `storyEnd` are ignored.
 */
export function checkCaptionTimes(segs, speech, storyEnd = Infinity) {
  const starts = speech.filter((s) => s < storyEnd);
  let after = -Infinity; // the earliest start this clip may own
  return segs.map((seg) => {
    const nearest = starts.find((s) => s >= after) ?? null;
    if (nearest !== null) after = seg.end - 0.02;
    return { start: seg.start, nearest, ok: nearest !== null && Math.abs(nearest - seg.start) <= CAPTION_TOLERANCE };
  });
}

/** The silencedetect log of a finished ffmpeg run; throws a clear message when ffmpeg is missing, failed or printed no detector output. */
export function silenceLogOf(run) {
  if (run.error) throw new Error(`caption timing check could not run ffmpeg: ${run.error.message}`);
  if (run.status !== 0) throw new Error(`caption timing check: ffmpeg exited with ${run.status}: ${String(run.stderr ?? '').trim().split('\n').slice(-3).join(' | ')}`);
  const log = String(run.stderr ?? '');
  if (!/silence_(start|end)/.test(log)) throw new Error('caption timing check: ffmpeg printed no silencedetect lines (a teaser always has gaps between its pieces)');
  return log;
}

/** The unspoken cliff-hanger beat after the last sentence: TEASER_TAIL seconds, or 0 when the book has no picture for the next page (the opening reached the last page). */
export function teaserTailOf(nextPictureExists) {
  return nextPictureExists ? TEASER_TAIL : 0;
}

function probeSeconds(file) {
  return Number(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file]).toString());
}

function readPieces(bookDir, lang) {
  if (lang !== 'en') throw new Error('only English narration is placed by page here; other languages need piecesOfLanguage');
  const pages = splitPages(readFileSync(`${bookDir}story.md`, 'utf8'));
  const entries = JSON.parse(readFileSync(`${bookDir}audio/${lang}/manifest.json`, 'utf8')).entries;
  return placePieces(pages, entries).map((p) => ({ page: p.page, sentence: p.sentence, clip: entries[p.index].clip, text: entries[p.index].text }));
}

function captionFilters(segs) {
  return segs.map((s, i) => {
    const wrapped = wrapText(s.text, CAPTION_WIDTH);
    const lines = wrapped.split('\n').length;
    if (lines > MAX_CAPTION_LINES) throw new Error(`caption "${s.text.slice(0, 30)}..." wraps to ${lines} lines (max ${MAX_CAPTION_LINES}): it would run off the frame`);
    writeFileSync(`${WORK}/cap${i}.txt`, wrapped);
    return `drawtext=fontfile='${FONT}':textfile=${WORK}/cap${i}.txt:fontsize=${CAPTION_SIZE}:line_spacing=0:expansion=none:fontcolor=${INK}:x=(w-text_w)/2:y=${CAPTION_Y}:enable='between(t,${s.start.toFixed(3)},${s.end.toFixed(3)})'`;
  });
}

function textLine(name, text, size, color, y) {
  writeFileSync(`${WORK}/${name}.txt`, text);
  return `drawtext=fontfile='${FONT}':textfile=${WORK}/${name}.txt:fontsize=${size}:line_spacing=14:expansion=none:fontcolor=${color}:x=(w-text_w)/2:y=${y}`;
}

/** The end card filters on the cream background input: the pack's QR layout, or (teaser) title, app name, end line and link line with no QR. */
function endCardFilters(job) {
  if (!job.teaser) {
    return [textLine('end1', 'Dino tells classic stories', 70, INK, 300), textLine('end2', 'to children aged 1 to 9', 56, INK, 400), textLine('end3', `${FREE_BOOKS_LINE}  -  ${LINK_LINE}`, 52, RED, 1500)];
  }
  const lines = endLines(job.sale);
  const card = [textLine('end1', wrapText(job.title, 18), 76, INK, 380), textLine('end2', 'Dino Reader', 96, RED, 820), textLine('end3', wrapText(lines.main, 20), 60, INK, 1020)];
  if (lines.sub) card.push(textLine('end4', lines.sub, 64, RED, 1300));
  return [...card, textLine('end5', lines.link, 56, INK, 1560)];
}

function filterGraph(job, tl, audioBase) {
  const f = tl.pageSpans.map((pg, k) => {
    // Cumulative rounding: a page's picture cut falls within one frame of its narration start, with no drift.
    const frames = Math.round(pg.end * 25) - Math.round(pg.start * 25);
    return `[${k}:v]scale=2160:-1,zoompan=z='1+0.0003*on':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=${frames}:s=1080x1440:fps=25,pad=1080:1920:0:100:0xFFF4DC,setsar=1[p${k}]`;
  });
  const n = tl.pageSpans.length;
  f.push(`${tl.pageSpans.map((_, k) => `[p${k}]`).join('')}concat=n=${n}:v=1:a=0[story]`, `[story]${captionFilters(tl.segs).join(',')}[storyc]`);
  f.push(`[${n}:v]${endCardFilters(job).join(',')}[e0]`);
  if (job.teaser) f.push('[e0]null[end]');
  else f.push(`[${n + 1}:v]scale=640:640[qr]`, '[e0][qr]overlay=(W-w)/2:700[end]');
  f.push('[storyc][end]concat=n=2:v=1:a=0[v]');
  tl.segs.forEach((_, i) => f.push(`[${audioBase + i}:a]aresample=44100,aformat=channel_layouts=mono,apad=pad_dur=${GAP}[a${i}]`));
  f.push(`${tl.segs.map((_, i) => `[a${i}]`).join('')}concat=n=${tl.segs.length}:v=0:a=1,apad=pad_dur=${tl.tail + END}[a]`);
  return f.join(';');
}

function ffmpegArgs(job, tl, bookDir) {
  const total = tl.storyEnd + tl.tail + END;
  // No -loop on the picture inputs: zoompan makes d frames per input frame, so one input frame gives the whole page.
  const args = ['-y', ...tl.pageSpans.flatMap((pg) => ['-i', `${bookDir}pictures/${pg.p + 1}.jpg`])];
  args.push('-f', 'lavfi', '-t', String(END), '-i', 'color=c=0xFFF4DC:s=1080x1920:r=25');
  if (!job.teaser) args.push('-i', `${job.packFolder}/qr.png`);
  tl.segs.forEach((s) => args.push('-i', `${bookDir}audio/${job.lang}/${s.clip}`));
  args.push('-filter_complex', filterGraph(job, tl, tl.pageSpans.length + (job.teaser ? 1 : 2)), '-map', '[v]', '-map', '[a]', '-t', total.toFixed(2));
  if (job.teaser) args.push('-r', String(TEASER_FPS)); // Instagram's spec page (search snippet, UNVERIFIED in channels.md) names 30 fps as the minimum
  args.push('-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-c:a', 'aac', '-b:a', '128k', '-movflags', '+faststart', `${job.packFolder}/video.mp4`);
  return args;
}

/** Builds the timeline of a job: the pieces (all of the first `pages` pages, or a teaser's opening sentences), their times and the page spans. */
function timelineOf(job, bookDir) {
  const all = readPieces(bookDir, job.lang);
  const durationOf = (e) => probeSeconds(`${bookDir}audio/${job.lang}/${e.clip}`);
  const pieces = job.teaser ? teaserPieces(all, durationOf, job.target) : all.filter((e) => e.page < job.pages);
  const { segs, storyEnd } = layoutPieces(pieces, durationOf);
  const pageCount = job.teaser ? Math.max(...segs.map((s) => s.page)) + 1 : job.pages;
  const tail = job.teaser ? teaserTailOf(existsSync(`${bookDir}pictures/${pageCount + 1}.jpg`)) : 0;
  const total = storyEnd + tail + END;
  const [low, high] = job.teaser ? [TEASER_MIN, TEASER_MAX] : [MIN_SECONDS, MAX_SECONDS];
  if (total < low || total > high) throw new Error(`video would be ${total.toFixed(1)} s; it needs ${low} to ${high} s: change the page count or target`);
  const spans = pageSpansOf(segs, pageCount, storyEnd);
  if (tail > 0) spans.push({ p: pageCount, start: storyEnd, end: storyEnd + tail });
  return { segs, storyEnd, tail, total, pageSpans: spans };
}

export function parseJob(argv) {
  const [stem, second, ...rest] = argv;
  if (!stem || !second) throw new Error('usage: make-video.mjs <book-stem> <pages> <packFolder> [lang]  |  <book-stem> --teaser <packFolder> --target <s> --sale free|sold');
  if (second !== '--teaser') {
    const pages = Number(second);
    if (!Number.isInteger(pages) || pages < 1) throw new Error(`<pages> must be a whole number of 1 or more, got "${second}"`);
    if (!rest[0]) throw new Error('<packFolder> is missing');
    return { stem, teaser: false, pages, packFolder: rest[0], lang: rest[1] ?? 'en' };
  }
  const flag = (name) => rest[rest.indexOf(name) + 1];
  const [packFolder, target, sale] = [rest[0], Number(flag('--target')), flag('--sale')];
  if (!packFolder || packFolder.startsWith('--')) throw new Error('--teaser needs <packFolder> right after it');
  endLines(sale);
  return { stem, teaser: true, packFolder, target, sale, lang: 'en', checkOnly: rest.includes('--check-only') };
}

/** After a teaser build: the caption starts against the sound track's speech starts (ffmpeg silencedetect). Returns the checked list. */
export function checkTeaser(video, segs, storyEnd) {
  const run = spawnSync('ffmpeg', ['-hide_banner', '-nostats', '-i', video, '-vn', '-af', `silencedetect=n=${SILENCE_NOISE}:d=${SILENCE_MIN}`, '-f', 'null', '-'], { encoding: 'utf8' });
  return checkCaptionTimes(segs, speechStarts(silenceLogOf(run)), storyEnd);
}

function main(argv) {
  const job = parseJob(argv);
  const bookDir = `content/dino/${job.stem}/`;
  mkdirSync(WORK, { recursive: true });
  job.title = JSON.parse(readFileSync(`${bookDir}book.json`, 'utf8')).title;
  const tl = timelineOf(job, bookDir);
  if (!job.checkOnly) execFileSync('ffmpeg', ffmpegArgs(job, tl, bookDir), { stdio: 'inherit' });
  console.log(`video.mp4 ${tl.total.toFixed(1)} s, ${tl.segs.length} narrated pieces, pictures of pages 1-${tl.pageSpans.length} (the last one unspoken: ${tl.tail > 0}), last piece: "${tl.segs.at(-1).text}"`);
  if (!job.teaser) return 0;
  const checked = checkTeaser(`${job.packFolder}/video.mp4`, tl.segs, tl.storyEnd);
  const bad = checked.filter((c) => !c.ok);
  console.log(`caption timing: ${checked.length - bad.length} of ${checked.length} caption starts within ${CAPTION_TOLERANCE} s of speech; max offset ${Math.max(...checked.map((c) => Math.abs((c.nearest ?? 99) - c.start))).toFixed(3)} s`);
  bad.forEach((c) => console.log(`  FAIL caption at ${c.start.toFixed(2)} s, nearest speech start ${c.nearest}`));
  return bad.length === 0 ? 0 : 1;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
