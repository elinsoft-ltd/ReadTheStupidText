// Slice 435 item 10: the one-loop-per-video run. Render a video, check it, upload it unlisted (made for kids, thumbnail, playlist),
// read it back, record it, delete its folder, then the next. The channel itself says what is already up, so a lost local file never
// makes a duplicate; a rerun skips every language the channel has; the upload limit (exit 2 of upload.mjs) stops the loop at once.
//
//   node run.mjs [--out <work folder>] [--book <stem,...>|all] [--lang <code,...>|all] [--yes]
//
// DRY RUN BY DEFAULT: without --yes it lists the videos it would make and touches nothing (no network, no render).
// The work folder defaults to WORK_ROOT (D:/ReadTheStupidText-worktrees/youtube-work/), never a worktree's tmp/.

import { existsSync, mkdirSync, readFileSync, rmSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { valueOf } from './lib/args.mjs';
import { WORK_ROOT, assertWorkRoot, bookCacheDir, matchUploads, runLoop } from './lib/loop.mjs';
import { LANGUAGES } from './lib/strings.mjs';
import { fetchFreeStories, stemOfId } from './lib/story.mjs';
import { PRIVACY, accessToken, listUploads } from './lib/youtube.mjs';
import { renderWithOneRetry } from './render.mjs';
import { UPLOADED_FILE, plan, uploadAll } from './upload.mjs';

const CONTENT_ROOT = fileURLToPath(new URL('../../../../content/dino/', import.meta.url));

export function parseArgs(argv) {
  const options = { out: WORK_ROOT, book: 'all', lang: 'all', yes: false };
  for (let i = 0; i < argv.length; i += 1) {
    const arg = argv[i];
    if (arg === '--yes') options.yes = true;
    else if (['--out', '--book', '--lang'].includes(arg)) { options[arg.slice(2)] = valueOf(argv, i, arg); i += 1; }
    else throw new Error(`Unknown argument ${arg}`);
  }
  options.out = assertWorkRoot(options.out);
  return options;
}

const listOf = (value, all) => (value === 'all' ? all : value.split(',').map((v) => v.trim()).filter(Boolean));

export function jobsOf(options, stories) {
  const books = listOf(options.book, stories.map((s) => s.stem)).map((stem) => stories.find((s) => s.stem === stem) ?? (() => { throw new Error(`${stem} is not a free book now; free: ${stories.map((s) => s.stem).join(', ')}`); })());
  return books.flatMap((story) => listOf(options.lang, LANGUAGES).map((language) => ({ stem: story.stem, language, story })));
}

function readCache(out, stem) {
  const file = join(out, stem, UPLOADED_FILE);
  return existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : {};
}

function realDeps(options, onChannel) {
  const uploadOptions = (job) => ({ out: options.out, book: job.stem, lang: job.language, privacy: PRIVACY.unlisted, aiDisclosure: false });
  return {
    onChannel,
    cache: (stem) => readCache(options.out, stem),
    log: console.log,
    render: (job) => { mkdirSync(bookCacheDir(options.out, job.stem), { recursive: true }); return renderWithOneRetry({ story: job.story, language: job.language, outRoot: options.out, contentRoot: CONTENT_ROOT, cacheDir: bookCacheDir(options.out, job.stem) }); },
    upload: async (job) => ({ left: await uploadAll(plan(uploadOptions(job)), uploadOptions(job)) }),
    removeDir: (job) => rmSync(join(options.out, job.stem, job.language), { recursive: true, force: true }),
  };
}

export async function main(argv) {
  const options = parseArgs(argv);
  const stories = (await fetchFreeStories()).map((s) => ({ ...s, stem: stemOfId(CONTENT_ROOT, s.id) }));
  const jobs = jobsOf(options, stories);
  if (!options.yes) {
    for (const job of jobs) console.log(`DRY RUN ${job.stem}/${job.language}: would render, upload unlisted, then delete ${join(options.out, job.stem, job.language)}`);
    console.log(`Dry run only: nothing was rendered or sent (work folder ${options.out}). Add --yes to run.`);
    return 0;
  }
  const onChannel = matchUploads(await listUploads(accessToken()), stories, listOf(options.lang, LANGUAGES));
  console.log(`the channel already has ${onChannel.size} of the videos asked for`);
  const result = await runLoop(jobs, options, realDeps(options, onChannel));
  console.log(`done: ${result.uploaded} uploaded, ${result.skipped} skipped (already on the channel), ${result.failed} failed the render check`);
  return result.code;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2)).then((code) => process.exit(code ?? 0), (error) => { console.error(error.message); process.exit(1); });
}
