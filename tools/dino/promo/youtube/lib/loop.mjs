// Slice 435 item 10: the one-loop-per-video run. Per video: render, check, upload (unlisted, made for kids, thumbnail, playlist), read
// back, record, then delete that language's folder, before the next video starts. Never two rendered-but-not-uploaded videos on disk.
// Pure orchestration: the real render/upload/delete calls are passed in (run.mjs), so the order is tested without Chrome or a network.

import { resolve, sep } from 'node:path';
import { videoMetadata } from './metadata.mjs';

export const WORK_ROOT = 'D:/ReadTheStupidText-worktrees/youtube-work/'; // item 10e: never a worktree's tmp/ (a cleanup session removes those)
export const BOOK_CACHE = '_book-cache'; // <work root>/_book-cache/<stem>/: pictures and the Chrome profile, made once per book (item 10c)
export const EXIT_UPLOAD_STOP = 2;

/** Item 10e: a work folder inside a `tmp` folder is refused (a cleanup session deletes those), whatever worktree it is in. */
export function assertWorkRoot(out) {
  if (resolve(out).split(sep).some((part) => part.toLowerCase() === 'tmp')) throw new Error(`--out ${out} is inside a tmp/ folder, which a cleanup session removes; use ${WORK_ROOT}`);
  return resolve(out);
}

export const videoKey = (stem, language) => `${stem}/${language}`;

/** Item 10c: where the files every language of a book shares live. */
export const bookCacheDir = (out, stem) => resolve(out, BOOK_CACHE, stem);

/** Item 10a: which (book, language) videos the channel already has, matched on the exact title videoMetadata makes for it. Returns Map key -> video id. */
export function matchUploads(uploads, stories, languages) {
  const byTitle = new Map(uploads.filter((u) => u.id).map((u) => [u.title, u.id]));
  const found = new Map();
  for (const story of stories) {
    for (const language of languages) {
      const id = byTitle.get(videoMetadata(story, language).title);
      if (id) found.set(videoKey(story.stem, language), id);
    }
  }
  return found;
}

/** Item 10d: skipped when the channel has it and the local cache does not say it is half done (a thumbnail or playlist still missing). */
export function alreadyUp(key, onChannel, cache) {
  if (!onChannel.has(key)) return false;
  const [stem, language] = key.split('/');
  const entry = cache?.[stem]?.[language];
  return !(entry && entry.id && !entry.done);
}

export function resumeLine(options) {
  return `resume: node run.mjs --out ${options.out} --book ${options.book} --lang ${options.lang} --yes`;
}

async function uploadOrFail(job, key, deps) {
  try {
    return await deps.upload(job);
  } catch (error) {
    deps.log(`INCOMPLETE ${key}: ${error.message}`);
    return { left: [], failed: true };
  }
}

/**
 * jobs: [{ stem, language, story }]. deps: { onChannel: Map, cache(stem) -> uploaded.json contents, render(job) -> { pass, line },
 * upload(job) -> { left: [languages not finished] }, removeDir(job), log }.
 * Returns { code, rendered, skipped, uploaded, failed }. Exit 2 = the upload limit stopped the loop; nothing more is rendered.
 */
export async function runLoop(jobs, options, deps) {
  const out = { code: 0, rendered: 0, skipped: 0, uploaded: 0, failed: 0 };
  for (const job of jobs) {
    const key = videoKey(job.stem, job.language);
    if (alreadyUp(key, deps.onChannel, { [job.stem]: deps.cache(job.stem) })) { deps.log(`SKIP ${key}: the channel already has it (${deps.onChannel.get(key)})`); out.skipped += 1; continue; }
    const result = await deps.render(job);
    out.rendered += 1;
    deps.log(result.line);
    if (!result.pass) { (result.problems ?? []).forEach((problem) => deps.log(`  problem ${key}: ${problem}`)); deps.removeDir(job); out.failed += 1; out.code = 1; continue; }
    const report = await uploadOrFail(job, key, deps);
    deps.removeDir(job);
    if (report.failed) { out.failed += 1; out.code = out.code || 1; continue; } // a thumbnail or playlist failure: the video is incomplete (its id is in the cache, a rerun finishes it), the run goes on
    if (report.left.length) { // item 10b: the limit is hit; the folder of the video that did not go up is already deleted, and nothing more is rendered
      deps.log(`STOPPED at ${key}: the upload limit is reached. Nothing more is rendered.`);
      deps.log(resumeLine(options));
      out.code = EXIT_UPLOAD_STOP;
      return out;
    }
    out.uploaded += 1;
  }
  return out;
}
