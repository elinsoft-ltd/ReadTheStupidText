#!/usr/bin/env node
/**
 * Builds the Microsoft Store listing JSON for one app from the committed listing files (Slice 374, items 4 and 5).
 * store-submit.yml runs it before `msstore publish`, so every release carries the current listing text.
 * Pure parsing lives in exported functions (store-listings.test.mjs); the CLI only reads files and prints JSON.
 *
 * Sources: RTST `docs/store-listings/<lang>.md`, Dino `docs/store-listings/dino/<lang>.md`. The 13 languages
 * added by Slice 374 are built for both apps, plus `de` for RTST (Slice 193; an existing Partner Center RTST German listing is replaced by `de.md`,
 * the user approved that text 2026-11-01) and `en` (Slice 291 item 3: the stale Partner Center RTST English is replaced by `en.md`),
 * and, for Dino only, it, pl, uk, ko, tr, ro and hi (Slice 732; `DINO_ONLY_LANGUAGES`). Dino's en and de were pushed by hand earlier, so their text is left exactly as
 * the Store has it (the output never names them); only their titles are sent (Slice 762: the English `publicName` of
 * tools/dino/public-name.json on every en-* listing, the German title of de.md on the existing German listing).
 * Layouts: most files use one-line labels (`Short description (...): text`). Dino's seven new files hold one `## Microsoft Store (`xx-xx`)` section
 * (`Title:`, `Short description`, `Search terms`, `Description (...):` and a `Feature lines` line that is not part of the text), which parseDino reads as a fallback. RTST `de.md` is sectioned: headings are
 * matched by prefix ("Short description", "Search terms", "Long description", "Microsoft Store only"), search terms are numbered
 * lines (`1. term`); renaming a heading or using another list style fails the build with "missing ..." for that language.
 *
 * Usage: node store-listings.mjs --app rtst|dino [--root <repo root>] [--out <file>] [--submission <file>]
 * With --submission (the JSON `msstore submission get` printed) the output is that whole submission with the listings merged in, ready for
 * `msstore submission update --payload`; without it the output is just { listings }.
 * store-submit.yml runs it once without --submission BEFORE `msstore publish --noCommit` (a bad listing file then fails before any draft
 * exists) and once with --submission after it (best-effort there: a failure only logs a warning).
 * Exit 1 with every problem listed when a file is missing a field or a text is over a Partner Center limit.
 */
import { readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

export const APPS = { rtst: 'rtst', dino: 'dino' };

/** Dino's website on every Store listing (owner, 2026-12-02: elinsoft.co.uk/dino instead of dinoreader.sirous.uk); RTST has none. */
export const DINO_WEBSITE_URL = 'https://elinsoft.co.uk/dino';

/** Repo language file stem -> Partner Center listing language code (lower-case, as the submission API names them). */
export const LANGUAGES = {
  ar: 'ar', zh: 'zh-cn', da: 'da', nl: 'nl', fa: 'fa', fi: 'fi', fr: 'fr',
  ja: 'ja', nb: 'nb', pt: 'pt-br', ru: 'ru', es: 'es', sv: 'sv',
};

/**
 * The seven languages only Dino has (Slice 664, 732): their files use the `## Microsoft Store (`xx-xx`)` layout that parseDino reads as a fallback.
 * Bare codes, so findListingKey finds an existing listing in either form (`it` or `it-it`). All seven are bare codes among the supported Store languages
 * (read 2026-12-30: https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements); the submission API page does not state which form a `listings` key takes.
 */
export const DINO_ONLY_LANGUAGES = { it: 'it', pl: 'pl', uk: 'uk', ko: 'ko', tr: 'tr', ro: 'ro', hi: 'hi' };

/** Read The Stupid Text also carries German (Slice 193) and English (Slice 291 item 3): their `de.md` and `en.md` use headed sections instead of one-line labels, which parseRtst reads as a fallback. Dino's German and English text were pushed by hand and stay out; their titles alone are sent by mergeListings (Slice 762). Dino also gets the seven new languages, RTST never. */
export function languagesFor(app) {
  if (app === APPS.rtst) return { ...LANGUAGES, de: 'de', en: 'en' };
  return { ...LANGUAGES, ...DINO_ONLY_LANGUAGES };
}

export const LIMITS = { title: 200, shortDescription: 1000, description: 10000, keywords: 7, keywordLength: 30, keywordWords: 21 };

const RTST_TITLE = 'Read The Stupid Text';
const STORE_NAME = 'Microsoft Store';

/** The text after the first `<label prefix> ...:` line, trimmed; undefined when no such line. */
export function labelValue(text, prefix) {
  const re = new RegExp(`^(?:${prefix})[^\\n]*?\\):[ \\t]*(.+)$`, 'm');
  const m = re.exec(text);
  return m ? m[1].trim() : undefined;
}

/** The body of the `## <heading starts with>` section, up to the next `## ` heading or the end of the file. */
export function sectionBody(text, headingStart) {
  const lines = text.replace(/\r\n/g, '\n').split('\n');
  const start = lines.findIndex((l) => l.startsWith('## ') && l.slice(3).startsWith(headingStart));
  if (start < 0) return undefined;
  const rest = lines.slice(start + 1);
  const end = rest.findIndex((l) => l.startsWith('## '));
  return (end < 0 ? rest : rest.slice(0, end)).join('\n').trim();
}

export function splitTerms(line) {
  return line.split(';').map((t) => t.trim()).filter(Boolean);
}

/** The sectioned layout (`## Short description (...)` then the line): its first non-empty line. */
function sectionFirstLine(text, headingStart) {
  const body = sectionBody(text, headingStart);
  return body?.split('\n').map((l) => l.trim()).find(Boolean);
}

/** The sectioned layout's search terms, one per line: `1. vorlesen`, `1) vorlesen` or `- vorlesen`; a trailing `(note)` is dropped. */
function sectionTerms(text) {
  const body = sectionBody(text, 'Search terms');
  if (!body) return undefined;
  const terms = body.split('\n').map((l) => /^(?:\d+[.)]|[-*])\s+(.+)$/.exec(l.trim())?.[1].replace(/\s*\([^)]*\)\s*$/, '').trim()).filter(Boolean);
  return terms.length ? terms : undefined;
}

export function parseRtst(text) {
  const long = sectionBody(text, 'Long description');
  const note = sectionBody(text, 'Microsoft Store only');
  const short = labelValue(text, 'Short description') ?? sectionFirstLine(text, 'Short description');
  const terms = labelValue(text, 'Search terms');
  return {
    title: RTST_TITLE,
    shortDescription: short,
    description: short && long && note ? `${short}\n\n${long}\n\n${note}` : undefined,
    keywords: terms ? splitTerms(terms) : sectionTerms(text),
  };
}

/** The description of the `## Microsoft Store (`xx-xx`)` section: the lines after `Description (...):` up to the `Feature lines` line (Microsoft only, not part of the text). */
function microsoftSectionDescription(section) {
  const lines = section.split('\n');
  const start = lines.findIndex((l) => /^Description \([^\n]*\):\s*$/.test(l));
  if (start < 0) return undefined;
  const rest = lines.slice(start + 1);
  const end = rest.findIndex((l) => l.startsWith('Feature lines'));
  return (end < 0 ? rest : rest.slice(0, end)).join('\n').trim() || undefined;
}

/** The layout of Slice 664's seven files: one `## Microsoft Store (`it-it`)` section with `Title:`, `Short description (...)`, `Search terms (...)` and `Description (...):` lines. Reads that section and nothing outside it. */
function parseDinoMicrosoftSection(section) {
  const terms = labelValue(section, 'Search terms');
  return {
    title: /^Title:[ \t]*(.+)$/m.exec(section)?.[1].trim(),
    shortDescription: labelValue(section, 'Short description'),
    description: microsoftSectionDescription(section),
    keywords: terms ? splitTerms(terms) : undefined,
  };
}

