// Slice 433 item 6: the ffmpeg steps around the HyperFrames render of the App Store previews, and the mark and check of each recording on CI.
//   node store-media.mjs cut <iphone|ipad> <folder of the downloaded recordings>
//       trims each clip of footage-cuts.json (its own recording store-dino-<device label>-video-<clip>.mp4, recorded inside its Maestro flow with startRecording) into assets/footage/<device>/<clip>.mp4 (silent, h264, 30 fps): from max(0, mark - beforeMark) for `seconds`; mark (line 1) and span (line 2) come from the recording's store-dino-<device label>-video-<clip>.mark
//   node store-media.mjs mark <commands.json> <clip> <out.mark>
//       writes that mark file from the clip flow's Maestro commands.json: mark = end of the clip's markStep-th recorded step, span = how long the recorder ran, both counted from the end of startRecording (run by ios-sim-store-shots.sh)
//   node store-media.mjs check <recording.mp4> <clip>
//       exits 0 only when ffprobe (required, never skipped) reads the video to the end and the span covers the cut (ios-sim-store-shots.sh, before a recording is kept)
//   node store-media.mjs encode <iphone|ipad> <rendered mp4> <output mp4>
//       encodes the render to Apple's app preview spec: exact size, 30 fps, H.264 high profile at about 11 Mbps (10-12), stereo AAC 256 kbps at 48 kHz, faststart
// Then check the result with tools/emulator/store-size-check.ps1 -Target preview-iphone|preview-ipad|preview-duo -Path <output>.
//   node store-media.mjs stills <duo-outer|duo-inner> <folder of the raw Duo shots>
//       (Slice 444) copies the four Duo stills of the Duo preview (variants/duo.html) from store-dino-iphone-duo-<display>-<n>-<screen>.png into assets/footage/duo/<n>-<screen>.png; `cut duo-outer|duo-inner <folder>` cuts the one Duo
//       footage clip (`duoClips` in footage-cuts.json, from store-dino-iphone-duo-<display>-video-1-reading.mp4 + its .mark made by `mark`) into assets/footage/duo/1-reading.mp4; `encode duo-outer|duo-inner` then writes the 886 x 1920 preview.
//       One display per render: both displays share assets/footage/duo, and each step first deletes the files it writes, so a failed step leaves nothing of the other display.
//       The outer display's clock and wifi ring stand beside the app, so `stills` and `cut` paint them out (hideBoxFilter; the box is the form's StatusBox in tools/emulator/store-frames.ps1); `cut` also paints out the camera disc only a recording shows (CameraBox). A form without a StatusBox is left as it is.
//   node store-media.mjs rows <rows.json>
//       (Slice 433 item 10) writes one HyperFrames variable row per App Store language from preview-captions.json (captions, font, direction), after checking
//       every caption glyph against its font; render them with `hyperframes render --composition index.html --batch <rows.json> --output "renders/loc/iphone-{lang}.mp4"`
import { spawnSync } from 'node:child_process';
import { previewRows } from './preview-locales.mjs';
import { readFileSync, mkdirSync, existsSync, writeFileSync, copyFileSync, rmSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url));
const CUTS_FILE = join(HERE, 'footage-cuts.json');
const CUT_TOLERANCE_SECONDS = 0.1;

// Pure: where a clip's cut starts in its recording: `beforeMark` seconds before the mark (the flow's first step-end line), never below 0.
export function cutStart(mark, beforeMark) {
    if (!(mark >= 0) || !(beforeMark >= 0)) throw new Error(`a cut point needs mark >= 0 and beforeMark >= 0 (got mark ${mark}, beforeMark ${beforeMark})`);
    return Math.max(0, mark - beforeMark);
}

