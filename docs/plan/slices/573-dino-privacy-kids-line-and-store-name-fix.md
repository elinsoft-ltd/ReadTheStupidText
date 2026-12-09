# Slice 573 — Dino: privacy page Kids-category line and store-text name fix
**Product:** Dino

*Planned 2026-12-09 by the plan cleanup (moved out of Slice 504).*

**Touches:** `site/dino/privacy.html`, `docs/store-listings/dino/` (de.md and any other App Store text that says "Dino Book Reader").

## Why

Moved out of Slice 504 (item 5 left it as "if Apple's rules need one"; the outstanding line called it an owner step, but it is a repo edit). Read 2026-12-09 on origin/main: `site/dino/privacy.html` has no Kids-category sentence (`git grep -i "kids category\|5.1.4" origin/main -- site/dino` finds nothing). `docs/store-listings/dino/de.md` App Store description says "Dino Book Reader" while the live listing says "Dino" (title "Dino: Kids Books & Stories" on the site).

## Work

- [ ] 1. Check Apple's Kids category privacy wording (guideline 1.3 and 5.1.4: no third-party analytics or advertising, no data sent about the child) against what the app really sends (anonymous counts and crash reports), through web-research. Add one short Kids-category sentence to `site/dino/privacy.html` that says only what is true.
- [ ] 2. Make every store-listing file's App Store description use the live name instead of "Dino Book Reader" (grep all languages), keeping the tests that read these files green.
- [ ] 3. Prepare the store push and stop; pushing goes only on the owner's own message that turn.

Not this slice: the Farsi and English native read of the store text stays the owner's (memory: owner reviews only fa and en); ja and ar are not owner steps.
