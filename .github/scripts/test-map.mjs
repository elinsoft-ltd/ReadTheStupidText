#!/usr/bin/env node
// ClaudeSkills Slice 601 part C: the loader of the test picker. The program itself (`pick`, `check`, `run`, `verify`) is the private repo ashkansirous/test-picker;
// a change to it is a pull request there. This file finds it, runs it with its own path (so the program works on this repo) and re-exports the names the scripts here import.
//   GitHub job: .test-picker/, fetched by .github/actions/test-picker (not for a pull request from a fork)
//   PC:         ~/.claude/test-picker/, made by the ClaudeSkills installer
//   cloud:      ../test-picker/, beside this repo
import { existsSync, realpathSync, writeSync } from 'node:fs';
import { homedir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const SELF = fileURLToPath(import.meta.url);
const REPO_ROOT = resolve(dirname(SELF), '..', '..');

/** The folders the program is looked for in, first match wins. */
function places(env = process.env) {
  return [
    env.TEST_PICKER_DIR,
    join(REPO_ROOT, '.test-picker'),
    env.CLAUDE_CONFIG_DIR && join(env.CLAUDE_CONFIG_DIR, 'test-picker'),
    join(homedir(), '.claude', 'test-picker'),
    join(REPO_ROOT, '..', 'test-picker'),
  ].filter(Boolean);
}

/** True when this file is the command, not an import (real paths: the repo may be reached through a link). */
function isCommand() {
  const command = process.argv[1];
  if (!command) return false;
  try { return realpathSync.native(command) === realpathSync.native(SELF); } catch { return resolve(command) === SELF; }
}

/** No program: `verify` refuses the merge in the program's own words, any other command stops with exit 2, an import throws. */
function notFound(searched) {
  const message = `the test picker was not found (test-map.mjs of ashkansirous/test-picker). Looked in: ${searched.join(', ')}`;
  if (!isCommand()) throw new Error(message);
  const args = process.argv.slice(2);
  if (args[0] === 'verify') {
    const head = args.indexOf('--head');
    writeSync(1, `missing or stale test groups for ${(head >= 0 && args[head + 1]) || 'HEAD'}: the test picker was not found\n`);
    writeSync(2, `${message}\n`);
    process.exit(1);
  }
  writeSync(2, `${message}\n`);
  process.exit(2);
}

const searched = places();
const folder = searched.find((place) => existsSync(join(place, 'test-map.mjs')));
if (!folder) notFound(searched);
if (process.env.TEST_PICKER_DIR && folder !== process.env.TEST_PICKER_DIR) writeSync(2, `TEST_PICKER_DIR (${process.env.TEST_PICKER_DIR}) holds no test-map.mjs: using ${folder} instead\n`);
const programFile = join(folder, 'test-map.mjs');
const program = await import(pathToFileURL(programFile));

/** A name the program does not export stops the importer here, never as an `undefined` later. */
function exported(name) {
  if (program[name] === undefined) throw new Error(`the test picker at ${programFile} does not export ${name}, which .github/scripts/test-map.mjs hands on`);
  return program[name];
}

export const LIST_PATH = exported('LIST_PATH');
export const hashesFor = exported('hashesFor');
export const jobState = exported('jobState');
export const lineKind = exported('lineKind');
export const main = exported('main');
export const matches = exported('matches');
export const pick = exported('pick');
export const readList = exported('readList');
export const resolveFile = exported('resolveFile');
export const trackedFiles = exported('trackedFiles');

if (isCommand()) process.exit(await main(process.argv.slice(2), { program: SELF }));
