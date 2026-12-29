import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { tmpdir } from 'node:os';
import { assertCutFits, claimDuoFolder, clearFiles, CLIP_BOXES, duoDisplayOf, duoFootageNames, clipTiming, cutArgs, cutOf, cutStart, DUO_STILLS, duoStillName, encodeArgs, footageFolder, hideBoxFilter, loadConfig, markName, markText, nextChange, paintFilter, readMark, recordingName, STILL_BOXES, statusBoxOf, stillArgs } from './store-media.mjs';

test('a hook clip is anchored on the first screen change after the mark, inside the span; none is refused', () => {
    // iPhone run 45607850849, 1a-reading: frames at 0 and 5.43 s, mark 2.14 s (the turn-page step's start), span 11.48 s.
    assert.equal(nextChange([0, 5.428333], 2.141, 11.482), 5.428333);
    assert.equal(nextChange([0, 2.141, 2.5], 2.141, 10), 2.5, 'a frame at the mark itself is not a change after it');
    assert.throws(() => nextChange([0, 1.2], 2.141, 11.482), /no screen change/);
    assert.throws(() => nextChange([0, 12.5], 2.141, 11.482), /no screen change/, 'a change after the recorder stopped does not count');
});

test('the cut starts beforeMark seconds before the mark, never below 0', () => {
    assert.ok(Math.abs(cutStart(6.2, 3) - 3.2) < 1e-9);
    assert.equal(cutStart(0.4, 1), 0);
    assert.equal(cutStart(2, 0), 2);
    assert.throws(() => cutStart(-1, 0));
    assert.throws(() => cutStart(2, -0.5));
    assert.throws(() => cutStart(NaN, 1));
});

test('the mark file sits beside its recording: mark then span; a missing, empty or one-line (old design) one is refused', () => {
    assert.equal(markName('store-dino-iphone-6.9-video-1a-reading.mp4'), 'store-dino-iphone-6.9-video-1a-reading.mark');
    const dir = mkdtempSync(join(tmpdir(), 'store-media-'));
    writeFileSync(join(dir, 'a.mark'), markText({ mark: 2.3451, span: 7.5 }));
    writeFileSync(join(dir, 'b.mark'), '\n');
    writeFileSync(join(dir, 'old.mark'), '66.350\n');
    assert.deepEqual(readMark(join(dir, 'a.mark')), { mark: 2.345, span: 7.5 });
    assert.throws(() => readMark(join(dir, 'b.mark')), /holds no mark/);
    assert.throws(() => readMark(join(dir, 'old.mark')), /holds no span/);
    assert.throws(() => readMark(join(dir, 'c.mark')), /missing mark file/);
    rmSync(dir, { recursive: true, force: true });
});

test('a recorder that ran less than start + seconds, or a clip shorter than asked, is refused', () => {
    const cut = { start: 3, seconds: 1 };
    assert.throws(() => assertCutFits('3-language-en', 2.5, cut), /less than the cut start 3 s \+ 1 s/);
    assert.throws(() => assertCutFits('3-language-en', 3.5, cut), /less than the cut start/);
    assert.doesNotThrow(() => assertCutFits('3-language-en', 4, cut));
    assert.doesNotThrow(() => assertCutFits('3-language-en', 3.95, cut));
    assert.throws(() => assertCutFits('3-language-en', Infinity, cut, 0.4), /shorter than the 1 s/);
    assert.doesNotThrow(() => assertCutFits('3-language-en', Infinity, cut, 0.98));
});

test('a trim makes the recording constant-rate, holds its still tail, then keeps the planned length from the cut start, no sound', () => {
    const args = cutArgs('in.mp4', 'out.mp4', { start: 3, seconds: 6 });
    assert.deepEqual(args.slice(0, 3), ['-y', '-i', 'in.mp4']);
    assert.ok(!args.includes('-ss') && !args.includes('-sseof'), 'no seek: it would drop the frame on screen at the cut start');
    assert.ok(args.includes('-an'));
    assert.equal(args[args.indexOf('-vf') + 1], 'fps=30,tpad=stop_mode=clone:stop_duration=10,trim=start=3:duration=6,setpts=PTS-STARTPTS');
    assert.equal(args.at(-1), 'out.mp4');
});

