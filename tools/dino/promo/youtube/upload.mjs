// Slice 435 item 4 (code only until the owner's grant): uploads rendered videos to the channel.
//
//   node upload.mjs --out <render folder> --book <stem> --lang <code,...> [--privacy unlisted|public] [--ai-disclosure] [--yes]
//   node upload.mjs --trailer <video path> --title <text> [--description <text>] [--privacy unlisted] [--yes]   one trailer file (Slice 480 item 5): unlisted, made for kids, never uploaded twice
//   node upload.mjs --authorize        the owner's one-time sign-in (the channel's Google account); saves the refresh token
//
// DRY RUN BY DEFAULT: without --yes it reads nothing from the secrets store, opens no connection and only prints what it would send.
// Unlisted by default; `--privacy public` is refused until the owner has said yes on the first video (--owner-approved).

import { createHash } from 'node:crypto';
import { createReadStream, existsSync, readFileSync, writeFileSync } from 'node:fs';
import { valueOf } from './lib/args.mjs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { CHECK_FILE } from './lib/render-video.mjs';
import { playlistTitle } from './lib/metadata.mjs';
import { LANGUAGES } from './lib/strings.mjs';
import { PRIVACY, accessToken, addToPlaylist, apiErrorDetail, authorize, ensurePlaylist, insertBody, isQuotaExceeded, playlistHasVideo, quotaKind, readBack, setPrivacy, setThumbnail, updateSnippet, uploadVideo } from './lib/youtube.mjs';

const EXIT_QUOTA_STOP = 2;
const EXIT_QUOTA_STOP_AFTER_FAILURE = 3; // a quota stop that followed an UPDATE FAILED in the same run: a plain rerun will not fix that language
const SKIPPED_PLAYLIST = 'skipped';
export const UPLOADED_FILE ='uploaded.json'; // <out>/<book>/uploaded.json: language -> { hash (of video.mp4), id, thumbnail, playlist, done }; the git-ignored out folder

export function parseArgs(argv) {
  const options = { privacy: PRIVACY.unlisted, aiDisclosure: false, yes: false, ownerApproved: false, authorize: false, lang: 'all', book: null, out: null, trailer: null, title: null, description: '' };
  for (let i = 0; i < argv.length; i += 1) {
    const arg = argv[i];
    if (['--out', '--book', '--lang', '--privacy', '--trailer', '--title', '--description'].includes(arg)) {
      options[arg.slice(2)] = valueOf(argv, i, arg);
      i += 1;
    } else if (arg === '--ai-disclosure') options.aiDisclosure = true;
    else if (arg === '--yes') options.yes = true;
    else if (arg === '--owner-approved') options.ownerApproved = true;
    else if (arg === '--authorize') options.authorize = true;
    else throw new Error(`Unknown argument ${arg}`);
  }
  languagesOf(options.lang);
  if (options.trailer && !options.title) throw new Error('--trailer needs --title');
  if (!Object.values(PRIVACY).includes(options.privacy)) throw new Error(`--privacy must be one of ${Object.values(PRIVACY).join(', ')}`);
  if (options.privacy === PRIVACY.public && !options.ownerApproved) throw new Error('Public uploads wait for the owner\'s yes on the first (unlisted) video: pass --owner-approved only after it is recorded in the slice file.');
  return options;
}

/** `all` or a comma list, trimmed; blank entries dropped and a code outside LANGUAGES refused. */
export function languagesOf(lang) {
  if (lang === 'all') return LANGUAGES;
  const codes = lang.split(',').map((code) => code.trim()).filter(Boolean);
  const unknown = codes.filter((code) => !LANGUAGES.includes(code));
  if (!codes.length || unknown.length) throw new Error(`--lang must be "all" or codes from ${LANGUAGES.join(', ')}${unknown.length ? ` (unknown: ${unknown.join(', ')})` : ''}`);
  return codes;
}

