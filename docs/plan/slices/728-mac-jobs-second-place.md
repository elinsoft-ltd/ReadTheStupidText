# Slice 728 — Do more with fewer GitHub Mac jobs
**Product:** Dino

*Built: parts A (merged as PR #2488, 7e14e902f), C (PR #2484, 0bd03a4e9) and D (PR #2487, 33eacd38f) merged 2026-12-24; part B merged as PR #2566 (0af775356) on 2026-12-25. The after numbers are still to be read.*

**Settled (owner, 2026-12-24, about buying a Mac mini or renting Macs):** "I am not rich enough to do that! we should do with github's free ones." No paid Mac service and no Mac purchase (a second service such as Codemagic, Namespace, paid Xcode Cloud or larger runners was considered and refused).

**Plan cleanup 2026-12-25: close.** All items of parts A to D are built and on `origin/main` (PRs #2488, #2566, #2484, #2487, all merged). The after numbers need about a week, so they are *Watch* lines in `plan.md`, not work of this slice.

**Plan cleanup 2026-12-26:** the part B number is read (median 721 s over 5 `main` runs, 766 s before; under *Not yet verified (part B)*), so its *Watch* line leaves `plan.md`. The A, C and D lines are not due yet.

**Plan cleanup 2026-12-27:** A, C and D are still not due (A and C from 2026-12-31, D from 2027-01-08). Early reading for A: `queue.mjs status` says 1.30 flows per run over 69 runs (1.26 before). `dinoreader-ios-sim.yml` is also still dispatched past the queue: of 8 such runs from 2026-12-25 to 12-27 whose logs were read, none shows a Duo store shot or stall run input in the lines read, and they ran single flows (52082375779, 52007285686, 51861396737, 52068908454, 52060281198, 52020603785, 52020112807, 51952076114), against the rule in `.github/CLAUDE.md`. So the queue's own average does not count every simulator run.

**Plan cleanup 2027-01-02 (the enforcing gap, not this slice's work):** `dinoreader-ios-sim.yml` runs since 2026-12-31 that are on no `ios-queue/batch-*` branch and have no run id in `ios-queue.json`: 1 on 12-31, 24 on 01-01, 4 on 01-02 (upper bound, logs not read). It stays an *Outstanding work* line.

**Plan cleanup 2026-12-31:** the after numbers of A and C are read; their *Watch* lines leave `plan.md` (D's stays, due 2027-01-08).
- A: `queue.mjs status` says 1.34 flows per run over 86 runs in the last 7 days (1.26 before). This counts queue runs only: of the 181 `dinoreader-ios-sim.yml` runs listed for those 7 days, 102 are not on an `ios-queue/batch-*` branch and 86 of those have no run id in the queue file, so were dispatched past it or lost their id (upper bound, logs not read; some may be the allowed Duo shot or stall runs; by day from 12-24: 8, 38, 10, 4, 4, 17, 5, none on 12-31).
- C: since 2026-12-24 20:54 UTC, 123 `dinoreader-ios` `pull_request` runs had a `build` job that really got a Mac (653 non-skipped runs checked job by job), all on branches of merged PRs: 1.13 per merged PR that had such a run (123 over 109), 0.30 per merged PR overall (123 over 404). Before: 4.2.

**Goal.** The same iPhone checks with far fewer GitHub Mac jobs and minutes. Android and Windows checks keep doing everything that does not need an iPhone.

Not this slice: the automatic retry ([Slice 633](633-small-tooling-and-cleanup-followups.md) item 18), the TestFlight upload without a Mac ([Slice 710](710-dino-testflight-upload-without-a-mac.md)), the Duo runs themselves ([Slice 444](444-dino-iphone-duo-store-screenshots-and-preview.md)).

**Tried since (read 2026-12-25):** one `dinoreader-ios-sim` build of a throwaway branch holding several unmerged branches, carrying each branch's flows (run 51847574008, `feat/s741` and `feat/s735`). A `ready_for_review` run as the only iOS build of a pull request is now tried (part C, see its notes).

**Analytics:** none: CI tooling only, nothing a user sees changes.

**Touches:** `tools/dino/ios-queue/queue.mjs` (new) (over 20 lines), `tools/dino/ios-queue/queue.test.mjs` (new) (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/scripts/ios-sim-boot.sh` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/pr-gate.yml` (under 20 lines), `.github/scripts/pr-gate.mjs` (over 20 lines), `.github/scripts/pr-gate.test.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/mac-minutes.mjs` (new) (over 20 lines), `.github/scripts/mac-minutes.test.mjs` (new) (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

**Migrations:** none

## Where the time goes (read 2026-12-24, [note](../notes/2026-12-24-mac-runners.md))

- 122 Mac hours from 2 to 24 December, about 7.9 a day from 9 to 22 December (billing).
- Simulator runs: about 45 of those hours, an **estimate** (billed minutes per day fitted against the runs that saved pictures: about 24 minutes a run).
- **Runs carry almost nothing each:** of 107 simulator runs that saved pictures (11 to 22 December), 93 had pictures from one flow, 14 from two or more (mean 1.26), though one run takes up to 12 flows ([Slice 561](561-dino-ios-checks-on-the-simulator.md)). A flow that saved no picture is not counted, so this is a lower bound.
- **Setup before the first flow is about 14 minutes** (two runs of 24 December, on the overloaded image): boot 3.6 to 4.3, Maestro warm-up 1.4 to 5.6, **app build only 1.6 to 1.9**, the rest small steps.
- The other hours are not split by billing: pull request builds (`dinoreader-ios`, about 3 to 4 minutes each on 24 December, on every push) and release builds.

Each part reports a measured before and after. No saving is promised before it is measured.

**A. One queue, batched runs**
**Touches, part A:** `tools/dino/ios-queue/queue.mjs` (new) (over 20 lines), `tools/dino/ios-queue/queue.test.mjs` (new) (over 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)
**Waits for:** none

1. [x] **A1.** The probe: dispatch one run with 3 ready flows on `main`, record its minutes per step here beside a one-flow run.
- [x] **A2.** `queue.mjs add <flow> [--branch <b>]`, `run` and `status`. The queue is one file on the PC beside the worktrees (not in git, so no slice edits a shared file). `run` groups entries that can share a build and simulator (same build type and device; at most 12), dispatches, reads the `FLOW PASS|FAIL` lines and writes each entry's answer. It runs when a session needs an answer and at the end of a wave or night, taking everything waiting.
- [x] **A3.** How code that is not merged gets in: `run` makes a throwaway branch from `origin/main`, merges the queued branches into it, dispatches on it and deletes it. It is never a pull request and never merged anywhere. A branch that conflicts is left out and named. A failure lists the branches in the batch; the fixed one goes into the next batch. Merged code needs no branch.
- [x] **A4.** The rule in `.github/CLAUDE.md`: a slice adds its iPhone check to the queue and does not dispatch `dinoreader-ios-sim` alone (Duo store shots and Release stall runs excepted: their own builds). Record flows per run before (1.26) and after over a week.

*Built (part A, 2026-12-24):* `tools/dino/ios-queue/queue.mjs` (`add <flow>`, `run [ids]`, `status`; one queue file, `D:/ReadTheStupidText-worktrees/ios-queue.json`; throwaway branches `ios-queue/batch-*`), `queue.test.mjs` (41 tests, none before) and the A4 rule in `.github/CLAUDE.md`. All `store-shot-*` flows are refused, not only the Duo ones; `add --device <pattern>` exists; `status` prints flows per run over 7 days.

*A1 probe (2026-12-24, times UTC):* run 51663278325 attempt 2, 3 flows dispatched by the queue itself on `main` plus a one-line probe branch (Java from Microsoft instead of temurin; never merged, deleted).

- Job 20:56:10 to 21:32:36 (36.4 min).
- Setup to the first flow 12.9 min: simulator boot 308 s, app build 110 s, Install Maestro 74 s, Maestro warm-up 70 s, cold start 63 s, StoreKit 36 s, workload 31 s, other steps 83 s.
- Flows 20.9 min, all three `FLOW PASS`: `onboarding-skip` 236 s, `read-back-reread-background` 473 s, `status-bar-icons` 437 s.
- Beside the one-flow run 51479202348: job 24.0 min, setup 15.0 min (boot 215 s, warm-up 337 s, build 99 s), flow step 7.6 min.
- So 12.1 job minutes per flow in the batch against 24.0 alone; one run each, not the same flows.
- The job of 51663278325 ended red although every flow passed: one crash report, SIGKILL with `XPC_EXIT_REASON_SIGTERM_TIMEOUT` at 21:23:02 (likely the app being stopped between flows, not a code crash; not reproduced). The queue shows it on every PASS of the run as a problem.
- Seen on the way: `main`'s workflow could not set up Java (temurin's Adoptium API answered 403, runs 51656106095 and 51656438014 at about 19:50; still 403 at 20:25). The fix came with PR #2460 (Slice 444), which was not on `main` for the probe; it is merged now, and `origin/main`'s `dinoreader-ios-sim.yml` sets up Java with `distribution: microsoft`.

*Changed while building:*

- A run that fails at the build or the cold start answers the batch's branch entries FAIL (they are added again after the fix); an earlier setup failure leaves them waiting.
- `.claude/test-map.json` is unchanged, though part A's *Touches* lists it: it needed no line.
- The first real run found a bug, now fixed: GitHub listed no job for a finished no-Mac attempt while creating the next one, and the queue gave up and deleted the throwaway branch. It now waits.

*From review:* no findings skipped. Three important findings, all fixed (`reviews/728a-high.md`):

- #1: `run` exited 0 with "nothing is waiting" when another session's run had already answered the caller's entry, even with FAIL.
- #2: one queued branch that did not build or crashed on cold start blocked every session's checks.
- #3: a finished run's answers were thrown away when the log download failed three times.

The two check passes found no important finding. The small findings of all three are listed below; for #1 of each check pass the review fork said important and the reviewer rated it small.
review read: reviews/728a-high.md findings 8/8 "one queued branch that does not build (or crashes on cold start) blocks every session's checks"
review read: reviews/728a-check.md findings 5/5 "a broken branch with more entries than one batch holds is merged again"
review read: reviews/728a-check2.md findings 2/2 "A jobless view that already says attempt 4 is not waited on"

#### Not yet verified

- Moved 2026-12-25 to a *Watch* line in `plan.md`: flows per run after one week of the queue (before: 1.26; `node tools/dino/ios-queue/queue.mjs status` read 1.55 over 11 runs on 2026-12-25).
- Settled 2026-12-25: a real batch of several unmerged branches, answered by the queue itself (`queue.mjs status` entries #7, #13, #18, #19, #21 from run 51847574008 with `feat/s741` and `feat/s735`).
- Moved 2026-12-25 to *Outstanding work*: A4's "at the end of a wave or night" run is a rule in `.github/CLAUDE.md` only; no driver calls it (`git grep` for `ios-queue` in ClaudeSkills `skills`, `agents`, `home` on `origin/main`: no hit).

#### Small review findings (not fixed)

- 12 lines, moved to docs/plan/small-findings.md

**B. Shorter setup**
**Touches, part B:** `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/scripts/ios-sim-setup-order.test.mjs` (new) (under 20 lines)
**Waits for:** none

- [x] **B1.** Time every setup step of at least 5 runs and write the table here.

*B1 measured (2026-12-25, seconds, read from the Actions jobs API: 21 normal, non-Duo `simulator` jobs that reached the flow step):*

Job start to the first flow: median 766 s (12.8 min), min 604, max 1122. Step medians: .NET 14, workload 27, StoreKit 34, Java 8, restore 12, build 90, boot 218, show device 47, Maestro install 55, app install 22, cold start 44, warm-up 133.

| run (attempt) | .NET | workload | StoreKit | Java | restore | build | boot | show device | Maestro | app install | cold start | warm-up | other | to first flow |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 51826862306 (2) | 13 | 29 | 36 | 10 | 14 | 98 | 260 | 23 | 38 | 26 | 157 | 195 | 20 | 919 |
| 51826557543 (1) | 24 | 27 | 40 | 7 | 12 | 110 | 235 | 27 | 101 | 27 | 205 | 106 | 18 | 939 |
| 51823557888 (3) | 14 | 25 | 28 | 6 | 10 | 73 | 292 | 4 | 28 | 25 | 40 | 356 | 17 | 918 |
| 51823500715 (1) | 11 | 23 | 20 | 6 | 8 | 65 | 164 | 4 | 127 | 18 | 41 | 104 | 13 | 604 |
| 51818881032 (1) | 6 | 26 | 30 | 0 | 11 | 84 | 160 | 101 | 72 | 22 | 45 | 116 | 112 | 785 |
| 51806514614 (3) | 12 | 28 | 34 | 10 | 15 | 89 | 201 | 52 | 55 | 22 | 37 | 123 | 16 | 694 |
| 51804350929 (1) | 16 | 27 | 31 | 14 | 11 | 82 | 187 | 60 | 43 | 23 | 62 | 98 | 23 | 677 |
| 51798799851 (3) | 14 | 36 | 39 | 7 | 15 | 101 | 282 | 26 | 38 | 23 | 36 | 326 | 22 | 965 |
| 51795126523 (1) | 17 | 34 | 30 | 6 | 18 | 81 | 175 | 44 | 80 | 15 | 60 | 133 | 18 | 711 |
| 51793325749 (1) | 13 | 27 | 35 | 7 | 12 | 94 | 235 | 58 | 45 | 25 | 47 | 103 | 23 | 724 |
| 51783543577 (1) | 14 | 33 | 34 | 7 | 13 | 88 | 198 | 99 | 49 | 22 | 44 | 92 | 19 | 712 |
| 51782335957 (1) | 11 | 29 | 34 | 7 | 11 | 109 | 255 | 86 | 56 | 20 | 45 | 112 | 35 | 810 |
| 51779516430 (1) | 12 | 28 | 25 | 9 | 12 | 81 | 218 | 15 | 33 | 19 | 42 | 199 | 16 | 709 |
| 51776817379 (1) | 10 | 34 | 22 | 6 | 13 | 70 | 184 | 13 | 30 | 13 | 120 | 84 | 18 | 617 |
| 51772914069 (3) | 10 | 29 | 48 | 8 | 12 | 108 | 209 | 92 | 59 | 21 | 37 | 325 | 20 | 978 |
| 51772381537 (1) | 9 | 23 | 33 | 11 | 12 | 90 | 257 | 52 | 67 | 22 | 45 | 116 | 19 | 756 |
| 51759903146 (1) | 17 | 25 | 43 | 9 | 14 | 98 | 220 | 20 | 103 | 25 | 41 | 135 | 16 | 766 |
| 51702127803 (1) | 19 | 38 | 41 | 18 | 12 | 111 | 241 | 44 | 63 | 24 | 43 | 349 | 21 | 1024 |
| 51698563819 (1) | 21 | 27 | 25 | 10 | 14 | 79 | 189 | 47 | 35 | 19 | 50 | 225 | 16 | 757 |
| 51682327526 (1) | 15 | 26 | 36 | 17 | 0 | 323 | 166 | 142 | 69 | 20 | 39 | 177 | 20 | 1050 |
| 51676846631 (2) | 20 | 27 | 34 | 8 | 11 | 111 | 244 | 79 | 50 | 24 | 40 | 457 | 17 | 1122 |
- [x] **B2.** Shorten the largest ones (on today's two runs: simulator boot, Maestro warm-up and install, the device type step). Do steps side by side where they do not depend on each other. Report minutes to the first flow before and after.
- [x] **B3.** Reusing the built app saves at most the build's 2 minutes, and the Actions cache is nearly full (9.7 of 10 GB, mostly Windows NuGet): build nothing for it unless B1 shows a build far longer than that. No Actions artifacts either way (zero-artifacts rule). Settled by B1: the build's median is 90 s (max 323 s, in one run), not far longer than 2 minutes, so no cache and no artifacts.

*Tried and dropped (2026-12-25):* the first design booted the simulator in the background beside the build (a "Start the simulator boot (background)" step, a wait step, `BG_BOOT`). Real run 51835698343 (branch head f158ad3b, one flow, FLOW PASS) made setup slower: 1133 s from job start to the first flow, against a median of 766 s (min 604, max 1122) over 21 runs before. The boot competed with everything beside it: .NET MAUI workload install 370 s (before: median 27 s; its retry hit the 120 s limit twice, one try from failing the job), StoreKit XCFramework 285 s (34), Java 28 s (8), Maestro install 79 s (55), restore 29 s (12), build 177 s (90); the boot itself took 226 s. It is removed completely, with its test.

*Built (part B, 2026-12-25, PR #2566):* two changes against `main` in `dinoreader-ios-sim.yml`, for every run:
- "Install Maestro" (same body and limit) runs right after the Java setup, before the restore and the build, so before the boot, while the Mac is quiet.
- "Show the booted device type and runtime" is removed (log only; `ios-sim-boot.sh` already logs runtime and device type).

"Boot an iPhone simulator" is the single foreground step it is on `main`, after the build. `ios-sim-setup-order.test.mjs` fails when Maestro's install comes after the boot, or the boot is no longer one foreground step after the build.

*After (part B):* real run 51846464247 (head 29e92a29d, one flow, FLOW PASS) reached the first flow 675 s (11.2 min) after job start, against the before median of 766 s (12.8 min, min 604, max 1122, 21 runs). One run only, and the spread is larger than the difference, so it does not prove a gain of that size. Step times in it: Maestro install 16 s (before median 55), workload 38, build 86, boot 275 (before median 218), app install 23, cold start 45, warm-up 98; the removed device step was median 47 s. Simulator boot and driver warm-up, the largest steps, are not shortened.

*From review (part B):* important findings: 0 in both passes. One small finding is listed under *Small review findings* below; the others, lines reconstructed after the reviews:

- Skipped #1 (`reviews/s728b-high.md`): "so the subshell still writes rc=137" - moot: it is about the first design's background boot, which was removed with its test (*Tried and dropped* above). reconstructed
- Skipped #2 (`reviews/s728b-high.md`): "the wait is skipped, so $dir/env and $dir/summary are never handed over" - moot: the wait step belonged to the removed first design. reconstructed
- Skipped #3 (`reviews/s728b-high.md`): "now runs before the build for every run, including Duo and release_spans" - the *Built* note above says both changes are for every run. reconstructed
- Skipped #4 (`reviews/s728b-high.md`): "A slower contended boot could hit the 600 s limit and burn a retry" - moot: nothing boots beside the build since the first design was removed. reconstructed
- Skipped #5 (`reviews/s728b-high.md`): "is not written into .github/CLAUDE.md in this diff" - `.github/CLAUDE.md` is left to the index pass. reconstructed
- Skipped #2 (`reviews/s728b-medium.md`): "can't be checked from the repo" - reason unrecorded. reconstructed

#### For CLAUDE.md (lifted 2026-12-25)

- Nothing heavy runs beside a simulator's first boot on the `xcode-27` runner. (Slice 728: docs/plan/slices/728-mac-jobs-second-place.md)

#### Not yet verified (part B)

- [x] [session] Median minutes to the first flow over several runs after the merge (before: 766 s; one after run: 675 s). Read 2026-12-26 (Actions jobs API, job start to "Run the flow", non-Duo `simulator` jobs, latest attempt):
  - The 5 runs dispatched on `main` since 2026-12-25 21:45 UTC: median **721 s** (12.0 min; min 611, max 1035), 45 s under the before median. Runs 52007285686 (611), 51998951048 (736), 51909236049 (1035), 51861396737 (639), 51855762596 (721).
  - 30 runs whose head holds part B (those 5, the `ios-queue` batch branches and `feat/s701f`; the Slice 744 probe branches left out): median 698.5 s (min 458, max 1054).
  - The before range was 604 to 1122 s over 21 runs; the ranges overlap widely.

#### Small review findings (not fixed)

- .github/scripts/ios-sim-setup-order.test.mjs:12 `at()` returns -1 for a renamed step, so one assertion can pass vacuously (reviews/s728b-medium.md #1)

**C. Draft pull requests stop building on the Mac**
**Touches, part C:** `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/pr-gate.yml` (under 20 lines), `.github/scripts/pr-gate.mjs` (over 20 lines), `.github/scripts/pr-gate.test.mjs` (over 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines)
**Waits for:** none

- [x] **C1.** `dinoreader-ios` skips a draft and runs on `ready_for_review` (release calls unchanged). `pr-gate` counts a skipped job as passed and does not run on `ready_for_review` today, so it gets that event too: otherwise the draft's green `all-checks` would let a merge happen before the iOS build.
- [x] **C2.** Show it on the part's own pull request: no Mac job while draft; on ready the iOS job starts and `all-checks` waits for it; a failing build blocks. Report `dinoreader-ios` runs per merged pull request before and after.

*Built (part C, 2026-12-24):* `dinoreader-ios` skips its job on a draft and runs on `ready_for_review`; release calls are unchanged. `pr-gate` also runs on `ready_for_review`.

*Changed while building:* marking a PR ready cancels the draft's older run, and `pr-gate.mjs` would have counted that cancelled run as a failure. It now ignores a `cancelled` pull request run when a newer run of the same workflow and branch exists that is itself neither skipped nor cancelled. A failed run always counts. `ship-targets.test.mjs` accepts exactly the new `types` line. Known limit, the same as before this change: two cancelled runs that left no check run at all still pass.

*Shown on PR #2484 (C2), all times UTC 2026-12-24:*

- Draft: `dinoreader-ios` run 51653821021 skipped, no runner, and `all-checks` green (pr-gate run 51653820998). The same on the draft's next push (51655345190 and 51655344940).
- Ready at 19:50:41 with a temporary step that fails on purpose: new runs 51656193744 (`dinoreader-ios`) and 51656193749 (`pr-gate`) were created 4 seconds later. `all-checks` waited for the iOS build and the PR read BLOCKED at all six reads between 19:51:03 and 19:52:53.
- The iOS job waited about 15 minutes for a Mac, then failed at the temporary step; `all-checks`, the one check `main` requires, failed at 20:17:07 with "Failed checks (stood 10 minutes, nothing running): build: failure". After that the PR read DIRTY because of a docs conflict with `main`, so the merge state itself was not read as blocked by the failure; the failed required check is the evidence. The temporary step was reverted.

*Before number:* 49 `pull_request` runs of `dinoreader-ios` from 00:00 to 19:28 UTC on 2026-12-24 (ids 51475643358 to 51652816552: 34 success, 8 failure, 6 cancelled, 1 in progress). 42 of them belong to the 10 PRs merged by then: 4.2 runs per merged PR. About 415 minutes in all, approximate (run start to last update).

*Watch:* the after number needs about a week of merged PRs. Count only runs whose job really ran (a skipped draft run uses no Mac) per merged PR and compare with 4.2.

*Index pass, done 2026-12-24 (part C):* in `.github/CLAUDE.md`, the `all-checks` rule: "`dinoreader-ios` skips drafts and runs when the PR is marked ready; let the draft's `pr-gate` finish before `gh pr ready`" and "`all-checks` ignores a cancelled run that a newer real run replaced". Add the *Watch* line above to `plan.md`.

*Review:* `reviews/s728c-high.md` (1 important, 3 small: 1, 2 and 4 fixed, 3 skipped), `reviews/s728c-medium.md` (clean), `reviews/s728c-check.md` (clean, after the merge of `main`).

**D. Watch the number**
**Touches, part D:** `.github/scripts/mac-minutes.mjs` (new) (over 20 lines), `.github/scripts/mac-minutes.test.mjs` (new) (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [x] **D1.** `mac-minutes.mjs` prints Mac minutes per day and week from the billing API (run on the PC; the workflow token cannot read billing). The index pass adds a *Watch* line in `plan.md` with the baseline: 6,605 minutes 9 to 22 December.
- [x] **D2.** Done 2026-12-24, about 19:08 UTC (owner: yes): run and log retention raised from 1 day to 90, read back as `{"days":90,"maximum_allowed_days":90}`. No workflow used `upload-artifact` and the repo held 0 artifacts, so the 500 MB quota is not touched. Runs from before the change keep the 1-day period: [GitHub's docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository) say a new period applies only to new runs and logs.

*Built (part D, 2026-12-24):* `.github/scripts/mac-minutes.mjs` prints this repo's Mac minutes per day (UTC), per week (from Monday) and a total, from the billing usage API. It takes `--from` and `--to`; the default is the 14 full days up to yesterday. It has 4 tests.

*Changed while building:* `.claude/test-map.json` is unchanged, though part D's *Touches* lists it: its `.github/**` line already picks both new files.

*Index pass, done 2026-12-24 (D1):* add the *Watch* line in `plan.md`, with the baseline of 6,605 minutes 9 to 22 December and the command `node .github/scripts/mac-minutes.mjs --from <d> --to <d>`.

*Baseline (part D's before number):* the real run for 9 to 22 December printed 6605 minutes, 7.9 hours a day. Weeks: from 7 December 2322 (5 of 7 days), from 14 December 3239, from 21 December 1044 (2 of 7 days).

*From review:* no findings skipped. Important findings: 0. One small finding, listed under *Small review findings* at the end of this file.
review read: reviews/728d-high.md findings 1/1 "A week that has not finished can print as a complete one"

**Verification.** Per part, the before and after numbers above, written here with the run ids.

#### From review

- Skipped #3 (`reviews/s728c-high.md`): "The `Touches, part C` line omits `.github/scripts/pr-gate.mjs` and `.github/scripts/ship-targets.test.mjs`, which the diff changes (parallel-check reads that line)." - small and not promoted, so listed here and not fixed in this PR; at the index pass the "waits for every other check run" sentence in `.github/CLAUDE.md` should also mention superseded runs. The Touches lines were widened in this docs step.

review read: reviews/s728c-high.md findings 4/4 "A newest run cancelled before it creates any check run still supersedes an older failed run"
review read: reviews/s728c-medium.md findings 0/0 "A newer `skipped` or `cancelled` run no longer supersedes an older one"
review read: reviews/s728c-check.md findings 0/0 "`.github/workflows/dinoreader-ios.yml` has no probe step"

#### Small review findings (not fixed)

- 1 line (part D), moved to docs/plan/small-findings.md

## Review

Part B:

review read: reviews/s728b-high.md findings 5/5 "test cannot reach the path it names"
review read: reviews/s728b-medium.md findings 2/2 "returns -1 for a missing or renamed step"