test('a trim needs a start of zero or more and a positive length', () => {
    assert.doesNotThrow(() => cutArgs('in.mp4', 'out.mp4', { start: 0, seconds: 1 }));
    assert.throws(() => cutArgs('in.mp4', 'out.mp4', { start: -1, seconds: 1 }));
    assert.throws(() => cutArgs('in.mp4', 'out.mp4', { start: 2, seconds: 0 }));
    assert.throws(() => cutArgs('in.mp4', 'out.mp4', { seconds: 1 }));
});

// A commands.json as Maestro 2.12.0 writes it (times in ms): the setup runFlow (depth 0) with its own steps (depth 1), startRecording, the clip's steps, stopRecording.
function commands(statuses = {}) {
    const step = (kind, timestamp, duration, depth = 0) => ({ command: { [kind]: {} }, metadata: { status: statuses[kind] ?? 'COMPLETED', timestamp, duration, depth } });
    return [
        step('runFlowCommand', 1000, 50000),
        step('launchAppCommand', 1100, 9000, 1),
        step('startRecordingCommand', 51000, 400),
        step('extendedWaitUntilCommand', 51400, 1500),
        step('openLinkCommand', 52900, 700),
        step('tapOnElementCommand', 53600, 1200),
        step('stopRecordingCommand', 58000, 300),
    ];
}

test('the mark is the end of the markStep-th recorded step and the span the recorder time, both from the end of startRecording', () => {
    const one = clipTiming(commands(), 1);
    assert.ok(Math.abs(one.mark - 1.5) < 1e-9);
    assert.ok(Math.abs(one.span - 6.6) < 1e-9);
    assert.deepEqual(one.steps.map((step) => step.kind), ['extendedWaitUntilCommand', 'openLinkCommand', 'tapOnElementCommand']);
    assert.ok(Math.abs(clipTiming(commands(), 3).mark - 3.4) < 1e-9);
    assert.ok(Math.abs(clipTiming(commands(), 2, 'start').mark - 1.5) < 1e-9, 'markAt start: the openLink step starts at 1.5 s');
    assert.ok(Math.abs(clipTiming(commands(), 2, 'end').mark - 2.2) < 1e-9);
    assert.throws(() => clipTiming(commands(), 2, 'middle'), /markAt must be/);
    assert.doesNotThrow(() => clipTiming(commands({ extendedWaitUntilCommand: 'WARNED' }), 1), 'an optional hold that timed out still counts');
});

test('a clip flow that failed, never stopped recording, or names a step it does not have is refused', () => {
    assert.throws(() => clipTiming(commands({ tapOnElementCommand: 'FAILED' }), 1), /tapOnElementCommand ended FAILED/);
    assert.throws(() => clipTiming(commands({ runFlowCommand: 'FAILED' }), 1), /runFlowCommand ended FAILED/);
    assert.throws(() => clipTiming(commands().slice(0, -1), 1), /no stopRecording/);
    assert.throws(() => clipTiming(commands().filter((entry) => !('startRecordingCommand' in entry.command)), 1), /no startRecording/);
    assert.throws(() => clipTiming(commands(), 4), /markStep 4 is not one of the 3/);
    assert.throws(() => clipTiming(commands(), 0), /markStep 0/);
    assert.throws(() => clipTiming({}, 1), /not an array/);
});