export function plan(options) {
  return languagesOf(options.lang).map((language) => {
    const dir = resolve(options.out, options.book, language);
    const files = { video: join(dir, 'video.mp4'), thumbnail: join(dir, 'thumbnail.jpg'), meta: join(dir, 'meta.json'), check: join(dir, CHECK_FILE) };
    const meta = existsSync(files.meta) ? JSON.parse(readFileSync(files.meta, 'utf8')) : null;
    const body = meta && insertBody(meta, { privacy: options.privacy, containsSyntheticMedia: options.aiDisclosure });
    return { language, dir, video: files.video, thumbnail: files.thumbnail, meta, playlist: playlistTitle(language), body, refusal: refusalOf(files, meta) };
  });
}

/** Why this language must not go up (null = fine): a missing file, or no passing, non-sample render check next to the video. */
export function refusalOf(files, meta) {
  const missing = Object.entries({ video: files.video, thumbnail: files.thumbnail, 'meta.json': files.meta }).filter(([, path]) => !existsSync(path)).map(([name]) => name);
  if (missing.length) return `missing ${missing.join(', ')}`;
  if (!existsSync(files.check)) return `no ${CHECK_FILE}: render this video again`;
  const check = JSON.parse(readFileSync(files.check, 'utf8'));
  if (!check.pass) return 'its render check did not PASS';
  if (check.sample) return `it is a SAMPLE render (first ${check.maxPages} pages)`;
  return meta ? null : 'missing meta.json';
}

function readRecord(file) {
  return existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : {};
}

/** SHA-256 of the video file's bytes: the record's identity for "this exact video is already up". */
export async function videoHash(file) {
  const hash = createHash('sha256');
  for await (const chunk of createReadStream(file)) hash.update(chunk);
  return hash.digest('hex');
}

const fileHash = (file) => createHash('sha256').update(readFileSync(file)).digest('hex');

/** SHA-256 of meta.json and of thumbnail.jpg: the record's identity for "this title/description/tags" and "this thumbnail" being the ones on YouTube. */
export function sidecarHashes(item) {
  return { meta: fileHash(join(item.dir, 'meta.json')), thumb: fileHash(item.thumbnail) };
}

/**
 * An uploaded video whose meta.json or thumbnail.jpg changed since it went up (hash differs from the record's; a record from before
 * these hashes existed has none, so it is applied once): videos.update (snippet) and/or thumbnails.set, 50 quota units each,
 * recorded after each. Returns the names changed ([] = nothing to do).
 */
export async function applyChanges(auth, item, entry, save) {
  const changed = [];
  if (entry.metaHash !== item.hashes.meta) {
    await updateSnippet(auth, entry.id, item.body.snippet);
    entry.metaHash = item.hashes.meta;
    save();
    changed.push('title/description/tags');
  }
  if (entry.thumbHash !== item.hashes.thumb) {
    await setThumbnail(auth, entry.id, item.thumbnail);
    entry.thumbHash = item.hashes.thumb;
    entry.thumbnail = true;
    save();
    changed.push('thumbnail');
  }
  return changed;
}

/**
 * The record entry to work on for a language, keyed on the video's content hash. Same hash: the entry carries on (done = skipped,
 * half done = resumed). A half-done entry (id, not done) keeps its id and is finished from it even when the hash differs: a
 * re-render never makes a second upload. A different hash on a done entry (a re-rendered video, or an entry from before hashes
 * were stored): a fresh entry, and `replaced` names the old video, which stays on the channel until the owner deletes it by hand.
 * Never an upload without a line.
 */
export function entryFor(record, language, hash) {
  const old = record[language];
  if (!old || !old.id || old.hash === hash || !old.done) { // a half-done video (id, not done) is finished from its id: a re-render never makes a second upload
    record[language] = { ...(old ?? {}), hash };
    return { entry: record[language], replaced: null };
  }
  record[language] = { hash };
  return { entry: record[language], replaced: old.id };
}

const READBACK_TRIES = 4;
const READBACK_PAUSE_MS = 1500;
const sleepMs = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

