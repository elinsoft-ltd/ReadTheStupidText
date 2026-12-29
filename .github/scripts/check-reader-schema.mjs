#!/usr/bin/env node
// Slice 641: a change to how a Dino book is read must raise ReaderSchema.Version, and the version that is left must get its
// frozen reader in tools/dino/reader-schema/versions.json. The app and the store files rely on that number to keep a book's
// text and its sound together.
//
// Usage: node .github/scripts/check-reader-schema.mjs [--base <ref>]   (default origin/main; needs that history)
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { basename, join } from 'node:path';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

const CORE = 'src/Dino/DinoReader.Core/';
export const CONSTANT_FILE = `${CORE}ReaderSchema.cs`;
export const VERSIONS_FILE = 'tools/dino/reader-schema/versions.json';
export const OK_LINE = 'reader-schema-ok:';

// The files that split a story into pieces, key each piece's sound clip and read the package and the manifests.
export const READER_SET = [
  ...[
    'AnimalSoundTables', 'AnimalSoundWords', 'ArabicMarks', 'ArabicRules', 'AttributionRun', 'BundledTranslations', 'CharacterAliases', 'ChineseRules', 'ClipMisses',
    'DanishRules', 'DashDialogue', 'Devanagari', 'DutchRules', 'EnglishRules', 'FarsiRules', 'FinnishRules', 'FrenchRules', 'GenderGuesser',
    'GermanRules', 'Hangul', 'HindiNames', 'HindiRules', 'HindiWords', 'ItalianRules', 'JapaneseRules', 'KoreanNames', 'KoreanRules', 'LanguageRules', 'LineBreaks', 'NameExtractor', 'NarrationSubjects', 'NorwegianRules',
    'ParagraphBreak', 'PolishRules', 'PortugueseRules', 'PremadeAudio', 'RecordSplit', 'RecordSplitBook', 'RecordSplitWalk', 'RuleSets',
    'RomanianRules', 'RussianRules', 'Segment', 'SegmentKind', 'SegmentSentenceSplitter', 'SegmentSlicer',
    'SegmentTextLocator', 'SentenceBoundaries', 'SentenceSpan', 'SpanishRules', 'SpeakerAttributor', 'SpeakerFirst',
    'SpeakerTagParser', 'Story', 'StoryCast', 'StoryClipKey', 'StoryEndingLine', 'StoryJson', 'StoryNames', 'StoryPackage',
    'StoryPackageReader', 'StoryPieces', 'StorySegmenter', 'StorySentences', 'StoryTranslation', 'SwedishRules', 'TagPatterns',
    'TextLines', 'TranslatedStory', 'TurkishRules', 'UiLanguage', 'UkrainianRules', 'WrittenLines',
  ].map((name) => `${CORE}${name}.cs`),
  'src/Shared/Sirous.Reading.Application/Reading/LineReflow.cs',
];

const HOW = 'Follow .claude/skills/reader-schema-bump/SKILL.md';

/** Pure: the problems of a change. A null `baseVersion` is the change that brings the number in. */
export function problems({ changed, baseVersion, headVersion, readers, commits, uncommitted }) {
  if (headVersion === null) return [`${CONSTANT_FILE} has no "const int Version". ${HOW}.`];
  if (baseVersion === null) return [];
  if (headVersion < baseVersion) return [`ReaderSchema.Version went down (${baseVersion} to ${headVersion}). ${HOW}.`];
  if (headVersion > baseVersion) {
    return readers.some((row) => row.version === baseVersion && row.commit) ? []
      : [`ReaderSchema.Version went up to ${headVersion} but ${VERSIONS_FILE} has no row {version: ${baseVersion}, commit}. ${HOW}.`];
  }
  const open = changed.filter((file) => READER_SET.includes(file) && !excused(file, commits, uncommitted));
  if (open.length === 0) return [];
  return [`The way books are read may have changed and ReaderSchema.Version is still ${headVersion}: ${[...new Set(open)].join(', ')}. `
    + `Raise it (${HOW}), or, when reading cannot differ (a comment, a rename), put a line "${OK_LINE} <reason>" in the message of `
    + 'every commit that changes such a file (a change not yet committed is never excused). '
    + 'A saved "wip:" commit is excused by that line in a later commit that changes the same file or names it in the line (an empty commit will do).'];
}

