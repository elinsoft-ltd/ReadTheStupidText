// Slice 641: the guard that makes a reading change raise ReaderSchema.Version. No network; the repository cases use a throwaway repo.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { CONSTANT_FILE, READER_SET, VERSIONS_FILE, check, hasOkLine, problems, versionIn } from './check-reader-schema.mjs';

const READER = 'src/Dino/DinoReader.Core/SpeakerFirst.cs';
const commitOf = (message, ...files) => ({ message, files: files.length ? files : [READER] });
const change = (over) => ({
  changed: [READER], baseVersion: 1, headVersion: 1, readers: [], commits: [commitOf('fix: x\n')], uncommitted: [], ...over,
});
const OK = 'docs: comment\n\nreader-schema-ok: a comment only\n';

test('a changed reader file without a bump fails and names the file', () => {
  const found = problems(change());
  assert.equal(found.length, 1);
  assert.match(found[0], /SpeakerFirst\.cs/);
});

test('a bump with the row of the version left passes, without the row it fails', () => {
  assert.deepEqual(problems(change({ headVersion: 2, readers: [{ version: 1, commit: 'abc' }] })), []);
  assert.match(problems(change({ headVersion: 2 }))[0], /version: 1/);
  assert.match(problems(change({ headVersion: 2, readers: [{ version: 1, commit: '' }] }))[0], /version: 1/);
});

test('a version that goes down fails', () => {
  assert.equal(problems(change({ baseVersion: 2, headVersion: 1 })).length, 1);
});

test('the reader-schema-ok line passes a change that cannot alter reading, only with a reason', () => {
  assert.deepEqual(problems(change({ commits: [commitOf(OK)] })), []);
  assert.equal(hasOkLine('reader-schema-ok:   \n'), false);
  assert.equal(hasOkLine('please add reader-schema-ok: later'), false);
});

test('the line excuses only its own commit, and nothing uncommitted', () => {
  assert.equal(problems(change({ commits: [commitOf('fix: split\n'), commitOf(OK)] })).length, 1, 'a second commit without the line');
  assert.equal(problems(change({ commits: [commitOf(OK)], uncommitted: [READER] })).length, 1, 'an uncommitted change');
  assert.deepEqual(problems(change({ commits: [commitOf(OK), commitOf('chore: docs\n', 'README.md')] })), []);
});

const WIP = 'wip(slice 7): work in progress, not reviewed: the split\n';
const NAMED = (name) => `chore: excuse\n\nreader-schema-ok: ${name} only got a comment\n`;
// A straight history, newest first, each commit on top of the one after it.
const history = (...commits) => commits.map((commit, at) => ({ ...commit, id: `c${at}`, parents: [`c${at + 1}`] }));
const wipProblems = (...commits) => problems(change({ commits: history(...commits) })).length;

test('a saved wip commit is excused by a later line whose commit changes the same file or names it', () => {
  assert.equal(wipProblems(commitOf(OK), commitOf(WIP)), 0, 'the same file');
  assert.equal(wipProblems(commitOf(OK), commitOf('WIP: saved\n')), 0, 'no scope, any case');
  for (const name of ['SpeakerFirst', 'SpeakerFirst.cs']) assert.equal(wipProblems({ message: NAMED(name), files: [] }, commitOf(WIP)), 0, name);
});

test('a saved wip commit is not excused without such a later line', () => {
  assert.equal(wipProblems(commitOf(WIP)), 1, 'no later commit');
  assert.equal(wipProblems(commitOf(WIP), commitOf(OK)), 1, 'an earlier line');
  assert.equal(wipProblems(commitOf(OK, 'README.md'), commitOf(WIP)), 1, 'another file, not named');
  assert.equal(wipProblems({ message: NAMED('SpeakerFirstWords'), files: [] }, commitOf(WIP)), 1, 'only part of a longer name');
  assert.equal(wipProblems({ message: 'chore: SpeakerFirst\n\nreader-schema-ok: a comment\n', files: [] }, commitOf(WIP)), 1, 'named outside the line');
  assert.equal(wipProblems({ message: 'x\n\nreader-schema-ok:  \nSpeakerFirst\n', files: [] }, commitOf(WIP)), 1, 'no reason');
});

test('the later line excuses only wip commits, and nothing uncommitted', () => {
  assert.equal(wipProblems(commitOf(OK), commitOf('fix: split\n'), commitOf(WIP)), 1, 'a non-wip commit without the line');
  assert.equal(wipProblems(commitOf(OK), commitOf('fix: a wip: change\n')), 1, 'wip not at the start');
  assert.equal(problems(change({ commits: history(commitOf(OK), commitOf(WIP)), uncommitted: [READER] })).length, 1);
});

test('a line on a parallel branch of a merge is not later than the wip commit, the merge itself is', () => {
  const merged = (message) => [
    { id: 'm', parents: ['w', 's'], message, files: [] }, { id: 's', parents: ['b'], ...commitOf(OK) }, { id: 'w', parents: ['b'], ...commitOf(WIP) },
  ];
  assert.equal(problems(change({ commits: merged('Merge side\n') })).length, 1);
  assert.deepEqual(problems(change({ commits: merged(NAMED('SpeakerFirst')) })), []);
});

test('the split, clip-key and speaker files behind the listed ones are guarded too', () => {
  const names = ['SegmentTextLocator', 'RecordSplit', 'RecordSplitBook', 'RecordSplitWalk', 'NameExtractor', 'StoryNames', 'AttributionRun',
    'CharacterAliases', 'GenderGuesser', 'NarrationSubjects', 'SegmentKind', 'StoryClipKey', 'StoryPackage'];
  for (const name of names) {
    assert.equal(problems(change({ changed: [`src/Dino/DinoReader.Core/${name}.cs`] })).length, 1, name);
  }
});