// Pure: the ffmpeg arguments that trim a clip's own recording: keep `seconds` from `start`, no audio.
// simctl recordVideo writes a frame only when the screen changes and ends the file at the LAST change (iPad run 45582715957: 3-language-en has
// frames at 0, 27.6 and 29.4 s while its page was held to 66 s). So the recording is first made constant-rate (fps=30 repeats each frame until
// the next change), its still tail is held for start + seconds more (tpad clone), and only then trimmed by timestamp: a seek (-ss) would drop
// the frame that is on screen at `start` when it was written earlier.
// `paint` (hideBoxFilter) runs last, on the kept frames only; without it the arguments are the iPhone and iPad ones.
export function cutArgs(input, output, { start, seconds }, paint = null) {
    if (!(start >= 0) || !(seconds > 0)) throw new Error(`a trim needs start >= 0 and seconds > 0 (got start ${start}, seconds ${seconds})`);
    const hold = Math.ceil(start + seconds) + 1;
    const filter = `fps=30,tpad=stop_mode=clone:stop_duration=${hold},trim=start=${start}:duration=${seconds},setpts=PTS-STARTPTS${paint ? `,${paint}` : ''}`;
    return ['-y', '-i', input, '-an', '-vf', filter, '-c:v', 'libx264', '-crf', '12', '-pix_fmt', 'yuv420p', output];
}

// Slice 444: the clock beside the app on the outer Duo. Its box has one home, the StatusBox of the form in tools/emulator/store-frames.ps1 (the captioned shots use it too).
const FRAMES_FILE = join(HERE, '..', '..', '..', 'emulator', 'store-frames.ps1');
const FRAME_RATIO_TOLERANCE = 0.01;
// The largest radius ffmpeg's median filter takes.
const MAX_MEDIAN_RADIUS = 127;

// The boxes painted out of a still, and out of a recording: only a recording shows the camera as a black disc.
export const STILL_BOXES = ['StatusBox'];
export const CLIP_BOXES = ['StatusBox', 'CameraBox'];

// Pure: a box (StatusBox or CameraBox) of a form (a device label such as iphone-duo-outer) in the text of store-frames.ps1, with the picture size it is measured in; null for a form without one.
export function statusBoxOf(framesText, form, field = 'StatusBox') {
    const line = framesText.split(/\r?\n/).find((text) => text.trim().startsWith(`'${form}'`));
    if (!line) throw new Error(`no form '${form}' in store-frames.ps1`);
    if (!line.includes(field)) return null;
    const box = new RegExp(`\\b${field} = @\\((\\d+), (\\d+), (\\d+), (\\d+)\\)`).exec(line);
    const width = /\bWidth = (\d+)/.exec(line);
    const height = /\bHeight = (\d+)/.exec(line);
    if (!box || !width || !height) throw new Error(`the ${field}, Width or Height of '${form}' in store-frames.ps1 cannot be read`);
    const [x, y, w, h] = box.slice(1).map(Number);
    return { x, y, w, h, width: Number(width[1]), height: Number(height[1]) };
}

// Pure: the ffmpeg filter that paints a status box out of a picture of `size`: the box runs from the colour just left of it to the colour just right of it, read from the same frame,
// so it follows any background and a page that is changing. Each side is the median colour of its whole column: the page or card colour, not the words on it, which would leave streaks (row by row) or a grey block (averaged) while a page slides past. The box is scaled to the picture and widened to even pixels (4:2:0 video stores colour in 2 x 2 blocks). `format` is overlay's: yuv420 for a clip, gbrp for a still (lossless).
// `tag` keeps the link names apart when several boxes are painted in one chain.
export function hideBoxFilter(box, size, format, tag = '') {
    const scale = size.width / box.width;
    if (!(Math.abs(size.height / box.height / scale - 1) <= FRAME_RATIO_TOLERANCE)) throw new Error(`a ${size.width} x ${size.height} picture does not have the shape of the ${box.width} x ${box.height} screen the status box is measured on: not painted`);
    const down = (value) => 2 * Math.floor(value * scale / 2);
    const up = (value) => 2 * Math.ceil(value * scale / 2);
    const x = down(box.x);
    const y = down(box.y);
    const right = up(box.x + box.w);
    const h = up(box.y + box.h) - y;
    const beside = (column) => `crop=2:${h}:${column}:${y},median=radius=1:radiusV=${Math.min(MAX_MEDIAN_RADIUS, h / 2)},crop=2:2:0:${2 * Math.floor(h / 4)}`;
    const [main, a, b, left, rightSide, fill] = ['main', 'a', 'b', 'left', 'right', 'fill'].map((name) => `[${name}${tag}]`);
    return `split=3${main}${a}${b};${a}${beside(x - 2)}${left};${b}${beside(right)}${rightSide};${left}${rightSide}hstack,scale=${right - x}:${h}:flags=bilinear${fill};${main}${fill}overlay=${x}:${y}:format=${format}`;
}