/** A changed file passes only when it is fully committed and every commit that changed it says why reading cannot differ. */
function excused(file, commits, uncommitted) {
  const by = commits.filter((commit) => commit.files.includes(file));
  return !uncommitted.includes(file) && by.length > 0
    && by.every((commit) => hasOkLine(commit.message) || excusedLater(file, commit, commits));
}

/** The night driver's saved work (`wip: ...`, `wip(slice N): ...`) cannot carry a reason itself: a later commit gives it for the file. */
function excusedLater(file, commit, commits) {
  if (!/^wip(\([^)]*\))?:/i.test(commit.message)) return false;
  const name = new RegExp(`\\b${basename(file, '.cs')}\\b`);
  return laterThan(commit, commits).some(({ files, message }) => {
    const reasons = okLines(message);
    return reasons.length > 0 && (files.includes(file) || reasons.some((line) => name.test(line)));
  });
}

/** The commits built on top of `commit`. `commits` is newest first with no parent before its child; a parallel line of a merge is not later. */
function laterThan(commit, commits) {
  const line = new Set([commit.id]);
  const later = [];
  for (const next of commits.slice(0, commits.indexOf(commit)).reverse()) {
    if (!next.parents.some((parent) => line.has(parent))) continue;
    line.add(next.id);
    later.push(next);
  }
  return later;
}

/** A commit message line `reader-schema-ok: <reason>`, the reason not empty. */
export function hasOkLine(message) {
  return okLines(message).length > 0;
}

const okLines = (message) => message.split(/\r?\n/)
  .filter((line) => line.startsWith(OK_LINE) && line.slice(OK_LINE.length).trim().length > 0);

export function versionIn(source) {
  const match = /\bconst\s+int\s+Version\s*=\s*(\d+)\s*;/.exec(source);
  return match ? Number(match[1]) : null;
}

const git = (root, ...args) => execFileSync('git', ['-C', root, ...args], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
const lines = (text) => text.split('\n').map((line) => line.trim()).filter(Boolean);

// Each commit of the range with its message and files, newest first, never a parent before its child (--topo-order; dates can lie).
// A merge commit lists only what differs from a clean merge (its conflict resolutions).
function commitsIn(root, range) {
  const log = git(root, 'log', '--topo-order', '--diff-merges=remerge', '--no-renames', '--name-only', '--format=%x01%H %P%x02%B%x02', range);
  return log.split('\x01').slice(1).map((entry) => {
    const [ids, message, files] = entry.split('\x02');
    const [id, ...parents] = ids.trim().split(' ');
    return { id, parents, message, files: lines(files) };
  });
}

/** Reads the change (merge base to the working tree) from the repository at `root` and returns its problems. */
export function check(root, base = 'origin/main') {
  const mergeBase = git(root, 'merge-base', base, 'HEAD').trim();
  const inBase = lines(git(root, 'ls-tree', '--name-only', mergeBase, '--', CONSTANT_FILE)).length > 0;
  const untracked = lines(git(root, 'ls-files', '--others', '--exclude-standard'));
  const changed = [...lines(git(root, 'diff', '--name-only', '--no-renames', mergeBase)), ...untracked];
  const uncommitted = [...lines(git(root, 'diff', '--name-only', '--no-renames', 'HEAD')), ...untracked];
  return problems({
    changed,
    baseVersion: inBase ? versionIn(git(root, 'show', `${mergeBase}:${CONSTANT_FILE}`)) : null,
    headVersion: versionIn(readFileSync(join(root, CONSTANT_FILE), 'utf8')),
    readers: JSON.parse(readFileSync(join(root, VERSIONS_FILE), 'utf8')).readers,
    commits: commitsIn(root, `${mergeBase}..HEAD`),
    uncommitted,
  });
}

function main(args) {
  const at = args.indexOf('--base');
  const root = git('.', 'rev-parse', '--show-toplevel').trim();
  const found = check(root, at >= 0 ? args[at + 1] : 'origin/main');
  for (const problem of found) console.error(`::error::${problem}`);
  if (found.length === 0) console.log('Reader schema: nothing to raise.');
  return found.length === 0 ? 0 : 1;
}

if (isEntryPoint(import.meta.url)) process.exitCode = main(process.argv.slice(2));
