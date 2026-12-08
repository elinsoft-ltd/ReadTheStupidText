// Short vertical video pack (TikTok / Reels / Shorts), Slice 509 item 3.
// Run from the repo root:  node .claude/skills/ad-builder/make-video.mjs <book-stem> <pages> <packFolder> [lang]
// Needs ffmpeg + ffprobe on PATH, the book's audio fetched (git lfs pull --include "content/dino/<book>/audio/<lang>/*" --exclude ""),
// and <packFolder>/qr.png (campaign-link.mjs qr). Writes <packFolder>/video.mp4: 1080x1920, 25 fps, the first <pages> story pages
// with a slow zoom, the book's own narration, burned-in captions, a 3.5 s end card (title, QR, "link in bio").
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { splitPages, placePieces } from '../../../tools/dino/promo/youtube/lib/pages.mjs';

const [stem, pageCountArg, packFolder, lang = 'en'] = process.argv.slice(2);
if (!stem || !pageCountArg || !packFolder) throw new Error('usage: make-video.mjs <book-stem> <pages> <packFolder> [lang]');
const PAGES = Number(pageCountArg);
if (!Number.isInteger(PAGES) || PAGES < 1) throw new Error(`<pages> must be a whole number of 1 or more, got "${pageCountArg}"`);
const MIN_SECONDS = 15;
const MAX_SECONDS = 45;
const MAX_CAPTION_LINES = 5; // 5 lines x 66 px from y=1580 end at 1910 of 1920
const GAP = 0.2; // seconds of silence after each narrated piece
const END = 3.5; // end card length
const FONT = 'C\\:/Windows/Fonts/arialbd.ttf'; // Latin captions only; other scripts need a font that has them
const BOOK = `content/dino/${stem}/`;
const WORK = 'tmp/video';
mkdirSync(WORK, { recursive: true });

function plan() {
  const pages = splitPages(readFileSync(`${BOOK}story.md`, 'utf8'));
  if (lang !== 'en') throw new Error('only English narration is placed by page here; other languages need piecesOfLanguage');
  const entries = JSON.parse(readFileSync(`${BOOK}audio/${lang}/manifest.json`, 'utf8')).entries;
  const english = JSON.parse(readFileSync(`${BOOK}audio/en/manifest.json`, 'utf8')).entries;
  return placePieces(pages, english).filter((p) => p.page < PAGES).map((p) => ({ page: p.page, clip: entries[p.index].clip, text: entries[p.index].text }));
}

function durationOf(file) {
  return Number(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file]).toString());
}

function timeline(pieces) {
  let t = 0;
  const segs = pieces.map((e) => {
    const dur = durationOf(`${BOOK}audio/${lang}/${e.clip}`);
    const seg = { ...e, start: t, end: t + dur };
    t += dur + GAP;
    return seg;
  });
  const startOf = (p) => {
    const seg = segs.find((s) => s.page === p);
    if (!seg) throw new Error(`page ${p + 1} has no narrated piece (asked for ${PAGES} pages); use fewer pages`);
    return seg.start;
  };
  const pageSpans = Array.from({ length: PAGES }, (_, p) => ({
    p,
    start: startOf(p),
    end: p === PAGES - 1 ? t : startOf(p + 1),
  }));
  const total = t + END;
  if (total < MIN_SECONDS || total > MAX_SECONDS) {
    throw new Error(`video would be ${total.toFixed(1)} s; SKILL.md step 6b needs ${MIN_SECONDS} to ${MAX_SECONDS} s: change the page count`);
  }
  return { segs, pageSpans, storyEnd: t };
}

function filterGraph({ segs, pageSpans }, audioBase) {
  const f = pageSpans.map((pg, k) => {
    // Cumulative rounding: a page's picture cut falls within one frame of its narration start, with no drift.
    const frames = Math.round(pg.end * 25) - Math.round(pg.start * 25);
    return `[${k}:v]scale=2160:-1,zoompan=z='1+0.0003*on':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=${frames}:s=1080x1440:fps=25,pad=1080:1920:0:100:0xFFF4DC,setsar=1[p${k}]`;
  });
  const caps = segs.map((s, i) => {
    const wrapped = s.text.replace(/(.{1,24})(\s+|$)/g, '$1\n').trim();
    const lines = wrapped.split('\n').length;
    if (lines > MAX_CAPTION_LINES) throw new Error(`caption "${s.text.slice(0, 30)}..." wraps to ${lines} lines (max ${MAX_CAPTION_LINES}): it would run off the frame`);
    writeFileSync(`${WORK}/cap${i}.txt`, wrapped);
    return `drawtext=fontfile='${FONT}':textfile=${WORK}/cap${i}.txt:fontsize=56:line_spacing=10:expansion=none:fontcolor=0x3A2A1A:x=(w-text_w)/2:y=1580:enable='between(t,${s.start.toFixed(2)},${(s.end + GAP).toFixed(2)})'`;
  });
  const endLine = (name, text, size, color, y) => {
    writeFileSync(`${WORK}/${name}.txt`, text);
    return `drawtext=fontfile='${FONT}':textfile=${WORK}/${name}.txt:fontsize=${size}:expansion=none:fontcolor=${color}:x=(w-text_w)/2:y=${y}`;
  };
  const n = pageSpans.length;
  f.push(`${pageSpans.map((_, k) => `[p${k}]`).join('')}concat=n=${n}:v=1:a=0[story]`, `[story]${caps.join(',')}[storyc]`);
  const endCard = [endLine('end1', 'Dino tells classic stories', 70, '0x3A2A1A', 300), endLine('end2', 'to children aged 1 to 9', 56, '0x3A2A1A', 400), endLine('end3', '4 books free  -  link in bio', 52, '0xC0392B', 1500)];
  f.push(`[${n}:v]${endCard.join(',')}[e0]`, `[${n + 1}:v]scale=640:640[qr]`, '[e0][qr]overlay=(W-w)/2:700[end]', '[storyc][end]concat=n=2:v=1:a=0[v]');
  segs.forEach((_, i) => f.push(`[${audioBase + i}:a]aresample=44100,aformat=channel_layouts=mono,apad=pad_dur=${GAP}[a${i}]`));
  f.push(`${segs.map((_, i) => `[a${i}]`).join('')}concat=n=${segs.length}:v=0:a=1,apad=pad_dur=${END}[a]`);
  return f.join(';');
}

const tl = timeline(plan());
const total = tl.storyEnd + END;
// No -loop on the picture inputs: zoompan makes d frames per input frame, so one input frame gives the whole page.
const args = ['-y', ...tl.pageSpans.flatMap((pg) => ['-i', `${BOOK}pictures/${pg.p + 1}.jpg`])];
args.push('-f', 'lavfi', '-t', String(END), '-i', 'color=c=0xFFF4DC:s=1080x1920:r=25', '-i', `${packFolder}/qr.png`);
tl.segs.forEach((s) => args.push('-i', `${BOOK}audio/${lang}/${s.clip}`));
args.push('-filter_complex', filterGraph(tl, PAGES + 2), '-map', '[v]', '-map', '[a]', '-t', total.toFixed(2));
args.push('-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-c:a', 'aac', '-b:a', '128k', '-movflags', '+faststart', `${packFolder}/video.mp4`);
execFileSync('ffmpeg', args, { stdio: 'inherit' });
console.log(`video.mp4 ${total.toFixed(1)} s, ${tl.segs.length} narrated pieces`);
