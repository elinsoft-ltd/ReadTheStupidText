// Slice 435 item 7: channel set-up by API (description, keywords, banner, made for kids). DRY RUN BY DEFAULT: without --yes it
// opens no connection and prints what it would send.
//
//   node channel.mjs --out <folder> [--yes]
//
// Not by API (YouTube has no call for them; the owner's Studio steps): the channel picture (the dino icon) and the About links.

import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';
import { valueOf } from './lib/args.mjs';
import { BANNER_HEIGHT, BANNER_WIDTH, bannerHtml, brandingBody, getChannel, readBackProblems, statusBody, updateBranding, updateStatus, uploadBanner, CHANNEL_DESCRIPTION } from './lib/channel.mjs';
import { screenshot } from './lib/tools.mjs';
import { accessToken } from './lib/youtube.mjs';

const ICON = fileURLToPath(new URL('../../../../src/Dino/Branding/dino-icon-full.png', import.meta.url));
const SCALE = 2;
const READ_BACK_DELAY_MS = 10 * 1000;

export function parseArgs(argv) {
  const options = { out: null, yes: false };
  for (let i = 0; i < argv.length; i += 1) {
    if (argv[i] === '--out') { options.out = valueOf(argv, i, '--out'); i += 1; } else if (argv[i] === '--yes') options.yes = true;
    else throw new Error(`Unknown argument ${argv[i]}`);
  }
  if (!options.out) throw new Error('--out <folder> is required');
  return options;
}

function renderBanner(out) {
  if (!existsSync(ICON)) throw new Error(`The dino icon is missing: ${ICON}`);
  const dir = resolve(out, 'channel');
  mkdirSync(dir, { recursive: true });
  const html = join(dir, 'banner.html');
  const png = join(dir, 'banner.png');
  writeFileSync(html, bannerHtml(pathToFileURL(ICON).href));
  screenshot(html, png, { cssWidth: BANNER_WIDTH / SCALE, cssHeight: BANNER_HEIGHT / SCALE, scale: SCALE, profileDir: join(dir, 'chrome-profile') });
  return png;
}

export async function main(argv) {
  const options = parseArgs(argv);
  const banner = renderBanner(options.out);
  if (!options.yes) {
    console.log(`DRY RUN: would upload ${banner} (${BANNER_WIDTH}x${BANNER_HEIGHT}), set the description, keywords and default language, and mark the channel made for kids.\n${CHANNEL_DESCRIPTION}\nAdd --yes to send.`);
    return 0;
  }
  const auth = accessToken();
  const channel = await getChannel(auth);
  const bannerUrl = await uploadBanner(auth, banner);
  await updateBranding(auth, brandingBody(channel, { bannerUrl }));
  console.log(`CHANNEL BRANDING OK ${channel.id}: description, keywords, banner`);
  await updateStatus(auth, statusBody(channel));
  await new Promise((done) => setTimeout(done, READ_BACK_DELAY_MS)); // the channel resource lags a write by a few seconds (first live run, 2026-12-07: the immediate read-back still showed the old text)
  const after = await getChannel(auth);
  const problems = readBackProblems(after);
  console.log(`CHANNEL READ-BACK: description ${after.brandingSettings?.channel?.description === CHANNEL_DESCRIPTION ? 'matches' : 'DIFFERS'}, banner ${after.brandingSettings?.image?.bannerExternalUrl ? 'set' : 'MISSING'}, madeForKids ${after.status?.madeForKids}, selfDeclaredMadeForKids ${after.status?.selfDeclaredMadeForKids}`);
  if (problems.length) throw new Error(`CHANNEL READ-BACK FAILED ${channel.id}: ${problems.join('; ')}`);
  return 0;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2)).then((code) => process.exit(code ?? 0), (error) => { console.error(error.message); process.exit(1); });
}
