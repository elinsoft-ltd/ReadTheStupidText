# Slice 444 — Dino: iPhone Duo store screenshot set and Duo preview
**Product:** Dino
**Touches:** `.maestro/dino/store-shot-ios-duo-*.yaml`, `.github/workflows/dinoreader-ios-sim.yml`, `docs/store-listings/screenshots/dino/**`, `tools/dino/promo/store/**`, `tools/emulator/store-captions.ps1`, `tools/emulator/store-frames.ps1`, `tools/emulator/store-size-check.ps1` (last four added 2026-12-09: items 4 and 5 need them)

*Plan-cleanup check 2026-12-09: keep open, items 4 and 5 are this slice's own build work. Read live: PR #1717 MERGED 2026-12-08T23:51:56Z (items 1-3 are on main: the seven `store-shot-ios-duo-*` flows exist, `dinoreader-ios-sim.yml` has `duo_store_shots`); Slice 403 is built and in slices-done, so the start condition is met. `tools/dino/promo/store/` and the three `tools/emulator/store-*.ps1` files exist and have no Duo form. The store push (end of item 5) is not part of the slice: moved to a Watch line (needs the owner's ask that turn; Apple's Duo display type is still unread). The "owner macOS CI run" device line stays in `unverified.md` and does not hold the slice.*

*Items 1-3 built 2026-12-08 and merged in #1717; nothing run on a simulator yet; items 4 and 5 are not built.*

*Plan-cleanup check 2026-12-05: keep open, not started. Start condition read live: Slice 403 still `planned` on origin/main plan.md (items 2-5, 7-10, 13 open), draft PR #1430 OPEN. `git ls-tree` finds no `store-shot-ios-duo-*` flow (only the design file). Verdict unchanged; the device line stays in `unverified.md`.*

*Planned 2026-11-25 (plan-cleanup of that day; not built).*

