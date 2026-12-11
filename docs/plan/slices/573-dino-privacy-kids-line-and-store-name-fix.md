# Slice 573 — Dino: privacy page Kids-category line and store-text name fix
**Product:** Dino

*Built 2026-12-10, merged as PR #1790 (36824dc84); the store push is not done (waits for the owner's own message that turn). Planned 2026-12-09 by the plan cleanup (moved out of Slice 504).*

**Touches:** `site/dino/privacy.html`, `docs/store-listings/dino/` (de.md and any other App Store text that says "Dino Book Reader").

## Why

Moved out of Slice 504 (item 5 left it as "if Apple's rules need one"; the outstanding line called it an owner step, but it is a repo edit). Read 2026-12-09 on origin/main: `site/dino/privacy.html` has no Kids-category sentence (`git grep -i "kids category\|5.1.4" origin/main -- site/dino` finds nothing). `docs/store-listings/dino/de.md` App Store description says "Dino Book Reader" while the live listing says "Dino" (title "Dino: Kids Books & Stories" on the site).

## Work

- [x] 1. (built 2026-12-10; Apple 1.3 / 5.1.4 read live: no third-party analytics or advertising, no PII or device info to third parties; code has no analytics SDK, counts and crashes go only to the project's Worker) Check Apple's Kids category privacy wording (guideline 1.3 and 5.1.4: no third-party analytics or advertising, no data sent about the child) against what the app really sends (anonymous counts and crash reports), through web-research. Add one short Kids-category sentence to `site/dino/privacy.html` that says only what is true.
- [x] 2. (built 2026-12-10; 13 files, the description paragraph of every language except fa/en which had none; de.md line 9 keeps the old Microsoft title as a record of what was read) Make every store-listing file's App Store description use the live name instead of "Dino Book Reader" (grep all languages), keeping the tests that read these files green.
- [x] 3. (prepared 2026-12-10: text is in the repo, nothing pushed; waits for the owner's ask) Prepare the store push and stop; pushing goes only on the owner's own message that turn.

Not this slice: the Farsi and English native read of the store text stays the owner's (memory: owner reviews only fa and en); ja and ar are not owner steps.

*Changed while building:*
- The store name in the 13 edited App Store descriptions is the short "Dino" on purpose: the slice says the live listing uses "Dino". `docs/store-listings/dino/de.md` line 9 keeps the old Microsoft title "Dino Book Reader" as a labelled record of what was read.
- Fa and en had no "Dino Book Reader" text, so nothing changed there.
- Item 3 is text ready in the repo only; nothing was pushed to any store.

*From review:*
- review read: `reviews/s573-high.md` findings 4/4 "The new Kids-category sentence says the app has" (findings file under D:/ReadTheStupidText-worktrees/reviews/)
- review read: `reviews/s573-medium.md` findings 4/4 "New sentence is inserted mid-sentence" (findings file under D:/ReadTheStupidText-worktrees/reviews/)
- high #1 (the Kids sentence contradicted the page on device details and Ninjalog): Fixed.
- high #2 (counts pass through the processors; IP address in Cloudflare's request log): Fixed.
- high #4 (store-specific lead-in in a page all stores link to): Fixed.
- Skipped #3 (`reviews/s573-high.md`): "Bump the date to the publish date, or confirm the page's convention is to leave it for clarifications." - the edit only aligns the Kids line with what the page already says (no new data practice), so it adds no commitment beyond what the page already states.
- Skipped #1 (`reviews/s573-medium.md`): "no advertising, and no tracking or analytics software from any other company" - style wording nit, the sentence is true as written and was already reworded for high #1.
- Skipped #2 (`reviews/s573-medium.md`): "make it its own short Kids-category sentence" - style nit about sentence structure, not a correctness issue.
- Skipped #3 (`reviews/s573-medium.md`): "Note it is changed in repo and not yet pushed" - nit; the slice file records that nothing is pushed, and the `de.md` heading label is left as it was.
- Skipped #4 (`reviews/s573-medium.md`): "Confirm the short name is intended and record it in the slice." - recorded above: the short "Dino" is intended because the slice says the live listing uses "Dino"; `de.md` line 9 keeps the old Microsoft title on purpose.

#### Not yet verified
- Store push of the new App Store text: not done; it happens only when the owner asks for it in their own message that turn (store-publishing rule).
- The owner's Farsi and English native read of the store text.
