### Slice 521 — No release commits to Google Play by itself; Play uploads run only on the owner's ask
**Product:** Shared

*Plan-cleanup check 2027-01-02 (origin/main f3f15a3a6, medium finding only; other items not re-read): still open (only environment `github-pages`; both Play secrets repo-level in `gh secret list`; no workflow has an `environment:` line). The workflows that read `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` are now six: `dino-book-prices`, `dino-new-books-push`, `play-alpha-catch-up`, `play-submit`, `release-dino` and `release-shared`. `dino-store.yml` no longer reads it and `dino-book-store-products.yml` is gone, so the longer lists in the older notes below are out of date.*

*Plan-cleanup check 2026-12-31 (origin/main 4c07268b8, medium finding only): still open (only environment `github-pages`; `PLAY_SERVICE_ACCOUNT_JSON` and `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` repo-level in `gh secret list`). One more reader since the last check: `dino-book-prices.yml` (line 37), so its job needs the Environment too.*

*Plan-cleanup check 2026-12-23: the medium finding is still open (only environment: `github-pages`; `PLAY_SERVICE_ACCOUNT_JSON` and `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` are repo-level in `gh secret list`). Correction to the recorded fix: `environment:` on `play-submit.yml` alone is not enough. The Dino secret is also read by `release-dino.yml`, `dino-store.yml`, `play-alpha-catch-up.yml`, `dino-new-books-push.yml` and `dino-book-store-products.yml`, so each of those jobs needs it too before the repo-level secret is removed.*

*Plan-cleanup check 2026-12-25: still open (only environment `github-pages`; both Play secrets repo-level). The job list above misses one reader: `release-shared.yml`'s `release-draft` job reads `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` for `android_signed` (line 334), so it needs the Environment too, or deleting the repo-level secret turns Dino Android signing off.*

*Merged as PR #1588 (0aa13e944, 2026-12-06).*

**Touches:** `.github/workflows/release-dino.yml` (job `play-submit-dino`, header comments), `.github/workflows/release-rtst.yml` (job `play-submit`), a new `.github/workflows/play-submit.yml`, `.github/scripts/ship-targets.test.mjs` (the two splits on `play-submit`), `.github/scripts/play-upload.test.mjs`, `.github/CLAUDE.md` (Slice 478 lines), `STORE.md` (line 12)

**Why.** On 2026-12-06 the owner asked why their Google Play submission was cancelled on 2026-12-05 and a new one was sent: "when a review is in progress, no one should cancel it unless I explicitly say so", then "plan and fix it right away. Google play's reviews should not be interrupted". Slice 478 made every CI Play commit use `changesInReviewBehavior=ERROR_IF_IN_REVIEW`, so that Google would refuse a commit while a review waits. Live record of 2026-12-05/06 (read with `gh` and the Play API): Google accepted every commit:
- CI internal uploads at 20:53, 21:40, 23:02 and 23:17 UTC, and 05:56 on 12-06.
- A listing-text commit by the store-push agent at 21:56 UTC, on the owner's "go".

The listing change at 21:56 went to review, and the 23:02 commit was still accepted. So the setting does not protect a waiting review in practice. The Play API has no call that reads whether a review is in progress, so CI cannot check first either.

**Decisions.**
- Owner (2026-12-06): Google Play reviews must not be interrupted, and are fixed right away.
- Decided by this plan:
  - No workflow that runs on push, on a release, or on a wave's batch dispatch commits to Google Play. Both release workflows lose their Play job. The signed `.aab` stays on the GitHub release as now.
  - A new dispatch-only workflow, `play-submit.yml`, with one required input `tag` (`dino-v<x.y.z>` or `rtst-v<x.y.z>`), downloads that release's `.aab` with `gh release download` and runs the unchanged `.github/scripts/play-upload.mjs` with the package the tag prefix names (`uk.sirous.dinoreader` or `uk.sirous.readthestupidtext`) and the matching service-account secret the old jobs used. Any other tag prefix fails the run.
  - Its name holds "submit", so ClaudeSkills' `store-publish-guard.mjs` (`isStoreWorkflow`) denies an agent's `gh workflow run play-submit.yml` unless the owner's own message that turn asks for it. It is run only on the owner's ask.
  - `play-upload.mjs` keeps `ERROR_IF_IN_REVIEW` (harmless, and it may help in cases Google does honour).
  - TestFlight and Microsoft Store jobs are unchanged. RTST stays in maintenance mode: only its Play job is removed, nothing is built or tested for it.