export function parseDino(text) {
  const section = sectionBody(text, 'Microsoft Store (`');
  if (section !== undefined && labelValue(text, 'Microsoft search terms') === undefined) return parseDinoMicrosoftSection(section);
  const body = sectionBody(text, 'Description');
  const terms = labelValue(text, 'Microsoft search terms');
  return {
    title: labelValue(text, 'Title'),
    shortDescription: labelValue(text, 'Play short description'),
    description: body ? body.replaceAll('Google Play', STORE_NAME) : undefined,
    keywords: terms ? splitTerms(terms) : undefined,
  };
}

function wordCount(terms) {
  return terms.join(' ').split(/\s+/).filter(Boolean).length;
}

/** Problems with one parsed listing (missing field or over a Partner Center limit); empty when fine. */
export function validateListing(l) {
  const out = [];
  for (const f of ['title', 'shortDescription', 'description', 'keywords']) {
    if (!l[f] || (Array.isArray(l[f]) && l[f].length === 0)) out.push(`missing ${f}`);
  }
  if (out.length) return out;
  if (l.title.length > LIMITS.title) out.push(`title is ${l.title.length} chars (max ${LIMITS.title})`);
  if (l.shortDescription.length > LIMITS.shortDescription) out.push(`short description is ${l.shortDescription.length} chars (max ${LIMITS.shortDescription})`);
  if (l.description.length > LIMITS.description) out.push(`description is ${l.description.length} chars (max ${LIMITS.description})`);
  if (l.keywords.length > LIMITS.keywords) out.push(`${l.keywords.length} search terms (max ${LIMITS.keywords})`);
  if (wordCount(l.keywords) > LIMITS.keywordWords) out.push(`search terms hold ${wordCount(l.keywords)} words (max ${LIMITS.keywordWords})`);
  for (const k of l.keywords) if (k.length > LIMITS.keywordLength) out.push(`search term "${k}" is ${k.length} chars (max ${LIMITS.keywordLength})`);
  return out;
}

/** One Partner Center listing entry: the submission API's `baseListing` fields we own. Nothing else (features, images, release notes) is named, so the Store keeps them. */
export function toBaseListing(l) {
  return { baseListing: { title: l.title, shortDescription: l.shortDescription, description: l.description, keywords: l.keywords } };
}

/**
 * Builds { listings, errors } from a reader `read(stem) -> text | undefined`.
 * `listings` maps Partner Center language code -> entry; `errors` lists every problem with its language.
 */
export function buildListings(app, read) {
  const parse = app === APPS.dino ? parseDino : parseRtst;
  const listings = {};
  const errors = [];
  for (const [stem, code] of Object.entries(languagesFor(app))) {
    const text = read(stem);
    if (text === undefined) { errors.push(`${stem}: file not found`); continue; }
    const listing = parse(text);
    const problems = validateListing(listing);
    problems.forEach((p) => errors.push(`${stem}: ${p}`));
    if (problems.length === 0) listings[code] = toBaseListing(listing);
  }
  return { listings, errors };
}

/** The key of `obj` equal to `name` ignoring case, else undefined (the CLI prints PascalCase, the API docs camelCase). */
function keyIgnoringCase(obj, name) {
  return Object.keys(obj).find((k) => k.toLowerCase() === name.toLowerCase());
}

function getOrCreate(obj, name) {
  const key = keyIgnoringCase(obj, name) ?? name;
  if (obj[key] === undefined || obj[key] === null) obj[key] = {};
  return obj[key];
}

function setField(obj, name, value) {
  obj[keyIgnoringCase(obj, name) ?? name] = value;
}

/**
 * Merges built listings into the submission JSON that `msstore submission get` printed, and returns the new submission.
 * Only Title, ShortDescription, Description and Keywords of each built language change, plus, when `websiteUrl` is given (Dino only),
 * the website of every existing listing, built or not; every other field (pricing, packages, images, features, release notes) and every
 * language not built (Dino's en and de; RTST builds de and en) is kept exactly, except that `titles` (Dino only, Slice 762) sets the Title of every existing en* listing and of the German one;
 * `log` then names those titles as read and as sent. Refuses a submission without Pricing.PriceId, as
 * `msstore submission update` does, so a bad read can never reset the app's price. Property names follow the casing already present.
 */
