### Slice 791: Dino: the old Mac TestFlight upload job is removed

**Product:** Dino

*Planned (2026-12-31, by the plan cleanup).*

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/scripts/ios-no-runner.test.mjs` (over 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (under 20 lines), `.github/scripts/release-ios-marker.test.mjs` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.github/scripts/store-writes-list.test.mjs` (10 lines), `.github/scripts/asc-confirm-build.mjs` (10 lines)

**Untried:** none: the API upload this relies on ran green in the release runs under *Why*.

**Analytics:** none: release workflow only, nothing a user sees

## Why

Slice 710 moved the TestFlight upload to the App Store Connect API on `ubuntu-latest` and kept `testflight-submit-dino-mac` as a fallback to be removed "after one green release of the API upload". Read 2026-12-31: release runs 52659196613 and 52664401812 (2026-12-30) succeeded with `testflight-submit-dino` green (upload and confirm steps) and the fallback skipped; the job also succeeded in 52880327249 and 52885498773.

## Work

- [ ] Remove the job `testflight-submit-dino-mac` from `.github/workflows/release-dino.yml`, its tests in `ios-no-runner.test.mjs` and `rerun-no-runner.test.mjs`, and its name in the job list of `release-ios-marker.test.mjs`.
- [ ] Update every comment and rule that names it: `.github/CLAUDE.md` (lines 120 and 263 on 2026-12-31), the header comments of `release-dino.yml` and `dinoreader-ios.yml`, and check `.claude/store-writes.json` and `ship-targets.mjs`.
- RTST's `release-rtst.yml` and `testflight-upload.sh` stay.

## Verification

- `node --test ".github/scripts/*.test.mjs"` passes and actionlint is clean.

## Notes (batch 1, cloud)

- Removed `testflight-submit-dino-mac` and fixed every comment naming it (`release-dino.yml` header lines, the comment above `testflight-submit-dino`, the Slice 769 B1 comment on the upload step, `dinoreader-ios.yml` header). `testflight-submit-dino` itself is unchanged.
- Checked: `.claude/store-writes.json` and `ship-targets.mjs` do not name the job (they list `testflight-upload.sh`, `testflight-upload-api.mjs` and `release-dino.yml` only), so they are unchanged.
- Two more stale mentions were outside Touches and free (`cloud-touches.mjs check`): the description in `store-writes-list.test.mjs` and a comment in `asc-confirm-build.mjs`; both added to Touches and fixed (text only).
- `.github/CLAUDE.md`: the rule near 263 now says there is no fallback. Checked against `rerun-no-runner.yml` and `rerun-no-runner.mjs`: they rerun a release job only when no runner took it (cancelled, no step) or its `Outside cause` step ran, so a failed ubuntu upload is **not** retried automatically; it is retried by rerunning the job by hand.
- `rerun-no-runner.test.mjs`: besides removing the Slice 710 test, the test "every workflow with a macOS runner is watched" failed, because `release-dino.yml` has no `macos-` runner of its own any more (its iPhone build is the called `dinoreader-ios.yml`). `release-dino` stays in the watched list (a no-Mac iPhone build is still rerun once), so the test now names it in `MAC_IN_CALLED_WORKFLOW`.
- Not touched: `release-rtst.yml`, `testflight-upload.sh` and its test, the `macos-26` label in `actionlint.yaml`. `asc-confirm-build.mjs --check` stays as a tool.
- Ran: `node --test ".github/scripts/*.test.mjs"`: first run 1533 tests, 2 failed (both caused by this change, fixed above); the changed test files then passed (61 tests, 0 failed); full rerun result below. actionlint 1.7.7 (the version `release-scripts.yml` downloads), `./actionlint -color -config-file .github/actionlint.yaml` from the repo root: exit 0, no findings.

## Review

