# Slice 728 — Do more with fewer GitHub Mac jobs
**Product:** Dino

*In progress: part A (728a) built 2026-12-24, not merged.*

**Settled (owner, 2026-12-24, about buying a Mac mini or renting Macs):** "I am not rich enough to do that! we should do with github's free ones." No paid Mac service and no Mac purchase (a second service such as Codemagic, Namespace, paid Xcode Cloud or larger runners was considered and refused).

**Goal.** The same iPhone checks with far fewer GitHub Mac jobs and minutes. Android and Windows checks keep doing everything that does not need an iPhone.

Not this slice: the automatic retry ([Slice 633](633-small-tooling-and-cleanup-followups.md) item 18), the TestFlight upload without a Mac ([Slice 710](710-dino-testflight-upload-without-a-mac.md)), the Duo runs themselves ([Slice 444](444-dino-iphone-duo-store-screenshots-and-preview.md)).

**Untried:** one `dinoreader-ios-sim` build of a throwaway branch holding several unmerged branches, carrying each branch's flows; and a `ready_for_review` run as the only iOS build of a pull request.

**Analytics:** none: CI tooling only, nothing a user sees changes.

**Touches:** `tools/dino/ios-queue/queue.mjs` (new) (over 20 lines), `tools/dino/ios-queue/queue.test.mjs` (new) (over 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/scripts/ios-sim-boot.sh` (under 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/pr-gate.yml` (under 20 lines), `.github/scripts/pr-gate.test.mjs` (under 20 lines), `.github/scripts/mac-minutes.mjs` (new) (over 20 lines), `.github/scripts/mac-minutes.test.mjs` (new) (under 20 lines), `.claude/test-map.json` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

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

- [session] Flows per run after one week of the queue (before: 1.26; `node tools/dino/ios-queue/queue.mjs status`).
- [session] A real batch of several unmerged branches, and the queue reading its own answer to the end from GitHub (the probe's run was judged from the downloaded log because the queue process had already stopped on the bug above).
- [session] A4's "at the end of a wave or night" run is a rule in `.github/CLAUDE.md` only; no driver calls it.

#### Small review findings (not fixed)

- tools/dino/ios-queue/queue.mjs:522 A file held open during cleanup can leave a full checkout behind and delays deleting the throwaway branch (reviews/728a-high.md #4)
- tools/dino/ios-queue/queue.mjs:522 A `run` killed during `git worktree add` leaves a locked worktree that is retried for ever (reviews/728a-high.md #5)
- tools/dino/ios-queue/queue.mjs:700 A dispatched batch whose run was deleted blocks the queue until `ios-queue.json` is edited by hand (reviews/728a-high.md #6)
- tools/dino/ios-queue/queue.mjs:196 `ios-preview-language` can share a run with another store flow (reviews/728a-high.md #7)
- tools/dino/ios-queue/queue.mjs:610 On `main`, a dispatch with no printed run address waits for every `main` run, then says the run could not be started and drops it (reviews/728a-high.md #8)
- tools/dino/ios-queue/queue.mjs:583 A finished run whose log can never be downloaded keeps the batch and stops every later `run` (reviews/728a-check.md #1)
- tools/dino/ios-queue/queue.mjs:655 A broken branch with more entries than one batch holds is merged again by the same `run` (reviews/728a-check.md #2)
- tools/dino/ios-queue/queue.mjs:737 `run <id>` with an open entry returns only when the whole queue is done (reviews/728a-check.md #3)
- tools/dino/ios-queue/queue.mjs:259 A failed code step is judged by name only, so an outside failure in the build or cold start answers every branch entry FAIL (reviews/728a-check.md #4)
- tools/dino/ios-queue/queue.mjs:511 A flow deleted from `main` stays waiting, not GONE, when its batch also merges a branch (reviews/728a-check.md #5)
- tools/dino/ios-queue/queue.mjs:588 A jobless view that already says attempt 4 is not waited on (reviews/728a-check2.md #1)
- tools/dino/ios-queue/queue.mjs:583 The re-read checks only `status`, not `attempt` or the job list, so a later attempt that finished meanwhile is read as giving no answer (reviews/728a-check2.md #2)

**B. Shorter setup**
**Touches, part B:** `.github/workflows/dinoreader-ios-sim.yml` (over 20 lines), `.github/scripts/ios-sim-boot.sh` (under 20 lines)
**Waits for:** none

- [ ] **B1.** Time every setup step of at least 5 runs and write the table here.
- [ ] **B2.** Shorten the largest ones (on today's two runs: simulator boot, Maestro warm-up and install, the device type step). Do steps side by side where they do not depend on each other. Report minutes to the first flow before and after.
- [ ] **B3.** Reusing the built app saves at most the build's 2 minutes, and the Actions cache is nearly full (9.7 of 10 GB, mostly Windows NuGet): build nothing for it unless B1 shows a build far longer than that. No Actions artifacts either way (zero-artifacts rule).

**C. Draft pull requests stop building on the Mac**
**Touches, part C:** `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/workflows/pr-gate.yml` (under 20 lines), `.github/scripts/pr-gate.test.mjs` (under 20 lines)
**Waits for:** none

- [ ] **C1.** `dinoreader-ios` skips a draft and runs on `ready_for_review` (release calls unchanged). `pr-gate` counts a skipped job as passed and does not run on `ready_for_review` today, so it gets that event too: otherwise the draft's green `all-checks` would let a merge happen before the iOS build.
- [ ] **C2.** Show it on the part's own pull request: no Mac job while draft; on ready the iOS job starts and `all-checks` waits for it; a failing build blocks. Report `dinoreader-ios` runs per merged pull request before and after.

**D. Watch the number**
**Touches, part D:** `.github/scripts/mac-minutes.mjs` (new) (over 20 lines), `.github/scripts/mac-minutes.test.mjs` (new) (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** none

- [ ] **D1.** `mac-minutes.mjs` prints Mac minutes per day and week from the billing API (run on the PC; the workflow token cannot read billing). The index pass adds a *Watch* line in `plan.md` with the baseline: 6,605 minutes 9 to 22 December.
- [x] **D2.** Done 2026-12-24, about 19:08 UTC (owner: yes): run and log retention raised from 1 day to 90, read back as `{"days":90,"maximum_allowed_days":90}`. No workflow used `upload-artifact` and the repo held 0 artifacts, so the 500 MB quota is not touched. Runs from before the change keep the 1-day period: [GitHub's docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository) say a new period applies only to new runs and logs.

**Verification.** Per part, the before and after numbers above, written here with the run ids.
