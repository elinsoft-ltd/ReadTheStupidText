#!/usr/bin/env node
// Slice 636 item 37: `.github/CLAUDE.md` says CI uploads no build outputs as Actions artifacts (the account's storage is 500 MB and
// deleting artifacts does not refund it). A merge brief for Slice 601 still asked for a trace artifact; only the merge agent caught it.
// This check refuses a PR that ADDS a `uses: actions/upload-artifact` line to a workflow (a comment line never counts).
//
// Usage: node check-no-new-artifacts.mjs [--base <ref>] [--diff-file <file>]
//   default: the unified diff of `<base>...HEAD` (base origin/main) limited to .github/workflows and .github/actions.
// Exit 0 when the diff adds none, 1 (each added line printed) when it does, 2 on a usage or git error.
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

// Review #6: `actions/upload-artifact/merge@v4` (a sub-action) counts too, and a version bump of a line that already exists
// (one removed `uses: actions/upload-artifact` line in the same file for each added one) is not a new upload.
const ADDED_USE = /^\+\s*(?:-\s*)?uses:\s*['"]?actions\/upload-artifact(?:[@/]|['"\s]|$)/;
const REMOVED_USE = /^-\s*(?:-\s*)?uses:\s*['"]?actions\/upload-artifact(?:[@/]|['"\s]|$)/;
const FILE_HEADER = /^\+\+\+ b\/(.+)$/;
const WORKFLOW_DIRS = ['.github/workflows', '.github/actions'];

/** Pure: `[{ file, line }]` for every added `uses: actions/upload-artifact` line of a unified diff that is not a bump of a removed one. */
export function addedArtifactUploads(diffText) {
  let file = '';
  const found = [];
  const removed = new Map();
  for (const line of String(diffText).split(/\r?\n/)) {
    const header = FILE_HEADER.exec(line);
    if (header) { file = header[1]; continue; }
    if (REMOVED_USE.test(line)) removed.set(file, (removed.get(file) ?? 0) + 1);
    else if (ADDED_USE.test(line)) found.push({ file, line: line.slice(1).trim() });
  }
  return found.filter((f) => {
    const left = removed.get(f.file) ?? 0;
    if (left > 0) { removed.set(f.file, left - 1); return false; }
    return true;
  });
}

function readDiff(argv) {
  const at = (name) => { const i = argv.indexOf(name); return i >= 0 ? argv[i + 1] : undefined; };
  const file = at('--diff-file');
  if (file) return readFileSync(file, 'utf8');
  const base = at('--base') ?? 'origin/main';
  return execFileSync('git', ['diff', '-U0', '--no-color', `${base}...HEAD`, '--', ...WORKFLOW_DIRS], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    const found = addedArtifactUploads(readDiff(process.argv.slice(2)));
    for (const f of found) process.stdout.write(`${f.file}: adds ${f.line} (zero-artifact rule, .github/CLAUDE.md: upload straight to the draft release, never an Actions artifact)\n`);
    process.exit(found.length ? 1 : 0);
  } catch (error) {
    process.stderr.write(`check-no-new-artifacts: ${error.message}\n`);
    process.exit(2);
  }
}