**Work.**
- [x] 1. `release-dino.yml`: delete the `play-submit-dino` job and any `needs:` on it; update the header comments (lines about `play-submit-dino`) to say Play uploads run only through `play-submit.yml` on the owner's ask (Slice 521).
- [x] 2. `release-rtst.yml`: delete the `play-submit` job and any `needs:` on it; one comment line pointing at `play-submit.yml`.
- [x] 3. New `.github/workflows/play-submit.yml`: `workflow_dispatch` only, input `tag` (required string); `concurrency` group `play-submit`, no cancel-in-progress; map the tag prefix to package and secret; `gh release download <tag> --pattern '*.aab' --dir play`; refuse when not exactly one `.aab`; run `node .github/scripts/play-upload.mjs <package> "play/*.aab"`. Keep the old jobs' secret names, Node setup and permissions (read them from the deleted jobs).
- [x] 4. `ship-targets.test.mjs`: the two tests that split the release workflows on `play-submit:` / `play-submit-dino:` split on the job that now follows instead, and one new test asserts neither release workflow contains `play-upload.mjs` or `androidpublisher`, and that `play-submit.yml` has no trigger but `workflow_dispatch`.
- [x] 5. `.github/CLAUDE.md` and `STORE.md`: replace the Slice 478 "never cancels a review" lines with: no release commits to Play; `play-submit.yml` runs only on the owner's ask (Slice 521), and why (Google accepted ERROR_IF_IN_REVIEW commits while a review waited, 2026-12-05).
- [x] 6. actionlint clean; `node --test .github/scripts/*.test.mjs` green.

**Not yet verified.** None expected: the change removes a Play write. The first owner-run of `play-submit.yml` shows it uploads (owner's ask).

**Verification.** actionlint and the script tests are green; after merge the next `release-dino` run has no Play job (read with `gh run view`).

#### From review
- review read: reviews/s521-high.md findings 7/8 "Fix: drop the job-level secret env; set `PLAY_SERVICE_ACCOUNT_JSON` only on the upload step (see finding 3)."
- #1: `play-submit.yml` first step fails unless `github.ref` is `refs/heads/main`; the guard test asserts it.
- #2: no secret at job level; the service account is set only on the upload step.
- #3: one `map` step sets `app` and `package` outputs; the upload step picks the secret by exact match on `app` and fails when it is empty.
- #4: the upload step tees `play-upload.mjs` output and fails the run when it holds the script's `SKIP_NOTICE` text; the script is unchanged.
- #5: the guard test scans every workflow except `play-submit.yml` for `play-upload.mjs` / `androidpublisher`.
- #6: `.github/CLAUDE.md` line 81 no longer says a merge submits to Google Play.
- #7: `.github/scripts/play-upload.test.mjs` added to Touches.
- review read: reviews/s521-medium.md findings 2/4 ("Verdict: 1 important, 3 nits.")
- Medium #2: `ship-targets.test.mjs` now extracts the "Refuse any ref but main" step and asserts it reads `github.ref` into `REF` and its `run` compares `$REF` to `refs/heads/main` and exits 1 (a weakened guard with the comment kept fails it).
- Medium #3: `ship-targets.test.mjs` asserts the text `play-submit.yml` greps for is contained in `SKIP_NOTICE` exported by `play-upload.mjs`, so a reword fails the test.
- Skipped #1 (`reviews/s521-medium.md`): "The main-ref refusal is inside the file a branch controls." - pre-existing: the Play secrets were already repo-level and reachable by a branch dispatch before this change; moving them to a main-only Environment is a live secrets change, recorded under Outstanding.
- Skipped #4 (`reviews/s521-medium.md`): ".github/workflows/play-submit.yml:3, nit (unconfirmed). Agent-side guard (store-publish-guard.mjs, outside this repo) is" - outside this repo (ClaudeSkills).
- Outstanding: Finding 1 (medium): Play secrets are repo-level; a dispatch with --ref <branch> can run a branch's copy of play-submit.yml with them. Fix: a GitHub Environment limited to main holding both Play secrets, environment: on the job. Pre-existing, not done here.
