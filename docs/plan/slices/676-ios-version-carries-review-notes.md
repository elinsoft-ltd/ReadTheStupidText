### Slice 676 — Dino iOS: every new App Store version carries the App Review notes from the repo
**Product:** Dino

*Built 2026-12-20, merged as PR #2295 (df60d512); not yet verified against the real App Store Connect API.*

**Touches:** `.github/scripts/ios-review-cadence.mjs`, `.github/scripts/ios-review-cadence.test.mjs`, `docs/store-listings/dino/app-review-notes.md`

**Source.** Slice 635 item 10 and the owner's 2026-12-18 words on the notes line in `docs/plan/unverified.md`: "why is it on me? you should do it!"

**Why.** `docs/store-listings/dino/app-review-notes.md` says "copy it to every new version", but nothing does. Read 2026-12-18 through the App Store Connect API: version 1.140.4 (build 20261215.105552) is READY_FOR_SALE and was approved with the old notes (2,887 characters, no mention of Firebase Cloud Messaging; the file's text is 3,663). No version is open for editing. `.github/scripts/ios-review-cadence.mjs` never writes the notes. So an approved version carries notes that no longer match what the app sends.

## Work

- [x] 1. context7 for the App Store Connect API calls used (`appStoreReviewDetails` create and update).
- [x] 2. When the script creates an iOS version, or finds an editable one, it sets the review detail's notes to the text block of the notes file (it creates the review detail if the version has none). It skips when the notes already match. It never touches a version that is not editable.
- [x] 3. A pure helper extracts the text block from the notes file, with tests, and a test that a non-editable version is left alone.
- [x] 4. This is a store metadata write made by the pipeline's own job, not a review submission. How it fits `home/rules/store-publishing.md`: that rule covers review submissions, promotions and rollouts; this change only sets the notes text on a version the script itself created or found editable, and does not submit or promote anything. The submission itself stays as today. When building, check the write against `store-publish-guard.mjs` and the repo's `.claude/store-writes.json` and report the result here.
  - Result: `.claude/store-writes.json` already lists `ios-review-cadence.mjs` (stores: apple), so `store-publish-guard.mjs` covers any local run of it. In CI the notes write is part of the appstore submit run, sets notes only and submits nothing extra. No change to the guard files.

*Changed while building:* `.github/scripts/ios-review-cadence.mjs` gained `extractReviewNotes`, `decideReviewNotes`, `readReviewDetail` (a 404 reads as no detail) and `syncReviewNotes`. When the version has no review detail it creates one, copying the contact and demo-account fields from the newest earlier version's review detail, and it fails before any write when none exists. Only `APPS.dino` has a notes file. `submitToAppStore` syncs the notes after `prepareVersion` and before attaching the build. Tests in `ios-review-cadence.test.mjs` (68 pass); wording change in `docs/store-listings/dino/app-review-notes.md`. context7 library id used for the POST/PATCH shapes: `/websites/developer_apple_appstoreconnectapi`.

*From review:*
- review read: `reviews/676-high.md` findings 5/5 "Item 4 is ticked but no guard-check result is recorded"
- review read: `reviews/676-check.md` findings 2/2 "the following POST then fails with Apple's own error"
- Findings 1 and 2 of `reviews/676-high.md` (important) were fixed: contact and demo fields are copied on create, and a 404 on the review-detail GET reads as no detail. The check pass found 0 important. Finding 5 (item 4 record) was fixed in this file.
- Skipped #3 (`reviews/676-high.md`): "The notes file is read and synced after prepareVersion already created or renamed the version" - small; a throw leaves an empty PREPARE_FOR_SUBMISSION version, reruns reuse it, no data lost; accepted. The check pass repeats it as #1 (`reviews/676-check.md`): "prepareVersion (create or rename) runs before loadReviewNotes/syncReviewNotes" - same reason.
- Skipped #4 (`reviews/676-high.md`): "never runs on a notes-only PR" - small; the workflow path filter excludes `.md`, but the 4000-character test runs on any script change; accepted.
- Skipped #2 (`reviews/676-check.md`): "the following POST then fails with Apple's own error" - small; the following POST then fails with Apple's own error; accepted.

#### Not yet verified

- [session] After the next iOS version is created, an API read shows its App Review notes equal the text block of `docs/store-listings/dino/app-review-notes.md`.
- [session] Apple's real behaviour: whether `GET /v1/appStoreVersions/{id}/appStoreReviewDetail` answers 200 with null data or 404, and whether a created review detail needs contact fields (the code copies them from the newest earlier version).