/** playlistItems.list can lag the insert: the membership is read back a few times with a short pause before it counts as missing. */
export async function listedAfterAdd(auth, playlistId, videoId, pause = sleepMs) {
  for (let attempt = 1; attempt <= READBACK_TRIES; attempt++) {
    if (await playlistHasVideo(auth, playlistId, videoId)) return true;
    if (attempt < READBACK_TRIES) await pause(READBACK_PAUSE_MS);
  }
  return false;
}

const NEW_PLAYLIST_TRIES = 6;
const NEW_PLAYLIST_PAUSE_MS = 5000;

/** A playlist created a moment ago can answer 404 `playlistNotFound` on its first list or insert (live run 2026-12-07, the German playlist: the whole run stopped). Retries that one answer a few times with a pause; any other error, and the last 404, is thrown. */
export async function whileNew(call, pause = sleepMs) {
  for (let attempt = 1; ; attempt++) {
    try { return await call(); } catch (error) {
      const lagging = error?.status === 404 && /playlistNotFound/.test(error.body ?? '');
      if (!lagging || attempt >= NEW_PLAYLIST_TRIES) throw error;
      console.log(`playlist not visible yet (attempt ${attempt} of ${NEW_PLAYLIST_TRIES}); waiting`);
      await pause(NEW_PLAYLIST_PAUSE_MS);
    }
  }
}

/** The playlist step; when it throws, the thumbnail error held back until after it is printed first, so neither failure is hidden. */
async function playlistStepKeepingThumbnailError(auth, item, privacy, videoId, thumbnailFailure) {
  try {
    return await playlistStep(auth, item, privacy, videoId);
  } catch (error) {
    if (thumbnailFailure) {
      console.log(`THUMBNAIL ALSO FAILED ${item.language} ${videoId}: ${thumbnailFailure.message}`);
      error.alsoThumbnailFailure = thumbnailFailure; // the two failures stay apart: uploadAll records the playlist error as its own and the thumbnail as its own (Slice 543 check 1-3)
    }
    throw error;
  }
}

/** The three steps run once each and are recorded after each, so a rerun never calls videos.insert twice and retries only what is missing. */
export async function uploadOne(auth, item, privacy, entry, save) {
  if (!entry.id) { entry.id = await uploadVideo(auth, item.video, item.body); entry.privacy = privacy; entry.metaHash = item.hashes?.meta; save(); }
  const thumbnailFailure = entry.thumbnail ? null : await thumbnailStep(auth, item, entry, save);
  if (!entry.playlist) { entry.playlist = await playlistStepKeepingThumbnailError(auth, item, privacy, entry.id, thumbnailFailure); save(); }
  if (thumbnailFailure) throw thumbnailFailure; // playlist is done; a rerun retries only the thumbnail
  const back = await readBack(auth, entry.id);
  console.log(`UPLOADED ${item.language} ${entry.id} ${JSON.stringify(back)}`);
  if (back.privacy !== privacy) throw new Error(`${item.language} ${entry.id}: asked for ${privacy}, YouTube shows ${back.privacy}`);
  entry.done = true;
  save();
}

/**
 * thumbnails.set. On success records it. On failure the API's own answer (status, reason, domain, message and the whole body) is
 * printed and kept in the record as `thumbnailError`, so the cause is read, not guessed (Slice 435 item 4: the first call answered
 * 403 "The thumbnail can't be set for the specified video"); a quota stop is rethrown as is. Returns the error to raise after the
 * playlist step, or null.
 */
export async function thumbnailStep(auth, item, entry, save) {
  try {
    await setThumbnail(auth, entry.id, item.thumbnail);
  } catch (error) {
    if (isQuotaExceeded(error)) throw error;
    const detail = apiErrorDetail(error);
    entry.thumbnailError = detail;
    save();
    console.log(`THUMBNAIL FAILED ${item.language} ${entry.id}: HTTP ${detail.status} reason=${detail.reason} domain=${detail.domain} message=${detail.message}\nresponse body: ${detail.body}`);
    error.thumbnailFailed = true; // uploadAll records it and carries on with the next language
    return error;
  }
  entry.thumbnail = true;
  entry.thumbHash = item.hashes?.thumb;
  delete entry.thumbnailError;
  save();
  return null;
}