// Pure: the paint filter for every named box the form has, one after the other; null when it has none.
export function paintFilter(framesText, form, fields, size, format) {
    const boxes = fields.map((field) => statusBoxOf(framesText, form, field)).filter(Boolean);
    return boxes.length === 0 ? null : boxes.map((box, i) => hideBoxFilter(box, size, format, i || '')).join(',');
}

// Pure: the ffmpeg arguments that write a still with its status box painted out.
export function stillArgs(input, output, paint) {
    return ['-y', '-v', 'error', '-i', input, '-vf', paint, '-frames:v', '1', '-pix_fmt', 'rgb24', output];
}

// The paint filter for a picture (STILL_BOXES) or recording (CLIP_BOXES) of a device label, or null when its form has none of the boxes.
function paintFor(label, file, fields, format) {
    const frames = readFileSync(FRAMES_FILE, 'utf8');
    if (!fields.some((field) => statusBoxOf(frames, label, field))) return null;
    return paintFilter(frames, label, fields, probeSize(file), format);
}

// The Maestro step results that let a recorded clip count (an optional wait that timed out is WARNED; a `when` that did not apply is SKIPPED).
const STEP_OK = new Set(['COMPLETED', 'WARNED', 'SKIPPED']);

function commandKind(entry) {
    return Object.keys(entry?.command ?? {})[0] ?? '?';
}

function stepEnd(entry) {
    const { timestamp, duration } = entry.metadata ?? {};
    if (!Number.isFinite(timestamp)) throw new Error(`step ${commandKind(entry)} has no timestamp in commands.json`);
    return timestamp + (Number.isFinite(duration) ? duration : 0);
}

// Pure: the mark and span of a clip recorded inside its flow, from Maestro's commands.json (an array of { command: { <kind>Command: ... }, metadata: { status, timestamp (epoch ms at the step's start), duration (ms), depth } }; Maestro 2.12.0).
// Only top-level steps (depth 0) count. t = 0 of the recording is the end of the startRecording step; the mark is the end (markAt 'end') or the start (markAt 'start')
// of the `markStep`-th step after it (1 = the first recorded step); the span is how long the recorder ran (to the start of stopRecording). Throws, naming why, when the
// flow did not reach stopRecording or a step before it failed, so the clip is retaken.
// iPad run 45597845229: an openLink hook step took about 3 s and the app acted about 0.9 s after the step STARTED (the page turn at 3.91 s, step 2.98-6.15 s),
// so an action that a hook starts is marked from its step's start.
export function clipTiming(entries, markStep, markAt = 'end') {
    if (markAt !== 'end' && markAt !== 'start') throw new Error(`markAt must be 'start' or 'end', not '${markAt}'`);
    if (!Array.isArray(entries)) throw new Error('commands.json is not an array of steps');
    const top = entries.filter((entry) => (entry?.metadata?.depth ?? 0) === 0);
    const startAt = top.findIndex((entry) => commandKind(entry).startsWith('startRecording'));
    if (startAt < 0) throw new Error('no startRecording step in commands.json');
    const stopAt = top.findIndex((entry, i) => i > startAt && commandKind(entry).startsWith('stopRecording'));
    if (stopAt < 0) throw new Error('no stopRecording step after startRecording: the flow stopped before the end of the clip');
    const bad = top.slice(0, stopAt + 1).find((entry) => !STEP_OK.has(entry.metadata?.status));
    if (bad) throw new Error(`step ${commandKind(bad)} ended ${bad.metadata?.status ?? 'without a status'}${bad.metadata?.error ? `: ${JSON.stringify(bad.metadata.error).slice(0, 200)}` : ''}`);
    const steps = top.slice(startAt + 1, stopAt);
    if (!(Number.isInteger(markStep) && markStep >= 1 && markStep <= steps.length)) throw new Error(`markStep ${markStep} is not one of the ${steps.length} recorded steps`);
    const zero = stepEnd(top[startAt]);
    return {
        mark: ((markAt === 'start' ? steps[markStep - 1].metadata.timestamp : stepEnd(steps[markStep - 1])) - zero) / 1000,
        span: (top[stopAt].metadata.timestamp - zero) / 1000,
        steps: steps.map((entry) => ({ kind: commandKind(entry), status: entry.metadata.status, at: (entry.metadata.timestamp - zero) / 1000, end: (stepEnd(entry) - zero) / 1000 })),
    };
}

