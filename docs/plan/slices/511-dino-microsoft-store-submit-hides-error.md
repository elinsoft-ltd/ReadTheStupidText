### Slice 511 — Dino: the Microsoft Store submit job fails with `msstore publish failed (-1)` and hides the real error
**Product:** Dino

*Items 3 and 4 built, merged as PR #1569 (6449b4ed1, 2026-12-06, `[skip ci]` batch merge). Unblocked 2026-12-06: the Store submit succeeded in release-dino run 47614676386 (sha 2c81bb4c6, started 2026-12-06 05:46Z, read live with gh): every job green, including `store-submit-dino / submit` and `store-submit-dino-mark`; run 47581231556 (sha 2001f2476) was the last failure. Items 1 and 2 stay open (the run does not prove the Partner Center read or the verbose-error rerun were done); the planned status stays.*

*New evidence, read 2026-12-06 with gh:* release-dino run 47581231556 (workflow_dispatch, sha 2001f2476, started 2026-12-05 23:13Z, before #1569 merged) failed again only at `store-submit-dino / submit`, step "Publish the update to the Store". The log shows the real error: "Ingestion API can only update, delete, and commit submissions that are created through the API. Please delete the current in-progress submission and create one using the API", then `msstore publish failed (-1)`; the step's delete attempt returned HTTP 400. All other jobs succeeded (release-publish-dino success; Play and TestFlight jobs skipped). So a Dino Partner Center submission created outside the API is in progress and blocks every Store publish. Agents may not delete it (store-publishing rule); the owner step is in `docs/plan/unverified.md` under this slice.

*In progress (wave 2026-12-07), draft PR.*

**Touches:** `.github/workflows/store-submit.yml`, `.github/workflows/release-dino.yml`, `.github/workflows/partner-center-read.yml` (new, read-only `workflow_dispatch`), `tools/dino/partner-center-read.mjs` (new, GET only), `tools/dino/partner-center-read.test.mjs` (new), `.github/scripts/**` (workflow tests only).

**Wave 2026-12-07 design (coordinator, premise check):** item 1 runs as a read-only `workflow_dispatch` job because `AZURE_AD_APPLICATION_CLIENT_ID`, `AZURE_AD_APPLICATION_SECRET`, `AZURE_AD_TENANT_ID` and `SELLER_ID` exist only as CI secrets; the script only GETs the app's submissions (never create, delete or commit). Item 2 is reduced to checking `-ut 300` against the action's docs (library-docs): the hidden error is already known (Ingestion API) and release-dino run 47614676386 later succeeded, so a verbose rerun would be a real submit and is not made. Deleting or finishing a submission stays the owner's.

**Why:** release-dino `store-submit-dino / submit` failed twice on 2026-12-05 at step *Publish the update to the Store*: run 47567108761 (workflow_dispatch, sha 5bcbb9a21, dino-v1.137.3) and run 47571575066 (push, sha 28172969b, dino-v1.137.4). Both: msstore GETs the Partner Center submission (app 9N9VHRLCZXN5; second run submission 1152921505702585470, GET 200 after 11.3 s), logs "Application is shutting down", exits -1, and the PowerShell step throws `msstore publish failed (-1)`. The CLI's real error is not in the log. Windows is never held (user, 2026-11-20: "for windows, we should always release"), so the Dino Windows build is not reaching the Store.

*Cause read 2026-12-05 by the night's feedback loop (`gh run view --log-failed` of `release-dino.yml` runs 47567108761 and 47571575066):* the CLI's hidden message is in the log after "Deleting existing Submission": "Ingestion API can only update, delete, and commit submissions that are created through the API. Please delete the current in-progress submission and create one", naming a `9N9VHRLCZXN5/submissions/115292...` link (cut in the log). Slice 504 item 8c says Microsoft draft 1152921505702585470 (submission 120) sat in Certification at the time, so the likely blocker is that pending submission; item 1 confirms it by a read. The job must never discard it (owner-only, store-publishing rule); it prints the id and link instead.

*Park note (moved back to `planned` by the feedback loop of night 2026-12-06-0113, user answer 2026-11-01):* was parked: outside: an in-progress Dino Partner Center submission created outside the API (id 1152921505702585470) blocks every Store publish; only the owner may delete or finish it, then item 1 (read) and item 2 (rerun) can close.

## Work
- [ ] 1. Read Partner Center (read-only, the repo's read script or the public API GET) for a half-made Dino submission (id 1152921505702585470 and the earlier run's) before any retry; a rerun must not create a second one.
- [ ] 2. Surface the hidden msstore error: rerun the publish locally or in the step with verbose logging and capture stderr and the exit reason; check `-uploadTimeout` (`-ut`) in the step against the action's documented value (context7 / microsoft-store-apppublisher@v1.4).
- [x] 3. Fix the step so a failure prints the CLI's message; then the next release's store job is the proof (store-submit-dino-mark runs instead of skipping).
- [x] 4. Test: the workflow tests in `.github/scripts` still pass (14 permissions tests, actionlint 0; `reviews/s511-suite.md` PASS).

Item 1 not done: reading Partner Center needs the Azure AD secrets that exist only in CI, and no repo script reads submissions. Item 2 not done as asked: the `-ut 300` flag is kept as it is, because context7 had no msstore flag reference to check it against.

*Changed while building:* only `.github/workflows/store-submit.yml`. The step "Publish the update to the Store" now tees the msstore output to `$RUNNER_TEMP/msstore-publish.log`, keeps `-ut 300 -v --noCommit`, and on a non-zero exit writes one escaped, ANSI-stripped, length-capped `::error::` annotation: up to 6 Ingestion API reason lines, up to 4 other error lines, and the submission ids found in the log. It still throws `msstore publish failed (<code>)`. No retry, delete or discard was added.

*From review:*
- review read: reviews/s511-high.md findings 6/6 "::error:: message is not escaped"
- review read: reviews/s511-medium.md findings 5/5 "Log parsing has no try/catch"
- High #1 to #5 applied (escaping, the reason filter, the comment about the CLI replacing a submission, the link text, the missing-file check).
- Skipped #6 (`reviews/s511-high.md`): "nit (no change required): exit-code handling is correct on pwsh 7" - the reviewer says no change is needed; the step already has `shell: pwsh`.
- Skipped #1 (`reviews/s511-medium.md`): "Log parsing has no try/catch" - the exit-code message and the throw run outside the parsing, and the parsing is wrapped in `Test-Path`.
- Skipped #2 (`reviews/s511-medium.md`): "unlikely under shell: pwsh 7" - pwsh 7 is the default here and does not turn native stderr into a terminating error; not an issue.
- Skipped #3 (`reviews/s511-medium.md`): "go into the ::error:: annotation unfiltered" - the annotation carries only the keyword-filtered reason lines, capped in length.
- Skipped #4 (`reviews/s511-medium.md`): "Reason filter is wording-based" - a wording-based filter is a best effort; the full `-v` log stays in the step output.
- Skipped #5 (`reviews/s511-medium.md`): "low (unconfirmed, from the CLI behaviour the slice itself cites)" - unconfirmed; this workflow never deletes, and a status read is a store call outside this slice.

#### Not yet verified
- [owner] In Partner Center, confirm whether submission 1152921505702585470 (Slice 504 item 8c, in Certification) blocks the update; delete it or let certification finish (owner only, never a store write by an agent).
- [owner] The first release after merge: if the publish step fails, its `::error::` annotation must name the Ingestion API reason; the `Select-String` patterns are untested against a real msstore failure log.
- [owner] Item 2: the `-ut` flag is still unchecked against the microsoft-store-apppublisher action docs.
