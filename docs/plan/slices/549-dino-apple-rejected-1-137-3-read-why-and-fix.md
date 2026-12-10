# Slice 549 — Dino: Apple rejected 1.137.3, read why and fix
**Product:** Dino

**Touches:** set once item 1 names the cause; likely `docs/store-listings/`, `site/dino/privacy.html`, `src/Dino/` (Android and iOS together).

*Planned 2026-12-09 by the plan cleanup (Slice 504 follow-up).*

*Plan-cleanup check 2026-12-09 (evening): verdict **keep open**, all three items still open. Checks: `git log origin/main -- site/dino/privacy.html docs/store-listings` shows nothing after Slice 504 item 8 (no fix built yet); the rejection reason has no API field (repo `ios-review-cadence.mjs` reads builds and submissions only) and `user-says` finds no pasted Apple text. The owner asked at 2026-12-09T14:39 "open apple connect and tell me why ... they rejected my submission again", so item 1 is wanted now: read the Resolution Center page below.*

*Owner, 2026-12-10: "I replied to the request they made" (their reply on the b4e2d2c3 thread; what Apple asked and what was answered is not pasted, so item 1 stays open). App Store Connect GET 2026-12-10T03:15Z, after that reply: version 1.137.3 still REJECTED, review submission b4e2d2c3 still UNRESOLVED_ISSUES, its item REJECTED, build 20261205.204816 VALID; production stays 1.136.5. The API shows no message thread, so whether Apple has read the reply cannot be read by tool.*

## Why

Slice 504 resubmitted Dino iOS as 1.137.3 (Made for Kids, band 5 and under, parental gates). App Store Connect read 2026-12-09: version 1.137.3 REJECTED, review submission b4e2d2c3-c545-48c5-850a-01fbf1143bf5 UNRESOLVED_ISSUES (submitted 2026-12-05T22:00Z). Production stays 1.136.5.

## Work

- [ ] 1. Read Apple's rejection reason (Resolution Center page of the submission https://appstoreconnect.apple.com/apps/6825053435/distribution/reviewsubmissions/details/b4e2d2c3-c545-48c5-850a-01fbf1143bf5; the API has no field for it; if the owner pastes it, use that). Write the guideline and Apple's words here.
- [ ] 2. Fix the cause in the repo (code, listing text, metadata or privacy page) for Android and iOS together.
- [ ] 3. Prepare the resubmission and stop; resubmitting goes only on the owner's own message that turn (`home/rules/store-publishing.md`).