*Plan-cleanup check 2026-11-28: keep open, not started. Start condition read live: Slice 403 is still `planned` (items 2-5, 7-10, 13 open; draft PR #1430 is OPEN). No `store-shot-ios-duo-*` flow exists on origin/main (`git ls-tree`), and `dinoreader-ios-sim.yml` has no Duo reference. All work items are this slice's own; the "[owner] Device" line below stays in `unverified.md` and does not hold the slice.*

**Starts after:** Slice 403 ships (foldable layouts).

Moved from Slice 433 item 8 and Slice 404 item 6. Duo screenshot sets (outer 1398 x 2034, inner 2007 x 2853, portrait) and a Duo preview (886 x 1920) on Apple's Duo simulator, new flows `.maestro/dino/store-shot-ios-duo-*.yaml`, in the new caption look from Slice 433. Read the Duo `screenshotDisplayType` from Apple's API reference or a live call, never guessed; simulator only, 12-book `full-shelf` hook, never build a book package (404 Decisions 1, 3, 5). Push through the `store-listing` agent when a Dino version is editable; read back; record in Slice 291.

## Work

- [x] 1. (built 2026-12-08; YAML valid, `lint-flows.ps1` 193 flows 0 findings, `FullShelfPlanTests` 11/11) Duo flows `.maestro/dino/store-shot-ios-duo-<n>-<screen>.yaml` (n = 1-6: picture, voices, record, language (Spanish), shelf, ages) and the footage flow `store-shot-ios-duo-video-1-reading.yaml`: the same steps and the same six screens as the iPhone 6.9" set (Slice 433), shot names `store-dino-ios-duo-<n>-<screen>`, 12-book `full-shelf` hook, no package built (404 Decisions 1, 3, 5). Self-contained (no `runFlow` of another file) because the workflow copies each flow to a temp file.
- [x] 2. (built 2026-12-08, not run) `dinoreader-ios-sim.yml` runs them: new inputs `duo_store_shots` and `duo_display` (outer | inner), `device_patterns` = `iPhone Duo` boots the Duo simulator (`ios-sim-boot.sh`; run 44368205082 listed `iPhone Duo (com.apple.CoreSimulator.SimDeviceType.iPhone-Duo)`). Steps: Node and wrangler, fetch the stored packages (`fetch-shelf-packages.mjs`, Cloudflare secrets) and copy them into the app's `Library/full-shelf`, then "Run the flow" runs the seven flows, checks each PNG is exactly 1398 x 2034 (outer) or 2007 x 2853 (inner), never crops, stretches or rotates, and uploads to the draft release `store-shots-dino-iphone-duo-<display>-<run id>-<run attempt>` (no Actions artifacts; job-level `contents: write`, the checkout does not keep the token; each flow runs in its own process group with a limit of 2400 s for flow 1 and 1200 s for the others, the whole group killed on the limit). Other runs of the workflow are unchanged.
- [x] 3. (read 2026-12-08, see below) The Duo `screenshotDisplayType`, read from Apple, never guessed.
- [ ] 4. Duo preview 886 x 1920: footage is recorded (item 1, in-flow `startRecording`), but composing, captioning (the look of Slice 433) and encoding it needs `tools/dino/promo/store/**`, now in this slice's Touches (widened 2026-12-09): still to build.
- [ ] 5. Captioned Duo sets (Slice 433 caption look) and the push through the `store-listing` agent: `store-captions.ps1`/`store-frames.ps1` have no Duo form and `store-size-check.ps1` has no Duo target (now inside Touches, widened 2026-12-09). Own work: the Duo caption form, size target and captioned sets in the repo. The store push is not part of this slice (moved 2026-12-09 to a Watch line: the owner's own ask that turn, `store-publishing.md`, plus a live read of Apple's Duo display type).

**Duo display types, read 2026-12-08.** App Store Connect API `ScreenshotDisplayType` (33 values, <https://developer.apple.com/tutorials/data/documentation/appstoreconnectapi/screenshotdisplaytype.json>) and `PreviewType` (16 values, <https://developer.apple.com/documentation/appstoreconnectapi/previewtype>) have **no Duo value**. Apple's screenshot specifications (<https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/>) list "iPhone Duo" with 1398 x 2034 (outer display) and 2007 x 2853 (inner display), portrait, one entry, outer and inner as two sizes; the app preview specifications say "App previews for iPhone Duo use the same standard iPhone video dimensions as other iPhones" (886 x 1920). Neither page names an API value. So which iPhone value a Duo set is filed under (likely `APP_IPHONE_67` / `IPHONE_67`, to be confirmed by a live read of the app's version localization or an upload that Apple accepts) is open: do not push until read live.

## Review

*Changed while building:* the Duo shots also come from `dinoreader-ios-sim.yml` (inputs `duo_store_shots`, `duo_display`), not only from `store-screenshots.yml`; items 4 and 5 stay unticked because their files (`tools/dino/promo/store/**`, `store-captions.ps1`, `store-frames.ps1`, `store-size-check.ps1`) are outside this slice's Touches.

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s444-high.md findings 8/8 "A Duo flow that exits 0 but leaves no PNG or mp4 counts as success, and a failed upload is only a warning."
- review read: D:/ReadTheStupidText-worktrees/reviews/s444-medium.md findings 6/6 "Draft release tag omits run_attempt."
- review read: D:/ReadTheStupidText-worktrees/reviews/s444-check2.md findings 4/4 "After a time-limit kill (rc 124) duo_diagnose runs `maestro hierarchy` with no limit."
- review read: D:/ReadTheStupidText-worktrees/reviews/s444-check3.md findings 4/4 "No check that the booted simulator is a Duo device or has the `duo_display` screen size before the long flows."
- Check2 fixed: #1 `duo_diagnose` bounded by `duo_limited 60`, #2 the timeout kill also hits the child pid, #4 the video lookup runs only for the footage flow.
- Skipped #3 (`reviews/s444-check2.md`): "Whole simulator job now has contents: write" - Actions cannot set permissions per step; narrowing needs a separate Duo job with its own checkout, Xcode, build and simulator (a large restructure); persist-credentials false and GH_TOKEN in one step remain.
- Skipped #3 (`reviews/s444-check3.md`): "Job-wide contents: write for every run." - same reason as check2 #3 above.
- Skipped #1 (`reviews/s444-check3.md`): "No check that the booted simulator is a Duo device" - a wrong device only fails the PNG size check afterwards, with no crash or data loss; same as medium #5.
- Skipped #2 (`reviews/s444-check3.md`): "Draft release is created before any flow; every early failure leaves an empty draft behind." - a nit with no correctness effect.
- Skipped #4 (`reviews/s444-check3.md`): "The commands json (cut marks) is looked up after the mp4 is already uploaded." - a nit with no correctness effect.
- High: findings 1-7 fixed (its Outcome section). Medium: findings 1, 2 and 4 fixed.
- Skipped #8 (`reviews/s444-high.md`): "record this in the index pass" - reconstructed: the brief says the `.github/CLAUDE.md` line (store shots come only from `store-screenshots.yml`) is lifted later, see *For CLAUDE.md* below.
- Skipped #3 (`reviews/s444-medium.md`): "Job-level contents: write applies to every run and every step" - reconstructed: the same permission concern was finding 3 of the high review, which was fixed; no separate change was made for this copy.
- Skipped #5 (`reviews/s444-medium.md`): "No early guard that the booted simulator is an iPhone Duo." - reconstructed: the fixer gave no reason; the Outcome lists it as not fixed.
- Skipped #6 (`reviews/s444-medium.md`): "Header says it starts on a fresh install" - reconstructed: the reviewer asked for a Not-yet-verified entry, which is added below.
- Suite (final run): `D:/ReadTheStupidText-worktrees/reviews/s444-suite3.md` (all exit 0: Shared.Tests workflow/maestro/flow filter 61 pass, `lint-flows.ps1` 193 flows 0 findings, actionlint ok).
- Suite: `D:/ReadTheStupidText-worktrees/reviews/s444-suite.md` (all exit 0: workflow-permission and ios-review-cadence tests, control-chars, line-endings, `lint-flows.ps1` 193 flows 0 findings, Shared.Tests workflow/maestro/flow filter 61 pass, actionlint).

#### For CLAUDE.md

- `.github/CLAUDE.md` says iOS store screenshots come only from `store-screenshots.yml`; the iPhone Duo shots now also come from `dinoreader-ios-sim.yml` (`duo_store_shots`, drafts `store-shots-dino-iphone-duo-<display>-<run id>-<run attempt>`, no retry, a per-flow limit of 2400 s for flow 1 and 1200 s for the others) (Slice 444: docs/plan/slices/444-dino-iphone-duo-store-screenshots-and-preview.md).

#### Not yet verified

- [owner] **macOS CI run of the Duo flows, outer then inner** (see the Device line below); also whether the cold-started app before flow 1 leaves first-run state that blocks `skip-first-run` (flow 1 has no `clearState`, by design).
- [session] The Duo `screenshotDisplayType` is unconfirmed in Apple's API: neither `ScreenshotDisplayType` nor `PreviewType` has a Duo value; read it live before any push.
- [owner] **Device:** the iPhone Duo set, on a macOS CI run (`gh workflow run dinoreader-ios-sim.yml -f duo_store_shots=true -f device_patterns="iPhone Duo" -f duo_display=outer`, then `inner`): nothing here ran on a simulator. Open until a run shows (a) the Duo simulator boots on the `xcode-27` image, (b) how the simulator exposes the outer and inner display (the workflow assumes one run shows one display and fails a wrong-size PNG; if Apple's simulator needs a menu or device-state change to switch, the flows or workflow need a step), (c) Maestro's `takeScreenshot` size on the Duo, (d) the full-shelf hook runs on a Duo-sized layout (Slice 403's Duo layouts).
- [session] The Duo caption form (`store-frames.ps1`, `store-captions.ps1`, `store-size-check.ps1`, `captions.json` sizes), the HyperFrames Duo preview composition (`tools/dino/promo/store/`) and the push (which iPhone display type Apple accepts for Duo) are outside this slice's Touches and still to build.
