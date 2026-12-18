### Slice 676 — Dino iOS: every new App Store version carries the App Review notes from the repo
**Product:** Dino

*Planned 2026-12-18; not started.*

**Touches:** `.github/scripts/ios-review-cadence.mjs`, `.github/scripts/ios-review-cadence.test.mjs`, `docs/store-listings/dino/app-review-notes.md`

**Source.** Slice 635 item 10 and the owner's 2026-12-18 words on the notes line in `docs/plan/unverified.md`: "why is it on me? you should do it!"

**Why.** `docs/store-listings/dino/app-review-notes.md` says "copy it to every new version", but nothing does. Read 2026-12-18 through the App Store Connect API: version 1.140.4 (build 20261215.105552) is READY_FOR_SALE and was approved with the old notes (2,887 characters, no mention of Firebase Cloud Messaging; the file's text is 3,663). No version is open for editing. `.github/scripts/ios-review-cadence.mjs` never writes the notes. So an approved version carries notes that no longer match what the app sends.

## Work

- [ ] 1. context7 for the App Store Connect API calls used (`appStoreReviewDetails` create and update).
- [ ] 2. When the script creates an iOS version, or finds an editable one, it sets the review detail's notes to the text block of the notes file (it creates the review detail if the version has none). It skips when the notes already match. It never touches a version that is not editable.
- [ ] 3. A pure helper extracts the text block from the notes file, with tests, and a test that a non-editable version is left alone.
- [ ] 4. This is a store metadata write made by the pipeline's own job, not a review submission. How it fits `home/rules/store-publishing.md`: that rule covers review submissions, promotions and rollouts; this change only sets the notes text on a version the script itself created or found editable, and does not submit or promote anything. The submission itself stays as today. When building, check the write against `store-publish-guard.mjs` and the repo's `.claude/store-writes.json` and report the result here.

#### Not yet verified

- [session] After the next iOS version is created, an API read shows its App Review notes equal the text block of `docs/store-listings/dino/app-review-notes.md`.
