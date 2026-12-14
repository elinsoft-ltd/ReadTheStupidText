// Slice 642: the iOS app aborts at launch when the GoogleService-Info.plist inside the built .ipa lacks GOOGLE_APP_ID (Firebase throws an
// Objective-C exception while the app starts). 1.138.x-1.139.6 shipped such a plist and nothing read it. This reads the plist from a built
// .ipa (or a plist file) and fails when a key is missing or BUNDLE_ID is wrong. Pure Node, no plutil, so it runs on the macOS runner and here.
//   node .github/scripts/check-ios-firebase-plist.mjs <file.ipa | GoogleService-Info.plist>
// Exit 0 = good, 1 = the plist is bad, 2 = it could not be read.
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

export const REQUIRED_KEYS = ['GOOGLE_APP_ID', 'GCM_SENDER_ID', 'API_KEY', 'PROJECT_ID', 'BUNDLE_ID'];
export const EXPECTED_BUNDLE_ID = 'uk.sirous.dinoreader';
export const EXIT_BAD = 1;
export const EXIT_UNREADABLE = 2;
const PLIST_IN_IPA = 'Payload/*.app/GoogleService-Info.plist';

// Top-level keys of an XML plist dict: key -> string value, or true/false/number for the other value kinds.
export function parseXmlPlist(text) {
    const result = new Map();
    const pair = /<key>([^<]*)<\/key>\s*(?:<string>([^<]*)<\/string>|<string\s*\/>|<(true|false)\s*\/>|<true>\s*<\/true>|<false>\s*<\/false>|<integer>([^<]*)<\/integer>)/g;
    for (const match of text.matchAll(pair)) {
        const [whole, key, str, flag, integer] = match;
        if (flag) result.set(key, flag === 'true');
        else if (whole.includes('<true>')) result.set(key, true);
        else if (whole.includes('<false>')) result.set(key, false);
        else if (integer !== undefined) result.set(key, Number(integer));
        else result.set(key, str ?? '');
    }
    return result;
}

// Binary plist ("bplist00"): the subset a Firebase config uses (dict, string, bool, int).
export function parseBinaryPlist(bytes) {
    const buf = Buffer.from(bytes);
    const trailer = buf.length - 32;
    const offsetSize = buf[trailer + 6];
    const refSize = buf[trailer + 7];
    const count = Number(buf.readBigUInt64BE(trailer + 8));
    const top = Number(buf.readBigUInt64BE(trailer + 16));
    const tableAt = Number(buf.readBigUInt64BE(trailer + 24));
    const readUInt = (at, size) => { let n = 0; for (let i = 0; i < size; i++) n = n * 256 + buf[at + i]; return n; };
    const offsetOf = (index) => readUInt(tableAt + index * offsetSize, offsetSize);
    const lengthAt = (at, low) => {
        if (low !== 0xf) return { length: low, start: at + 1 };
        const sizeBytes = 1 << (buf[at + 1] & 0xf);
        return { length: readUInt(at + 2, sizeBytes), start: at + 2 + sizeBytes };
    };
    const readObject = (index) => {
        const at = offsetOf(index);
        const high = buf[at] >> 4;
        const low = buf[at] & 0xf;
        if (buf[at] === 0x08) return false;
        if (buf[at] === 0x09) return true;
        if (high === 0x1) return readUInt(at + 1, 1 << low);
        if (high === 0x5) { const { length, start } = lengthAt(at, low); return buf.toString('latin1', start, start + length); }
        if (high === 0x6) { const { length, start } = lengthAt(at, low); return Buffer.from(buf.subarray(start, start + length * 2)).swap16().toString('utf16le'); }
        if (high === 0xd) {
            const { length, start } = lengthAt(at, low);
            const map = new Map();
            for (let i = 0; i < length; i++) map.set(readObject(readUInt(start + i * refSize, refSize)), readObject(readUInt(start + (length + i) * refSize, refSize)));
            return map;
        }
        return null; // a kind a Firebase config does not use
    };
    if (count < 1) throw new Error('empty binary plist');
    return readObject(top);
}

export function parsePlist(bytes) {
    const buf = Buffer.from(bytes);
    return buf.toString('latin1', 0, 8) === 'bplist00' ? parseBinaryPlist(buf) : parseXmlPlist(buf.toString('utf8'));
}

// The problems of a parsed plist, one line each; an empty list is a pass.
export function findProblems(values) {
    const problems = REQUIRED_KEYS.filter((key) => !values.has(key) || values.get(key) === '').map((key) => `${key} is missing or empty.`);
    const bundle = values.get('BUNDLE_ID');
    if (bundle && bundle !== EXPECTED_BUNDLE_ID) problems.push(`BUNDLE_ID is "${bundle}", expected "${EXPECTED_BUNDLE_ID}".`);
    return problems;
}

function readFromIpa(ipaPath) {
    // `unzip -p` (macOS runner, Git Bash); `tar -xOf` reads zips with bsdtar (Windows, macOS) when unzip is absent.
    const attempts = [['unzip', ['-p', ipaPath, PLIST_IN_IPA]], ['tar', ['-xOf', ipaPath, '--wildcards', PLIST_IN_IPA]]];
    for (const [command, args] of attempts) {
        try {
            const out = execFileSync(command, args, { maxBuffer: 1 << 24, stdio: ['ignore', 'pipe', 'ignore'] });
            if (out.length > 0) return out;
        } catch { /* no-fallback: the next reader is tried; none worked is exit 2 below */ }
    }
    throw new Error(`no ${PLIST_IN_IPA} could be read from ${ipaPath}`);
}

export function main(argv) {
    const [path] = argv;
    if (!path) {
        console.error('usage: check-ios-firebase-plist.mjs <file.ipa | GoogleService-Info.plist>');
        return EXIT_UNREADABLE;
    }
    let values;
    try {
        values = parsePlist(path.toLowerCase().endsWith('.ipa') ? readFromIpa(path) : readFileSync(path));
    } catch (error) {
        console.error(`::error::cannot read the Firebase plist of ${path}: ${error.message}`);
        return EXIT_UNREADABLE;
    }
    console.log(`GoogleService-Info.plist keys (${values.size}): ${[...values.keys()].join(', ')}`);
    const problems = findProblems(values);
    for (const problem of problems) console.error(`::error::GoogleService-Info.plist: ${problem}`);
    return problems.length === 0 ? 0 : EXIT_BAD;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    process.exit(main(process.argv.slice(2)));
}