// Pure: the ffmpeg arguments that encode a render to Apple's app preview spec at the exact size (re-read 2026-11-25: H.264 "up to High Profile Level 4.0", 10-12 Mbps,
// at most 30 fps, AAC 256 kbps stereo 44.1 or 48 kHz, 15-30 s, at most 500 MB; 886 x 1920 and 1600 x 1200 both fit Level 4.0 at 30 fps). Constant bit rate (nal-hrd=cbr,
// padded): the average-rate encode of the first renders came out at 2.8 to 3.4 Mbps on this mostly still footage, under Apple's 10-12 Mbps target.
export function encodeArgs(input, output, { width, height }) {
    return [
        '-y', '-i', input,
        '-vf', `scale=${width}:${height}:flags=lanczos,fps=30`,
        '-c:v', 'libx264', '-profile:v', 'high', '-level:v', '4.0', '-pix_fmt', 'yuv420p', '-b:v', '11M', '-minrate', '11M', '-maxrate', '11M', '-bufsize', '22M', '-x264-params', 'nal-hrd=cbr',
        '-c:a', 'aac', '-b:a', '256k', '-ar', '48000', '-ac', '2',
        '-movflags', '+faststart', output,
    ];
}

// Pure: the recording file of a clip for a device label, e.g. store-dino-iphone-6.9-video-3-language-es.mp4.
export function recordingName(label, clip) {
    return `store-dino-${label}-video-${clip}.mp4`;
}

export function loadConfig(file = CUTS_FILE) {
    return JSON.parse(readFileSync(file, 'utf8'));
}

function run(args) {
    const result = spawnSync('ffmpeg', args, { stdio: 'inherit' });
    if (result.error) throw new Error(`ffmpeg did not start: ${result.error.message}`);
    return result.status ?? 1;
}

// The mark and span of a recording, read from its .mark file (two lines: the mark, then the span, seconds); throws when the file is missing or a line is not a number
// (a one-line mark file of the old wall-clock design is refused, so that recording is retaken).
export function readMark(file) {
    if (!existsSync(file)) throw new Error(`missing mark file ${file}: a recording without a mark is retaken`);
    const [mark, span] = readFileSync(file, 'utf8').trim().split(/\r?\n/).map((line) => (/^[0-9]+(\.[0-9]+)?$/.test(line.trim()) ? Number(line.trim()) : NaN));
    if (!(mark >= 0)) throw new Error(`${file} holds no mark (a number of seconds, 0 or more)`);
    if (!(span >= 0)) throw new Error(`${file} holds no span (its second line: how long the recorder ran, seconds)`);
    return { mark, span };
}

// Pure: the two-line text of a mark file.
export function markText({ mark, span }) {
    return `${mark.toFixed(3)}\n${span.toFixed(3)}\n`;
}

// Pure: the mark file that belongs to a recording file: ...video-<clip>.mp4 gives ...video-<clip>.mark.
export function markName(recording) {
    return recording.replace(/\.mp4$/, '.mark');
}

// Pure: throws when a clip cannot be what footage-cuts.json says: the recorder ran for less than start + seconds (the span; the FILE can be shorter, since
// simctl ends it at the last screen change, and that still tail is held by the cut), or the trimmed clip came out shorter than `seconds`.
export function assertCutFits(clip, spanSeconds, { start, seconds }, clipSeconds = null) {
    if (!(spanSeconds >= start + seconds - CUT_TOLERANCE_SECONDS)) throw new Error(`${clip}: the recorder ran ${spanSeconds} s, less than the cut start ${start} s + ${seconds} s: the clip would end after the recording. Tune markStep/beforeMark in footage-cuts.json, or lengthen the flow's last hold.`);
    if (clipSeconds !== null && !(clipSeconds >= seconds - CUT_TOLERANCE_SECONDS)) throw new Error(`${clip}: the clip is ${clipSeconds} s, shorter than the ${seconds} s asked for.`);
}

