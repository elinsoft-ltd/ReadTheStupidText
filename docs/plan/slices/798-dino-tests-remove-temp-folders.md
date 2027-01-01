### Slice 798: Test runs leave no folders in the temp folder

**Product:** Shared

*Built 2027-01-01 (items 1-5 in a cloud session on Linux; checked per file on Windows on the PC and reviewed there), not merged.*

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

1. [x] Probe (the smallest run that shows it): run each of the seven files as in *Verification* before any change. Write here what each one leaves in its folder, and any test that fails only because of the moved temp folder.
   Probe on Linux (cloud session, 2027-01-01), TEMP/TMP/TMPDIR at a new empty folder per file, before any change:

   | File | Folders left | pass / fail / skipped |
   | --- | --- | --- |
   | `save-guard-and-lineup` | 114 | 24 / 11 / 1 |
   | `picture-log` | 25 | 18 / 0 / 0 |
   | `picture-files` | 27 | 22 / 1 / 0 |
   | `illustrator-usage` | 10 | 10 / 0 / 0 |
   | `collect` | 24 | 24 / 0 / 0 |
   | `build-preview` | 11 | 18 / 0 / 0 |
   | `ios-sim-replace` | 76 | 14 / 0 / 0 |

   No test fails because of the moved temp folder. The 11 failures in `save-guard-and-lineup` (`after-save.ps1`: "The type initializer for 'Windows.Win32.PInvokeGdiPlus' threw an exception", System.Drawing on Linux) and the one in `picture-files` (`when the candidate cannot move...`, a permission trick that does not work as root) fail the same way with the change; they are Linux-only and not about temp folders. The Windows run decides them.
2. [x] `save-guard-and-lineup.test.mjs`: every folder from `tmp` is listed and removed in `after`. (The file already has a helper named `after`, so the hook is imported as `afterFile`.)
3. [x] `picture-log.test.mjs`, `picture-files.test.mjs`, `illustrator-usage.test.mjs`: the same.
4. [x] `collect.test.mjs`, `build-preview.test.mjs`: the same.
5. [x] `ios-sim-replace.test.mjs`: the same, plus `TMPDIR` for the script.

## Verification results (Linux, cloud)

Each file run with `node --test <file>`, TEMP, TMP and TMPDIR at its own new empty folder, after the change: `save-guard-and-lineup` 24 pass / 11 fail / 1 skipped (same as the probe), `picture-log` 18 / 0, `picture-files` 22 / 1 fail (same as the probe), `illustrator-usage` 10 / 0, `collect` 24 / 0, `build-preview` 18 / 0, `ios-sim-replace` 14 / 0. Every folder was empty afterwards, except `picture-files`: 4 entries, all named `CoreFxPipe_PSHost...`, `clr-debug-pipe-...`, `dotnet-diagnostic-...` (pipes and sockets of the `pwsh` process the test starts, not folders the test made; none is a `mkdtemp` folder). No test was skipped for a missing tool except the one Windows-only skip in `save-guard-and-lineup` (`log row (Slice 694 part E): a failed small copy removes the page's stale small copy`, read-only attribute needs Windows); `pwsh` and Pillow were present.

## Verification results (Windows, PC)

Run on 2027-01-01: each of the seven files alone through `node .github/scripts/test-map.mjs files <file>`, with TEMP, TMP and TMPDIR at its own new empty folder. All passed, 0 failed, 0 skipped, and 0 entries were left in every folder. So the 11 `save-guard-and-lineup` failures and the 1 `picture-files` failure seen on Linux do not happen on Windows.

| File | Tests passed | Entries left |
| --- | --- | --- |
| `collect` | 24 | 0 |
| `picture-log` | 18 | 0 |
| `illustrator-usage` | 10 | 0 |
| `ios-sim-replace` | 14 | 0 |
| `picture-files` | 23 | 0 |
| `build-preview` | 18 | 0 |
| `save-guard-and-lineup` | 36 | 0 |

## Verification

- `node .github/scripts/test-map.mjs run`.
- Each of the seven files run with `node --test <file>` and `TEMP`, `TMP` and `TMPDIR` pointed at its own new empty folder: the tests pass and that folder is empty afterwards. A test skipped for a missing tool (`pwsh`, Pillow) is named, since it made no folder in that run.

*Changed while building:* the cloud session could not start its review agent, so the review and the Windows runs were done on the PC. No device checks: no app code changed.

#### From review

One medium review (75 changed code lines): 0 important, 2 small, neither fixed.

review read: D:/ReadTheStupidText-worktrees/reviews/s798-medium.md findings 2/2 "On macOS the TMPDIR override may not reach the script's `mktemp` files."

- Skipped #1 (`reviews/s798-medium.md`): "On macOS the TMPDIR override may not reach" - small, so recorded and not fixed under the review triage rule; it is unconfirmed, and CI runs this test on ubuntu.
- Skipped #2 (`reviews/s798-medium.md`): "One folder that cannot be removed leaves every later one behind" - small, so recorded and not fixed under the review triage rule.

#### Small review findings (not fixed)

- .github/scripts/ios-sim-replace.test.mjs:54 macOS `mktemp` may ignore TMPDIR, so the script's temp files would not be removed (unconfirmed; CI runs this test on ubuntu) (reviews/s798-medium.md #1)
- .claude/skills/create-dino-story/save-guard-and-lineup.test.mjs:24 one locked folder would stop the clean-up of the remaining ones, same loop in all seven files (reviews/s798-medium.md #2)
