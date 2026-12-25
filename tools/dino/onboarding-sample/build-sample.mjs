// Slice 701 part B: copies the one page the first run plays (The Three Little Pigs, the straw house) out of the book's private content into the app's assets:
// the picture (made smaller), the page's lines in every story language and their published sound clips. Rerun it when the published page changes (OnboardingSampleTests fails until then).
// Usage: node tools/dino/onboarding-sample/build-sample.mjs [--content <book folder>] [--out <asset folder>]
// Needs ffmpeg on the PATH and the book's content (tools/dino/content/content.mjs pull).
import { execFileSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, readFileSync, readdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../music/music-lib.mjs';

export const SOURCE_LANGUAGE = 'en';
export const PAGE = 5;
export const FIRST_LINE = 'He knocked on the door.'; // the mock starts here, not at the page's first two storyteller sentences
export const LINE_COUNT = 4;
// The app's asset names are the file names: the Windows package does not honour a LogicalName that renames one. sample.json names its clips without it (OnboardingDemo.AssetPrefix adds it).
export const FILE_PREFIX = 'onboarding-';
export const PICTURE_FILE = `${FILE_PREFIX}page.jpg`;
export const SAMPLE_FILE = `${FILE_PREFIX}sample.json`;
export const MAX_BYTES = 2_500_000; // the slice's 2.5 MB, counted in decimal so it holds either way
const PICTURE_WIDTH = 720;
const PICTURE_QUALITY = 13; // ffmpeg's mjpeg scale; the clips leave about 45 KB for the picture
const WHOLE_LINE = ' ‖ '; // the translations' key of a whole line: the quote, this mark, the tag
const TAG = /^said (\p{Lu}[\p{L}']*)\.$/u;

const readJson = (path) => JSON.parse(readFileSync(path, 'utf8'));

// The page's lines as the English book has them: [{ sentence, pieces: [text, ...] }].
export function sourceLines(manifest) {
  const start = manifest.entries.find((e) => e.text === FIRST_LINE);
  if (!start) throw new Error(`the English manifest has no line "${FIRST_LINE}": the page changed, set FIRST_LINE again`);
  return Array.from({ length: LINE_COUNT }, (_, i) => {
    const sentence = start.sentence + i;
    return { sentence, pieces: piecesOf(manifest, sentence).map((e) => e.text) };
  });
}

function piecesOf(manifest, sentence) {
  return manifest.entries.filter((e) => e.sentence === sentence).sort((a, b) => a.index - b.index);
}

// "said Wolf." names the speaker of its line; a storyteller line has none.
export function speakerOf(pieces) {
  return pieces.map((p) => TAG.exec(p)?.[1]).find(Boolean) ?? null;
}

// The words a line shows: English with quote marks (the mock), a language with a whole-line entry exactly that entry, any other its pieces with a space, as the reading page shows them.
export function lineText(pieces, translations) {
  const [first, tag] = pieces;
  if (!translations) return tag ? `“${first}” ${tag}` : first;
  const whole = tag && translations[first + WHOLE_LINE + tag];
  if (whole) return whole;
  return pieces.map((p) => translated(p, translations)).join(' ');
}

function translated(piece, translations) {
  if (!translations[piece]) throw new Error(`no translation of "${piece}"`);
  return translations[piece];
}

export const clipFile = (language, number) => `${language}-${number}.m4a`;

// One language's lines for sample.json, and which published clip each flat clip name is.
export function languageSample(language, lines, manifest, translations) {
  const copies = [];
  const shown = lines.map((line) => {
    const clips = piecesOf(manifest, line.sentence).map((piece) => {
      if (!piece.clip) throw new Error(`${language}: no clip for "${piece.text}"`);
      copies.push({ from: piece.clip, to: clipFile(language, copies.length + 1) });
      return copies.at(-1).to;
    });
    if (clips.length !== line.pieces.length) throw new Error(`${language}: sentence ${line.sentence} has ${clips.length} clips, the English book ${line.pieces.length}`);
    return { text: lineText(line.pieces, translations), speaker: speakerOf(line.pieces), clips };
  });
  return { shown, copies };
}

export function checkSize(bytes) {
  if (bytes >= MAX_BYTES) throw new Error(`the sample is ${bytes} bytes; it must stay under ${MAX_BYTES}`);
  return bytes;
}

function makePicture(from, to) {
  execFileSync('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-i', from, '-vf', `scale=${PICTURE_WIDTH}:-2:flags=lanczos`, '-q:v', String(PICTURE_QUALITY), '-map_metadata', '-1', to]);
}

function emptyFolder(folder) {
  mkdirSync(folder, { recursive: true });
  for (const file of readdirSync(folder).filter((f) => /\.(m4a|jpg|json)$/.test(f))) rmSync(join(folder, file));
}

export function build(content, out, picture = makePicture) {
  const audio = join(content, 'audio');
  const languages = readdirSync(audio).filter((l) => existsSync(join(audio, l, 'manifest.json'))).sort();
  const lines = sourceLines(readJson(join(audio, SOURCE_LANGUAGE, 'manifest.json')));
  const book = readJson(join(content, 'book.json'));
  emptyFolder(out);
  const sample = { story: book.id, version: book.version, page: PAGE, languages: {} };
  for (const language of languages) {
    const translations = language === SOURCE_LANGUAGE ? null : readJson(join(content, 'translations', `${language}.json`));
    const { shown, copies } = languageSample(language, lines, readJson(join(audio, language, 'manifest.json')), translations);
    sample.languages[language] = shown;
    for (const { from, to } of copies) copyFileSync(join(audio, language, from), join(out, FILE_PREFIX + to));
  }
  picture(join(content, 'pictures', `${PAGE}.jpg`), join(out, PICTURE_FILE));
  writeFileSync(join(out, SAMPLE_FILE), JSON.stringify(sample, null, 1) + '\n');
  const bytes = checkSize(readdirSync(out).reduce((sum, file) => sum + statSync(join(out, file)).size, 0));
  return { languages, bytes };
}

function argument(name, fallback) {
  const at = process.argv.indexOf(name);
  return at < 0 ? fallback : process.argv[at + 1];
}

if (isEntryPoint(import.meta.url)) {
  const root = fileURLToPath(new URL('../../../', import.meta.url));
  const content = argument('--content', join(root, 'content/dino/three-little-pigs'));
  const { languages, bytes } = build(content, argument('--out', join(root, 'src/Dino/DinoReader.App/Resources/Raw/onboarding-sample')));
  console.log(`onboarding sample: ${languages.length} languages (${languages.join(' ')}), ${bytes} bytes`);
}
