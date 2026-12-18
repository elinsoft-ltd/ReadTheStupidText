// Slice 238: a packs.yml run started with its defaults must not stamp a pack with a version lower than
// the one the app's pinned catalog already lists (a phone holding version 2 would not see the rebuild,
// a fresh install would get version 1). This fails when any `*_pack_version` default in packs.yml is
// lower than that pack's version in the packs.json of the release PackConstants.CatalogUrl names.
//   node .github/scripts/check-packs-defaults.mjs                      (fetches the pinned packs.json)
//   node .github/scripts/check-packs-defaults.mjs --packs-json <file>  (offline, used by the test)
import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

export const WORKFLOW_PATH = '.github/workflows/packs.yml';
export const CONSTANTS_PATH = 'src/Shared/Sirous.Reading.Application/Reading/PackConstants.cs';

// Each workflow input and the catalog pack ids it stamps. A new `*_pack_version` input must be added here.
export const INPUT_PACKS = {
    pack_version: (id) => id === 'supertonic-3',
    piper_pack_version: (id) => id === 'piper-fa',
    norwegian_pack_version: (id) => id === 'piper-nb',
    melo_pack_version: (id) => id === 'melo-zh-en',
    ocr_pack_version: (id) => id.startsWith('ocr-'),
    translation_pack_version: (id) => id.startsWith('translation-'),
};

// Inputs that stamp a catalog pack but are not `*_pack_version` inputs (no numeric default to compare).
// `music_pack` is `<version>` or `<version>@<tag>`; its version is the part before any `@` (Slice 483).
export const UNVERSIONED_INPUT_PACKS = {
    music_pack: (id) => id === 'dino-music' || id === 'dino-music-tracks',
};

// Packs packs.yml no longer builds but the pinned catalog still lists. Empty now (packs-14 dropped kokoro-en, Slice 663);
// add an id here only while PackConstants.CatalogUrl points at a catalog that carries it, and drop it once it does not.
export const RETIRED_PACKS = [];

const INPUT_BLOCK =/^ {6}(\w*pack_version):\s*\r?\n((?: {8,}.*\r?\n?)*)/gm;
const DEFAULT_LINE = /^\s+default:\s*'?"?(\d+)'?"?\s*$/m;

export function readDefaults(workflowText) {
    const defaults = {};
    for (const match of workflowText.matchAll(INPUT_BLOCK)) {
        const value = DEFAULT_LINE.exec(match[2])?.[1];
        if (value === undefined) {
            throw new Error(`${WORKFLOW_PATH}: input ${match[1]} has no numeric default`);
        }
        defaults[match[1]] = Number(value);
    }
    return defaults;
}

export function readCatalogUrl(constantsText) {
    const url = /"(https:\/\/[^"]*\/packs-\d+\/packs\.json)"/.exec(constantsText)?.[1];
    if (!url) {
        throw new Error(`${CONSTANTS_PATH}: no CatalogUrl naming a packs-<n> release`);
    }
    return url;
}

export function findLowerDefaults(defaults, catalog, retired = RETIRED_PACKS) {
    const problems = [];
    for (const [input, value] of Object.entries(defaults)) {
        const matches = INPUT_PACKS[input];
        if (!matches) {
            problems.push(`${input}: not mapped to catalog packs; add it to INPUT_PACKS in check-packs-defaults.mjs`);
            continue;
        }
        const packs = catalog.filter((pack) => matches(pack.id));
        if (packs.length === 0) {
            problems.push(`${input}: no pack in the catalog matches it`);
        }
        for (const pack of packs) {
            if (!/^\d+$/.test(String(pack.version))) {
                problems.push(`${pack.id}: catalog version ${JSON.stringify(pack.version)} is not a whole number`);
            } else if (value < Number(pack.version)) {
                problems.push(`${input} defaults to ${value} but ${pack.id} is version ${pack.version} in the pinned catalog`);
            }
        }
    }
    return problems.concat(findUnmappedPacks(catalog, retired));
}

// A RETIRED_PACKS id the pinned catalog no longer lists is dead weight: the packs release moved on, so the entry is dropped (Slice 663 B6c).
export function findStaleRetiredPacks(catalog, retired = RETIRED_PACKS) {
    return retired
        .filter((id) => !catalog.some((pack) => pack.id === id))
        .map((id) => `${id}: listed in RETIRED_PACKS but the pinned catalog no longer lists it; drop it from RETIRED_PACKS in check-packs-defaults.mjs`);
}

function findUnmappedPacks(catalog, retired) {
    return catalog
        .filter((pack) => !retired.includes(pack.id))
        .filter((pack) => !Object.values({ ...INPUT_PACKS, ...UNVERSIONED_INPUT_PACKS }).some((matches) => matches(pack.id)))
        .map((pack) => `${pack.id}: catalog pack matches no packs.yml version input; add it to INPUT_PACKS and packs.yml`);
}

