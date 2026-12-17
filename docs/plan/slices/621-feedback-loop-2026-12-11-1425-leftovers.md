# Slice 621 — Feedback loop 2026-12-11-1425: night-driver and device-tooling leftovers
*In progress (claimed 2026-12-12 17:00, part 2, night run 2026-12-12-0955).*
*Part 3 claimed 2026-12-12 22:25 (night run 2026-12-12-2209): this repo's items 13, 14, 15, 18, 33 and 35 (tools/phone, tools/emulator, tools/CLAUDE.md, Slice 592 text).*
*Part 4 claimed 2026-12-12 23:05 (night run 2026-12-12-2209): ClaudeSkills items 1, 2, 6, 10 and 27 (driver fetch retry, crashed-session record, brief templates, after-merge cwd, claim-prep line).*
**Product:** Shared
*In progress (claimed 2026-12-12, night run 2026-12-12-0955).*

*Plan-cleanup re-check 2026-12-16 03:xx (verdict unchanged: keep open, item 19 only). Read live: `gh run list --workflow=dinoreader-ios-sim.yml -L 4` now shows four `failure`s, newest 49692320135 (2026-12-16 01:23 UTC, sha 61ecd751a), so the simulator still fails before the Get pill step. Watch for item 1: the night logs `D:\ReadTheStupidText-worktrees\run-all-waves\driver-2026-12-15-1837.log`, `-2143.log` and `driver-2026-12-16-0039.log` hold no "origin fetch" line and none ended on a fetch (stop reasons: usage limit, no progress, no progress), so the retry has not yet been needed and the Watch stays open.*

*Plan-cleanup check 2026-12-16 (verdict: keep open; still one own-work item, item 19). Read live: `gh run list --workflow=dinoreader-ios-sim.yml -L 6` shows all six newest runs `failure` (newest 49667454904, 2026-12-15 22:50 UTC, sha 4bf404dc3), so the simulator still does not reach the Get pill step; `git grep` of Slice 646 on `origin/main` finds no item about the Get pill or `subscription.yaml`, so 646 does not own item 19 and it stays here. Item 19 waits on no outside event: its next step is the simulator's `StoryTile` cause (Slices 561 item 11 and 646), then run `subscription.yaml`. Watch line for item 1 unchanged.*

*Plan-cleanup check 2026-12-15 (verdict: keep open; one own-work item left, item 19). Read live: ClaudeSkills PR #724 is MERGED (2026-12-14 17:26 UTC, `gh pr view 724 -R ashkansirous/ClaudeSkills`), and the installed copies under `~/.claude/skills` already hold `MISSING CHECK PASS` (run-wave/wave-step.mjs) and `Invoke-OriginFetch` (run-all-waves.ps1), so the "merge #724, then run install.ps1" part of the resume line below is DONE (the stale text is kept below as history). Item 19 is still open: the last 8 `dinoreader-ios-sim.yml` runs (2026-12-15 06:04 to 19:42 UTC, newest 49630477466 on 9c25f7592) all concluded `failure`, and `StoryTile` never showing on the iOS simulator is the same cause Slice 561 item 11 and Slice 646 track; item 19's own step (the second Get pill after a purchase) cannot be reached until the simulator reaches the shelf. Next builder: take the cause from 561/646, then run `subscription.yaml` (or its iOS twin `ios-subscription-flip.yaml` pattern) on the simulator and fix the Get pill. Watch line for item 1 (driver fetch retry) stays in plan.md Outstanding work; install is now done, so it can be read from the next night's `driver.log`.*

*Plan-cleanup check 2026-12-12 (verdict: keep open, not started; no item is done). Read live: item 1 `Invoke-OriginFetch` is not on ClaudeSkills `origin/main` (6a30468), and the fix worktree `D:\ClaudeSkills-worktrees\raw-fetch-retry` still exists, so item 1 is open. Item 21 is confirmed: `.maestro/dino/subscription.yaml` line 2 still says "Written, not yet run". Item 45 is confirmed: the "Confirm App Store Connect received the build" step in `release-dino.yml` has no `timeout-minutes`. Item 5: `ledgerPath(cwd)` at `wave-gate.mjs:411` is unchanged. Item 46: `shell-write-guard.mjs:28` still lists printf as a known miss. Item 15: `Invoke-StayOnRestore` exists in `tools/phone/common.ps1:1121`, so the restore path is built and the miss is in a path that skips it. Item 32: the `s576-brief-gates` and `s576-part2` worktrees are still registered. All items are own work of this slice (leftover tooling); none waits on an outside event, except the next-night driver log in item 1's verify, which is a Watch line (see the index block). Every item is one change with a check; with 53 items the slice should be split by the index pass or built in several waves.*

