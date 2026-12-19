/**
 * Slice 675 part B: small git and folder helpers shared by `import`, `pull` and `push`.
 */

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, realpathSync, renameSync, unlinkSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

/** Read at each call (a test sets the commit identity after import); a book folder name is never a pathspec pattern. */
export const gitEnv = () => ({ ...process.env, GIT_LITERAL_PATHSPECS: '1' });

export function gitOut(cwd, args) {
    return execFileSync('git', args, { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], env: gitEnv() }).trim();
}

/** Runs git with its own progress on the console (clone, push). */
export function gitShow(cwd, args) {
    execFileSync('git', args, { cwd, stdio: ['ignore', 'inherit', 'inherit'], env: gitEnv() });
}

export function gitSucceeds(cwd, args) {
    try {
        gitOut(cwd, args);
        return true;
    } catch {
        return false;
    }
}

/** `owner/repo` of a git remote URL (https, ssh or scp form), lower-cased, or null. */
export function repoNameOfUrl(url) {
    const parts = url.trim().replace(/\.git$/, '').split(/[/:\\]/).filter(Boolean);
    return parts.length >= 2 ? parts.slice(-2).join('/').toLowerCase() : null;
}

/** A folder path in one comparable form: forward slashes, no trailing slash, lower-cased on Windows. */
export function normalizeFolderPath(path, platform = process.platform) {
    const slashed = resolve(path).replace(/\\/g, '/').replace(/(.)\/+$/, '$1');
    return platform === 'win32' ? slashed.toLowerCase() : slashed;
}

/** True when both paths name the same folder (8.3 names, junctions, drive-letter case and slash form all match). */
export function isSameFolder(a, b, platform = process.platform) {
    const canonical = (path) => {
        try {
            return realpathSync.native(path);
        } catch {
            return path;
        }
    };
    return normalizeFolderPath(canonical(a), platform) === normalizeFolderPath(canonical(b), platform);
}

/**
 * `dir` must be the top folder of a git clone whose `origin` is `repoUrl`'s repository (compared by owner/name, so a
 * local path used as a test remote matches itself). Throws before anything is written.
 */
export function assertCloneOf(dir, repoUrl, flag = '--dir') {
    if (!gitSucceeds(dir, ['rev-parse', '--is-inside-work-tree'])) throw new Error(`${flag} ${dir} is not a git work tree`);
    if (!isSameFolder(gitOut(dir, ['rev-parse', '--show-toplevel']), dir)) throw new Error(`${flag} ${dir} is not the top folder of a clone`);
    const origin = gitSucceeds(dir, ['remote', 'get-url', 'origin']) ? gitOut(dir, ['remote', 'get-url', 'origin']) : '';
    if (repoNameOfUrl(origin) !== repoNameOfUrl(repoUrl)) throw new Error(`${flag} ${dir} is not a clone of ${repoNameOfUrl(repoUrl)} (origin is "${origin}")`);
}

export const PUSH_RECORD = 'content-push-pending';
export const PLACED_RECORD = 'content-pull-placed';

function recordFile(dir, name) {
    return join(gitOut(dir, ['rev-parse', '--absolute-git-dir']), name);
}

/** Unfinished-work records live in the clone's own `.git` folder, never in the work tree. Returns the parsed JSON or null. */
export function readRecord(dir, name) {
    const file = recordFile(dir, name);
    return existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : null;
}

export function writeRecord(dir, name, value) {
    const file = recordFile(dir, name);
    writeFileSync(`${file}.tmp`, `${JSON.stringify(value)}\n`);
    renameSync(`${file}.tmp`, file);
}

export function clearRecord(dir, name) {
    const file = recordFile(dir, name);
    if (existsSync(file)) unlinkSync(file);
}

/** The branch an earlier push left unfinished: only when its pending record exists and names the branch HEAD is on. */
export function unfinishedBranch(dir) {
    const record = readRecord(dir, PUSH_RECORD);
    if (!record || !gitSucceeds(dir, ['symbolic-ref', '-q', 'HEAD'])) return null;
    return gitOut(dir, ['symbolic-ref', '--short', 'HEAD']) === record.branch ? record.branch : null;
}