/** Puts the video in its language's playlist: true when added, SKIPPED_PLAYLIST when the playlist is public and the video is not (it is added when the video is published). A video already listed is not inserted again (playlistItems.insert does not dedupe, so a rerun after a lagging read-back would double it); the membership is read back after the add. */
export async function playlistStep(auth, item, privacy, videoId, pause = sleepMs) {
  const playlistId = await ensurePlaylist(auth, item.playlist, item.language, privacy);
  if (!playlistId) {
    console.log(`PLAYLIST SKIPPED ${item.language}: "${item.playlist}" is public and ${videoId} is ${privacy}; it joins the playlist when it is made public.`);
    return SKIPPED_PLAYLIST;
  }
  if (!await whileNew(() => playlistHasVideo(auth, playlistId, videoId), pause)) await whileNew(() => addToPlaylist(auth, playlistId, videoId), pause);
  if (!await listedAfterAdd(auth, playlistId, videoId, pause)) throw new Error(`${videoId} was added to playlist ${playlistId} but playlistItems.list does not list it`);
  console.log(`PLAYLIST OK ${item.language}: ${videoId} is in "${item.playlist}" (${playlistId})`);
  return true;
}

/**
 * A rerun with --privacy public after the owner's yes: an already uploaded video that is not public yet is made public with
 * videos.update (never uploaded again), then joins its (now public) playlist if it was kept out of it. Returns true when it changed.
 */
export async function publishIfNeeded(auth, item, entry, save, pause = sleepMs) {
  const back = await readBack(auth, entry.id);
  if (back.privacy === PRIVACY.public) { entry.privacy = PRIVACY.public; save(); return false; }
  await setPrivacy(auth, entry.id, PRIVACY.public);
  if (entry.playlist !== true) {
    const playlistId = await ensurePlaylist(auth, item.playlist, item.language, PRIVACY.public);
    if (await whileNew(() => playlistHasVideo(auth, playlistId, entry.id), pause)) console.log(`PLAYLIST ALREADY ${item.language}: ${entry.id} is already in "${item.playlist}" (${playlistId}); not added again`);
    else await whileNew(() => addToPlaylist(auth, playlistId, entry.id), pause);
    entry.playlist = true;
  }
  const after = await readBack(auth, entry.id);
  if (after.privacy !== PRIVACY.public) throw new Error(`${item.language} ${entry.id}: made public, YouTube shows ${after.privacy}`);
  entry.privacy = PRIVACY.public;
  save();
  console.log(`PUBLISHED ${item.language} ${entry.id} (was ${back.privacy}) ${JSON.stringify(after)}`);
  return true;
}

function printDryRun(items, options) {
  for (const item of items) {
    console.log(`DRY RUN ${item.language}: ${item.refusal ? `REFUSED (${item.refusal})` : 'would upload'} ${item.video} as ${options.privacy}, then thumbnail and playlist "${item.playlist}"\n${JSON.stringify(item.body)}`);
  }
  console.log('Dry run only: nothing was sent. Add --yes to upload. A video already up whose meta.json or thumbnail.jpg changed gets videos.update / thumbnails.set (50 quota units each).');
}

/** One language: skip, publish (a done video asked for public), or upload/resume. */
async function handleItem(auth, item, options, entry, save) {
  if (!entry.done) return uploadOne(auth, item, options.privacy, entry, save);
  if (options.privacy === PRIVACY.public && entry.privacy !== PRIVACY.public && await publishIfNeeded(auth, item, entry, save)) return;
  const changed = await applyChanges(auth, item, entry, save);
  if (changed.length) console.log(`UPDATED ${item.language} ${entry.id}: ${changed.join(' and ')} changed since the upload and were sent to YouTube`);
  else console.log(`SKIP ${item.language}: this exact video is already up (${entry.id}), with its current title, description, tags and thumbnail`);
}

