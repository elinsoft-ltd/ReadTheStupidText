### Slice 507 — RTST maintenance mode: no RTST builds, tests, releases or agent work
**Product:** Shared

*Plan-cleanup check 2026-12-05 (night): verdict close. PR #1559 merged 2026-12-05T21:30:34Z; every Work item is built and the triggers on `origin/main` match (release-rtst, android, ios, windows: `workflow_dispatch`/`workflow_call` only; tests.yml keeps `pull_request` for the shared job; testflight-external and store-screenshots default `dino`). No `release-rtst` run started after the merge (the push runs at 21:19 and 21:30:14 UTC predate it; the later merges started none). Run 47570355053 (workflow_dispatch, 21:17:52Z, every build job skipped) ran on sha 918611e, before this slice, so it does not break the rule; with no `push` trigger left, the batch release driver now skips release-rtst.*

*Built 2026-12-05.* Reviews: high and medium passes found no blocking issue (nits only; the stale `.github/CLAUDE.md` and
`site-checks.yml` comments were fixed, the rest left as comment-only nits). Planned and built in one go on the owner's "plan and build it right away".

**Touches:** `.github/workflows/android.yml`, `.github/workflows/ios.yml`, `.github/workflows/windows.yml`, `.github/workflows/tests.yml`, `.github/workflows/release-rtst.yml`, `.github/workflows/testflight-external.yml`, `.github/workflows/store-screenshots.yml`, `.github/scripts/*.test.mjs`, `CLAUDE.md`, `.github/CLAUDE.md`, `plan.md`, `docs/plan/unverified.md`, `docs/plan/slices/507-rtst-maintenance-mode.md`

Why: the owner put Read The Stupid Text in maintenance mode (2026-12-05): "Rtst is on maintanance mode. I dont want to spend any
time/resources/tokens on them and dont want to waste any test in production or anywhere on what it does. I am not going to roll out
anything. all my work is on dino and if changing it by mistake fucks rtst, it is fine."

Decisions (owner's answers to RefineScope, 2026-12-05: "1- ok, 2- ok 3- ok 4- yes"):

1. RTST's pull-request checks (Android, iOS and Windows builds, RTST's own unit tests) no longer run on pull requests; each stays
   startable by hand (`workflow_dispatch`).
2. Every automatic RTST release stops: no RTST release on a merge to `main`, no RTST in the daily TestFlight external job, no RTST
   in the store-screenshots default. All stay startable by hand.
3. A Dino or shared change that breaks RTST is fine: Dino work never builds, tests or fixes RTST. The RTST code stays in the repo as it is.
4. Agents follow one rule: RTST is in maintenance mode (root `CLAUDE.md`). Reviews don't flag RTST breakage, no device test runs RTST,
   no new RTST slices are written, open RTST plan lines are parked, and shared code is tested only through Dino.

Work:

- [x] `android.yml`, `ios.yml`, `windows.yml`: drop the `pull_request` trigger; keep `workflow_dispatch` and `workflow_call`.
- [x] `tests.yml`: the `rtst` job never runs on a pull request; its phone-script self-tests (also used by Dino's phone runs) move to the `shared` job; the RTST-only path triggers go.
- [x] `release-rtst.yml`: drop the `push` trigger; keep `workflow_dispatch`.
- [x] `testflight-external.yml`: the scheduled run and the hand-run default send Dino only (`rtst` stays a hand choice).
- [x] `store-screenshots.yml`: default app `dino`.
- [x] Root `CLAUDE.md`: a short *RTST is in maintenance mode* section with decisions 3 and 4; `.github/CLAUDE.md`: one line on the stopped RTST triggers.
- [x] `plan.md` and `docs/plan/unverified.md`: park the open RTST lines (Outstanding work, the RTST device checks) under one "parked, maintenance mode (Slice 507)" note.

- [x] `.github/scripts/ship-targets.test.mjs` (and any other node test that compares a workflow's `push.paths` / `pull_request.paths`
  with `ship-targets.mjs`, e.g. `site-checks-needed`): skip or drop the checks for the RTST workflows whose triggers went, so
  `release-scripts.yml` / `tools-selftests.yml` stay green. `release-rtst.yml`'s `site-checks` job (the Worker tests on a push) no
  longer runs on merges; `site-checks.yml` on pull requests still does, so nothing is lost for the Worker.
- [x] `batch-release.mjs` (ClaudeSkills) already skips a workflow with no `push` trigger (`parseOn` returns `push: null`); no change.

**Verification:** `actionlint`-style YAML parse of each changed workflow (`node -e` with the `yaml` package, or `python -c "import yaml"`);
after merge, the merge's own push runs no `release-rtst` run (`gh run list --workflow release-rtst.yml --limit 3`), and this PR's
checks list no RTST Android/iOS/Windows build and no `rtst` test job.
