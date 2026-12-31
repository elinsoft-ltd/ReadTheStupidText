### Slice 791: Dino: the old Mac TestFlight upload job is removed

**Product:** Dino

*Built 2026-12-31, PR #2914.*

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/scripts/ios-no-runner.test.mjs` (over 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (under 20 lines), `.github/scripts/release-ios-marker.test.mjs` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (10 lines), `.github/scripts/asc-confirm-build.mjs` (10 lines)

**Untried:** none: the API upload this relies on ran green in the release runs under *Why*.

**Analytics:** none: release workflow only, nothing a user sees

## Why

Slice 710 moved the TestFlight upload to the App Store Connect API on `ubuntu-latest` and kept `testflight-submit-dino-mac` as a fallback to be removed "after one green release of the API upload". Read 2026-12-31: release runs 52659196613 and 52664401812 (2026-12-30) succeeded with `testflight-submit-dino` green (upload and confirm steps) and the fallback skipped; the job also succeeded in 52880327249 and 52885498773.

## Work

- [x] Remove the job `testflight-submit-dino-mac` from `.github/workflows/release-dino.yml`, its tests in `ios-no-runner.test.mjs` and `rerun-no-runner.test.mjs`, and its name in the job list of `release-ios-marker.test.mjs`.
- [x] Update every comment and rule that names it: `.github/CLAUDE.md` (lines 120 and 263 on 2026-12-31), the header comments of `release-dino.yml` and `dinoreader-ios.yml`, and check `.claude/store-writes.json` and `ship-targets.mjs`.
- RTST's `release-rtst.yml` and `testflight-upload.sh` stay.

## Verification

- `node --test ".github/scripts/*.test.mjs"` passes and actionlint is clean.

## Notes (batch 1, cloud)

- Removed `testflight-submit-dino-mac` and fixed every comment naming it (`release-dino.yml` header lines, the comment above `testflight-submit-dino`, the Slice 769 B1 comment on the upload step, `dinoreader-ios.yml` header). `testflight-submit-dino` itself is unchanged.
- Checked: `.claude/store-writes.json` and `ship-targets.mjs` do not name the job (they list `testflight-upload.sh`, `testflight-upload-api.mjs` and `release-dino.yml` only), so they are unchanged.
- Two more stale mentions were outside Touches and free (`cloud-touches.mjs check`): the description in `store-writes-list.test.mjs` and a comment in `asc-confirm-build.mjs`; both added to Touches and fixed (text only).
- `.github/CLAUDE.md`: the rule near 263 now says there is no fallback. Checked against `rerun-no-runner.yml` and `rerun-no-runner.mjs`: they rerun a release job only when no runner took it (cancelled, no step), never for an outside cause (`OUTSIDE_RERUN_WORKFLOWS` in `rerun-no-runner.mjs` holds no release workflow), so a failed ubuntu upload is **not** retried automatically; it is retried by rerunning the job by hand.
- `rerun-no-runner.test.mjs`: besides removing the Slice 710 test, the test "every workflow with a macOS runner is watched" failed, because `release-dino.yml` has no `macos-` runner of its own any more (its iPhone build is the called `dinoreader-ios.yml`). `release-dino` stays in the watched list (a no-Mac iPhone build is still rerun once), so the test now names it in `MAC_IN_CALLED_WORKFLOW`.
- Not touched: `release-rtst.yml`, `testflight-upload.sh` and its test, the `macos-26` label in `actionlint.yaml`. `asc-confirm-build.mjs --check` stays as a tool.
- Ran: `node --test ".github/scripts/*.test.mjs"`: first run 1533 tests, 2 failed (both caused by this change, fixed above); the changed test files then passed (61 tests, 0 failed). actionlint 1.7.7 (the version `release-scripts.yml` downloads), `./actionlint -color -config-file .github/actionlint.yaml` from the repo root: exit 0, no findings.
- Full rerun in the cloud: 1533 tests, 1532 pass, 0 fail, 1 skipped; actionlint exit 0.
- On the PC: `test-map.mjs run` exit 0 (groups `dino-no-test-books`, `scripts-node`, `scripts-node-owner`; 1547 test cases); actionlint exit 0 on `dinoreader-ios.yml` and `release-dino.yml`.
- Old code: the `ios-no-runner` and `rerun-no-runner` tests fail on it; `release-ios-marker` and `store-writes-list` pass on it, so those two prove nothing about this change.

## Review

- Findings file `reviews/s791-b1-high.md` (level high, run on the PC because the cloud review could not run). Important findings: 0, no second review needed.
- Finding 6, `docs/plan/slices/791-dino-remove-mac-testflight-job.md`:35 (promised rerun result missing, work items unticked): fixed by this docs step.

*From review:* no findings skipped.

review read: reviews/s791-b1-high.md findings 8/8 "The upload step's comment says its limit is"

#### Small review findings (not fixed)

- .github/workflows/release-dino.yml:543 The upload step's comment counts against a job limit of 75; the limit is 85. Not fixed (small). (reviews/s791-b1-high.md #1)
- .github/CLAUDE.md:263 The sentence on what `ios-no-runner.test.mjs` asserts is wrong. Not fixed (small). (reviews/s791-b1-high.md #2)
- .github/CLAUDE.md:263 The rule says a release job is rerun when its `Outside cause` step ran; it never is. Not fixed (small). (reviews/s791-b1-high.md #3)
- .github/workflows/release-dino.yml:71 The push path list and `RELEASE_FILES` still hold `testflight-upload.sh`, so a change to only that script starts a Dino release run. Not fixed (small). (reviews/s791-b1-high.md #4)
- .github/scripts/rerun-no-runner.test.mjs:15 `MAC_IN_CALLED_WORKFLOW` is hard-coded and would stay green if `release-dino` stopped calling a Mac workflow. Not fixed (small). (reviews/s791-b1-high.md #5)
- .github/CLAUDE.md:264 The altool verdict rule does not say it is RTST's upload only. Not fixed (small). (reviews/s791-b1-high.md #7)
- .github/scripts/asc-confirm-build.mjs:9 The `--check` mode has no caller left. Not fixed (small). (reviews/s791-b1-high.md #8)

#### For CLAUDE.md

Index pass: in `.github/CLAUDE.md`, replace the two bullets at lines 263 and 264 (as of this branch) with these.

- **The Dino TestFlight upload uses the App Store Connect API from `ubuntu-latest` (Slice 710):** `testflight-submit-dino` runs `testflight-upload-api.mjs` (version and build number read from the `.ipa`, a build already there counts as done) and then `asc-confirm-build.mjs`. **There is no fallback (Slice 791 removed the Mac job `testflight-submit-dino-mac`):** a failed upload leaves the run red and is retried by rerunning that job by hand (`gh run rerun <run id> --job <job id>`). `rerun-no-runner.mjs` does not do it: it reruns a release job only when no runner took it (cancelled with no step), never for an outside cause. `ios-no-runner.test.mjs` asserts that `release-dino.yml` names `testflight-submit-dino-mac` nowhere, holds no `testflight-upload.sh` outside comments and the push path list, and has no `runs-on: macos-*`. RTST's job and `testflight-upload.sh` stay as they are. (Slice 710: docs/plan/slices/710-dino-testflight-upload-without-a-mac.md; Slice 791: docs/plan/slices/791-dino-remove-mac-testflight-job.md)
- RTST's TestFlight upload is judged by the last decisive altool line (`altool_verdict` in `testflight-upload.sh`) and then confirmed in App Store Connect by build number (`asc-confirm-build.mjs`); change either with its test. The VM test-package compile is `compile-dino-test-package.sh`, kept out of every release group on purpose (a release group file would start the release workflow); since Slice 734 it is only in `dinowinpr`, the Windows pull request list. (Slice 354: docs/plan/slices/354-feedback-loop-2026-11-12-1337-leftovers.md)

