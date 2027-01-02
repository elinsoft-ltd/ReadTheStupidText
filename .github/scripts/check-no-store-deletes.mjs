// Slice 806 B4: fails when a script, tool, workflow or the Worker deletes from either store bucket (the private `readthestupidtext-downloads` or the public `dino-free-files`).
// Nothing deletes store files (owner, 2027-01-01): a withdrawn book is marked in its meta.json and closed at the public host (worker/files-gate.ts).
// A file is judged only when it names a store bucket AND carries a delete form; the content store (`dino-content-*`) and the stores' own APIs (Play edits) name no store bucket, so they are not judged.
// Run: node .github/scripts/check-no-store-deletes.mjs   (exit 1 lists each `path:line rule`)
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

/** Words that say a file works with a store bucket. */
export const STORE_BUCKET_MARKERS = [
    /readthestupidtext-downloads/,
    /dino-free-files/,
    /\bBUCKET_NAME\b/,
    /\bFREE_BUCKET(?:_NAME)?\b/,
    /\bDOWNLOADS\b/,
    /\br2\/buckets\b/,
    /\bFreeBucket\b/,
];

/** Every way a repo file can delete an object (or a bucket) in R2, one entry per way the repo has used or could use. */
export const DELETE_RULES = [
    { name: 'wrangler r2 object delete', pattern: /r2\s+object\s+delete|['"]r2['"]\s*,\s*['"]object['"]\s*,\s*['"]delete['"]/i },
    { name: 'wranglerDeleteArgs', pattern: /wranglerDeleteArgs/ },
    { name: 'wrangler r2 bucket delete', pattern: /r2\s+bucket\s+delete|['"]r2['"]\s*,\s*['"]bucket['"]\s*,\s*['"]delete['"]/i },
    { name: 'REST DELETE (fetch)', pattern: /method\s*[:=]\s*['"`]delete['"`]|['"`]DELETE['"`]/ }, // the word alone too: a helper takes the method as an argument (`call('DELETE', path)`)
    { name: 'REST DELETE (curl)', pattern: /(?:-X|--request)\s*['"]?DELETE\b/i },
    { name: 'REST DELETE (PowerShell)', pattern: /-Method\s+['"]?Delete\b/i },
    { name: 'S3 delete', pattern: /DeleteObjects?(?:Command)?\b|\bdelete-objects?\b|\baws\s+s3\s+(?:rm|rb)\b|\bs3api\s+delete/ },
    { name: 'rclone delete', pattern: /\brclone\s+(?:delete|deletefile|purge|sync|move)\b/ },
    { name: 'R2 binding delete', pattern: /(?:\b(?:DOWNLOADS|FREE_BUCKET|bucket|r2|R2)|\[\s*['"`](?:DOWNLOADS|FREE_BUCKET)['"`]\s*\])\s*[?!]?\.\s*delete\s*\(/ }, // `.`, `?.` and `!.`; the binding by name or as `env['NAME']`
];

/** Not judged: the docs, the books (only the two folders at the root: tools/dino/content/ holds real bucket scripts), installed packages, tests, this check and generated types. */
const SKIPPED_PATH = /^(?:docs|content)\/|(?:^|\/)node_modules\/|\.test\.(?:mjs|py)$|(?:^|\/)test_[^/]+\.py$|^\.github\/scripts\/check-no-store-deletes\.mjs$|^worker-configuration\.d\.ts$/;
const CHECKED_EXTENSION = /\.(?:[cm]?js|[cm]?ts|tsx|py|ps1|psm1|sh|ya?ml|jsonc?)$/;

/** Pure: whether a repo path is judged at all. */
export function isJudged(path) {
    return CHECKED_EXTENSION.test(path) && !SKIPPED_PATH.test(path);
}

/** Pure: `[{ path, line, rule }]` for every delete form in the files that name a store bucket. `files` is `[{ path, text }]`. */
export function findStoreDeletes(files) {
    const found = [];
    for (const { path, text } of files) {
        if (!isJudged(path) || !STORE_BUCKET_MARKERS.some((marker) => marker.test(text))) continue;
        text.split(/\r?\n/).forEach((lineText, index) => {
            for (const rule of DELETE_RULES) if (rule.pattern.test(lineText)) found.push({ path, line: index + 1, rule: rule.name });
        });
    }
    return found;
}

function trackedFiles() {
    const paths = execFileSync('git', ['ls-files'], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split('\n').filter((path) => path !== '' && isJudged(path));
    return paths.map((path) => ({ path, text: readFileSync(path, 'utf8') }));
}

function main() {
    const found = findStoreDeletes(trackedFiles());
    if (found.length === 0) {
        console.log('check-no-store-deletes: no script, tool, workflow or Worker file deletes from a store bucket.');
        return 0;
    }
    found.forEach((item) => console.log(`::error file=${item.path},line=${item.line}::${item.path}:${item.line} ${item.rule}: nothing may delete from a store bucket (Slice 806).`));
    console.log(`check-no-store-deletes: ${found.length} delete(s) found.`);
    return 1;
}

if (isEntryPoint(import.meta.url)) process.exit(main());
