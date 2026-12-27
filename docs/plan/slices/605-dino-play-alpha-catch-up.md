### Slice 605 — Dino: closed testing (Play alpha) always catches up with internal testing
**Product:** Dino

*Built 2026-12-11, merged as PR #1865 (72c3810a3) with [skip ci] under the open batch release: not live until the next release; the live read of the Play internal and alpha tracks after the next internal upload is not yet verified.*

*Changed 2026-12-26.* Owner, verbatim: "cancel the process where I automatically send the app versions every 6 hours to be reviewed by google for internal testing to send it every 24 hours". This replaces the 2026-12-10 "directly" rule below and Slice 599's two-track upload: a Dino release (and the hand-run `play-submit.yml`) uploads to `internal` only, and the catch-up runs once a day (cron `17 5 * * *`, plus by hand) and is the only automatic send to `alpha`.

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
- [x] 4. actionlint clean; `node --test .github/scripts/*.test.mjs` green. Done: 639 tests pass; actionlint on `play-alpha-catch-up.yml` exit 0.

*Changed while building:* items 1-3 were built in cloud run `cse_012UYzYUxfDv1vnKhUvvoCjr` (commit 0611a06).
- `ship-targets.test.mjs` is also edited: the Slice 599 guard now scans the new script and workflow.
- The catch-up copies only a `completed` internal release; a draft, inProgress or halted one gives the new `no-source` outcome.
- An edit conflict (HTTP 409, or 400 obsolete) is a soft `edit-conflict` outcome; the next run retries.
- The workflow has its own concurrency group `play-alpha-catch-up`, not release-dino's: a shared group would cancel a pending release run. It has `timeout-minutes: 10`.

**Verification.** Tests above, plus the live read below.

**Not yet verified.**
- [session] After the next internal upload, alpha equals internal within one catch-up run: read both tracks live through the Play API (a read-only edit insert, tracks.list, edit delete), production unchanged.

## Review

- `D:\ReadTheStupidText-worktrees\reviews\s605\review-1-high.md`
- `D:\ReadTheStupidText-worktrees\reviews\s605\review-2-medium.md`

#### From review
- review read: `reviews/s605/review-1-high.md` findings 7/7 "Item 4 (actionlint clean) is unchecked and parked in "Not yet verified" with "not installed in the cloud session", though a tool can reach it."
- review read: `reviews/s605/review-2-medium.md` findings 3/3 "PUT replaces all alpha releases (`releases: [release]`) and keeps only versionCodes, name, notes; drops userFraction and any other alpha release."
- Applied: review 1 #1 (only a `completed` internal release is a source, `no-source`), #2 (edit conflict is a soft `edit-conflict` retry), #3 (guard in `ship-targets.test.mjs` scans the new script and workflow), #5 (`timeout-minutes: 10`).
- Skipped #4 (`reviews/s605/review-1-high.md`): "`JSON.parse(process.env.PLAY_SERVICE_ACCOUNT_JSON ?? '')` throws a bare SyntaxError printed via `::error::${err.message}`; the message can echo a fragment of the secret (GitHub masks only the full value), and an empty secret gives only "Unexpected end of JSON input"." - skipped by the caller's triage (nit, same pattern as play-upload.mjs).
- Skipped #6 (`reviews/s605/review-1-high.md`): "A persistent in-review state ends as a green run with only a `::warning::` annotation; a review can last days, so alpha stays behind internal unnoticed while an edit is opened and deleted every hour." - skipped by the caller's triage (nit; accepted behaviour, the next run retries).
- Skipped #7 (`reviews/s605/review-1-high.md`): "Item 4 (actionlint clean) is unchecked and parked in "Not yet verified" with "not installed in the cloud session", though a tool can reach it." - skipped by the caller's triage; actionlint was run in the fix round and was clean (exit 0), so item 4 can be ticked.
- Skipped #1 (`reviews/s605/review-2-medium.md`): "Up-to-date check counts every alpha release whatever its status." - skipped by the caller's triage (nit; an alpha halted or draft release with a higher code counts as up-to-date).
- Skipped #2 (`reviews/s605/review-2-medium.md`): "'edit-conflict' is swallowed on any 409 or any 400 whose body contains "obsolete"; run is green and only a plain log line prints" - skipped by the caller's triage (nit; edit-conflict has no `::warning`, the next run retries).
- Skipped #3 (`reviews/s605/review-2-medium.md`): "PUT replaces all alpha releases (`releases: [release]`) and keeps only versionCodes, name, notes; drops userFraction and any other alpha release." - skipped by the caller's triage (nit; the PUT drops userFraction, so a staged rollout on alpha ends).
