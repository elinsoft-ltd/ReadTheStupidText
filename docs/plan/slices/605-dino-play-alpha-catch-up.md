### Slice 605 — Dino: closed testing (Play alpha) always catches up with internal testing
**Product:** Dino

*Planned.*

**Touches:** `.github/scripts/play-upload.mjs`, `.github/scripts/play-upload.test.mjs`, `.github/scripts/play-alpha-catch-up.mjs` (new), `.github/scripts/play-alpha-catch-up.test.mjs` (new), `.github/workflows/play-alpha-catch-up.yml` (new)

**Why.** Owner, 2026-12-10, verbatim: "anthing you push to internal testing should directly go to both internal testings". Every build on the Play internal track also goes to closed testing (Play track `alpha`), with no question to the owner. Production stays the owner's own ask (ClaudeSkills `home/rules/store-publishing.md`). Slice 599 built the two-edit upload (`internal`, then `alpha`) but treats a refused alpha write as a warning only.

**What went wrong.** Run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/48592076524 (2026-12-10 16:23 UTC), job `play-test-dino`, put versionCode 1138003 (1.138.3) on internal; the alpha commit was refused with `CHANGES_ALREADY_IN_REVIEW`. `.github/scripts/play-upload.mjs` (`TEST_TRACKS = ['internal','alpha']`, Slice 599) printed a `::warning::` and the job stayed green. Nothing retried, so alpha stayed on 1.137.8 until a session moved it by hand.

**Decisions.**
- Closed testing is Play track `alpha`; package `uk.sirous.dinoreader`.
- The catch-up is pipeline work, allowed by `store-publishing.md`'s exception for test-track release jobs.
- It never commits a production or beta change; only `alpha` is written.
- Slice 599's built items are not repeated: the two-edit upload and `ERROR_IF_IN_REVIEW` stay as they are.

**Work.**
- [x] 1. `play-upload.mjs`: when the alpha write is refused because something is in review, the job writes it to the job summary and ends with a visible outcome (a named step annotation, not only a bare `::warning::`), so a lagging alpha is seen in the run. Test in `play-upload.test.mjs`.
- [x] 2. `play-alpha-catch-up.mjs` and `.github/workflows/play-alpha-catch-up.yml` (hourly schedule plus `workflow_dispatch`): read the `internal` and `alpha` tracks through the Play API. When internal's versionCode is ahead of alpha's, set alpha to the same release with status `completed` and commit with `changesInReviewBehavior=ERROR_IF_IN_REVIEW`; if refused, exit with the in-review outcome and retry on the next run. It never touches production or beta (the Slice 599 guard test in `ship-targets.test.mjs` covers the new files too).
- [x] 3. `play-alpha-catch-up.test.mjs`: unit tests for the decision (internal ahead, equal, alpha ahead, alpha write refused as in review, internal empty) with a fake Play client; one test that no call names a track other than `internal` (read) and `alpha`.
- [ ] 4. actionlint clean; `node --test .github/scripts/*.test.mjs` green.

**Verification.** Tests above, plus the live read below.

**Not yet verified.**
- [ ] Item 4: actionlint on `play-alpha-catch-up.yml` (not installed in the cloud session); `node --test .github/scripts/*.test.mjs` passed (636 tests).
- [session] After the next internal upload, alpha equals internal within one catch-up run: read both tracks live through the Play API (a read-only edit insert, tracks.list, edit delete), production unchanged.
