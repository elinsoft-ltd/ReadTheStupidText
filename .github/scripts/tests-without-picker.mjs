#!/usr/bin/env node
// ClaudeSkills Slice 601 part C: the script tests that run without the test picker (a pull request from a fork gets no key to fetch it).
//   node .github/scripts/tests-without-picker.mjs    prints the tests to run, one per line; the ones left out are named in a notice (standard error)
// A test needs the picker when it imports .github/scripts/test-map.mjs, itself or through a script of this repo.
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isEntryPoint } from '../../tools/dino/music/music-lib.mjs';

const SCRIPTS = dirname(fileURLToPath(import.meta.url));
const LOADER = join(SCRIPTS, 'test-map.mjs');
const RELATIVE_IMPORT = /^\s*(?:import|export)\s*(?:[\w$*\s{},]+?\bfrom\s*)?['"](\.{1,2}\/[^'"]+)['"]|\bimport\(\s*['"](\.{1,2}\/[^'"]+)['"]\s*\)/gm;
/** `pickGroups` of ship-targets.mjs starts the program without importing it, so only who imports that function needs it. */
const IMPORTS_PICK_GROUPS = /^import\s*\{[^}]*\bpickGroups\b[^}]*\}\s*from/m;

const importsOf = (text, file) => [...text.matchAll(RELATIVE_IMPORT)].map((m) => resolve(dirname(file), m[1] ?? m[2]));

/** True when `file` is the loader, imports it at any depth, or imports `pickGroups`. */
export function needsPicker(file, seen = new Set()) {
  if (file === LOADER) return true;
  if (seen.has(file) || !existsSync(file)) return false;
  seen.add(file);
  const text = readFileSync(file, 'utf8');
  return IMPORTS_PICK_GROUPS.test(text) || importsOf(text, file).some((next) => needsPicker(next, seen));
}

/** The script names of .github/scripts, by whether they need the picker. */
export function scriptsByNeed(suffix = '.mjs') {
  const names = readdirSync(SCRIPTS).filter((name) => name.endsWith(suffix)).sort();
  return { needing: names.filter((name) => needsPicker(join(SCRIPTS, name))), free: names.filter((name) => !needsPicker(join(SCRIPTS, name))) };
}

if (isEntryPoint(import.meta.url)) {
  const { needing, free } = scriptsByNeed('.test.mjs');
  console.error(`::notice::skipped, they need the test picker a fork's pull request does not get: ${needing.join(', ')}`);
  console.log(free.map((name) => `.github/scripts/${name}`).join('\n'));
}