export function mergeListings(submission, built, websiteUrl, titles, mode = MODES.full) {
  const merged = structuredClone(submission);
  const pricing = merged.Pricing ?? merged.pricing;
  const priceId = pricing && (pricing.PriceId ?? pricing.priceId);
  if (!priceId) throw new Error('The submission has no Pricing.PriceId; refusing to update it');
  const cased = merged.Pricing ? (n) => n : (n) => n[0].toLowerCase() + n.slice(1);
  const listings = getOrCreate(merged, cased('Listings'));
  const warnings = [];
  const leftOut = [];
  for (const [code, entry] of Object.entries(built)) {
    const target = listingWanted(mode, listings, code) ? listingTarget(listings, code, cased, warnings) : undefined;
    if (target) writeBaseListing(target, entry.baseListing, cased);
    else leftOut.push(code);
    if (target && code === 'en') warnOtherEnglish(Object.keys(listings), warnings);
  }
  if (websiteUrl) setWebsiteOnEveryListing(listings, websiteUrl, cased);
  if (titles) setTitlesOnly(listings, titles, cased, warnings);
  return { submission: merged, warnings, leftOut, log: titleLog(submission[keyIgnoringCase(submission, 'Listings') ?? 'Listings'] ?? {}, listings, titles) };
}

/** Slice 783: how much of the text one update sends. `full`: everything built; `existing`: only languages the draft already lists; `titles`: no built text, only the title pass. */
export const MODES = { full: 'full', existing: 'existing', titles: 'titles' };

function listingWanted(mode, listings, code) {
  if (mode === MODES.titles) return false;
  return mode !== MODES.existing || findListingKey(Object.keys(listings), code) !== undefined;
}

/** Slice 762: sets only the title of every existing en and en-* listing (titles.en) and of the existing German listing (titles.de); creates nothing and changes nothing else. */
function setTitlesOnly(listings, titles, cased, warnings) {
  const keys = Object.keys(listings);
  const targets = [];
  if (titles.en) keys.filter((k) => k.toLowerCase().split('-')[0] === 'en').forEach((k) => targets.push([k, titles.en]));
  const de = titles.de && findListingKey(keys, 'de');
  if (de) targets.push([de, titles.de]);
  const done = [];
  for (const [key, title] of targets) {
    const listing = listings[key];
    const baseKey = listing && typeof listing === 'object' ? keyIgnoringCase(listing, cased('BaseListing')) : undefined;
    const base = baseKey === undefined ? undefined : listing[baseKey];
    if (base && typeof base === 'object') { setField(base, cased('Title'), title); done.push(key); }
  }
  if (!done.some((k) => k.toLowerCase().startsWith('en'))) warnings.push('title: no English listing took the title');
  if (!done.some((k) => k.toLowerCase().startsWith('de'))) warnings.push('title: no German listing took the title');
}

function titleOf(listings, key) {
  const listing = listings?.[key];
  const baseKey = listing && typeof listing === 'object' ? keyIgnoringCase(listing, 'BaseListing') : undefined;
  const base = baseKey === undefined ? undefined : listing[baseKey];
  const titleKey = base && typeof base === 'object' ? keyIgnoringCase(base, 'Title') : undefined;
  return titleKey === undefined ? undefined : base[titleKey];
}

/** Log lines (titles only) for every en*, de* and zh* listing: the title as the draft read and as the merged payload sends it. Only when the title pass is on. */
function titleLog(before, after, titles) {
  if (!titles) return [];
  return Object.keys(after)
    .filter((k) => ['en', 'de', 'zh'].includes(k.toLowerCase().split('-')[0]))
    .map((k) => `title ${k}: read ${JSON.stringify(titleOf(before, k) ?? null)}, sent ${JSON.stringify(titleOf(after, k) ?? null)}`);
}

