### Slice 599 — Every Dino release goes to Play internal and closed testing by itself; never to production
**Product:** Dino

*Built 2026-12-10, merged as PR #1831 (2026-12-10); the Play tracks are not yet read after a real release (see Not yet verified).*

**Touches:** `.github/workflows/release-dino.yml` (a new `play-test-dino` job), `.github/scripts/play-upload.mjs` (internal + alpha in one edit), `.github/scripts/play-upload.test.mjs`, `.github/scripts/ship-targets.test.mjs` (the Slice 521 guard test), `.github/CLAUDE.md` and `STORE.md` (the Slice 521 lines)

**Why.** Owner, 2026-12-10, after seeing that Play still had only 1.137.8 while 1.138.0-1.138.2 had shipped: "Google upload like apple is simple! you fucking upload to fucking internal testing, then it be promoted to fucking closed testings. then we submit it for the fucking production release. I fucking asked you to send every shit to internal testing and cloesed testings, but do not fucking submit it for the fucking production review." Slice 521 went wider than the owner's ask ("Google Play reviews should not be interrupted") and removed every automatic Play upload, test tracks included; that was a planning mistake, not an owner decision.

**Decisions.**
- Owner (2026-12-10): every Dino release goes automatically to Play's internal track and to closed testing (`alpha`); nothing is ever sent to production or production review automatically. Production stays the owner's own step.
- Decided by this plan: each release gets two Play edits, `internal` first, then `alpha` (reusing internal's versionCode), each with status `completed`, each committed with `changesInReviewBehavior=ERROR_IF_IN_REVIEW` as `play-upload.mjs` does now. No other track (production, the extra "Public beta" track) is touched. `play-submit.yml` stays as the hand-run route for an older tag.
- Accepted risk (medium review #1): only ERROR_IF_IN_REVIEW guards a waiting review; the owner asked for automatic internal and closed testing uploads (2026-12-10).
- The job runs after `release-publish-dino` released the version and only when the Android build was signed (the pre-521 `play-submit-dino` conditions, parent of commit 60f64b060, lines 322-328), with the same secret on the upload step only (Slice 521 review #2).

**Work.**
- [x] 1. `play-upload.mjs`: after the `internal` edit commits, a second edit updates `alpha` with the same release and versionCode; log `committed versionCode N to internal and alpha`. Test in `play-upload.test.mjs`: both tracks are updated in one edit, no call names `production` or any other track.
- [x] 2. `release-dino.yml`: add job `play-test-dino` (needs `release-publish-dino`; the pre-521 `if:` conditions; downloads the release `.aab` or uses the build artifact as the pre-521 job did; runs `node .github/scripts/play-upload.mjs uk.sirous.dinoreader <aab>`). Header comments: releases go to Play internal + closed testing by themselves; production only by the owner (Slice 599).
- [x] 3. `ship-targets.test.mjs`: the Slice 521 test that release workflows hold no `play-upload.mjs` becomes: `release-dino.yml` holds it only in `play-test-dino`, and no workflow file mentions the `production` track; `release-rtst.yml` unchanged (RTST maintenance mode).
- [x] 4. `.github/CLAUDE.md` and `STORE.md`: NOT edited on this branch (a feature branch edits only its slice file; review #6). The lines go in the index pass, see *Rules to lift*.
- [x] 5. actionlint clean; `node --test .github/scripts/*.test.mjs` green.

**Design change from review (`reviews/s599-high.md` #1).** `internal` and `alpha` are two separate edits, each committed with ERROR_IF_IN_REVIEW (internal first; alpha reuses its versionCode, or re-uploads the bundle if internal was skipped), so a review on one track cannot block the other. A skip prints `::warning::` naming the skipped tracks.

*Changed while building:*
- `play-upload.mjs` exports `uploadTestTracks`: `internal` first, then `alpha`, each its own edit committed with `ERROR_IF_IN_REVIEW`; a track in review is skipped with a `::warning::` (not a failure). `play-submit.yml` now uploads internal + closed testing (still dispatch-only). `ship-targets.test.mjs` also pins the production guard.
- Added `site/dino/videos/read-aloud-media-playback.mp4` (32 s demo of read-aloud in the background with media-notification pause/play, recorded on the S21 from the dev build) for the Play `FOREGROUND_SERVICE_MEDIA_PLAYBACK` declaration. URL after the site deploy: https://dinoreader.sirous.uk/videos/read-aloud-media-playback.mp4. Owner-side state 2026-12-10: 1.138.2 (1138002) was put on Play internal as a draft by API; Play's declaration form still lists only DATA_SYNC.
- Tests: `node --test .github/scripts` 0 failures, actionlint 0 findings.

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/s599-high.md findings 7/7 "Track id `alpha` is hard-coded and never checked."
- review read: D:/ReadTheStupidText-worktrees/reviews/s599-medium.md findings 6/6 "Each release commits Play edits for internal and alpha; only ERROR_IF_IN_REVIEW guards a production review that is waiting."
- High: applied #1, #3, #4, #5, #6; #2 and #7 below.
- Skipped #2 (`reviews/s599-high.md`): "Track id `alpha` is hard-coded and never checked." - Play's closed-testing track `alpha` exists live on the app (read 2026-12-10: 1.137.8 on it).
- Skipped #7 (`reviews/s599-high.md`): "this is hardening, not a hole" - the production guard test already fails on any `production` or `beta` word in the script.
- Check pass (`reviews/s599-check.md`): 5 nits, none blocking, none applied.
- Medium: #2, #4, #6 applied; #1 accepted risk (see Decisions); #3 and #5 below.
- Skipped #3 (`reviews/s599-medium.md`): ".github/workflows/play-submit.yml:66-81, nit. A hand-run dispatch overwrites internal and alpha with any tag; there is no check that the versionCode is not lower than the track's current one." - play-submit.yml is a hand-run only, on the owner's own ask; the owner picks the tag.
- Skipped #5 (`reviews/s599-medium.md`): ".github/workflows/release-dino.yml:350-353, nit. play-test-dino runs after the GitHub release and tag" - a skipped track is a warning on purpose (writeSkipWarning also writes the step-summary line), so a skipped test track does not fail the release.

#### For CLAUDE.md (lifted 2026-12-10)

Lifted into `.github/CLAUDE.md` and `STORE.md`, with the `STORE.md` line below.
- `.github/CLAUDE.md` (replace the Slice 521 "No release commits to Google Play" paragraph): "Play gets every Dino release by itself, on test tracks only (Slice 599): `release-dino.yml`'s `play-test-dino` job (after `release-publish-dino`, only when the Android build was signed) runs `.github/scripts/play-upload.mjs`, which puts the new versionCode on `internal` and `alpha`, each its own edit committed with `changesInReviewBehavior=ERROR_IF_IN_REVIEW`. Nothing is ever sent to production or production review automatically: that stays the owner's own step (`ship-targets.test.mjs` fails if a workflow names the production track or another job runs the script). `release-rtst.yml` has no Play job (maintenance mode). `play-submit.yml` (dispatch only, input `tag`) stays the hand-run route for an older tag, on the owner's ask. Why the in-review setting is not a guard: on 2026-12-05 Google accepted `ERROR_IF_IN_REVIEW` commits while a review waited (Slice 521)." Also the "Merging a change to a core path" paragraph: "(Dino also goes to Play internal + closed testing, Slice 599)" in place of "(Play uploads only through `play-submit.yml`, Slice 521)".
- `STORE.md` Google Play paragraph: "Dino's `play-test-dino` job puts every release on Play internal + closed testing by itself, never production, Slice 599; `play-submit.yml` is the hand-run route" in place of "no release job commits to Play: ... Slice 521".

#### Not yet verified

- [session] The next `release-dino` run's `play-test-dino` job is green, and the Play tracks read live (edits.insert, tracks.list, edits.delete) show the new versionCode on `internal` and `alpha`, production unchanged.
- [owner] After the site deploy, https://dinoreader.sirous.uk/videos/read-aloud-media-playback.mp4 plays, and Play's `FOREGROUND_SERVICE_MEDIA_PLAYBACK` declaration accepts it (the form still listed only DATA_SYNC on 2026-12-10).

**Verification.** After merge, the next `release-dino` run has a green `play-test-dino` job, and the Play tracks read live (edits.insert, tracks.list, edits.delete) show the new versionCode on `internal` and `alpha`, production unchanged.