/** The stop line: the API quota resets at midnight Pacific time; the channel's upload limit (uploadLimitExceeded) is a different cap with no such reset time, so it says to wait and check YouTube Studio. */
export function quotaStopLine(kind, language, left, recordFile) {
  const cap = kind === 'uploadLimit'
    ? 'YouTube\'s upload limit for this channel is reached (not the API quota; it has no fixed reset time, check YouTube Studio)'
    : 'the daily YouTube API quota is used up (it resets at midnight Pacific time)';
  return `STOPPED at ${language}: ${cap}. Languages left: ${left.join(', ')}. What is up so far is in ${recordFile}; rerun later and it resumes.`;
}

/** Returns the languages NOT finished because the daily quota ran out (empty = all done). `report.failed` receives the languages whose update failed in this run. */
export async function uploadAll(items, options, auth = accessToken(), report = {}) {
  const refused = items.filter((i) => i.refusal);
  if (refused.length) throw new Error(`Nothing uploaded. Refused: ${refused.map((i) => `${i.language} (${i.refusal})`).join('; ')}`);
  const recordFile = join(resolve(options.out, options.book), UPLOADED_FILE);
  const record = readRecord(recordFile);
  const failed = [];
  const thumbnailFailed = [];
  const playlistFailed = [];
  report.failed = failed;
  const save = () => writeFileSync(recordFile, JSON.stringify(record, null, 2));
  for (const [index, item] of items.entries()) {
    item.hashes = sidecarHashes(item);
    const { entry, replaced } = entryFor(record, item.language, await videoHash(item.video));
    if (replaced) console.log(`REPLACED ${item.language}: the video changed since ${replaced} was uploaded; uploading it again as a NEW video. ${replaced} stays on the channel until you delete it.`);
    const wasDone = entry.done;
    try {
      await handleItem(auth, item, options, entry, save);
    } catch (error) {
      if (error.alsoThumbnailFailure) { // the thumbnail failed earlier in this language and the playlist step failed too (the thumbnail is already logged)
        failed.push(item.language);
        thumbnailFailed.push(item.language);
        if (!isQuotaExceeded(error)) {
          console.log(`PLAYLIST FAILED ${item.language} ${entry.id}: ${JSON.stringify(apiErrorDetail(error))}; the run goes on with the next language and fails at the end; a rerun retries the playlist and the thumbnail`);
          playlistFailed.push(item.language);
          continue;
        }
      }
      if (error.thumbnailFailed && !isQuotaExceeded(error)) { // the thumbnail of a new upload failed (already logged in full): the other languages still go on
        console.log(`THUMBNAIL RECORDED ${item.language} ${entry.id}: the run goes on with the next language and fails at the end; a rerun retries only the thumbnail`);
        failed.push(item.language);
        thumbnailFailed.push(item.language);
        continue;
      }
      if (!wasDone && !isQuotaExceeded(error)) throw error;
      if (!isQuotaExceeded(error)) { // an update of an uploaded video failed: the other languages still go on
        console.log(`UPDATE FAILED ${item.language} ${entry.id}: ${apiErrorDetail(error)}`);
        failed.push(item.language);
        continue;
      }
      const left = items.slice(index).map((i) => i.language);
      console.log(quotaStopLine(quotaKind(error), item.language, left, recordFile));
      const earlier = [];
      const updateFailedEarlier = failed.filter((language) => !thumbnailFailed.includes(language));
      if (updateFailedEarlier.length) earlier.push(`Updating ${updateFailedEarlier.join(', ')} failed earlier in this run (see UPDATE FAILED above)`);
      if (thumbnailFailed.length) earlier.push(`The thumbnail of ${thumbnailFailed.join(', ')} failed earlier in this run (see THUMBNAIL FAILED above)`);
      if (earlier.length) console.log(`${earlier.join('; ')}; fix the cause and rerun.`);
      return left;
    }
  }
  const updateFailed = failed.filter((language) => !thumbnailFailed.includes(language));
  const parts = [];
  if (updateFailed.length) parts.push(`Updating ${updateFailed.join(', ')} failed (see UPDATE FAILED above)`);
  if (playlistFailed.length) parts.push(`The playlist of ${playlistFailed.join(', ')} failed (see PLAYLIST FAILED above)`);
  if (thumbnailFailed.length) parts.push(`The thumbnail of ${thumbnailFailed.join(', ')} failed (see THUMBNAIL FAILED above)`);
  if (parts.length) throw new Error(`${parts.join('; ')}; the other languages were done. Fix the cause and rerun.`);
  return [];
}

