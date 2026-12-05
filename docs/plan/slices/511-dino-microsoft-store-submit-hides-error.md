### Slice 511 — Dino: the Microsoft Store submit job fails with `msstore publish failed (-1)` and hides the real error
**Product:** Dino

*Planned 2026-12-05 by plan cleanup (from the batched-release read of night 2026-12-05-1415); not started.*

**Touches:** `.github/workflows/store-submit.yml`, `.github/workflows/release-dino.yml`.

**Why:** release-dino `store-submit-dino / submit` failed twice on 2026-12-05 at step *Publish the update to the Store*: run 47567108761 (workflow_dispatch, sha 5bcbb9a21, dino-v1.137.3) and run 47571575066 (push, sha 28172969b, dino-v1.137.4). Both: msstore GETs the Partner Center submission (app 9N9VHRLCZXN5; second run submission 1152921505702585470, GET 200 after 11.3 s), logs "Application is shutting down", exits -1, and the PowerShell step throws `msstore publish failed (-1)`. The CLI's real error is not in the log. Windows is never held (user, 2026-11-20: "for windows, we should always release"), so the Dino Windows build is not reaching the Store.

## Work
- [ ] 1. Read Partner Center (read-only, the repo's read script or the public API GET) for a half-made Dino submission (id 1152921505702585470 and the earlier run's) before any retry; a rerun must not create a second one.
- [ ] 2. Surface the hidden msstore error: rerun the publish locally or in the step with verbose logging and capture stderr and the exit reason; check `-uploadTimeout` (`-ut`) in the step against the action's documented value (context7 / microsoft-store-apppublisher@v1.4).
- [ ] 3. Fix the step so a failure prints the CLI's message; then the next release's store job is the proof (store-submit-dino-mark runs instead of skipping).
- [ ] 4. Test: the workflow tests in `.github/scripts` still pass.