// The *Names.cs and *Rules.cs files that are not about reading a story, each with why.
const NOT_READING = {
  AutoPlayRules: 'whether the read starts by itself',
  LanguageNames: 'what a language is called on screen',
  ReadingLayoutRules: 'how the reading screen is laid out',
  RecordIntroRules: 'the introduction of the recording screen',
  RecordSaveRules: 'what the recording screen does when a take fails to save',
  RecordStepRules: 'the steps of the recording screen',
  ScrollAnchorRules: 'where the shelf scrolls to',
  ShelfLockRules: 'which shelf books show a lock',
  ShelfOrderLayoutRules: 'how the reordering grid is laid out',
  ShelfTitleRules: 'how the shelf title is laid out',
  StoreListingRules: 'when a failed store listing is tried again and reported',
  StoreRestoreRules: 'the restore-purchases screen',
  UiBoldRules: 'which font the screens use for bold',
  'MusicDownloads/MusicRowRules': 'the music rows of the downloads screen',
  'Playlists/LockScreenCardRules': 'what the lock screen card shows',
  'Playlists/MusicPreviewRules': 'the music preview button',
  'Playlists/PlaylistMusicRules': 'the music of a playlist',
  'Playlists/PlaylistRules': 'which books a playlist holds and their order',
  'Playlists/PlaylistScreenRules': 'the playlist screen',
};

test('every *Names.cs and *Rules.cs file of the core is in the reader set, or exempt with a reason', () => {
  const core = fileURLToPath(new URL('../../src/Dino/DinoReader.Core/', import.meta.url));
  const files = readdirSync(core, { recursive: true }).map((file) => file.replaceAll('\\', '/')).filter((file) => /(Names|Rules)\.cs$/.test(file) && !/^(bin|obj)\//.test(file));
  const listed = (file) => READER_SET.includes(`src/Dino/DinoReader.Core/${file}`);
  const exempt = (file) => Object.hasOwn(NOT_READING, file.slice(0, -'.cs'.length));
  assert.ok(files.includes('KoreanNames.cs') && files.includes('KoreanRules.cs'), 'the folder was read');
  assert.deepEqual(files.filter((file) => !listed(file) && !exempt(file)), [], 'add these to READER_SET, or to NOT_READING with a reason');
  assert.deepEqual(files.filter((file) => listed(file) && exempt(file)), [], 'both listed and exempt');
  assert.deepEqual(Object.keys(NOT_READING).filter((name) => !files.includes(`${name}.cs`)), [], 'exempt files that are gone');
});

test('the animal-sound tables KoreanNames reads are in the reader set (Slice 750 part F)', () => {
  for (const name of ['AnimalSoundTables', 'AnimalSoundWords']) assert.ok(READER_SET.includes(`src/Dino/DinoReader.Core/${name}.cs`), name);
});

test('files outside the reader set need nothing', () => {
  assert.deepEqual(problems(change({ changed: ['src/Dino/DinoReader.Core/CoverPalette.cs'] })), []);
});

test('the change that brings the number in passes, though it touches reader files', () => {
  assert.deepEqual(problems(change({ baseVersion: null })), []);
});

test('the constant is read from the C# source', () => {
  assert.equal(versionIn('public const int Version = 12;'), 12);
  assert.equal(versionIn('no constant'), null);
});

test('in a repository: the first pull request, then an unbumped change, a saved wip commit, then a bump', () => {
  const root = mkdtempSync(join(tmpdir(), 'reader-schema-'));
  const git = (...args) => execFileSync('git', ['-C', root, '-c', 'user.name=t', '-c', 'user.email=t@example.invalid', '-c', 'commit.gpgsign=false', ...args]);
  const write = (file, text) => {
    mkdirSync(dirname(join(root, file)), { recursive: true });
    writeFileSync(join(root, file), text);
  };
  const commit = (message) => {
    git('add', '-A');
    git('commit', '-m', message);
  };
  try {
    git('init', '-b', 'main');
    write(READER, 'one');
    write(VERSIONS_FILE, '{"readers": []}');
    commit('base');
    git('checkout', '-b', 'feat');
    write(READER, 'two');
    write(CONSTANT_FILE, 'public const int Version = 1;');
    assert.deepEqual(check(root, 'main'), [], 'the pull request that introduces version 1');
    commit('introduce');
    git('checkout', 'main');
    git('merge', 'feat');
    git('checkout', '-b', 'next');
    write(READER, 'three');
    assert.equal(check(root, 'main').length, 1, 'uncommitted change to a reader file');
    commit('rename\n\nreader-schema-ok: a rename');
    assert.deepEqual(check(root, 'main'), [], 'the only commit on a reader file has the line');
    write(READER, 'saved');
    commit('wip(slice 7): work in progress, not reviewed: x');
    assert.equal(check(root, 'main').length, 1, 'a wip commit after the line');
    git('commit', '--allow-empty', '-m', 'chore: excuse', '-m', 'reader-schema-ok: SpeakerFirst.cs only got a rename');
    assert.deepEqual(check(root, 'main'), [], 'an empty commit after the wip commit names the file');
    write(READER, 'four');
    assert.equal(check(root, 'main').length, 1, 'an uncommitted change after it');
    commit('change the split');
    assert.equal(check(root, 'main').length, 1, 'a second commit without the line');
    write(CONSTANT_FILE, 'public const int Version = 2;');
    write(VERSIONS_FILE, '{"readers": [{"version": 1, "commit": "abc"}]}');
    commit('bump');
    assert.deepEqual(check(root, 'main'), []);
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});

test('the reader set names each file once', () => {
  assert.equal(new Set(READER_SET).size, READER_SET.length);
});