export function exitCodeFor(left, failed) {
  if (!left.length) return 0;
  return failed.length ? EXIT_QUOTA_STOP_AFTER_FAILURE : EXIT_QUOTA_STOP;
}

const TRAILER_RECORD_SUFFIX = '.uploaded.json'; // <trailer video path>.uploaded.json: { hash, id, privacy, done }; next to the trailer, so a rerun of the same file never makes a second upload

/** Pure: the videos.insert body of a trailer (Slice 480 item 5): the given title and description, always made for kids, unlisted unless told otherwise. */
export function trailerBody(options) {
  return insertBody({ title: options.title, description: options.description, tags: ['Dino Reader', 'trailer', 'kids'], defaultLanguage: 'en', defaultAudioLanguage: 'en' }, { privacy: options.privacy, containsSyntheticMedia: options.aiDisclosure });
}

/** Uploads one trailer file through the same resumable loop as the books; returns the video id. A done record of the same bytes is a skip (no second upload). */
export async function uploadTrailer(auth, options, io = {}) {
  const log = io.log ?? console.log;
  const upload = io.uploadVideo ?? uploadVideo;
  const read = io.readBack ?? readBack;
  const video = resolve(options.trailer);
  if (!existsSync(video)) throw new Error(`--trailer: no file at ${video}`);
  const recordFile = video + TRAILER_RECORD_SUFFIX;
  const hash = await videoHash(video);
  const record = existsSync(recordFile) ? JSON.parse(readFileSync(recordFile, 'utf8')) : {};
  if (record.done && record.hash === hash) { log(`SKIP trailer: this exact video is already up (${record.id})`); return record.id; }
  const entry = { hash, id: record.hash === hash ? record.id : undefined, privacy: options.privacy };
  if (!entry.id) { entry.id = await upload(auth, video, trailerBody(options)); writeFileSync(recordFile, JSON.stringify(entry, null, 2)); }
  const back = await read(auth, entry.id);
  log(`UPLOADED trailer ${entry.id} ${JSON.stringify(back)}`);
  if (back.privacy !== options.privacy) throw new Error(`trailer ${entry.id}: asked for ${options.privacy}, YouTube shows ${back.privacy}`);
  entry.done = true;
  writeFileSync(recordFile, JSON.stringify(entry, null, 2));
  return entry.id;
}

async function uploadTrailerMain(options) {
  if (!options.yes) {
    console.log(`DRY RUN trailer: would upload ${resolve(options.trailer)} as ${options.privacy}, made for kids\n${JSON.stringify(trailerBody(options))}\nDry run only: nothing was sent. Add --yes to upload.`);
    return 0;
  }
  await uploadTrailer(accessToken(), options);
  return 0;
}

/** Returns the process exit code: 0 done, 2 when a quota stop left languages undone, 3 when that quota stop also followed a failed update. */
export async function main(argv) {
  const options = parseArgs(argv);
  if (options.authorize) { await authorize(); return 0; }
  if (options.trailer) return uploadTrailerMain(options);
  if (!options.out || !options.book) throw new Error('--out and --book are required');
  const items = plan(options);
  if (!options.yes) { printDryRun(items, options); return 0; }
  const report = {};
  const left = await uploadAll(items, options, undefined, report);
  return exitCodeFor(left, report.failed);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2)).then((code) => process.exit(code ?? 0), (error) => { console.error(error.message); process.exit(1); });
}