// Pure: the cut of a clip from the iPhone/iPad table (`clips`) or the Duo table (`duoClips`, Slice 444); undefined when it is in neither.
export function cutOf(config, clip) {
    return config.clips?.[clip] ?? config.duoClips?.[clip];
}

// Pure: the folder under assets/footage a device's clips and stills go to (the two Duo displays share `duo`: a render takes one display at a time).
export function footageFolder(deviceKey, device) {
    return device.footage ?? deviceKey;
}

// Slice 444: the Duo preview's stills, in the order the composition shows them (variants/duo.html): the screens that have a preview caption (cap2 voices, cap3 record, cap4 language, cap5 shelf).
export const DUO_STILLS = ['2-voices', '3-record', '4-language', '5-shelf'];

// Pure: the raw Duo shot file of a still: store-dino-iphone-duo-<display>-<n>-<screen>.png (the draft release's name, store-screenshots workflow).
export function duoStillName(display, still) {
    if (display !== 'outer' && display !== 'inner') throw new Error(`a Duo display is 'outer' or 'inner', not '${display}'`);
    return `store-dino-iphone-duo-${display}-${still}.png`;
}

// Deletes the named files from a folder, so a step that fails part-way never leaves the other Duo display's files (both displays share assets/footage/duo) to be rendered as this one's.
export function clearFiles(dir, names) {
    for (const name of names) rmSync(join(dir, name), { force: true });
}

const DUO_DISPLAY_MARKER = 'display.txt';

// Pure: 'outer' or 'inner' from a `duo-outer|duo-inner` device key; throws for any other key, before a step touches a file.
export function duoDisplayOf(deviceKey) {
    const display = /^duo-(outer|inner)$/.exec(deviceKey)?.[1];
    if (!display) throw new Error(`expected duo-outer or duo-inner, not '${deviceKey}'`);
    return display;
}

// Makes the Duo footage folder belong to one display: when it last held the other display's files (or an unknown set), every Duo still and clip is deleted first, then the folder records this display, so the preview never mixes the clip of one display with the stills of the other.
export function claimDuoFolder(dir, display, names) {
    const marker = join(dir, DUO_DISPLAY_MARKER);
    const current = existsSync(marker) ? readFileSync(marker, 'utf8').trim() : '';
    if (current !== display) clearFiles(dir, names);
    writeFileSync(marker, display);
}

// Every file a Duo step writes into the shared folder: the stills and the clips of the Duo table.
export function duoFootageNames(config) {
    return [...DUO_STILLS.map((still) => `${still}.png`), ...Object.keys(config.duoClips ?? {}).map((clip) => `${clip}.mp4`)];
}

// Writes one still: with the status box painted out when its form has one, else a plain copy.
function writeStill(label, input, output) {
    const paint = paintFor(label, input, STILL_BOXES, 'gbrp');
    if (paint) return run(stillArgs(input, output, paint));
    copyFileSync(input, output);
    return 0;
}

// Copies the Duo stills from a folder of raw Duo shots into assets/footage/duo/<still>.png (the composition's img sources); throws naming every missing shot.
function copyDuoStills(display, folder) {
    const outDir = join(HERE, 'assets', 'footage', 'duo');
    const missing = DUO_STILLS.filter((still) => !existsSync(join(resolve(folder), duoStillName(display, still))));
    if (missing.length > 0) throw new Error(`missing Duo shots in ${folder}: ${missing.map((still) => duoStillName(display, still)).join(', ')}`);
    mkdirSync(outDir, { recursive: true });
    claimDuoFolder(outDir, display, duoFootageNames(loadConfig()));
    clearFiles(outDir, DUO_STILLS.map((still) => `${still}.png`));
    for (const still of DUO_STILLS) {
        const status = writeStill(loadConfig().devices[`duo-${display}`].label, join(resolve(folder), duoStillName(display, still)), join(outDir, `${still}.png`));
        if (status !== 0) { console.error(`ffmpeg exited ${status} for ${still}`); return status; }
    }
    console.log(`${DUO_STILLS.length} Duo ${display} stills -> ${outDir}`);
    return 0;
}

