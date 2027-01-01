### Slice 798: Test runs leave no folders in the temp folder

**Product:** Shared

*Planned 2027-01-01. Follow-up of ClaudeSkills Slice 624, item A5.*

**Untried:** a test file run with `TEMP`, `TMP` and `TMPDIR` pointed at its own empty folder (no test was run for this plan; the findings below are read from the code)

**Analytics:** none: test code only, nothing a user of an app sees changes

**Touches:** `.claude/skills/create-dino-story/save-guard-and-lineup.test.mjs` (under 20 lines), `.claude/skills/create-dino-story/picture-log.test.mjs` (under 20 lines), `.claude/skills/create-dino-story/picture-files.test.mjs` (under 20 lines), `.claude/skills/create-dino-story/illustrator-usage.test.mjs` (under 20 lines), `tools/dino/picture-lessons/collect.test.mjs` (under 20 lines), `tools/dino/book-preview/build-preview.test.mjs` (under 20 lines), `.github/scripts/ios-sim-replace.test.mjs` (under 20 lines), `docs/plan/slices/798-dino-tests-remove-temp-folders.md` (under 20 lines)

**Starts after:** none.

**Waits for:** none

## Why

On 2026-12-31 the PC's temp folder held 23,340 folders (ClaudeSkills Slice 624, *Why*). Seven test files here make folders with `mkdtemp` and none of them removes a folder they made.

## What is known (read on `origin/main` at 2e2e78ddc, 2027-01-01)

| File | Where folders are made | Removed |
| --- | --- | --- |
| `.claude/skills/create-dino-story/save-guard-and-lineup.test.mjs` | the `tmp` helper at line 18, called throughout the file (`backups-`, `staging-`, `book-`, `log-`, and also `lineup-`, `elsewhere-`, `wt-`, `pri-`, `primary-`, `saved-`, `backup-`) | none |
| `.claude/skills/create-dino-story/picture-log.test.mjs` | `newRoot` at line 16 (`picture-log-`); lines 119 and 143 (`picture-work-`) | none |
| `.claude/skills/create-dino-story/picture-files.test.mjs` | `setUp` at line 17 (`picture-files-`) | none (line 183 removes one file inside a folder) |
| `.claude/skills/create-dino-story/illustrator-usage.test.mjs` | lines 48 and 110 (`usage-`) | none |
| `tools/dino/picture-lessons/collect.test.mjs` | `makeRepo` at line 17 (`lessons-`); line 294 (`lessons-none-`) | none |
| `tools/dino/book-preview/build-preview.test.mjs` | `makeBook` at line 16 (`book-preview-`) | none |
| `.github/scripts/ios-sim-replace.test.mjs` | `run` at line 23 (`replace-`) | none |

The script that last test runs, `.github/scripts/ios-sim-replace.sh`, also makes temp files with `mktemp` (lines 70, 99, 100, 139) and has no `rm` or `trap`.

## Decisions

- **Plain cleanup in each file, no shared helper:** each file keeps a list of the folders it made, filled where it makes them today, and a file-level `after` hook from `node:test` removes them all (`fs.rmSync` with `recursive`, `force` and `maxRetries`, since a process a test just killed may still hold a file). The hook also runs after a failed test.
- **`ios-sim-replace.test.mjs` also sets `TMPDIR` for the script it runs** to that run's own `replace-` folder, so the script's `mktemp` files are removed with it. The script is not changed.
- **What each test checks stays as it is.**

## Work

1. [ ] Probe (the smallest run that shows it): run each of the seven files as in *Verification* before any change. Write here what each one leaves in its folder, and any test that fails only because of the moved temp folder.
2. [ ] `save-guard-and-lineup.test.mjs`: every folder from `tmp` is listed and removed in `after`.
3. [ ] `picture-log.test.mjs`, `picture-files.test.mjs`, `illustrator-usage.test.mjs`: the same.
4. [ ] `collect.test.mjs`, `build-preview.test.mjs`: the same.
5. [ ] `ios-sim-replace.test.mjs`: the same, plus `TMPDIR` for the script.

## Verification

- `node .github/scripts/test-map.mjs run`.
- Each of the seven files run with `node --test <file>` and `TEMP`, `TMP` and `TMPDIR` pointed at its own new empty folder: the tests pass and that folder is empty afterwards. A test skipped for a missing tool (`pwsh`, Pillow) is named, since it made no folder in that run.