test('the encode is Apple spec: exact size, 30 fps, h264 about 11 Mbps, stereo AAC 256 kbps at 48 kHz', () => {
    const args = encodeArgs('r.mp4', 'o.mp4', { width: 886, height: 1920 });
    const value = (flag) => args[args.indexOf(flag) + 1];
    assert.equal(value('-vf'), 'scale=886:1920:flags=lanczos,fps=30');
    assert.equal(value('-c:v'), 'libx264');
    assert.equal(value('-b:v'), '11M');
    assert.equal(value('-minrate'), '11M');
    assert.equal(value('-maxrate'), '11M');
    assert.equal(value('-x264-params'), 'nal-hrd=cbr');
    assert.equal(value('-profile:v'), 'high');
    assert.equal(value('-level:v'), '4.0');
    assert.equal(value('-c:a'), 'aac');
    assert.equal(value('-b:a'), '256k');
    assert.equal(value('-ac'), '2');
    assert.equal(value('-ar'), '48000');
});

test('the recording of a device label and clip', () => {
    assert.equal(recordingName('iphone-6.9', '3-language-es'), 'store-dino-iphone-6.9-video-3-language-es.mp4');
});

test('every clip has a recording flow with at least markStep steps, a setup flow, a markStep, a beforeMark and its seconds', () => {
    const flows = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '.maestro', 'dino');
    const config = loadConfig();
    assert.equal(config.leadIn, undefined, 'leadIn is replaced by a per-clip beforeMark');
    for (const [clip, cut] of Object.entries(config.clips)) {
        assert.deepEqual(Object.keys(cut), ['markStep', 'markAt', 'snap', 'beforeMark', 'seconds'], clip);
        assert.ok(['start', 'end'].includes(cut.markAt), `${clip}: markAt`);
        assert.ok(['none', 'nextChange'].includes(cut.snap), `${clip}: snap`);
        assert.ok(cut.beforeMark >= 0, `${clip}: beforeMark`);
        const flow = join(flows, `store-shot-ios-video-${clip}.yaml`);
        assert.ok(existsSync(flow), `${clip}: the recorded flow`);
        const body = readFileSync(flow, 'utf8').split(/\r?\n---\r?\n/)[1] ?? '';
        const steps = body.split(/\r?\n/).filter((line) => /^- /.test(line)).length;
        assert.ok(Number.isInteger(cut.markStep) && cut.markStep >= 1 && cut.markStep <= steps, `${clip}: markStep ${cut.markStep} of ${steps} top-level steps`);
        assert.ok(!/startRecording|stopRecording/.test(body), `${clip}: the script adds the recording steps`);
        assert.ok(existsSync(join(flows, `store-shot-ios-videoprep-${clip}.yaml`)), `${clip}: the unrecorded setup flow`);
    }
});

test('the cuts file holds the note timeline: 6 + 4 + three 1 s language clips + 3 s of shelf = 16 s before the 4 s end frame', () => {
    const config = loadConfig();
    const total = Object.values(config.clips).reduce((sum, cut) => sum + cut.seconds, 0);
    assert.equal(total, 6 + 4 + 3 + 3);
    for (const cut of Object.values(config.clips)) assert.ok(cut.seconds <= 4, 'no shot longer than about 4 s (the note)');
    assert.deepEqual(Object.keys(config.devices).sort(), ['duo-inner', 'duo-outer', 'ipad', 'iphone']);
    assert.equal(config.devices.iphone.width + 'x' + config.devices.iphone.height, '886x1920');
    assert.equal(config.devices.ipad.width + 'x' + config.devices.ipad.height, '1600x1200');
});

test('the Duo preview is 886 x 1920 for both displays, one footage clip that has its own cut and recording name (Slice 444)', () => {
    const config = loadConfig();
    for (const key of ['duo-outer', 'duo-inner']) {
        const device = config.devices[key];
        assert.equal(device.width + 'x' + device.height, '886x1920', key);
        assert.equal(device.target, 'preview-duo');
        assert.equal(footageFolder(key, device), 'duo', 'both displays render from assets/footage/duo');
        assert.equal(recordingName(device.label, '1-reading'), `store-dino-iphone-duo-${key.slice(4)}-video-1-reading.mp4`, 'the name the workflow uploads');
    }
    assert.deepEqual(Object.keys(config.duoClips), ['1-reading']);
    assert.equal(cutOf(config, '1-reading'), config.duoClips['1-reading']);
    assert.equal(cutOf(config, '1a-reading'), config.clips['1a-reading']);
    assert.equal(cutOf(config, 'nope'), undefined);
    assert.equal(footageFolder('iphone', config.devices.iphone), 'iphone');
});

