# Slice 546 — Dino: follow-ups left only in merged slices' text (490, 508, 512)
**Product:** Dino

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 520 item 32). Not started.*

**Touches:** `content/dino/` audio manifests (`audio/fa`), the Worker usage dashboard (`worker/`), Worker renew limit (`worker/`), their tests.

Found by Slice 520 item 32; each item lives only in a merged slice's text, so it had no plan row.

## Work
- [ ] 1. Slice 490 (`docs/plan/slices/490-farsi-vowel-glossary-shipped-books.md:23`): orphan audio clips. goldilocks has 101 entries in `audio/fa` against 89 in its manifest, tortoise-and-hare 90 against 80. Find why, delete or reconcile the orphans, add a test that every clip file has a manifest entry. Verify: the counts match.
- [ ] 2. Slice 508 (`docs/plan/slices/508-campaign-short-links.md:59`): the dashboard's "Top campaigns this month" table uses a rolling 30d range and counts `campaign=other` rows; retitle it or filter `campaign=other`. Verify: a dashboard test.
- [ ] 3. Slice 512 (`docs/plan/slices/512-dino-review-skipped-follow-ups-466-473-500-506.md:25-26`): a Worker-wide renew limit keyed on the claim hash (the limit is per isolate and per IP today), and a hard cut must not split a surrogate pair. Verify: a Worker test for each.
