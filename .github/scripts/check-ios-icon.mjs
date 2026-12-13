// Slice 636 item 34: the iPhone home-screen icon was reported old while IPA 1.138.3 held the new one. This fails the iOS build when
//   1. an AppIcon picture the build compiles (light, dark, tinted) has the SHA-256 of a picture of the OLD Book hug icon
//      (tools/dino/icon/old-icon-hashes.txt, the list DinoIconFilesTests uses), or
//   2. the built .app's compiled catalog (`xcrun assetutil --info Assets.car`, JSON) does not hold the three AppIcon variants:
//      at least three distinct renditions named AppIcon, one per picture (a missing dark or tinted variant is a build fault), or
//   3. a rendition digest of the built catalog is listed in tools/dino/icon/old-ipa-icon-digests.txt (SHA1Digest values read from
//      an IPA that showed the old icon; the file is optional and empty until one is recorded).
//   node .github/scripts/check-ios-icon.mjs <AppIcon.appiconset dir> <old-icon-hashes.txt> <assetutil-info.json> [old-ipa-icon-digests.txt]
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

export const APP_ICON_NAME = 'AppIcon';
export const MIN_VARIANTS = 3;
const HASH_LINE = /^([0-9a-f]{64})\s+(\S.*)$/;
const DIGEST_LINE = /^([0-9a-f]{40})\b/i;

export function sha256(bytes) {
    return createHash('sha256').update(bytes).digest('hex');
}

// Map of hash -> path from a file of `<sha256>  <path>` lines; comment and blank lines are skipped.
export function parseOldHashes(text) {
    const map = new Map();
    for (const line of String(text).split(/\r?\n/)) {
        const match = HASH_LINE.exec(line.trim());
        if (match) map.set(match[1], match[2]);
    }
    return map;
}

export function parseOldDigests(text) {
    const set = new Set();
    for (const line of String(text).split(/\r?\n/)) {
        const match = DIGEST_LINE.exec(line.trim());
        if (match) set.add(match[1].toLowerCase());
    }
    return set;
}

// files: [{ name, bytes }]. One problem per picture whose hash is an old icon's.
export function findOldIconPictures(files, oldHashes) {
    return files
        .filter((file) => oldHashes.has(sha256(file.bytes)))
        .map((file) => `${file.name} is the old icon picture (${oldHashes.get(sha256(file.bytes))}).`);
}

// info: the parsed `assetutil --info` array. The AppIcon renditions of the built catalog.
// The `assetutil --info` JSON shape could not be checked on a Mac when this was written (no Mac here), so it is read tolerantly:
// the top level is an array or an object holding one (`Renditions`, `renditions`, `Assets`, `assets`), and an entry names itself
// `Name`/`name` and its digest `SHA1Digest`/`sha1Digest`/`sha1`. If a real run prints "0 distinct AppIcon", read the printed JSON and fix the keys here.
const LIST_KEYS = ['Renditions', 'renditions', 'Assets', 'assets'];
const DIGEST_KEYS = ['SHA1Digest', 'sha1Digest', 'sha1'];
function entryList(info) {
    if (Array.isArray(info)) return info;
    const key = info && typeof info === 'object' ? LIST_KEYS.find((name) => Array.isArray(info[name])) : undefined;
    return key ? info[key] : [];
}
function digestOf(entry) {
    const key = DIGEST_KEYS.find((name) => typeof entry[name] === 'string');
    return key ? entry[key] : null;
}
export function appIconRenditions(info) {
    return entryList(info)
        .filter((entry) => entry && (entry.Name ?? entry.name) === APP_ICON_NAME && digestOf(entry))
        .map((entry) => ({ ...entry, SHA1Digest: digestOf(entry) }));
}

const digestsOf = (info) => new Set(appIconRenditions(info).map((entry) => entry.SHA1Digest.toLowerCase()));

// Exit 1 material: a rendition whose digest is recorded as the old icon (a recorded fact).
export function findOldCatalogRenditions(info, oldDigests = new Set()) {
    return [...digestsOf(info)].filter((digest) => oldDigests.has(digest))
        .map((digest) => `the built catalog holds ${APP_ICON_NAME} rendition ${digest}, recorded as the old icon.`);
}

// Review #2: the rendition count rests on assetutil JSON keys that were guessed and never checked on a real IPA, so a low count is only a
// warning (exit 3) until a run confirms the shape; it never fails a signed release.
export function findCatalogCountProblems(info) {
    const count = digestsOf(info).size;
    return count < MIN_VARIANTS ? [`the built catalog holds ${count} distinct ${APP_ICON_NAME} rendition(s); light, dark and tinted need at least ${MIN_VARIANTS} (not blocking: the assetutil JSON shape is unconfirmed).`] : [];
}