test('the Duo flow has the steps the Duo cut marks, and no iPhone clip table entry leaks into it', () => {
    const flow = readFileSync(join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '.maestro', 'dino', 'store-shot-ios-duo-video-1-reading.yaml'), 'utf8');
    const body = flow.split(/\r?\n---\r?\n/)[1] ?? '';
    const after = body.split(/\r?\n/).filter((line) => /^- /.test(line)).map((line) => line.slice(2).replace(/:.*$/, ''));
    const recorded = after.slice(after.indexOf('startRecording') + 1, after.indexOf('stopRecording'));
    const cut = loadConfig().duoClips['1-reading'];
    assert.equal(recorded[cut.markStep - 1], 'openLink', 'the mark is the start of the turn-page hook');
    assert.equal(Object.keys(loadConfig().clips).includes('1-reading'), false);
});

test('the Duo record shot waits for the line counts, which are in the row\'s own name (Slice 444: outer run 51670664799 was photographed with "…")', () => {
    const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..');
    const body = readFileSync(join(root, '.maestro', 'dino', 'store-shot-ios-duo-3-record.yaml'), 'utf8').split(/\r?\n---\r?\n/)[1] ?? '';
    const before = body.slice(0, body.indexOf('- takeScreenshot:'));
    assert.match(before, /- extendedWaitUntil:\s+visible:\s+id: RecordSpeaker-storyteller\s+text: "\.\*\[0-9\]\+ lines"\s+timeout: 120000\s+- assertNotVisible:\s+text: "\.\*…"/);
    const page = readFileSync(join(root, 'src', 'Dino', 'DinoReader.App', 'RecordIntroPage.cs'), 'utf8');
    assert.match(page, /SemanticProperties\.SetDescription\(row, .*\{count\.Text\}/, 'iOS reaches no child label of the row');
});

test('the Duo record shot reaches the intro by the open-record hook, with no tap on the shelf (Slice 444: run 51752863580 tapped the tab bar over the tile\'s menu button)', () => {
    const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..');
    const body = readFileSync(join(root, '.maestro', 'dino', 'store-shot-ios-duo-3-record.yaml'), 'utf8').split(/\r?\n---\r?\n/)[1] ?? '';
    assert.match(body, /- openLink: "dino-test:\/\/open-record\?id=three-little-pigs"[\s\S]*id: RecordIntroStart\s+timeout: 60000/);
    assert.doesNotMatch(body, /TileMore|scrollUntilVisible/);
});

test('the Duo stills are the four screens that have a preview caption, named as the workflow uploads them', () => {
    assert.deepEqual(DUO_STILLS, ['2-voices', '3-record', '4-language', '5-shelf']);
    assert.equal(duoStillName('outer', '2-voices'), 'store-dino-iphone-duo-outer-2-voices.png');
    assert.equal(duoStillName('inner', '5-shelf'), 'store-dino-iphone-duo-inner-5-shelf.png');
    assert.throws(() => duoStillName('both', '2-voices'), /outer' or 'inner/);
});

test('the Duo composition is 886 x 1920, 19 s, reads only the files the Duo steps produce and uses the shared caption ids', () => {
    const html = readFileSync(join(dirname(fileURLToPath(import.meta.url)), 'variants', 'duo.html'), 'utf8');
    assert.match(html, /data-width="886" data-height="1920"/);
    assert.match(html, /data-composition-id="main" data-start="0" data-duration="19"/);
    const sources = [...html.matchAll(/src="(assets\/footage\/duo\/[^"]+)"/g)].map((m) => m[1]);
    assert.deepEqual(sources, ['assets/footage/duo/1-reading.mp4', ...DUO_STILLS.map((s) => `assets/footage/duo/${s}.png`)]);
    for (const id of ['cap1', 'cap2', 'cap3', 'cap4', 'cap5', 'cap6', 'endSub']) assert.ok(html.includes(`"id":"${id}"`), `variable ${id}`);
});

test('clearFiles removes only the named files, so a failed Duo step leaves none of the other display\'s stills or clip', () => {
    const dir = mkdtempSync(join(tmpdir(), 'duo-footage-'));
    try {
        for (const name of ['1-reading.mp4', ...DUO_STILLS.map((s) => `${s}.png`), 'keep.txt']) writeFileSync(join(dir, name), 'x');
        clearFiles(dir, DUO_STILLS.map((s) => `${s}.png`));
        clearFiles(dir, ['never-there.png']);
        for (const s of DUO_STILLS) assert.equal(existsSync(join(dir, `${s}.png`)), false, `${s} cleared`);
        assert.equal(existsSync(join(dir, '1-reading.mp4')), true, 'the clip is only cleared by the cut step');
        assert.equal(existsSync(join(dir, 'keep.txt')), true);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

test('the Duo folder belongs to one display: switching display clears the other display\'s clip and stills, the same display keeps them', () => {
    const dir = mkdtempSync(join(tmpdir(), 'duo-claim-'));
    const names = duoFootageNames(loadConfig());
    assert.deepEqual(names, [...DUO_STILLS.map((s) => `${s}.png`), '1-reading.mp4']);
    try {
        claimDuoFolder(dir, 'outer', names);
        for (const name of [...names, 'keep.txt']) writeFileSync(join(dir, name), 'x');
        claimDuoFolder(dir, 'outer', names);
        for (const name of names) assert.equal(existsSync(join(dir, name)), true, `${name} kept for the same display`);
        claimDuoFolder(dir, 'inner', names);
        for (const name of names) assert.equal(existsSync(join(dir, name)), false, `${name} cleared for the other display`);
        assert.equal(existsSync(join(dir, 'keep.txt')), true);
    } finally { rmSync(dir, { recursive: true, force: true }); }
});

const FRAMES = readFileSync(join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..', 'emulator', 'store-frames.ps1'), 'utf8');

test('only the two Duo displays have a status box, read from store-frames.ps1, so the captions and the preview cannot differ', () => {
    const box = statusBoxOf(FRAMES, 'iphone-duo-outer');
    assert.deepEqual({ width: box.width, height: box.height }, { width: 1398, height: 2034 });
    assert.ok(box.x > 1110 && box.x <= 1193, 'right of the app (its cards end at x 1104), left of the clock (x 1193)');
    assert.ok(box.x + box.w > 1315 && box.x + box.w <= 1396, 'past the ring (x 1315), inside the screen');
    assert.ok(box.y <= 260 && box.y + box.h > 452, 'the clock and the dots under the ring (y 260-452)');
    const inner = statusBoxOf(FRAMES, 'iphone-duo-inner');
    assert.deepEqual({ width: inner.width, height: inner.height }, { width: 2853, height: 2007 }, 'the inner display is taken in landscape');
    assert.ok(inner.x > 2478 && inner.x <= 2646 && inner.x + inner.w > 2772 && inner.x + inner.w <= 2849, 'right of the app (its covers end at x 2478), round the clock and its ring (x 2646-2772)');
    assert.ok(inner.y <= 99 && inner.y + inner.h > 299, 'the clock and the dots under the ring (y 99-299)');
    assert.equal(statusBoxOf(FRAMES, 'iphone-duo-inner', 'CameraBox'), null, 'no inner recording exists, so no camera box is measured');
    for (const device of Object.values(loadConfig().devices).filter((d) => !d.label.startsWith('iphone-duo-'))) assert.equal(statusBoxOf(FRAMES, device.label), null, device.label);
});

test('a missing form, or a status box that cannot be read, is refused, never taken for "no box"', () => {
    assert.throws(() => statusBoxOf(FRAMES, 'nope'), /no form 'nope'/);
    assert.throws(() => statusBoxOf("'x' = @{ Width = 10; Height = 20; StatusBox = $Box }", 'x'), /cannot be read/);
});

test('the status box is filled from the columns beside it, scaled to the picture and widened to even pixels', () => {
    const box = { x: 1165, y: 240, w: 180, h: 232, width: 1398, height: 2034 };
    assert.equal(hideBoxFilter(box, { width: 1398, height: 2034 }, 'gbrp'),
        'split=3[main][a][b];[a]crop=2:232:1162:240,median=radius=1:radiusV=116,crop=2:2:0:116[left];[b]crop=2:232:1346:240,median=radius=1:radiusV=116,crop=2:2:0:116[right];[left][right]hstack,scale=182:232:flags=bilinear[fill];[main][fill]overlay=1164:240:format=gbrp');
    assert.match(hideBoxFilter(box, { width: 700, height: 1018 }, 'yuv420'), /crop=2:118:580:120,median=radius=1:radiusV=59,crop=2:2:0:58\[left\].*crop=2:118:674:120,.*crop=2:2:0:58\[right\].*scale=92:118.*overlay=582:120:format=yuv420$/);
    assert.throws(() => hideBoxFilter(box, { width: 2034, height: 1398 }, 'yuv420'), /does not have the shape/, 'a sideways recording is not painted in the wrong place');
});

test('a recording also has its camera disc painted out, a still has not, and the box keeps off the app', () => {
    const size = { width: 1398, height: 2034 };
    const camera = statusBoxOf(FRAMES, 'iphone-duo-outer', 'CameraBox');
    const status = statusBoxOf(FRAMES, 'iphone-duo-outer');
    assert.ok(camera.x - 4 > 1110 && camera.x < 1199 && camera.x + camera.w > 1310 && camera.x + camera.w <= 1394, 'the disc (x 1199-1310) and not the view buttons (they end at x 1110)');
    assert.ok(camera.y < 88 && camera.y + camera.h > 199 && camera.y + camera.h <= status.y, 'the disc (y 88-199), above the clock box');
    const clip = paintFilter(FRAMES, 'iphone-duo-outer', CLIP_BOXES, size, 'yuv420');
    assert.deepEqual([...clip.matchAll(/overlay=(\d+:\d+)/g)].map((m) => m[1]), ['1164:240', '1164:60']);
    const made = [...clip.matchAll(/split=3(\[\w+\])(\[\w+\])(\[\w+\])/g)].flatMap((m) => m.slice(1));
    assert.equal(new Set(made).size, 6, 'no link name is used by both boxes');
    assert.equal(paintFilter(FRAMES, 'iphone-duo-outer', STILL_BOXES, size, 'gbrp'), hideBoxFilter(status, size, 'gbrp'));
    assert.equal(paintFilter(FRAMES, 'iphone-6.9', CLIP_BOXES, size, 'yuv420'), null);
});

test('the paint runs last in a trim,and a still is written lossless in one frame', () => {
    const cut = { start: 3, seconds: 6 };
    const filter = (args) => args[args.indexOf('-vf') + 1];
    assert.equal(filter(cutArgs('in.mp4', 'out.mp4', cut, 'PAINT')), `${filter(cutArgs('in.mp4', 'out.mp4', cut))},PAINT`);
    assert.deepEqual(cutArgs('in.mp4', 'out.mp4', cut, null), cutArgs('in.mp4', 'out.mp4', cut));
    assert.deepEqual(stillArgs('in.png', 'out.png', 'PAINT').slice(-7), ['-vf', 'PAINT', '-frames:v', '1', '-pix_fmt', 'rgb24', 'out.png']);
});

test('a Duo display comes only from duo-outer or duo-inner', () => {
    assert.equal(duoDisplayOf('duo-outer'), 'outer');
    assert.equal(duoDisplayOf('duo-inner'), 'inner');
    for (const bad of ['iphone', 'duo', 'duo-both', 'duo-outer-x']) assert.throws(() => duoDisplayOf(bad), /duo-outer or duo-inner/);
});
