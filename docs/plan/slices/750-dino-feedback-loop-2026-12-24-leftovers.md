### Slice 750 — Dino: leftovers of the 2026-12-24-0033 night
**Product:** Dino

*Plan cleanup 2026-12-27: keep open. Parts B, G and J to T are this slice's own planned work (A5 moved the small-findings lines into them) and their boxes are still open; the single review lines in them were not re-read in this check. The picker holds N for M, O for N and S for R, all three not done. Three claims below were out of date: part I is compiled for iOS (`dinoreader-ios` run 52131306710 on 246da233a, which contains #2663: Compile check success); part C's privacy page is live (https://dinoreader.sirous.uk/privacy read today: "27 December 2026"); elinsoft-site PR #23 merged 2026-12-27 13:56Z. `privacy-in-step` is still red (run of 15:59Z), now only on Slice 739's Cancel sentence, which Slice 758 owns. Both "For the index pass" notes about the Hindi line and parts F and U are already applied in `plan.md`.*

*In progress (2026-12-28): part A merged as PR #2633 (6c6b642ff), its new small items A6 to A8 as PR #2646 (7f496833c); B as PR #2698 (a48f097a9), C as #2662 (39693f148), D as #2654 (7fa5a6dda), E as #2649 (051017845), F as #2647 (c6028d1e7), G as #2681 (82fc634d7), H as #2656 (3259e1f58), I as #2663 (c2ffcf0b3; its iOS compile check passed, run 52131306710), K as #2700 (49c7fbf43), M as #2683 (fde37bf8b), N as #2685 (294c1761a), O as #2695 (6c2edcdbc); Q as #2694 (1d7f1d00c) and #2702 (e901f00c9); U as agent-progress-board PR #326 (28e92a5), live 2026-12-27. P merged as PR #2693 (6dae0bc40): P1 done, P2's last three findings open in draft PR #2705. T merged as PR #2703 (de8e5bd01): only T1's Hindi names change open, in draft PR #2710. Part J built 2026-12-28 on `feat/s750j`, PR #2692 open (not merged): J1 and J2 done, some J1 checks not reached and J2 not looked at on iOS (see *Not yet verified, part J*). Part L built 2026-12-28 on `feat/s750l`, PR #2711 open (not merged): L1 and L2 done (see *Not yet verified, part L*). Open, with sessions running: R (PR #2707); S waits for R.*

**Untried:** none

**Analytics:** none: record keeping, a picture fit and a text check; no new screen, button or choice.

**Touches:** `docs/plan/small-findings.md` (over 20 lines), `docs/plan/unverified.md` (under 20 lines), `docs/plan/slices/444-dino-iphone-duo-store-screenshots-and-preview.md` (under 20 lines), `docs/plan/slices/714-dino-store-screenshot-layout-defects.md` (under 20 lines), `src/Dino/DinoReader.App` (under 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FoldLayoutTests.cs` (under 20 lines), `.maestro/dino/store-shot-ios-duo-record-langs-a.yaml` (new, over 20 lines), `.maestro/dino/store-shot-ios-duo-record-langs-b.yaml` (new, over 20 lines), `.maestro/dino/store-shot-ios-duo-record-langs-c.yaml` (new, over 20 lines), `.maestro/dino/helpers/duo-record-shot.yaml` (new, over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `tools/dino/promo/store` (under 20 lines), `tools/emulator/store-captions.ps1` (over 20 lines), `tools/emulator/test-store-captions.ps1` (over 20 lines), `tools/emulator/store-frames.ps1` (under 20 lines), `.github/scripts/ios-sim-duo-retry-fits.test.mjs` (under 20 lines), `.github/scripts/ios-sim-steady.sh` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/ios-sim-duo-retry-fits.sh` (under 20 lines), `.github/scripts/ios-sim-shelf-packages.sh` (new, over 20 lines), `.github/scripts/ios-sim-duo-replace.sh` (new, over 20 lines), `.github/scripts/ios-sim-duo-record-names.sh` (new, over 20 lines), `.github/scripts/ios-sim-duo-replace.test.mjs` (new, over 20 lines)

### Resume notes (index pass, 2026-12-28)

- resume: (part T, T1) only the Hindi names change is left, in draft PR #2710 (branch fix/s750t-hindi; `HindiNames.cs`, `HindiSpeakerTests.cs`), with the `reader-schema-ok:` line in its commit; see the top of T1.
- resume: (part P, P2) the three open findings (listed in *Not yet verified, part P*) are in draft PR #2705 (branch fix/s750p).

**Why.** Four audit agents and one verifier read the night's sessions; these items had no record. Note: `docs/plan/notes/2026-12-24-0033-feedback-loop.md`.

**A. The five leftovers**
**Touches, part A:** `docs/plan/small-findings.md` (over 20 lines), `docs/plan/unverified.md` (under 20 lines), `docs/plan/slices/714-dino-store-screenshot-layout-defects.md` (under 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/FoldLayoutTests.cs` (under 20 lines), `.maestro/dino/store-shot-ios-duo-record-langs-a.yaml` (new, over 20 lines), `.maestro/dino/store-shot-ios-duo-record-langs-b.yaml` (new, over 20 lines), `.maestro/dino/store-shot-ios-duo-record-langs-c.yaml` (new, over 20 lines), `.maestro/dino/helpers/duo-record-shot.yaml` (new, over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `tools/emulator/store-captions.ps1` (over 20 lines), `tools/emulator/test-store-captions.ps1` (over 20 lines), `tools/emulator/store-frames.ps1` (under 20 lines), `.github/scripts/ios-sim-duo-retry-fits.test.mjs` (under 20 lines), `.github/scripts/ios-sim-steady.sh` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/ios-sim-duo-retry-fits.sh` (under 20 lines), `.github/scripts/ios-sim-shelf-packages.sh` (new, over 20 lines), `.github/scripts/ios-sim-duo-replace.sh` (new, over 20 lines), `.github/scripts/ios-sim-duo-record-names.sh` (new, over 20 lines), `.github/scripts/ios-sim-duo-replace.test.mjs` (new, over 20 lines)
**Waits for:** none

- [x] **A1.** iPhone Duo shelf: the second row of covers loses a few points under the tab bar. **What was wrong:** on the outer screen the covers' second row ended at about 588 pt and the tab bar's top is at about 581 pt, so about 7 pt were cut. The cause was Slice 714 Decision 6, not the mock: `FoldLayout.OuterDuoHeaderReach = 160` (`src/Dino/DinoReader.Core/FoldLayout.cs`). **Decided by the session, 2026-12-26** (Slice 714 marks Decision 6 as the session's own, not the owner's): lower `OuterDuoHeaderReach` from 160 to 153. The owner asked for full width and for nothing under the clock and ring; the ring ends at 151 pt, so both still hold with 2 pt left, and the second row's covers end at about 581 pt, the bar's top. Its titles stay below the bar, as Slice 714 item 3 accepts. **Result:** simulator run 52020603785 (iPhone Duo outer display, commit caa9c7c4a), pictures `5-shelf` and `6-ages` looked at: no second-row cover cut, the card's shadow ends at y 1742 and the bar starts at y 1743; nothing under the ring or corners except that the ring's pale backdrop slightly overlaps the third cover's top edge; second-row titles are below the bar, as Slice 714 item 3 accepts. `FoldLayoutTests` passed in CI run 52012885455 (whole `DinoReader.Tests`: 8161 passed, 8 skipped, 0 failed).
- [x] **A2.** Slice 444 store pictures: the text on the outer-screen picture 3 is English in every language; make it follow the language, no store push. **Built (batch 1):** `tools/emulator/store-captions.ps1` now builds a language's set from its own raw `store-dino-iphone-duo-outer-3-record-<lang>.png` only (`Select-ShotsForLanguage`, `Get-PerLanguageScreen`, list `$script:PerLanguageScreens`, outer Duo form and screen `3-record` only), falls back to the shared `...-3-record.png` when a language has no own raw, and writes the output under the shared name; `4-language-ja` stays a normal picture for every set. Cases added to `tools/emulator/test-store-captions.ps1`. **Built (batch 2, flows and workflow):** `.maestro/dino/helpers/duo-record-shot.yaml` (env `SHOT_LANG`, `LINES_RE`: set-language, `Open in` prompt, wait for the old intro to be gone and `StoryTile`, open-record, `RecordIntroStart`, then the row `RecordSpeaker-storyteller` whose name must match `LINES_RE`, no `…`, no microphone prompt) and `store-shot-ios-duo-record-langs-a` (ar da de en es fa fi), `-b` (fr hi it ja ko nb nl pl; Hindi added after review: it is a listing language, so 22 languages), `-c` (pt ro ru sv tr uk zh); each flow launches like the single flow, sets English and waits for the English full shelf once, then per language runs the helper and takes `store-dino-ios-duo-3-record-<lang>` itself (a `takeScreenshot` name from a variable is not in the plain form `lint-flows.ps1` reads). `store-shot-ios-duo-3-record.yaml` is unchanged. Waits do not use English text or Latin digits: `LINES_RE` is the language's own `Record_Lines` from its `.resx` with `\p{N}+` for the number (any script, any joiner `[\s\p{Z}\p{Cf}]*`), full-matched after the row's `, ` (RecordIntroPage.SpeakerRow writes "name, count"), so a pending `…` never matches; language codes are the 22 `AppResources.<code>.resx` codes and `set-language` accepts them via `AppLanguages`. The previous language's screen cannot be photographed as the next: `set-language` rebuilds the root, and the helper first waits for `RecordIntroStart` to disappear. Order keeps neighbours' count words different. Workflow `dinoreader-ios-sim.yml`: the three flows after the seven, `DUO_FLOW_COUNT=10` and `DUO_RETRY_KEEP=7` (the first seven flows keep room for their first tries against a retry; flow 1 hung still gets its second try; the language flows come last), the helper copied to `$RUNNER_TEMP/helpers` with the appId swap, a check that a record-language flow left as many distinct `store-dino-ios-duo-3-record-<xx>.png` as it has takeScreenshot lines (else the try fails), outer step 240 min and `DUO_STEP_LIMIT_SECONDS` 14400 (first tries: 2400 + 9 x 1200 = 13200 s; job limit 360 min holds setup 60 to 90 + 240), comments corrected. **Result:** simulator run 52020603785 gave 22 language pictures (draft release `store-shots-dino-iphone-duo-outer-52020603785-1`), all 22 looked at and right; 22 captioned sets rendered in `elinsoft-ltd/dino-marketing`, branch `chore/s750-duo-outer` (Hindi's first set), size check 22 x 6 pictures ok; the caption tests pass in `pwsh` and Windows PowerShell 5.1; no store push. Accepted: in Farsi the list scrolls behind the start button, and the record screen is not mirrored for ar/fa (Decision 100). An earlier run, 52014859318, failed because the simulator dropped out 32 s into flow 1, before the app reached a step.
- [x] **A3.** Slice 444: the VoiceOver, TalkBack and Android record-flow checks, the restart after a dropped simulator service and B8's word colours have lines under `### Slice 444` in `docs/plan/unverified.md` (added 2026-12-26; none of them was run, none is claimed to pass).
- [x] **A4.** Slice 714 follow-up 2 (small, Korean and Chinese captions on the store pictures; these are captions on store pictures, not text under covers in the app): done by Slice 736 (merged, PR #2628): at most two counted lines, Korean wraps only between words, no one-character Chinese line, all 22 phone languages rendered again, every caption band read by eye. Recorded in Slice 714's follow-up list. The iPhone Duo captioned sets were last rendered 2026-12-25, before 736: the outer sets now have the new wrapping (rendered in A2); the inner sets were not rendered here.
- [x] **A5.** `docs/plan/small-findings.md` triage (2026-12-26): it held 396 bullet lines. Result: **0** deleted as RTST-only (no line names RTST code), **8** deleted as already fixed (read in the named file: the Hindi caption count in `captions.json:97`, the two 15-language lines in `store-listing/SKILL.md`, the stale line of `add-dino-language` at `TranslationOnlyLanguageTests.cs:10`, the `StoreCatalog.cs` comments and the `books.html` comment of Slice 717, `NOT_REPRODUCED` spacing and the `test-targets.ps1:15` help of Slice 726, and one of the two Slice 714 comment lines; the PC check put two wrongly deleted lines back, `ShelfTitleRules.cs` in S2 and `Core/CLAUDE.md` in T1), **0** left as held (no line is held by Slice 704 part A, 719 or 746: the file's `Slice 704` and `Slice 719` sections are leftovers of those slices' own reviews, built and merged; 746 took its lines from 719's file, not from this one), **388** moved into parts B to U below. 8 + 0 + 0 + 388 = 396. The file keeps only its header. Parts are grouped by area; each line keeps its file:line and review source; line numbers are those of the review and may have moved. The rule for every item: read the review file named, fix with a check, or close the line with one sentence saying why it stays. Not fixed in this batch.
- [x] **A6.** **Built:** (2026-12-27) the `5-shelf` and `6-ages` raws from draft release `store-shots-dino-iphone-duo-outer-52020603785-1` were copied into `elinsoft-ltd/dino-marketing` and the 44 captioned pictures (22 languages) rendered again (its PR #32); no store push. After A1 the third cover starts at row 459, inside the clock box, so `tools/emulator/store-captions.ps1` refused the raws. The outer form now has `StatusRing` (1254, 393, 82, 459) in `tools/emulator/store-frames.ps1`, used by `Hide-StatusBox` only when the plain check fails: the box is painted down to row 458 and the ring's backdrop disc is blended out of the cover below. Tests in `tools/emulator/test-store-captions.ps1`. Original item: Store pictures 5 and 6 of the iPhone Duo outer set still use the raws taken before A1, where the bottom bar cuts the second row of covers. Copy the new `5-shelf` and `6-ages` raws from draft release `store-shots-dino-iphone-duo-outer-52020603785-1` into the marketing repo and render the 22 captioned sets again. No store push. (Found while doing A2; not replaced because A2 asked only for picture 3.)
- [x] **A7.** (Built, batch 1 of branch feat/s750a; the simulator run is under *Not yet verified* below.) **Built:** when a Duo flow fails its first try, the loop (`.github/workflows/dinoreader-ios-sim.yml`, `DUO_REPLACE_SECONDS`) asks `ios-sim-replace.sh is-booted`; a flow that failed on a booted simulator keeps today's second try on it. A lost simulator goes through the new `.github/scripts/ios-sim-duo-replace.sh`, which calls `ios-sim-replace.sh replace` with the Duo's boot settings (`SIM_BEFORE_BOOT_SCRIPT=ios-sim-store-prefs.sh`, `STORE_BUNDLE_ID`, 20 s settle; the device type from the job's `SIM_DEVICE_PATTERNS`) and then puts the book packages on it with the new `ios-sim-shelf-packages.sh`, the one piece of code that the step "Put the book packages on the simulator (Duo store shots)" now uses too. The replacement's time (1120 s: 20 + 60 + 20 + 600 + 300 + 120) is the 6th argument of `ios-sim-duo-retry-fits.sh`, counted with the flow's limit; when it does not fit, a warning and no second try. After a replacement `SIM_UDID` is exported, so `duo_diagnose`, `duo_limited`, the Maestro calls and the later flows use it; it is written to `sim-replaced.txt`. A replacement that fails (or has no packages) is a warning and no second try. Tests: `.github/scripts/ios-sim-duo-replace.test.mjs` (lost then replaced with settings and books, replacement fails, no packages, booted device untouched, loop wiring) and `ios-sim-duo-retry-fits.test.mjs` (the replacement time). Original item: `.github/workflows/dinoreader-ios-sim.yml`, outer Duo flow loop: when the simulator drops out ("device is not booted"), the second try does not boot it again, so it fails too. `.github/scripts/ios-sim-steady.sh` has `ready` and `recover`, used for the inner display only. Slice 748 (merged 2026-12-26) replaces a lost simulator in the normal flow loop with `.github/scripts/ios-sim-replace.sh`; the Duo loop does not call it yet, and it is the one to reuse.
- [x] **A8.** (Built, batch 1 of branch feat/s750a, except the room under A1, which is **A8b** below and is NOT done.) **Built:** the record-language picture check now compares names (`.github/scripts/ios-sim-duo-record-names.sh`: the flow's `takeScreenshot` names against the files, the missing ones named in the error; tested); a record-language flow's limit is 1440 s (a, c) or 1620 s (b) instead of 1200, the arithmetic in the comment in the loop (slow case 180 s per language; 9600 + 4500 + 300 = 14400 s = the step limit, so the job limit of 360 min is untouched); `.github/CLAUDE.md` says 240 minutes; the flows' names say 7, 8 and 7 languages with their codes, and the header of `-a` says 22 in all; `DUO_FLOW_COUNT` is read by nothing (`git grep` finds it only in this file), so there was nothing to remove. Original item: Small review findings, not fixed: the record-language picture check compares only counts, not names; the time budget per language flow is thin when several count cuts are slow; A1 has no spare room (second row bottom 581 pt, bar top 581 pt); `.github/CLAUDE.md:254` says 210 minutes, it is 240 now; flow labels "7 languages (b)" / "21 languages" and `DUO_FLOW_COUNT` in the three flows and the workflow comment are stale or unused.
- [x] **A8b.** (Closed with no change, 2026-12-27.) A1 has no spare room: the second row's bottom and the bar's top are both at 581 pt. **Not done, and cannot be without changing another thing:** the covers' top is `OuterDuoHeaderReach` (`src/Dino/DinoReader.Core/FoldLayout.cs:377`), the ring ends at 151 pt, and the reach of 153 is the 2 pt under the ring that the owner's "nothing under the clock and ring" needs (`FoldLayout.cs:374-376`, `tests/Dino/DinoReader.Tests/FoldLayoutTests.cs:236-240`). The second row ends at reach + 428 = 581 pt (`FoldLayoutTests.cs:247-254`), so a gap of a few points would put the first row under the ring (reach 150 or less), and the only other way is a smaller cover or row step, which changes the shelf of every other device and orientation. Left as it is (1 pt of room at most, with a reach of 152 and 1 pt under the ring).

**Not yet verified (A7):** a simulator run in which a Duo flow's simulator is lost and replaced (delete the simulator mid-run, as `force_sim_loss` does for the normal loop; the Duo loop has no such switch), the book packages found on the new one, the second try passing on it, and the time of the whole step with a replacement. Only the scripts against a pretend `xcrun` and the loop's text were checked, on Linux, not on a Mac. The normal path (no simulator lost, the picture check by name, the new limits) has not run on a Mac since these changes either: a Duo outer run takes up to 240 minutes, and the next one shows it.

**B. Phone checks and PC lock scripts**
**Touches, part B:** `tools/lease-common.ps1` (under 20 lines), `tools/pc-lock-check.ps1` (over 20 lines), `tools/emulator/activity.ps1` (under 20 lines), `tools/emulator/common.ps1` (under 20 lines), `tools/emulator/start-warm.ps1` (under 20 lines), `tools/phone/checks/themed-icon.ps1` (over 20 lines), `tools/phone/checks/_themedicon.ps1` (over 20 lines), `.claude/test-map.json` (under 20 lines), `tools/test-pc-lock-check.ps1` (over 20 lines), `tools/phone/test-phone-lib.ps1` (over 20 lines), `tools/emulator/stop.ps1` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `.github/scripts/test-map.mjs` (over 20 lines, only the byte copy of ClaudeSkills' original)
**Waits for:** none
**Analytics, part B:** none: test tooling only, nothing a user sees changes

- [x] **B1.** (Batch 1 of branch feat/s750b: every finding built except the third, closed as left with its reason; self-test `tools/test-pc-lock-check.ps1` run in pwsh 7.7 on Linux: all pass, and each new check fails on the old code. What only Windows shows is under *Not yet verified, part B*.) Slice 713 (PC lock):
  - tools/lease-common.ps1:127 the PC-lock wait has no deadline, so the callers' own time limits do not bound it (reviews/s713-high.md #2)
    Built: `Wait-PcLockFreeUntil` (`pc-lock-check.ps1`) takes a deadline and returns `$false` with `$script:PcLockLastHold` set when it passes; `Request-Lease` takes an optional `$Deadline`, `Wait-ForLease` passes its own and ends with the holder's text, `Lock-Emulator` passes `$TimeoutSeconds` and throws; with no deadline it keeps waiting and printing as Slice 713 decided. `lease.ps1 -Take` has no time limit of its own (`tools/phone/lease.ps1:78` exits 4 only for a held lease; not in Touches), so it waits as before; `run-checks -Budget` is bounded by `Start-BudgetSleep` (`tools/emulator/run-budget.ps1:75`).
  - tools/pc-lock-check.ps1:99 an "inside" marker is checked only for a live PID, so it can outlive the lease it stood for (reviews/s713-high.md #3)
    Built: `Test-PcLockMarkerValid`: a `lease-<kind>-<key>@pid` mark counts only while that lease is live (an emulator lease also still the mark's process), an activity mark only while its file is registered; a parent's marks still count in a child (the child-process check passes).
  - tools/emulator/activity.ps1:144 the PC lock is taken before the wait for work already running, so that wait counts against the 60-minute locked limit (reviews/s713-high.md #4)
    Left, no safe order: the order is the Slice 713 Decision (item 3, 2026-12-26: `pc-lock.mjs` sees only host test runs, so the lock comes first and replaces the hold-off of new work). Quiet mutex first would (a) deadlock when a PC-lock holder calls `Enter-QuietMachine` itself (`Request-PcLock` gives it a no-op handle under its token, `activity.ps1:144`): it waits for the mutex this process holds while this process waits for the holder, to the deadline; (b) let a host test run slip in between. `Invoke-DesktopTest.ps1`'s `Enter-VmLock` after the same lock is unchanged.
  - tools/pc-lock-check.ps1:78 any lock of the same session passes, including a `tools: ` one taken by a sibling process (reviews/s713-high.md #5)
    Built: `Get-PcLockHold` lets a same-session lock pass only when its step does not start with `tools: ` (`Test-PcLockToolsStep`); the holder and its children pass by `PC_LOCK_TOKEN` as before.
  - tools/pc-lock-check.ps1:120 a same-session lock that is not yet `locked`, or belongs to another agent's step, yields a no-op handle (reviews/s713-high.md #6)
    Built: `Request-PcLock` gives the no-op handle only for a `locked` same-session step that is not a tools lock and whose holder pid is this process or an ancestor (`Test-PcLockAncestor`); a pending one, or another process's step, is asked for and waited for to the deadline, so no process waits on its own lock.
  - tools/pc-lock-check.ps1:13 after a self-test runs in-process in a terminal, processes started from that terminal skip the PC lock silently (reviews/s713-high.md #7)
    Built: `RTST_PC_LOCK_OFF` reads `<pid>:<end time>` (10 minutes) and is honoured only before its end, so a terminal's later processes ask the lock again while a self-test's own children still skip it; the leftover can still last up to 10 minutes after the last self-test load (a bound, not a removal).
  - tools/emulator/common.ps1:75 `stop.ps1` waits for the PC lock when adb shows no emulator (reviews/s713-high.md #8)
    Built: `Lock-Emulator -Stopping`; `stop.ps1` (added to Touches) passes it, so stopping never asks.
  - tools/emulator/start-warm.ps1:164 the clean snapshot can now be saved while another session holds the PC lock (reviews/s713-check.md #1)
    Built: `Save-CleanSnapshotUnderLease` first calls `Get-PcLockHold`; with a holder it prints `SNAPSHOT: not saving ...: <holder>. The next boot is cold again.` and returns, never waiting (the start/stop mutex is held).
  - .claude/test-map.json:284 a local `test-map.mjs run` after changing only start-warm.ps1 does not run test-pc-lock-check (reviews/s713-check-2.md #1)
    Built: a line for `tools/emulator/start-warm.ps1` running `tools-selftests-root-pwsh` and `tools-selftests-scan-pwsh` (`test-map.mjs pick` lists both for it). `common.ps1`, `activity.ps1`, `lease-common.ps1` and `pc-lock-check.ps1` already map to the root group (test-map.json lines 250 to 272); `test-pc-lock-check.ps1` still reads `start-warm.ps1` by its last two statements.
- [x] **B2.** (Batch 1 of branch feat/s750b: every finding built; the pure helpers, the fake phone and the fake launcher run in `tools/phone/test-phone-lib.ps1` from its themed-icon section on, in pwsh 7.7 on Linux: all pass, and the new checks fail on the old code. Nothing ran on the S21 or an emulator in that batch; the S21 run came later, see *Checked, part B*, and what is still open is under *Not yet verified, part B*.) Slice 498 (themed icon check):
  - tools/phone/checks/themed-icon.ps1:129 the check can pass without a picture of the dev app's icon (reviews/498-high.md #2)
    Built: both apps carry the label "Dino" (`ApplicationTitle`, `src/Dino/DinoReader.App/DinoReader.App.csproj:27`; the dev build only changes the package, `tools/phone/common.ps1:842`), so the launcher cannot say which icon is which. The check now wants one icon per installed Dino app (`Find-DinoOnDrawer $Expected`, on every page, one screenshot per page), crops all of them, and fails when fewer are found or the dev app is not installed.
  - tools/phone/checks/_themedicon.ps1:48 any non-empty dump without the Apply button counts as Apply finished (reviews/498-high.md #3)
    Built: `Test-ApplyFinished` needs a greyed Apply button, or no button plus a palette switch row, the "Colour palette" entry of the page it closes to, or the home screen.
  - tools/phone/checks/themed-icon.ps1:223 the check reports PASS even when every crop reads FullColour or -1 hues (reviews/498-high.md #4)
    Built: `Get-ThemedIconOutcome`: a good run is MEASURED (`New-CheckResult ... $true`, never PASS); it fails with no crop, fewer icons than installed apps, or no crop reading Themed (FullColour or Blank on the dev app alone fails).
  - tools/phone/checks/_themedicon.ps1:137 a blank or grey crop (-1 hues) is reported "Themed" (reviews/498-high.md #5)
    Built: `Get-IconColourVerdict` returns `Blank` for -1 hues; the comment is corrected.
  - tools/phone/checks/_themedicon.ps1:95 the crop takes in drawer background around the icon (reviews/498-high.md #6)
    Built: the crop is the icon's own square (from 12 % of the node's height, 59 % high), inset 15 % on every edge; on the S21's numbers it lies inside the drawn icon with a margin. The 15 % was reasoned; the S21 crops were looked at on 2026-12-28, see *Checked, part B*.
  - tools/phone/checks/_themedicon.ps1:86 failure messages quote up to 12 labels from the screen (reviews/498-high.md #7)
    Built: `Format-ScreenSummary` names packages, node and label counts, the labels the check looks for (Wallpaper and style, Colour palette, Apply, Dino x N) and the ids; no other text.
  - tools/phone/checks/themed-icon.ps1:43 a check of about three minutes prints no progress line (reviews/498-high.md #8)
    Built: `Write-StepProgress` prints one line every 15 s from every poll loop.
  - tools/phone/checks/themed-icon.ps1:193 a retry cannot put themed back once the master is off (reviews/498-check.md #1)
    Built: `Restore-Switches` keeps the master on while the themed switch failed in that try and `RestoreTryFitSeconds` (45 s) of the restore's time remain; the last try turns it off anyway, and any switch not back is reported by name.
  - tools/phone/checks/themed-icon.ps1:79 failed dumps on the first switch read no longer say why (reviews/498-check.md #3)
    Built: `Read-Switches` keeps the last poll's reason (`Why`) and `Format-SwitchStates` appends it when a switch is unknown (`master=unknown themed=unknown (UIDUMP-UNAVAILABLE ...)`).
  - tools/phone/checks/themed-icon.ps1:97 failed dumps use up the Settings scroll attempts (reviews/498-check.md #4)
    Built: `Open-PalettePage` counts swipes sent (a failed dump sends none) and is also bounded by `SettingsFindSeconds` (90 s); the message says "after N swipes sent".
  - tools/phone/checks/themed-icon.ps1:159 any non-empty dump counts as a read drawer page (reviews/498-medium2.md #2)
    Built: a page counts as read only when `Test-DrawerOpen` or a readable `applist_page_indicator` shows it (a sparse last page passes by the indicator).
  - tools/phone/checks/themed-icon.ps1:146 DrawerPollSeconds (5 s) does not bound a round, and EstimateSeconds is still 180 (reviews/498-medium2.md #3)
    Built: the drawer polls use `Get-PhoneDumpXml -Quick` (one plain dump, 8 s adb limit; the last round uses the full chain), so a round is about 5 s plus one short dump. `EstimateSeconds` stays 180: the quick polls remove the overrun the finding named, and `tools/phone/test-run-checks.ps1:664` repeats the number (not in Touches).
  - tools/phone/checks/themed-icon.ps1:171 the failure message counts every swipe sent but calls them "sideways pages" (reviews/498-medium3.md #1)
    Built: the message says "N swipes sent (the drawer has M pages)"; the self-test asserts the new words.
  - tools/phone/checks/_themedicon.ps1:80 with no dump naming the current page, a lost swipe or a later start page ends the search early (reviews/498-medium3.md #2)
    Built: with no page ever named, `Get-DrawerMove` pages back as many swipes as there are pages, then forward, to a hard cap of 2 x pages + 3 swipes.

**C. Privacy page, public site copy and the other sites**
**Touches, part C:** `site/dino/privacy.html` (under 20 lines), `site/dino/index.html` (under 20 lines), `.github/scripts/check-elinsoft-privacy.mjs` (under 20 lines), `.github/scripts/check-elinsoft-privacy.test.mjs` (under 20 lines), `.github/scripts/test-map.mjs` (under 20 lines); other repos, named in the items: elinsoft-site (its privacy page and links file) and sirous.uk (its products file)
**Waits for:** none
**Analytics, part C:** none: only page text and a check script change

- [x] **C1.** (Built, branch feat/s750c, PR #2662.) Privacy page and site text (Slices 744, 737, 720b, 664):
  Built in this repository (batch 1): `site/dino/privacy.html` bullets (a) to (j) (clean-up wording, foreground service only for the music download, ungated links, permission uses, language and time zone to Google, test-purchase proof for books, app-config in the summary, crash report fields per platform, test-device wording per platform, effective date 27 December 2026); (k) no typed language count is left in the page (it says "one of the languages the app offers"); `site/dino/index.html` first-run sentence. **Built in the other repositories (27 December 2026):** elinsoft-site [PR #24](https://github.com/elinsoft-ltd/elinsoft-site/pull/24), merged as 59757ee and deployed (Workers Builds: success): the `privacy.html` changes word for word, and the `links.ts` problem report line limited to Android and iPhone; the language count there already said "one of the languages the app offers"; https://elinsoft.co.uk/dino/privacy shows "27 December 2026" and "/api/app-config". sirous.uk [PR #17](https://github.com/ashkansirous/sirous.uk/pull/17), merged as 90e1cc8 and deployed (Pages run 52093961612: success): https://sirous.uk/dino-reader/ no longer says "free story store" and says "Some stories are free". The live comparison of the two privacy pages (`privacy-in-step`) still differs in three places (the ad-name paragraph, the ad-name words in the Ninjalog paragraph, the Install referrer sentence), as it did before part C: that text waits in draft [elinsoft-site PR #23](https://github.com/elinsoft-ltd/elinsoft-site/pull/23) (Slice 756), so the check stays red until it merges.
  - site/dino/privacy.html:139 "the single request" is not exact for an iPhone whose older "not now" left a clean-up pending (reviews/s744-medium.md #2)
  - elinsoft-site src/pages/dino/privacy.astro:215 "downloads no such packs, so nothing starts that component" is false on Android: the background music download starts the foreground download service (D:/elinsoft-site-worktrees/reviews/s744-high.md #3)
  - elinsoft-site src/pages/dino/privacy.astro:65 the pages do not say which outside links open without the grown-ups gate during first setup and its tour (D:/elinsoft-site-worktrees/reviews/s744-medium.md #1)
  - site/dino/index.html:139 the public site still says a new install starts by choosing books in the story store; that step is gone (code check, 2026-12-26)
  - elinsoft-site src/pages/dino/privacy.astro:212 the network permission is said to be used only for downloads, counts, reports and the offline check, but purchases, Sonos, the notification and the settings fetch use it too (D:/elinsoft-site-worktrees/reviews/s744-high.md #5)
  - elinsoft-site src/pages/dino/privacy.astro:61 only the anonymous counts are said to carry settings off the device, but after a yes the app language goes to Google in the topic name (D:/elinsoft-site-worktrees/reviews/s744-high.md #6)
  - elinsoft-site src/pages/dino/privacy.astro:75 "Buying books" leaves out that Android also sends a bought book's proof after the purchase to ask whether it was a test one (D:/elinsoft-site-worktrees/reviews/s744-high.md #7)
  - elinsoft-site src/pages/dino/privacy.astro:44 the summary's exceptions leave out the settings file fetched at every start, `/api/app-config` (D:/elinsoft-site-worktrees/reviews/s744-high.md #8)
  - site/dino/privacy.html:119 the list of what a report holds omits build number, memory and app state; the same gap already existed for phones (reviews/720b-high.md #2)
  - site/dino/privacy.html:126 "test devices store review tools use send none" has no check on Windows; unconfirmed whether Microsoft certification runs a Store-signed install (reviews/720b-high.md #4)
  - elinsoft-site privacy.astro:31 effective date unchanged (Slice 664)
  - elinsoft-site privacy.astro:106 language count typed by hand (Slice 664)
  - sirous.uk src/data/products.ts:371 says "free story store" though 19 of 23 books are paid (Slice 664)
- [x] **C2.** (Built, branch feat/s750c, PR #2662.) Privacy check script (Slice 737):
  Built in this repository (batch 1): the test split into two with true names, and the live fetch has a 30 s limit (`LIVE_TIMEOUT_MS`, one `AbortSignal.timeout` over the answer and the body) that ends as `privacy check failed: ...` with exit 1, with a test against a server that never answers. **Built in elinsoft-site (PR #24, see C1):** the `links.ts` problem report line is limited to Android and iPhone. Also here: `.github/scripts/test-map.mjs` was synced with its original (3 lines), because `test-map-copy.test.mjs` failed for every change under `.github/`.
  - `check-elinsoft-privacy.test.mjs:30`: the test name says equal, but it first asserts a difference.
  - `check-elinsoft-privacy.mjs:75`: the live fetch has no timeout (the job limit is 5 minutes).
  - elinsoft-site `src/data/links.ts:72`: offers a problem report with no platform limit, though the policy gives it to Android and iPhone only.

### Not yet verified, part B

- [session] Real mutexes between processes for `Lock-Emulator`, `Save-CleanSnapshotUnderLease` and `Enter-QuietMachine`.
- [session] A real `pc-lock.mjs` (only the fake script ran): the same-session `tools: ` hold, the ancestor test of `Request-PcLock` (`Get-CimInstance` on Windows), the pending state.
- [phone] Which evidence `Test-ApplyFinished` accepted on the real palette page: the step passed on the S21, but the check does not log which one.
- [phone] The time of each quick drawer round: it is not logged.

**Checked, part B (2026-12-28, PR #2698):**
- [x] Windows PowerShell 5.1 (5.1.26100): `tools/test-pc-lock-check.ps1` (31 s), `tools/phone/test-phone-lib.ps1` (84 s) and `tools/phone/test-run-checks.ps1` (21 s) all pass.
- [x] `themed-icon` on the S21 (R3CR30FQT0V), dev build beside the store app 1.149.13: MEASURED in 140 s, one crop per Dino icon, 2 hues each, both read Themed. Both crops were looked at: icon only, no label or drawer background. The switches went back to `master=off themed=off`; progress lines came every 15 to 18 s. Log: `D:/ReadTheStupidText-worktrees/reviews/s750b-b2-themed-icon.log`.
- [x] `stop.ps1` against a real emulator (instance 2, emulator-5556, no PC lock held): `start-warm.ps1 -Instance 2` booted from the snapshot (15 s), `stop.ps1 -Instance 2` stopped it (11 s) and left emulator-5554 running, a second stop said there was nothing to stop; all exit 0.

*Changed while building, part B:* `.github/scripts/test-map.mjs` is refreshed to the current ClaudeSkills original, because `test-map-copy.test.mjs` failed for every change under `.github/` (part C did the same).

**Review, part B:** `reviews/s750b-high.md` (high, in the cloud, of 891afdb45: 0 important, 4 small) and `reviews/s750b-medium.md` (the `test-map.mjs` copy: 0 important, 1 small).

*From review, part B:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750b-high.md findings 4/4 "It is dead test code and tests nothing"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750b-medium.md findings 1/1 "none at run time, only a repeated comment"
- Skipped #1 (`reviews/s750b-high.md`): "small - tools/pc-lock-check.ps1:20-27 (`Test-PcLockOff`, `$script:PcLockOffSeconds = 600`)" - not fixed: small, no wrong behaviour in normal use.
- Skipped #2 (`reviews/s750b-high.md`): "small - tools/emulator/common.ps1:114-118 (`Lock-Emulator`)" - not fixed: small, no wrong behaviour in normal use.
- Skipped #3 (`reviews/s750b-high.md`): "small - tools/phone/checks/_themedicon.ps1:150-152 (`Get-IconCropBox`)" - not fixed: small, no wrong behaviour in normal use.
- Skipped #4 (`reviews/s750b-high.md`): "small - tools/test-pc-lock-check.ps1 (new block after "the start leaves only the mark it inherited")" - not fixed: small, no wrong behaviour in normal use.
- Skipped #1 (`reviews/s750b-medium.md`): "small .github/scripts/test-map.mjs:2538 The comment line above `cloudPasses` is written twice (belongs in ClaudeSkills)" - not fixed: small, no wrong behaviour in normal use; the text is owned by ClaudeSkills, so the fix belongs there.

#### Small review findings (not fixed), part B

- tools/pc-lock-check.ps1:20 the self-test switch-off is written once at load, so a self-test running over 10 minutes would then ask the real `pc-lock.mjs` (reviews/s750b-high.md #1)
- tools/emulator/common.ps1:114 `Lock-Emulator` uses `$TimeoutSeconds` for the PC-lock wait and again for the mutex wait, so a caller can wait twice that long (reviews/s750b-high.md #2)
- tools/phone/checks/_themedicon.ps1:150 `Get-IconCropBox` computes right and bottom before clamping, so a box starting off-screen loses width (reviews/s750b-high.md #3)
- tools/test-pc-lock-check.ps1 a `Start-Emulator` stub is defined and at once replaced, so it tests nothing (reviews/s750b-high.md #4)
- .github/scripts/test-map.mjs:2538 the comment line above `cloudPasses` is written twice; fix in the ClaudeSkills original (reviews/s750b-medium.md #1)

### Not yet verified, part C

- Done, read 2026-12-27: https://dinoreader.sirous.uk/privacy shows "27 December 2026", so this repository's site pages are live.
- Replaced 2026-12-27: elinsoft-site PR #23 (Slice 756) is merged; `privacy-in-step` is still red only for the Cancel sentence of Slice 739, which is Slice 758's work, not this slice's. The "three places" and "draft PR #23" wording under C1 is the state before that merge.

**D. New-books push and its notification**
**Touches, part D:** `src/Dino/DinoReader.Core/NewBooksPush.cs` (about 40 lines), `src/Dino/DinoReader.Core/NewBooksUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushController.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Waiting/WaitController.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs` (about 140 lines), `tests/Dino/DinoReader.Tests/NewBooksUsageTests.cs` (about 40 lines), `.maestro/dino/notify-ask-blocked-unlock.yaml` (under 20 lines)
**Waits for:** none
**Analytics, part D:** none: nothing a user sees changes

- [x] **D1.** (Built, batch 1 of branch feat/s750d.) Push, "not now" and the tap counts. **Built:** (b) `NewBooksPushSync.CleanUpAsync`: once the token delete worked, the saved topic and the pending mark are cleared even when leaving the topic failed (`FinishCleanUp`); a failed delete keeps both, and a yes that came meanwhile keeps its state so its join starts from the mark. (c) `Request` writes `CleanupPending` before `Choice` for a no (test `A_no_writes_the_clean_up_mark_before_the_choice`). (d) the source test now asserts the exact `InBackground(...)` call of `TurnOnAsync` and `TurnOffAsync`; the stalled-yes test says what it guards (the gate-held case is `A_yes_behind_a_stalled_start_up_call_is_saved_at_once`); the switch-read condition moved to `NewBooksPushSwitch.NeedsJoin` (Core) with a test. (e) `WaitController` lost `counted`. (f) the stale closing comment of `notify-ask-blocked-unlock.yaml` is corrected. (g) source tests for `Receive` (counts through `Taps`, then queues), `AttachUsage` (`NewBooksNotificationOpened`), `App.xaml.cs`, `MainActivity` and the iOS delegate. (h) `NewBooksShownCount.ShowAsync` runs `onShown` inside the same catch as the count: a failing save after the push still counts once, keeps the pop-up and never runs the push-failed path. Each new test was broken once and failed. **Settled with a reason:** (a) no change to `DeleteTokenAsync` on iOS: on 27 December 2026 the firebase-ios-sdk main branch sources were read on the PC (`FIRMessaging.h`, `FIRMessaging.m`, `FIRMessagingTokenManager.m`; the app pins the 12.19.3.1 package, whose own source was not read). They do not show that `Installations.delete` first, or skipping `DeleteData`, removes the token and topics on the server, and an older yes-then-no leaves the same saved state, so the order stays unchanged, as Slice 744 wrote it. In those sources `deleteData` deletes the token first and registers again only when auto-init is on. (i) `send.mjs`: no change; the window of the one-time recount ended 27 December 2026 05:45 UTC and #2527 merged on 25 December. **Results:** the Android debug build and the Windows Release build are ok on the PC; the 13 test groups of the change passed on GitHub at 7997b875a (`test-map.mjs verify`). Emulator flows passed: `notify-ask-blocked-unlock` (99.0 s), `notify-ask-unlock` (161.6 s).
  Emulator flows, second run (same code, 7997b875a): `new-books-push-tap` PASS (95.8 s), `notify-ask-stalled` PASS (105.3 s), `new-books-banner` PASS (243.8 s).
  **Not yet verified, part D:** on a phone, a no after a yes whose leave fails offline, then an online start: no second leave, no new token, and no topic message arrives; the iOS build of the changed shared code (`WaitController`, `NewBooksPushController`), which no check here has compiled. (Read in the index pass, 2026-12-27: the iOS build is done, `dinoreader-ios` run 52081926439 on 0b2837d12, which contains part D, compiled the app; the phone check stays open.) Original items:
  - src/Dino/DinoReader.Core/NewBooksPush.cs:272 a clean-up still pending from an older "not now" runs DeleteData first, which can register the phone before deleting it (reviews/s744-high-2.md #4)
  - src/Dino/DinoReader.Core/NewBooksPush.cs:359 if leaving the topic fails but the delete works, the topic stays saved and the next start tries to leave it again (reviews/s744-high-2.md #5)
  - `src/Dino/DinoReader.Core/NewBooksPush.cs:171` a "no" is stored before its clean-up mark, so a kill between the two writes loses the clean-up (reviews/s709-high.md #2)
  - `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:667` two new checks still pass with their rule broken, and the new retry condition has no test (reviews/s709-high.md #3)
  - `src/Shared/Sirous.Reading.Mobile.Shared/Waiting/WaitController.cs:31` the `counted` option has no caller and no test any more (reviews/s709-high.md #4)
  - `.maestro/dino/notify-ask-blocked-unlock.yaml:57` the menu tip gets only 3 s after OK, while `notify-ask-unlock.yaml` allows 30 s for it (reviews/s709-check-2.md #2)
  - `NewBooksPushRouter.cs:42`: the tests cover `NewBooksTapCount` alone, so the wiring (`Receive`, `AttachUsage` in `App.xaml.cs`) has only the device check (Slice 712).
  - `NewBooksFlow.cs:127`: if `RecordShown` throws after a successful push, the pop-up is on screen and uncounted (as before this change) (Slice 712).
  - tools/dino/new-books-push/send.mjs:88 an old-shape week state can be recounted to include books already announced; a one-time transition, avoided by a merge before 26 December 2026 03:00 UTC or after 27 December 05:45 UTC (#2527 merged 2026-12-25), small (reviews/701c-high.md #2)

**E. The caption card and swipes on the reading page**
**Touches, part E:** `src/Dino/DinoReader.App/PictureTextPages.cs` (over 20 lines), `src/Dino/DinoReader.Core/PictureTextBook.cs` (under 20 lines), `src/Dino/DinoReader.Core/CaptionDrag.cs` (under 20 lines), `src/Dino/DinoReader.App/AndroidCardScroll.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs` (under 20 lines), `src/Dino/DinoReader.App/ReadingSurface.cs` (under 20 lines), `.maestro/dino/text-card-cut-lines.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/PictureTextBookTests.cs` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)
**Waits for:** none

- [x] **E1.** (Built, batch 1 of branch feat/s750e; the device checks are under *Not yet verified, part E* below.) Slice 740 (sideways card, half a line):
  - .maestro/dino/text-card-cut-lines.yaml:461 the flow never swipes sideways on the card, or on the blank area below the last whole line (reviews/s740-high.md #2) **(done: step 11b of `text-card-cut-lines.yaml` swipes back on the card (page 6 to 5). The upright card has no blank strip (on the S21 it ends at 77.7% of the height and its last whole line fills it), so the strip swipe is step 14, on the sideways card at 92% height (page 8 to 9), and back (9 to 8). `ReadingSurface.TurnPage` writes the Debug line `surface page turned from=A to=B` and the flow expects `from=6 to=5`, `from=8 to=9` and `from=9 to=8`. These markers catch a swipe that turns nothing, not one that turns two pages: with two turns on every swipe all three lines are still written, whatever the flow's comment says (`reviews/s750e-medium-flow-step14.md` #1). The S21 log of run 3 has one line each for 5 to 6, 6 to 5, 8 to 9 and 9 to 8. Step 14's hand drag and fling now run at x=60% on page 3; before, at x=85%, they missed the card, so Slice 740's sideways drag had never been checked by this flow. The marker `still after a hand drag page=3` fails the flow when both the drag and the fling miss. Passed on the S21 on 2026-12-27, one turn per swipe.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:977 Windows sizes these cards from the estimated line height only, so a blank strip or a cut line is possible (reviews/s740-high.md #3) **(no change: the Windows head has no reader of real lines: `NoTextLineSource.Read` is null (`TextLineSource.cs`), and `WindowsTextMeasurer` measures the width of one unwrapped line only; the repo has no use of Win2D's `CanvasTextLayout` line metrics, an API to read the documentation of and run on the Windows head, which is not run. No estimate is safe: with the estimated pitch p and the real one r, a card of k lines is k times p high and shows a piece of a line unless p equals r, so any estimate cuts a line somewhere. The card keeps the estimate; the Windows head shows what it shows.)**
  - src/Dino/DinoReader.Core/PictureTextBook.cs:85 `WholeLinesHeight` repeats the rule of `UprightCardHeight`, and the wiring is untested (reviews/s740-high.md #5) **(done: `UprightCardHeight` now calls `WholeLinesHeight`; `UprightCardHeight_IsTheSideCardsRule_OnAnyPicture` is the test of the shared rule. The padding sum is now two Core methods the app calls (`ScrollPadWhenOnLabel` in `PanelContent`, `WholeLinesHeightInPaddedCard` in `FitFreeCard`) with tests of each (`PaddingOnTheBorder_...`, `PaddingOnTheLabel_...`); a test that reads `PictureTextPages.cs` itself was written and dropped, because a source-reading class must be listed in `.claude/test-map.json` (`dino-scanners`), which another open pull request (#2647) holds. So a change that puts the padding back on the label but still calls the same methods is not caught by a test: add the scanner line when that file is free.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:1006 the free card and `PanelContent` now set `_scrollPad` differently with no comment there (reviews/s740-medium.md #1) **(done: a comment at both places.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:976 with lines of different heights (fallback glyphs) the top line can show cut on the sideways and stacked cards (reviews/s740-check.md #1) **(done: `SettleTarget` rests on the top of a real line first (`RestingTop`), and only when no top is free of a cut falls back to a place that puts a line's bottom on the edge; tests with uneven lines (`PhonePage`, the mixed lines).)**
  - src/Dino/DinoReader.Core/PictureTextBook.cs:85 no test covers the padding wiring: the padding back on the label margin would keep every test green (reviews/s740-check.md #2) **(done: see the wiring test above.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:976 seen on the S21 after a slow drag: a 1 dp sliver of the highlight of the line above can show at the card's top edge, with no letters cut (`s21-2-after-drag.png`) **(done: a resting place is the top of a real line rounded up to a whole dp (`RestingTop`), so a screen that rounds the offset down shows nothing of the line above; `RestingTop_IsTheTopRoundedUpToAWholeDp` and the settle tests with fractions. The rounding did not remove it: on the S21 a 2-3 dp band of the highlight still showed, because the upright card keeps 10 dp above its first line, which shows the end of the line above, and the fade was solid over only 6 of those 10 dp. It is now solid over all 10 dp and clears over 4 dp more (`PictureTextBook.TopFadeShape`, test `TopFade_IsSolidOverTheWholeTopPadding_ThenEndsSoftly`). The Slice 124 mock draws a 22 px fade from 95% to clear; the colour and the 95% are kept, the shape differs so no band shows. S21 runs 2 and 3: no band, and the first line is not paler.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:976 seen on the emulator: a "Reading page 5" pill lies over the card's first line (`card-26`, `card-27`); not checked whether it predates this slice **(what it is: the wander pill, a real control, not a Debug or test marker: `ReadingPage.RenderChrome` (`ReadingPage.xaml.cs`) shows `WanderPill` with `ReadingText.ReadingPage(n)` while `PageFollower.IsWandering` and a read is not idle, that is when the child swiped to another page than the one being read (Decision 80). It predates Slice 740. Seen on the S21 too: held sideways the pill covers the first words of the card's first line (run 1 `card-26` and `card-28`, run 2 `card-29`); upright it lies on the picture. A layout bug, older than this slice, in `ReadingPage.xaml:42` (`WanderPill`, centred, top margin 18), which is not on this part's Touches line, so it is not changed: open, in *Small review findings* below.)**
- [x] **E2.** (Built, batch 1 of branch feat/s750e.) Slice 706 (upright card):
  - tests/Dino/DinoReader.Tests/PictureTextBookTests.cs:349 a page with one taller line can still be cut by the story's own scroll (constructed test data) (reviews/706-high.md #4) **(done: `ScrollTargetFor` takes the nearest top of a line whose window cuts no letters and still shows the sentence's first line when its own target cuts; `ScrollTargetFor_APageWithOneTallerLine_MovesToAWindowThatCutsNothing`. Where no such top exists (the old constructed page of `ACardAsTallAsItsTallestRun_...`: 50 dp lines with a 70 dp first line, a 130 dp card) the target stays the line's top and the card's settle decides after a hand; no card height can hold every window of such a page without a cut.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:495 the Debug cut verdict can fire just after a late finger lift (reviews/706-check.md #1) **(no change: `StillTimer` in `PictureTextPages.cs` already waits for `touched || sawFinger`: a tick that still finds a finger on a dragged card sets `sawFinger` and asks the timer to start again, and the next tick, with the finger gone, clears `sawFinger` and starts it once more, so the verdict comes a whole still time (400 ms) after the lift, past the settle's own 150 ms quiet and its first scroll.)**
- [x] **E3.** (Built, batch 1 of branch feat/s750e; the device checks are under *Not yet verified, part E* below.) Slice 731 (sideways swipe on the card):
  - src/Dino/DinoReader.App/ReadingSurface.cs:615 the open book's right-page words probably have the same dead swipe (older than this change) (reviews/s731-high.md #2) **(done: `OpenBookWords` calls `CardScrolls.Platform.WatchSwipe(_panel, _scroll, ...)`, left is next; `ReadingSurface.Swipe` lets one answer through per swipe (`SwipeTurnGuard`: one turn per touch on Android, a 200 ms window on iOS and Windows) so the container's recognisers and the scroll's watch never turn two pages.)**
  - src/Dino/DinoReader.Core/CaptionDrag.cs:54 a curved swipe that starts upward turns nothing on the card but turns on the picture (reviews/s731-high.md #3) **(done: `CaptionDrag.Lift(x, y)` turns a drag decided a scroll when it ends at least twice as far across as along and past the least travel; a real vertical scroll never does; one turn per lift stays; tests `Drag_ACurvedSwipeThatStartsUpward_...`. On iOS the pan never begins for a drag that starts vertical, so a curved swipe there stays a scroll: Not yet verified.)**
  - src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:57 unconfirmed: the iOS pan decides from `TranslationInView` inside `ShouldBegin`; on the iOS simulator (2026-12-25, run 51804350929) card swipes turned one page, but the log line `text-card swipe holds the scroll` was not obtained (reviews/s731-high.md #4) **(done: `ShouldBegin` asks `CaptionDrag.BeginsSideways` with `VelocityInView` first (points per second, where the finger goes) and the translation only without velocity; the log line is kept in `Follow`. UIKit documentation pages could not be read in this session (titles only): the choice rests on general UIKit knowledge, unconfirmed, and the simulator run is Not yet verified.)**
  - docs/plan/slices/731-dino-swipe-on-caption-card-turns-page.md:33 work item 1's iOS and Windows answer is not recorded; the iOS simulator swipe ran on 2026-12-25 on the built code, and the Windows head is still not run (reviews/s731-high.md #6) **(the answer, read from the code today: iOS: `IosCardScroll.WatchSwipe` adds a pan of its own to the scroll view that begins only for a sideways drag (`BorderTakesSwipes` false, so the reading surface's swipe is the only other one); the simulator turned one page per card swipe on 2026-12-25 (run 51804350929). Windows: `NoCardScroll.WatchSwipe` does nothing and `BorderTakesSwipes` is true, so the card turns pages only through the Border's MAUI swipe recognisers (`PictureTextPages.PanelSwipe`); the Windows head is not run, so a swipe on the words there is unverified. This file is not on Touches, so the answer is written here.)**
  - src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:45 unconfirmed: iOS card swipe now needs 100 pt; the picture likely turns on a shorter flick (reviews/s731-check.md #1) **(no change: MAUI 11.0.20's `GesturePlatformManager.iOS.cs` uses `UISwipeGestureRecognizer` and no `Threshold` was seen in it, so the picture on iOS probably has no 100 pt distance. The card keeps `CaptionDrag.SwipeLength` (100) on both phones, which `LifecycleSubscriptionTests.Drag_BothPhonesAskForTheSameSwipeLength` requires. A shorter iOS length is a one-line change once a phone shows the picture turning on less: Not yet verified.)**
  - src/Dino/DinoReader.App/PictureTextPages.cs:946 a second finger can likely still turn the page through the card's padding or the picture (older than this change) (reviews/s731-check.md #2) **(done on Android: `TouchTally` notes a second finger that lands within 150 dp of the first, and `ReadingSurface.Swipe`, where every swipe turns a page, turns nothing then; a thumb resting further away does not count. iOS: the swipe recognisers ask for one finger.)**
  - src/Dino/DinoReader.App/AndroidCardScroll.cs:101 with a thumb resting elsewhere, a one-finger card swipe is ignored on Android but turns on iOS (reviews/s731-check.md #3) **(done: both turn it. Android now follows the finger that went down on the card by its pointer id (`WindowPress.Id`, `FindPointerIndex`) and only a second finger that lands on the card cancels the swipe; iOS counts only the touches that began on the card's view, so a thumb outside never stopped it.)**
  - src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:45 no space between the statement and its trailing comment (reviews/s731-check.md #4) **(done.)**

### Not yet verified, part E

Verified on the S21, 2026-12-27:

- `text-card-cut-lines` PASS twice, 337.4 s and 335.7 s (`D:/ReadTheStupidText-worktrees/reviews/s750e-device/run2` and `run3`); the only change between the two runs is the flow's step 14 and one dropped marker.
- `text-card-swipe` PASS at 9cc5eab94, 75.4 s (`D:/ReadTheStupidText-worktrees/reviews/s750e-device/run-swipe.log`): one page per swipe, level and slanted, both ways, portrait and sideways; vertical drags turned none.
- The Android and Windows Debug builds passed.

The iOS simulator run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52060281198 (9cc5eab94): the build passed and the app did not crash, but `text-card-swipe` failed before any swipe (the book never opened; the flow's header says it does not cover iOS), so it says nothing about iOS swipes.

Still open:

- Android: the open book's word swipes (tablet or unfolded): a sideways swipe on the right-page words turns exactly one page; a curved swipe that starts upward and ends sideways turns one page on the card; two fingers on the card or the picture turn none; a thumb resting elsewhere does not stop a one-finger card swipe.
- iOS: the log line `text-card swipe holds the scroll` for a card swipe, one page per swipe, a flick on the card of the length that turns the picture (if the picture turns on a flick shorter than 100 pt, the card needs a shorter length on iOS too), a vertical drag still scrolls, a thumb elsewhere does not stop the swipe, and the open book's words turn the page.
- The fade at the very end of a long page on iOS and Windows (`reviews/s750e-medium-device-fixes.md` #1).
- Windows head: only built, not run; the card swipe and the open book's words there rely on the Border's and container's MAUI recognisers.

**F. Book content store, book builder and book checks**
**Touches, part F:** `tools/dino/content/shared.mjs` (under 20 lines), `tools/dino/content/pull.mjs` (under 20 lines), `tools/dino/picture-lessons/run.ps1` (under 20 lines), `tools/dino/premade-audio/clip_manifest.py` (under 20 lines), `.claude/skills/dino-cover/SKILL.md` (under 20 lines), `tools/dino/DinoReader.BookBuilder/FrozenReader.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/BookCommands.cs` (under 20 lines), `tools/CLAUDE.md` (under 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines), `.github/scripts/check-reader-schema.mjs` (under 20 lines), `.github/scripts/publish-store-books.mjs` (under 20 lines), `.claude/skills/create-dino-story/fa-forbidden.json` (under 20 lines), `tools/phone/check-flow-ids.mjs` (under 20 lines), `src/Dino/DinoReader.Core/Story.cs` (under 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (under 20 lines), `src/Dino/DinoReader.Core/ImportedText.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `content.lock` (under 20 lines), `src/Dino/DinoReader.App/Resources/Raw/testbooks/good-enough.dino` (under 20 lines), `tools/dino/content/shared.test.mjs` (over 20 lines), `tools/dino/content/pull-push.test.mjs` (over 20 lines), `tools/dino/premade-audio/test_premade_audio.py` (over 20 lines), `tools/phone/check-flow-ids.test.mjs` (under 20 lines), `.github/scripts/check-reader-schema.test.mjs` (under 20 lines), `.github/scripts/publish-store-books.test.mjs` (over 20 lines), `tests/Dino/DinoReader.Tests/ReaderSchemaTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/SmallFindings719FarsiTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/ScanLayoutTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StorySegmenterTests.cs` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines)
**Waits for:** none

- [x] **F1.** Slice 727 (shared book content):
  - `tools/dino/content/shared.mjs:187` on Linux and macOS only files are chmod 0444, so a rename-over writer changes the shared version; the shared folders several worktrees read exist only on the Windows PC, and CI's `--from-bucket` pull never links (`reviews/s727-high.md` #2)
  - `tools/dino/picture-lessons/run.ps1:93` the logs-only pull now links, building the whole shared version, and `--include` is ignored; harmless on this PC whose cache is full (`reviews/s727-high.md` #3)
  - `tools/dino/content/pull.mjs:386` a `pull --own` that fails while placing files leaves a half copy and does not restore the link; a rerun finishes it (`reviews/s727-high.md` #4)
  - `tools/dino/content/shared.mjs:280` a leftover that cannot be deleted fails a pull whose link succeeded, or hides the build error (`reviews/s727-high.md` #5)
  - `tools/dino/content/shared.mjs:124` clearing a dead lock can overwrite a newer holder's lock, so two pulls hold it (`reviews/s727-high.md` #6)
  - `.claude/skills/dino-cover/SKILL.md:75` some book-writing routines and hints still do not say `pull --own`; hints only (`reviews/s727-high.md` #7)
  - `tools/dino/premade-audio/clip_manifest.py:79` the unreadable-manifest rename skips the shared-books guard: raw `PermissionError`, no hint, nothing lost (`reviews/s727-check.md` #1)
- [x] **F2.** Slice 718 (book builder and rules):
  - tools/dino/DinoReader.BookBuilder/FrozenReader.cs:103 the lock wait retries every `IOException` for 30 minutes, not only a held lock
  - tools/dino/DinoReader.BookBuilder/FrozenReader.cs:87 the `built` marker holds the lock path instead of the commit, and `.lock` files pile up
  - tools/dino/DinoReader.BookBuilder/FrozenReader.cs `CopyBook` deletes and copies a book's folder outside the lock, so two builders on the same book and commit can still collide (already so before this slice)
  - tools/CLAUDE.md:49 the store-app rule does not say that `pm clear` or a reinstall wipes the `no-usage` marker, so it must be written again after either
  - .github/workflows/dinoreader.yml:81 the comment still names the group `dino-tests`
- [x] **F3.** Slice 719 leftovers and Slice 739:
  - .github/scripts/check-reader-schema.mjs:22 `AnimalSoundTables.cs` and `AnimalSoundWords.cs` are not in `READER_SET`, although `KoreanNames.cs` reads animal names from them (reviews/s719-high.md #2) (done)
  - .claude/test-map.json:42 the local `dino-content` group runs only `AudioClipManifestTests`, while the CI job also runs `FarsiGlossaryTests` (reviews/s719-high.md #3) (done)
  - .claude/skills/create-dino-story/fa-forbidden.json:40 the `forms` list of one forbidden phrase leaves out five verb forms (reviews/s719-high.md #4) (done)
  - tools/dino/DinoReader.BookBuilder/BookCommands.cs:470 with `wholeWord`, compounds and stretched spellings are no longer caught (reviews/s719-high.md #5) (done)
  - tools/phone/check-flow-ids.mjs:72 `isBuiltFromName` accepts any capital or digit ending after a built prefix, so a misspelled id passes (reviews/s719-high.md #6) (done)
  - tools/phone/check-flow-ids.mjs:122 missing space in `) :textExists(` (reviews/s719-high.md #7) (done)
  - src/Dino/DinoReader.Core/Story.cs:60 deleting `PageDraft.cs` leaves `PageRegion.Toggled()` and `ImportedText.PageText` (`ImportedText.cs:7`) with callers only in tests (reviews/s719-2-high.md #5) (done)
  - .github/scripts/publish-store-books.mjs:1924 a book skipped for an inside-picture, high-res-picture or shared-id problem still shows `<text hidden>` as the reason (reviews/s719-2-check.md #1) (done)
  - .github/workflows/tools-selftests.yml:351 with no `if:`, the download-hold self-test is skipped when an earlier setup step fails, while the test steps after it still run (reviews/s719-2-check.md #2) (done)
  - content/dino/happy-birthday-seagull/audio/ko/manifest.json:782 it and good-enough still speak their Korean ending and now-story lines with a sentence-like title bare; they need `spoken` forms and 4 new clips (reviews/s719k-content-high.md #1) (done: 4 Korean clips made, happy-birthday-seagull ending 5.26 s and now-story 5.68 s, book 7 to 8, ko pack 2 to 3; good-enough ending 5.29 s and now-story 4.68 s, book 27 to 28, ko pack 3 to 4; private content PR https://github.com/elinsoft-ltd/dino-content/pull/20, commit 58dd24d, pinned in `content.lock`; checked by check-audio (44 manifests line up) and by length only, nobody has listened to them)
  - src/Dino/DinoReader.App/AudioPackStore.cs:936 the `audio_unpack` time also includes the manifest check and publishing the folder (reviews/s739a-high.md #3) (done)

*Built, part F (2026-12-27, PR #2647):*
- F1: shared book folders read-only on Linux and macOS too, safer lock put-back, a failed own pull undone, hints.
- F2: the frozen reader lock waits only for a held lock, fixed lock files, the book copy runs under a lock.
- F3: reader set, Farsi forms and whole-word match, flow id check, `dino-content` group, dead `PageRegion.Toggled` and `ImportedText.PageText` removed, store skip reasons, self-test order, `audio_unpack` time, 4 Korean clips.
- The targets self-test and two READERS line numbers were updated because this branch added `FarsiGlossaryTests` to the `dino-content` group and Slice 752 moved lines in `test-build-key.ps1` on main.

### Not yet verified, part F

- `FrozenReader.IsHeldByAnotherProcess`: Linux HResult 11 was measured; the Windows values 32 and 33 were not exercised by a run on their own (they and macOS 35 are from the .NET documentation).
- `tools/dino/picture-lessons/run.ps1` was not run on the PC.
- Nobody has listened to the 4 new Korean clips (not an owner step: the owner reviews only Farsi and English).

Passed on the PC: `node --test tools/dino/content/shared.test.mjs` as a normal user (27 passed, 1 skipped); BookBuilder `check` for Farsi (all 23 books current, no new Farsi hits); `AudioPackStore.cs` builds in the Windows Release build (`Build-TestPackage.ps1 -App dino`, exit 0). The `tools-selftests.yml` jobs ran green on GitHub for PR #2647.

resume: (part G, 2026-12-27) session slice-750g ended on the Claude 5-hour limit (about 20:05Z), ledger stage `cloud running` batch 3. Branch `feat/s750g`, PR #2681 (draft), head 7c88595f8, worktree clean. Next: confirm batch 3 finished and `BookTextCurrencyTests` passes (it failed at 4c2867880), then finish the gate: review, device checks (earlier runs in `reviews/s750g-*.log`), checks, docs, merge.

**G. Shelf audio packs and crash code**
**Touches, part G:** `src/Dino/DinoReader.App/ShelfAudioPacks.cs` (over 20 lines), `src/Dino/DinoReader.Core/ShelfAudioPlan.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (under 20 lines), `src/Dino/DinoReader.App/AudioPackStore.cs` (under 20 lines), `src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/TestStore.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs` (under 20 lines), `worker/crashes.ts` (under 20 lines), `docs/analytics/dino-voice-queries.md` (under 20 lines), `tools/phone/checks/first-run-voice.ps1` (under 20 lines), `tools/phone/checks/pack-no-ask.ps1` (under 20 lines), `src/Dino/DinoReader.App/BookUpdater.cs` (under 20 lines)
**Waits for:** none

- [x] **G1.** (Built, batch 1 of branch feat/s750g; see *Not yet verified, part G* below.) Slice 720 parts C and D (the shelf's audio packs):
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:73 after a text swap a family language with no pack installed is not planned again; the filter predates part D (reviews/720d-high.md #2) **Built:** `TextChanged` plans every family language (`ShelfAudioPacks.cs` `TextChanged`); the plan finds nothing to fetch for one that needs nothing, a cancelled language stays cancelled (`MayRun`).
  - src/Dino/DinoReader.Core/ShelfAudioPlan.cs:91 the rejected record and `MustFit` apply only while the book is in `textBehind`, so a failed text check downloads a rejected pack again and installs it unchecked (reviews/720d-high.md #3) **Built:** a pack the record says does not fit this text is skipped when the text check failed (`textBehind` is null; `ShelfAudioPacks.TextBehindAsync` now returns null, not an empty set, then), and for a book in `textBehind`; with a set that does not list the book the text is current, the pack is for it and it is fetched again (`BookTextCurrencyTests`). Tests in `ShelfAudioPlanTests`. The unchecked install itself on a failed text check is not changed: the plan cannot know the text is behind then, and a rejected pack is the case that downloaded twice.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:736 a pack is downloaded in full when the phone's texts are already known to be null (reviews/720d-high.md #4) **Built:** `AttemptAsync` rejects the pack and downloads nothing when the phone's texts are null.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:152 a removed book keeps asking for its own-language run (reviews/720d-high.md #5) **Built:** `ScanOnceAsync` forgets opened books that are not on the shelf (`OpenedBookAudio.Forget`, test).
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:631 the log line still says a behind book's packs wait, and the summary comments of `BookUpdater.SyncTextAsync` and `FetchAndStageAsync` describe the old hold-back (reviews/720d-high.md #6) **Built:** log line and the summary comments of `BookUpdater.SyncTextAsync`/`FetchAndStageAsync` reworded; `tools/phone/checks/pack-no-ask.ps1` waits for the shorter 'have older text than the store'.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:431 untick then re-tick shows a card for the opened books only, a gap, then a second card (reviews/720d-check.md #1) **Built:** `Start` (visible) on a live run that fetches for the opened books only replaces it in one step by a visible run that plans the whole shelf (`TryReplaceOpenedOnly`; the run's `OpenedOnly` flag is Core).
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:422 every later save restarts a live own-language run that was never a family language (reviews/720d-check.md #2, reviews/720d-check2.md #1) **Built:** a live run that was never a family language's (`ShelfRun.OpenedOnly`) is left running by a save (`ShelfDropAction.Keep`, `OpenedBookAudio.ActionFor`, test); only a run of a language the family just dropped is restarted.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:431 the stopped run's joined scope is applied twice (reviews/720d-check.md #3, reviews/720d-check2.md #2) **already fixed:** `ShelfAudioPacks.cs` `End` makes no follow-up for a run that was retired (`ShelfRunBook.EndAndFollow` needs `ended.Retired`), and the restart's new run starts with an empty ask, so the scope is applied once (`ShelfRunBookTests` line 385 test).
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:416 `FetchAgain` comes from a `LiveCodes` snapshot, but `Stop` retires whatever run is live later (reviews/720d-check.md #4) **Built:** `DropRun` decides and acts in one step under `_gate` (`ActionFor` on the live run read there), no `LiveCodes` snapshot.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:467 two saves in a row can leave two runs for one language running at once (reviews/720d-check.md #5) **Built:** `ShelfRunBook.Retire` chains the unwinding task (`Task.WhenAll` of the earlier one and this run's), so run C waits for A as well as B (test `A_run_stopped_before_it_unwound...`).
  - src/Dino/DinoReader.App/OnboardingListenPage.cs:464 the first-run listen step now holds Continue dim while the demo pack downloads (reviews/720c-high.md #8) **already fixed (obsolete):** `OnboardingListenPage.cs:481` `StartRead` plays the bundled page's clips through `_read`/`_player`; it never goes through `ReadingPage.StartReadAtAsync`, so it waits for no pack since Slice 701.
  - src/Dino/DinoReader.App/AudioPackStore.cs:706 a disk error from the new version lookup escapes `InstallAsync` (reviews/720c-high.md #9) **Built:** `IsInstalledAt` catches `IOException`/`UnauthorizedAccessException` (`// no-fallback:`) around the version look that decides only the 'queued' count.
  - src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs:104 `pack_wait` is also sent for the onboarding demo read, which the other reading counts leave out (reviews/720c-check.md #2) **Built:** `DemoReadCounting` lists `PackWait` (test in `UsageEventTests`); `RecordPackWait` asks it with `_demoRead`. The query doc says the demo read sends none.
  - src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs:82 the reported seconds include the time the read was held after the download ended (reviews/720c-check.md #3) **Built:** `PackWaiter` measures to the look that settled the pack (`PackWaitResult.WaitedFor`, tests in `AudioPackWaitTests`); `double3` uses it.
  - tools/phone/checks/first-run-voice.ps1:43 a pack already in when the book opens still fails the check on a working build (reviews/720c-check.md #4) **Not changed:** the script cannot name the opened book in the app's 'pack in' log lines (they carry the store id, the script only the slug), and the shelf holds four books, so any 'pack in' line before the wait would hide a real failure as inconclusive (a first try did exactly that, review rtst-750g-high #1, reverted). The existing hint already names the cause; the check needs a run on a slower line.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:536 a book the live run planned without is fetched only after all the others (reviews/720c-check2.md #2) **Built:** a run that finds a book asked for by name outside its plan stops after the pack it is on (`ShelfRun.AskedBeyondPlan`, test) so the follow-up plans again with that book first.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:606 a wake that arrives while the listing request is in flight is lost (reviews/720c-check2.md #3) **Built:** `ShelfRun.Wake` is sticky: a wake with no nap makes the next nap return at once (test).
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:534 `MayRun` now runs before the run is retired (reviews/720c-check2.md #4) **Built:** `EndAndFollow` takes `Func<bool>` and asks it after the run left the book; `MayFollow` reports a throw and makes no follow-up (test).
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:690 a very narrow window where a read starts silent although its pack is retried at once (reviews/720c-check3.md #1) **Not changed:** the window is the few statements between `Handled` and `End` (one lock exit to the next); after it the follow-up's `IsPlanning` brings the book, and a failed pack is then tried at once again. Closing it would keep a failed book's ask open until the follow-up and make the read wait for a second try of the same pack. No evidence of a read that started silent.
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:690 the new call to `Handled` in `FetchAllAsync` has no test of its own (reviews/720c-check3.md #2) **Built:** `AudioPackWaitTests.TheShelfRun_MarksEachBookItFinishesWithHandled...` pins the call in the source (the App cannot be unit-run).
  - src/Dino/DinoReader.App/ShelfAudioPacks.cs:452 saving the story languages restarts an opened book's own-language download; came with part D (reviews/720c-check5.md #2) **Built:** same fix as the :422 line (`Keep`).
- [x] **G2.** Slice 720 part E (crash fields) and test store:
  - docs/analytics/dino-voice-queries.md:10 says `fallback` has no `double4` while line 8 differs (reviews/720c-check6.md #2) **Built:** the sentence names the two store reasons that carry `double4`.
  - worker/crashes.ts:10 the documented query rule for double4 keeps the -1 unknown rows and drops a real 0 whose memory answer is unknown; it should say always drop -1, and 0 counts only where blob13 or blob14 is non-empty (reviews/720e-high.md #2) **Built:** the comment says always drop -1, a 0 counts only where blob13 or blob14 is non-empty; `worker/CLAUDE.md` already said it.
  - src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs:373 minutes in use may stop counting after a return that raises only Resumed; unconfirmed (reviews/720e-high.md #4) **Built, unconfirmed cause:** `Resumed` also calls `SetRunning(true)` (idempotent: `ForegroundClock.Enter` keeps the first time, the timer is `??=`); whether a platform raises only Resumed is not shown, AppTrace already treats it as foreground.
  - src/Dino/DinoReader.App/Testing/TestStore.cs:450 `FixtureListing` sets no reader schema; also a Slice 720 line in unverified.md (noted in reviews/720e-medium2.md, not a numbered finding) **already fixed:** `TestStore.cs:450` `FixtureListing` sets `Schema = FixturePackSchema.ThisReader`.

Verified, part G: the Windows Release build passed on 7c88595f8 (`Build-TestPackage.ps1 -App dino`, exit 0, package key f2032dc64087) and GitHub's x64 and ARM64 builds passed. On 2026-12-28 on the S21, debug build of 7c88595f8 (key 852e38fc5cf6): `first-run-voice` PASS (13 s, the read waited 1 s for its pack, then played its clips) and `pack-no-ask` PASS (268 s, causes 4, 5 and 2); no crash in the log.

### Not yet verified, part G
- [phone] Saving the story languages during an opened book's own-language download: the download must go on. No scripted check exists for this.
- [phone] Untick then tick the language while that download runs: one card for the whole shelf, with no gap. No scripted check exists for this.
- [phone] A book opened while a long run is on: its pack comes after the pack in flight. No scripted check exists for this.
- [phone] Whether any platform raises only `Resumed` on return (`CrashReporter.cs`, G2) is not shown.

#### Small review findings (not fixed), part G

- src/Dino/DinoReader.Core/PackWait.cs:155 `_settledAt` is never cleared when a later look says Wait again, so `pack_wait` can report too few seconds in a narrow case; only an analytics figure (reviews/rtst-750g-high.md #2, reviews/rtst-750g-medium.md #3)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:783 the early stop of a visible run ends its card while the rest still downloads, and logs "finished"; needs a failed pack then an open (reviews/rtst-750g-high.md #3)
- docs/plan/unverified.md:352 still names the removed `OpenedBookAudio.DroppedBy`; left for the index pass (reviews/rtst-750g-high.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:238 `Forget` uses the ids read before the pass, so a book added meanwhile is forgotten until the page registers it again; brief (reviews/rtst-750g-high.md #5)
- tools/phone/checks/first-run-voice.ps1:44 a correct build on a very fast line is still reported FAIL; a possible false FAIL is kept over a false PASS in a hand-run check (reviews/rtst-750g-medium.md #1)
- src/Dino/DinoReader.Core/ShelfRunBook.cs:98 `NapAsync` clears `_woken` after the nap, erasing a `Wake()` that lands in between; nil in effect, the run goes on to its listing request (reviews/rtst-750g-medium.md #2)
- src/Dino/DinoReader.Core/PackWait.cs:126 `WaitedFor` reads the injectable clock with `Stopwatch.GetElapsedTime`, so a test clock must use Stopwatch ticks; matters only to tests (reviews/rtst-750g-medium.md #3)
- tools/phone/checks/pack-no-ask.ps1:104 the behind-text pattern lost its suffix and matches any book's line; a hand-run check, the next wait would then say why it failed (reviews/rtst-750g-medium.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:67 `TextChanged` plans every family language, on purpose; no defect found, a plan test would pin it (reviews/rtst-750g-medium.md #5)
- src/Dino/DinoReader.Core/ShelfAudioPlan.cs:103 a rejected pack is skipped only when the text check failed (`textBehind` null); meant, and nothing shipped reaches a loop (reviews/rtst-750g-medium-2.md #1)
- tests/Dino/DinoReader.Tests/ShelfAudioPlanTests.cs:204 the renamed test covers only the null case; the empty set is pinned in `BookTextCurrencyTests.cs` (reviews/rtst-750g-medium-2.md #2)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:757 the log line "packs planned as before" is no longer exact after a failed text check; a log line only (reviews/rtst-750g-medium-2.md #3)

For the index pass, part G: `docs/plan/unverified.md:352` names `OpenedBookAudio.DroppedBy`, which this part removed (now `LeftFamily` and `ActionFor`); `origin/main`'s copy of this file carries a "resume: (part G, 2026-12-27)" note that is overtaken once PR #2681 merges and is to be dropped; the italic status line still lists part G as open (not edited on this branch, `origin/main` has rewritten that line).

**H. Windows crash reports and Windows VM checks**
**Touches, part H:** `src/Dino/DinoReader.App/Platforms/Windows/StoreUpdater.windows.cs` (under 20 lines), `src/Dino/DinoReader.App/SettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/ReportProblemPage.cs` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/LogLineFormatter.cs` (under 20 lines), `tests/Shared/Shared.Tests/Crashes/LogUserTextTests.cs` (under 20 lines), `tools/desktop-vm/checks/dino-force-end.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (over 20 lines), `tools/phone/test-run-checks.ps1` (under 20 lines), `tools/phone/checks/memory-read.ps1` (under 20 lines), `src/Shared/Sirous.Reading.Application/Crashes/InstallChannel.cs` (under 20 lines), `src/Shared/Sirous.Reading.Mobile.Shared/Crashes/AppTrace.cs` (under 20 lines), `tools/crashes/report.mjs` (under 20 lines), `tools/crashes/report.test.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `tests/Shared/Shared.Tests/Crashes/CrashReviewFixTests.cs` (under 20 lines)
**Waits for:** none

- [x] **H1.** (Built, batch 1 of branch feat/s750h; what could not run here is under *Not yet verified, part H* below.) Slice 720 parts A, B and E (Windows crash reports, store check, memory-read):
  - src/Dino/DinoReader.App/Platforms/Windows/StoreUpdater.windows.cs:62 an in-app Store update may be reported as an unclean exit; unconfirmed, needs a Store install (reviews/720b-high.md #5)
  - src/Dino/DinoReader.App/SettingsPage.cs:426 and ReportProblemPage.cs:14 stale comments, comments only; the builder also named stale comments in InstallChannel.cs and AppTrace.cs, and tools/crashes/report.mjs:127, which would label Windows unclean exits with source "play" (reviews/720b-high.md #6)
  - src/Shared/Sirous.Reading.Application/Crashes/LogLineFormatter.cs:31 an unquoted path whose user name has a space leaves one word of it; existing scrubber shared with phones (reviews/720b-check.md #2)
  - tools/desktop-vm/checks/dino-force-end.ps1:142 a failed run can leave two copies or none for later checks; opt-in check, run last (reviews/720b-check.md #5)
  - tests/Shared/Shared.Tests/Crashes/LogUserTextTests.cs:110 the guard test matches only the literal `RollingFileSystemLog.ToCurrent()`, so a writer built another way would pass it; none exists today (reviews/720b-check2.md #1)
  - tools/desktop-vm/checks/dino-store.ps1:379 `Find-LikeCards` searches by name with its own `FindAll`, which the folder rule says the dry run fails; it needs tree order (reviews/s720a-high.md #2)
  - tools/desktop-vm/checks/dino-store.ps1:213 a one-off UI Automation error while a page is drawn fails the check (reviews/s720a-check-2.md #1)
  - tools/desktop-vm/checks/dino-store.ps1:229 the grid failure message reads the grid again after the wait, so it can contradict itself (reviews/s720a-check-2.md #2)
  - tools/desktop-vm/checks/dino-store.ps1:518 later All books rounds do not confirm the opened page is the chosen book (reviews/s720a-check-2.md #3)
  - tools/desktop-vm/checks/dino-store.ps1:586 the failed round's seconds are not reported (reviews/s720a-check-2.md #4)
  - tools/phone/test-run-checks.ps1:688 a change to the test books only does not run the package id check (reviews/720e-medium3.md #2)
  - tools/phone/checks/memory-read.ps1:74 `skip-first-run` does not change a stored language other than `fa` (reviews/720e-medium3.md #1)
  - tools/phone/checks/memory-read.ps1:13 the comment says hiding the listing keeps the fixture packs in place; it only stops the open-book trigger (reviews/720e-medium4.md #1)
  - tools/phone/checks/memory-read.ps1:12 the comment says no record is written, but the import before it records the books (reviews/720e-medium4.md #2)

  **Built, part H (batch 1):**
  - (a) `StoreUpdater.windows.cs`: **no code change.** Read on 2026-12-27 on learn.microsoft.com. The page of `StoreContext.RequestDownloadAndInstallStorePackageUpdatesAsync` says only "This dialog warns the user that the app might need to restart." The sample dialog on the self-install package updates page says "This may cause the application to exit." Neither says how the app is ended or whether it starts again. A cancel gives `StorePackageUpdateState.Canceled`; failures give OtherError, ErrorLowBattery, ErrorWiFiRecommended or ErrorWiFiRequired. The Restart Manager page describes WM_QUERYENDSESSION (ENDSESSION_CLOSEAPP) then WM_ENDSESSION, which `HookSessionEnd` would catch, but that the Store uses it is only an inference. So the fault is not shown and nothing is changed: a change would risk hiding a real crash (a cancel or a failed install leaves the process running, so a mark cleared early would be wrong). `CrashReporter.EndSession` already hooks `WM_ENDSESSION` (`CrashPlatform.HookSessionEnd`, whose comment lists "an update"). Still unconfirmed; only a Store install can show it.
  - (b) Comments only in `SettingsPage.cs`, `ReportProblemPage.cs`, `InstallChannel.cs` (the Microsoft Store is a store channel) and `AppTrace.cs` (Windows goes through it, scrubbed rolling file only). `tools/crashes/report.mjs`: `crashSourceOf` gives a Windows report the source `windows`, so it pairs with no Apple or Play crash; only `report.mjs` reads the value; android stays `play`, ios `apple`. Test in `report.test.mjs`, mutation-checked (Windows mapped to play fails it).
  - (c) `LogLineFormatter.UserProfilePath` replaces a `X:\Users\<name>\...` path, the name up to four words and with apostrophes, before the quotes and the bare paths run. `CrashReviewFixTests` has five new cases (a space, three words, an apostrophe, a quoted apostrophe, forward slashes and lower case); the old cases are unchanged; mutation-checked. Limit: a name with a space and no separator after it (the path ends there) still leaves its second word.
  - (d) `dino-force-end.ps1`: `Restore-OneCopy` in a `finally` ends extra copies and starts one when none runs; it never throws, so it neither hides the original error nor turns a failure into a pass.
  - (e) `LogUserTextTests`: the guard now matches `RollingFileSystemLog.ToCurrent()`, `new RollingFileSystemLog(` and `CrashLog.Writer` on code lines; the files that rightly do so are `AndroidSystemLog.cs`, `IosSystemLog.cs` and `CrashLog.cs`. Mutation-checked with a temporary file that builds a writer.
  - (f) `Find-LikeCards` is kept, with a comment: `Find-UiaExact` returns one element and no tree order, and the order of the title against the cards is the test. (g) `Test-WaitMet` polls again on `ElementNotAvailableException` and `COMException` only (`Test-TransientUiaError`, through the PowerShell wrappers), and leaves the last such error in `$script:LastWaitError`; other errors and a dead app still throw. (h) `Wait-GridCards` reports the last count the wait itself read, and the last read error. (i) `Open-RoundBookFromAllBooks` waits until the open page's title is the chosen book and fails naming both titles. (j) the round loop's rethrown text carries the failed round's seconds.
  - (k) `.claude/test-map.json`: a `testbooks/*.dino` line runs the groups the folder ran before plus `tools-selftests-phonerun-pwsh`; checked with `test-map.mjs pick --files` (the old groups still picked, the new one added) and `check`; a matching row in `READERS` of `.github/scripts/test-map-selftests.test.mjs` (a file outside Touches, claimed free and posted as CLOUD TOUCHES). `tools-selftests.yml` needed no edit: `src/**` starts it and its `scope` job reads the test map.
  - (l) `memory-read.ps1`: `Set-PackLanguage` sends the existing `set-language lang=fa` hook after skip-first-run and names the stored language in its error. (m) and (n): header comments corrected.

  **Checked, part H (2026-12-27, commit 1dfae16c4):**
  - Tests: `test-map.mjs run` passed on every group the change picks (15 on GitHub or already passed on the same files, `scripts-node-owner` on the PC; the phone-run self-tests `tools-selftests-phonerun-pwsh` included).
  - VM, Windows Release test package: `dino-force-end` passed in 20 s (shelf back 4 s after the forced end, second copy closed, app running again at the end). Only the passing path ran: the clean-up after a failed step was not provoked.
  - S21, debug build: `memory-read` measured in 373 s over ten reads. Total PSS was 540.8 MB at start, 582.3 after book 1, 621.6 after book 10, peak 654.4. The new `set-language` step did not fail. The phone's stored language before the run was not printed, so the start from English is not shown.
  - VM `dino-store`: FAIL in round 1 of 10 before any preview opened: "no book in All books has both a free preview and cards in its "If you like this one" row (tried: 'The Gingerbread Man' had no free preview button; 'The Tortoise and the Hare' had no free preview button)". The failure text carried the round's seconds (14.9 s), so (j) is seen working, and the grid wait passed. Not caused by part H: the same failure is recorded for Slice 698 part B and Slice 739 part A on branches without this change, and part H did not edit the search that failed. Likely cause: the VM's shop lists four books, two already on the shelf after `dino-onboarding` and the other two Free, and the preview button shows only for a paid book that is not on the shelf. Evidence: `reviews/s750h-dino-store/`. The repair belongs to part R, S1.

### Not yet verified, part H

- VM `dino-store`: the opened-book check in the All books rounds (i), the polling after a one-off UI Automation error (g) and the grid message (h) in a real failure; waits for the shop-books repair in part R, S1.
- VM `dino-force-end`: the clean-up after a failed step.
- S21 `memory-read` on a phone whose stored language is English.
- (a): a Store install of a newer package, to see whether the next start sends a false `unclean_exit`.

**Review, part H:** `reviews/s750h-high.md` (high, no important finding, so no second review).

- review read: D:/ReadTheStupidText-worktrees/reviews/s750h-high.md findings 5/5 "The new check only adds value when a wrong title is read"

Small findings, not fixed:

- Skipped #1 (`reviews/s750h-high.md`): "The new check only adds value when a wrong title is read" - `tools/desktop-vm/checks/dino-store.ps1:541`: `Get-BookTitle` throws its own "shows no title" error first, so the wrong-book message appears only when a wrong title is read. Reason: both errors fail the check with a clear cause.
- Skipped #2 (`reviews/s750h-high.md`): "which is a comment line, not the reader" - `.claude/test-map.json` and the `READERS` row cite `tools/phone/test-run-checks.ps1:688`, a comment; the reader is lines 690 to 692. Reason: a line number in a comment, no effect on what runs.
- Skipped #3 (`reviews/s750h-high.md`): "The widened guard matches fixed substrings only" - `tests/Shared/Shared.Tests/Crashes/LogUserTextTests.cs:126`: the guard matches fixed text only. Reason: covers every way the code builds a writer today.
- Skipped #4 (`reviews/s750h-high.md`): "but a ticked box reads as finished" - H1 is ticked while (a) is unconfirmed. Reason: no code can settle it; it is under Not yet verified.
- Skipped #5 (`reviews/s750h-high.md`): "A user name with a space in another form still leaks its later words" - `src/Shared/Sirous.Reading.Application/Crashes/LogLineFormatter.cs`: `UserProfilePath` covers `X:\Users\` only. Reason: Windows profiles in another folder are rare, and the older path rules still run on them.

**I. Purchases and recording**
**Touches, part I:** `src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Purchases/SwitchablePurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BuyAnswers.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/OpenPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (over 20 lines), `src/Dino/DinoReader.App/RecordViews.cs` (under 20 lines), `src/Dino/DinoReader.Core/RecordSaveRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/RecordSplitWalk.cs` (10 lines), `.maestro/dino/record-title-and-ending.yaml` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `tests/Dino/DinoReader.Tests/BuyAnswersTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OpenPurchasesTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/RecordSaveRulesTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/RecordSplitTests.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (10 lines), `src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs` (15 lines), `tests/Dino/DinoReader.Tests/RecordTitleEndingTests.cs` (10 lines), `src/Dino/DinoReader.App/ReadingSession.cs` (1 line)
**Waits for:** none

- [x] **I1.** Slice 721 (purchases):
  - src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs:276 iOS Ask to Buy, with the app killed while the sheet is open, reads as `abandoned`, not `pending`; very narrow (reviews/s721a-high.md #6) (no change: the pending mark is only in memory (`_pending` in `IosPurchases.OutcomeOf`) and is set from Apple's answer; after a kill the next start reads Apple's list and Ask to Buy's approval arrives through the transaction listener, so a pending sheet that never got an answer is counted by the store read, not lost; a persisted mark would need new state written on every Buy for a case that needs a kill while the Ask to Buy sheet is open)
  - src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs:185 an iOS failure or cancel that arrives after the wait was cancelled loses its code and reads as `abandoned`; not reachable today (reviews/s721a-high.md #7) (no change: every caller of `BookPurchases.BuyAsync` passes `CancellationToken.None` (StorePage.xaml.cs two calls, DinoTestCommands.Purchases.cs), so `request.WaitAsync(cancel)` in `IosPurchases.BuyAsync` never cancels; nothing to fix until a caller passes a real token)
  - src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs:71 `BuyAsync` is far over the 30-line method rule; a code-shape point (reviews/s721a-high.md #10) (done: split into `NoStoreAnswer`, `AskProductAsync`, `NoProductToBuy`, `SheetParams`, `SheetDidNotOpen`, `WaitForAnswerAsync`; same order: connect, activity check, buy-time ask, `_plans` read once, `PlaySheet` before the sheet, `Buys.Next`, builder, launch, `Abandon` on refusal; built by GitHub's Android job 2026-12-27, see *Checked, part I*)
  - src/Dino/DinoReader.App/Purchases/SwitchablePurchases.cs:31 missing space before `=>` (reviews/s721a-high.md #11) (done)
  - src/Dino/DinoReader.App/Purchases/BuyAnswers.cs:36 a second `Next` drops the waiting attempt, whose `Answer` then never completes; no reachable path was found (reviews/s721a-check.md #3) (done: `Next` now gives the waiting attempt up like `GiveUp` (unanswered, kept for its late answer); test `A_second_buy_ends_the_waiting_one_as_unanswered_and_keeps_its_late_answer`)
  - src/Dino/DinoReader.App/Purchases/OpenPurchases.cs:163 an older try left to a newer one is settled only by the next store read, with a larger seconds value (reviews/s721a-check2.md #1) (done: `OpenPurchases.SettleRead` gives the older try its verdict again in the same read once the newer one is settled (single lock, `Settle` still counts once), test `One_read_settles_the_older_try_left_to_the_newer_one_in_the_same_read`; `BookPurchases.SettleOpenPurchases` now calls it instead of its own loop, and the `=> Current.CodeRedemptions` space slip is fixed)
- [x] **I2.** Slice 735 (a recording survives a failed save; built in batch 1 of branch feat/s750i; built by GitHub for Android and Windows, not for iOS, and checked 2026-12-27, see *Checked, part I* and *Not yet verified, part I*):
  - `RecordPage.cs`: with an unsaved take on a page that is not visible, only `shown` is counted, no outcome. (done: `ResolveUnsavedAsync` counts `left_unsaved` when the page is not visible; the file stays)
  - `RecordPage.cs`: "Record again" over an unsaved take drops it with no `left_unsaved` count. (done: `KeepTakeAsync` counts `left_unsaved` for the take it replaces)
  - `RecordSaveRulesTests.cs`: the "Keep the old one" test covers only the slot's Drop, not the page's count and file delete. (done: the decision is `RecordSaveRules.KeepOld` in Core, returning the take to delete and whether it had not saved; tests in `RecordSaveRulesTests.cs`)
  - `RecordPage.cs`: Undo of "Use Dino's voice" drops a held new take on another line and leaves its temp file (older than this slice; needs record, stop and Undo within 4 seconds). (done: `RestoreClipAsync` commits the held take first (`CommitTakeAsync`); one that does not save stays, told, and Undo waits)
  - `RecordPage.cs`: the edge swipe can turn on again if the page redraws while a save is in flight. The other redesign-review notes are in `s735-check-redesign.md`. (done: `_saving` count in `SaveTrackedAsync` and `EdgeSwipeAllowed(..., saving)`; test in `RecordSaveRulesTests.cs`)
  - `RecordSplitTests.cs`: the source check of the saving rule would still pass if the condition were inverted. (done: a behaviour check on the real overlap plus a source check that the unnegated condition guards `SaveFirstTakeAsync`)
  - `RecordPage.cs`: during a save from Next or Finish the recorder state stays idle and the wait overlay only shows after 500 ms, so Skip and Record again stay live for that time (`SkipAsync` and `StartRecordingAsync` do not look at `_busy`). Read in the code, not run. (done: both return at once while `_busy.IsBusy`; the page's own calls during a save (`GoToAsync`, the dialogs) are not those two methods)
  - `RecordPage.cs`: when a first take does not save, the dialog opens while the state is still `Stopping`, so the recording layout is what shows behind it. Read in the code, not run. (done: the state is set to Idle and the page drawn before any dialog)
  - Redesign notes: a part card covered only by an older sentence clip shows Recorded but recording it again saves at once (no change: by design, Slice 395: an older sentence clip and a part clip never replace each other, so `OldClipsOf` has no old take to hold it over); a failed take replaced by a held one gets no outcome (done: the `left_unsaved` count in `KeepTakeAsync`); `OldTakeButtonsShown` only called by its test (done: both cards use it); the comment that said the edge swipe is off only while recording (done: corrected in `ShowHeaderButtons`).
- [x] **I3.** Slice 486 (families record the title and the ending; built by GitHub for Android and Windows, not for iOS, and checked 2026-12-27, see *Checked, part I*):
  - Small 4 (`reviews/486-high.md`): title said again when a recorded page 1 fails while paused and the user taps Play. Needs a corrupt recording plus a pause in the same instant. (done: `ApplyRecordingFailed` keeps `_titleSaidAt` when the failure comes while paused, and `ContinueAtAsync` asks `TakeOpeningSaid`, so Play starts with the page; source check in `RecordSplitTests.cs` (it is in the scanner group); `ReadingSession.cs` added to the Touches line, 1 line)
  - Small 5 (`reviews/486-high.md`): dropped spaces (`inPage =StoryRecordings`, `UseDinoInk=`, the shot-195 row of `screenshot-frames.json`). Formatting only. (done, also the `ios-back-cover-en` row; `RecordSplitWalk.cs` in its own commit with a `reader-schema-ok` line)
  - Small 6 (`reviews/486-high.md`): a book update that rewords a translated title keeps family clips that say the old name. (no change: `StarterUpdate` moves the title and ending clips on purpose, "a refresh keeps its title" (StarterUpdate.cs, the `k.Line is not null` move); checked 2026-12-27 in the content store's history since 2026-12-18, 19 books: two titles were reworded, both on 2026-12-21 (`ali-cogia` in Turkish, `x-marks-the-treasure` in Farsi), and two Farsi ones only got vowel marks; a family that recorded an old wording keeps hearing its own clip and can press Record again)
  - Small 7 (`reviews/486-high.md`): `HasFamilyLine` now restarts a voiced read when the screen text arrives, which can say the title again. Reach unconfirmed. (no change: `ReplanVoicedRead` runs only when the screen-text flag flips during a voiced read, and only restarts at the sentence being heard; the title repeats only when that sentence is the first one of a read from the start with a family title, and the session does not keep whether the title is still playing, so a restart without it could cut it; a one-off repeat of a short title is the milder outcome)
  - Small 8 (`reviews/486-high.md`): a book fully recorded before this slice (or one whose ending was passed with Skip) gets the new step only by walking "Record again" through every line. The slice does not say how such a book adds them. (no change: a note, not a fault: such a book gets the title and ending steps by walking Record again from the book's Record screen, which is how every recorded line is changed)
  - `reviews/486-check.md` #1: "the iOS edge swipe leaves the title or ending step" (done: `RecordPage.OnDisappearing` counts `LineBack` when `_left` is false, after the early return for a page shown on top; Back and Done set `_left` in `FinishUpCoreAsync` before the pop, so one leave counts once; `RecordTitleEndingTests.cs` places 2 to 3)
  - `reviews/486-check-2.md` #2: "caption has no key hint, though R still triggers it" (done: Windows caption is `<Record again> · R`, the ending every `Record_RecordKey` has)
  - `reviews/486-check-2.md` #3: "Japanese and Chinese lines may sit tighter than the board on Android and iOS" (not measured on a device) (not built: needs a device, under Not yet verified)
  - `reviews/486-check-2.md` #4: "the recorded row is 352 units wide" (reach unconfirmed) (no change: 140 + 2 x 84 + 2 x 22 = 352 against a 320-wide screen; the row gets no width input, so a fit needs a layout change that can only be judged on a narrow screen; under Not yet verified)
  - `reviews/486-check-3.md` #1: "the flow header says a recorded step has no Play; true only once saved" (done: header says saved, and that a held or unsaved take still has Play)

  **Checked, part I (2026-12-27, commit 17e077258):**
  - GitHub: every picked test group passed (14 of 14; none ran on the PC). The Android build and the Windows builds (x64 and ARM64) passed. The iOS build job was skipped on the pull request, so iOS has not been compiled for this change before the merge.
  - Android emulator, debug build 594920508520: `record-save-fails`, `record-title-and-ending`, `record-per-character`, `store-locked-shelf-buy`, `store-purchase-finishing` and `store-ownership-silent` all PASS.
  - Windows VM `dino-record`: PASS; key R ended in "Microphone is off", so no recording was made there.
  - Windows VM `dino-store`: FAIL in round 1 of 10: "no book in All books has both a free preview and cards in its "If you like this one" row". It is the failure recorded by Slice 698 part B and by part H here, its repair is listed under S1; part I did not cause it. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s750i-dino-store-20261227/`.

  *Review, part I:* `D:/ReadTheStupidText-worktrees/reviews/s750i-high.md` (at 2ab38a248: 0 important, 8 small) and `D:/ReadTheStupidText-worktrees/reviews/s750i-medium.md` (at 17e077258: 0 important, 4 small). High #1 (`SettleRead` had no caller) and #2 (formatting) were fixed in the second cloud run; the other ten are under *Small review findings (not fixed)*.

  Rules to lift: none

### Not yet verified, part I

- Android and iOS, Store: buy a book, press Buy again while the first sheet is up; expected: the first call ends as unanswered and its late answer still settles it (`BuyAnswers.Next`); Play's `BuyAsync` behaves as before after the split. The emulator flows use the pretend store, so the real Play sheet and Apple's stay unseen.
- Done, read 2026-12-27: the iOS compile check passed with this change in it (`dinoreader-ios` run 52131306710 on 246da233a, unsigned simulator build; nothing was run on an iPhone).
- Record screen, Windows: the title step once saved shows "Record again · R" in the caption and R records again.
- Record screen, phone 320 wide (iPhone SE size): a saved title step; expected: the row fits or at least the buttons stay tappable (352 units wide today).
- Record screen, Japanese or Chinese app language: title and ending lines sit as loosely as the board (486-check-2 #3).
- Record screen: first take over a line with no clip, `record-state clips=fail-next-save`; expected: the dialog shows the idle layout (Record, not Stop) behind it; Record again afterwards counts `left_unsaved`. `record-save-fails` passed for the told-and-Try-again path; the idle layout behind the dialog and the `left_unsaved` count after Record again were not looked at.
- Record screen, a line with an old clip: record, stop, Use Dino's voice on another line within 4 seconds, Undo; expected: the held take is saved, no `new-*` file stays in the cache.
- iOS: during Next with a failing save, the edge swipe stays off.
- iOS, Record screen on the title or ending step: swipe in from the left edge to leave; expected: one `record_line` `back` count, none for Back or Done pressed, none when a dialog or page is shown over the screen.
- Reading page, a book whose page 1 has a corrupt family recording and a title: start the read, pause while the title plays, let the recording fail, tap Play; expected: the page is read and the title is not said a second time.

**J. Usage counts and first-run language names**
**Touches, part J:** `src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs` (under 20 lines), `src/Dino/DinoReader.App/GrownUpMode.cs` (under 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UiUsageTests.cs` (over 20 lines), `tools/dino/dino-usage-report.ps1` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (under 20 lines), `src/Dino/DinoReader.App/SonosLinkPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Playlists/PlaylistsTab.cs` (under 20 lines), `src/Dino/DinoReader.App/MusicSettingsPage.cs` (under 20 lines), `src/Dino/DinoReader.App/RateReminder/RateCardLifecycle.cs` (under 20 lines), `src/Dino/DinoReader.Core/MusicPlaylist.cs` (under 20 lines), `src/Dino/DinoReader.Core/SubscriptionCard.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingLayoutTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/SettingsSonosPlaylistCountsTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/DinoPlusPageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/MusicPlaylistTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/RateReminder/RateCardLifecycleTests.cs` (under 20 lines), `docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md` (under 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines), `src/Dino/DinoReader.Core/UiScreenTracker.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UiScreenTrackerUsageTests.cs` (over 20 lines), `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingShapeTests.cs` (under 20 lines), `.maestro/dino/onboarding-landscape.yaml` (under 20 lines), `docs/analytics/events.md` (under 20 lines)
**Waits for:** none

- [x] **J1.** Slice 724 (counts of screens and presses):
  - src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs:72 Android Back (and Esc at :93) count `tap rate_popup:not_now` even when the press is ignored (card closing, or held by the Store dialog) (reviews/s724b-medium.md #1)
    - Built (cloud batch s750j-b1): the scrim, Back, Esc and the buttons go through `CountedPressAsync`, which counts only when `RateCardLifecycle.Accepts(choice)` says the card takes the press (not while it closes, not a Rate tap held by the Store dialog); tests `RateCardLifecycleTests`.
  - tests/Dino/DinoReader.Tests/UiUsageTests.cs:293 one test greps the source of `RatePopupPage.cs` instead of pressing (reviews/s724b-medium.md #2)
    - Built: the grep test is replaced by `RateCardLifecycleTests` (presses `Accepts`/`Press`); one source check stays for the page wiring, because `RatePopupPage` is MAUI code that `DinoReader.Tests` (plain net11.0) cannot build.
  - docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md B1-B3 are ticked while the device check is open (reviews/s724b-medium.md #3)
    - Built: a *Not yet verified (B1-B3)* line sits under B3 in the 724 file; the ticks stay for built work.
  - src/Dino/DinoReader.App/GrownUpMode.cs:107 `SetPreviewOnTop` still reads `UiScreen.Current`, not `UiScreen.ForLock` (reviews/s724b-check.md #1)
    - Built: `SetPreviewOnTop` reads `UiScreen.ForLock`.
  - src/Dino/DinoReader.App/UiUsage.cs:75 closing the rate popup counts `screen <beneath>:shown` once more (reviews/s724b-high.md #2)
    - Built: `UiScreen.ModalClosed` counts the screen beneath as shown again only when `UiScreens.CountsRestoreAfter(closed screen)` (false after the rate popup and the new-books pop-up); test `Closing_a_name_only_pop_up_does_not_count...`.
  - tests/Dino/DinoReader.Tests/UiUsageTests.cs:285 nothing guards the app's `ForLock` reads by a test (reviews/s724b-high.md #4)
    - Built: test `The_grown_up_lock_reads_the_screen_beneath...` scans every app file and fails on a `UiScreen.Current` read outside `UsageCounter.cs` and `UiUsage.cs` (source scan: MAUI code).
  - src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:41 a first press on the preselected yearly plan counts, repeat presses on the chosen plan do not (reviews/s724c-high.md #1)
    - Built: the count asks `DinoPlusPage.ChangesPlan(PlusState().Selected, plan)`, so the preselected yearly plan's first press and repeat presses are not counted; test `ThePreselectedYearlyPlan_IsNotChangedByPressingIt...`.
  - tests/Dino/DinoReader.Tests/UiUsageTests.cs:318 the new tests read the handler source instead of pressing (reviews/s724c-high.md #2)
    - Left as source reading with evidence: the store handlers are MAUI page code that cannot build in `DinoReader.Tests`; the decision itself is now `DinoPlusPage.ChangesPlan`, run by a test.
  - src/Dino/DinoReader.App/StorePage.xaml.cs:758 a stray blank line (reviews/s724c-high.md #3)
    - Built: the stray blank line before `ManageSubscriptionAsync` is gone.
  - docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md C1-C3 are ticked while the device check is open (reviews/s724c-high.md #5)
    - Built: a *Not yet verified (C1-C3)* line sits under C4 in the 724 file.
  - tests/Dino/DinoReader.Tests/UiUsageTests.cs:376 the part A press and origin tests only grep source text (reviews/s724a-high.md #2)
    - Built where it can run: `Clearing_the_group_clears_the_held_origin...` runs `StoreOriginHold`; the page wiring stays a source check (MAUI page).
  - src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:44 `ClearJustArrived` returns early when `_justArrivedIds` is empty, so a hold can stay set (reviews/s724a-high.md #3)
    - Built: `ClearJustArrived` clears the origin hold before the empty-group return; test reads the order and runs the hold.
  - docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md:12 the Analytics line and A1/A3 still list `screen new_books` (reviews/s724a-high.md #4)
    - Built: the 724 file's Analytics line and A1/A3 now say no `screen new_books` row is sent.
  - tools/dino/dino-usage-report.ps1:92,137 still query the removed `voice_changed` and `voice_pack_download`, so they return only old rows (part D's D5 finding, left by part E: outside its Touches)
    - Built: `voice_changed` (now at :118) is labelled "old app versions only" like `voice_pack_download` (:163, already labelled); the worker no longer takes either name, so both return old rows only and are kept for them.
  - (part D) `SonosLinkPage.xaml.cs:72`: the Connect tap is counted before the already-linked / no-code guard, so a press that does nothing still counts.
    - Built: the Connect press is counted after the already-linked / no-code guard; an ignored press only touches the lock (`NoteGrownUp`).
  - (part D) `PlaylistsTab.cs:312`: the reorder tap is sent before the drop decides whether the card moves, and `_dragging` can stay set after a drag that ended outside any card.
    - Built: `tap playlists:reorder` is counted in `DropOnAsync` after the drop is known to move a card; `DropCompleted` forgets a drag that ended outside any card (after 1 s, because Drop and DropCompleted can come in either order).
  - (part D) `MusicSettingsPage.cs:803`: a tick already in the asked state can still send `music_track`.
    - Built: `MusicPlaylist.TryChangeOn` is true only when the tick really moved, and `music_track` is sent only then; test in `MusicPlaylistTests`.
  - (part D) `SettingsSonosPlaylistCountsTests.cs` checks the source text, not that a press sends an event.
    - Built where code can run: the music and plan decisions are run by tests; the Sonos and playlist page wiring stays a source check (MAUI pages), now reading the order of guard and count.
    - Built (cloud batch s750j-b3-2): the screen beneath a name-only popup is not counted again when it shows after the popup closes: `UiScreenTracker.Show` pops the entry and returns false when the current screen is a `LockReadsBeneath` popup and the screen shown equals the one beneath it, whichever of `ModalClosed` or Appearing runs first (found by the emulator run of rate-reminder-card: seq=17 `corner_books:shown`); tests `UiScreenTrackerUsageTests`. No new event.
- [x] **J2.** Slice 725 (first-run language names):
  - src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:276 `FitName`: sideways in 3 columns "Nederlands", "Українська" and "Português" are drawn at roughly 55-70% of the other names although there is spare room; cause not established; small (S21 check 2026-12-25, board card bug-language-names-shrunk-sideways)
    - Cause search (cloud batch s750j-b1; a first guess, the real cause is given further down): the size rule itself is sound and tested (`OnboardingLayout.FittedNameSize`, linear, floors to 0.25; `OnboardingLayoutTests` lines 147-182), and `FitName` restarts from `tile.Name` on every call, so a one-off narrow `Root.Width` is corrected by the next `SizeChanged`. What can make 55-70% from a name that needs only a little less: the loop in `FitName` (`OnboardingSteps.Languages.cs:284`) runs `FitPasses` = 3 passes and each pass scales the *current* size by `room / measured width`; if `cell.Name.Measure(...)` returns the width measured at the previous size (a cached or not-yet-invalidated measure after `FontSize` is set), the second and third pass shrink again by the same ratio, compounding (e.g. 0.85 x 0.85 x 0.85 = 61%). This fits only the longest names ("Nederlands", "Українська", "Português") being hit, and it cannot be proved on Linux (MAUI measure).
    - Built (cloud batch s750j-b3): `FitName` now measures once at the base size `tile.Name`, sets the size once with `OnboardingLayout.FittedNameSize`, and takes one check measure; the new pure `OnboardingLayout.CheckedNameSize` shrinks again only when the checked width is still over the room and really fell against the first width (a width that did not fall is stale: the size stays). The old 3-pass compounding loop and `FitPasses` are gone. Tests in `OnboardingLayoutTests` (stale measure gives no second shrink, a width that fell and fits, a long name that needs the second step, not measured). A Debug-only line `[LanguageFit] code= length= base= first= check= room= final=` (`TestHookLog`) is written per fit so the PC can read it on the phone. No analytics event. Not built here: the MAUI head (`OnboardingSteps.Languages.cs`).
    - S21 run 2026-12-28 13:35 (`[LanguageFit]` lines): the one-measure fit is right, but the room was not: sideways in 3 columns the last fit of every name read a tile of 111.8 dp (room 48.8; another rotation 107.8) while the tile was drawn 126 dp (room 63), and no later fit came, so "Nederlands" stayed at 9 instead of about 11.75. The width read at a fit can be one that a later layout pass replaces (`FitName` reads `Root.Width` when its queued call runs; `Place` reads the width of the shape before it).
    - Built (fix after the S21 run): after the layout has been quiet for 150 ms the head checks every name against the width its tile has settled at (`ScheduleSettle`/`SettleFits` in `OnboardingSteps.Languages.cs`, started by each tile's and the grid's `SizeChanged` and by `Place`), and fits again only when `OnboardingLayout.NeedsRefit` says the room changed by 0.5 dp or more; at most `LanguageSettlePasses` (6) passes, and a new layout event restarts the check. The `[LanguageFit]` line now also has `width`, `labelWidth`, `flag`, `padding`, `gap`, `picked` and `ticked`. Tests in `OnboardingLayoutTests` (`NeedsRefit`). The MAUI head is not run on Linux: the S21 read of the lines is the check.
    - S21 recheck 2026-12-28 13:59 (arm64 build key 64a720cf4199, `onboarding-landscape`, files `reviews/s750j-j2-r2/`): FAIL again. The last fit before the sideways screenshot still read `width=111.8 labelWidth=49.7 room=48.8` (nl final=9, pt 10.5, uk 9.25; Deutsch 13.25 too), while the tile is drawn about 330 px = 126 dp wide; the settle pass with `width=156 room=89 final=16` came only at 13:59:35, back in portrait. So no `SizeChanged` (and no settle) reports the drawn width while sideways: `Root.Width` itself says 111.8.
    - Correction (2026-12-28): the 126 dp was a density mistake. The S21 has 3.0 pixels per dp, so the 330 px tile is 110 dp, which is the 111.8 the fit read: the width was right all along, and both checks above were judged by the wrong number. The settle code of the fix after the S21 run (`ScheduleSettle`, `SettleFits`, `NeedsRefit` and their tests) solved a problem that never existed and is removed. The one-measure fit, `CheckedNameSize` and the `[LanguageFit]` line stay.
    - The real cause: the S21's page is 725 dp wide sideways after the insets, which leaves a 351 dp list; three columns make tiles of 112 dp, too narrow for the long names. Board OL1 drew three columns in an 852 dp window, tiles of 154 dp.
    - third review: redesign of the sideways language names (J2), replaces `reviews/s750j-b4-j2fix-medium.md`
    - Built (redesign, 2026-12-28): a phone held sideways takes OL1's tile on both language steps (flag 24, name 15, side padding 10, gap 8), and has three columns only where each tile is at least 140 dp wide (`OnboardingLayout.SidewaysThreeColumnTile`; a page of 810 dp or more), else two. The S21 gets two of about 172 dp, every name at the full 15, ticked too; OL1's own window keeps three. The list's width travels in the shape (`OnboardingLayout.WithLanguageRoom`, `StepPane`), asked for by the two language steps only, so the listen, voice and notify pages never re-place for it; it comes from `OnboardingShell.RightWidth`, the one source of the pane's paddings, once the shell has its sideways width. `onboarding-landscape` no longer expects a column count sideways (2 on the S21, 3 on the RTST_Test emulator). No analytics event: a layout change of an existing screen.
    - Passed on devices 2026-12-28 (`onboarding-landscape`, files `reviews/s750j-j2-r3/`):
      - S21 (R3CR30FQT0V, APK key 1aaae03c70bf), PASS 52.4 s: sideways the language page logs `[Landscape] firstrun split=True columns=2`, and all 22 names on both language steps end at `base=15 final=15 width=171.7`, the ticked one too; upright two columns, 16/16, width 156.
      - RTST_Test emulator (APK key d9bce4b5eb3f), PASS 88.9 s: sideways three columns, 15/15 at width 158.6; upright two columns, 16/16 at 181.7. The harness then exited 1 only because disk D: was full when it saved its logcat; the log was read from the emulator's buffer.
      - Correction to the expectation: only the first language page writes the `[Landscape] firstrun` line. The story-languages step logs `[Redesign] onboarding page=languages shape=split`, and its column count was read from the pictures and the widths.
      - On step 2 sideways the names below the fold were checked from the log, not from a picture.

### Not yet verified, part J

- J1 verified 2026-12-28 on emulator-5554 (APK key fb2967ef709a, `rate-reminder-card` PASS 68.7 s, `reviews/s750j-j1/dino-rate-reminder-card.log`): `corner_books:shown` seq=14, `rate_popup:shown` 15, `rate_popup:not_now` 16 once, then seq=17 is the `tab_settings` tap; no second `corner_books:shown` after the popup closes.
- Not reached by tonight's emulator runs (music-settings and sonos-link-screen PASS, new-books-banner cut by the budget; logs `.emulator/logcat-i1/`): an unchanged music tick sends no `music_track`; a Sonos Connect press that does nothing sends no tap; after leaving the store's just-arrived group, later store taps carry no new-books origin; the Dino Plus preselected yearly-plan press; the playlist reorder moved / not-moved cases; the rate popup's Back, Esc and card-closing presses.
- Process note: the cloud worker wrote `[ci skip]` in three branch commit messages (83ce457, 86ffeb1, 0114129) against its brief; the head commit has none, so the PR checks run.
- J2 verified 2026-12-28 on the S21 and the RTST_Test emulator (`onboarding-landscape`, `reviews/s750j-j2-r3/`; the numbers are under J2 above).
- [cloud] J2 on iOS: the iOS build was not run on this PC (no Mac), so its compile is left to GitHub's checks; the sideways language names were not looked at on any iPhone or iPhone simulator.

**K. GitHub check scripts and the test list**
**Touches, part K:** `.github/scripts/changed-since-pass.mjs` (under 20 lines), `.github/scripts/changed-since-pass.test.mjs` (under 20 lines), `.github/scripts/pr-gate.mjs` (under 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `tests/Dino/DinoReader.Tests/WindowsOnlyTestsGuardTests.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `docs/plan/slices/734-checks-run-only-when-affected.md` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `.github/workflows/dinoreader.yml` (under 20 lines)
**Waits for:** none

- [x] **K1.** Slice 742 and Slice 734 (check scripts):
  - .github/scripts/changed-since-pass.mjs:80 `speaksAgainst` sees only the latest attempt of a run; `verify` walks every attempt (reviews/742-high.md #2)
    - Closed: with `--guard-lists` the jobs are fetched with `filter=all` and `speaksAgainst` walks the attempts newest first like `runVerdict`; the pass itself is read from the newest attempt of each job (`latestAttempts`); tests added, two fail on the old code.
  - .github/scripts/changed-since-pass.mjs:82 a skipped matrix leg is not mapped to its plain job name (no caller asks for a leg) (reviews/742-high.md #3)
    - Closed: `speaksAgainst` also looks at the plain job name of a skipped matrix leg; test added.
  - `.github/scripts/changed-since-pass.test.mjs:134` no end-to-end test of the skip decision (the success path of `filesSincePass` and the `build=` output) (reviews/s734b-high.md #2)
    - Closed: the part C tests (`apiFor`, `passRun`) already cover the success path of `filesSincePass`; new end-to-end test runs the real script with a fake API over HTTP and a real git repository: a notes-only push gives `build=false`, an app edit `build=true`, with the output file and the summary.
  - `.github/scripts/changed-since-pass.mjs:174` a merge of `main` alone never re-checks the merged result (accepted, Decision 2) (reviews/s734b-high.md #3)
    - Closed with a sentence, no change: a merge of `main` alone adds no own file of the pull request, and Slice 734 Decision 2 accepted that it is not re-checked.
  - `.github/scripts/pr-gate.mjs:39` a draft iPhone run now ends `success`, so it can supersede an older cancelled run on the same commit (reviews/s734b-check3.md #1)
    - Closed with a sentence, no change: it needs ready, draft, closed, reopened in that order; a draft cannot merge and marking ready starts a new run, so no real path reaches main unbuilt.
  - `.github/scripts/changed-since-pass.mjs:118` `readPullRequestPaths` takes the first 4-space `paths:` line under any trigger (reviews/s734b-check4.md #1)
    - Closed: `readPullRequestPaths` reads only inside the `pull_request:` trigger; tests hold a push block above and below it.
  - `.github/scripts/changed-since-pass.test.mjs:170` the real-workflow test counts items by the reader's own rule, so a badly indented line would still pass (reviews/s734b-check4.md #2)
    - Closed: the real-workflow test now counts every list dash apart from the reader (regular expressions, any indent) and demands 6 spaces and single quotes; undoing the reader change fails the new push-block test.
  - `.github/scripts/ship-targets.mjs:532` `releaseWorkflows` counts a release file by its own rule, apart from `shipTargets` (harmless: ignored files are filtered first) (reviews/s734a-high.md #1)
    - Closed with a sentence, no change: `releaseWorkflows` counts `dinorelease` through `touchedGroups`, the same table `shipTargets` reads; ignored files are filtered first, so the two rules cannot differ today.
  - `.claude/test-map.json:161` `site-checks.yml` lists `alexa/skill-package/**` and `tests/contracts/store/**`, which Worker tests read, but the test list never sends them to `worker-node`, so the PC run picks nothing for them (reviews/s734c-high.md #1)
    - Closed: lines `alexa/skill-package/**` and `tests/contracts/store/**` add `worker-node` and keep the Dino suites; test added.
  - `docs/plan/slices/734-checks-run-only-when-affected.md:139` C3 is ticked on unit tests only; the live pushes are under *Not yet verified* (reviews/s734c-high.md #2)
    - Closed: the C3 line now says done in code and unit tests only, no live run seen, the live pushes still open under Not yet verified.
- [x] **K2.** Slice 726 (tests chosen by file paths):
  - .github/scripts/test-map-selftests.test.mjs:114 the loop at the end of the A3 test cannot fail; the assertions above it do the real check (reviews/s726a-high.md #1)
    - Closed: the loop is dropped (it could not fail); the assertions above it do the check.
  - .claude/test-map.json:206 a change to the test list alone runs no test, so neither guard of the list runs; pre-existing (reviews/s726b-high.md #2)
    - Closed: already fixed by earlier work, the line `.claude/test-map.json` (run `tools-selftests-root-pwsh`, `scripts-node`) picks the groups that run both guards; a test now pins it.
  - .github/scripts/test-map-selftests.test.mjs:251 the reader guard only checks that each cited `file:line` is a non-blank line (reviews/s726b-high.md #3)
    - Closed: the guard now also checks that the cited line names the file (or is a shared or indirect reader, each with its reason); 11 drifted citations corrected (`run-flows.ps1:74,76,77,95`, `store-captions.ps1:28,51`, `test-budget.ps1:151`, `test-no-build.ps1:46`, `tools-selftests.yml:437`, `test-run-checks.ps1:304,691`); the guard fails on the old `store-captions.ps1:27` (checked once by undoing it).
  - .claude/test-map.json:286 flow files that Dino .NET tests read pick no `dino-tests`; pre-existing (reviews/s726b-high.md #5)
    - Closed: `.maestro/dino/ios-*.yaml`, `store-shot-*.yaml` and `needs-file/store-shot-*.yaml` already add `dino-other` (`PurchasesHookPlanTests`, `FullShelfPlanTests`); a line for `ios-subscription-flip.yaml` now also adds `dino-scanners` for `IosFlipBaselineGuardTests` (a second run: the review found `dino-other` already runs that class, listed under the small findings); test added. `.maestro/dino/notify-ask-unlock.yaml` was still missing, found by the second high review (`TourUsageAndRemovalTests` reads it): it now adds `dino-other`, the same path is in the `pull_request` paths of `dinoreader.yml`, and a test pins it (510034de1).
  - .github/workflows/tools-selftests.yml:91 `scope` never sees a renamed file's old name; pre-existing; if ClaudeSkills fixes finding 2, add `--no-renames` here (reviews/s726c-medium.md #3)
    - Closed: read `test-map.mjs`. A deleted name is safe: `pickBranch` (`test-map.mjs:195-200`) moves an unknown name the branch deleted from `unknown` to `deleted` (`deletedFiles`, :310), and both pick calls of `scope` pass `--base` (held by the Slice 726 C3 test). So `--no-renames` is added to both `git diff --name-only` calls of the scope job (`tools-selftests.yml:88,116`); its test string changed with it. Not built here: the live workflow.
  - tests/Dino/DinoReader.Tests/WindowsOnlyTestsGuardTests.cs:27 the guard matches file names, not classes, and knows only three markers (reviews/s726d-high.md #3)
    - Closed with a sentence, no change: matching by class or adding `IsLinux()`, `IsOSPlatform` and `Skip =` as markers would flag files the job of `dinoreader.yml` does not name today, and naming them is a workflow change outside part K's Touches; the three markers stay right for every file today (the guard passes).
  - .claude/test-map.json:198 a change to `dinoreader.yml` alone does not pick the guard that reads it (reviews/s726d-high.md #4)
    - Closed: already fixed by earlier work, `.claude/test-map.json` line `.github/workflows/dinoreader.yml` (add `dino-scanners`, which holds `WindowsOnlyTestsGuardTests`); a test now pins it (`test-map-selftests.test.mjs`, Slice 750 K1, K2 test).

**Checked, part K (2026-12-28, commit d72959f10):**
- GitHub was red at 84acb3172 on `selftests (powershell)` and `selftests (pwsh)`: two exact-list assertions in `tools/test-test-targets.ps1` did not know the new test-map lines (`dino-scanners` for `ios-subscription-flip.yaml`, `worker-node` for `alexa/skill-package`). On Windows only, the "--decide end to end" test in `.github/scripts/changed-since-pass.test.mjs` started node with `/D:/...` (URL pathname; now `fileURLToPath`). All fixed in d72959f10.
- After the fix `tools/test-test-targets.ps1` passes in pwsh and in Windows PowerShell 5.1.
- `test-map.mjs run` exit 0 on the PC (record `D:/ReadTheStupidText-worktrees/reviews/s750k-tests.json`): both pre-checks and `scripts-node-owner` passed on the PC. `test-map.mjs verify` at d72959f10: 5 of 5 groups covered; `dino-no-test-books`, `scripts-node`, `tools-selftests-root-pwsh` and `tools-selftests-scan-pwsh` passed on GitHub (the last two in run 52335336036).
- No device check: only scripts, the test list and a workflow changed.
- Analytics: none, nothing a user sees changed.
- Second review round, fix 510034de1; targeted runs on the PC: `test-map-selftests.test.mjs` 30/30, `ship-targets.test.mjs` 217/217, `tools/test-test-targets.ps1` passes. `test-map.mjs run` at 510034de1 exit 0: both pre-checks and `scripts-node-owner` passed on the PC; `dino-no-test-books`, `dino-scanners`, `scripts-node`, `tools-selftests-root-pwsh` and `tools-selftests-scan-pwsh` passed on GitHub.

Rules to lift: none

#### Small review findings (not fixed), part K

- .github/scripts/changed-since-pass.mjs:258 the jobs are fetched with `per_page=100` and no paging, so a run with more than 100 job records over all attempts could lose the newest attempt and be judged from an older one; unlikely at today's job counts, guard mode only (reviews/s750k-high.md #1; reviews/s750k-high2.md #6)
- .github/scripts/test-map-selftests.test.mjs:294 the glob branch of `citedLineRefersTo` accepts a cited file inside the glob's folder (or starting with its literal) whatever the line says, so the K2 guard cannot catch drift for glob paths (reviews/s750k-high.md #2; reviews/s750k-high2.md #4)
- .github/scripts/test-map-selftests.test.mjs:10 `trackedFiles`, `pathMatches`, `fileURLToPath` and `pickingLines` may be unused after the loop was dropped (not verified by the review); a search on 2026-12-28 found all four still used (reviews/s750k-high.md #3)
- .claude/test-map.json:86 the reason on the `ios-subscription-flip.yaml` line is false: `dino-other` already runs `IosFlipBaselineGuardTests` (`Ios*` filter), so the line only adds a second run in `dino-scanners`; the K2 Closed line and the assertion at `tools/test-test-targets.ps1:123` say the same (reviews/s750k-high2.md #2)
- .claude/test-map.json:180 an interaction-model change picks `worker-node` only, not `tools-node`, which also reads the models (`tools/dino/alexa-book-names.test.mjs:35`); predates this slice (reviews/s750k-high2.md #3)
- .github/scripts/test-map-selftests.test.mjs:298 a cited line that only names the parent folder (`phone`, `emulator`, `tool`) satisfies the reader guard (reviews/s750k-high2.md #5)
- .github/scripts/changed-since-pass.test.mjs:560 the end-to-end test leaves `out-<ms>.txt` and its `.summary` in the system temp folder on every run (reviews/s750k-high2.md #7)

third review: the merge gate cannot read the cloud high review (`reviews/s750k-high.md`, its findings carry `(small)`), so a second high review replaced it (`reviews/s750k-high2.md`); that one found 1 important point after the first check pass (`reviews/s750k-medium.md`) had run, and the fix of that point needs its own check pass (`reviews/s750k-medium2.md`)

**L. Tooling self-tests, Sonos logos and the test-list scripts**
**Touches, part L:** `.github/workflows/tools-selftests.yml` (under 20 lines), `tools/desktop-vm/checks/dino-keyboard.ps1` (141 lines), `tools/desktop-vm/checks/_lib.ps1` (under 20 lines), `tools/dino/icon/make-sonos-logos.mjs` (under 20 lines), `tools/dino/icon/sonos-logos.test.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/scripts/publish-store-books.mjs` (under 20 lines), `.github/scripts/publish-store-books.test.mjs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/BookHash.cs` (under 20 lines), `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs` (under 20 lines), `tools/test-targets.ps1` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `tests/Dino/DinoReader.Tests/AudioAlignmentTests.cs` (under 20 lines), `.github/workflows/release-scripts.yml` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (over 20 lines); other repo, named in the items: elinsoft-site (its privacy page, one sentence)
**Analytics:** none: tooling and one privacy sentence
**Waits for:** none

### Review and decisions, part L

third review: redesign of the dino-keyboard paid-row check, replaces s750l-pc-medium.md

**Decisions, part L (2026-12-28):**
- `inside/` stays out of `BookHash`: hashing it would give every store book with inside pictures a new version, and each reader a new download, for no change in the book. Instead the publish run compares the live picture with the built one (the store answers a HEAD with an ETag that is the MD5 of the file, read live 2026-12-28) and sends a picture that differs again, under the same version. `BookHash.cs` says so in its comment.
- The privacy sentence reads "the separate count described below" in place of "described next", here and in elinsoft-site `src/pages/dino/privacy.astro`; the B3 test follows it.
- An inside-picture request that got neither 200 nor 404 fails the publish run at its end, naming the picture; the rest of the run still goes on.
- The Windows VM run showed an app bug: the locked shelf comes up without its lock row after a restart. It is planned as Slice 763 (`docs/plan/slices/763-dino-windows-lock-row-missing-after-restart.md`, PR #2717, on `origin/main`) and the app is not changed here; the check opens the gate with Ctrl+L instead.

- [x] **L1.** Slice 633 (tooling follow-ups) and Slice 716 (Sonos logos):
  - .github/workflows/tools-selftests.yml:144 the `tooling` flag still turns true for any `tools-selftests-*` group, including the three groups that now belong to `selftests-slow`, so a change that picks only a slow group also starts the whole `selftests` job (reviews/s633-2-high.md #2)
    - Closed: `tooling` is decided from the pick with the slow groups filtered out (`slow_groups` in the scope step); its only other reader is the `selftests` job `if` (`tools-selftests.yml:410`); test added and undone once.
  - tools/desktop-vm/checks/dino-keyboard.ps1:267 the Store page scroll only saves a second screenshot and asserts nothing, so the check still cannot fail on a missing paid row (reviews/s633-2-high.md #3)
    - Closed: the paid row is `dino-keyboard`'s last stage, `Test-StorePaidRow`. The Store loads its books once per app process, so the stage restarts the app, sells the test books with `store-fake` before the Store is first opened, needs a card in view whose name ends in its price (`<title>, $2.99`) at the top or after some wheel notch, then restarts again and unlocks and locks once, so the next check finds the shelf's lock (Slice 763). A Store without its home fails. `Ensure-Unlocked` no longer opens the gate twice on a locked shelf. Ran on the Windows VM 2026-12-28: `dino-keyboard` passed twice with the final lookup (`reviews/s750l-device/run5`, `run6`), $2.99 on The Three Little Pigs and The Tortoise and the Hare.
  - .github/workflows/tools-selftests.yml:566 the comment says the two scans took 2-4 min each, but in run 51792545785 they took 3 s and 8 s (powershell); the `tool-tests` comment on line 300 also lost an "and" (reviews/s633-2-check.md #2)
    - Closed: the comment now says the scans took 3 s and 8 s (powershell) in run 51792545785; the `tool-tests` comment has its "and".
  - .github/workflows/tools-selftests.yml:566 the comment's "neither job's Windows PowerShell leg passes 8 min" is not true of run 51792545785: selftests-slow (powershell) took 8m51s (reviews/s633-2-check.md #3)
    - Closed: the comments now say selftests-slow (powershell) took 8m51s in run 51792545785, over the 8 min once aimed at.
  - tools/dino/icon/make-sonos-logos.mjs:266 a rename of the app leaves the support banner's dino at the old x (reviews/s716-high.md #1)
    - Closed: `bannerGroupX` reads the x that `make-wordmarks.mjs` set from the name's real width and the dino follows it; source test added. The logos check ran on this PC and passed (`reviews/s750l-device/sonos-run.log`).
  - .claude/test-map.json:274 `sonos-logos.test.mjs` is not picked for this change, so no CI job runs it; fix: send `tools/dino/icon/*sonos-logos*.mjs` to `tools-node` (reviews/s716-high.md #2)
    - Closed: line `tools/dino/icon/*sonos-logos*.mjs` adds `tools-node`, keeping the Dino groups; that group's command globs `tools/**/*.test.mjs`, which holds the test; test added.
  - tools/dino/icon/sonos-logos.test.mjs:12 `full-logo.svg` is pinned at 180 x 20, but `make-wordmarks.mjs` computes the width from the app name (reviews/s716-high.md #3)
    - Closed: the test reads the width from the file and checks the name's right edge sits within 6 of it.
  - tools/dino/icon/sonos-logos.test.mjs:52 the solid-white test reads only explicit `fill=` attributes, so a path with no fill passes (reviews/s716-high.md #4)
    - Closed: every `<path>` of the badge and full logo must carry `fill="#FFFFFF"`; undone once (a fill removed) and the test failed.
  - tools/dino/icon/make-sonos-logos.mjs:317 `--sheet` with no file name writes all 12 files, then throws (reviews/s716-high.md #5)
    - Closed: `sheetPath()` runs first in `main` and refuses a missing file name before anything is written; source test added.
- [x] **L2.** Slice 704 parts B and D (publish script, test-list script):
  - `.github/scripts/publish-store-books.mjs:346` a publish run still passes when only some inside-picture requests are refused; the fix covers the all-refused case only (reviews/704b-high.md #1)
    - Closed: `liveInsideChecker` records every request with neither 200 nor 404 (or no answer); its `error` names each picture, the run goes on and fails at its end; tests added.
  - `tools/dino/DinoReader.BookBuilder/BookHash.cs:34` `inside/` is not part of the content hash: a change to only `inside/` gets no new version (reviews/704b-high.md #2)
    - Closed as decided: `inside/` stays out of the hash (`BookHash.cs` comment); `insidePictureLive` compares the HEAD ETag (MD5 hex, quotes and `W/` removed) with the built file and `putMissingInside` resends a differing picture under the same version. No usable ETag: the safe side, treated as unchanged and nothing sent, with a warning. Tests added; the compare was undone once and the test failed.
  - `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:217` `check-audio` now passes a cast whose `spoken` entry has a non-string `say`, `kind` or `lang` (reviews/704b-high.md #3)
    - Closed: `AudioAlignment.SpokenCastProblems` reports every `spoken` entry whose kind, say or lang is not a string (or is not an object) as a pack problem; `AudioAlignmentTests.ACastSpokenEntryWithANonStringSayKindOrLang_IsReportedAsAProblem` added and passes.
  - `.github/scripts/publish-store-books.test.mjs:567` the B3 test pins the privacy page wording, but a change under `site/` does not run it (reviews/704b-high.md #4)
    - Closed: `site/dino/privacy.html` is in the `release-scripts.yml` paths and a test-map line adds `scripts-node` (keeping `worker-node`); test added.
  - `site/dino/privacy.html:89` the reworded sentence says the answer count is "described next", but another item comes first (reviews/704b-high.md #5)
    - Closed: the sentence reads "the separate count described below" (`site/dino/privacy.html`), the B3 test follows. The same sentence in elinsoft-site `src/pages/dino/privacy.astro` is done by the PC, not by this session.
  - `.github/scripts/publish-store-books.test.mjs:563` neither `test-map.json` nor `release-scripts.yml` runs the B3 test when `privacy.html` changes; the same gap as 704b-high.md #4 (reviews/704b-check.md #1)
    - Closed: same change as the privacy-page finding above (path in `release-scripts.yml`, line adding `scripts-node`).
  - `.claude/test-map.json:216` a list-only change still runs no node test that reads the list (reviews/s704d-medium.md #1)
    - Closed: already fixed by earlier work, `.claude/test-map.json:246` (line `.claude/test-map.json` runs `scripts-node`); `test-map-selftests.test.mjs` now pins it (Slice 750 L2).
  - `tools/test-targets.ps1:139` a malformed list makes `-Checks` print no lines (reviews/s704d-medium.md #2)
    - Closed: `-Checks` prints `ERROR: ... could not name the checks` on stderr and exits 1 on a malformed list; case added (fails without the change; run in pwsh and Windows PowerShell 5.1).
  - `tools/test-targets.ps1:153` PowerShell 5.1 decodes node output as non-UTF-8 (reviews/s704d-medium.md #3)
    - Closed: `Invoke-Pick` runs node through `Invoke-NodeUtf8` (console output encoding UTF-8); case added in `tools/test-test-targets.ps1`, run in pwsh and Windows PowerShell 5.1.
  - `tools/test-targets.ps1:61` `Get-ShipRuns` still pipes names, so 5.1 hands a non-ASCII name to `ship-targets.mjs` as `?`; old behaviour, and no tracked file name is non-ASCII today (not a numbered finding in reviews/s704d-medium.md)
    - Closed: `Get-ShipRuns` pipes inside `Invoke-NodeUtf8` (`$OutputEncoding` UTF-8), since `ship-targets.mjs` reads only standard input; case added with a fake `ship-targets.mjs`, run in pwsh and Windows PowerShell 5.1.

*Changed while building, part L:* `Enter-KidsShelf` (`tools/desktop-vm/checks/_lib.ps1`) looks again for up to 10 s when the countdown chip shows and the lock (GalleryLock) reads neither locked nor unlocked, then fails naming what it saw (commit 0ba35f604).

**Windows VM runs, part L (2026-12-28, evidence `D:/ReadTheStupidText-worktrees/reviews/s750l-device/`):**
- `run8`, the full Dino list: `dino-gate` failed with "the countdown chip shows but no lock (GalleryLock) reads unlocked". `run9` and `run9b`, `dino-gate` alone: passed twice, before the change.
- `run10`, the full list with the change: 12 pass, `dino-keyboard` and `dino-gate` among them; 3 fail (`dino-desktop-polish`, `dino-playlists`, `dino-lock-touch`). The cause of `run8`'s failure is likely the single look at the lock, not proven (it could be intermittent).
- The three failures are planned as Slice 765 (`docs/plan/slices/765-dino-vm-three-checks-fail.md`, on `main`). Part L changed no app code; whether `dino-desktop-polish` and `dino-lock-touch` failed before part L was not checked.

### Not yet verified, part L
- [ ] The `site/dino/privacy.html` wording is not live until a Worker deploy of `main` succeeds (Workers Builds skips a `[skip ci]` merge).

**M. iOS simulator workflow and Maestro flows**
**Touches, part M:** `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.maestro/dino/helpers/open-store-book.yaml` (under 20 lines), `.maestro/dino/helpers/locks-by-itself.yaml` (under 20 lines), `.maestro/dino/ios-notify-ask-unlock.yaml` (under 20 lines), `.maestro/dino/ios-lock-gate-card.yaml` (under 20 lines), `.maestro/dino/ios-preview-language.yaml` (under 20 lines), `.maestro/dino/lock-store.yaml` (under 20 lines), `.maestro/dino/read-aloud-card-pause.yaml` (under 20 lines), `.maestro/dino/update-blocked-by-sound-reader.yaml` (under 20 lines), `.maestro/dino/reading-sound-getting.yaml` (under 20 lines), `docs/plan/slices/704-dino-small-review-findings.md` (under 20 lines), `docs/plan/slices/723-dino-test-sound-packs-carry-the-reader-version.md` (under 20 lines), `.github/scripts/ios-sim-expect-log.test.mjs` (new) (over 20 lines)
**Waits for:** none
*Slice 746 also edits `.maestro/dino/**` and `dinoreader-ios-sim.yml`; run `parallel-check` before starting M.*

- [x] **M1.** Slice 704 part C (iOS simulator log guard and flows). Built (cloud batch s750m-b1): the step "Check the expect-log markers" exits last, warns and says in the summary when the forbidden markers were not checked (log show failed, empty log, or no expect-log line found), drops the tail group for a marker ending in `=` as `Test-LogMarker` does, skips with one matcher, counts and warns each skip, reads the expected markers once; shell proved by `.github/scripts/ios-sim-expect-log.test.mjs` (bash on Linux, pretend `xcrun`). The per-flow log window was NOT taken: the flow runner records only elapsed seconds (`FLOW PASS <file> (<n> s)`), not log times, and `test-hook.log` and a replaced simulator's saved log carry none, so the skip stays, now visible as a `::warning::`. The flows: helper waits 5 s after a missed tap (4 s until the review fix fb816d37b); early-lock wait 4 s; `GalleryTitle` wait before the clean-up lock check; LIMIT lines say what is true; `lock-store.yaml` comment holds the rule only, and the `300` stays on six swipes with a comment that all six change together (an `env` value in a numeric field was not checked in the pinned Maestro, so not used). Not run: no Maestro, simulator or phone here, see *Not yet verified, part M*.
  Items as listed:
  - `.github/workflows/dinoreader-ios-sim.yml:1159` `exit 1` runs before the `[Record] intro` and `[Shelf]` dumps, so they are skipped when this step fails (reviews/s704c-high.md #2)
  - `.github/workflows/dinoreader-ios-sim.yml:1149` the forbidden check passes with no warning when the log could not be read (reviews/s704c-high.md #3)
  - `.maestro/dino/helpers/open-store-book.yaml:24` a missed tap on All books waits the full 30 s with no touch, long enough for a 20 s lock (reviews/s704c-high.md #4)
  - `.maestro/dino/helpers/locks-by-itself.yaml:32` the 8 s early-lock wait counts from when the chip is seen, not from the unlock, so a slow simulator can go red on a correct build (reviews/s704c-high.md #5)
  - `.maestro/dino/ios-notify-ask-unlock.yaml:28` the clean-up checks `LockChip` straight after `ReadingBack`, so it can skip the lock; the comment at line 10 names a flow that does it differently (reviews/s704c-high.md #6)
  - `.maestro/dino/ios-notify-ask-unlock.yaml:3` the LIMIT line still says the iOS job reads no log line; the same is in `ios-lock-gate-card.yaml:3` and `ios-preview-language.yaml:8` (reviews/s704c-high.md #7)
  - `.github/workflows/dinoreader-ios-sim.yml:1154` a forbidden marker ending in `=` would never match on iOS, unlike the Android matcher; no flow has one (reviews/s704c-high.md #8)
  - `docs/plan/slices/704-dino-small-review-findings.md:147` some C3 and C4 "fixed" or "closed" lines describe code already on the base or in files this part does not change (reviews/s704c-high.md #9)
  - `.github/workflows/dinoreader-ios-sim.yml:1153` the skip compares whole lines while the check matches by word boundary, so a list with `close-question-no-crash` and `first-run-to-settings` would fail; no iOS list holds both (reviews/s704c-medium.md #1)
  - `.github/workflows/dinoreader-ios-sim.yml:1153` the skip turns the guard off for the whole list, including the flow that forbids the line (reviews/s704c-medium.md #2)
  - `.github/workflows/dinoreader-ios-sim.yml:1158` a skipped marker is not counted in the step summary (reviews/s704c-medium.md #3)
  - `.github/workflows/dinoreader-ios-sim.yml:1153` the expected markers are read again on every loop pass (reviews/s704c-medium.md #4)
  - `.maestro/dino/lock-store.yaml:100` the comment says the longest gap is about 3 s plus one swipe, but the cap limits only the settle wait (reviews/s704c-medium-2.md #1)
  - `.maestro/dino/lock-store.yaml:99` the comment holds run history instead of only the rule (reviews/s704c-medium-2.md #2)
  - `.maestro/dino/lock-store.yaml:106` the 300 is written on six swipes in three loops, so a later change can miss one (reviews/s704c-medium-2.md #3)
- [x] **M2.** Other flow leftovers (Slices 686, 723). Built (cloud batch s750m-b1): the "Skipped 95 frames" figure is gone; the `skipped_schema` marker keeps no number (accepted limit, written in the flow); `reading-sound-getting.yaml` names the 40 s margin; 723's Touches line no longer lists `DinoTestCommands.cs`.
  - .maestro/dino/read-aloud-card-pause.yaml:51 the comment quotes "Skipped 95 frames", a figure from the builder's own reproduction run that is not in the kept logs the reviewer read (reviews/686-s686-card-pause-medium.md #1)
  - `.maestro/dino/update-blocked-by-sound-reader.yaml`:15 the `skipped_schema` log marker no longer pins the two numbers (app:book), so a gate that wrote the wrong pair would still pass (reviews/s723-high.md #1)
  - `docs/plan/slices/723-dino-test-sound-packs-carry-the-reader-version.md`:11 Touches lists `DinoTestCommands.cs`, which the diff does not change (reviews/s723-high.md #3)
  - `.maestro/dino/reading-sound-getting.yaml`:60 the last log marker fits only because of the runner's default 40 s log wait; a shorter `-LogTimeoutSeconds` would fail the flow, and the comment does not name the margin (reviews/s723-medium2.md #1)

### Not yet verified, part M
- [ ] The edited flows (`open-store-book`, `locks-by-itself`, `ios-notify-ask-unlock`, `lock-store`, the comment-only ones) have no green run on a simulator or phone yet (`lint-flows.ps1` ran on the PC 2026-12-27: PASS, 331 flows, 0 findings): one `queue.mjs` run of `lock-store.yaml`, `ios-notify-ask-unlock.yaml` and a flow that calls `open-store-book` (for example `ios-preview-language.yaml`) on the iPhone simulator. On the Android emulator (2026-12-27) `lock-store.yaml` was stopped at the 10-minute limit with no failing step seen; both changed helpers, `locks-by-itself` and `open-store-book`, completed in it; its last loop and its log markers were not checked, so it is not a pass.
  - iPhone simulator, 2026-12-27, run 52172669268 attempt 2 (feat/s750m@fb816d37b, queue #95 to #97; attempt 1 got no Mac): all three flows FAILED, none at a line this part changed the behaviour of. No crash report.
  - `lock-store` (688 s): the changed `locks-by-itself` passed in Part 2; it failed after the Part 3 swipe loop, `LockChip` not visible (line 159). That loop took 238 s for 9 rounds, so a gap between two touches over the 20 s lock is likely, not proved. The part changed only comments there. It passed on 2026-12-26 (run 51968354618).
  - `ios-notify-ask-unlock` (297 s): `ReadingSurface` not visible after the `open-book` link (line 202); the part changed only the header and the clean-up of this flow. Cause not known. It passed on `main` on 2026-12-26 (run 51998951048), so the new wait in the clean-up is still not seen in a green run.
  - `ios-preview-language` (349 s): "Three Little Pigs" not found in All books, the same failure as on `main` before this part (run 51998951048), tracked in `plan.md` *Outstanding work*. The helper's tap-at-once path with the new 5 s wait was skipped here.
  - The same three flows are queued on `main` for comparison: #98 to #100 (`node tools/dino/ios-queue/queue.mjs status`). This box closes when `lock-store` and `ios-notify-ask-unlock` pass; a failure that comes back on `main` needs its cause found in the flow.
- [x] The step "Check the expect-log markers" on a real Mac: ran in run 52172669268 attempt 2 (2026-12-27), exit 0, 67713 app log lines read, `log show` exit code 0, 9 markers found, 5 missing (warnings; the flows had failed early), no forbidden line and no bash or perl error. A red run on a real forbidden line has still been seen only in `ios-sim-expect-log.test.mjs`.

**N. Mac queue and Mac job retries (Slices 728 and 733 parts A to D)**
**Touches, part N:** `tools/dino/ios-queue/queue.mjs` (over 20 lines), `.github/scripts/mac-minutes.mjs` (under 20 lines), `.github/scripts/ios-sim-install-maestro.sh` (under 20 lines), `.github/scripts/retry.mjs` (under 20 lines), `.github/scripts/mac-preflight.mjs` (under 20 lines), `.github/scripts/mac-preflight.test.mjs` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `docs/plan/slices/733-mac-jobs-retry-every-step.md` (under 20 lines), `tools/dino/ios-queue/queue.test.mjs` (over 20 lines), `.github/scripts/mac-minutes.test.mjs` (under 20 lines), `.github/scripts/retry.test.mjs` (under 20 lines), `.github/scripts/ios-no-runner.test.mjs` (under 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.github/scripts/release-ios-marker.test.mjs` (new) (over 20 lines), `.github/CLAUDE.md` (under 20 lines), `.maestro/dino/ios-preview-language.yaml` (under 20 lines; the `# run-alone:` line N1 needs), `.github/scripts/ios-sim-install-maestro.test.mjs` (new) (over 20 lines)
**Waits for:** M (same workflow file)

Built (cloud batch s750n-b1, 2026-12-27; tests: `queue.test.mjs` 57 pass, the new ones fail on the old code; `retry`, `mac-preflight`, `mac-minutes`, `ios-sim-install-maestro` and `release-ios-marker` tests pass on Linux). Each finding below is closed by the line under it.

- [x] **N1.** Slice 728 (the iOS queue):
  - tools/dino/ios-queue/queue.mjs:522 a file held open during cleanup can leave a full checkout behind and delays deleting the throwaway branch (reviews/728a-high.md #4)
    - Built: `removeLeftover` removes the worktree and the branch each on its own; a worktree that fails no longer keeps the branch on origin, and the leftover is rewritten with `branch: null`. Test: 'a worktree that cannot be removed does not keep the throwaway branch on origin ...'.
  - tools/dino/ios-queue/queue.mjs:522 a `run` killed during `git worktree add` leaves a locked worktree that is retried for ever (reviews/728a-high.md #5)
    - Built: `git worktree remove --force --force` (a worktree locked by an unfinished `add` needs the second force) and a `worktree prune` after it. Same test checks both force flags; the real locked state of a killed `add` is not reproduced here.
  - tools/dino/ios-queue/queue.mjs:700 a dispatched batch whose run was deleted blocks the queue until `ios-queue.json` is edited by hand (reviews/728a-high.md #6)
    - Built: a 404 on `gh run view` is a `RunGoneError` (not retried); the batch ends, its entries wait again with the note "run N no longer exists on GitHub" and the queue goes on. Test: 'a dispatched batch whose run was deleted goes back to waiting and is run again'.
  - tools/dino/ios-queue/queue.mjs:196 `ios-preview-language` can share a run with another store flow (reviews/728a-high.md #7)
    - Built: the header rule also reads "one store flow per iOS run", and `ios-preview-language.yaml` gets the `# run-alone:` line the workflow's flow check and the queue's own-run test both need. Tests: the real-flow place test and the run-alone marker test.
  - tools/dino/ios-queue/queue.mjs:610 on `main`, a dispatch with no printed run address waits for every `main` run, then says the run could not be started and drops it (reviews/728a-high.md #8)
    - Built: when `gh workflow run` itself succeeded, the first `main` run created at or after the dispatch is the batch's run (the queue lock lets one batch dispatch at a time); only a failed dispatch or a dead session's batch keeps the old wait. Test: 'on main a dispatch with no printed run address is found by its start time ...'.
  - tools/dino/ios-queue/queue.mjs:583 a finished run whose log can never be downloaded keeps the batch and stops every later `run` (reviews/728a-check.md #1)
    - Built: the batch counts the `run`s that could not read the log (`logFailures`); at 3 the entries go back to waiting with the reason and the batch ends. Test: 'a finished run whose log never comes is given up after three runs ...'.
  - tools/dino/ios-queue/queue.mjs:655 a broken branch with more entries than one batch holds is merged again by the same `run` (reviews/728a-check.md #2)
    - Built: a branch that fails its merge (not one that only conflicts with another branch) keeps all its waiting entries out of this `run`. Test: 'a broken branch with more entries than one batch holds is merged once in a run ...'.
  - tools/dino/ios-queue/queue.mjs:737 `run <id>` with an open entry returns only when the whole queue is done (reviews/728a-check.md #3)
    - Built: with ids, only those entries are the `run`'s own, so it ends when they have an answer (others ride along in a batch when they fit). Test: 'run <id> returns when that entry has its answer ...'.
  - tools/dino/ios-queue/queue.mjs:259 a failed code step is judged by name only, so an outside failure in the build or cold start answers every branch entry FAIL (reviews/728a-check.md #4)
    - Built: when a job's `Outside cause` step ran (`hasOutsideCause`, the marker the workflow's retry helper writes) the code step does not count; the entries wait with "... for a cause outside our code". Test: 'a build that failed with the Outside cause step run blames no branch ...'. Limit: a code step that fails outside our code without that marker still answers FAIL.
  - tools/dino/ios-queue/queue.mjs:511 a flow deleted from `main` stays waiting, not GONE, when its batch also merges a branch (reviews/728a-check.md #5)
    - Built: an entry with no branch is answered GONE when `origin/main` lacks the flow, whether or not a branch was merged; an entry with a branch still waits. Test: 'a flow deleted from main is answered GONE also when its batch merges a branch'.
  - tools/dino/ios-queue/queue.mjs:588 a jobless view that already says attempt 4 is not waited on (reviews/728a-check2.md #1)
    - Built: a failed run with no job listed is always waited on (within the grace period), whatever its attempt. Test: 'a jobless view that already says attempt 4 is waited on ...'.
  - tools/dino/ios-queue/queue.mjs:583 the re-read checks only `status`, not `attempt` or the job list, so a later attempt that finished meanwhile is read as giving no answer (reviews/728a-check2.md #2)
    - Built: the re-read compares `attempt` and the job conclusions; a change throws `RunMovedError` and the batch's run is waited for and judged again. Test: 'a later attempt that finished while the log was read is judged ...'.
  - .github/scripts/mac-minutes.mjs:33 a hand-typed `--to` of today or later counts unfinished days as whole ones, so an unfinished week can print as complete (reviews/728d-high.md #1)
    - Built: `readRange` refuses a `--to` after yesterday (UTC) and names the latest finished day. Test in `mac-minutes.test.mjs`.
- [x] **N2.** Slice 733 parts A, B and D:
  - (part A) `reviews/s733a-high.md` finding 2: `mark_ios` can log "Marked ..." when the tag lookup failed, because `|| echo` turns off `set -e` inside it.
    - Built: every command of `mark_ios` ends in `|| return 1` with a warning line, so it never logs "Marked" after a failed lookup or create. Test (`release-ios-marker.test.mjs`, runs the function cut from the workflow with a fake `gh`, called as `mark_ios ... || echo`): fails on the old text.
  - (part A) `reviews/s733a-high.md` finding 3: `name-cancelled-builds-dino` still fails attempt 2 when the iPhone build was cancelled, so a release that published fine ends with a red run; the slice and `.github/CLAUDE.md` do not say so.
    - Built (words only): said in `docs/plan/slices/733-mac-jobs-retry-every-step.md` (finding 3 line) and in the `.github/CLAUDE.md` bullet "Dino publishes without the iPhone build": the run's colour is not the release's state; read `release-publish-dino` and its `ipa` output. The job itself is left as it is (it names the missing runner and `rerun-no-runner.yml` reads it).
  - (part A) `reviews/s733a-high.md` finding 4: the already-published guard gives a bare `gh` error if the draft is missing, and prints no line saying the store and Play jobs are left out on purpose.
    - Built: the guard reads `isDraft` with an explicit failure message that names the missing release, and prints "The store, Play and TestFlight jobs of this run are left out on purpose" for a published one. Tests: the two guard tests run the cut-out text with a fake `gh`.
  - (part A) `reviews/s733a-high.md` finding 5: the workflow wiring test only matches strings; the `mark_ios` and `seed_ios_marker` shell has no test.
    - Built: `.github/scripts/release-ios-marker.test.mjs` runs the guard, `mark_ios` and `seed_ios_marker` (cut from `release-dino.yml`, so they cannot drift) under bash with a fake `gh`: failed lookup, failed create, create once, never move back, seed on the newest release with an `.ipa`, no `.ipa` anywhere.
  - (part A) `reviews/s733a-high.md` finding 6: the reviewer did not re-check the `release-shared.yml` claim that its draft step skips a published release (`proceed=false`).
    - Re-checked: `release-shared.yml` "Create or reuse the draft release" (`state` false = published) writes `proceed=false` and exits 0; `release-publish-dino` needs `needs.shared.outputs.proceed == 'true'`; `store-submit-dino`, `play-test-dino` and `testflight-submit-dino` each need `release-publish-dino.outputs.released == 'true'`. Held by the last test of `release-ios-marker.test.mjs`. A real second run of one version is not run here (see Not yet verified, part N).
  - (part B) high review finding 6: `ios-sim-install-maestro.sh:21` the fallback `bash '$0' --from-zip` re-runs the script tail (`GITHUB_PATH` append, `maestro --version`) and the parent runs it again; the checksum line format and the 150 s limit for the 349 MB release zip plus unzip were not shown on a Mac.
    - Built: `--from-zip` ends with `exit 0` after `install_from_zip`, so the tail runs once, in the parent. Tests (`ios-sim-install-maestro.test.mjs`, fake `curl`, `unzip`, `shasum`, `java`): `--from-zip` appends no `GITHUB_PATH` and runs no `maestro`; the normal path writes the PATH line once and runs `maestro --version` once; fails on the old script. The checksum line format and the 150 s limit on a real Mac stay in Not yet verified, part N.
  - (part B) check pass finding 1: `.github/scripts/retry.mjs:111` the `::error::<label> failed after <n> tries` line is also printed for a `--cause none` call, so a best-effort upload turned into `exit 0` leaves a red error annotation on a green job; should be `::warning::` when `options.cause === 'none'`.
    - Built: `::warning::` for `--cause none`, `::error::` otherwise. Test in `retry.test.mjs` ('a best-effort call (cause none) leaves a warning ...').
  - (part B) check pass finding 2: `.github/workflows/dinoreader-ios-sim.yml:62` the comment says the step caps (275) fit inside the job, but the boot cap is now 22 and the book fetch 41, so the sum is about 287 (332 with release_spans) and can pass the 330/360 job limit; update the comment and the arithmetic.
    - Already fixed, nothing changed: `.github/workflows/dinoreader-ios-sim.yml:77` now lists the caps (draft release 5 + workload 8 + restore 17 + build 45 + npm 8 + book fetch 41 + mouse program 4 + boot 22 + Maestro 12 + cold start 6 + unfold 60 + driver warm-up 25 + shots 160 + setup tries 43 = 456, checked by adding them) and line 78 says a run whose steps fail every try ends at the job limit on purpose.
  - (part B) extra check finding 1: `docs/plan/slices/733-mac-jobs-retry-every-step.md:87` the `third review:` line renders as part of the B4 item (no bullet or blank line); kept as is on purpose.
    - Left on purpose, as the finding says: the line is now `docs/plan/slices/733-mac-jobs-retry-every-step.md:121` (`third review: actionlint SC2016 comment fix ...`), a review trail line, no behaviour. Nothing changed.
  - (part B) merge check finding 1: `.github/scripts/ios-sim-install-maestro.sh:27` `--from-zip` should exit after `install_from_zip` (the same fallback as high review finding 6).
    - Built with the finding above (`exit 0` after `install_from_zip`; same tests).
  - (part B) merge check finding 2: `.github/workflows/dinoreader-ios-sim.yml:359` `duo_upload` passes `--cause none` although a failed upload fails the run, so a GitHub upload outage there writes no outside-cause marker.
    - Built: `duo_upload` (now line 570) passes `--cause service:https://api.github.com/`, so a down GitHub marks the outside cause (rule tested in `retry.test.mjs`). Test: the workflow line names that service and not `--cause none`. Not run on a Mac; line 165 (the draft release call, also `--cause none` with `exit 1`) is not in this finding and is left.
  - (part B) merge check finding 3: `.github/scripts/retry.mjs:59` the child runs detached and the helper forwards no SIGTERM/SIGINT, so a cancelled job may leave the child group running.
    - Built: `runOnce` forwards SIGTERM and SIGINT to the child's process group, the helper starts no further try after it and exits 143 (130 for SIGINT). Test: a real helper process with a command that has a grandchild is sent SIGTERM; both are gone, one try only, exit 143 (Linux; fails on the old helper).
  - (part D) finding 1: `.github/scripts/mac-preflight.test.mjs:75` the test 'the real marker line goes to GITHUB_ENV on failure only' cannot fail on what it names; should run `preflight()` with a fetch that answers 503 and `GITHUB_ENV` set, then read the file.
    - Built: the test runs `preflight()` with `GITHUB_ENV` set, once with every service up (file absent) and once with a 503 (file holds `OUTSIDE_CAUSE=1`). The old unknown-job check stays as its own test.
  - (part D) finding 2: `.github/scripts/mac-preflight.mjs:22` the 'Cloudflare (book store)' probe asks only the Worker; the book fetch also runs `wrangler r2 object get --remote`, which is never probed, so an outage there passes the preflight and then costs a Mac.
    - Built: the `sim` and `shots` lists also ask `https://api.cloudflare.com/client/v4/user/tokens/verify` ("Cloudflare API (book fetch)"; unsigned it answers 4xx, which counts as up). Test: that service alone down is named. Limit: this is the API wrangler uses, not an R2 object read.
  - (part D) finding 3: `.github/scripts/mac-preflight.mjs:19` the Java probe is the fixed `aka.ms` redirect, not the URL `setup-java` resolves from its manifest; from the review sandbox the proxy blocked aka.ms, Maestro, Homebrew, the Worker and the .NET hosts.
    - Built: the Java service asks the manifest `actions/setup-java` reads for the Microsoft distribution (`https://aka.ms/download-jdk/microsoft-openjdk-versions.json`, read in its `installer.ts` on `main`, 2026-12-27) and, as the other source, the archive link; either answering is up. Test in `mac-preflight.test.mjs`. The sandbox blocking those hosts is not a repo matter.

### Not yet verified, part N
- [ ] On a real Mac run (dispatch is not allowed from a cloud batch): `ios-sim-install-maestro.sh` end to end, with the first source failing (for example by a blocked URL in a throwaway branch run): the checksum line of `checksums_sha256.txt` for `maestro.zip` must match the `grep -E ' [*]?maestro\.zip$'` pattern, and download plus unzip of the 349 MB zip must fit the 150 s limit; then `maestro --version` prints once.
- [ ] `queue.mjs run` against real GitHub: a killed `run` during `git worktree add` (locked worktree removed by `--force --force`), and a deleted run (the real 404 text of `gh run view`, matched here as `HTTP 404` or "could not find any workflow run").
- [ ] A real second release run of one published version (rerun of the release workflow after publish): the guard line "left out on purpose" is printed and store, Play and TestFlight jobs are skipped.

**Checked, part N (2026-12-27, head 8bda6dc3b):**
- Built 2026-12-27 in the cloud, PR #2685, head 8bda6dc3b.
- Tests on the PC (record `D:/ReadTheStupidText-worktrees/reviews/s750n-tests.json`): `scripts-node-owner`, `tools-node` (740 cases) and the three emulator pwsh groups pass. `dino-no-test-books`, `dino-other` and `scripts-node` passed on GitHub at commit 8a228f8, with their files unchanged since. actionlint on both changed workflows is clean.
- `tools-node` failed on its first run (exit 4294967295 after 48 s, no failing test name in the output, cause unknown) and passed on the rerun with no code change.
- No device check: nothing in the app changed. The open live checks stay in *Not yet verified, part N*, unticked.

**Analytics, part N:** none: build and CI tooling only.

**Review, part N:** `reviews/s750n-high.md` (high, 0 important, so no second review; five small findings, listed and not fixed, see *From review, part N*).

**O. Mac gate, setup retries and the Duo retry (Slice 733 parts C, E, F, G)**
**Touches, part O:** `.github/scripts/pr-gate.mjs` (50 lines), `.github/scripts/pr-gate.test.mjs` (56 lines), `.github/scripts/rerun-no-runner.test.mjs` (7 lines), `.github/scripts/setup-retry.test.mjs` (32 lines), `.github/scripts/ship-targets.test.mjs` (29 lines), `.github/scripts/ios-sim-store-shots.sh` (13 lines), `.github/scripts/ios-sim-duo-retry-fits.test.mjs` (77 lines), `.github/workflows/dinoreader-ios-sim.yml` (13 lines); planned but not changed: `.github/scripts/rerun-no-runner.mjs`, `.github/workflows/store-screenshots.yml`
**Waits for:** N (same workflow file)

Built (cloud batch s750o-b1, 2026-12-28, commit c6bd13d; cloud `node --test` over 5 files: 301 pass, 0 fail). Each finding below is closed by the line under it.

- [x] **O1.** Slice 733 parts E, C, G, F:
  - (part E) `reviews/s733e-high.md` finding 1: `.github/scripts/pr-gate.mjs:158` `standMinutesFor` lets any failed Actions job with the marker stand 45 minutes, even in workflows `rerun-no-runner` never reruns, or after the one rerun failed again, so the gate waits for a rerun that will not come.
    - Closed: Built: `rerunnableRuns` keeps only a watched workflow on attempt 1, so other workflows and a rerun that failed again stand 10 minutes (`pr-gate.mjs`; tests in `pr-gate.test.mjs`).
  - (part E) `reviews/s733e-high.md` finding 2: `.github/scripts/pr-gate.mjs:127` `readFailedJobs` makes one jobs API call per failed run on every poll while the gate is failing with nothing running (up to 45 minutes); it could cache by run id.
    - Closed: Built: `readJobCached` remembers a finished job by id, so a failing gate reads each job once (test: reads once, a failed read is not remembered).
  - (part E) `reviews/s733e-high.md` finding 3: `.github/scripts/rerun-no-runner.mjs:100` `readEarlierJobs` has no test with a partial-rerun job list; the real rerun is on the not-yet-verified list.
    - Closed: Built: test with a partial-rerun list (attempt 2 holding only the rerun job) in `rerun-no-runner.test.mjs`; the real rerun stays under *Not yet verified, part O*.
  - (part E) `reviews/s733e-high.md` finding 4: `.github/scripts/pr-gate.test.mjs:1` the tests cover the pure functions only; nothing runs `main()`, so the wiring of `standMinutesFor` into `failureHasStood` (45 against 10) is untested.
    - Closed: Built: `standMinutesFor` and `failureHasStood` are exported and tested for the 45 against 10 wiring; `main()` itself only calls them.
  - (part C) `reviews/s733c-high.md` finding 1: `.github/scripts/setup-retry.test.mjs:55` the test never checks the fallback step's body (the Java `JAVA_HOME_21_arm64` branch, the Node major match) or that the original `if` is kept on tries 2 and 3 and on the wait steps.
    - Closed: Built: `conditionProblems` in `setup-retry.test.mjs` checks the kept original `if` on every later step of a group, the Java `JAVA_HOME_21_arm64` body and the Node major match.
  - (part C) `reviews/s733c-high.md` finding 2: `.github/workflows/store-screenshots.yml:114` (also `dinoreader-ios.yml:129` and `:173`, `dinoreader-ios-sim.yml:96` and `:189`) the 2-minute limit on checkout and `setup-dotnet` is a guess; a slow Mac runner could pass it three times and fail a job that used to pass.
    - Closed: Left: a guess no run can settle from the cloud; three tries cost at most 7 minutes and a hung step must still end. Listed under *Not yet verified, part O*.
  - (part C) `reviews/s733c-high.md` finding 3: `.github/scripts/ship-targets.test.mjs:1431` the relaxed `continue-on-error` guard accepts any checkout or setup action within its line window; it should match the step's own `id`.
    - Closed: Built: the guard finds the step around the line and needs its `id` read by a later `steps.<id>.outcome` (`ship-targets.test.mjs`, with a helper test).
  - (part C) `reviews/s733c-high.md` finding 4: `.github/workflows/dinoreader-ios-sim.yml:77` the recorded worst case is 456 min against a 360/330 job limit, so a run whose every try fails ends at the job limit and the `Outside cause` step does not run.
    - Closed: Left, on purpose: `dinoreader-ios-sim.yml:83-84` already says a run whose every try fails ends at the job limit, and a job-limit stop is not an outside cause, so no marker and no 45-minute wait is right.
  - (part G) `reviews/s733g-medium.md` finding 1: a finished run whose log stays unreadable and that has a job which failed in another way (not a no-runner one) still keeps its batch; no real run of that kind was found.
    - Closed: Left, with evidence: `tools/dino/ios-queue/queue.mjs:631-651` counts a log failure per batch and after `LOG_GIVE_UP_RUNS` throws `LogLostError` (entries go back to waiting); no real run of that kind exists. Not on this part's Touches.
  - (part F) `.github/workflows/dinoreader-ios-sim.yml:708` the second Duo try runs on the same simulator with no restart, so a stuck simulator or a left-over alert would fail it the same way; not reproduced (reviews/s733f-high.md #3)
    - Closed: Left, not reproduced: a lost simulator is already replaced before try 2 (`dinoreader-ios-sim.yml` `ios-sim-replace.sh is-booted`); a stuck but booted one has no sign to act on.
  - (part F) `.github/workflows/dinoreader-ios-sim.yml:704` the fit check does not count a failed try's diagnosis, kill grace and picture upload (reviews/s733f-high.md #4, reviews/s733f-medium-2.md #1)
    - Closed: Left: the first try's diagnosis and upload are inside `SECONDS` when the fit check runs; the second try's own tail is paid from the 300 s reserve, and a larger reserve would starve the three record-language flows (14400 s is exactly used).
  - (part F) `.github/workflows/dinoreader-ios-sim.yml:630` `DUO_STEP_START` is taken after the step's setup, so those seconds are not counted against the step limit (reviews/s733f-medium-2.md #4, reviews/s733f-medium.md #3)
    - Closed: Built: `DUO_STEP_START=0`, because bash `SECONDS` counts from the step shell's start (test in `ios-sim-duo-retry-fits.test.mjs`).
  - (part F) `.github/workflows/dinoreader-ios-sim.yml:596` a failed upload marks the try failed, so a flow that passed runs again whole (reviews/s733f-medium.md #2)
    - Closed: Built: a failed upload sets `UPLOAD_FAILED` and fails the step at the end, not the try, so a passed flow is not run again.
  - (part F) `.github/workflows/dinoreader-ios-sim.yml:631` `DUO_FLOW_COUNT=7` and the literal 1200 repeat the flow glob and the flow limit, and nothing checks them (reviews/s733f-high.md #7, reviews/s733f-medium-2.md #2)
    - Closed: Already fixed: `DUO_FLOW_COUNT` is gone (`dinoreader-ios-sim.yml:609` has `DUO_RETRY_KEEP=7`); built a test that `DUO_RETRY_KEEP` matches the flow glob and that the 1200 is the default limit.
  - (part F) `.github/workflows/dinoreader-ios-sim.yml:690` after a second try the draft can hold one try's video beside the other try's `commands.json` (reviews/s733f-high.md #6)
    - Closed: Built: the video is uploaded only in the branch that found its `commands.json`.
  - (part F) `.github/scripts/ios-sim-store-shots.sh:723` when shot 1 (which fills the shelf) fails twice, every later shot still runs twice on a short shelf and uses up the budget (reviews/s733f-high.md #5)
    - Closed: Built: `stop_when_first_shot_failed` stops the rest of the device after shot 1 fails twice (`ios-sim-store-shots.sh`, tested).
  - (part F) `.github/scripts/ios-sim-store-shots.sh:717` no single end-of-device error line when every attempted shot or clip failed (reviews/s733f-medium.md #4)
    - Closed: Built: `device_verdict` reports `every attempted shot and clip failed` when nothing came out.
  - (part F) `.github/scripts/ios-sim-duo-retry-fits.test.mjs:85` the workflow wiring test does not check the 5th argument or the `flow_index` increment (reviews/s733f-medium-2.md #3)
    - Closed: Built: wiring test for the fit call's arguments and the `flow_index` increment.
  - (part F) `.github/scripts/ios-sim-duo-retry-fits.test.mjs:10` the test calls plain `bash` with a Windows path, which from PowerShell may resolve to WSL bash; not run that way (reviews/s733f-high.md #8)
    - Closed: Built: the test uses Git Bash beside git on Windows, as `ios-sim-store-shots-landscape.test.mjs` does.

### Not yet verified, part O
- [ ] A real Mac run (dispatch is not allowed from the cloud): the 2-minute limit on checkout and `setup-dotnet` in `dinoreader-ios.yml`, `dinoreader-ios-sim.yml` and `store-screenshots.yml` is a guess; read the slowest step times of real runs before keeping it.
- [ ] A real rerun of one job after an outside cause (attempt 2 listing only that job) and a real Duo run with a failed upload, to see the step fail without a second flow try.
- [ ] A real run where shot 1 fails twice on an iPhone or iPad device: the rest of that device stops with the one error line.

**Checked, part O (2026-12-28, commit c6bd13d):**
- Built in the cloud (batch s750o-b1): `node --test` over `pr-gate`, `rerun-no-runner`, `setup-retry`, `ship-targets` and `ios-sim-duo-retry-fits` tests, 301 pass, 0 fail.
- Tests on the PC (record `D:/ReadTheStupidText-worktrees/reviews/s750o-tests.json`): `scripts-node-owner` passed; the control-characters and line-endings hygiene checks passed.
- No device check: CI scripts and tests only. The open live checks stay in *Not yet verified, part O*, unticked.

**Analytics, part O:** none: CI scripts and tests only.

**Review, part O:** `reviews/s750o-high.md` (high, 0 important, so no second review; three small findings listed and not fixed, see *From review, part O*; the fourth, a duplicate line in this file, is fixed in this docs pass).

**P. Onboarding pages and their checks (Slice 701 parts A, B, C, E)**
**Touches, part P:** `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `src/Dino/DinoReader.App/SentenceBoxes.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingSampleTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingShapeTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-keyboard.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-store.ps1` (under 20 lines), `tools/phone/check-flow-ids.mjs` (under 20 lines), `.maestro/dino/ios-onboarding-phone.yaml` (under 20 lines), `src/Dino/DinoReader.Core/BookAccess.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/BookAccessTests.cs` (under 20 lines), `tools/phone/check-flow-ids.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/Testing/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.FirstBooks.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/UiUsageTests.cs` (under 20 lines; one regex in the listen-step language test, after the `_left` guard in ReadIn)
**Waits for:** none

- [x] **P1.** Slice 701 parts A and C (picker removal leftovers, notify page):
  - src/Dino/DinoReader.App/StoreClient.cs:871 code left dead by the picker removal (`RemoveFromShelfAsync`, `allowQuick`, `BookAccess.FirstRunOffer`); small (reviews/701a-high.md #4)
    - Closed: removed the dead `BookAccess.FirstRunOffer` and its two tests; `allowQuick` is already gone from `StoreClient` (`StoreClient.cs:849` passes `MayGoQuick`); `RemoveFromShelfAsync` is still used by `DinoTestCommands.FullShelf.cs:61`, so it stays with a corrected comment.
  - src/Dino/DinoReader.App/OnboardingSteps.Route.cs:244 comments and docs still describe the old setup (also `Testing/CLAUDE.md`, `DinoTestCommands.FirstBooks.cs`, `StoreClient.cs`); wording only (reviews/701a-high.md #5)
    - Closed: `OnboardingSteps.Route.cs` (230 lines now) already describes the Slice 701 setup (`:54`, `:139`); the old picker wording was in `StoreClient.cs`, `DinoTestCommands.FirstBooks.cs` and `Testing/CLAUDE.md`, now reworded.
  - tools/desktop-vm/checks/dino-onboarding.ps1:33 `Press-Present` presses a button with empty bounds, so the check no longer proves "All books" and "Get" can be reached (reviews/701a-check2.md #1)
    - Closed: `Press-Present` scrolls the element into view and fails when it still has no bounds (not run, needs the VM).
  - tools/desktop-vm/checks/dino-keyboard.ps1:345 the Ctrl+L failure text and the comment at line 327 still name the `LockChip` (reviews/701a-check2.md #2)
    - Closed: the Ctrl+L comment and failure text name the corner's lock row, not the `LockChip` (not run).
  - .maestro/dino/ios-onboarding-phone.yaml:5 the LIMIT comment still speaks of the removed "always on" chip text (reviews/701a-check2.md #3)
    - Closed: the removed 'always on' sentence is out of the LIMIT comment.
  - tools/desktop-vm/checks/dino-onboarding-keys.ps1:1 the header says the check "returns at once" after a done first run, but it throws; older than this change (reviews/701a-check2.md #4)
    - Closed: the header says it throws ("first run already done, key walk not run"), as `dino-onboarding-keys.ps1:207` does.
  - tools/desktop-vm/checks/dino-keyboard.ps1:267 will likely fail on the Store tab because `main`'s Windows Store hides the lock chip (not caused by this part; `Test-UnlockedCornerShown` can replace the check; found on the way, not run)
    - Closed: the Ctrl+digit check uses `Test-UnlockedCornerShown` (not run, needs the VM).
  - tools/phone/check-flow-ids.mjs reports `FilterSheetKidsFavourite` as missing (`store-home.yaml`:104, `store-tablet.yaml`:148) because it cannot follow the id chosen by a condition at `src/Dino/DinoReader.App/Store/StorePage.Filter.cs`:226; the same on `main`
    - Closed: `isBuiltFromName` follows `(cond ? "A" : "B") + name`; the script now reports 0 missing and `check-flow-ids.test.mjs` has a test that fails without it.
  - tools/desktop-vm/checks/dino-store.ps1:166 would tap the lock and lock an already unlocked Store, same cause (`Test-UnlockedCornerShown` can replace the check; found on the way, not run)
    - Closed: `Open-StoreTab` asks `Test-UnlockedCornerShown` before and after the gate (not run, needs the VM).
  - src/Dino/DinoReader.App/OnboardingNotifyPage.cs:203 the blocked state can leave an empty tinted panel with very large text or a short window (reviews/701c-high.md #3)
    - Closed: `FitPanel` hides the panel when the bell has no room and the example card is hidden (the blocked state) on a page that is not paired (source check in `NewBooksPushTests`; MAUI code, not built here).
- [ ] **P2.** Slice 701 parts B and E (listen and voice pages):
  - src/Dino/DinoReader.App/OnboardingListenPage.cs:620 Enter as Continue is not counted on Windows (reviews/701b-high.md #5)
    - Closed: Enter as Continue calls `UiUsage.Tap(UiControls.Continue)`, the existing Continue event (source check in `NewBooksPushTests`).
  - src/Dino/DinoReader.App/OnboardingListenPage.cs:530 `ReadIn` lacks the `_left` check that Continue and Space have, so a flag tapped just after Continue restarts the audio (reviews/701b-high.md #6)
    - Closed: `ReadIn` returns when `_left` (source check in `NewBooksPushTests`).
  - tests/Dino/DinoReader.Tests/OnboardingSampleTests.cs:55 `page.jpg` is only checked to exist, not to be the published picture (reviews/701b-high.md #7)
    - Closed: a new test compares the published page picture's shape and size with `page.jpg`; it skips here because `content/dino` is not pulled, so it has not run.
  - src/Dino/DinoReader.App/SentenceBoxes.cs:18 the Android `Read` and `ShowLine` exceed the 30-line method rule (reviews/701b-check.md #2)
    - Closed: the Android `Read` is split with `BoxOfLine`; `ShowLine` is not in this file now; a test counts method lines (Android, not built here).
  - src/Dino/DinoReader.App/OnboardingListenPage.cs:444 the panel is not refitted on a text size change in place; not reproduced (reviews/701b-device-check.md #1)
    - Open, not reproduced: `Place` already dispatches `FitPanel` on every size pass (`:440`) and `_picture.SizeChanged` does too (`:390`), but nothing hooks a text size change that leaves the shape alone. Resume: reproduce on a device by changing the system font size while the step is open.
  - src/Dino/DinoReader.App/OnboardingListenPage.cs:436 pixel rounding could make the panel's text scroll by a pixel or a line; inferred, not reproduced (reviews/701b-device-check.md #2)
    - Closed (cause clear, not reproduced): the measured words height is rounded up with `Math.Ceiling` in `FitPanel`, so a fraction of a pixel cannot make the text scroll.
  - src/Dino/DinoReader.App/OnboardingVoicePage.cs:279 Windows: a held Enter that left the listen step can press Record on the voice page; not reproduced (reviews/701b-device-check2.md #1)
    - Open, not reproduced: `OnKey` (`:292`) takes any `PickContinue` once the page is the active one and the page has no key-repeat guard. A time guard after `OnAppearing` could break `dino-onboarding-keys`, which presses Enter soon after the page shows; resume: reproduce with a held Enter on the VM first.
  - src/Dino/DinoReader.App/OnboardingVoicePage.cs:89 on layouts that are not paired, Skip is drawn over the record button's row with no width cap, so a long word in a large system font could reach over the button (reviews/701e-high.md #3)
    - Closed: `CapSkip` caps Skip's width to the room beside the record button when the page is not paired (source check in `NewBooksPushTests`; MAUI code, not built here).
  - tests/Dino/DinoReader.Tests/OnboardingShapeTests.cs:76 no row of this test uses a real Windows window size any more (reviews/701e-high.md #4)
    - Closed: two rows with real Windows window sizes (1280x720 and 1024x700, Paired, passing).
  - src/Dino/DinoReader.App/FirstRunPage.xaml.cs:197 in a sideways phone window the first language page is not laid out for about 2 s after start on a Debug emulator. Likely cause, read from code and frames: the page's shell is measured before the first `LayOut`/`Place`. Part E did not change the file (seen on the emulator, not from a review file).
    - Open, likely cause not proven: `OnAppearing` now also calls `LayOut(Width, Height)` so a size that arrived before the page was shown lays out at once; not checked on the emulator. Resume: Debug emulator held sideways, read the first frames.

*Changed while building, part P:*
- The first high review found that the P1 panel fix hid the notify panel while the example alert card was still in it; `OnboardingNotifyPage.cs:212` now reads `shape.Paired || circle > 0 || _card.IsVisible`, so the panel hides only when it would be empty (cf454d983).
- The listen-step language test in `UiUsageTests.cs` was left failing by the `_left` guard added to `ReadIn` (GitHub run 52290044499 failed only on it); its regex is anchored after the guard (c510626f3). The file was added to the Touches line for that.
- P2 stays unticked: three of its findings are still open (listed in *Not yet verified, part P*). P1 is ticked.

### Not yet verified, part P
- [ ] `OnboardingListenPage.cs:444`: no refit of the panel when only the text size changes in place; not reproduced. Change the system font size on a device while the listen step is open.
- [ ] `OnboardingVoicePage.cs:279`: Windows, a held Enter that left the listen step could press Record on the voice page. The held-Enter case was not tested. Reproduce with a held Enter on the VM first.
- [ ] `FirstRunPage.xaml.cs:197`: in a sideways phone window the first language page is not laid out for about 2 s after start. The landscape emulator flow logged `[Layout] slow page=FirstRunPage passes=80 ms=492`; the `LayOut(Width, Height)` call added in `OnAppearing` has not been checked on the emulator for this. Read the first frames on a Debug emulator held sideways.
- [ ] VM `dino-store` fails ("no book in All books has both a free preview and cards in its If you like this one row"): the known part H failure (see *Checked, part H*), not caused by part P.
- The `tools/desktop-vm`, `tools/phone` and `.maestro` changes are covered by no push workflow: they are live once merged, no release needed.

**Checked, part P (2026-12-28, head c510626f3):**
- Tests on the PC: `test-map.mjs run` passed (record `D:/ReadTheStupidText-worktrees/reviews/s750p-tests.json`). GitHub `dinoreader.yml` run 52300789578 succeeded on c510626f3; the earlier run 52290044499 failed only on `UiUsageTests`, fixed in c510626f3.
- Devices, passed: Windows Release build and Android Debug build; emulator flows `onboarding-phone`, `notify-ask-onboarding` and `onboarding-landscape`; VM checks `dino-onboarding`, `dino-onboarding-keys`, `dino-keyboard` and `dino-launch`. VM `dino-store` failed as listed above.
- The `NewBooksPushTests` checks for the MAUI page code read source text only, so they prove the lines exist, not the behaviour (review `s750p-high.md` #3).

**Analytics, part P:** none new: Enter as Continue on the listen step now counts the existing `Continue` tap through `UiUsage.Tap(UiControls.Continue)` (`OnboardingListenPage.cs:670`).

**Review, part P:** `reviews/s750p-high.md` (high, 1 important, fixed in cf454d983), `reviews/s750p-medium.md` (fix check, 0 important) and `reviews/s750p-medium-b3.md` (medium on c510626f3, 0 important); small findings listed and not fixed, see *From review, part P*.

**Q. The first-use tour (Slice 701 parts D, E, F)**
**Touches, part Q:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/TourSession.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/TourOverlay.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/TourOverlay.Wide.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs` (under 20 lines), `src/Dino/DinoReader.Core/TourSteps.cs` (under 20 lines), `src/Dino/DinoReader.Core/TourGeometry.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `tools/desktop-vm/checks/dino-old-user-tour.ps1` (under 20 lines), `docs/plan/slices/701-dino-onboarding-redesign.md` (under 20 lines), `src/Dino/DinoReader.Core/TourLockHold.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TourSessionTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourUsageAndRemovalTests.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfOrderGrid.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourWideLayout.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfReorderView.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShelfOrderTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/TourWideLayoutTests.cs` (under 20 lines)
**Second claim, part Q (after PR #2694):** only what #2694 left: the Reorder cells during the Duo tour, and `dino-old-user-tour.ps1` pressing the tab keys at the wrong tour step.
**Analytics, part Q:** none: fixes to an existing tour; the `tour_step` and `free_book` counts only move to when the layer shows, no new event.
**Waits for:** none

- [x] **Q1.** Slice 701 parts D, E and F:
  - src/Dino/DinoReader.App/GalleryPage.xaml.cs:1514 Windows: Ctrl+Tab and Ctrl+1 to 4 still switch tab under the layer, so T1 is left (reviews/701d-high.md #2)
    - Built: `HandleCornerKey` asks Core `TourSteps.TabKeyAllowed` first; under the layer only the step's own tab key acts (T1 Store, T2 Books, T3 Playlists, T4 Settings, T5 none). Tests in `TourSessionTests.cs`. No Ctrl+Tab action exists in `DinoKeyAction`, so none is routed here.
  - src/Dino/DinoReader.App/GalleryPage.xaml.cs:728 a lock press at T5 with no layer up, or while another action is running, ends the tour (reviews/701d-high.md #3)
    - Built: `TourSession.LockPressed(busy)` ends the tour only through Core `TourSteps.LockEndsTour` (T5, layer up, `_busy` not busy); otherwise the lock still locks and the tour stays at T5. Tested.
  - src/Dino/DinoReader.App/Tour/TourSession.cs:40 `tour_step` is counted before the step's layer shows (reviews/701d-high.md #5)
    - Built: no count at `BeginAfterSetup`, `BeginForOldInstall` or `Tapped`; `CountOnce(now)` runs only in the placed branch of `EvaluateCore`, with the existing event names. Source-order tests.
  - src/Dino/DinoReader.App/Tour/TourSession.cs:1 `TourSession`, `TourLock` and `TourOverlay` have no unit tests (reviews/701d-high.md #6)
    - Built: Core rules tested in `TourSessionTests.cs` (`LockEndsTour`, `TabKeyAllowed`, `Bridges`, `Between`, resets); the session and `TourOverlay` are MAUI code and keep source-order checks (cannot run on Linux). `TourLock` is a thin wrapper over the tested `TourLockHold`.
  - src/Dino/DinoReader.App/Tour/TourSession.cs:244 the Store is pulled for a free book only once per run, with no hint afterwards (reviews/701d-medium.md #2)
    - Built: `OnLocked` resets `Pulls`, so each grown-up unlock brings the Store forward once. No hint was added (no copy or mock exists for one): left as a small gap.
  - src/Dino/DinoReader.App/Tour/TourSession.cs:291 after backoff the ring can be up to 5 s late (reviews/701d-medium.md #3)
    - Built: `Changed()` replaces a look waiting on a back-off with a quick one (`_pollGeneration`).
  - src/Dino/DinoReader.Core/TourSteps.cs:179 T1's baseline is never reset outside the test rewind (reviews/701d-medium.md #4)
    - Built: `FreeBook.Reset()` at a tour's begin and at every lock.
  - src/Dino/DinoReader.App/Tour/TourSession.cs:205 after setup and between steps the lock hold drops for one poll (reviews/701d-check.md #1)
    - Built: new `TourSurface.Between` bridges the first quick looks (`TourPoll.Bridges`) after setup and after a tapped step; it ends with the first measured layer, a block, a lock or an error. Setup's own hold is kept for the same looks.
  - src/Dino/DinoReader.App/Tour/TourOverlay.cs:123 a screen reader may announce a pop-up not yet shown, then stay silent when it shows (reviews/701d-check.md #2)
    - Built: `SetWords` only stores the words; `Place` announces them after `SetShown(true)`; a pop-up that did not show is announced when it does.
  - src/Dino/DinoReader.App/Tour/TourSession.cs:12 comments still say the layer is removed (also `src/Dino/DinoReader.App/CLAUDE.md`) (reviews/701d-check.md #3)
    - Built: comments in `TourSession.cs` and `src/Dino/DinoReader.App/CLAUDE.md` now say the layer's parts are hidden and the layer leaves the page only with the page or an error.
  - src/Dino/DinoReader.Core/TourGeometry.cs:108 "0:30" may clip at a large system text size (reviews/701d-check2.md #2)
    - Built: the chip's label has `FontAutoScalingEnabled = false` (the chip is a picture as wide as the real one). Not seen on a device: needs a large-text check.
  - src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:51 the tour begins after the question with no second check that the shelf is still unlocked, so a lock right after the answer saves T1 and counts `free_book` with nothing shown (reviews/701f-high.md #1)
    - Built: `BeginOldInstallTourAsync` checks `_mode.IsGrownUp` again before `BeginForOldInstall`, so a lock after the answer saves and counts nothing; the free-book count is also moved to when the layer shows.
  - src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:40 if a modal stays up past the shelf wait (about 4.8 s), the tour is not offered again until a lock and a new unlock (reviews/701f-high.md #2)
    - Built: `ShelfIsFreeAsync` waits for as long as the shelf stays unlocked (no 12-try limit).
  - src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:31 `RunUnlockStepsAsync` is about 32 lines and does more than one thing (reviews/701f-high.md #3)
    - Built: the tour start is its own method; `RunUnlockStepsAsync` is under 30 lines.
  - docs/plan/slices/701-dino-onboarding-redesign.md:417 the order of question, tour and lock close is unit-tested only by source-text checks; the Android and iPhone flows have run since the review, the Windows check has not (reviews/701f-high.md #4)
    - Closed by the device flows: the Android, iPhone and Windows flows have now run. The unit tests still check the order only by source text (listed under *Small review findings (not fixed)*).
    - Verified 2026-12-28 12:46Z on the Windows VM: `dino-old-user-tour` PASS (tour reset, gate passed, T1 title found at the first unlock), with `dino-launch`, `dino-onboarding` and `dino-onboarding-keys` PASS (log D:\ReadTheStupidText-worktrees\reviews\vm-750q\run.log).
  - src/Dino/DinoReader.App/Tour/TourOverlay.Wide.cs:109 `LogPlaced` builds its log line on every layout pass, also in release builds where nothing records it (reviews/701e-high.md #5)
    - Built: `LogPlaced` and its `_placedLine` are `#if DEBUG`, as the other test-hook markers.
    - Batch 3: its test in `TourSessionTests.cs` builds the searched marker from two parts, so the Windows-only guard no longer counts that file.
  - src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs:23 during the Duo tour the Reorder layer's cells sit about 23 px off the covers; no tour step opens Reorder (reviews/701e-medium.md #1)
    - Built (second claim): `ShelfOrderGrid` takes an optional `FoldGap` (replaces `GapX` between the two middle columns, honoured in `Origin`, `SlotAt` and `Fit`; none = unchanged); `ShelfReorderView` passes `ShelfGeometry.FoldGap` through `FitGrid` and `WholeDp`; `TourReorder` returns `PairedShelf`. `DuoReorder` (outside the tour) and `TourWideLayout.Shelf` are unchanged. Tests in `ShelfOrderTests` and `TourWideLayoutTests`. The Duo emulator measurement of the cells against the covers has not run: see *Not yet verified, part Q*.
  - src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs:46 a tile whose book is not found keeps its fold padding until it is bound again (reviews/701e-medium.md #2)
    - Built: a tile whose book is not found gets its padding back to none.
  - tools/desktop-vm/checks/dino-old-user-tour.ps1:4 its comment says `dino-onboarding-keys` leaves the tour done; it now leaves it at T1 (reviews/701e-merge.md #2)
    - Built: the comment now says `dino-onboarding-keys` leaves the tour at T1. Not run (VM).
    - Batch 3: the check now waits for the T1 title (`Wait-TourTitle`), not the card's `TourCard` id, which Windows does not expose. Ran on the VM 2026-12-28: PASS.
    - Second claim: it now also presses Ctrl+Tab, Ctrl+1, 2 and 4 at T1; PASS on the Windows VM 2026-12-28 16:35Z.

### Not yet verified, part Q
- [x] [session] Windows VM: Ctrl+Tab and Ctrl+1 to 4 pressed at the wrong tour step are ignored (`TabKeyAllowed`; unit-tested in Core; ran 2026-12-28 16:35Z, `dino-old-user-tour` PASS, "4 wrong tab keys ignored at T1 (Ctrl+Tab, Ctrl+1 (Books), Ctrl+2 (Playlists), Ctrl+4 (Settings))", log `D:/ReadTheStupidText-worktrees/reviews/vm-750q-2/run.log`). Limits: the app has no Ctrl+Tab action, so that press proves only that T1 and the Store survive it; the check itself has no positive control (`dino-onboarding`, in the same run, reports Ctrl+2 and Ctrl+4 used at their own steps).
- [ ] [session] Windows VM: a lock press at T5 with no layer up, and with a busy action running, leaves the tour at T5 and the shelf still locks (`LockEndsTour`; unit-tested in Core only, no flow does it: no `tour.request` mode, `done`, `reset`, `step1` to `step5` or `state` (`src/Dino/DinoReader.App/Testing/TourHook.cs:8`), takes the layer down at T5 or starts a busy action).
- [ ] [phone] The chip's "0:30" at a large system text size is not clipped (`FontAutoScalingEnabled = false`; no large-text check has run).
- [ ] [session] Surface Duo emulator: during the tour the Reorder layer's cells lie on the covers (unit-tested in Core only; no scripted flow opens Reorder during the Duo tour).

**R. The shop's story language (Slice 698 parts A, B) and Store page stalls (Slice 672)**
**Touches, part R:** `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfHeader.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShopStoryLanguage.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/DeferredChildrenTests.cs` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `.maestro/dino/dino-store-story-language.yaml` (under 20 lines), `.maestro/dino/ios-store-story-language.yaml` (under 20 lines)
**Waits for:** none

- [ ] **R1.** Slice 698 part A:
  - `src/Dino/DinoReader.App/StorePage.xaml.cs:83` `ShopContentLanguage` reads `Preferences` on each property read (reviews/s698a-high.md #6)
  - `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:158` `BookInfo` and `BookLanguages` take direction only from the global handler (reviews/s698a-check.md #1)
  - `tools/emulator/screenshot-frames.json:136` the three new frames' board names (Home_fa, All_fa, Book_fa) were not checked against the mock file names (reviews/s698a-medium.md #1)
  - `.maestro/dino/dino-store-story-language.yaml:103` the final English check assumes the live catalogue still lists the three pigs title (reviews/s698a-medium.md #2)
  - `src/Dino/DinoReader.App/Store/StorePage.Shape.cs:144` the author line keeps 13.5 on every size class, while the lines under it are resized (reviews/s698a2-medium.md #1)
  - `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:34` `ShopStoryLanguage.TextOf` is used by tests only, so the Farsi title, credits and about tests do not run the code the app reads them with, and "button and price labels stay English" is checked by source lines only (reviews/s698a2-medium.md #2)
  - `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:170` the book page author line hides when the story language has no credits, while the card falls back to the book's own language (reviews/s698a2-medium.md #3)
  - `.maestro/dino/dino-store-story-language.yaml:1` and `.maestro/dino/ios-store-story-language.yaml:1` the flow header says the shop has no language button, although the header shows a flag button (part A brief, no findings file)
  - "Prices couldn't load" shows on the dev app (no store products; not checked) (part A brief, no findings file)
- [ ] **R2.** Slice 698 part B:
  - tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:192 B5 stays unticked: no test runs a switch updating each page and the shelf or a restart keeping the pick, and the page wiring is checked on source text (reviews/s698b-high.md #2)
  - src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs:81 a menu pick of the language already shown records no `shop_language_pick` (reviews/s698b-high.md #4)
  - src/Dino/DinoReader.App/StorePage.xaml.cs:84 `ShopText` builds a full `BookText` on every `Title` and `Credits` read (reviews/s698b-high.md #6)
  - src/Dino/DinoReader.Core/ShopStoryLanguage.cs:33 the "app text stays in the app language" test cannot fail on a real regression (reviews/s698b-medium.md #1)
  - src/Dino/DinoReader.App/ShelfHeader.cs:362 on the Store home the title fit still reserves the shelf button's width, so the wider shop button can be squeezed on a narrow phone; not seen on a device (reviews/s698b-check.md #1)
  - src/Dino/DinoReader.App/StorePage.xaml.cs:1213 unfolding with a book page open leaves the two-pane home's own button hidden until the book page is backed out (reviews/s698b-check.md #2)
  - src/Dino/DinoReader.App/GalleryPage.xaml.cs:161 the shelf's flag tap counts no `UiControls.Language` (`origin/main` behaves the same) (cloud review on PR #2563, medium at `e34e9d199`, #3)
  - src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs:56 `ApplyShopLanguageButtons` sets the home button twice per call (same PR #2563 review, #5)
  - src/Dino/DinoReader.App/ShelfHeader.cs:205 `ApplyFlagShape` sets the shelf colour on every non-shop apply, safe today (same PR #2563 review, #6)
  - src/Dino/DinoReader.App/GalleryPage.xaml.cs:1334 `ApplyBarHeaderRow` re-runs `ApplyLanguageButton` on every pass, idempotent (same PR #2563 review, #7)
  - .maestro/dino/ios-store-story-language.yaml the flow title regex was unverified on a device; the Android flow has since passed on the emulator, the iOS one has not run (same PR #2563 review, #8)
  - .maestro/dino/helpers/open-store-book.yaml the fast scroll in All books can jump past a card; two of seven emulator runs stopped there (likely, not proven; no app fault seen)
- [ ] **R3.** Slice 672 (Store page stalls):
  - `StorePage.xaml.cs:487`: the handler cost now falls on the main thread at the first tap of All books, the book page, the filter sheet or Plus, with no loading state; fine only if each page stays under 500 ms, unmeasured (reviews/s672-2-high.md)
  - `StorePage.xaml.cs:451`: `ApplyBoldTree(this)` runs before `DeferHiddenPages`; the show paths re-apply it only to some pages, so static bold words elsewhere (e.g. AllBooksPage's Back button and count label) may keep their first-pass font; not confirmed (reviews/s672-2-high.md)
  - `DeferredChildrenTests.cs:30`: the tests cover only the pure index rule, not where a page lands next to the wait overlay or PaneLine (reviews/s672-2-high.md)

**S. Shop language, rest, and shelf layout on the iPhone Duo (Slices 698 part B, 714)**
**Touches, part S:** `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryLanguages.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoryPick.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs` (under 20 lines), `.maestro/dino/helpers/open-store-book.yaml` (under 20 lines), `src/Dino/DinoReader.App/TileOverlay.xaml` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfEdges.cs` (under 20 lines), `src/Dino/DinoReader.App/StoryLanguageButton.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/Folding/IosFoldAdapter.cs` (under 20 lines), `src/Dino/DinoReader.Core/ShelfTitleRules.cs` (under 20 lines)
**Waits for:** R (same files)

- [ ] **S1.** Slice 698 part B, rest:
  - src/Dino/DinoReader.App/ReadingPage.xaml.cs the tablet's `SideTitle` takes no script font, so a Farsi title there would likely draw in a system font (not seen on a device; predates this part) (reviews/s698b-medium2.md #1)
  - src/Dino/DinoReader.App/Store/StorePage.Shape.cs:85 `ApplyHomeSizes` redraws the home without bolding it, so headings likely lose bold after a fold or resize; read from code, same on `origin/main` (part B brief, no findings file)
  - Farsi card titles look lighter than the bold English ones: seen on the emulator, not compared with the board (part B brief, no findings file)
  - The Windows VM run of the dino-store check failed at the store-fake redraw ("no book in All books has both a free preview and cards in its If you like this one row"); not confirmed whether `main` does the same (part B brief, no findings file); seen again in the part H run of 2026-12-27, likely cause and evidence under *Checked, part H*: the shop in the VM has no paid book off the shelf, so no preview button
  - tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:427 the wiring between `StoryLanguages` and `StoryPick` is checked by text only, not that the read, write and remove lambdas all use `PickKey` (reviews/s698b-2-high.md #1)
  - tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:435 the source check asserts exact text, so a parameter rename or a method-group subscription fails it with no behaviour change (reviews/s698b-2-high.md #2)
  - src/Dino/DinoReader.App/StoryLanguages.cs:21 `Current()` and `Rules.Current()` mean different things and read alike; rename the field or the `StoryPick` method (reviews/s698b-2-high.md #4)
  - src/Dino/DinoReader.Core/StoryPick.cs:15 the constructor takes four delegates with no null checks (reviews/s698b-2-high.md #5)
  - .maestro/dino/helpers/open-store-book.yaml:57 the new `when: notVisible` guard waits about 6 s on every passing call (43 calls in 25 flows); a bare UP `scrollUntilVisible` should not (reviews/s698b-2-flowfix.md #1)
  - .maestro/dino/helpers/open-store-book.yaml:54 a title swiped off by the centring costs the full 60 s before the UP scroll starts, and a missing title fails after about 120 s (reviews/s698b-2-flowfix.md #2)
- [ ] **S2.** Slice 714 (shelf layout on the iPhone Duo, store pictures from the phone shelf):
  - src/Dino/DinoReader.App/TileOverlay.xaml:38 the four menu-circle resources have no default in XAML (reviews/s714-high.md #2)
  - dino-marketing store-listings/screenshots/dino/phone/store-dino-phone-6-ages.png:1 menu dots cover part of two book titles on the two column phone shelf (reviews/s714-dm-medium.md #3)
  - dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 white menu circles cover the ends of printed titles on the covers (reviews/s714-dm-high.md #4)
  - dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 beside "My stories" is a pill holding only a lock icon (reviews/s714-dm-high.md #5)
  - src/Dino/DinoReader.App/GalleryPage.xaml.cs:1302 every tab switch on the closed Duo resizes the hidden covers list by about 84 pt (reviews/s714-full-high.md #3)
  - src/Dino/DinoReader.App/ShelfEdges.cs:19 `Apply(root, false)` clears any layout equal to None, not only the ones it set (reviews/s714-full-high.md #4)
  - src/Dino/DinoReader.App/StoryLanguageButton.cs:364 the flag pill's chevron stroke and ring strength differ from mock F (reviews/s714-full-check.md #2)
  - src/Dino/DinoReader.App/Platforms/iOS/Folding/IosFoldAdapter.cs:41 the window is compared with the app's main display, not with the screen the scene is on (reviews/s714-full-check2.md #1)
  - src/Dino/DinoReader.App/Platforms/iOS/Folding/IosFoldAdapter.cs:26 a window that turns into a non-foldable shape keeps the last published `FillsDisplay` (reviews/s714-full-check2.md #2)
  - src/Dino/DinoReader.App/GalleryPage.xaml.cs:2808 the Debug `[Fold] insets` line lost the space before `header=` (reviews/s714-full-check2.md #3)
  - src/Dino/DinoReader.Core/ShelfTitleRules.cs:190 a space was lost in the `ShelfSizes` doc comment (`for one<see cref`) (reviews/s714-high.md #4)

**T. Languages, Hindi, Turkish and add-a-language checks**
**Touches, part T:** `.github/workflows/dinoreader.yml` (under 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/OnboardingPairedTests.cs` (under 20 lines), `src/Dino/DinoReader.App/LockBar.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (under 20 lines), `src/Dino/DinoReader.Core/HindiNames.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.hi.resx` (under 20 lines), `src/Dino/DinoReader.Core/UiLanguage.cs` (under 20 lines), `src/Dino/DinoReader.Core/TurkishRules.cs` (under 20 lines), `src/Dino/DinoReader.Core/CLAUDE.md` (under 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/AudioPackWaitTests.cs` (under 20 lines), `README.md` (under 20 lines), `worker/catalogue.test.mjs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `src/Dino/DinoReader.App/OnboardingPairedParts.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/CornerTabs.Stacked.cs` (under 20 lines), `src/Dino/DinoReader.Core/LabelFit.cs` (new, under 40 lines), `worker/sonos-link.ts` (1 line), `.github/workflows/tests.yml` (2 lines), `.github/scripts/ship-targets.test.mjs` (1 line), `tests/Dino/DinoReader.Tests/StoreCatalogLanguageLimitTests.cs` (under 40 lines), `tests/Dino/DinoReader.Tests/HindiSpeakerTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/ClosingQuoteSentenceTests.cs` (new, under 40 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines)
**Waits for:** none

- [ ] **T1.** Slice 664 (Hindi, 22 languages), Slice 717 and add-dino-language:
  - **Why T1 is still open:** only the Hindi names change (`HindiNames.cs`, `HindiSpeakerTests.cs`, the two `HindiNames.cs` lines below) is left. It was taken out of PR #2703 because it changes a file `check-reader-schema.mjs` guards and needs a `reader-schema-ok:` line in its commit (Hindi names are read only for a story written in Hindi, and all 23 store books are written in English, read live 2026-12-28; `ReaderSchema.Version` is not raised). It comes next as its own small pull request of part T; the change is in commit a229710cc. Two points for that pull request, from the cloud review of ee1108d9 (PR #2703 comment), line numbers as in a229710cc:
    - `HindiNames.cs:164`: the "having done" trim drops any trailing word ending in कर, names too (शंकर, भास्कर, प्रभाकर).
    - `HindiNames.cs:166`: the "while doing" rule drops the word before a name when it ends in ता, ती or ते, which also matches names and nouns (सीता, माता).
  - src/Dino/DinoReader.App/LockBar.cs:100 `FontFamily = DinoFonts.Ui` keeps Hindi text off the bundled Noto, so the system font draws it; also LockBar.cs:102, OnboardingListenPage, OnboardingNotifyPage, OnboardingSteps, OnboardingSteps.Languages, OnboardingVoicePage and PackRepairCard; Korean has the same gap (reviews/664g-high.md #4)
    - Built in part: `LockBar.cs` (`ShowHint`, `ShowToast`) and `OnboardingPairedParts.cs` (`Words`, the logo name) now take `DinoFonts.ForText(text, DinoFonts.Ui)`, so Hindi and Korean use the bundled Noto. No single place chooses the font (`DinoFonts.Ui` is a constant), so each label sets it with its text. `PackRepairCard.cs:122` and `:129` already did; `OnboardingListenPage.cs:291` already did. Also built: `OnboardingNotifyPage.cs` (`_note` with its text, `CardText`, `TextButton`), `OnboardingVoicePage.cs` (`_privacy`, both places that set it) and `OnboardingSteps.Languages.cs` (`_body` with its text, `LanguageButtonGrid.Heading`); `OnboardingPairedTests` pins each line. Not built here: the Android, iOS and Windows draw.
  - src/Dino/DinoReader.Core/HindiNames.cs:161 a new name in "टिंकू हँसकर बोला", "काँव-काँव करता कौआ बोला", "टिंकू तो बोला" or "टिंकू फिर से बोला" still gets the previous character's voice, and "शेर आया और दहाड़ा फिर बोला" gives nobody; accepted by the coordinator (reviews/664g-check2.md #2)
    - For the Hindi pull request (see the top of T1). The change: `IsNewName` drops a trailing "having done" word (हँसकर) and a name after a "while doing" word (काँव-काँव करता कौआ); `SubjectOf` reads `और X तो` and `और X फिर से` as a stressed new name (`HindiNames.cs`). New cases in `HindiSpeakerTests` (3 + 1 give nobody; `शेर आया और दहाड़ा फिर बोला` already gave the lion, now pinned); every older case in `HindiSpeakerTests` still passes.
  - src/Dino/DinoReader.Core/HindiNames.cs:376 missing space in `&&!key.EndsWith`; the findings file's Outcome says fixed, but the line still has it (reviews/664g-check2.md #3)
    - For the Hindi pull request (see the top of T1). The change adds the space.
  - Noto Sans Devanagari has no Latin letters, so the system font draws them (noted in reviews/664g-high.md, not a numbered finding)
    - Closed with evidence: `DinoFonts.ForText` (`DinoFonts.cs:26`) picks Noto Sans Devanagari for any text that holds Devanagari, so a Latin word inside it is drawn by that font file's fallback (the system font); nothing in code is wrong and a font file change is outside this slice.
  - a closing quote after a sentence end goes to the next phrase, in every language (from the build, not a numbered finding; not read in the code)
    - Not real in the splitter: `StorySentences.EndAt` takes the closing quote marks into the sentence (`while IsClosingQuote`), shown for en, fr and de by `ClosingQuoteSentenceTests`. In an uncased script (Hindi, Farsi, Japanese, Chinese) a quote followed by words stays in one box on purpose (`StorySentences` summary, `AttributionFollows`); changing it would change how shipped books split and which clip a piece finds, so it is left.
  - src/Dino/DinoReader.App/Resources/Strings/AppResources.hi.resx:132 character names before की are not in the oblique form (also lines 126, 136 and 254) (from the build, not a numbered finding)
    - Closed with evidence, nothing changed: no line of `AppResources.hi.resx` holds a character name before की, का or के (the names before a postposition are `Dino`, `Sonos`, `Google Play`, `App Store`, `Microsoft Store`, which do not change in the oblique); lines 126, 132, 136 and 254 are `Settings_RedeemLine_Google`, `Corner_TabBooks`, `Cover_Waiting`, `Update_Body`. The numbers in the finding are from an older file.
  - src/Dino/DinoReader.Core/UiLanguage.cs:6 (also :14, :23) comments keep the old count "fifteen"; also worker/CLAUDE.md, .claude/agents/dino-story-writer.md:3 and worker/sonos-link.ts:41 (reviews/664h-medium.md #5)
    - Built: `UiLanguage.cs` (:6, :7, :14, :23) and `worker/sonos-link.ts:41` say no number. `worker/CLAUDE.md` and `.claude/agents/dino-story-writer.md:3` hold no "fifteen" any more (grep).
  - reviews/664h-index-after-release.patch no longer applies at site/dino/index.html:160; the lines are written out in step a of After the release with Hindi (part H) - small (reviews/664h-check.md #2)
    - Closed, nothing edited: `site/dino/index.html` is not changed here (told not to). Whether it still needs the lines of step a is for the owner when the release page is next touched; the patch file is on the owner's PC, not in the repository.
  - README.md:29 says the live app works in 22 languages, ahead of the release - small (reviews/664h-check.md #3)
    - Closed with evidence: `git ls-tree -r dino-v1.150.12` (and .13, .14) holds `AppResources.hi.resx`, so Hindi has been released and "22 languages" is true today. Nothing changed.
  - README.md:29 "It ships four starter stories" is wrong, a release build bundles no book (predates this diff) - small (reviews/664h-check.md #4)
    - Closed with evidence: README.md:29 now says "No book ships inside the app". Nothing changed.
  - `StoreClient.cs:417`: the B4 trace leaves out one edge: a failed try with no recorded listed version is retried at the hourly tick or at once on opening the book (Slice 717).
    - Closed: the edge is real and the code is right. A failed try with no recorded `ListedVersion` is due again at the next hourly tick (`PackRepairDue.IsDue`, `PackRepairDue.cs:25-42`: `now - LastAttemptUtc >= Interval`) or at once when the book is opened (`PackRepair.OnBookOpened` forces the try); only a changed listed version, a first try or an offline try with the network back is due sooner. No code change; written here in place of the 717 trace.
  - `.claude/test-map.json:151`: a change to only `worker/stories.ts` does not pick `StoreCatalogLanguageLimitTests`, which compares the app limit with the Worker limit (Slice 717).
    - Built: a line for `worker/stories.ts` in `.claude/test-map.json` running `dino-shelf` and `dino-packs` (the groups that hold the class) and `worker-node`.
  - `StoreCatalogLanguageLimitTests.cs:1`: no test asserts `languagesCut` above 0 (the cut branches at `StoreCatalog.cs:251` and `:330`) (Slice 717).
    - Closed with evidence: the cut branches (`StoreCatalog.cs:262` and `:365`) test the number of KEPT languages, which are filed by canonical code, so at most 22 can be kept against a limit of 50: no input reaches `languagesCut > 0`. Tests added that pin it (`Regional_spellings_...`, `The_limits_hold_every_app_language_...`) and fail if a limit goes below the language count.
  - worker/catalogue.test.mjs:10 the test's own copy of the 21 codes still lists `ko` after `uk` (compared after `.sort()`, so it still passes) (reviews/s717c-medium.md #1)
    - Built: `ko` now follows `tr` as in the `AppLanguage` enum, and the comment names no count.
  - tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:35 a new speaker-first language gets no speaker check, although SKILL.md:72 calls this test "the whole speaker check" (reviews/add-language-medium.md #3)
    - Built: a speaker-first language (fa, ar) is compared by the number of lines per voice (`CountsPerVoice`, with its own test); the narrator's lines are not counted, only that the narrator is there, because a tag with an action is two narrator clips (`reviews/s750t-high-2.md` #1). The class passed 5/5 on the PC with the books linked.
  - .claude/test-map.json:167 the voice check does not run on a PR that only moves the book pin (`content.lock`) (reviews/add-language-medium.md #4)
    - Built: the class is added to the `dino-content` filter in `.github/workflows/tests.yml` and to `ship-targets.test.mjs`, and the same filter is in the `dino-content` command of `.claude/test-map.json` and in `tools/test-test-targets.ps1` (`reviews/s750t-high-2.md` #2).
  - tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:37 a missing audio manifest is skipped silently; `compared > 0` is met by the older languages alone (reviews/add-language-medium.md #5)
    - Built: a language with no manifest in a book that has English audio fails the test, apart from the empty named sets `LanguagesWithoutAudio` and `BooksWithoutAudio`. With no book files at all the test fails as before. Run with the books on the PC: the class passed 5/5.
  - tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:19 the "no new parser" guard compares only `SpeechVerbs`, although SKILL.md:21 says the test fails a new parser (reviews/add-language-medium.md #6)
    - Built: `RuleDifferences` compares every property of `LanguageRules` with English, allowing only the script and the quote marks; it has its own test and the 21 listed languages still pass.
  - src/Dino/DinoReader.Core/CLAUDE.md:14 broken sentence left by the rewrite: "Also, and every shipped book needs a translation table" (reviews/add-language-medium.md #7)
    - Built: the sentence reads "Every shipped book also needs a translation table".
  - tests/Dino/DinoReader.Tests/AudioPackWaitTests.cs:129 `CancelOrLeave_EndsAHeldRead(Cancelled)` failed once in a full dino-tests run under load (`MissesPack` True), 35/35 passed when the class ran alone, 2026-12-24; not from this change
    - Built: the race is in the test, not the app. `PackWaiter` ends a Cancel with `MissesPack = now.Decision != Read` (`PackWait.cs:152`) where `now` is the last look; the test cancelled after a fixed 100 ms, which under load could come before the loop's own 5 ms pause had looked again. The test now waits until the waiter has looked three times (bounded by `Patience`), no longer sleep. 38 of 38 pass.
- [x] **T2.** Slice 704 part E (Turkish, corner tabs):
  - tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:12 the tests only check that the source text holds the call strings and the formula, so they cannot fail on wrong behaviour; a pure Core helper for the shrink size would give a real test (reviews/s704e-high.md #1)
    - Built: `DinoReader.Core/LabelFit.SizeFor` holds the shrink; `CornerTabs.FitBarLabel` and `FitStackedLabel` call it; tests of the numbers replace the formula grep.
  - src/Dino/DinoReader.App/CornerTabs.cs:94 the shrink has no lower limit, so a long word in a narrow column can get very small (reviews/s704e-high.md #2)
    - Built: floor of `LabelFit.FloorShare` (0.75) of the full size, below it the label's tail truncation applies; a label that fits is unchanged (tests).
  - src/Dino/DinoReader.App/CornerTabs.cs:84 `FitBarLabel` reads and sets `FontSize` without the "Grid only while Handler is attached" guard the app `CLAUDE.md` asks of `CornerTabs`; harmless (reviews/s704e-high.md #3)
    - Built: `FitBarLabel` returns while `Handler` is null and `HandlerChanged` fits every label (`FitAllBarLabels`). Not built here: the MAUI draw.
  - tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs:158 the E3 test only greps `GalleryPage.xaml.cs` for the call text, so it cannot fail on behaviour (reviews/s704e-high.md #4)
    - Built: the page's offline body comes from `SubscriptionAccess.OfflineBody(template, lockDate, culture)` (Core), tested for Turkish and English; one source check stays only to pin that the page calls it.
  - tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs:134 `new CultureInfo("crh")` is not a defined culture on every Windows version and can throw there (reviews/s704e-high.md #5)
    - Built: the test culture is built on "en" and answers `TwoLetterISOLanguageName` as "az" or "crh", so no machine culture is needed.
  - src/Dino/DinoReader.Core/TurkishRules.cs:70 a speaker followed by a listener that is not in the first-name list ("dedi Pip Zeki'ye") still gets no speaker, the same silent miss as before (reviews/s704e-high.md #6)
    - Left, with the reason: "dedi Pip Tavuk'a" and "dedi Kırmızı Tavuk'a" (an existing test, no speaker) have the same shape, a capitalised word, then a capitalised name with an apostrophe dative; only a list of adjectives and titles tells them apart, and the first-name list is what the rule uses now. No safe rule exists; every existing Turkish case is unchanged.

*Built, part T (2026-12-28):* two cloud runs (heads ee1108d9 and c7252a350), finished on the PC at e5bb5642a. T2 is done; T1 is open for the Hindi names change only.

*Analytics, part T:* none: layout, font and test changes only, no new event.

### Not yet verified, part T

- [ ] `[phone]` Android: Hindi and Korean text draws in the bundled Noto, not the system font. Seen on the emulator (Debug, 2026-12-28): Hindi and Korean text drew with no empty boxes in the lock toast and the shelf title, and in the Korean lock hint, but a picture cannot tell the bundled Noto from the system font. Not reached: the Hindi lock hint, the `hi-language-onboarding-read` flow (cut by the 10-minute cap twice) and the paired onboarding pages with their logo name.
- [ ] `[session]` iOS and Windows: the same Hindi and Korean texts (lock hint, lock toast, paired onboarding pages, logo name) draw in the bundled Noto. Not run.
- [x] `[phone]` the bottom bar's labels on a 320 dp phone at a large font scale: PASS on the Android emulator (Debug, 2026-12-28) in Turkish at font scale 1.3 and in German at 1.3 and 2.0: long labels shrink to about 0.75, then are cut with "...", with no overlap. Turkish at 2.0 was not captured. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s750t-device/`.
- [x] `[pc]` `TranslationOnlyLanguageTests.EveryTranslationSpeaksEachLineInTheEnglishVoice` with the books pulled (the cloud has no `content/dino`): the class passed 5/5 on the PC with the books linked.

**U. The agent board plugin (another repo)**
**Touches, part U:** `docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md` (under 20 lines); the code is all in another repo, the agent-board plugin, and the items name its files
**Waits for:** none

- [x] **U1.** Slice 715 (helper board reports):
  - plugin/scripts/hooks/session-done.mjs:319 outside an orchestrator session, a brief with `Board parent:` for another card and no `Board step:` still gets the row id, so its steps can be refused (reviews/s715-check.md #1)
  - plugin/scripts/report-progress.test.mjs:184 two test names cite "Slice 715" in the public repo (reviews/s715-check.md #2)
  - plugin/scripts/report-progress.mjs:841 on a board with no projects list, the raw key prefix is sent as the project (reviews/s715-check.md #3)
  - src/domain/steps.ts:638 there before this slice: a report under a step replaces other helpers' rows there (reviews/s715-high.md #1)
  - plugin/scripts/report-progress.mjs:839 `--key` still needs a git folder and the docs do not say so (reviews/s715-high.md #2)
  - Merged and live: all five findings are in agent-progress-board Slice 96, PR [#326](https://github.com/ashkansirous/agent-progress-board/pull/326). Owner, 2026-12-27: "Progress board fix is on you."; the session merged it (28e92a5), Workers Builds deploy success.

**For the index pass:** `plan.md`, the *Outstanding work* line "Dino iPhone Duo store pictures have no Hindi set": the outer set has Hindi since 2026-12-27 (`elinsoft-ltd/dino-marketing` PR #30); only `iphone-duo-inner-captioned` still has none. A6 to A8 are done; this slice's row stays open (parts B to U).

**For the index pass (part F):** `plan.md`, the Slice 750 row: part F is built (PR #2647) and the row still names only PR #2633; it stays `in progress` (A6 to A8, parts B to E and G to U).

**For the index pass (part U):** `plan.md`, the Slice 750 row: part U is merged and live (agent-progress-board PR #326, 28e92a5, 2026-12-27); the row stays `in progress` for its other open parts.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s750-medium.md` (batch 1, 0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s750-b2-high.md` (batch 2, 2 important, both fixed)
- `D:/ReadTheStupidText-worktrees/reviews/s750-b2-medium.md` (fix check, 0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s750-b3-medium.md` (the unused variable GitHub's actionlint named, 0 important)
- Pictures, `elinsoft-ltd/dino-marketing` PR #30 (merged 2026-12-27): `D:/ReadTheStupidText-worktrees/reviews/s750-marketing-medium.md` (0 important) and `s750-marketing-high.md` (0 important, 3 small)
- Part F: `D:/ReadTheStupidText-worktrees/reviews/s750f-high.md` (0 important, 9 small), `D:/ReadTheStupidText-worktrees/reviews/s750f-content-medium.md` (0 findings), `D:/ReadTheStupidText-worktrees/reviews/s750f-content-high.md` (0 important, 1 small), `D:/ReadTheStupidText-worktrees/reviews/s750f-fixes-medium.md` (0 findings)
- Part F tests: `test-map.mjs run` exit 0 on 76e6b9ad1 (record `D:/ReadTheStupidText-worktrees/reviews/s750f-tests.json`), 17 groups on GitHub and `scripts-node-owner` on the PC
- `D:/ReadTheStupidText-worktrees/reviews/rtst-750g-high.md` (part G: high, in the cloud, at 158836ab2, 1 important: `first-run-voice.ps1`'s inconclusive branch could hide a real failure, fixed by reverting it in 4c2867880; small ones listed)
- `D:/ReadTheStupidText-worktrees/reviews/rtst-750g-medium.md` (part G: fix check at 4c2867880, 0 important, 5 small)
- `D:/ReadTheStupidText-worktrees/reviews/rtst-750g-medium-2.md` (part G: check of 7c88595f8, 0 important, 3 small)
- Part G tests: `test-map.mjs run` exit 0 on 7c88595f8, 18 groups passed on GitHub (record `D:/ReadTheStupidText-worktrees/reviews/s750g-tests.json`)
- `D:/ReadTheStupidText-worktrees/reviews/s750a-high.md` (A7 and A8, 1 important: the loop did not follow a replacement whose book packages failed, fixed in 2f50e65a2; 6 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750a-medium.md` (fix check, 1 important: a bare command substitution under `bash -e`, fixed in e41bf006a; 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750a-a6-medium.md` (A6 code, 0 important, 3 small)
- Pictures of A6, `elinsoft-ltd/dino-marketing` PR #32: `D:/ReadTheStupidText-worktrees/reviews/s750a-marketing-medium-2.md` (0 findings) and `D:/ReadTheStupidText-worktrees/reviews/s750a-marketing-high-2.md` (0 important, 2 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750e-high.md` (part E, 1 important: a slow swipe could turn two pages, fixed in 9cc5eab94; 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750e-medium.md` (fix check, 0 important, 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750e-medium-8bafab707.md` (1 important, see *From review*; 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750e-medium-device-fixes.md` (the fixes after the device run, 0 important, 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750e-medium-flow-step14.md` (the flow's last change, 0 important, 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750d-high.md` (part D, D1: high, in the cloud, at 7997b875a, 0 important, 5 small)
- `D:/ReadTheStupidText-worktrees/reviews/apb-96-high.md` (part U: high, in the cloud, at 86c5172808, 1 important: a helper row shown twice, fixed; 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/apb-96-medium.md` (part U: medium pass on the fix, at code head 8d35fac42, 0 important, 3 small); the cloud run at that head reported lint 0, typecheck 0, vitest 1345 passed, plugin 772 passed, 0 failed
- `D:/ReadTheStupidText-worktrees/reviews/s750c-medium.md` (part C: medium on 93b1fc77, 0 important, 6 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750c-medium-2.md` (part C: medium on 29967e80, the test-map sync only, 0 important, 1 small, which belongs to the original in ClaudeSkills)
- `D:/ReadTheStupidText-worktrees/reviews/s750c-el-high.md` (part C, elinsoft-site: high, 0 important, 6 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750c-uk-high.md` (part C, sirous.uk: high, 1 important: two texts said the Books tab is behind the grown-ups' gate, fixed; 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750c-uk-medium-2.md` (part C, sirous.uk: check of that fix, 0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s750c-uk-medium.md` (part C, sirous.uk: medium, 0 important, 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750i-high.md` (part I: high, in the cloud, at 2ab38a248, 0 important, 8 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750i-medium.md` (part I: medium, in the cloud, at 17e077258, 0 important, 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750m-high.md` (part M: high, in the cloud, at 8a90bd562, 3 important, fixed in fb816d37b, 5 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750m-medium.md` (part M: check of the fixes, in the cloud, at fb816d37b, 0 important, 2 small)
- Part M tests: `test-map.mjs run` exit 0 at fb816d37b (record `D:/ReadTheStupidText-worktrees/reviews/s750m-tests.json`), 8 groups on GitHub and `scripts-node-owner` on the PC
- `D:/ReadTheStupidText-worktrees/reviews/s750n-high.md` (part N: high, in the cloud, at 8bda6dc3b, 0 important, 5 small)
- D:\ReadTheStupidText-worktrees\reviews\s750p-high.md (first review, 1 important, fixed in cf454d983)
- D:\ReadTheStupidText-worktrees\reviews\s750p-medium-2.md (check pass on the fixed code at c1b5741db, 0 important)
- Part P tests: `test-map.mjs run` passed (record `D:/ReadTheStupidText-worktrees/reviews/s750p-tests.json`); GitHub `dinoreader.yml` run 52300789578 success on c510626f3
- `D:/ReadTheStupidText-worktrees/reviews/s750l-pc-high.md` (part L, 2 important, both fixed; 2 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium.md` (part L, 0 important, 4 small, removed by the redesign)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-2.md` (part L, check of the redesigned check, 0 important, 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-3.md` (part L, after the VM runs, 1 important: the cleanup restart left the next check without the shelf's lock, fixed in afbcd8846)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-4.md` (part L, fix check, 0 important, 1 small, fixed in 0ba35f604)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-5.md` (part L, the `Enter-KidsShelf` look-again in `_lib.ps1`, 0 important, 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-el-high.md` (part L, elinsoft-site PR #25, merged as 3633df22, the privacy sentence, live)
- `D:/ReadTheStupidText-worktrees/reviews/s750l-el-medium.md` (part L, elinsoft-site PR #25)
- Part L tests: `test-map.mjs run` exit 0 on 971f183de (record `D:/ReadTheStupidText-worktrees/reviews/s750l-tests.json`), 10 groups on GitHub and `scripts-node-owner` on the PC
- `D:/ReadTheStupidText-worktrees/reviews/s750q-high.md` (part Q: high, 1 important: an unbalanced `#if DEBUG` in `TourOverlay.Wide.cs`, fixed in 7db0391d2; 1 small, not fixed: `ShelfIsFreeAsync` is an unbounded `while (true)` loop)
- `D:/ReadTheStupidText-worktrees/reviews/s750q-medium.md` (part Q: medium on the fixes, at 7db0391d2, 0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s750q-medium-2.md` (part Q: medium on the batch-3 fixes, at 2b3f103e0, 0 important)
- `D:/ReadTheStupidText-worktrees/reviews/s750q-check.md` (part Q: medium check pass at ae81f53e3 after the merge of origin/main, 0 important, 2 small, not fixed)
- Part Q tests: `test-map.mjs run` all green at 2d199f8 (record `D:/ReadTheStupidText-worktrees/reviews/s750q-tests.json`)
- Part Q, batch 2 device failures and their fixes: `dino-old-user-tour` waited for a `TourCard` id Windows does not expose (it now waits for the T1 title); `WindowsOnlyTestsGuardTests` counted `TourSessionTests.cs` (its marker is now built from two parts)
- Part Q, Windows VM run 2026-12-28 12:46Z: `dino-old-user-tour`, `dino-launch`, `dino-onboarding` and `dino-onboarding-keys` PASS (log `D:/ReadTheStupidText-worktrees/reviews/vm-750q/run.log`)
- `D:/ReadTheStupidText-worktrees/reviews/s750k-high.md` (part K: high, in the cloud, at 57677da2, 0 important, 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750k-medium.md` (part K: check of the test fixes, 0 findings)
- `D:/ReadTheStupidText-worktrees/reviews/s750k-high2.md` (part K: second high, at bc479ccbf, 1 important fixed in 510034de1, 6 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750k-medium2.md` (part K: check pass on that fix, bc479ccbf..510034de1, 0 findings)

- `D:/ReadTheStupidText-worktrees/reviews/750q-2-high.md` (part Q second claim: high, by the cloud batch's helper at 70dd34622, 0 important, 2 small)
- `D:/ReadTheStupidText-worktrees/reviews/750q-2-medium.md` (part Q second claim: medium on the same code at 1b61e8345, because the first file's list had no file hashes; 0 important, 4 small)
- Part Q second claim tests: `test-map.mjs run` at 1b61e8345: 0 groups run on the PC, 11 skipped because GitHub passed them (record `D:/ReadTheStupidText-worktrees/reviews/s750q-2-tests.json`); Windows app build 0 errors.
- Part Q second claim, Windows VM run 2026-12-28 16:35Z: `dino-old-user-tour`, `dino-launch`, `dino-onboarding` and `dino-onboarding-keys` PASS (log `D:/ReadTheStupidText-worktrees/reviews/vm-750q-2/run.log`)
- `D:/ReadTheStupidText-worktrees/reviews/s750t-high-2.md` (part T: high at c7252a350, 2 important, both fixed: the narrator count for fa and ar in `TranslationOnlyLanguageTests.cs`, and the `dino-content` command in `tools/test-test-targets.ps1`; 1 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750t-medium.md` (part T: medium check pass on the fixes, 0 important, 1 small)
- Part T tests: `test-map.mjs run` exit 0 at e5bb5642a on the PC (`scripts-node-owner`, `shared-dino`, `shared-guards`, `shared-windows-tests`: 1428 cases; record `D:/ReadTheStupidText-worktrees/reviews/s750t-2-tests.json`); the Dino groups run on GitHub
- Part T, Android emulator, Debug build, 2026-12-28: `ko-language-onboarding-read` PASS; the bottom bar checks PASS (evidence `D:/ReadTheStupidText-worktrees/reviews/s750t-device/`)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-high.md` (part J: high, in the cloud, at 1ac62efae, 1 important: a timer of an earlier playlist drag could clear a newer one, fixed in 297cea552; 4 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-medium.md` (part J: medium at 297cea552, 0 important, 2 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b3-medium.md` (part J: medium at 297cea552, 0 important, 2 small, the same text as `s750j-medium.md`)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b3-2-medium.md` (part J: medium at 224ff026a, 0 important, 3 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b3-medium-2.md` (part J: medium at 224ff026a, 0 important, 3 small, the same text as `s750j-b3-2-medium.md`)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b3-2-medium-2.md` (part J: medium at 86ffeb1d9, 1 important: the slow popup was not in the screen tracker's modal list, fixed in 011412961)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b4-fix-medium.md` (part J: medium check of that fix, 0 important, 1 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b4-j2fix-medium.md` (part J: medium on the settle and refit fix of J2, 0 important, 3 small; superseded by the redesign review)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b4-redesign-high.md` (part J: high on the redesign of J2, 0 important, 2 small)
- `D:/ReadTheStupidText-worktrees/reviews/s750j-b4-check-medium.md` (part J: medium check of the flow fix, 0 findings)

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750-medium.md findings 5/5 "falls back to the shared raw with no warning"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750-b2-high.md findings 6/6 "Hindi has no per-language record picture"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750-b2-medium.md findings 4/4 "no longer keep room for the three record-language flows"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750f-high.md findings 9/9 "falls over on a filesystem that refuses hard links"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750f-content-medium.md findings 0/0 "the four new clip names are the hash of their"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750f-content-high.md findings 1/1 "A third Korean book still reads a phrase-like title bare"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750f-fixes-medium.md findings 0/0 "the only content change is version 27 to 28 in package.json"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750a-high.md findings 7/7 "when the replacement boots and the app installs but the book packages fail"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750a-medium.md findings 4/4 "The old code ran the call in an"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750a-a6-medium.md findings 3/3 "on the ring path a clock reaching below row 458 can be accepted"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750a-a7-medium.md findings 3/3 "the fix for review 1 finding 1 is right and complete"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750a-marketing-medium-2.md findings 0/0 "returned no findings"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750a-marketing-high-2.md findings 2/2 "hide part of each cover title"
- The two important findings (`s750-b2-high.md` #1 Hindi, #2 flow 1's second try) are fixed in commit caa9c7c4a. The small ones are in A8 and in the list below.
- review read: D:/ReadTheStupidText-worktrees/reviews/s750e-high.md findings 5/5 "A slow swipe can still turn two pages"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750e-medium.md findings 3/3 "it needs the second recogniser to answer for swipe 1 only after the user has lifted"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750e-medium-8bafab707.md findings 4/4 "so a swipe that turns nothing (first or last page) still blocks the next swipe within 200 ms"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750e-medium-device-fixes.md findings 4/4 "The soft tail reaches 4 dp"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750e-medium-flow-step14.md findings 3/3 "the flow still passes when every swipe turns two pages"
- Skipped #1 (`reviews/s750e-medium-8bafab707.md`): "So the start line's own resting top is dropped" - the finding asks to compare without the rounding, but that line reaches the fallback only when its own resting top cuts letters, and the same filter drops it for that; a JavaScript port of the rule gave the same result with and without the suggested fix in 14998882 random cases, 4060193 of them in the fallback.

*From review, part G:*
- review read: D:/ReadTheStupidText-worktrees/reviews/rtst-750g-high.md findings 5/5 "so a real failure becomes MEASURED instead of FAIL"
- review read: D:/ReadTheStupidText-worktrees/reviews/rtst-750g-medium.md findings 5/5 "landing between the nap finishing and that write is erased"
- review read: D:/ReadTheStupidText-worktrees/reviews/rtst-750g-medium-2.md findings 3/3 "the renamed test covers only the null case"
- The important finding (`rtst-750g-high.md` #1) is fixed in 4c2867880, confirmed by the check pass `reviews/rtst-750g-medium.md`. The small ones are under *Small review findings (not fixed), part G*.

*From review, part D:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750d-high.md findings 5/5 "so a kill between the writes keeps Choice=Yes with the mark set"
- Skipped #1 (`reviews/s750d-high.md`): "the two writes are adjacent synchronous prefs writes inside one lock" - `NewBooksPush.cs:206`: only a kill exactly between the two writes of a no keeps the yes. The switch then still shows on, as if never tapped, so the person sees it and can tap again. One save for both values is the full fix.
- Skipped #2 (`reviews/s750d-high.md`): "save with no log or fallback" - `NewBooksUsage.cs:31`: when saving the shown time fails, all that happens is that the pop-up comes again.
- Skipped #3 (`reviews/s750d-high.md`): "the claim that subscriptions go with the token" - `NewBooksPush.cs:397`: this is assumed, not proven by the sources read. The phone check under Not yet verified covers it.
- Skipped #4 (`reviews/s750d-high.md`): "runs into the next member" - `NewBooksPushTests.cs:249`: this makes a weaker test for expression-bodied methods and is no fault in the app.
- #5 (`reviews/s750d-high.md`): fixed here, in the part D Touches line.

*From review, part U:*
- review read: D:/ReadTheStupidText-worktrees/reviews/apb-96-high.md findings 5/5 "shows that row twice"
- review read: D:/ReadTheStupidText-worktrees/reviews/apb-96-medium.md findings 3/3 "the new test covers only a marked row matched by label"
- Skipped #2 (`reviews/apb-96-high.md`): "marked helper rows cannot be cleared by a whole-list report" - small, listed and not fixed; agent-progress-board `src/domain/steps.ts:641`: a crashed helper's rows cannot be cleared.
- Skipped #3 (`reviews/apb-96-high.md`): "client-facing text now contradicts the behaviour" - small, listed and not fixed; agent-progress-board `src/mcp/schemas.ts:94`: the MCP text still says shorter lists drop rows.
- Skipped #4 (`reviews/apb-96-high.md`): "its closing brace sits on the same line" - small, listed and not fixed; agent-progress-board `src/domain/steps.ts:599`: brace formatting.
- Skipped #5 (`reviews/apb-96-high.md`): "The name and that rule no longer describe what it cuts" - small, listed and not fixed; agent-progress-board `src/domain/steps.ts:386`: that repo's root CLAUDE.md kept-rows rule is outdated, and a comment names a missing `fitKeptRows`.
- Skipped #1 (`reviews/apb-96-medium.md`): "no case pins that an id-less step sharing a label" - small, listed and not fixed; agent-progress-board `test/helperRows.test.ts:95`: the helper-row test is thin.
- Skipped #2 (`reviews/apb-96-medium.md`): "The two rules differ" - small, listed and not fixed; agent-progress-board `src/domain/steps.ts:682`: plain and hook reports match ids differently.
- Skipped #3 (`reviews/apb-96-medium.md`): "counts as an ordinary sent step, not a kept row, for the step limit" - small, listed and not fixed; agent-progress-board `src/domain/steps.ts:664`: the limit count.

*From review, part C:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750c-medium.md findings 6/6 "the surface name is stale"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750c-medium-2.md findings 1/1 "names only the worktree location of the test record"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750c-el-high.md findings 6/6 "shows when the phone allows notifications"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750c-uk-high.md findings 4/4 "The page says Books is behind"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750c-uk-medium-2.md findings 0/0 "The fork returned no findings"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750c-uk-medium.md findings 4/4 "longer than its sibling cards"
- The important finding (`s750c-uk-high.md` #1) is fixed in sirous.uk PR #17. The small ones are in the list below.

*From review, part I:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750i-high.md findings 8/8 "has no caller outside its test"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750i-medium.md findings 4/4 "stays set until the next read of any kind"
- #1 and #2 (`reviews/s750i-high.md`): fixed in the second cloud run.
- Skipped #3 (`reviews/s750i-high.md`): "for a moment after a failed save the slot is empty" - small, listed and not fixed; `RecordPage.cs`: the edge swipe in that gap on iOS.
- Skipped #4 (`reviews/s750i-high.md`): "is counted and told as a Next failure" - small, listed and not fixed; `RecordPage.cs`: a failed save from Undo.
- Skipped #5 (`reviews/s750i-high.md`): "can count one take more than once" - small, listed and not fixed; `RecordPage.cs`: the `left_unsaved` number.
- Skipped #6 (`reviews/s750i-high.md`): "the first call's continuation" - small, listed and not fixed; `BuyAnswers.cs`: two overlapping Buys on Android.
- Skipped #7 (`reviews/s750i-high.md`): "is an identity function" - small, listed and not fixed; `RecordSaveRules.cs`: `OldTakeButtonsShown`.
- Skipped #8 (`reviews/s750i-high.md`): "is still a whitespace-sensitive regex" - small, listed and not fixed; `RecordSplitTests.cs`: the source check of the saving rule.
- Skipped #1 (`reviews/s750i-medium.md`): "stays set until the next read of any kind" - small, listed and not fixed; `ReadingSession.Recordings.cs`: the title-said mark.
- Skipped #2 (`reviews/s750i-medium.md`): "can add a second or an unprompted" - small, listed and not fixed; `RecordPage.cs`: the `back` count.
- Skipped #3 (`reviews/s750i-medium.md`): "it never runs a paused failed page 1 or the swipe" - small, listed and not fixed; `RecordSplitTests.cs`: a test gap.
- Skipped #4 (`reviews/s750i-medium.md`): "is a plain int written by the recording-failed callback" - small, listed and not fixed; `ReadingSession.Recordings.cs`: plain access, as the fields beside it.

*From review, part M:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750m-high.md findings 8/8 "the trade is against the 20 s lock"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750m-medium.md findings 2/2 "extend the list if a new header appears"
- #1 and #2 (`reviews/s750m-high.md`): fixed in fb816d37b.
- #3 (`reviews/s750m-high.md`): "The wait for StoreAllBooksPage after the early tap drops" - fixed in part in fb816d37b: the wait is 5 s, and a second tap stays as the guard for a real miss.
- Skipped #4 (`reviews/s750m-high.md`): "No shipped marker differs in case" - small, listed and not fixed; `dinoreader-ios-sim.yml`: the marker matcher's case and non-ASCII handling.
- Skipped #5 (`reviews/s750m-high.md`): "is still a plain substring" - small, listed and not fixed; `dinoreader-ios-sim.yml`: the found check is a substring grep, as before.
- Skipped #6 (`reviews/s750m-high.md`): "The header filter runs over the whole LOG" - small, listed and not fixed; `dinoreader-ios-sim.yml`: the header filter also runs over `test-hook.log`.
- Skipped #7 (`reviews/s750m-high.md`): "broader than the old exact-line rule" - small, listed and not fixed; `dinoreader-ios-sim.yml`: the wider skip rule is intended, documented and prints a warning.
- Skipped #8 (`reviews/s750m-high.md`): "The early-lock wait goes from 8 s to 4 s" - small, listed and not fixed; `locks-by-itself.yaml`: halving the early-lock wait was asked for by the slice.
- Skipped #1 (`reviews/s750m-medium.md`): "an unlisted one would count as an app line" - small, left as it is; `dinoreader-ios-sim.yml`: a `log show` header line missing from the filter.
- Skipped #2 (`reviews/s750m-medium.md`): "the child env may hold both" - small, left as it is; `ios-sim-expect-log.test.mjs`: how the test sets PATH on Windows.

*From review, part N:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750n-high.md findings 5/5 "adopt a hand-made run as the batch's run"
- Skipped #1 (`reviews/s750n-high.md`): "adopt a hand-made run as the batch's run" - small, listed and not fixed; `queue.mjs`: `locateRun` on `main`.
- Skipped #2 (`reviews/s750n-high.md`): "a rerun attempt just started, the log is not lost" - small, listed and not fixed; `queue.mjs`: the `logFailures` count.
- Skipped #3 (`reviews/s750n-high.md`): "nothing in the slice shows it was run from a GitHub runner" - small, listed and not fixed; `mac-preflight.mjs`: the Cloudflare API probe. Three HEAD requests from this PC on 2026-12-27 each answered 400, which the probe counts as up; not tried from a GitHub runner.
- Skipped #4 (`reviews/s750n-high.md`): "looks at the whole run" - small, listed and not fixed; `queue.mjs`: `hasOutsideFailure`.
- Skipped #5 (`reviews/s750n-high.md`): "A transient 404 during a GitHub incident" - small, listed and not fixed; `queue.mjs`: `readGh`.

*From review, part P:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750p-high.md findings 3/3 "Enter as Continue is counted before the `_left` / busy guard"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750p-medium.md findings 1/1 "only checks that two source lines exist"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750p-medium-b3.md findings 2/2 "the lazy `(?s).*?` gap is not bound to the ReadIn body"
- The important finding (`reviews/s750p-high.md` #1) is fixed in cf454d983, confirmed by the check pass `reviews/s750p-medium.md`; the `UiUsageTests` regex follow-up is c510626f3, checked by `reviews/s750p-medium-b3.md`.
- Skipped #2 (`reviews/s750p-high.md`): "A held or repeated Enter counts one Continue event per key repeat" - small, listed and not fixed; `OnboardingListenPage.cs:670`: the `UiUsage.Tap` still runs before the `_left` check in `ContinueAsync` (read in the code, 2026-12-28).
- Skipped #3 (`reviews/s750p-high.md`): "Source-string tests prove text, not behaviour" - small, listed and not fixed; `NewBooksPushTests.cs`: the reviewer accepted it, since the slice file labels them source checks.
- Skipped #1 (`reviews/s750p-medium.md`): "only checks that two source lines exist" - small, listed and not fixed; `NewBooksPushTests.cs`: the reviewer wrote "No change needed in this PR".
- Skipped #1 (`reviews/s750p-medium-b3.md`): "the lazy `(?s).*?` gap is not bound to the ReadIn body" - small, listed and not fixed; `UiUsageTests.cs:157`: a test-strength nit, no shipped caller reaches it.
- Skipped #2 (`reviews/s750p-medium-b3.md`): "never asserts it exists" - small, listed and not fixed; `UiUsageTests.cs:157`: a test gap with no wrong behaviour now.

*From review, part Q:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750q-high.md findings 2/2 "unbalanced `#if DEBUG`: the file has three `#if DEBUG` and two `#endif`"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750q-medium.md findings 0/0 "TourOverlay.Wide.cs now has 2 `#if DEBUG` and 2 `#endif`, no `#else`"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750q-medium-2.md findings 0/0 "removes the literal `#if DEBUG` marker that WindowsOnlyTestsGuardTests.cs:11 scans for"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750q-check.md findings 0/2 "the bare catch hides the real exception, so any Wait-TourTitle failure reads"; both small, listed below and not fixed.
- #1 (`reviews/s750q-high.md`): the important finding, the unbalanced `#if DEBUG`, is fixed in 7db0391d2 (the duplicate removed, a test that every `#if` closes), confirmed by `reviews/s750q-medium.md`.
- Skipped #2 (`reviews/s750q-high.md`): "unbounded `while (true)` that ends only when the shelf locks" - small, listed and not fixed; `GalleryPage.NotifyAsk.cs:70`: the unlock chip's 30 s clock locks the shelf, so the wait ends within about 30 s to 2 min and nothing shipped keeps it longer (the review's own words: not a defect today).
- review read: D:/ReadTheStupidText-worktrees/reviews/750q-2-high.md findings 2/2 "The cref names the 9-parameter Fit overload"
- review read: D:/ReadTheStupidText-worktrees/reviews/750q-2-medium.md findings 4/4 "The wrong-key check has no positive control"
- Skipped #1 (`reviews/750q-2-high.md`): "The cref names the 9-parameter Fit overload" - small, listed and not fixed; `WindowShape.cs:150`: a doc comment reference.
- Skipped #2 (`reviews/750q-2-high.md`): "so Ctrl+Tab never reaches HandleCornerKey/TabKeyAllowed" - small, listed and not fixed; `dino-old-user-tour.ps1`: the limit is written under *Not yet verified, part Q*.
- Skipped #1 (`reviews/750q-2-medium.md`): "The comment on `DuoReorder` is now false" - small, listed and not fixed; `GalleryPage.xaml.cs:1108`: a code comment, which this docs pass does not edit.
- Skipped #2 (`reviews/750q-2-medium.md`): "so a grown-up's long-press shows cells off the covers" - small, listed and not fixed; `GalleryPage.xaml.cs:1109`: there before this slice, outside the tour.
- Skipped #3 (`reviews/750q-2-medium.md`): "The wrong-key check has no positive control" - small, listed and not fixed; `dino-old-user-tour.ps1:58`: the limit is written under *Not yet verified, part Q*.
- Applied #4 (`reviews/750q-2-medium.md`, update-docs pass, no fixer run): the VM run and the unrun Duo emulator measurement are now under *Not yet verified, part Q*.

*From review, part O:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750o-high.md findings 4/4 "They only grep the workflow and script text"
- Skipped #1 (`reviews/s750o-high.md`): "a failed diagnosis upload failing a run whose flows all passed is harsh" - small, listed and not fixed; `dinoreader-ios-sim.yml`: `UPLOAD_FAILED` is never cleared, as the slice asked that a failed upload fails the run.
- Skipped #2 (`reviews/s750o-high.md`): "so the effect is only a misleading line" - small, listed and not fixed; `ios-sim-store-shots.sh`: `stop_when_first_shot_failed` says "failed twice" also for the no-time or SIM_BROKEN case.
- Skipped #3 (`reviews/s750o-high.md`): "They only grep the workflow and script text" - small, listed and not fixed; `ios-sim-duo-retry-fits.test.mjs`: the new wiring tests.
- Applied #4 (`reviews/s750o-high.md`, update-docs pass, no fixer run): the duplicate first "Closed" line under part E finding 4 is removed from O1.

*From review, part K:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750k-high.md findings 3/3 "jobs of all attempts share one page"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750k-medium.md findings 0/0 "is still an exact list without the scanners"
- Skipped #1 (`reviews/s750k-high.md`): "jobs of all attempts share one page" - small, listed and not fixed; `changed-since-pass.mjs`: no paging of the jobs.
- Skipped #2 (`reviews/s750k-high.md`): "the K2 guard cannot catch drift for glob paths" - small, listed and not fixed; `test-map-selftests.test.mjs`: the glob branch of the reader guard.
- Skipped #3 (`reviews/s750k-high.md`): "may now be unused imports/variables" - small, listed and not fixed; `test-map-selftests.test.mjs`: the imports.
- review read: D:/ReadTheStupidText-worktrees/reviews/s750k-high2.md findings 7/7 "still picks no Dino .NET test, although K2 is ticked"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750k-medium2.md findings 0/0 "which reads the flow at line 250"
- Fixed finding #1 (s750k-high2.md): .claude/test-map.json, .github/workflows/dinoreader.yml - .github/scripts/test-map-selftests.test.mjs
- Skipped #2 (`reviews/s750k-high2.md`): "the new line's reason is false" - small, listed and not fixed; `test-map.json`: the flip flow line.
- Skipped #3 (`reviews/s750k-high2.md`): "an interaction-model change picks" - small, listed and not fixed; `test-map.json`: the Alexa package line.
- Skipped #4 (`reviews/s750k-high2.md`): "the reader guard accepts any line of a cited file" - small, listed and not fixed; `test-map-selftests.test.mjs`: the glob branch of the reader guard.
- Skipped #5 (`reviews/s750k-high2.md`): "a line that only names the parent folder" - small, listed and not fixed; `test-map-selftests.test.mjs`: the folder token.
- Skipped #6 (`reviews/s750k-high2.md`): "read as one page of 100 with no paging" - small, listed and not fixed; `changed-since-pass.mjs`: the jobs request.
- Skipped #7 (`reviews/s750k-high2.md`): "in the system temp folder on every run" - small, listed and not fixed; `changed-since-pass.test.mjs`: the leftover output files.

*From review, part T:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750t-high-2.md findings 3/3 "the new fa/ar voice-count check fails on the shipped books"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750t-medium.md findings 1/1 "a fa/ar manifest that lost most narrator lines still passes"
- #1 and #2 (`reviews/s750t-high-2.md`): fixed (that file's Outcome section), confirmed by the check pass `reviews/s750t-medium.md`.
- Skipped #3 (`reviews/s750t-high-2.md`): "two statements on one line, before the trailing comment meant for the whole block" - small, listed and not fixed; `OnboardingVoicePage.cs:124`: style only, no wrong behaviour.
- Skipped #1 (`reviews/s750t-medium.md`): "a fa/ar manifest that lost most narrator lines still passes" - small, listed and not fixed; `TranslationOnlyLanguageTests.cs:90`: test gap only, no wrong behaviour.

*From review, part J:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-high.md findings 5/5 "a stale timer from an earlier drag can clear a newer drag of the same card"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-medium.md findings 2/2 "If a new drag's DragStarting ran in the gap between Drop and that read"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b3-medium.md findings 2/2 "It does not check that DragStarting bumps the token"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b3-2-medium.md findings 3/3 "the Debug `[LanguageFit]` line is the only trace"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b3-medium-2.md findings 3/3 "it is fragile if the numbers change"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b3-2-medium-2.md findings 1/1 "the new branch never fires for the slow popup"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b4-fix-medium.md findings 1/1 "It proves the generic rule, not the real path"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b4-j2fix-medium.md findings 3/3 "delayed callback has no page-gone check and is never cancelled"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b4-redesign-high.md findings 2/2 "the flow asserts `Deutsch` sideways, which is below the fold on the S21"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750j-b4-check-medium.md findings 0/0 "the assert no longer depends on German being above the fold"
- #1 (`reviews/s750j-high.md`): fixed in 297cea552 with a drag token (read in the code; no fixer report file).
- #2 (`reviews/s750j-high.md`): fixed in 83ce45782 (cloud batch s750j-b3-2, see J1 above) and seen on the emulator (J1 verified line; no fixer report file).
- Skipped #3 (`reviews/s750j-high.md`): "It is a latent ordering risk" - small, listed and not fixed; `StorePage.JustArrived.cs:44`: J1 asked for the origin hold to be cleared before the empty-group return.
- Skipped #4 (`reviews/s750j-high.md`): "The difference is only keys and Back on an already-closing card" - small, listed and not fixed; `RatePopupPage.cs`: the lock time on an ignored key press.
- Skipped #5 (`reviews/s750j-high.md`): "parameter adds nothing" - small, listed and not fixed; `RateCardLifecycleTests.cs` and the source checks: test strength only.
- Skipped #1 (`reviews/s750j-medium.md`, `reviews/s750j-b3-medium.md`): "the field was already unsynchronised before this fix" - small, listed and not fixed; `PlaylistsTab.cs`: the read of the dragged id.
- Skipped #2 (`reviews/s750j-medium.md`, `reviews/s750j-b3-medium.md`): "only checks that the text exists in the source" - small, listed and not fixed; `SettingsSonosPlaylistCountsTests.cs`: a MAUI page source check.
- Skipped #1 (`reviews/s750j-b3-2-medium.md`, `reviews/s750j-b3-medium-2.md`): "No change needed, only noting the residual case" - small, listed and not fixed; `OnboardingLayout.cs`: `CheckedNameSize`.
- Skipped #2 (`reviews/s750j-b3-2-medium.md`, `reviews/s750j-b3-medium-2.md`): "it is fragile if the numbers change" - small, listed and not fixed; `OnboardingLayoutTests.cs`: test strength and two missing boundary cases.
- Skipped #3 (`reviews/s750j-b3-2-medium.md`, `reviews/s750j-b3-medium-2.md`): "so a null Text is probably handled above" - small, listed and not fixed; `OnboardingSteps.Languages.cs`: the Debug-only log line.
- #1 (`reviews/s750j-b3-2-medium-2.md`): fixed in 011412961, confirmed by the check pass `reviews/s750j-b4-fix-medium.md` (no fixer report file).
- Skipped #1 (`reviews/s750j-b4-fix-medium.md`): "It proves the generic rule, not the real path" - small, listed and not fixed; `UiScreenTrackerUsageTests.cs`: the popup test puts Shelf beneath it, the real one is CornerBooks.
- #1, #2 and #3 (`reviews/s750j-b4-j2fix-medium.md`): no longer apply; the settle and refit code they are about was removed by the redesign.
- #1 (`reviews/s750j-b4-redesign-high.md`): fixed. `onboarding-landscape` no longer asserts `Deutsch` sideways, because in two columns the German row is below the fold on the S21 (worked out from the sizes, not run); it asserts `FirstRunLanguage-fr` (second row) instead. The upright `Deutsch` assert stays. Confirmed by the check pass `reviews/s750j-b4-check-medium.md` (no fixer report file) and by the S21 run.
- Skipped #2 (`reviews/s750j-b4-redesign-high.md`): "on a small phone held sideways long names are still very small in two columns" - small, listed and not fixed; `OnboardingLayout.cs:186`: worked out, not measured; older than this change and better than three columns.

*From review, part L:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-pc-high.md findings 4/4 "the new malformed-list case fails on Windows PowerShell 5.1"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium.md findings 4/4 "The check still passes with no paid row when"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-2.md findings 4/4 "A failed last stage carries two trace tails"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-3.md findings 5/5 "The cleanup restart leaves the next check on a shelf likely to have no lock row"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-4.md findings 1/1 "If the rail is still rebuilding after the unlock"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-el-high.md findings 2/2 "the next sentence is about store listings and app updates"
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-el-medium.md findings 2/2 "A parent reads about purchases instead"
- #1 and #2 (`reviews/s750l-pc-high.md`): fixed (that file's Outcome section), confirmed by the check pass `reviews/s750l-pc-medium.md` (no fixer report file).
- #1 (`reviews/s750l-pc-medium-3.md`): fixed in afbcd8846, confirmed by the check pass `reviews/s750l-pc-medium-4.md` (no fixer report file).
- Skipped #1 (`reviews/s750l-pc-medium-2.md`): "A failed last stage carries two trace tails" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:569`: diagnosis only.
- #2 (`reviews/s750l-pc-medium-2.md`): no longer applies; the 10 s fallback wait it is about is gone.
- Skipped #3 (`reviews/s750l-pc-medium-2.md`): "after about 2 s if five UI Automation searches in a row throw" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:362`: the restart wait.
- Skipped #4 (`reviews/s750l-pc-medium-2.md`): "the price-settled wait watches the book page" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:266`: older than this part.
- Skipped #2 (`reviews/s750l-pc-medium-3.md`): "The wheel turns only over the middle of the window" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:269`: not reached on the VM.
- Skipped #3 (`reviews/s750l-pc-medium-3.md`): "one of the two things the restart wait needs" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:346`: failure text only.
- Skipped #4 (`reviews/s750l-pc-medium-3.md`): "so a failed screenshot also loses the window and element details" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:343`: diagnosis only.
- Skipped #5 (`reviews/s750l-pc-medium-3.md`): "does not wait for the stopped process to end before starting the app again" - small, listed and not fixed; `tools/desktop-vm/checks/dino-keyboard.ps1:360`: not seen in any run.
- #1 (`reviews/s750l-pc-medium-4.md`): fixed in 0ba35f604, confirmed by the check pass `reviews/s750l-pc-medium-5.md` (no fixer report file).
- review read: D:/ReadTheStupidText-worktrees/reviews/s750l-pc-medium-5.md findings 3/3 "does not catch errors from its condition"
- Skipped #1 (`reviews/s750l-pc-medium-5.md`): "does not catch errors from its condition" - small, listed and not fixed; `tools/desktop-vm/checks/_lib.ps1:321`: inferred from the code.
- Skipped #2 (`reviews/s750l-pc-medium-5.md`): "the diagnostic re-read in the" - small, listed and not fixed; `tools/desktop-vm/checks/_lib.ps1:325`.
- Skipped #3 (`reviews/s750l-pc-medium-5.md`): "with no countdown chip, one look that finds the lock reading neither state" - small, listed and not fixed; `tools/desktop-vm/checks/_lib.ps1:318`: older than this change.
- Skipped #1 (`reviews/s750l-el-high.md`, `reviews/s750l-el-medium.md`): "A parent reads about purchases instead" - small, listed and not fixed; elinsoft-site `src/pages/dino/privacy.astro:74`: older than this part.
- Skipped #2 (`reviews/s750l-el-high.md`, `reviews/s750l-el-medium.md`): "the next sentence is about store listings and app updates" - small, listed and not fixed; elinsoft-site `src/pages/dino/privacy.astro:142`: older than this part.
- Skipped #3 (`reviews/s750l-pc-high.md`): "`SpokenCastProblems` passes casts that `audio_cast.py` rejects." - small, listed and not fixed; `AudioAlignment.cs:210`: the render still refuses such a cast, nothing shipped is affected.
- Skipped #4 (`reviews/s750l-pc-high.md`): "the cast problems are reported once per language pack." - small, listed and not fixed; `AudioAlignment.cs:197`: reporting only, no wrong pass or fail.
- `reviews/s750l-pc-medium.md` small #1-#4 (soft pass with no Store home, `store-fake` in `finally`, unlock used up by the reply, rows staying paid): all removed by the L1 redesign after the VM run.

#### Small review findings (not fixed)

- (part P) src/Dino/DinoReader.App/OnboardingListenPage.cs:670 Enter as Continue counts the `Continue` tap before the `_left` / busy guard, so a held Enter counts once per key repeat while `ContinueAsync` acts once (reviews/s750p-high.md #2)
- (part P) tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:1 the new source-string tests prove text, not behaviour, and break on a harmless reformat (reviews/s750p-high.md #3, reviews/s750p-medium.md #1)
- (part P) tests/Dino/DinoReader.Tests/UiUsageTests.cs:157 the lazy `(?s).*?` gap is not bound to ReadIn's body, so a record in another method with the same shape would satisfy it (reviews/s750p-medium-b3.md #1)
- (part P) tests/Dino/DinoReader.Tests/UiUsageTests.cs:157 the regex skips the `_left` guard but never asserts it exists (reviews/s750p-medium-b3.md #2)
- (part P) tools/desktop-vm/checks/dino-onboarding.ps1:42 the Invoke fallback is gone, the check fails when a button has no bounds and ScrollItem is unsupported (reviews/s750p-medium-2.md #1)
- (part P) src/Dino/DinoReader.App/OnboardingVoicePage.cs:110 CapSkip measures the record button, not the wider record block (reviews/s750p-medium-2.md #3)
- (part P) tests/Dino/DinoReader.Tests/OnboardingSampleTests.cs:110 the picture test reads the JPEG as text (reviews/s750p-medium-2.md #5)
- (part Q) src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:70 `ShelfIsFreeAsync` is an unbounded `while (true)` that ends only when the shelf locks, and `_notifyAskOpen` stays true for the whole wait; a test or a cancellation token would make it safer (reviews/s750q-high.md #2)
- (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:59 the bare `catch` hides the real exception, so any failure reads as "no tour card" (reviews/s750q-check.md #1)
- (part Q) tests/Dino/DinoReader.Tests/TourSessionTests.cs:231 the `#if`/`#endif` balance check counts only lines starting at column 0, so an indented or mispaired directive can slip past (reviews/s750q-check.md #2)
- (part Q) src/Dino/DinoReader.Core/WindowShape.cs:150 the `ShelfOrderGrid.Fit` cref lists nine parameters and the method now has ten; harmless while Core generates no doc file (reviews/750q-2-high.md #1)
- (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:57 no Tab key is handled in the Dino code, so the Ctrl+Tab press does not exercise `TabKeyAllowed` (reviews/750q-2-high.md #2)
- (part Q) src/Dino/DinoReader.App/GalleryPage.xaml.cs:1108 the comment on `DuoReorder` is now false: it says the Reorder layer has one gap for all its columns, and `ShelfOrderGrid` now takes a fold gap (reviews/750q-2-medium.md #1)
- (part Q) src/Dino/DinoReader.App/GalleryPage.xaml.cs:1109 (pre-existing) on an unfolded Surface Duo outside the tour the Reorder cells sit off the covers; the new `FoldGap` makes it fixable (reviews/750q-2-medium.md #2)
- (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:58 the wrong-key check has no positive control, and its `$Log` parameter is unused (reviews/750q-2-medium.md #3)
- (part Q) docs/plan/slices/701-dino-onboarding-redesign.md:417 the order of question, tour and lock close is checked in unit tests only by source text; no unit test runs it (reviews/701f-high.md #4)
- (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:5 its comment says `tour.request` has `reset` and `done` only; it also takes `step1` to `step5` and `state` (`TourHook.cs:8`). Found while writing this record, not by a review

- (part N) tools/dino/ios-queue/queue.mjs:696 `locateRun` on `main` can fall back to a run made before the dispatch and adopt a hand-made run as the batch's run (reviews/s750n-high.md #1)
- (part N) tools/dino/ios-queue/queue.mjs:649 `logFailures` is counted while a rerun attempt is starting, so a log that is not lost can give the batch up and cost another Mac run (reviews/s750n-high.md #2)
- (part N) .github/scripts/mac-preflight.mjs:25 the unsigned HEAD probe of the Cloudflare API has no confirmed status from a runner; a 403 or no answer would fail every sim and shots preflight. Three HEAD requests from this PC on 2026-12-27 each answered 400, which the probe counts as up; not tried from a GitHub runner (reviews/s750n-high.md #3)
- (part N) tools/dino/ios-queue/queue.mjs:270 the outside cause is judged per run, not per step, so a later real build or cold-start failure in that job is not answered FAIL (reviews/s750n-high.md #4)
- (part N) tools/dino/ios-queue/queue.mjs:611 the first HTTP 404 on `gh run view` gives the batch up with no retry (reviews/s750n-high.md #5)

- (part O) .github/workflows/dinoreader-ios-sim.yml:728 `UPLOAD_FAILED` is never cleared, so a failed first-try diagnosis upload fails a run whose later try passed (reviews/s750o-high.md #1)
- (part O) .github/scripts/ios-sim-store-shots.sh:733 `stop_when_first_shot_failed` says "failed twice" also for the no-time or SIM_BROKEN case, a misleading line (reviews/s750o-high.md #2)
- (part O) .github/scripts/ios-sim-duo-retry-fits.test.mjs:1 the new wiring tests only grep the workflow text (reviews/s750o-high.md #3)

- (part J) src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:44 the origin hold is cleared even when the group is empty, a latent ordering risk; no path that fires it was found (reviews/s750j-high.md #3)
- (part J) src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs:303 a Back or Esc the card ignores no longer puts the grown-up lock time back (reviews/s750j-high.md #4)
- (part J) tests/Dino/DinoReader.Tests/RateReminder/RateCardLifecycleTests.cs:29 the `expected` parameter is always true, and the popup and page checks count source text (reviews/s750j-high.md #5)
- (part J) src/Dino/DinoReader.App/Playlists/PlaylistsTab.cs:340 `DropOnAsync` reads `_dragging` later than the drop, so a new drag in that gap would be consumed (reviews/s750j-medium.md #1, reviews/s750j-b3-medium.md #1)
- (part J) tests/Dino/DinoReader.Tests/SettingsSonosPlaylistCountsTests.cs:65 the drag-token check only looks for source text (reviews/s750j-medium.md #2, reviews/s750j-b3-medium.md #2)
- (part J) src/Dino/DinoReader.Core/OnboardingLayout.cs:387 `CheckedNameSize` keeps a name that may still overflow when the checked width did not fall (reviews/s750j-b3-2-medium.md #1, reviews/s750j-b3-medium-2.md #1)
- (part J) tests/Dino/DinoReader.Tests/OnboardingLayoutTests.cs:204 one case sits on a rounding step, and the two boundary cases of `CheckedNameSize` have no test (reviews/s750j-b3-2-medium.md #2, reviews/s750j-b3-medium-2.md #2)
- (part J) src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:324 the Debug log reads `cell.Name.Text.Length` with no null guard (reviews/s750j-b3-2-medium.md #3, reviews/s750j-b3-medium-2.md #3)
- (part J) tests/Dino/DinoReader.Tests/UiScreenTrackerUsageTests.cs:40 the slow-popup test puts Shelf beneath it, the real one is CornerBooks (reviews/s750j-b4-fix-medium.md #1)
- (part J) src/Dino/DinoReader.Core/OnboardingLayout.cs:186 on a small phone held sideways long names are still very small in two columns; worked out, not measured (reviews/s750j-b4-redesign-high.md #2)

- (part M) .github/workflows/dinoreader-ios-sim.yml:1196 `log_matches` is case-sensitive with an ASCII `\w`, unlike `Test-LogMarker`; no shipped marker is affected (reviews/s750m-high.md #4)
- (part M) .github/workflows/dinoreader-ios-sim.yml:1203 the expect-log found check is a plain substring `grep -qF`, not the word-boundary matcher (reviews/s750m-high.md #5)
- (part M) .github/workflows/dinoreader-ios-sim.yml:1193 the header filter also runs over `test-hook.log` and the saved lost-simulator log, so an app line starting `Error: ` or `Log ` is dropped; no flow has such a marker (reviews/s750m-high.md #6)
- (part M) .github/workflows/dinoreader-ios-sim.yml:1222 a forbidden marker inside any expected line is not judged for any flow of the list (reviews/s750m-high.md #7)
- (part M) .maestro/dino/helpers/locks-by-itself.yaml:36 a lock that fires 4 to 8 s after the chip is seen is no longer caught here; the gap is not measured (reviews/s750m-high.md #8)
- (part M) .github/workflows/dinoreader-ios-sim.yml:1193 a `log show` header line not in the filter would count as an app line (reviews/s750m-medium.md #1)
- (part M) .github/scripts/ios-sim-expect-log.test.mjs:50 on Windows the child env may hold both `Path` and `PATH`; it works because Node keeps `PATH` (reviews/s750m-medium.md #2)
- (part I) src/Dino/DinoReader.App/RecordPage.cs:1139 for a moment after a failed save the slot is empty and `_saving` is 0, so an iOS swipe in that gap could leave with the failed take in no slot and no dialog; very narrow (reviews/s750i-high.md #3)
- (part I) src/Dino/DinoReader.App/RecordPage.cs:1481 a failed save from Undo is counted and told as a Next failure (reviews/s750i-high.md #4)
- (part I) src/Dino/DinoReader.App/RecordPage.cs:1044 a page left more than once while not visible can count one unsaved take more than once; unconfirmed on a device (reviews/s750i-high.md #5)
- (part I) src/Dino/DinoReader.App/Purchases/BuyAnswers.cs:46 two overlapping `BuyAsync` calls on Android share one `LastBuyNote`, so the first can write its note over the second's; no reachable path to overlapping Buys was found (reviews/s750i-high.md #6)
- (part I) src/Dino/DinoReader.Core/RecordSaveRules.cs:121 `OldTakeButtonsShown` is an identity function and its test repeats the body (reviews/s750i-high.md #7)
- (part I) tests/Dino/DinoReader.Tests/RecordSplitTests.cs:333 the check that replaced the inverted-condition one is still a whitespace-sensitive regex over the page's source (reviews/s750i-high.md #8)
- (part I) src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs:216 `_titleSaidAt` stays set until the next read of any kind, so a later read from sentence 0 that is not the Play after the failure skips the title (reviews/s750i-medium.md #1)
- (part I) src/Dino/DinoReader.App/RecordPage.cs:294 a window close or a pop while a queued Back still waits for `_busy` can add a second or an unprompted `back` count (reviews/s750i-medium.md #2)
- (part I) tests/Dino/DinoReader.Tests/RecordSplitTests.cs:488 the new test only looks for source strings and never runs a paused failed page 1 or the swipe (reviews/s750i-medium.md #3)
- (part I) src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs:14 `_titleSaidAt` is a plain int written by the recording-failed callback and read elsewhere, as the neighbouring fields are (reviews/s750i-medium.md #4)
- .github/scripts/ios-sim-duo-replace.test.mjs:171 two of the 16 tests fail on a Windows checkout (CRLF workflow file, the patterns expect a bare newline); they pass on Linux, where CI runs them. Fix: turn CRLF into LF when the test reads the workflow, line 11 (reviews/s750a-a7-medium.md #1)
- .github/scripts/ios-sim-duo-replace.test.mjs:178 the `bash -e` test runs a copy of the pattern, not the workflow's own line (reviews/s750a-a7-medium.md #2)
- .github/workflows/dinoreader-ios-sim.yml:720 when the time limit cuts the replacement before it prints its udid, the loop keeps the old simulator (reviews/s750a-a7-medium.md #3)
- iPhone Duo outer picture 6, all 22 sets: the round three-dot buttons of the unlocked shelf hide part of each cover title; a raw taken in the locked state, as picture 5 is, has none (reviews/s750a-marketing-high-2.md #1)
- docs/store-listings/screenshots/captions.json:143 the Arabic and Farsi captions of picture 6 have no full stop at the end, the English has one (reviews/s750a-marketing-high-2.md #2)
- tools/emulator/store-captions.ps1:124 a language with no raw of its own for picture 3 falls back to the shared raw with no warning (reviews/s750-medium.md #1)
- tools/emulator/store-captions.ps1:106 the per-language suffix pattern takes two letters while `-Lang` accepts longer codes; no shipped language reaches it (reviews/s750-medium.md #2)
- tools/emulator/store-captions.ps1:118 `-eq` is case-insensitive, so a hand-typed upper-case `-Lang` writes to an upper-case folder (reviews/s750-medium.md #3)
- tools/emulator/store-captions.ps1:16 the header does not mention the per-language raw or that its output takes the shared name (reviews/s750-medium.md #4)
- tools/emulator/test-store-captions.ps1:46 the tests cover only the pure selector, not the main script's wiring (reviews/s750-medium.md #5)
- .github/workflows/dinoreader-ios-sim.yml:709 retries of flows 1 to 7 keep no room for the three record-language flows, so the step's time cap can cut one mid-flow (reviews/s750-b2-medium.md #1)
- the iPhone Duo `captions.json`, picture 3: the French, Ukrainian and Turkish captions use another form of "you" than the app text in the picture (reviews/s750-marketing-high.md #1)
- iPhone Duo outer picture 3, the 21 non-English sets: the book title and "Wolf" stay English (reviews/s750-marketing-high.md #2)
- iPhone Duo outer picture 3, Arabic: the app says "25 أسطر" and should say "سطرًا"; an older app text, not from this slice (reviews/s750-marketing-high.md #3)
- tools/dino/content/shared.mjs:118 `putLockBack` falls over on a filesystem that refuses hard links (EPERM) and the lock is lost; nothing shipped reaches it (reviews/s750f-high.md #1)
- tools/dino/content/shared.mjs:132 the lock-clearing race is narrowed, not closed: with three pulls at once two can believe they hold the lock (reviews/s750f-high.md #2)
- tools/dino/DinoReader.BookBuilder/BookCommands.cs:474 the whole-word regex can backtrack heavily on a long made-up chain and has no match timeout (reviews/s750f-high.md #3)
- tools/dino/DinoReader.BookBuilder/BookCommands.cs:470 the compound tail is a closed list, so a compound with a person ending is still not caught (reviews/s750f-high.md #4)
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:75 the lock kinds, folder name and bucket mask are inline literals, repeated in the tests (reviews/s750f-high.md #5)
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:74 two commits or books that share one of the 16 lock files wait for each other, and the old per-commit `.lock` files stay (reviews/s750f-high.md #6)
- tools/dino/content/shared.mjs:228 `makeReadOnlyPosix` sits between the Windows doc comment and `makeReadOnly`, so that comment reads as the wrong function's (reviews/s750f-high.md #7)
- src/Dino/DinoReader.App/AudioPackStore.cs:933 the `audio_unpack` time is now also recorded for a pack thrown away as not fitting (reviews/s750f-high.md #8)
- tools/phone/check-flow-ids.mjs:78 an id built at run time from a value never written out in the source is now reported missing; no shipped flow changes (reviews/s750f-high.md #9)
- content/dino/love-from-seagull-island/audio/ko/manifest.json:1382 a third Korean book still speaks its ending and now-story lines with a phrase-like title bare (older than part F); it needs `spoken` forms with the title quoted and followed by 라는, 2 new clips, and the book and ko pack version bumps (reviews/s750f-content-high.md #1)
- .github/workflows/dinoreader-ios-sim.yml:621 the retry reserve keeps room for flows 2 to 7 only, and since A8 the one-try sum is the whole 14400 s, so a retry can cut the record-language flows short (reviews/s750a-high.md #2)
- .github/workflows/dinoreader-ios-sim.yml:711 a `simctl list devices booted` that hangs past 20 s makes a healthy simulator count as lost (reviews/s750a-high.md #3)
- .github/workflows/dinoreader-ios-sim.yml:716 a simulator lost on the second try is replaced only before the next flow's second try, and a replacement skips the Maestro driver warm-up (reviews/s750a-high.md #4)
- .github/scripts/ios-sim-duo-replace.test.mjs:184 the replacement-time test compares literals and does not read the caps from `ios-sim-replace.sh` (reviews/s750a-high.md #5)
- .github/scripts/ios-sim-duo-record-names.sh:16 a `takeScreenshot` written another way gives fewer names, so a lost picture could pass; no shipped flow is written that way (reviews/s750a-high.md #6)
- .github/scripts/ios-sim-duo-replace.sh:23 the `mktemp` file is never removed (reviews/s750a-high.md #7)
- .github/scripts/ios-sim-duo-replace.test.mjs:171 the loop test only matches the workflow text and does not run the replacement block under `bash -e` (reviews/s750a-medium.md #2)
- .github/scripts/ios-sim-duo-replace.sh:37 a call cut off during the shelf copy prints no udid, so the loop keeps the old one while GITHUB_ENV names the new one (reviews/s750a-medium.md #3)
- .github/workflows/dinoreader-ios-sim.yml:729 after a replacement with failed packages the log says "no usable replacement simulator", and nothing marks that later flows run without the full shelf (reviews/s750a-medium.md #4)
- tools/emulator/store-captions.ps1:429 on the ring path a clock reaching below row 458 can be accepted and left on the cover; no shipped raw does this (reviews/s750a-a6-medium.md #1)
- tools/dino/promo/store/store-media.mjs:55 `stills` and `cut` still paint the whole StatusBox, which would cut the new cover's top if the preview were redone from shots taken after A1 (reviews/s750a-a6-medium.md #2)
- tools/emulator/test-store-captions.ps1:357 no test goes through `New-FramedShot` with a ring picture (reviews/s750a-a6-medium.md #3)
- src/Dino/DinoReader.App/ReadingPage.xaml:42 open, part E: held sideways, the "Reading page N" pill (`WanderPill`, centred, top margin 18) covers the first words of the caption card's first line; a layout bug older than this slice, not on part E's Touches (seen on the S21, E1)
- src/Dino/DinoReader.Core/PictureTextBook.cs:131 the `ScrollTargetFor` fallback compares the start line's unrounded top with rounded offsets; same claim as `s750e-medium-8bafab707.md` #1 under *From review* (reviews/s750e-high.md #2)
- src/Dino/DinoReader.Core/CaptionDrag.cs:99 `BeginsSideways` lets the velocity override the translation, so a mostly vertical drag with a sideways jitter at its start can begin the iOS pan as sideways (reviews/s750e-high.md #3)
- src/Dino/DinoReader.Core/PictureTextBook.cs:91 the padding wiring tests cannot catch the padding put back on the label while the same methods are still called (reviews/s750e-high.md #4)
- src/Dino/DinoReader.App/AndroidCardScroll.cs:27 `SecondFinger` is cleared only by the next window-level Down, so a late swipe answer after a two-finger touch is dropped silently (reviews/s750e-high.md #5)
- src/Dino/DinoReader.App/ReadingSurface.cs:574 the touch number is read when the recogniser answers, so an answer that arrives after the next Down carries the new number (reviews/s750e-medium.md #1)
- src/Dino/DinoReader.Core/CaptionDrag.cs:176 `sameTouch` never expires: a swipe with no Down seen would be refused from then on; no shipped path reaches it (reviews/s750e-medium.md #2)
- tests/Dino/DinoReader.Tests/PictureTextBookTests.cs:775 no test of a two-finger refusal followed by a valid swipe on a touch number (reviews/s750e-medium.md #3)
- src/Dino/DinoReader.App/ReadingSurface.cs:574 a swipe that turns nothing (first or last page) still blocks the next swipe for 200 ms on iOS and Windows (reviews/s750e-medium-8bafab707.md #2)
- src/Dino/DinoReader.App/AndroidCardScroll.cs:140 a second finger's PointerDown replaces the first finger's press, so with a thumb on the picture a card touch can follow the second finger (reviews/s750e-medium-8bafab707.md #3)
- src/Dino/DinoReader.Core/CaptionDrag.cs:34 the blank line between `SwipeLength` and `_startX` is gone (reviews/s750e-medium-8bafab707.md #4)
- src/Dino/DinoReader.App/PictureTextPages.cs:1029 at the very end of a long page with equal line boxes the fade covers 14 dp of the first visible line box; not reached on the S21, not checked on iOS or Windows (reviews/s750e-medium-device-fixes.md #1)
- src/Dino/DinoReader.App/PictureTextPages.cs:42 the fade's 4 dp soft tail reaches past the 3 dp the code treats as blank above the letters (`BlankAboveLetters`), so tall accents or Farsi marks could be faintly covered (reviews/s750e-medium-device-fixes.md #3)
- .maestro/dino/text-card-cut-lines.yaml:463 the flow still passes when every swipe turns two pages, and its comment says it would not; an `expect-no-log` for the turns 9 to 10 and 6 to 7 would catch it (reviews/s750e-medium-flow-step14.md #1)
- .maestro/dino/text-card-cut-lines.yaml:461 "a sideways swipe moved the card" means step 14's drag or fling with the phone held sideways, not a page swipe (reviews/s750e-medium-flow-step14.md #2)
- .maestro/dino/text-card-cut-lines.yaml:482 the drag and the fling write the same `page=3` marker, so one of the two missing the card goes unnoticed (reviews/s750e-medium-flow-step14.md #3)
- (part D) src/Dino/DinoReader.Core/NewBooksPush.cs:206 a kill between the two writes of a no keeps the yes (reviews/s750d-high.md #1)
- (part D) src/Dino/DinoReader.Core/NewBooksUsage.cs:31 a failed save of the shown time is swallowed with no log (reviews/s750d-high.md #2)
- (part D) src/Dino/DinoReader.Core/NewBooksPush.cs:397 that topic subscriptions go with the token is assumed, not proven (reviews/s750d-high.md #3)
- (part C) site/dino/privacy.html:44 the summary (also elinsoft-site `privacy.astro:44`) says the settings file is fetched at every start, but it is also fetched when the app comes back to the front (reviews/s750c-medium.md #1, reviews/s750c-el-high.md #4)
- (part C) site/dino/privacy.html:65 names the subscription card's links, though Slice 648 removed that card (reviews/s750c-medium.md #2)
- (part C) site/dino/privacy.html:125 the memory the phone had left is loosely worded, on iPhone it is the app's own headroom; in elinsoft-site `privacy.astro:123` the summary also does not list the new report fields (reviews/s750c-medium.md #3, reviews/s750c-el-high.md #3)
- (part C) site/dino/privacy.html:219 the permission paragraph leaves out the read-aloud foreground service, wake lock and vibrate permissions; older than part C (reviews/s750c-medium.md #4)
- (part C) site/dino/index.html:139 says the tour picks a first free book; the person taps one, and offline none shows (reviews/s750c-medium.md #5)
- (part C) site/dino/index.html:161 says the Books tab is behind the grown-ups gate, but Books is never locked and Playlists is (`CornerTabs.cs:502`, `GalleryPage.xaml.cs:2358`); older than this slice (found by reviews/s750c-uk-high.md #1)
- (part C) .github/scripts/check-elinsoft-privacy.test.mjs:41 no test covers a stalled answer body (reviews/s750c-medium.md #6)
- (part C) .github/scripts/test-map.mjs:488 the header comment names only the worktree location of the test record; fix in the ClaudeSkills original first (reviews/s750c-medium-2.md #1)
- (part C) elinsoft-site src/data/links.ts:70 the purchases row says they sit behind the gate, with no mention of the one-time store tour (reviews/s750c-el-high.md #1)
- (part C) elinsoft-site src/pages/dino/privacy.astro:64 the sentence about no links for children is stronger than the exceptions that follow it; fix the source page here first (reviews/s750c-el-high.md #2)
- (part C) elinsoft-site src/pages/dino/privacy.astro:217 says the progress notice shows, which it may not with notifications refused (reviews/s750c-el-high.md #5)
- (part C) elinsoft-site src/pages/dino/privacy.astro:140 the three exceptions omit the Sonos hand-off and the store redeem pages; older than part C (reviews/s750c-el-high.md #6)
- (part C) sirous.uk src/data/products.ts:372 one-off purchase or subscription reads as two different sets of books (reviews/s750c-uk-high.md #2)
- (part C) sirous.uk src/data/products.ts:372 says buying is behind the gate, with no mention of the one-time store tour (reviews/s750c-uk-high.md #3)
- (part C) sirous.uk src/data/products.ts:339 says ages 3 to 9 (also line 346), the app's own site says 1 to 9; older than part C (reviews/s750c-uk-high.md #4)
- (part C) sirous.uk src/data/products.ts:372 the store claims have no source inside that repo; the high review checked them against this one (reviews/s750c-uk-medium.md #1)
- (part C) sirous.uk src/data/products.ts:372 lines 372 and 403 listed different things behind the gate; the fix rewrote both, and only 372 names buying and backup (reviews/s750c-uk-medium.md #2)
- (part C) sirous.uk src/data/products.ts:372 the card text is much longer than its sibling cards (reviews/s750c-uk-medium.md #3)
- (part C) sirous.uk src/data/products.ts:339 the description reads clumsily around the free stories aside (reviews/s750c-uk-medium.md #4)
- (part D) tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:249 the source-reading helper runs into the next member for expression-bodied methods (reviews/s750d-high.md #4)
- (part T) src/Dino/DinoReader.App/OnboardingVoicePage.cs:124 two statements on one line (reviews/s750t-high-2.md #3)
- (part T) tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:90 a truncated narrator track still passes for fa/ar (reviews/s750t-medium.md #1)
- (part T) src/Dino/DinoReader.Core/LabelFit.cs:28 the 0.75 floor cuts a label longer than that with "...", as the Turkish "Çalma list..." did on the emulator (cloud review of ee1108d9, PR #2703 comment, #2)
- (part T) tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:35 `RuleDifferences` compares a reference-typed rule member other than a string collection with `Equals`, so a new translation-only language with its own instance would be reported as having a speaker parser; test noise only (cloud review of ee1108d9, PR #2703 comment, #6)
- (part L) tools/desktop-vm/checks/_lib.ps1:321 `Wait-Until` does not catch errors from its condition, so a UI Automation exception while the rail is rebuilding ends the 10 s look-again on the first look; inferred from code (reviews/s750l-pc-medium-5.md #1)
- (part L) tools/desktop-vm/checks/_lib.ps1:325 the diagnostic re-read in the `catch` is unguarded: a UI Automation error there replaces the `FAIL Enter-KidsShelf` message (reviews/s750l-pc-medium-5.md #2)
- (part L) tools/desktop-vm/checks/_lib.ps1:318 (older than this change) with no countdown chip, one look that finds the lock reading neither state still returns as if the shelf were locked (reviews/s750l-pc-medium-5.md #3)