const ENV_WRITE = /\b(?:echo|printf)\s+(?:-\w+\s+)?["']?(\w+)=.*\$\{?GITHUB_ENV\b/;
const BLOCK_OPEN = /(?:^|[;&|]|\bthen|\bdo)\s*(?:if|case)\s/g;
const BLOCK_CLOSE = /(?:^|[;&|])\s*(?:fi|esac)\b/g;

// Splits the names written to $GITHUB_ENV (echo or printf, any quoting, `$GITHUB_ENV` or `${GITHUB_ENV}`, `>>` or tee)
// into those written only inside an if/case block or after `&&`/`||`, and those written at the top of a step's script.
function classifyEnvWrites(lines) {
    const conditional = new Set();
    const unconditional = new Set();
    let depth = 0;
    for (const line of lines) {
        if (/^\s*-\s+name:/.test(line)) {
            depth = 0;
        }
        const write = /^\s*#/.test(line) ? null : ENV_WRITE.exec(line);
        if (write) {
            const nested = depth > 0 || /\bcase\b|\bif\b|&&|\|\|/.test(line);
            (nested ? conditional : unconditional).add(write[1]);
        }
        depth = Math.max(0, depth + (line.match(BLOCK_OPEN)?.length ?? 0) - (line.match(BLOCK_CLOSE)?.length ?? 0));
    }
    return { conditional, unconditional };
}

// Run 48044151071: a variable written to $GITHUB_ENV only inside a `case`/`if` is unset in later steps, so a bare
// `$NAME` read under `set -u` fails. Returns each such variable read without a `:-` default.
export function findConditionalEnvReads(workflowText) {
    const lines = workflowText.split(/\r?\n/);
    const { conditional, unconditional } = classifyEnvWrites(lines);
    const problems = [];
    for (const name of conditional) {
        if (unconditional.has(name)) {
            continue;
        }
        const bare = new RegExp(`\\$(?:${name}\\b|\\{${name}\\})`);
        lines.forEach((line, index) => {
            if (!/^\s*#/.test(line) && !/GITHUB_ENV/.test(line) && bare.test(line)) {
                problems.push(`line ${index + 1}: ${name} is exported only conditionally; read it as \${${name}:-}`);
            }
        });
    }
    return problems;
}

const FETCH_TRIES = 3;
const FETCH_TIMEOUT_MS = 20000;
const FETCH_BACKOFF_MS = 2000;

async function fetchCatalogOnce(url) {
    const response = await fetch(url, { signal: AbortSignal.timeout(FETCH_TIMEOUT_MS) });
    if (!response.ok) {
        throw new Error(`GET ${url} returned ${response.status}`);
    }
    return response.json();
}

async function fetchCatalog(url) {
    let lastError;
    for (let attempt = 1; attempt <= FETCH_TRIES; attempt++) {
        try {
            return await fetchCatalogOnce(url);
        } catch (error) {
            lastError = error;
            if (attempt < FETCH_TRIES) {
                await new Promise((resolve) => setTimeout(resolve, FETCH_BACKOFF_MS * attempt));
            }
        }
    }
    throw new Error(`could not fetch the pack catalog after ${FETCH_TRIES} tries (${FETCH_TIMEOUT_MS} ms each): ${lastError.message}`);
}

async function loadCatalog(url, packsJsonPath) {
    if (packsJsonPath) {
        return JSON.parse(readFileSync(packsJsonPath, 'utf8'));
    }
    return fetchCatalog(url);
}

async function main() {
    const flag = process.argv.indexOf('--packs-json');
    const packsJsonPath = flag > 0 ? process.argv[flag + 1] : undefined;
    const url = readCatalogUrl(readFileSync(CONSTANTS_PATH, 'utf8'));
    const defaults = readDefaults(readFileSync(WORKFLOW_PATH, 'utf8'));
    if (Object.keys(defaults).length === 0) {
        throw new Error(`${WORKFLOW_PATH}: no *_pack_version input defaults were read (indentation changed?)`);
    }
    const catalog = await loadCatalog(url, packsJsonPath);
    const problems = findLowerDefaults(defaults, catalog)
        .concat(findStaleRetiredPacks(catalog))
        .concat(findConditionalEnvReads(readFileSync(WORKFLOW_PATH, 'utf8')));
    for (const problem of problems) {
        console.error(`::error file=${WORKFLOW_PATH}::${problem}`);
    }
    console.log(`${Object.keys(defaults).length} packs.yml version defaults checked against ${url}: ${problems.length} problem(s)`);
    process.exit(problems.length === 0 ? 0 : 1);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    await main();
}
