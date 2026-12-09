# Slice 549 — Dino: Apple rejected 1.137.3, read why and fix
**Product:** Dino

**Touches:** set once item 1 names the cause; likely `docs/store-listings/`, `site/dino/privacy.html`, `src/Dino/` (Android and iOS together).

*Planned 2026-12-09 by the plan cleanup (Slice 504 follow-up).*

## Why

Slice 504 resubmitted Dino iOS as 1.137.3 (Made for Kids, band 5 and under, parental gates). App Store Connect read 2026-12-09: version 1.137.3 REJECTED, review submission b4e2d2c3-c545-48c5-850a-01fbf1143bf5 UNRESOLVED_ISSUES (submitted 2026-12-05T22:00Z). Production stays 1.136.5.

## Work

- [ ] 1. Read Apple's rejection reason (Resolution Center page of the submission https://appstoreconnect.apple.com/apps/6825053435/distribution/reviewsubmissions/details/b4e2d2c3-c545-48c5-850a-01fbf1143bf5; the API has no field for it; if the owner pastes it, use that). Write the guideline and Apple's words here.
- [ ] 2. Fix the cause in the repo (code, listing text, metadata or privacy page) for Android and iOS together.
- [ ] 3. Prepare the resubmission and stop; resubmitting goes only on the owner's own message that turn (`home/rules/store-publishing.md`).