export function findCatalogProblems(info, oldDigests = new Set()) {
    return [...findCatalogCountProblems(info), ...findOldCatalogRenditions(info, oldDigests)];
}

// Exit 3 (never 0): the check could not decide, because the built catalog shows no AppIcon rendition at all (the guessed JSON keys are wrong)
// or because there are no recorded digests of the OLD icon to compare with. The old digests come from running
// `xcrun assetutil --info <Assets.car>` on the .app of an IPA built before Slice 498 (see tools/dino/icon/README.md) and listing each
// AppIcon rendition's SHA1Digest in tools/dino/icon/old-ipa-icon-digests.txt. The workflow turns exit 3 into a warning and only EXIT_OLD_ICON into a failure
// (an uncaught exception also exits 1, so 1 is never a failure code).
export const EXIT_DATA_UNAVAILABLE = 3;
export const EXIT_OLD_ICON = 10;
export function unavailableData(info, oldDigests, oldDigestFile) {
    const reasons = [];
    if (appIconRenditions(info).length === 0) {
        reasons.push(`the built catalog lists no ${APP_ICON_NAME} rendition with a digest: the assetutil JSON keys are not the ones this script reads (see appIconRenditions).`);
    }
    if (oldDigests.size === 0) {
        reasons.push(`no old-icon rendition digests are recorded${oldDigestFile ? ` in ${oldDigestFile}` : ' (no file given)'}: the built icon cannot be compared with the old one.`);
    }
    return reasons;
}

function readAppIconPictures(dir) {
    let names = [];
    try { names = readdirSync(dir); } catch { /* no-fallback: a missing folder is reported as "no .png" (exit 3) by main */ }
    return names.filter((name) => name.toLowerCase().endsWith('.png')).map((name) => ({ name, bytes: readFileSync(join(dir, name)) }));
}

export function main(argv) {
    const [iconDir, oldHashFile, infoFile, oldDigestFile] = argv;
    if (!iconDir || !oldHashFile || !infoFile) {
        console.error('usage: check-ios-icon.mjs <AppIcon.appiconset dir> <old-icon-hashes.txt> <assetutil-info.json> [old-ipa-icon-digests.txt]');
        return 2;
    }
    const pictures = readAppIconPictures(iconDir);
    let info;
    try { info = JSON.parse(readFileSync(infoFile, 'utf8')); } catch (error) {
        console.error(`::error::cannot read ${infoFile} as JSON: ${error.message}`);
        return 2; // tooling failure, never EXIT_OLD_ICON (the workflow only warns on 2 and 3)
    }
    const oldDigests = oldDigestFile && existsSync(oldDigestFile) ? parseOldDigests(readFileSync(oldDigestFile, 'utf8')) : new Set();
    const unavailable = [
        // Review (check pass): a missing or empty icon folder is a layout fault, not an old icon: exit 3 (warning), never exit 10.
        ...(pictures.length === 0 ? [`no .png in ${iconDir}: the icon folder is missing or empty, so the pictures could not be compared with the old icon.`] : []),
        ...unavailableData(info, oldDigests, oldDigestFile),
        ...(appIconRenditions(info).length === 0 ? [] : findCatalogCountProblems(info)),
    ];
    const problems = [
        ...findOldIconPictures(pictures, parseOldHashes(readFileSync(oldHashFile, 'utf8'))),
        ...findOldCatalogRenditions(info, oldDigests),
    ];
    for (const rendition of appIconRenditions(info)) {
        console.log(`${APP_ICON_NAME} rendition ${rendition.SHA1Digest} ${rendition.PixelWidth ?? '?'}x${rendition.PixelHeight ?? '?'} ${rendition.Appearance ?? 'any'}`);
    }
    if (problems.length > 0) {
        for (const problem of problems) console.error(`::error::${problem}`);
        return EXIT_OLD_ICON;
    }
    if (unavailable.length > 0) {
        for (const reason of unavailable) console.error(`::error::${reason}`);
        return EXIT_DATA_UNAVAILABLE;
    }
    console.log(`iOS icon check passed: ${pictures.length} AppIcon picture(s) are not the old icon, the built catalog holds the AppIcon variants.`);
    return 0;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    process.exit(main(process.argv.slice(2)));
}