/** Slice 762: Dino's English title (publicName) and German title (the `## Title` section of de.md); `errors` names each one that is missing or empty. */
export function dinoTitles(publicNameJson, deText) {
  const errors = [];
  let en;
  let unreadable = false;
  try { en = JSON.parse(publicNameJson ?? '')?.publicName; } catch { unreadable = publicNameJson !== undefined; }
  if (typeof en !== 'string' || !en.trim()) { errors.push(unreadable ? 'en: tools/dino/public-name.json is not valid JSON' : 'en: missing publicName in tools/dino/public-name.json'); en = undefined; }
  if (en && en.trim().length > LIMITS.title) { errors.push(`en: the public name is longer than ${LIMITS.title} characters`); en = undefined; }
  const de = deText === undefined ? undefined : sectionBody(deText, 'Title')?.split('\n').map((l) => l.trim()).find(Boolean);
  if (!de) errors.push('de: missing title under the Title heading of de.md');
  if (de && de.length > LIMITS.title) errors.push(`de: the title is longer than ${LIMITS.title} characters`); // Slice 780: the limit holds for the German title too
  return { titles: { en: en?.trim(), de }, errors };
}

/** Sets the website of every listing in the submission, built or not (the Store keeps one website per language). */
function setWebsiteOnEveryListing(listings, websiteUrl, cased) {
  for (const listing of Object.values(listings)) {
    const key = listing && typeof listing === 'object' ? keyIgnoringCase(listing, cased('BaseListing')) : undefined;
    const base = key === undefined ? undefined : listing[key];
    if (base && typeof base === 'object') setField(base, cased('WebsiteUrl'), websiteUrl);
  }
}

/** The website every listing of `app` gets: Dino's, and none for RTST. */
export function websiteFor(app) {
  return app === APPS.dino ? DINO_WEBSITE_URL : undefined;
}

/** One warning naming every English listing the en build did not write (en-gb and so on), so a stale one is never silent. */
function warnOtherEnglish(keys, warnings) {
  const primary = primaryEnglishKey(keys);
  const others = keys.filter((k) => k !== primary && k.toLowerCase().split('-')[0] === 'en');
  if (others.length > 0) warnings.push(`en: written to ${primary}; left as is: ${others.join(', ')}`);
}

/** Existing listing key for `code`: exact (any case), else the one regional key of the same bare language (`fr` -> `fr-fr`); undefined when none or ambiguous. */
export function findListingKey(keys, code) {
  if (code === 'en') return primaryEnglishKey(keys);
  const exact = keys.find((k) => k.toLowerCase() === code);
  if (exact) return exact;
  if (code === 'pt-br') return keys.find((k) => k.toLowerCase() === 'pt'); // never `pt-pt`: a Brazilian text must not overwrite a European Portuguese listing (Slice 377 item 2); with none, a new pt-br listing is made
  if (code.includes('-')) return code === 'zh-cn' ? keys.find((k) => k.toLowerCase() === 'zh-hans') : undefined;
  const sameLanguage = keys.filter((k) => k.toLowerCase().split('-')[0] === code);
  if (sameLanguage.length === 1) return sameLanguage[0];
  return sameLanguage.find((k) => k.toLowerCase() === `${code}-${code}`);
}

/** The one English listing a build writes English text to: exactly en-us, else exactly en (any case); never another en-* such as en-gb (the only place that rule lives). */
export function primaryEnglishKey(keys) {
  const lower = (name) => keys.find((k) => k.toLowerCase() === name);
  return lower('en-us') ?? lower('en');
}

/** The English listing a NEW language copies its images from: en-us, else en, else the first en-* listing. */
function imageSourceEnglishKey(keys) {
  return primaryEnglishKey(keys) ?? keys.find((k) => k.toLowerCase().split('-')[0] === 'en');
}

/** No en-us or en listing: nothing English is written; one warning names the English listings found. */
function skipEnglish(keys, warnings) {
  const found = keys.filter((k) => k.toLowerCase().split('-')[0] === 'en');
  warnings.push(`en: no en-us or en listing; skipped (English listings found: ${found.length > 0 ? found.join(', ') : 'none'})`);
  return undefined;
}

