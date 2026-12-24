# Slice 728 — Do more with fewer GitHub Mac jobs
**Product:** Dino

*In progress: part D (Watch the number) built 2026-12-24, not merged. Planned the same day (new, then rewritten after the owner's decision).*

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

1. [ ] **A1.** The probe: dispatch one run with 3 ready flows on `main`, record its minutes per step here beside a one-flow run.
- [ ] **A2.** `queue.mjs add <flow> [--branch <b>]`, `run` and `status`. The queue is one file on the PC beside the worktrees (not in git, so no slice edits a shared file). `run` groups entries that can share a build and simulator (same build type and device; at most 12), dispatches, reads the `FLOW PASS|FAIL` lines and writes each entry's answer. It runs when a session needs an answer and at the end of a wave or night, taking everything waiting.
- [ ] **A3.** How code that is not merged gets in: `run` makes a throwaway branch from `origin/main`, merges the queued branches into it, dispatches on it and deletes it. It is never a pull request and never merged anywhere. A branch that conflicts is left out and named. A failure lists the branches in the batch; the fixed one goes into the next batch. Merged code needs no branch.
- [ ] **A4.** The rule in `.github/CLAUDE.md`: a slice adds its iPhone check to the queue and does not dispatch `dinoreader-ios-sim` alone (Duo store shots and Release stall runs excepted: their own builds). Record flows per run before (1.26) and after over a week.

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

- [x] **D1.** `mac-minutes.mjs` prints Mac minutes per day and week from the billing API (run on the PC; the workflow token cannot read billing). The index pass adds a *Watch* line in `plan.md` with the baseline: 6,605 minutes 9 to 22 December.
- [x] **D2.** Done 2026-12-24, about 19:08 UTC (owner: yes): run and log retention raised from 1 day to 90, read back as `{"days":90,"maximum_allowed_days":90}`. No workflow used `upload-artifact` and the repo held 0 artifacts, so the 500 MB quota is not touched. Runs from before the change keep the 1-day period: [GitHub's docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository) say a new period applies only to new runs and logs.

*Built (part D, 2026-12-24):* `.github/scripts/mac-minutes.mjs` prints this repo's Mac minutes per day (UTC), per week (from Monday) and a total, from the billing usage API. It takes `--from` and `--to`; the default is the 14 full days up to yesterday. It has 4 tests.

*Changed while building:* `.claude/test-map.json` is unchanged, though part D's *Touches* lists it: its `.github/**` line already picks both new files.

*Index pass, still to do for D1:* add the *Watch* line in `plan.md`, with the baseline of 6,605 minutes 9 to 22 December and the command `node .github/scripts/mac-minutes.mjs --from <d> --to <d>`.

*Baseline (part D's before number):* the real run for 9 to 22 December printed 6605 minutes, 7.9 hours a day. Weeks: from 7 December 2322 (5 of 7 days), from 14 December 3239, from 21 December 1044 (2 of 7 days).

*From review:* no findings skipped. Important findings: 0. One small finding, listed under *Small review findings* at the end of this file.
review read: reviews/728d-high.md findings 1/1 "A week that has not finished can print as a complete one"

**Verification.** Per part, the before and after numbers above, written here with the run ids.

#### From review

- Skipped #3 (`reviews/s728c-high.md`): "The `Touches, part C` line omits `.github/scripts/pr-gate.mjs` and `.github/scripts/ship-targets.test.mjs`, which the diff changes (parallel-check reads that line)." - small and not promoted, so listed here and not fixed in this PR; at the index pass the "waits for every other check run" sentence in `.github/CLAUDE.md` should also mention superseded runs.

#### Small review findings (not fixed)

- .github/scripts/mac-minutes.mjs:33 A hand-typed `--to` of today or later counts unfinished days as whole ones, so an unfinished week can print as complete (reviews/728d-high.md #1)
