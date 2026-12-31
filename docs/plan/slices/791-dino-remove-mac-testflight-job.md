### Slice 791: Dino: the old Mac TestFlight upload job is removed

**Product:** Dino

*Planned (2026-12-31, by the plan cleanup).*

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/workflows/dinoreader-ios.yml` (under 20 lines), `.github/scripts/ios-no-runner.test.mjs` (over 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (under 20 lines), `.github/scripts/release-ios-marker.test.mjs` (under 20 lines), `.github/CLAUDE.md` (under 20 lines)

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
