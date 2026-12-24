### Slice 726 — A changed tools or flow file runs only the test groups that read it
**Product:** Shared

*In progress: part A built and merged as PR #2464 (97739faf5), C1 as PR #2462 (cea4433d3) and part B as PR #2466 (b72e8337f), 2026-12-24; part C (C2 to C4) built and merged as PR #2474 (e6195e80d), 2026-12-24; part D built 2026-12-24 (PR #2467).*

*Planned 2026-12-24 (owner's ask; no outside waits). Priority 9 in `night-priorities.json` (owner, 2026-12-24: "if that is the case, give them pririty 9"; it was 8).*

**Untried:** none

**Analytics:** none: test tooling only; nothing a user of the apps sees changes.

**Touches:** `.claude/test-map.json` (over 20 lines), `.github/scripts/test-map-selftests.test.mjs` (over 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `tools/run-selftests-ci-form.ps1` (under 20 lines), `.github/scripts/test-map.mjs` (under 20 lines)

**Migrations:** none

**Starts after:** part C only: ClaudeSkills Slice 581. It copies the program that slice changes. Parts A and B wait for nothing outside this slice.

**Why.** Night 2026-12-24-0033: four parts of Slice 720 each changed one script under `tools/` and spent most of their test time on PowerShell self-tests that do not read that script (read from `D:/ReadTheStupidText-worktrees/reviews/s720*-tests.log.jsonl`):

| Part | Test minutes | Of that, self-tests | The changed file |
| --- | --- | --- | --- |
| 720a | 87.5 | 81.1 | `tools/desktop-vm/checks/dino-store.ps1` |
| 720b | 46.9 | 26.1 | `tools/desktop-vm/checks/dino-force-end.ps1` |
| 720c | 108.6 (still running when read) | 61.1 | `tools/phone/test-run-checks.ps1` |
| 720e | 90.9 (still running when read) | 68.6 | `tools/phone/test-run-checks.ps1` |

Owner, 2026-12-24: "why the fuck do we have a fucking rule like that? I spent the whole day yesterday trying not to run all the fucking tests!", then `/RefineScope for all the groups above, narrow down the change files to proper group`.

Slice 708 narrowed `.maestro` only and Slice 707 part C two files; both left the line `tools/**` (19 groups) and the test that forces any line picking one self-test group to pick all of them (`.github/scripts/test-map-selftests.test.mjs:64-78`). This slice removes the rule itself.

**Decisions (owner, 2026-12-24, RefineScope; "1,2,3,ok" and, on 4, "good. accept the new suggestion")**

1. The three self-tests that read every PowerShell script under `tools/` get their own small group, so a changed script runs that group plus the groups that really test it.
2. The PC runs each self-test group in the newer PowerShell (`pwsh`) only. GitHub keeps running both shells on every pull request that touches these files.
3. A changed app test flow no longer runs the two emulator build groups (build, no-build); the flow checker's own groups still run.
4. No "run everything" fallback anywhere. A file no line names stops the run with "this file has no line, add one". The two catch-all lines (`tools/**`, `.maestro/**`) go.

**Code facts (read on `origin/main` 77f1e200b, 2026-12-24, by a `ground-in-code` pass; `T` = `tools`)**

Groups today, each as `-powershell` and `-pwsh` (`.claude/test-map.json`, commands through `T/run-selftests-ci-form.ps1 -Only ...`):

| Family | Self-tests it runs (`test-<name>.ps1`) | Median seconds, pwsh / powershell |
| --- | --- | --- |
| desktop-vm | check-dryrun, shrink-state, update-poll, crash-evidence, memory-guard, refresh-memory, refresh-disk | 22 / 17 |
| emulator-build | build-key, build-prune | 147 / 209 |
| emulator-lint | `lint-flows.ps1` itself | 65 / 100 |
| emulator-lintselftest | lint-flows | 127 / 240 |
| emulator-nobuild | no-build | 68 / 111 |
| emulator-rest | lease, speed, no-voice-skip, jdk-pick, dialog-guard, contact-sheet, worktree-mark, auto-apps, activity, need-stubs, layout-check, log-marker, maestro-temp-apks, store-captions, store-screenshots, store-size-check, reset-dino-language | 114 / 98 |
| phone | phone-lib, phone-leftovers, tap, quoting, timing, duplicate-functions | 59 / 52 |
| phonerun | run-checks, run-flows | 25 / 27 |
| root | detached-process, recording-lock, test-targets, switch-param-assign, run-selftests-ci-form | 51 / 49 |

The medians are passes since 2026-12-20 in the run logs under `D:/ReadTheStupidText-worktrees/reviews`, taken while nights were running (a busy PC). `tools-node` is 111 s, `dino-tests` 286 s, `scripts-node` 18 s.

Who reads what:

- **Every `T/**/*.ps1`** is read by three scanning self-tests: `T/emulator/test-build-key.ps1:26-27` (in emulator-build), `T/test-switch-param-assign.ps1:69` (in root), `T/phone/test-duplicate-functions.ps1:101-122` (in phone). `T/emulator/test-jdk-pick.ps1:96` (in emulator-rest) scans `T/phone/**/*.ps1`.
- **`T/desktop-vm/*.ps1`**: desktop-vm; also emulator-rest and root for `Invoke-DesktopTest.ps1` (`test-worktree-mark.ps1:47-50`, `test-recording-lock.ps1:124-157`), and phone for `Build-TestPackage.ps1` (`test-phone-leftovers.ps1:636-655`).
- **`T/desktop-vm/checks/`**: desktop-vm (`test-check-dryrun.ps1:58-59`); root for `dino-store-shots` only (`test-recording-lock.ps1:135`).
- **`T/emulator/`**: the five emulator families; phonerun (`test-run-flows.ps1:8,204-283`); phone for the activity, install-debug and run-flows scripts (`T/phone/common.ps1:266`, `test-phone-leftovers.ps1:636-751`); root for activity and speed (`test-recording-lock.ps1:29`).
- **`T/phone/*.ps1`, `T/phone/checks/`**: phonerun and phone (`test-phone-lib.ps1:195,289-293`, `test-phone-leftovers.ps1:617-671`); emulator-rest through the jdk-pick scan.
- **Shared root scripts**: `lease-common.ps1` is loaded by the emulator families (`T/emulator/common.ps1:4`) and by phone and phonerun (`T/phone/common.ps1:288`); `rtst-maintenance.ps1` by the emulator runners, phone and phonerun; `path-length.ps1` and `detached-process.ps1` by `T/emulator/build-cache.ps1:6` and `T/phone/common.ps1:7,835`; `run-selftests-ci-form.ps1` runs every family and is tested by root; `test-targets.ps1` is root only (already narrowed).
- **`T/dino/` PowerShell**: the three scanners only. **`T/dino/` other files** (icon, BookBuilder, promo, sound-words-test): no self-test reads them.
- **`tools-node`** runs `node --test "tools/**/*.test.mjs" ".claude/skills/**/*.test.mjs" tests/skill-size.test.mjs`; its test files are in `T/cloud`, `T/crashes`, `T/dino`, `T/phone` (`check-flow-ids.test.mjs` only) and `T/usage-sessions`, none in `T/emulator`, `T/desktop-vm` or `T/rtst`.
- **Flows**: all five emulator families touch real flow files, but build and no-build only through the flow lint that `run-flows` calls, which the lint groups already cover; emulator-rest reads `dino/*.yaml` in `test-contact-sheet.ps1:45-50`.
- **GitHub**: `.github/workflows/tools-selftests.yml` is active and runs both shells on pull requests to `main` that touch these paths (`:113-138`, `:366-629`). Its `scope` job (`:101-106`, `:207-214`) runs the whole self-test job when the test list picks any `tools-selftests-*` group, so a line that picks no self-test group also skips GitHub's PowerShell lint and tool tests for that change. The `-powershell` and `-pwsh` groups differ only in `-Shell`. No rule found that the PC must run both.
- **The program**: `.github/scripts/test-map.mjs` is a byte copy of ClaudeSkills `skills/test-map/test-map.mjs`; line 175 selects every group for a file no line matches, and `check` (`:256`) fails on a group no line uses.
- **The guard test** `.github/scripts/test-map-selftests.test.mjs`: each reproducible step of the `selftests` job is in exactly one group per shell (`:42-52`), each `-Only` selects a step (`:54-58`), the skipped list is fixed (`:60-62`), all-or-nothing (`:64-78`), flow and root-only exceptions (`:86-106`).
- **A bug found on the way**: the line for `T/dino/iap-review-screenshot.png` (`.claude/test-map.json` near line 250) runs 19 groups and leaves out `scripts-node`, the group holding its one reader (`.github/scripts/store-products.test.mjs:693`).

**What each changed file runs after this slice** (`scan` = the new group of decision 1; PC, `pwsh` only):

| Changed file | Today | After |
| --- | --- | --- |
| `T/desktop-vm/checks/*.ps1` | 19 groups | desktop-vm, root, scan |
| `T/desktop-vm/*.ps1` | 19 | desktop-vm, root, emulator-rest, phone, scan |
| `T/phone/**` scripts | 19 | phone, phonerun, emulator-rest, scan (`check-flow-ids.*` in that folder: `tools-node`) |
| `T/emulator/**` scripts | 19 | the emulator families that read that script (part B item 5), phone, phonerun, root, scan |
| `T/lease-common.ps1`, `T/rtst-maintenance.ps1`, `T/path-length.ps1`, `T/detached-process.ps1`, `T/recording-lock.ps1` | 19 | every family that loads it, scan |
| `T/run-selftests-ci-form.ps1` | 19 | every self-test group (it runs them all) |
| `T/dino/**/*.ps1` | 19 | scan |
| `T/dino/icon/**`, `T/dino/icon/expected-sizes.txt`, `T/dino/DinoReader.BookBuilder/**` and its `SpeakerFirstBaseline.txt`, both `dino-icon.png` lines | 20 | `dino-tests` (`DinoIconFilesTests.cs:56-90`, `SpeakerFirstLines.cs:233`) |
| `T/emulator/fixtures/*.txt` | 19 | emulator-rest (`test-speed.ps1:104`) |
| `T/phone/fixtures/*.txt` | 19 | phonerun, phone (`test-run-checks.ps1:271,879-890`, `test-timing.ps1:14`) |
| `T/dino/promo/store/assets/fonts/*.ttf` | 19 | `tools-node` (`preview-locales.test.mjs:62,107`) |
| `T/dino/iap-review-screenshot.png` | 19, without its reader | `scripts-node` |
| `PSScriptAnalyzerSettings.psd1` | 18 | phone (`test-phone-leftovers.ps1:657`, existence only) |
| `T/cloud/**`, `T/crashes/**`, `T/usage-sessions/**`, other `T/dino/**` non-script files | 19 | `tools-node`, plus scan for a `.ps1` |
| `.maestro/dino/*.yaml` and the other flow lines | 8 to 12 | as today minus emulator-build and emulator-nobuild |

Expected time per run from the medians above (an estimate, not measured; the scan group has never run alone, so rows with it are a range): a Windows check script 1.2 to 4.7 minutes (28 today), a phone script 3.3 to 6.6 (28), a flow about 5 (21), an icon or book-builder file 4.8 (33).

**A. The scan group, and one shell on the PC**

**Touches, part A:** `.claude/test-map.json` (over 20 lines), `.github/scripts/test-map-selftests.test.mjs` (over 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `tools/run-selftests-ci-form.ps1` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines; added while building: it hard-codes which self-test groups a change picks)

**Waits for:** none

- [x] **A1.** New groups `tools-selftests-scan-pwsh` and `tools-selftests-scan-powershell` hold `test-build-key`, `test-switch-param-assign` and `test-duplicate-functions`; the emulator-build, root and phone groups no longer run them. Every reproducible step of the GitHub `selftests` job stays in exactly one group per shell (the guard test's `:42-52` rule holds; change the workflow step or the `-Only` patterns only as far as that needs).
- [x] **A2.** Every line that picks a self-test group picks its `-pwsh` group only. The `-powershell` groups stay defined and runnable by name (`test-map.mjs run --group <name>`), marked so that `check` does not fail on "no line uses the group". A pull request that the list sends to any self-test group still gets both shells on GitHub (the `scope` job is unchanged in effect; show it with one `pick` of a `tools/phone` script).
- [x] **A3.** The guard test holds A1 and A2: the three scanners are in the scan group and nowhere else, no line names a `-powershell` group, and a line naming a `-pwsh` self-test group still turns GitHub's self-test job on.
- [x] **A4.** Write into this file the scan group's time and the new emulator-build, root and phone times, read from the run log of this part's own test run (`run-log.mjs`), beside the medians above.

*A4 times* (PC, from `D:/ReadTheStupidText-worktrees/reviews/s726a-tests.log.jsonl`, 2026-12-24, one run each on a busy PC):

| Group | Seconds | Median before (table above) |
| --- | --- | --- |
| scan-pwsh | 189 (load 56) | new group |
| scan-powershell | 266 (load 31) | new group |
| emulator-build-pwsh | 1.6 | 147 |
| root-pwsh | 50 | 51 |
| phone-pwsh | 42 | 59 |

Part A's normal run left these groups to GitHub, so the PC times come from `run --group <name>` runs; the two scan runs were made before `main` was merged in. GitHub's whole `selftests (pwsh)` job took 10 min 9 s and `selftests (powershell)` 11 min 9 s (run 51595885439, both passed).

*Decision for A2 and A3 (slice session, 2026-12-24).* The test program `test-map.mjs` has no key that exempts a group no line uses, and it stays a byte copy of ClaudeSkills, so part A does not change it. The mark is one `optional: true` line in `.claude/test-map.json` whose path is a made-up name that no tracked file has (its `why` says these groups run by name or on GitHub only); it names every `-powershell` self-test group and nothing else. The guard test holds that this one line matches no tracked file and that no other line names a `-powershell` self-test group, so no changed file ever picks one.

*Part A built (2026-12-24, PR #2464).* The scan groups; every line that picks a self-test group names the `-pwsh` groups only; the one optional marker line `run-by-name-or-on-github-only/powershell-self-tests`; the guard tests (17 of 17 pass).

*Changed while building:*

- `.github/workflows/tools-selftests.yml` and `tools/run-selftests-ci-form.ps1` needed no change; `tools/test-test-targets.ps1` did.
- The lines for `tools/test-targets.ps1` and `.github/workflows/tools-selftests.yml` pick root plus scan, because the switch-parameter scanner reads them.
- `tools-download-hold-powershell` is still picked on the PC for `tools/emulator/**`: it is not a `tools-selftests-` group, so A2 does not cover it.

**B. Every wide line goes to its real readers**

**Touches, part B:** `.claude/test-map.json` (over 20 lines), `.github/scripts/test-map-selftests.test.mjs` (over 20 lines), `tools/test-test-targets.ps1` (over 20 lines; added at the claim: it hard-codes which self-test groups a change picks), `.github/workflows/dinoreader.yml` (under 20 lines; added while building: its `pull_request.paths` must start it for every file the list sends to `dino-tests`)

**Waits for:** A (its lines name the scan group and the pwsh-only groups)

`.github/workflows/dinoreader.yml` changed because B's lines now pick `dino-tests` for `tools/dino/full-shelf-books.json`, `tools/dino/sound-words-test/apply_marks.py` and `tools/emulator/fold-profiles.json`, and the workflow did not start for them (`ship-targets.test.mjs`, Slice 699 C2 check).

- [x] **B1.** Lines for `tools/desktop-vm/checks/**`, `tools/desktop-vm/**`, `tools/phone/**`, `tools/dino/**/*.ps1`, the shared root scripts and `tools/run-selftests-ci-form.ps1`, each running the groups in the table above. `tools-node` is picked only by a path its tests live in or read.
- [x] **B2.** The non-script lines run their readers only, as in the table: the icon and book-builder lines, both `dino-icon.png` lines, the two fixture lines, the fonts, `PSScriptAnalyzerSettings.psd1`, and `tools/dino/iap-review-screenshot.png` (now `scripts-node`, fixing the bug above).
- [x] **B3.** Flow lines: every `.maestro` line drops emulator-build and emulator-nobuild (decision 3).
- [x] **B4.** The all-or-nothing assertion and its exception lists in the guard test are replaced by one table in the test: for each line of the list that names a self-test group, the groups it must name, with the reader (`file:line`) that justifies each. A line with a group the table does not justify fails; so does a self-test that reads a folder whose line lacks its group, for the readers listed in this file.
- [x] **B5.** `tools/emulator/**`: one line per script or script family where the readers are clear from the self-tests (for example a script only `test-store-screenshots.ps1` loads runs emulator-rest and scan, not the lint and build groups); `common.ps1`, `build-cache.ps1` and any script more than three families load keep all five emulator families. Write the resulting table into this file.
- [x] **B6.** The three lines whose readers were not proven: `tools/dino/icon/old-icon-hashes.txt`, `tools/dino/icon/old-ipa-icon-digests.txt` (readers found: `DinoIconFilesTests.cs:137-160`, `check-ios-icon.mjs:6-8`; why the shared groups are listed is not known) and `tools/dino/sound-words-test/requirements.txt` (likely `check-sherpa-pins`, run by `SherpaVersionPinTests.cs:14`). Find each reader; a line keeps a group only with its reader named in the line's `why`.
- [x] **B7.** Before and after, written into this file: `node .github/scripts/test-map.mjs pick --files-from -` for one file of each row of the table (group count before and after), and the run time of the after set for a Windows check script, a phone script and a flow, from one run of each under the PC lock. (PC lock)

*Part B built (2026-12-24, PR #2466).* The narrow lines in `.claude/test-map.json`; the `READERS` table in `.github/scripts/test-map-selftests.test.mjs`; the changed picks in `tools/test-test-targets.ps1`; the three trigger paths in `.github/workflows/dinoreader.yml`. No product screen or behaviour changed, so no analytics events.

**Part B: what a file under `tools/emulator/` picks (B5).** Every one also picks the two download-hold groups (the `tools/emulator/**` `add` line). Each reader is named in the line's `why` and in `READERS` of the guard test.

| File | Self-test groups |
| --- | --- |
| `common.ps1`, `build-cache.ps1` | emulator-build, emulator-lint, emulator-lintselftest, emulator-nobuild, emulator-rest, phonerun, scan |
| `activity.ps1` | the same, plus phone and root |
| `speed.ps1`, `dialog-guard.ps1` | all 10: the runner of every group loads them (`tools/run-selftests-ci-form.ps1:28`, `speed.ps1:3`) |
| `run-flows.ps1` | emulator-nobuild, emulator-rest, phonerun, scan |
| `install-debug.ps1` | emulator-nobuild, phone, scan |
| `lint-flows.ps1` | emulator-lint, emulator-lintselftest, emulator-nobuild, scan |
| `auto-apps.ps1`, `need-stubs.ps1`, `layout-check.lib.ps1` | emulator-nobuild, emulator-rest, scan |
| `layout-check.ps1`, `contact-sheet.ps1`, `store-captions.ps1`, `store-frames.ps1`, `store-screenshots.ps1`, `store-size-check.ps1`, `reset-dino-language.ps1` | emulator-rest, scan |
| `test-build-prune.ps1` / `test-lint-flows.ps1` / `test-no-build.ps1` | emulator-build / emulator-lintselftest / emulator-nobuild, each with scan |
| `test-build-key.ps1`, `test-download-hold.ps1` | scan |
| every other `test-*.ps1` | emulator-rest, scan |
| every other `*.ps1` | scan |
| `screenshot-frames.json` | emulator-lint, emulator-lintselftest, emulator-rest |
| `fixtures/*.txt` / the rest of `fixtures/` | emulator-rest / emulator-lintselftest |
| `fold-profiles.json` | none; `dino-tests` (`FoldBookTests.cs:70`) |
| `preflight.yaml`, `fold-follow.sh` | none: only a device run uses them |

**Part B: how many groups one file picks (B7, the counts).** Before = the list on `origin/main` after part A, which is why it is lower than "Today" in the table above.

| Changed file | Before | After |
| --- | --- | --- |
| `tools/desktop-vm/checks/dino-store.ps1` | 11 | 3 |
| `tools/desktop-vm/New-TestVm.ps1` | 11 | 5 |
| `tools/phone/test-run-checks.ps1` | 11 | 4 |
| `tools/phone/check-flow-ids.mjs` | 11 | 1 |
| `tools/emulator/common.ps1` | 13 | 9 |
| `tools/emulator/store-frames.ps1` | 13 | 4 |
| `tools/lease-common.ps1` | 11 | 8 |
| `tools/rtst-maintenance.ps1` | 11 | 5 |
| `tools/path-length.ps1` | 11 | 5 |
| `tools/detached-process.ps1` | 11 | 10 |
| `tools/recording-lock.ps1` | 11 | 2 |
| `tools/run-selftests-ci-form.ps1` | 11 | 10 |
| `tools/dino/upload-store-story.ps1` | 11 | 1 |
| `tools/dino/icon/expected-sizes.txt` | 12 | 1 |
| `tools/dino/icon/old-icon-hashes.txt` | 15 | 1 |
| `tools/dino/icon/old-ipa-icon-digests.txt` | 15 | 0 |
| `tools/dino/DinoReader.BookBuilder/Program.cs` | 12 | 1 |
| `tools/dino/promo/store/assets/images/dino-icon.png` | 12 | 1 |
| `tools/emulator/fixtures/mono-sigsegv-crash.txt` | 13 | 3 |
| `tools/phone/fixtures/timing-log.txt` | 11 | 2 |
| `tools/dino/promo/store/assets/fonts/Andika-Regular.ttf` | 11 | 1 |
| `tools/dino/iap-review-screenshot.png` | 11 | 1 |
| `tools/dino/sound-words-test/requirements.txt` | 16 | 2 |
| `PSScriptAnalyzerSettings.psd1` | 10 | 1 |
| `tools/crashes/pull-crashes.mjs` | 11 | 2 |
| `tools/cloud/ensure-dotnet.sh` | 11 | 1 |
| `.maestro/dino/back-cover.yaml` | 5 | 3 |
| `.maestro/rtst/speed.yaml` | 5 | 3 |

*B7 times* (one run of each after set on this PC, 2026-12-24 15:05 to 15:23, under the PC lock; groups run one after the other; every group exit 0). Each group is `tools-selftests-<name>-pwsh`.

| Changed file | Seconds | Groups (seconds) |
| --- | --- | --- |
| Windows check script, `tools/desktop-vm/checks/dino-store.ps1` | 275 | desktop-vm 23.3, root 55.7, scan 196.2 |
| Phone script, `tools/phone/test-run-checks.ps1` | 385 | emulator-rest 124.4, phone 46.5, phonerun 25.6, scan 188.9 |
| Flow, `.maestro/dino/back-cover.yaml` | 380 | emulator-lint 83.9, emulator-lintselftest 175.7, emulator-rest 120.7 |

MSBuild and dotnet processes were present beside the runs (CPU snapshots 12 to 68%), so the times are an upper guide. The before set was not timed.

**Part B: where the code differs from the table "What each changed file runs after this slice".**

- `speed.ps1`, `dialog-guard.ps1` and `tools/detached-process.ps1` keep all 10 groups, because the runner of every group loads them.
- Readers the table missed: `worker-node` reads `pull-crashes.mjs` and `report-problem-stub.mjs`; `dino-tests` reads `fold-profiles.json`, `full-shelf-books.json` and `apply_marks.py`; `tools-node` reads `picture-log.ps1`, `picture-review-copy.ps1` (through `after-save.ps1`) and the iOS video flows (`store-media.test.mjs:123`); emulator-rest checks that `stub-server.mjs` exists.
- `tools/dino/icon/old-ipa-icon-digests.txt` picks nothing: only `check-ios-icon.mjs` reads it, and no test runs that on the file.
- `phone` does not read `tools/emulator/run-flows.ps1`, and the lint and rest groups do not read `tools/path-length.ps1`.
- Scanners of the whole repo (`check-sherpa-pins.mjs`, the store-writes list check, `NoPictureInTheRepo_IsAnOldBookHugPicture`) are not counted as readers of each file.
- No tracked file under `tools/` or `.maestro/` reaches the two catch-all lines any more, so part C can remove them.

**C. No catch-all: a file no line names stops the run**

**Touches, part C:** `.github/scripts/test-map.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `.github/scripts/test-map-areas.mjs` (under 20 lines; added at the claim: it holds the old sentence C3 names)

**Waits for:** B (the per-folder lines must exist before the catch-alls go)

- [x] **C1.** Copy ClaudeSkills `skills/test-map/test-map.mjs` byte for byte as ClaudeSkills Slice 581 leaves it (`test-map-copy.test.mjs` passes on the PC). *Done alone on 2026-12-24, ahead of A and B (branch `fix/tm-copy-581`): Slice 581 was installed on the PC, so `scripts-node` failed there for every branch until the copy matched. The two cases in `ship-targets.test.mjs` that expected an unknown file to pick every group now expect the pick to stop and name it.*
- [x] **C2.** Remove the lines `tools/**` and `.maestro/**`. `node .github/scripts/test-map.mjs check` names no tracked file; every folder under `tools/` and `.maestro/` that holds tracked files has its own line with its real readers (a folder nothing tests gets a `none` line with its reason).
  *Built 2026-12-24:* both lines removed; `test-map.mjs check` exit 0.
- [x] **C3.** The comment and the `scope` step in `.github/workflows/tools-selftests.yml` (`:101-106`: "A path the list does not know picks every group") follow the new rule: an unknown path fails the step with the file named. The same old sentence is also in `.github/workflows/tests.yml` (above the step *Pick the suites*), `.github/scripts/ship-targets.mjs` (above `isDinoArea`), `.github/scripts/test-map-areas.mjs` (`sourceLines`) and `.github/CLAUDE.md`; editing `tests.yml` or `ship-targets.mjs` builds every app on merge, so leave those two for a change that edits them anyway.
  *Built 2026-12-24:* the `scope` step runs `pick` into a file; an unknown file fails the step and is named in an `::error::` line. Both `pick` calls carry `--base "$BASE"`, so a file `main` deleted after the pull request's base counts as deleted. The comments in `test-map-areas.mjs` changed. `tests.yml` and `ship-targets.mjs` are left alone, as above; the `.github/CLAUDE.md` sentence goes through the lift line below. `test-map.mjs` itself needed no change in this part.
- [x] **C4.** A test: a made-up file `tools/newfolder/x.ps1` and one under `.maestro/newfolder/` select no group and `pick` exits 1 naming them.
  *Built 2026-12-24:* the test runs the real `pick` on the made-up files: no group, exit 1, each file named. A second test pins the `--base` on the `scope` step's `pick` calls.

**From review of C1** (`D:/ReadTheStupidText-worktrees/reviews/tm-copy-581-high.md`): 1 important finding, fixed in the same change (`tools/test-targets.ps1` read the new exit 1 as a failed pick and lost the file's name). Small, not fixed:

- `.github/scripts/ship-targets.test.mjs`, "no job starts them": the assertion compares job names only, so it cannot fail; assert that no `JOB_GROUPS` predicate accepts a `desktop-*` group.
- The red pick step in `tests.yml` and `dinoreader.yml` does not print the unknown file's name (the `test-map-check` job of `pr-gate.yml` does, and `tools-selftests.yml` does since part C).
- `tools-selftests.yml` reads `git diff --name-only` with quoted names, so a changed file with a non-ASCII name would fail `scope` (no such file is tracked today).

**D. Every test group GitHub already runs is left to GitHub** (owner's yes, 2026-12-24)

- [x] **D1.** `dino-tests` and the area groups `dino-store`, `dino-shelf`, `dino-reading`, `dino-usage`, `dino-packs`, `dino-voices`, `dino-recording`, `dino-format` and `dino-other` carry the `github` mark. Their job is `suite` in `dinoreader.yml`: `test` plus a new Windows job, `test-windows`, for the Windows-only, ffmpeg and Debug-only cases (held by `WindowsOnlyTestsGuardTests`).
- [x] **D2.** `shared-debug-hooks` is marked, on the new workflow `shared-debug-hooks.yml` (editing `tests.yml` ships every app).
- [x] **D3.** `scripts-node` is marked (`release-scripts.yml`, with the missing paths added), and `tools-python` (ffmpeg installed; the `scope` step counts it).
- [x] **D4.** `tools-selftests-emulator-rest-pwsh` and `-powershell` are marked: the store captions step moved into `selftests`, and ffmpeg is installed there.

Kept on the PC: `desktop-open-book` and `desktop-page-turn` (they need the Hyper-V VM), and a new group, `scripts-node-owner` (two tests that need ClaudeSkills: the test-map copy and the store-writes checker), named only on lines of scripts and workflows.

Measured with the real picker (PC groups, and median seconds from the run logs; lock waiting comes on top and is not in these numbers):

| A change like | Before | After |
| --- | --- | --- |
| PR 2459 (664g) | 8 groups, 792 s | 1 group, 3 s |
| PR 2460 (444) | 2 groups, 140 s | 1 group, 3 s |

Left open (small, not fixed):

- When GitHub cannot be read or there is no open PR, everything still runs on the PC, and `dino-tests` plus the area groups run the same tests twice (needs a change in ClaudeSkills `test-map.mjs`).
- `tools-node` was already marked, but 3 content-store read-only tests skip on the GitHub runner (it runs as administrator).

**For CLAUDE.md (index pass), `tests/CLAUDE.md`:** a new test group gets a `github` mark when a GitHub job runs all of its tests on every file that picks it; a test GitHub skips needs a job that runs it before the group is marked. (Slice 726: docs/plan/slices/726-changed-tools-file-runs-only-tests-that-read-it.md)

**Verification**

- `node .github/scripts/test-map.mjs check` passes and `node .github/scripts/test-map.mjs run` passes on each part's branch.
- Part B: `pick` for `tools/desktop-vm/checks/dino-store.ps1` names desktop-vm, root and scan in `pwsh` and nothing else; for `tools/phone/test-run-checks.ps1` phone, phonerun, emulator-rest and scan; for `tools/dino/icon/expected-sizes.txt` `dino-tests` only.
- Part C: the two made-up files of C4.
- The pull request of each part shows GitHub's `selftests (powershell)` and `selftests (pwsh)` jobs running and passing.

**For CLAUDE.md (index pass), `tests/CLAUDE.md`:** replace the Slice 708 line ("a path under `.maestro/` that no narrower line names picks all of them") with: a changed file under `tools/` or `.maestro/` runs only the groups whose tests read it; the PC runs the `-pwsh` self-test groups, GitHub both shells; a file no line names stops the run, so a new folder gets its line (with the reader that justifies each group) in the same change; never add a line that names every self-test group without a reader for each.

**For CLAUDE.md (index pass), `.github/CLAUDE.md`:** replace "A file the list does not know picks every non-manual group." (line 140) with: a file the list does not know picks no group: `pick` exits 1 naming it, so `select` goes red (its jobs then run, fail closed) and so does the `scope` step of `tools-selftests.yml` (its self-test jobs do not start); a new file gets its line in the same change. (Slice 726: docs/plan/slices/726-changed-tools-file-runs-only-tests-that-read-it.md)

**For CLAUDE.md (lifted 2026-12-24), `.github/CLAUDE.md`, paragraph "Tool self-tests (Slice 212)":** the PC self-tests are now 20 groups (`scan` added, holding the three self-tests that read every script under `tools/`; a new self-test of that kind goes there); a changed file picks the `-pwsh` groups only; the `-powershell` ones run on GitHub, or on the PC with `test-map.mjs run --group <name>`. (Slice 726: docs/plan/slices/726-changed-tools-file-runs-only-tests-that-read-it.md)

**Out of this slice:** the time each self-test group itself takes (emulator-build and the two lint groups are 1 to 4 minutes each), and the reruns a slice makes after each edit.

## Review

**Part A.** Findings file `D:/ReadTheStupidText-worktrees/reviews/s726a-high.md`: 0 important, 2 small not fixed.

**Part B.** Findings file `D:/ReadTheStupidText-worktrees/reviews/s726b-high.md`: 1 important, fixed; 4 small, not fixed. Check pass over the fix, `D:/ReadTheStupidText-worktrees/reviews/s726b-check.md`: 0 important, 2 small, both about this file's text and corrected in it.

**Part C.** Findings file `D:/ReadTheStupidText-worktrees/reviews/s726c-medium.md`: 2 important (1 fixed; 1 not fixed here, the program is ClaudeSkills'), 3 small (#3 not fixed; #4 and #5 were text only and are corrected in this file). Check pass over the fix, `D:/ReadTheStupidText-worktrees/reviews/s726c-check.md`: no findings. No device check: tooling only.

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/s726a-high.md` findings 2/2 "the loop at the end of the A3 test cannot fail"
- Skipped #1 (`D:/ReadTheStupidText-worktrees/reviews/s726a-high.md`): "the loop at the end of the A3 test cannot fail" - small, so listed below and not fixed in this PR; the assertions above the loop do the real check.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s726a-high.md`): "this sentence becomes false with part A" - `.github/CLAUDE.md` is a shared file a feature branch does not edit; the lift line under *For CLAUDE.md* above carries the change to the index pass.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s726b-high.md` findings 5/5 "no longer runs the node tests that execute it"
- Fixed #1 (`D:/ReadTheStupidText-worktrees/reviews/s726b-high.md`): `tools/dino/picture-review-copy.ps1` has its own line with `tools-node` and the scan group.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s726b-check.md` findings 2/2 "the small-findings list cites the wrong line of"
- Fixed check #1 and #2 (`D:/ReadTheStupidText-worktrees/reviews/s726b-check.md`): the citation below and this section's part B record.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s726b-high.md`): "a change to the test list alone runs no test, so neither guard of the list runs (pre-existing)." - small, listed below and not fixed in this PR; the old list did the same.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s726b-high.md`): "the reader guard only checks that each cited `file:line` is a non-blank line." - small, listed below and not fixed in this PR.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s726b-high.md`): "the help still says a tools change gets `tools-node` and `tools-selftests`, which this slice makes untrue for narrowed paths." - small, listed below and not fixed in this PR.
- Skipped #5 (`D:/ReadTheStupidText-worktrees/reviews/s726b-high.md`): "flow files that Dino .NET tests read pick no `dino-tests` (pre-existing: the old list did not either)." - small, listed below and not fixed in this PR; the old list did not pick them either.
- review read: `D:/ReadTheStupidText-worktrees/reviews/s726c-medium.md` findings 5/5 "the index pass follows the tail"
- Fixed #1 (`D:/ReadTheStupidText-worktrees/reviews/s726c-medium.md`): both `pick` calls of the `scope` step carry `--base "$BASE"`.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s726c-medium.md`): "deleting a tools file with its line now runs no test" - `.github/scripts/test-map.mjs` is a byte copy of ClaudeSkills `skills/test-map/test-map.mjs` and is not edited here. For ClaudeSkills: judge a deleted file against the merge base's list, so it picks the groups it had. This is still open work for ClaudeSkills, not fixed anywhere yet.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s726c-medium.md`): "never sees a renamed file's old name" - small, listed below and not fixed in this PR.
- #4 and #5 (`D:/ReadTheStupidText-worktrees/reviews/s726c-medium.md`), text only, corrected in this file: the `.github/CLAUDE.md` lift line above, and the false tail of the `tests/CLAUDE.md` note removed.

#### Small review findings (not fixed)

- .github/scripts/test-map-selftests.test.mjs:114 the loop at the end of the A3 test cannot fail; the assertions above it do the real check (reviews/s726a-high.md #1)
- .claude/test-map.json:206 a change to the test list alone runs no test, so neither guard of the list runs; pre-existing (reviews/s726b-high.md #2)
- .github/scripts/test-map-selftests.test.mjs:251 the reader guard only checks that each cited `file:line` is a non-blank line (reviews/s726b-high.md #3)
- tools/test-targets.ps1:15 the help still says a tools change gets `tools-node` and `tools-selftests`, untrue for narrowed paths (reviews/s726b-high.md #4)
- .claude/test-map.json:286 flow files that Dino .NET tests read pick no `dino-tests`; pre-existing (reviews/s726b-high.md #5)
- .github/workflows/tools-selftests.yml:91 `scope` never sees a renamed file's old name; pre-existing; if ClaudeSkills fixes finding 2, add `--no-renames` here (reviews/s726c-medium.md #3)
- tests/Dino/DinoReader.Tests/WindowsOnlyTestsGuardTests.cs:27 the guard matches file names, not classes, and knows only three markers (reviews/s726d-high.md #3)
- .claude/test-map.json:198 a change to `dinoreader.yml` alone does not pick the guard that reads it (reviews/s726d-high.md #4)
- .github/scripts/test-map-selftests.test.mjs:17 missing space after a comma in `NOT_REPRODUCED` (reviews/s726d-check.md #2)

**Part D.** Findings file `D:/ReadTheStupidText-worktrees/reviews/s726d-high.md`: 2 important fixed, 2 small not fixed. Check pass `D:/ReadTheStupidText-worktrees/reviews/s726d-check.md`: 1 important fixed, 1 small not fixed.

#### From review

- review read: `D:/ReadTheStupidText-worktrees/reviews/s726d-high.md` findings 4/4 "The guard matches file names, not classes, and knows only three markers."
- review read: `D:/ReadTheStupidText-worktrees/reviews/s726d-check.md` findings 2/2 "Missing space after a comma in `NOT_REPRODUCED`"
- Fixed #1 and #2 (`D:/ReadTheStupidText-worktrees/reviews/s726d-high.md`): `test-windows` fetches the books, and `selftests` installs ffmpeg.
- Fixed check #1 (`D:/ReadTheStupidText-worktrees/reviews/s726d-check.md`): the expected lists in `tools/test-test-targets.ps1` hold the `scripts-node-owner` command.
- Skipped #3 (`D:/ReadTheStupidText-worktrees/reviews/s726d-high.md`): "The guard matches file names, not classes, and knows only three markers." - small, so not fixed in this PR; no wrong behaviour today.
- Skipped #4 (`D:/ReadTheStupidText-worktrees/reviews/s726d-high.md`): "A change to `dinoreader.yml` alone does not pick the guard that reads it." - small, so not fixed in this PR; it takes a later edit that removes a filter line.
- Skipped #2 (`D:/ReadTheStupidText-worktrees/reviews/s726d-check.md`): "Missing space after a comma in `NOT_REPRODUCED` (added by the last commit)." - small, style only, so not fixed in this PR.
- Second check pass `D:/ReadTheStupidText-worktrees/reviews/s726d-check2.md`: 0 important, 3 small not fixed: the comment at `tools/test-test-targets.ps1:30` overstates which lines carry the owner group; nothing checks that a line for scripts also names it (`.claude/test-map.json:181`); a missing space at `tools/test-test-targets.ps1:59`, 92 and 124.