/** The listing object to write into: the existing one, or a new one carrying the English listing's images; undefined (with a warning) when it cannot be made. */
function listingTarget(listings, code, cased, warnings) {
  const keys = Object.keys(listings);
  const existing = findListingKey(keys, code);
  if (existing) return getOrCreate(listings, existing);
  if (code === 'en') return skipEnglish(keys, warnings);
  if (keys.some((k) => k.toLowerCase().split('-')[0] === code.split('-')[0] && !code.includes('-'))) {
    warnings.push(`${code}: several regional listings exist and none is ${code}-${code}; skipped`);
    return undefined;
  }
  const en = imageSourceEnglishKey(keys);
  const enBase = en && listings[en][cased('BaseListing')];
  const imagesKey = enBase && Object.keys(enBase).find((k) => k.toLowerCase() === 'images');
  if (!imagesKey) {
    warnings.push(`${code}: new language and no English listing images to copy; skipped`);
    return undefined;
  }
  const listing = getOrCreate(listings, code);
  getOrCreate(listing, cased('BaseListing'))[imagesKey] = structuredClone(enBase[imagesKey]);
  return listing;
}

function writeBaseListing(listing, fields, cased) {
  const base = getOrCreate(listing, cased('BaseListing'));
  setField(base, cased('Title'), fields.title);
  setField(base, cased('ShortDescription'), fields.shortDescription);
  setField(base, cased('Description'), fields.description);
  setField(base, cased('Keywords'), fields.keywords);
}

export function listingsFolder(root, app) {
  return app === APPS.dino ? join(root, 'docs', 'store-listings', 'dino') : join(root, 'docs', 'store-listings');
}

function readOrUndefined(path) {
  try {
    return readFileSync(path, 'utf8');
  } catch (e) {
    if (e.code === 'ENOENT') return undefined;
    throw e;
  }
}

function parseArgs(argv) {
  const args = { root: join(dirname(fileURLToPath(import.meta.url)), '..', '..') };
  for (let i = 0; i < argv.length; i += 2) {
    const key = argv[i];
    if (!['--app', '--root', '--out', '--submission', '--mode', '--report'].includes(key) || argv[i + 1] === undefined) throw new Error(`Bad argument ${key}`);
    args[key.slice(2)] = argv[i + 1];
  }
  if (!Object.values(APPS).includes(args.app)) throw new Error('--app must be rtst or dino');
  args.mode ??= MODES.full;
  if (!Object.values(MODES).includes(args.mode)) throw new Error('--mode must be full, existing or titles');
  return args;
}

function main() {
  const args = parseArgs(process.argv.slice(2));
  const folder = listingsFolder(args.root, args.app);
  const { listings, errors } = buildListings(args.app, (stem) => readOrUndefined(join(folder, `${stem}.md`)));
  if (errors.length) {
    for (const e of errors) console.error(`::error::store listing ${args.app} ${e}`);
    process.exit(1);
  }
  let titles;
  if (args.app === APPS.dino) {
    const found = dinoTitles(readOrUndefined(join(args.root, 'tools', 'dino', 'public-name.json')), readOrUndefined(join(folder, 'de.md')));
    if (found.errors.length) {
      for (const e of found.errors) console.error(`::error::store listing ${args.app} ${e}`);
      process.exit(1);
    }
    titles = found.titles;
  }
  let result = { listings };
  if (args.submission) {
    const merged = mergeListings(JSON.parse(readFileSync(args.submission, 'utf8')), listings, websiteFor(args.app), titles, args.mode);
    if (args.report) writeFileSync(args.report, JSON.stringify({ mode: args.mode, leftOut: merged.leftOut }), 'utf8');
    merged.log.forEach((l) => console.error(l));
    merged.warnings.forEach((w) => console.error(`::warning::store listing ${args.app} ${w}`));
    result = merged.submission;
  }
  const json = JSON.stringify(result);
  if (args.out) writeFileSync(args.out, json, 'utf8');
  else console.log(json);
  console.error(`Built ${Object.keys(listings).length} ${args.app} listings: ${Object.keys(listings).join(', ')}`);
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) main();