// Runs ffprobe; throws when it is not installed (a missing ffprobe never lets a recording pass unchecked: iPad run 45582715957).
function ffprobe(args) {
    const result = spawnSync('ffprobe', ['-v', 'error', ...args], { encoding: 'utf8' });
    if (result.error) throw new Error(`ffprobe is missing or did not start (${result.error.message}): no recording is checked without it`);
    if (result.status !== 0) throw new Error(`ffprobe failed: ${result.stderr.trim().slice(0, 300)}`);
    return result.stdout.trim();
}

// The duration in seconds of a media file, from ffprobe.
function probeSeconds(file) {
    const seconds = Number.parseFloat(ffprobe(['-show_entries', 'format=duration', '-of', 'default=nw=1:nk=1', file]));
    if (!Number.isFinite(seconds)) throw new Error(`ffprobe could not read the duration of ${file}`);
    return seconds;
}

// The width and height in pixels of a picture or video, from ffprobe.
function probeSize(file) {
    const [width, height] = ffprobe(['-select_streams', 'v:0', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', file]).split(',').map(Number);
    if (!(width > 0 && height > 0)) throw new Error(`ffprobe could not read the size of ${file}`);
    return { width, height };
}

// How many video packets ffprobe can read to the end of the file (0 or a throw for a file whose moov atom was never written).
function probePackets(file) {
    return Number.parseInt(ffprobe(['-count_packets', '-select_streams', 'v:0', '-show_entries', 'stream=nb_read_packets', '-of', 'csv=p=0', file]), 10) || 0;
}

// The time (s) of every video frame of a recording, from ffprobe (simctl writes a frame only when the screen changes).
function probeFrameTimes(file) {
    return ffprobe(['-select_streams', 'v:0', '-show_entries', 'frame=pts_time', '-of', 'csv=p=0', file])
        .split(/\r?\n/).map((line) => Number.parseFloat(line)).filter(Number.isFinite);
}

// Pure: the first screen change after the mark (a frame later than mark + 0.01 s and within the span), for a clip whose action a hook starts at an unknown delay
// (runs 45597845229, 45597851145, 45607845756, 45607850849: the turn-page hook acted 0.3 to 3.3 s after its openLink step started). Throws when there is none.
export function nextChange(frameTimes, mark, span) {
    const change = frameTimes.find((time) => time > mark + 0.01 && time <= span);
    if (change === undefined) throw new Error(`no screen change between the mark ${mark} s and the end of the recording (${span} s): the action did not happen`);
    return change;
}

// The values footage-cuts.json may give `snap` (review s433-1b-preboot-high #5: a typo must not silently cut without the snap).
const SNAP_KINDS = new Set(['none', 'nextChange']);

// The cut of a clip from footage-cuts.json and its recording's mark file; with "snap": "nextChange" it is anchored on the first screen change after the mark.
function clipCut(config, clip, recording) {
    const cut = cutOf(config, clip);
    if (!cut) throw new Error(`unknown clip '${clip}' (footage-cuts.json: ${Object.keys(config.clips).concat(Object.keys(config.duoClips ?? {})).join(', ')})`);
    if (!SNAP_KINDS.has(cut.snap ?? 'none')) throw new Error(`${clip}: snap must be one of ${[...SNAP_KINDS].join(', ')}, not '${cut.snap}'`);
    const { mark, span } = readMark(markName(recording));
    const anchor = cut.snap === 'nextChange' ? nextChange(probeFrameTimes(recording), mark, span) : mark;
    return { start: cutStart(anchor, cut.beforeMark), seconds: cut.seconds, mark: anchor, span };
}

// A recording counts when ffprobe reads its video to the end and the recorder ran long enough for its cut. Prints one line; returns 0, or throws naming why.
function checkRecording(recording, clip) {
    const cut = clipCut(loadConfig(), clip, recording);
    const packets = probePackets(recording);
    if (!(packets > 0)) throw new Error(`${recording}: ffprobe read no video packet`);
    assertCutFits(clip, cut.span, cut);
    console.log(`${clip}: ok, ${packets} frames, file ${probeSeconds(recording)} s, recorder ran ${cut.span} s, mark ${cut.mark} s, cut ${cut.start} s + ${cut.seconds} s`);
    return 0;
}

// Writes a clip's mark file from Maestro's commands.json of its flow, printing every recorded step's times. Returns 0, or throws naming why.
function writeMark(commandsFile, clip, markFile) {
    const cut = cutOf(loadConfig(), clip);
    if (!cut) throw new Error(`unknown clip '${clip}'`);
    const timing = clipTiming(JSON.parse(readFileSync(commandsFile, 'utf8')), cut.markStep, cut.markAt);
    for (const [i, step] of timing.steps.entries()) console.log(`  ${clip} step ${i + 1} ${step.kind} ${step.status} ${step.at.toFixed(2)}-${step.end.toFixed(2)} s${i + 1 === cut.markStep ? '  <- mark' : ''}`);
    writeFileSync(markFile, markText(timing));
    console.log(`${clip}: mark ${timing.mark.toFixed(3)} s (${cut.markAt} of step ${cut.markStep}), recorder ran ${timing.span.toFixed(3)} s`);
    return 0;
}

function cutOne(clip, cut, input, output, label) {
    assertCutFits(clip, cut.span, cut);
    const status = run(cutArgs(input, output, cut, paintFor(label, input, CLIP_BOXES, 'yuv420')));
    if (status !== 0) return status;
    assertCutFits(clip, Infinity, cut, probeSeconds(output));
    return 0;
}

function cutAll(deviceKey, folder) {
    const config = loadConfig();
    const device = config.devices[deviceKey];
    if (!device) throw new Error(`unknown device '${deviceKey}' (${Object.keys(config.devices).join(', ')})`);
    const outDir = join(HERE, 'assets', 'footage', footageFolder(deviceKey, device));
    mkdirSync(outDir, { recursive: true });
    if (device.footage === 'duo') claimDuoFolder(outDir, duoDisplayOf(deviceKey), duoFootageNames(config));
    const clips = Object.keys(config[device.clipTable ?? 'clips']);
    clearFiles(outDir, clips.map((clip) => `${clip}.mp4`));
    let failed = 0;
    for (const clip of clips) {
        const input = join(resolve(folder), recordingName(device.label, clip));
        if (!existsSync(input)) { console.error(`missing recording ${input}`); failed++; continue; }
        try {
            const status = cutOne(clip, clipCut(config, clip, input), input, join(outDir, `${clip}.mp4`), device.label);
            if (status !== 0) { console.error(`ffmpeg exited ${status} for ${clip}`); failed++; }
        } catch (error) { console.error(error.message); failed++; }
    }
    return failed === 0 ? 0 : 1;
}

function encode(deviceKey, input, output) {
    const device = loadConfig().devices[deviceKey];
    if (!device) throw new Error(`unknown device '${deviceKey}'`);
    return run(encodeArgs(input, output, device));
}

// Slice 433 item 10: the batch rows (one per App Store language) for `hyperframes render --batch`, written only when every caption passes its glyph check.
function writeRows(output) {
    const rows = previewRows();
    mkdirSync(dirname(output), { recursive: true });
    writeFileSync(output, `${JSON.stringify({ rows }, null, 2)}\n`);
    console.log(`${rows.length} preview languages: ${rows.map((row) => row.lang).join(', ')}`);
    return 0;
}

function main(argv) {
    const [command, deviceKey, a, b] = argv;
    if (command === 'rows' && deviceKey) return writeRows(deviceKey);
    if (command === 'cut' && deviceKey && a) return cutAll(deviceKey, a);
    if (command === 'encode' && deviceKey && a && b) return encode(deviceKey, a, b);
    if (command === 'mark' && deviceKey && a && b) return writeMark(deviceKey, a, b);
    if (command === 'check' && deviceKey && a) return checkRecording(deviceKey, a);
    if (command === 'stills' && deviceKey && a) return copyDuoStills(duoDisplayOf(deviceKey), a);
    console.error('usage: store-media.mjs rows <rows.json> | stills <duo-outer|duo-inner> <raw Duo shots folder> | cut <iphone|ipad|duo-outer|duo-inner> <recordings folder> | encode <iphone|ipad|duo-outer|duo-inner> <render.mp4> <out.mp4> | mark <commands.json> <clip> <out.mark> | check <recording.mp4> <clip>');
    return 2;
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
    try { process.exitCode = main(process.argv.slice(2)); } catch (error) { console.error(error.message); process.exitCode = 1; }
}
