/**
 * Reads the secrets store's `KEY=value` files (Slice 640). Its own module so that a script which needs only the keys
 * (asc-resubmit.mjs) does not import store-products.mjs: the store-publish guard reads a script together with its imports.
 * Never logs a value.
 */

import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

export const DEFAULT_SECRETS_ROOT = 'D:/secrets';
export const APPLE_SECRETS = 'lets-call-mom/secrets.env';

/** Pure: one value text with its inline comment (` #...` after an unquoted value) and one pair of quotes removed. */
function envValue(raw) {
    const trimmed = raw.trim();
    const quoted = /^(["'])(.*?)\1(\s+#.*)?$/.exec(trimmed);
    if (quoted) return quoted[2];
    return trimmed.replace(/\s+#.*$/, '');
}

/** Pure: `KEY=value` lines (comments and blanks skipped, a leading `export `, a trailing inline ` # comment` and one pair of quotes removed) as an object. */
export function parseEnvText(text) {
    const pairs = text.split(/\r?\n/)
        .filter((line) => line.includes('=') && !line.trimStart().startsWith('#'))
        .map((line) => [line.slice(0, line.indexOf('=')).trim().replace(/^export\s+/, ''), envValue(line.slice(line.indexOf('=') + 1))]);
    return Object.fromEntries(pairs);
}

export function readEnvFile(root, relative) {
    const path = join(root, relative);
    if (!existsSync(path)) throw new Error(`the secrets file ${path} does not exist (set SECRETS_ROOT or clone the secrets store)`);
    return parseEnvText(readFileSync(path, 'utf8'));
}
