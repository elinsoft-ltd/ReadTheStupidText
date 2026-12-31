// Slice 787: two rules of the owner for every script under tools/dino.
//   1. Google is asked by batch only (half price): tools/dino/premade-audio/batch.py.
//   2. No clip is ever sent to Google or any other service to say what it hears: the owner listens. A model that runs on this PC is no service.
//   node --test tools/dino/google-batch-only.test.mjs
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const SELF = 'tools/dino/google-batch-only.test.mjs';
const SCRIPT = /\.(py|mjs|ps1)$/;

const DIRECT_CALLS = [
  /:(?:stream)?generateContent\b/i,          // the REST address (:batchGenerateContent does not match)
  /v1\w*\/interactions\b/i,                  // the REST address of the Interactions API
  /\.generate_?content(?:_?stream)?\s*\(/i,  // the SDKs
  /\binteractions\.create\s*\(/i,
];

const LISTENING = [
  // a file inside a Gemini request: name = value, x["name"] = value (PowerShell's @{ and $ too); reading an answer, x["inlineData"], does not match
  /\b(?:inline_?data|file_?data)(?:["']?\s*\]\s*=|["']?\s*[:=])(?!=)\s*[{(\[@$\w]/i,
  /(?<!\$)\{\s*(?:[\w$]+\s*,\s*)*(?:inlineData|fileData)\s*(?:,|\}(?!\s*(?:=(?!=)|of\b)))/,  // the JS shorthand { inlineData }, not a destructured answer
  /\bPart\.from_?(?:bytes|uri)\s*\(/i,
  /\binput_audio\b/i,
  /speech[-_]to[-_]text|speechToText|\bscribe_v\d/i,           // ElevenLabs
  /\/audio\/(?:transcriptions|translations)\b|\baudio\.(?:transcriptions|translations)\b|\bwhisper-1\b|-transcribe\b/i,  // OpenAI
  /\bspeech\.googleapis\.com|\bstt\.speech\.microsoft\.com|\bdeepgram\b|\bassemblyai\b|\bspeech_recognition\b|StartTranscriptionJob/i,
  /creative_transcribe_audio/i,
];

/** Rule 1: file -> the one line it may hold, and why. */
const ALLOWED = {
  'tools/dino/premade-audio/adapter_gemini.py': /^TAG_URL = "[^"]+\/interactions" {2}#/, // hashed into every recorded clip's file name; nothing is sent to it
};

/** Rule 2: the tests' fakes of Google's own answer, which carries the rendered audio. */
const FAKE_ANSWER = (file, line) => /\/test_\w+\.py$/.test(file) && /"response": \{"candidates"/.test(line);

const hits = (file, text, calls, allowed) => text.split(/\r?\n/).filter((line) => calls.some((call) => call.test(line)) && !allowed(line)).map((line) => `${file}: ${line.trim()}`);

/** Pure: the lines of a script that call Google at full price. */
export const directCalls = (file, text) => hits(file, text, DIRECT_CALLS, (line) => ALLOWED[file]?.test(line));

/** Pure: the lines of a script that send a file to a model, or use a speech-to-text service. */
export const listeningCalls = (file, text) => hits(file, text, LISTENING, (line) => FAKE_ANSWER(file, line));

function scripts() {
  const listed = execFileSync('git', ['-C', ROOT, 'ls-files', '-z', '-co', '--exclude-standard', '--', 'tools/dino'], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  return listed.split('\0').filter((file) => SCRIPT.test(file) && file !== SELF && existsSync(join(ROOT, file)));
}

const found = (check) => scripts().flatMap((file) => check(file, readFileSync(join(ROOT, file), 'utf8')));

test('no script under tools/dino calls Google at full price', () => {
  assert.ok(scripts().includes('tools/dino/premade-audio/batch.py'), 'the scan found the batch code');
  assert.deepEqual(found(directCalls), [], 'send it with tools/dino/premade-audio/generate.py or render_all.py: the Batch API is half the price');
});

test('no script under tools/dino asks a service to listen to a clip', () => {
  assert.deepEqual(found(listeningCalls), [], 'never ask Google or any other service to listen to a clip and say what it hears, not even by batch: the owner listens (owner, 2026-12-31)');
});

test('the address kept for the clip names is used for nothing else', () => {
  const uses = scripts().filter((file) => /\bTAG_URL\b/.test(readFileSync(join(ROOT, file), 'utf8')));
  assert.deepEqual(uses, Object.keys(ALLOWED));
  const adapter = readFileSync(join(ROOT, uses[0]), 'utf8');
  assert.equal(adapter.match(/\bTAG_URL\b/g).length, 2, 'its definition, and settings_request');
  assert.doesNotMatch(adapter, /transport\(|urlopen/);
});

test('each kind of full-price call is caught, the batch address is not', () => {
  const direct = [
    'url = f"{BASE}/models/gemini-3.7-flash:generateContent"',
    'fetch(`${base}/models/x:streamGenerateContent?alt=sse`)',
    '$uri = "https://generativelanguage.googleapis.com/v1beta/interactions"',
    'client.models.generate_content(model="x")',
    'await ai.models.generateContentStream({ model })',
    'client.interactions.create(model="x")',
  ];
  for (const line of direct) assert.equal(directCalls('tools/dino/x.py', line).length, 1, line);
  assert.deepEqual(directCalls('tools/dino/x.py', 'f"{BASE}/models/{MODEL}:batchGenerateContent"'), []);
  assert.equal(directCalls('tools/dino/premade-audio/adapter_gemini.py', direct[0]).length, 1, 'the allowed file may hold only its one line');
});

test('each way to have a clip heard is caught, reading the rendered audio and a model on this PC are not', () => {
  const listening = [
    'part = {"inlineData": {"mimeType": mime, "data": data}}',
    "parts: [{ inlineData: { mimeType: 'audio/mp4', data } }]",
    '{"file_data": {"file_uri": uri}}',
    'types.Part.from_bytes(data=clip, mime_type="audio/mp4")',
    '{"type": "input_audio", "input_audio": {"data": data}}',
    "fetch('https://api.elevenlabs.io/v1/speech-to-text')",
    'client.audio.transcriptions.create(model="whisper-1", file=f)',
    'https://api.deepgram.com/v1/listen',
    '$part = @{ inline_data = @{ mime_type = "audio/mp4"; data = $b64 } }',
    '$body = @{ inlineData = $blob }',
    'part["inline_data"] = blob',
    "$part['file_data'] = $blob",
    'parts.push({ inlineData });',
    'return { mimeType, fileData };',
  ];
  for (const line of listening) assert.equal(listeningCalls('tools/dino/x.py', line).length, 1, line);
  const answer = '    return {"response": {"candidates": [{"content": {"parts": [{"inlineData": {"data": data}}]}}]}}';
  assert.equal(listeningCalls('tools/dino/x.py', answer).length, 1, 'only a test may fake the answer');
  assert.deepEqual(listeningCalls('tools/dino/a/test_x.py', answer), []);
  const reading = ['part = entry["parts"][0]["inlineData"]', 'if part["inlineData"]: data = part', 'const { inlineData } = part;', 'for (const { inlineData } of parts) {'];
  for (const line of reading) assert.deepEqual(listeningCalls('tools/dino/x.py', line), [], line);
  assert.deepEqual(listeningCalls('tools/dino/x.py', 'return so.OfflineRecognizer.from_whisper(task="transcribe")'), []);
});