*Plan-cleanup check 2026-12-12 21:24 (verdict: keep open; items 1, 2, 4, 6, 10-15, 18-20, 22-27, 29-37, 39-44, 46-48, 50, 52, 53 still open). Read live: item 1 is still not shipped: `git grep Invoke-OriginFetch origin/main` in ClaudeSkills (f0bc4b7) finds nothing, and `D:\ClaudeSkills-worktrees\raw-fetch-retry` still holds the uncommitted `run-all-waves.ps1` edit (16 lines). Items 3, 5, 7-9, 12, 16, 17, 21, 28, 38, 45, 49, 51 re-read as built (ClaudeSkills PR #702 merged; `release-dino.yml:412` has `timeout-minutes: 40`; `test-no-build.ps1:51` is 180 s; `subscription.yaml` header gone). Overlap with Slice 627 (PR #704 and #1959 merged): its item 24 made `check-review-skips.mjs` exit 2 with a usage line on a directory (`check-review-skips.mjs:402`), which settles the crash half of item 41, but `brief-templates.md` lines 47 and 52 still give the `<worktree>` form, so item 41 stays open for that and the `--help`/file-name parts. Item 25 (`brief-plan-guard.mjs:138` now skips `Context:` lines, Slice 576 item 41) is half built: the `cp`/`Copy-Item`/`git checkout` overwrite part is not read as done. Item 46: `shell-write-guard.mjs:28` still lists printf as a known miss. Item 26: `Invoke-LedgerRotate` is now also called at `run-all-waves.ps1:1662` and `:1708`, but no pool-2 driver run is recorded, so the item stays open. The Watch on the next night's driver log (item 1 "Verify: ... the next night's driver log") is moved out of the slice into the Outstanding work Watch line; the item is closed by its test. No outside wait remains in the slice. 53 items in one slice is too many for one builder: the index pass may split the ClaudeSkills items (1, 2, 4, 6, 10, 11, 24-27, 29-32, 36, 37, 39-44, 46-48, 50, 52) from the repo/device items.*

*Plan-cleanup check 2026-12-13 14:48 (verdict: keep open; the same 13 items, re-read live, none done). ClaudeSkills `origin/main` 5cd0cf9: item 4 `reviews-fresh` (wave-step.mjs:825) lists the stale files but not the missing check pass; item 10b `ff-primary.mjs` header still says an incoming overwrite blocks, no backup; item 11 no `needs_you` text in `skills/run-wave`; item 24 only text at `all-waves-supervise.md:11`, no hook; item 25 no `Context:`/`Background:` skip in `brief-plan-guard.mjs`, no `git restore`/`checkout` handling in `findings-append-only-guard.mjs`; item 26 `Invoke-LedgerRotate` also at lines 1622, 1779, 1825, 1839, still no pool-2 run recorded; item 29 `line-endings.mjs` has `--ref` (Slice 29 item 52) but the working copy is still the default; items 30 and 31 no matching text in `skills/`; item 32 both worktrees still registered, clean, PRs #696 and #698 MERGED, so removal is safe. This repo: item 22 no `userFraction` hit in `.github`/`tools`; items 19 and 20 `subscription.yaml` last touched 2026-12-12 (header fix only). No outside wait in the slice.*

*Plan-cleanup check 2026-12-13 (verdict: keep open; 13 own-work items left: 4, 10b, 11, 19, 20, 22, 24, 25, 26, 29, 30, 31, 32). Read live: the other 14 items listed in Slice 636 stayed here by its split; 636 holds the rest. Item 23 ticked (last 6 `dinoreader-android.yml` runs all success). Item 1 is built (ClaudeSkills PR #705, part 4), so the Watch on the next night's driver log is the only follow-up; no other outside wait is in the slice. Still open on ClaudeSkills `origin/main` (5c13819): item 4 (`reviews-fresh` exists but does not print the missing check pass), 10b (`ff-primary.mjs` still blocks on an untracked file), 11 (no `needs_you` handling in run-wave), 24 (only text at `all-waves-supervise.md:11`, no hook), 25 (no `Context:` skip hit in `brief-plan-guard.mjs`; no `cp`/`Copy-Item`/`git restore` handling in `findings-append-only-guard.mjs`), 26 (`Invoke-LedgerRotate` is also called at lines 1779, 1825 and 1839, but no pool-2 run is recorded), 29 (`line-endings.mjs` has no blob-by-default read), 30 and 31 (no matching text in `skills/`), 32 (`D:\ClaudeSkills-worktrees\s576-brief-gates` and `s576-part2` still registered). Item 19 and 20: `subscription.yaml` still holds the "See plans in the Store" step with no scroll check; no simulator rerun since. Item 22: `play-alpha-catch-up.mjs` exists; no `userFraction` hit in `.github`, so the fix is not built. Device checks stay in `unverified.md` and do not hold the slice.*

*In progress (claimed).*

**Touches:** ClaudeSkills `skills/run-all-waves/`, `skills/run-wave/`, `skills/branch-sweep/`, `skills/feedback-loop/`, `agents/ship-branch.md`, `home/settings.json` (item 24 hook registration only); this repo `.github/scripts/play-alpha-catch-up.mjs` (+ test), `.github/workflows/play-alpha-catch-up.yml`, `src/Dino/DinoReader.App/`, `.maestro/dino/subscription.yaml`, `tools/phone/`, `tools/CLAUDE.md`.

*Part 5 built 2026-12-14 (night run 2026-12-14-0034): items 4, 10b, 11, 20, 22, 24, 25, 26, 29, 30, 31 and 32; item 19 stays open until the iOS simulator run of `subscription.yaml`, which comes after the push.*

## Decisions

- **How `main-shell-guard` knows a night session (item 28; recorded 2026-12-15, Slice 635 item 30; an obvious choice taken without asking the owner):** the session is a night session when `AGENT_BOARD_ROLE` starts with `night`, or its working folder sits in a night folder named `yyyy-MM-dd-HHmm` (`isNightSession`, ClaudeSkills `skills/run-wave/main-shell-guard.mjs`). Only then does the denial name `watch-agents.mjs --until-attention` as the way to wait, because ending its turn would end the session.

## Work items

ClaudeSkills (branch and PR in D:\ClaudeSkills, merged, then `install.ps1`):

- [x] 1. *(Built, part 4: ClaudeSkills `Invoke-OriginFetch`, 3 tries, 30 s then 90 s apart; test `driver-621-leftovers.test.mjs`; ClaudeSkills PR #705 merged.)* **One failed `git fetch origin` ended the night with 19 slices left** (status.json `stopReason` at 23:34; a fetch at 00:04 worked). The fix is written, uncommitted, in worktree `D:\ClaudeSkills-worktrees\raw-fetch-retry` (branch `fix/raw-fetch-retry`): `Invoke-OriginFetch` retries 3 times, 30 s then 90 s apart, and logs each failure. The loop's ship and merge of it was refused by the auto-mode permission check. Ship it, and add a test in `run-all-waves.test.mjs` that a failing first fetch does not stop the run. Verify: the test. (The next-night driver log read moved to the plan.md Watch line, plan-cleanup 2026-12-12.)
- [x] 2. *(Built, part 4: exit -1 plus an empty log is "crashed"; one shared-cause line per cluster; a `resume:` line in the stub; sessions the driver itself killed or stopped are not counted; ClaudeSkills PR #705 merged.)* **slice-618 and housekeeping-4 ended with exit -1 and 0-byte logs within 2 s of each other (23:12:54 and 23:12:56)**, which points to one machine-wide event. The driver logged no cause and wrote no trace (Slice 575 item 15 promises one for an empty log). Make the driver record exit -1 plus an empty log as "crashed", write a `resume:` line for the slice, and log one cause line when several sessions die together. Verify: a driver test that feeds a -1 exit with an empty log.
- [x] 3. (done: skipped jobs are neutral in `live-checks.mjs`, test updated; ClaudeSkills PR #702 merged) **`live-checks.mjs --jobs` marks every untagged line "release not live" when any job is skipped** (`live-checks.mjs` lines 95-99; the RTST and `select` jobs are always skipped now). All 559 lines were marked not live, and the session had to rerun with a job list by hand. Count a job skipped by design as neutral, and update `live-checks.test.mjs:71` to match. Verify: the test.
- [x] 4. *(Built, part 5: `wave-step.mjs reviews-fresh` now adds `MISSING CHECK PASS` with the code files changed after the newest review file (suite result files do not count as a review); test in `wave-step-fresh.test.mjs`; ClaudeSkills PR #724, draft.)* **The merge gate refused Slices 615 and 617 for code changed after the last review** (about 14 minutes and two check passes on 617). `skills/run-wave/gate.md:67` already says to plan the check pass at once. Make `wave-step.mjs reviews-fresh`, or the ship-branch pre-merge step, print the missing check pass before ship. Verify: a test with a code change newer than the last review file.
- [x] 5. (done: `wave-gate.mjs stage` falls back to `--repo` with a one-line hint and a clear error for a bad `--repo`; ClaudeSkills PR #702 merged) **`wave-gate.mjs stage` fails when run from the worktrees folder** (`ledgerPath`, `wave-gate.mjs:411-416`, `git rev-parse` with no fallback; seen on slices 480, 561 and 601). Fall back to the `--repo` argument and print a one-line hint. Verify: a test run from a non-repo cwd.
- [x] 6. *(Built, part 4: `brief-templates.md` no longer carries the copied `plan-not-needed` number and now holds the batch-release, `## Review` and `run-checks` rules; test `brief-templates-621.test.mjs`; ClaudeSkills PR #705 merged.)* **Brief templates keep producing hook denials:** the `plan-not-needed:` example number is copied into briefs (601, housekeeping-1); "batch release: yes" went into a claim commit (604); a merge brief lacked `## Review` (561). The briefs also named other slice numbers and asked `run-checks` (which has no Write tool) to write a file, three times. Fix `brief-templates.md`. Verify: the brief-plan-guard test on the template text.
- [x] 7. (done: `merge-close.md` reads `merge-gate.mjs --explain` into the merge brief; ClaudeSkills PR #702 merged) **The coordinator briefed a merge from memory, not from `merge-gate.mjs --explain`** (PR #1846: the agent dropped `[skip ci]`, the classifier refused, and the session stopped on a question one read could answer). Add "read `merge-gate.mjs --explain` into the merge brief" to the run-wave merge step.
- [x] 8. (done: `implement-slice` and `device-test` never hand back a run in flight; ClaudeSkills PR #702 merged) **Agents handed back "waiting on my own background run" 8 times** (slices 601 and 606, iOS simulator runs of about 23 minutes each), and each hand-back cost a re-dispatch. Add to `implement-slice` and `device-test`: never hand back while your own CI or device run is in flight; hold the run id and watch it.
- [x] 9. (done: `next-slice.mjs` honours `**Needs:** interactive`, headless runs skip it, non-interactive wording is not matched; ClaudeSkills PR #702 merged. Open note, not ticked: slices 611 and 618 still need the `**Needs:** interactive` line added in their own slice files.) **The driver offered slice 611 to headless sessions, but it needs the interactive `Artifact` tool** (resume note on `origin/feat/s611`). Add a placement or capability tag that `next-slice.mjs` honours. Verify: `next-slice.mjs` skips a slice that has the tag.
- [x] 10. *(Built, part 4, first half: `after-merge` changes to the repo root and retries `worktree remove` once; ClaudeSkills PR #705 merged. The `ff-primary.mjs` half is item 10b.)* **Worktree removal after merge hit "Permission denied" 6 times** (s561-3, s607, s458-3, s605, s561-4, s604), because the session's own shell was inside the folder. `after-merge` should change to the repo root first and retry once. Also check whether `ff-primary.mjs` backs up an untracked file in the way (on 604, `picture-log.jsonl` blocked it).
- [x] 10b. *(Built, part 5: an untracked file in an incoming file's way is backed up byte for byte under `refs/ff-primary-backups/<stamp>-untracked`, moved out, and the fast-forward goes on; a nested repo, link, junction, ignored file, folder/file clash or a file changed after its backup still blocks; ClaudeSkills PR #724, draft.)* **`ff-primary.mjs` does not back up an untracked file in the way** (read in part 4): it prints BLOCKED with the file's path and stops. Decide: back the file up, or move it out of the way.
- [x] 11. *(Built, part 5: rule in `run-wave/coordinator-rules.md` to open a task card with `ask_human` for a question about a planned slice, pinned by `leftover-rules-621.test.mjs`; ClaudeSkills PR #724, draft.)* **The board refuses `needs_you` on a planned slice's card**, so a coordinator question stayed in chat only (601). Have the coordinator open a task card for the question.
- [x] 12. (done: Write/Edit-only line in `agents/update-docs.md`; ClaudeSkills PR #702 merged) The `update-docs` agent wrote with a shell heredoc and created `tmp/` (601). Add the Write/Edit-only line to `agents/update-docs.md`.

This repo:

- [x] 13. *(built, part 3: `preflight.ps1` now sets its own 90 s deadline (`Get-PreflightDeadline`, never later than the caller's), so every adb call is capped to what is left and a check that starts after it is a FAIL "not run: the preflight's own time ran out" instead of the caller's silent 2-minute timeout; each check slower than 3 s logs `waited N s for '<name>'`; the not-charging NO-GO quotes what `dumpsys battery` said. Tests in `test-phone-leftovers.ps1`, fake adb, no device: pwsh and powershell 5.1 pass. NOT proven on the real S21: the cause of the original 2-minute wait could not be read without touching the phone, so this makes the next one diagnosable and bounded; re-read the next `preflight.md` for the `waited` lines.)* **The S21 pre-flight "timed out after 2 minutes" (`preflight.md`, 14:25) while `adb devices` listed `R3CR30FQT0V device`**, so the phone went unused all night (604 items 3-4 and 606 item 1 not run). It was read again at 00:06 on 2026-12-12: attached. Find what the pre-flight waits on (screen unlock, charge state), log it, and fix it. The phone also showed "not charging on USB, NO-GO" (601), which nobody investigated. Verify: `tools/phone` pre-flight returns within 2 minutes with the phone attached.
- [x] 14. *(built, part 3: `lease.ps1 -Take` records the installed build (`versionCode` + `lastUpdateTime` of each dev app) in `installed-<key>.json` under the lease folder (`Save-InstalledBuildForLease`); `run-flows.ps1` compares before each flow (`Get-RunBuildChange`) and turns a changed build into a SKIP "REFUSED: the installed <pkg> changed since the phone lease was taken"; its own install step clears the record, a lease release removes it. Tests in `test-phone-leftovers.ps1`: pwsh and powershell 5.1 pass.)* **A foreign build was on the shared phone during a measurement** (installed 22:30:31 by an unidentified session; the "Live checks (final)" session brought the store app to the front), and rerun briefs said "do not reinstall", so the foreign build was measured twice. Record the installed build key when the lease is taken, and make `run-flows.ps1` refuse to measure if it changed. "Installed key differs from cached key" warnings were never followed up.
- [x] 15. *(built, part 3: cause = `preflight.ps1 -Fix` always wrote its stay-on record as owner `hand`, and a lease owner's release leaves a `hand` record alone, so a run that held the lease with no earlier record never put the value back. Now the record takes the lease owner when a session holds the lease (`Resolve-StayOnRecordOwner`); `preflight -Restore` still restores `hand` ones. Test in `test-phone-leftovers.ps1`: pwsh and powershell 5.1 pass.)* **`stay_on_while_plugged_in` was not restored after a run** (601), although Slices 225 item 11 and 236 item 6 say the lease restores it (`Invoke-StayOnRestore`). Read the value before and after a `preflight.ps1 -Fix` and a `run-flows.ps1` run, and fix the path that skips it.
- [x] 16. (done: limit loosened 60 s -> 180 s at `test-no-build.ps1:51`) `selftests (powershell)` flaked on the 60 s limit at `tools/emulator/test-no-build.ps1:51` ("run-flows -NoBuild: quick expected True got False"; passed on rerun, PR #1875). Measure elapsed time against load, or loosen the limit.
- [x] 17. (done: `ms` = span first event to reporting event, not freeze time; in `LayoutPassTally.cs` summary and `tools/CLAUDE.md`) The `[Layout] slow ms=` field was read as freeze time and the user was told the wrong thing, then corrected (the 601 coordinator, about the 601 fix). Say what the field counts in the stall meter's comment and in `tools/CLAUDE.md`.
- [x] 18. *(done, part 3: lesson added to `tools/CLAUDE.md`.)* A UI dump taken after the flow's clean-up led to "the Store lists only 3 books" (the Get pill was below the fold). Add to the device-test lesson list: read the dump taken before clean-up, and scroll before saying an element is missing.

Product follow-ups found in Slice 601's "Follow-up work this slice does not hold" (listed there with no owner):

- [x] 19. *(Flow half built, part 5: `subscription.yaml` centres the second Get pill before tapping it (`centerElement: true`), because iOS reports the full frame of a row the list clips. Done in part 6: the iOS simulator run 50086730226 passed `subscription.yaml` (success); earlier failures on 2026-12-14, runs 49235212790 and 49251854293, were at `Assert that id: StoryTile is visible` right after skip-first-run. Built on branch feat/s621-6 (PR #2121): `subscription.yaml` waits on visible text ("Continue", "Good Enough") because iOS does not expose the StoryTile / FirstRunLanguage ids; on iOS every hook now goes through new `.maestro/dino/helpers/ios-hook.yaml` (openLink `dino-test://`, optional Open tap) because `launchApp` with `stopApp:false` does not deliver launch arguments to a running iOS app (run 49914508443: first-run page stayed up after skip-first-run); `dinoreader-ios-sim.yml` copies a flow's `helpers/` next to the sed-copied flow.)* On the iOS simulator, the second sold book's Get pill never goes away after a purchase (`Assert that "Get( .*)?" is not visible... FAILED`). Reproduce it on the simulator flow, then fix it. Verify: `subscription.yaml` passes that step.
- [x] 20. *(Built, part 5: "See plans in the Store", "Subscribe again" and Settings' Subscription row call `StorePage.RequestPlans()` before the tab switch and the Store scrolls to the plans (`StorePage.Plans.cs`); `subscription.yaml` waits for the card without scrolling and expects `store scrolled to plans ok=True`; passed on the S21.)* The Store tab keeps its old scroll position when "See plans in the Store" is tapped. Scroll to the plans. Verify: a flow step.
- [x] 21. (done: header sentence removed) `.maestro/dino/subscription.yaml` still has the stale "Written, not yet run" header. Remove it.
- [x] 22. *(Built, part 5: a staged or halted alpha is never written over; alpha drafts and halted releases newer than the copied build are sent back as read; a halted or draft alpha no longer counts as up to date; in-review and a second edit conflict end the run red; `parseAccount` in `play-upload.mjs` never quotes the secret; tests in `play-alpha-catch-up.test.mjs` and `play-upload.test.mjs`.)* Slice 605 review skips that are behaviour bugs, not nits: the Play alpha PUT drops `userFraction` and any other alpha release (a staged alpha rollout ends); a halted or draft alpha with a higher code counts as up to date; a JSON.parse error can echo part of the secret. Also (Slice 636 item 53e): Slice 605 skip #6 (an in-review alpha ends green with only a warning) and review-2 #2 (a 409 edit conflict is swallowed). Fix each in `play-alpha-catch-up` with a test.
- [x] 23. *(done, read 2026-12-13: `gh run list --workflow=dinoreader-android.yml -L 6` shows the 6 newest runs, 04:55 to 10:02 UTC, all `success`; the failure did not repeat in the 3 runs asked for. Reopen only if it fails again.)* Slice 615's ARM64 build failed once with MSB4018 on `Sirous.Reading.Infrastructure.deps.json` (passed on rerun; the second target framework may make the race likelier). Read the next 3 ARM64 `build` runs and fix it if it repeats.

From pass 1 range B (ClaudeSkills unless named):

- [x] 24. *(Built, part 5: the existing Stop hook `question-stop.mjs` blocks a reply that names a clock time when the turn never read the clock; tests in `question-stop.test.mjs`; ClaudeSkills PR #724, draft.)* Slice 576 item 18 shipped the rule as text only; its own line says the hook is NOT built. Build the hook: a reply that names a clock time must follow a `date` call in the same turn. Verify: a hook test.
- [x] 25. *(Built, part 5: `findings-append-only-guard.mjs` refuses `cp`/`Copy-Item` onto, and `git checkout`/`git restore` of, a findings file; rarer spellings still pass and are listed as small findings below. The `Context:`/`Background:` half is not changed: Slice 576's From review already holds its reasoned skip (item 41 chose the exemption). ClaudeSkills PR #724, draft.)* Slice 576 check pass findings with no skip line anywhere: `brief-plan-guard.mjs:140` lets `Context:` and `Background:` lines hide slice numbers (rated important), and `cp`, `Copy-Item`, `git checkout` and `git restore` can still overwrite an append-only findings file. Fix both, or write a reasoned skip into Slice 576's From review.
- [x] 26. *(Built, part 5: the driver rotates on every pool tick, slice sessions running or not, `ledger-rotate.mjs` leaves a ledger that changed under it, and it shares a lock (`ledger-lock.mjs`) with `wave-gate stage`; a driver test with pool 2 and fake sessions sees a rotation while both slices run; ClaudeSkills PR #724, draft.)* Slice 576 part 2 check nits: ledger rotation is skipped whenever any slice runs, so with a pool above 1 it rarely happens (item 2 is ticked, but rotation is mostly inert). The `poolIdleSince` / `Invoke-LedgerRotate` driver code was only read, never run. Rotate on idle ticks too, and run the driver once with pool 2 to see a rotation.
- [x] 27. *(Built, part 4: `claim-prep` writes `*In progress (claimed).*` itself, replacing any `*Planned...*` line; ClaudeSkills PR #705 merged.)* The ship-branch claim mode refused "nothing to commit" three times (592, 576, 615), and the coordinator hand-wrote a claim line each time. `wave-step.mjs claim-prep` writes the `*In progress (claimed).*` line itself.
- [x] 28. (done: the denial names `watch-agents.mjs --until-attention` in night sessions, detected by `AGENT_BOARD_ROLE` starting with `night` or a cwd in a `yyyy-MM-dd-HHmm` folder, with a test; ClaudeSkills PR #702 merged) The `main-shell-guard.mjs:33` denial tells a headless night session to "end the turn instead of sleeping", but ending the turn ends that session (613, 592). In a night-folder session, name `watch-agents.mjs --until-attention` instead. Add a test.
- [x] 29. *(Built, part 5: `line-endings.mjs` no longer reports mixed endings for a tracked file git stores as LF and converts; doubled and lone CR are still reported; test in `line-endings.test.mjs`; ClaudeSkills PR #724, draft.)* `line-endings.mjs` on a working copy under `core.autocrlf` reports false mixed endings (brief-plan-guard.mjs: 285 CRLF and 8 LF in the working copy, LF in HEAD). Read the stored blob for a tracked file by default.
- [x] 30. *(Built, part 5: `run-wave/cloud.md` says every cloud slice rewrites the routine prompt first; ClaudeSkills PR #724, draft.)* The cloud routine worker-1 prompt was overwritten with the Slice 613 brief, and only the night folder says so. Write "every cloud slice rewrites the routine prompt first" in `cloud.md` or the slice-runner.
- [x] 31. *(Built, part 5: `agents/ship-branch.md` never sends an empty body and reads it back after an edit; the size test before the push was already its step 5a; ClaudeSkills PR #724, draft.)* ship-branch: one `gh pr edit` with an empty body file wiped a PR body (576, restored), and the skill-size test ran after the push. Never pass an empty `--body-file`, read the body back after an edit, and run the size test before the push.
- [x] 32. *(Done, part 5: read 2026-12-14, neither `git worktree list` nor the worktrees folder holds `s576-brief-gates` or `s576-part2`.)* The leftover ClaudeSkills worktrees `s576-brief-gates` and `s576-part2` are still on disk though PRs #696 and #698 merged. Remove them if they are clean.
- [x] 33. *(done, part 3: run 48853040057 failed at `Assert that id: StoryTile is visible`, not from a crash; the Duo 403 is "Incompatible device" for runtime iOS-27-2 and the step falls back to iPhone-17e. Slice 592 text corrected and its Not-yet-verified Item 3 line now names `screenshots--ios-back-cover-<lang>.png` (the staging prefix is the parent folder `screenshots`, never the flow name: a workflow fix is a separate finding, `.github/workflows/dinoreader-ios-sim.yml` is outside this slice's Touches).)* This repo, Slice 592: the iOS simulator Boot step's `simctl create ... iPhone-Duo` was refused with 403 (run 48853040057), and nobody read why. The session's account ("app crashed or killed at 19:13:50Z") and the plan-cleanup note ("Assert that id: StoryTile is visible") disagree about why that run failed. Re-read the run log, fix the Slice 592 text, and change its *Not yet verified* line 39 to the real file names (each file is prefixed `<flow>--`).
- [x] 34. *(moved to Slice 636 by Slice 635 item 76, 2026-12-13; text unchanged there)*
- [x] 35. *(built, part 3: `tools/phone/check-flow-ids.mjs` (+ `check-flow-ids.test.mjs`, 8 tests pass; `entry-points.test.mjs` passes): checks the ids and texts of the flows added or changed against `origin/main` (or the files given, or `--all`) against `src`, `content` and the test-store fixtures; a missing one prints `MISSING <file>:<line>` and exits 1. Run `node tools/phone/check-flow-ids.mjs` before the reviews. Not wired into a CI workflow (outside Touches); `--all` today reports 40 regex-free texts built from format strings or sentinels in older flows, so it is meant for new flows only.)* A new scripted flow and its test-store precondition (the second sold book in the Debug test store) went through four review rounds without ever being checked; it cost about 40 minutes (Slice 601). Add a fast static check before the reviews: every id and text a new Maestro flow asserts exists in the app code or test-store fixture. Check: a flow naming a missing id fails the check.
- [x] 36. *(moved to Slice 636 by Slice 635 item 76, 2026-12-13; text unchanged there)*
- [x] 37. *(moved to Slice 636, same)*

Pass 2 of the loop (ranges A-C, 2026-12-12) added items 38-53. The ClaudeSkills ones go through a ClaudeSkills branch.

- [x] 38. (done: `board.mjs` open-item regex matches the `- [ ] N.` format, with a test; ClaudeSkills PR #702 merged) ClaudeSkills `board.mjs`: the `mark_done` open-item guard regex `/^\s*\d+\.\s+\[ \]/` misses the `- [ ] N.` format, so Slice 606's card closed with items 1, 4, 5 and 6 open. Match `^\s*(?:[-*]\s+)?(?:\d+\.\s+)?\[ \]`. Check: a test with 606's file shape refuses the close.
- [x] 39. *(moved to Slice 636, same)*
- [x] 40. *(moved to Slice 636, same)*
- [x] 41. *(moved to Slice 636, same)*
- [x] 42. *(moved to Slice 636, same)*
- [x] 43. *(moved to Slice 636, same)*
- [x] 44. *(moved to Slice 636, same)*
- [x] 45. (done: `timeout-minutes: 40`, since the script itself waits up to 30 min; actionlint on `release-dino.yml` exits 0, run by the reviewer) `release-dino.yml:417`: the confirm step has no `timeout-minutes`. Add one. Check: actionlint passes and the value is set.
- [x] 46. *(moved to Slice 636, same)*
- [x] 47. *(moved to Slice 636, same)*
- [x] 48. *(moved to Slice 636, same)*
- [x] 49. (done: `claim-prep` reads the resume PR only from structured ledger fields, with tests; ClaudeSkills PR #702 merged) `wave-step.mjs claim-prep` read "PR #1797" from free ledger prose and returned `resume PR #1797`. Read resume PRs only from structured fields. Check: a test with that prose returns `new`.
- [x] 50. *(moved to Slice 636, same)*
- [x] 51. (done with item 9: same `next-slice.mjs` tag; slice 618 still needs the tag line in its own file; ClaudeSkills PR #702 merged) Item 9 also covers Slice 618: it needs the canvas mock imported, which only an interactive main thread can do, so the driver must not pick it in a headless night.
- [x] 52. *(moved to Slice 636, same)*
- [x] 53. *(moved to Slice 636, same; 53(e) joins item 22 here)*

Done when every item is ticked with its check.

#### From review

- Skipped #4 (`reviews/621-3-high.md`): "tools/phone/check-flow-ids.mjs:18, nit. `inputText` is in TEXT_COMMANDS, but it types text into a field; it does not look for text on screen." - `inputText` is kept on purpose: flows type text that is also shown on screen (a title, a search word) and a typo there is worth catching; the check is advisory for new flows and a false MISSING on a typed sentence is cheap to read.
- Skipped #5 (`reviews/621-3-high.md`): "tools/phone/check-flow-ids.mjs:62, nit. `idExists` accepts any `<prefix>-<suffix>` / `<prefix>_<suffix>` id when the prefix text appears anywhere in the corpus." - the prefix rule is there so ids built at run time (`ShelfAudioCard-sv`) are not false MISSING; a stricter rule brings back many false MISSING lines, and a missed typo still fails on the device flow itself.
- Skipped #6 (`reviews/621-3-high.md`): "tools/phone/check-flow-ids.mjs:119, nit. With no arguments the check diffs the working tree against `origin/main`, not the merge base." - an advisory check; a branch behind main can show main's flows, which the author reads and ignores; not a correctness fault of the runner. The note's count (40 vs 28) is left for update-docs.
- Skipped #7 (`reviews/621-3-high.md`): "tools/phone/preflight.ps1:25, nit. A hard 90 s deadline is set before any adb call; once it passes, every later check is FAIL "not run: the preflight's own time ran out", and a check mid-call is cut to the time left." - the 90 s cap is the requested behaviour of item 13 (preflight must end inside the caller's 2-minute wait and say what it waited on); slow checks already log their wait, so a slow phone can be told from a hang.

- Skipped #5 (`reviews/621-3-medium.md`): "tools/phone/check-flow-ids.mjs:34-36, nit. Values skipped (contain `:`, regex chars, sentinel) are never printed, though the header says "counted"." - a nit: the skipped values are advisory output only and never change the verdict.
- Skipped #7 (`reviews/621-3-medium.md`): "tools/phone/lease.ps1:44, nit. The no-phone `-Release` leaves `installed-<phone>.json` behind (stay-on record kept deliberately; the installed-build record has no such need)." - harmless: the leftover record is overwritten at the next Take.
- Applied from `reviews/621-3-medium.md`: #1 and #2 (the earlier high-pass skips #4 and #5 of `reviews/621-3-high.md` are superseded: `inputText` is out of TEXT_COMMANDS and `idExists` needs an exact id or a literal prefix the code extends), #3 (unread checks print `[UNREAD]` and end `PREFLIGHT NO-GO` with one "timed out before reading" reason, never per-check FAILs), #4 (`Get-RunChecksOwner`), #6 (`AMR`, one-line exit 2).

- Skipped #3 (`reviews/621-high.md`): ".github/workflows/release-dino.yml:412, nit. `timeout-minutes: 40` is a hand-copied margin over `WAIT_SECONDS = 1800` in `.github/scripts/asc-confirm-build.mjs:20`" - the 40 is a hand-linked margin over `WAIT_SECONDS`, commented at the line; a tying test is optional and not worth a new test.
- Skipped #4 (`reviews/621-high.md`): "tools/emulator/test-no-build.ps1:51, nit. "quick (no build)" limit loosened 60 s to 180 s without finding why it flaked" - the flake cause was not found, so the wider bound was chosen on purpose; it is not a defect.
- Skipped #5 (`reviews/621-high.md`): "src/Dino/DinoReader.App/Testing/LayoutPassTally.cs:12-14, nit. The summary carries a Slice 621 history clause" - the comment text duplicates `tools/CLAUDE.md` on purpose; the content is accurate, and trimming it is a style choice.

Part 3 (this repo, items 13, 14, 15, 18, 33, 35: built 2026-12-12). Item 13 bounds and diagnoses the preflight wait, but the original cause of the 2-minute wait was not read: re-read the next `preflight.md` for `waited` lines. Device check on the S21 (USB): preflight GO in 2.55 s; `stay_on_while_plugged_in` 15 before and after `-Fix` plus release (a case where `-Fix` lowers it was not exercised); `lease.ps1 -Take` wrote `installed-R3CR30FQT0V.json` and the release removed it. Suite: all `tools/phone` PowerShell tests and `node --test "tools/phone/*.test.mjs"` (11 tests) exit 0; no C# changed.

review read: D:/ReadTheStupidText-worktrees/reviews/621-3-high.md findings 7/7 "`inputText` is in TEXT_COMMANDS, but it types text into a field; it does not look for text on screen."
review read: D:/ReadTheStupidText-worktrees/reviews/621-3-medium.md findings 7/7 "`Get-FixRecordOwner` reads only RTST_PHONE_OWNER."
review read: D:/ReadTheStupidText-worktrees/reviews/621-3-check.md findings 6/6 "`Close-PhoneLease` removes the installed-build record before `Remove-Lease`"

- Skipped #1 (`reviews/621-3-check.md`): "A flow changed on main after the branch point shows as changed and is checked against this branch's src, so a correct branch fails." - an advisory check for new flows, run in a fresh branch from main; a false MISSING is read by the author and costs one look, not a wrong merge.
- Skipped #2 (`reviews/621-3-check.md`): "An empty read of the installed build (adb failure or empty `dumpsys package`) is treated as "not installed" and refuses the flow." - the safe side: a refusal stops a measurement on a doubtful build, and its text says how to re-record; no wrong measurement results.
- Skipped #3 (`reviews/621-3-check.md`): "Re-taking or renewing a lease the same owner holds" - Take records only when `$wasMine` is false (checked by the device run: a second Take kept the file).
- Skipped #4 (`reviews/621-3-check.md`): "`Close-PhoneLease` removes the installed-build record before `Remove-Lease`" - a stale record is overwritten by the next Take; no effect.
- Skipped #5 (`reviews/621-3-check.md`): "The 90 s deadline caps every adb call including inside `-Fix` steps" - the deadline is checked between checks, not inside a step.
- Skipped #6 (`reviews/621-3-check.md`): "`KEY_VALUE` matches any `id:`/`text:` line, including `env:` blocks and script arguments" - rare; advisory output only.

## Review

Part 3 findings files:
- D:/ReadTheStupidText-worktrees/reviews/621-3-high.md
- D:/ReadTheStupidText-worktrees/reviews/621-3-medium.md
- D:/ReadTheStupidText-worktrees/reviews/621-3-check.md
- D:/ReadTheStupidText-worktrees/reviews/621-3-suite.md (run-checks suite and device result)

Part 4 findings files (ClaudeSkills worktree `D:/ClaudeSkills-worktrees/s621-b`, branch `fix/s621-leftovers-b`, ClaudeSkills PR #705 merged):
- D:/ReadTheStupidText-worktrees/reviews/621-4-high.md
- D:/ReadTheStupidText-worktrees/reviews/621-4-medium.md
- D:/ReadTheStupidText-worktrees/reviews/621-4-check.md
- D:/ReadTheStupidText-worktrees/reviews/621-4-check2.md

review read: D:/ReadTheStupidText-worktrees/reviews/621-4-high.md findings 7/7 "`PLANNED_LINE` matches only a line that is exactly `*Planned.*`"
review read: D:/ReadTheStupidText-worktrees/reviews/621-4-medium.md findings 4/4 "`afterMerge` resolves a relative worktree path twice"
review read: D:/ReadTheStupidText-worktrees/reviews/621-4-check.md findings 5/5 "Pool cleanup in the driver `finally` still logs fake crashes."
review read: D:/ReadTheStupidText-worktrees/reviews/621-4-check2.md findings 6/6 "Pool cleanup passes fixed 'stopped'"

Part 4 applied and skipped:
- Applied: high #1, #2, #3 and #5; check #1 (the driver's own stop cleanup is no longer counted as crashes).
- Skipped #4 (`reviews/621-4-high.md`): "`leaveWorktree` changes the process's working folder" - a relative worktree path after the chdir; a nit, no correctness impact (callers pass absolute paths).
- Skipped #6 (`reviews/621-4-high.md`): "Item 10's second half" - the `ff-primary.mjs` check was done and its result is recorded as item 10b.
- Skipped #7 (`reviews/621-4-high.md`): "The one retry fires on any non-zero `worktree remove`" - a nit; one extra 1 s retry on a deterministic refusal has no correctness impact.
- Skipped #1 (`reviews/621-4-medium.md`): "`afterMerge` resolves a relative worktree path twice" - a nit; callers pass absolute paths.
- Skipped #2 (`reviews/621-4-medium.md`): "`PLANNED_LINE` has the `m` flag and matches any line in the file" - a nit; a `*Planned...*` line is the status line in slice files.
- Skipped #3 (`reviews/621-4-medium.md`): "`Invoke-OriginFetch` sleeps 30 s then 90 s inside the driver loop" - accepted and noted in the code comment; a failed fetch is rare and the pause is bounded at 120 s.
- Skipped #4 (`reviews/621-4-medium.md`): "For a crashed session the log is empty" - a nit about the stub wording; no correctness impact.
- Skipped #2 (`reviews/621-4-check.md`): "The `git worktree remove` retry replaces the first failure's stderr." - a nit; the failure is still reported.
- Skipped #3 (`reviews/621-4-check.md`): "`PLANNED_LINE` matches the first `*Planned...*` line anywhere in the file" - a nit, same as medium #2.
- Skipped #4 (`reviews/621-4-check.md`): "Crash cluster report is per-pair and fragile." - a nit; the report is a log line only.
- Skipped #5 (`reviews/621-4-check.md`): "`Invoke-OriginFetch` sleeps up to 120 s inside `Get-Remaining`" - a nit, same as medium #3.
- Skipped #1 (`reviews/621-4-check2.md`): "Pool cleanup passes fixed 'stopped'" - a nit; cleanup runs only as the driver stops.
- Skipped #2 (`reviews/621-4-check2.md`): "killedStop not read by $killed" - a nit; display only.
- Skipped #3 (`reviews/621-4-check2.md`): "Test-FinalLoopComplete ignores killedStop" - a nit; an edge case with no correctness impact in normal runs.
- Skipped #4 (`reviews/621-4-check2.md`): "Register-Crash clusters on reap time" - a nit; the cluster line is advisory.
- Skipped #5 (`reviews/621-4-check2.md`): "regex-on-source only" - a nit about test style.
- Skipped #6 (`reviews/621-4-check2.md`): "PLANNED_LINE (non-global, /m) matches the first" - a nit, same as medium #2.

Part 4 suite: the run (its summary file went with that worktree) had one intermittent failure, `watch-agents.test.mjs` "two watchers started together", a file this change does not touch; it passed on rerun alone twice. A `wave-step.test.mjs` claim-prep usage test that depended on path length was fixed to use a temp repo.

Part 6 findings file (high, no important findings; branch feat/s621-6, PR #2121):
- D:/ReadTheStupidText-worktrees/reviews/621-h-high.md
- Skipped, all small: the cleanup `launchApp` on iOS (no effect, harmless); the iOS `LapsedLockBadge` check (id not exposed, `LapsedVeil` asserted instead); Android path has only extra downward scrolls (S21 rerun not run); `appId` swap not checked on helper copies (the passing run 50086730226 proves it); about 25 optional waits in `ios-hook.yaml` within the 900 s watchdog.
- Device: iOS simulator run 50086730226 success. Checks: `lint-flows.ps1` 249 flows, 0 findings; `test-lint-flows.ps1`, hygiene and actionlint clean.

#### Not yet verified (part 3)

- A case where `preflight.ps1 -Fix` lowers `stay_on_while_plugged_in` (item 15) was not exercised on the S21; the value was 15 before and after.
- The original cause of the 2-minute preflight wait (item 13) was not read; re-read the next `preflight.md` for `waited` lines.

Part 2 (ClaudeSkills branch `fix/s621-leftovers-a`, items 3, 5, 7, 8, 9, 12, 28, 38, 49, 51):

review read: D:/ReadTheStupidText-worktrees/reviews/621-a-high.md findings 7/7 "`--repo` is ignored when the cwd is inside any other git repo."
review read: D:/ReadTheStupidText-worktrees/reviews/621-a-medium.md findings 6/6 "PR_FIELD only accepts `PR #n` followed by end of line, a separator or `stage:`."

- Applied: medium #1 (`PR_FIELD` too strict, fixed), medium #3 (`needsInteractive` matched "non-interactive", fixed), medium #6 (a bad `--repo` now gives a clear error naming `--repo`).
- Skipped #1 (`reviews/621-a-high.md`): "`--repo` is ignored when the cwd is inside any other git repo." - item 5 asks only for a fallback, which matches the slice text; a nit with no correctness impact.
- Partly applied #2 (`reviews/621-a-high.md`): "`PR_FIELD` is an allow-list that rejects real ledger forms and accepts one false form." - the rejected forms were fixed through the draft words (medium #1); the remaining prose edge cases are speculation, no correctness impact.
- Skipped #3 (`reviews/621-a-high.md`): "Skipped jobs are neutral for every line with no `job:`, not only the by-design ones." - a nit; neutral skipped jobs are the intended fix for item 3, no correctness impact.
- Skipped #5 (`reviews/621-a-high.md`): "The interactive skip lives only in `chooseNext`; the driver still counts such a slice as planned" - a nit; the tag lines are noted under item 9, no correctness impact.
- Skipped #6 (`reviews/621-a-high.md`): "has no time cap and no heartbeat." - a nit about wording, speculation about a restart, no correctness impact.
- Skipped #7 (`reviews/621-a-high.md`): "`OPEN_ITEM` matches any `[ ]` bullet, including indented sub-checkboxes with no item number." - a nit; refusing a close for an open checkbox is the safe side, no correctness impact.
- Skipped #2 (`reviews/621-a-medium.md`): "`headless` defaults true; only `--interactive` lifts it." - a nit; the driver runs headless, so that default is wanted, no correctness impact.
- Skipped #4 (`reviews/621-a-medium.md`): "OPEN_ITEM treats any line-start `[ ]` (any indentation, bullet optional) in Work as open." - a nit; the same safe-side behaviour as high #7, no correctness impact.
- Skipped #5 (`reviews/621-a-medium.md`): "`isNightSession` is also true when cwd has a `YYYY-MM-DD-HHMM` path segment." - a nit; the folder test is the requested detection, speculation about other uses, no correctness impact.

Check passes on the same branch (after the fix round):

review read: D:/ReadTheStupidText-worktrees/reviews/621-a-check.md findings 6/6 "PR_FIELD lookahead rejects common ledger shapes such as `PR #472 (draft)`."
review read: D:/ReadTheStupidText-worktrees/reviews/621-a-check2.md findings 5/5 "A PR number after the title with no separator now gives no PR."

- Applied: check #1 (`ledgerPr` now accepts the structured forms such as `PR #472 (draft)`) and check #2 (slice ids like `621-a` and `29c` are stripped before the field match).
- Skipped #3 (`reviews/621-a-check.md`): "needsInteractive matches the word anywhere in the Needs line, including negations." - a nit about the wording of a Needs line; no real Needs line has a negation, no correctness impact.
- Skipped #4 (`reviews/621-a-check.md`): "`--interactive` is read only in main and is not in the usage header" - a nit about the usage header, no correctness impact.
- Skipped #5 (`reviews/621-a-check.md`): "ledgerPathWithRepoFallback ignores `err`; any git failure is reported as" - a nit about the error text, no correctness impact.
- Skipped #6 (`reviews/621-a-check.md`): "The --repo fallback appends the stage line to whatever repo's ledger is given" - speculation about a wrong `--repo`; the caller passes the right repo, no correctness impact.
- Skipped #1 (`reviews/621-a-check2.md`): "A PR number after the title with no separator now gives no PR." - rated important, but the writers never produce that form: real ledger lines use `Slice N - ... - PR #n` or `Slice N PR #n` (checked on `wave-ledger.md`); a miss falls back to the claim-branch lookup, so no wrong claim.
- Skipped #2 (`reviews/621-a-check2.md`): "The slice-id strip runs only on a bare leading `Slice`" - rated important, but the ledger writers never produce the bold or backtick `Slice` prefix (checked on `wave-ledger.md`); a miss falls back to the claim-branch lookup, so no wrong claim.
- Skipped #3 (`reviews/621-a-check2.md`): "The prose filter is still loose" - a nit; prose edge cases the writers do not produce, no correctness impact.
- Skipped #4 (`reviews/621-a-check2.md`): "The comment says the FIRST `PR #n` is the slice's own" - a nit about a comment, no correctness impact.
- Skipped #5 (`reviews/621-a-check2.md`): "New tests cover only separator-led forms and plain `Slice N` prefixes" - a nit about extra test cases for forms the writers do not produce, no correctness impact.

Part 5 findings files (this repo, then ClaudeSkills worktree `D:/ClaudeSkills-worktrees/s621-c`, ClaudeSkills PR #724, draft):
- D:/ReadTheStupidText-worktrees/reviews/621-5-high.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-medium.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-check.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-cs-high.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-cs-medium.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-cs-check.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-cs-check-2.md
- D:/ReadTheStupidText-worktrees/reviews/621-5-cs-check-3.md

*From review:* (part 5)

review read: D:/ReadTheStupidText-worktrees/reviews/621-5-high.md findings 6/6 "Settings' Subscription row opens the Store without requesting the plans"
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-medium.md findings 1/1 "A draft or halted alpha release with no versionCodes now crashes the catch-up run."
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-check.md findings 0/0 "`sharesCode` and the `alpha-halted` check already tolerate a missing `versionCodes`."
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-cs-high.md findings 13/13 "Ignored files are deleted with no backup when an untracked folder is in an incoming file's way."
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-cs-medium.md findings 8/8 "Some copy commands still overwrite a findings file"
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-cs-check.md findings 5/5 "`-path:` / `-literalpath:` in other casing is read as cp's `-t<dir>`."
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-cs-check-2.md findings 5/5 "A trailing shell comment hides the copy's target"
review read: D:/ReadTheStupidText-worktrees/reviews/621-5-cs-check-3.md findings 1/1 "Slice 103 repick test no longer bounds"

Part 5 applied:
- `621-5-high.md` #1, #2, #3 and #6 (the slice file's *Planned* line is back).
- `621-5-medium.md` #1; `621-5-check.md` found nothing.
- `621-5-cs-high.md` #1 to #10.
- `621-5-cs-medium.md` #1; `621-5-cs-check.md` #1.

Part 5 findings left as they are (each rated small by its reviewer; only important findings went to the fixer):
- Skipped #4 (`reviews/621-5-high.md`): "The comment still calls an edit conflict" - rated small, so left: stale wording in the workflow's concurrency comment, the run's behaviour is unaffected.
- Skipped #5 (`reviews/621-5-high.md`): "The new item 20 step may pass on iOS against the old behaviour." - rated small, so left; the Android run also has the log expectation, and the simulator run is still to come.
- Skipped #11 (`reviews/621-5-cs-high.md`): "`LedgerSeen` is set even when the rotate run failed or timed out" - rated small, so left; the next ledger write triggers another attempt.
- Skipped #12 (`reviews/621-5-cs-high.md`): "The clock regex counts a space-separated timestamp" - rated small, so left in the Stop hook for now.
- Skipped #13 (`reviews/621-5-cs-high.md`): "The printed recovery command does not quote `<ref>:<path>`" - rated small, so left; the backup ref itself is intact and printed.
- Skipped #2 (`reviews/621-5-cs-medium.md`): "A failed ledger rename leaves the closed waves in the archive" - rated small, so left; the reviewer notes nothing is lost.
- Skipped #3 (`reviews/621-5-cs-medium.md`): "Suite files with other names still hide the MISSING CHECK PASS line." - rated small, so left; the refusal is still printed for the usual `<slug>-suite.md`.
- Skipped #4 (`reviews/621-5-cs-medium.md`): "An ignored file at a path an incoming commit starts tracking blocks every run" - rated small, so left; blocking is the safe side.
- Skipped #5 (`reviews/621-5-cs-medium.md`): "Ratios and phrases such as `16:09`" - rated small, so left; the cost is one extra `date` call and rewrite.
- Skipped #6 (`reviews/621-5-cs-medium.md`): "is denied although it only unstages." - rated small, so left; the long `--staged` spelling passes.
- Skipped #7 (`reviews/621-5-cs-medium.md`): "The new recovery line leaves `<ref>:<path>` unquoted" - rated small, so left, same as high #13.
- Skipped #8 (`reviews/621-5-cs-medium.md`): "`fastForward` is about 60 lines and the change makes it longer" - rated small, so left; splitting it is maintenance for a later change.
- Skipped #2 (`reviews/621-5-cs-check.md`): "Some wildcard copies that overwrite no findings file are denied." - rated small, so left; a refused copy destroys nothing.
- Skipped #3 (`reviews/621-5-cs-check.md`): "A heredoc line starting with the word `copy`" - rated small, so left; a refusal can be worked round by rewording the message.
- Skipped #4 (`reviews/621-5-cs-check.md`): "A trailing shell comment hides the copy's real target" - rated small, so left as a rare spelling.
- Skipped #5 (`reviews/621-5-cs-check.md`): "A comma-separated `Copy-Item` source list checks only the last name" - rated small, so left as a rare spelling.
- Skipped #1 (`reviews/621-5-cs-check-2.md`): "A trailing shell comment hides the copy's target" - skipped as small.
- Skipped #2 (`reviews/621-5-cs-check-2.md`): "A CRLF command with a redirected copy is allowed." - skipped as small.
- Skipped #3 (`reviews/621-5-cs-check-2.md`): "A quoted value attached to a flag keeps its opening quote." - skipped as small.
- Skipped #4 (`reviews/621-5-cs-check-2.md`): "A copy closed by `)` or opened by `{` is allowed." - skipped as small.
- Skipped #5 (`reviews/621-5-cs-check-2.md`): "`cp -n` onto an existing findings file is denied" - skipped as small.
- Skipped #1 (`reviews/621-5-cs-check-3.md`): "Slice 103 repick test no longer bounds" - rated small, so left; the longer wait only changes when the fake slice ends, the assertions are unchanged.

*Part 5 checks:* `subscription.yaml` PASS on the S21 (361.9 s, the Store scrolled to the plans, `ok=True`; an earlier run failed at its `FirstRunLanguage` assert after 79.2 s; results in `D:/ReadTheStupidText-worktrees/reviews/s621-5-device/`); Shared.Tests 1886 pass; DinoReader.Tests 6632 pass, 44 skipped; play script tests 42 pass; Dino Release MSIX built; ClaudeSkills `run-suite --changed` 123 files, one timing flake (`run-all-waves.part12.test.mjs`) that passed alone 10/10.

#### For CLAUDE.md

- `src/Dino/DinoReader.App/CLAUDE.md`: a control that sends the user to the Store tab for the plans calls `StorePage.RequestPlans()` before `SelectTab(CornerTab.Store)`; the Store view outlives a visit and otherwise comes back at its old scroll position. (Slice 621: docs/plan/slices/621-feedback-loop-2026-12-11-1425-leftovers.md)
- `.github/CLAUDE.md`: parse `PLAY_SERVICE_ACCOUNT_JSON` only with `parseAccount` (`.github/scripts/play-upload.mjs`); `JSON.parse`'s own message quotes the secret. (Slice 621: docs/plan/slices/621-feedback-loop-2026-12-11-1425-leftovers.md)

#### Not yet verified (part 5)

- [owner] Whether the live Play API accepts a PUT that sends back a draft release without `versionCodes` (needs a store write).

Item 19 closed (iOS simulator run 50086730226 on 1c5aa623f, `subscription.yaml`: success). The Get pill step passed from run 49926256381 on (centred scroll, tap, "Get" gone). The later iOS-only failures were all flow text or ids: the free book's title sits below the fold on the lapsed shelf (scroll to it first), `LapsedLockBadge` is not exposed on iOS (iOS asserts `LapsedVeil`), and the grace copy names the App Store on iOS. Review file reviews/621-g-medium-2.md (no important findings; 4 small, listed there).

resume: (2026-12-17 16:03Z) item 19 is built, reviewed (reviews/621-h-high.md, no important findings), checks are clean, and iOS sim run 50086730226 passed. PR #2121 is not merged only because marking it ready fails with a GitHub GraphQL error ("Something went wrong", request ids 565B:1E7BAA:1581113:21133B2:6B2407A7 and 56BE:363D04:15A61EE:21360FE:6B2407B8; githubstatus said all operational). Next: retry `gh pr ready 2121`, then merge through ship-branch with `batch release: yes` and the `[skip ci]` merge subject; delete this note before the merge.
