// Slice 435 item 7: the channel's own settings through the YouTube Data API (context7 /websites/developers_google_youtube:
// channels.update with part=brandingSettings / part=status, channelBanners.insert then brandingSettings.image.bannerExternalUrl;
// the banner must be 16:9, at least 2048x1152, 2560x1440 recommended). The API has no call for the channel picture or the About
// links: those two are the owner's Studio steps (README, Channel set-up).

import { readFileSync } from 'node:fs';
import { SITE_ADDRESS, SITE_URL } from './frame.mjs';
import { call } from './youtube.mjs';

const API = 'https://www.googleapis.com/youtube/v3';
const UPLOAD_API = 'https://www.googleapis.com/upload/youtube/v3';
export const CHANNEL_LANGUAGE = 'en';
export const CHANNEL_NAME = 'Dino: Kids Books & Stories';
export const BANNER_WIDTH = 2560;
export const BANNER_HEIGHT = 1440;
export const CHANNEL_DESCRIPTION = `Read-aloud picture books for children aged 1 to 9, in 15 languages. Each sentence lights up as it is read.\n\nMade by Elinsoft. More stories wait in the Dino app, where you can record your own voice for any character.\n${SITE_URL}`;
export const CHANNEL_KEYWORDS = ['kids stories', 'read aloud', 'bedtime stories', 'picture books', 'Dino Reader'];

/** Pure: the keywords string the API wants: space separated, a phrase with a space in quotes. */
export function keywordsString(keywords = CHANNEL_KEYWORDS) {
  return keywords.map((k) => (/\s/.test(k) ? `"${k}"` : k)).join(' ');
}

/** Pure: the channels.update body for part=brandingSettings. The call deletes any property it omits, so everything the channel already has is sent back (guide: image properties must match the current settings). */
export function brandingBody(channel, { bannerUrl = null } = {}) {
  const current = channel.brandingSettings ?? {};
  const body = {
    id: channel.id,
    brandingSettings: {
      ...current,
      channel: { ...current.channel, description: CHANNEL_DESCRIPTION, keywords: keywordsString(), defaultLanguage: CHANNEL_LANGUAGE },
    },
  };
  if (bannerUrl) body.brandingSettings.image = { ...current.image, bannerExternalUrl: bannerUrl };
  return body;
}

/** Pure: the channels.update body for part=status (channel-level made for kids). */
export function statusBody(channel) {
  return { id: channel.id, status: { selfDeclaredMadeForKids: true } };
}

/** The safe area every device shows, in CSS px of the 1280 x 720 banner page (1546 x 423 at 2x is 773 x 211 here), centred. */
export const BANNER_SAFE_WIDTH = 773;
export const BANNER_SAFE_HEIGHT = 211;

/** Pure: the banner's HTML at 1280 x 720 CSS pixels (captured at 2x = 2560 x 1440): the dino icon and the channel name, in a box no wider than the 773 x 211 safe area at the page centre (the id `box` is measured by the render check). */
export function bannerHtml(iconUrl) {
  return `<!doctype html><html lang="en"><head><meta charset="utf-8"><style>*{margin:0;padding:0;box-sizing:border-box}html,body{width:1280px;height:720px;overflow:hidden;background:#f6efe0;color:#2b2540;font-family:'Segoe UI','Trebuchet MS','Arial',sans-serif}body{display:flex;align-items:center;justify-content:center}#box{display:flex;align-items:center;gap:22px;max-width:${BANNER_SAFE_WIDTH - 40}px;max-height:${BANNER_SAFE_HEIGHT - 40}px}img{height:110px;width:110px;border-radius:26px;flex:none}.name{font-size:38px;font-weight:800;line-height:1.1;white-space:nowrap}.tag{margin-top:8px;font-size:19px;font-weight:600;opacity:.75;white-space:nowrap}</style></head><body><div id="box"><img src="${iconUrl}"><div><div class="name">${CHANNEL_NAME.replace('&', '&amp;')}</div><div class="tag">Read-aloud stories in 15 languages &middot; <span dir="ltr">${SITE_ADDRESS}</span></div></div></div></body></html>`;
}

/** Pure: what is wrong on the channel as read back after the write; empty when the description, banner and kids flag all took. */
export function readBackProblems(channel) {
  const problems = [];
  if (channel.brandingSettings?.channel?.description !== CHANNEL_DESCRIPTION) problems.push('description DIFFERS');
  if (!channel.brandingSettings?.image?.bannerExternalUrl) problems.push('banner MISSING');
  if (channel.status?.selfDeclaredMadeForKids !== true) problems.push(`selfDeclaredMadeForKids is ${channel.status?.selfDeclaredMadeForKids}, expected true`);
  return problems;
}

export async function getChannel(auth) {
  const json = await (await call(auth, 'GET', `${API}/channels?part=id,snippet,brandingSettings,status&mine=true`)).json();
  const channel = json.items?.[0];
  if (!channel) throw new Error('channels.list mine=true returned no channel');
  return channel;
}

/** channelBanners.insert (step 1 of 3): uploads the image, returns the url to put in brandingSettings.image.bannerExternalUrl. */
export async function uploadBanner(auth, pngFile) {
  const response = await call(auth, 'POST', `${UPLOAD_API}/channelBanners/insert`, readFileSync(pngFile), { 'Content-Type': 'image/png' });
  const url = (await response.json()).url;
  if (!url) throw new Error('channelBanners.insert gave no url');
  return url;
}

export async function updateBranding(auth, body) {
  await call(auth, 'PUT', `${API}/channels?part=brandingSettings`, JSON.stringify(body), { 'Content-Type': 'application/json' });
}

export async function updateStatus(auth, body) {
  await call(auth, 'PUT', `${API}/channels?part=status`, JSON.stringify(body), { 'Content-Type': 'application/json' });
}
