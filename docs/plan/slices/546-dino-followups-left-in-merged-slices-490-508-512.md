# Slice 546 — Dino: follow-ups left only in merged slices' text (490, 508, 512)
**Product:** Dino

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 520 item 32). Not started.*

*Plan-cleanup check 2026-12-09: keep open (not started, all three items still unbuilt on `origin/main`; no outside waits). Corrections read live: (1) clip files in `audio/fa` today are goldilocks 100 and tortoise-and-hare 90 (the Slice 490 text said 101 and 90); the manifests are Git LFS pointers in a plain checkout, so the manifest counts (89, 80) were not re-read, do `git lfs pull` first. (2) The dashboard is `docs/analytics/ninjalog-dashboards/campaigns.json` (hand-written, built by `tools/dino/ninjalog-dashboards.mjs`), not `worker/`; no "Top campaigns" string exists in `worker/`. (3) The renew limit is `renewLookupAllowed` in `worker/sonos-link.ts:742-760` (per isolate); the surrogate-pair hard cut is C#, `src/Dino/DinoReader.Core/StoryTranslation.cs:160-164`, so its test is a `DinoReader.Tests` test, not a Worker test.*

**Touches:** `content/dino/goldilocks/audio/fa/` and `content/dino/tortoise-and-hare/audio/fa/` (item 1; clip files and manifests), a test that every clip file has a manifest entry (`tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs` (new)), `docs/analytics/ninjalog-dashboards/campaigns.json` and `tools/dino/ninjalog-dashboards.test.mjs` (item 2, the dashboard table and its test), `worker/sonos-link.ts`, `worker/index.ts` and `worker/sonos-link.test.mjs` (item 3, the Worker-wide renew limit), `src/Dino/DinoReader.Core/StoryTranslation.cs` and `tests/Dino/DinoReader.Tests/StoryTranslationTests.cs` (item 3, the surrogate-pair cut).

Found by Slice 520 item 32; each item lives only in a merged slice's text, so it had no plan row.

## Work
- [ ] 1. Slice 490 (`docs/plan/slices/490-farsi-vowel-glossary-shipped-books.md:23`): orphan audio clips. goldilocks has 101 entries in `audio/fa` against 89 in its manifest, tortoise-and-hare 90 against 80. Find why, delete or reconcile the orphans, add a test that every clip file has a manifest entry. Verify: the counts match.
- [ ] 2. Slice 508 (`docs/plan/slices/508-campaign-short-links.md:59`): the dashboard's "Top campaigns this month" table uses a rolling 30d range and counts `campaign=other` rows; retitle it or filter `campaign=other`. Verify: a dashboard test.
- [ ] 3. Slice 512 (`docs/plan/slices/512-dino-review-skipped-follow-ups-466-473-500-506.md:25-26`): a Worker-wide renew limit keyed on the claim hash (the limit is per isolate and per IP today), and a hard cut must not split a surrogate pair. Verify: a Worker test for each.
