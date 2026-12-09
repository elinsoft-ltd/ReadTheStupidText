# Slice 546 — Dino: follow-ups left only in merged slices' text (490, 508, 512)
**Product:** Dino

*Built 2026-12-09 locally on `feat/s546` (part 1, merged as PR #1745, 5b1d33d40); part 2 (item 1, orphan clips) built 2026-12-09 on `feat/s546-2`, merged as PR #1746 (da05dea6a), not yet verified (see Not yet verified).*

*Plan-cleanup check 2026-12-09: keep open (not started, all three items still unbuilt on `origin/main`; no outside waits). Corrections read live: (1) clip files in `audio/fa` today are goldilocks 100 and tortoise-and-hare 90 (the Slice 490 text said 101 and 90); the manifests are Git LFS pointers in a plain checkout, so the manifest counts (89, 80) were not re-read, do `git lfs pull` first. (2) The dashboard is `docs/analytics/ninjalog-dashboards/campaigns.json` (hand-written, built by `tools/dino/ninjalog-dashboards.mjs`), not `worker/`; no "Top campaigns" string exists in `worker/`. (3) The renew limit is `renewLookupAllowed` in `worker/sonos-link.ts:742-760` (per isolate); the surrogate-pair hard cut is C#, `src/Dino/DinoReader.Core/StoryTranslation.cs:160-164`, so its test is a `DinoReader.Tests` test, not a Worker test.*

**Touches:** `content/dino/goldilocks/audio/fa/` and `content/dino/tortoise-and-hare/audio/fa/` (item 1; clip files and manifests), a test that every clip file has a manifest entry (`tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs` (new)), `docs/analytics/ninjalog-dashboards/campaigns.json` and `tools/dino/ninjalog-dashboards.test.mjs` (item 2, the dashboard table and its test), `worker/sonos-link.ts`, `worker/index.ts` and `worker/sonos-link.test.mjs` (item 3, the Worker-wide renew limit), `src/Dino/DinoReader.Core/StoryTranslation.cs` and `tests/Dino/DinoReader.Tests/StoryTranslationTests.cs` (item 3, the surrogate-pair cut).

Found by Slice 520 item 32; each item lives only in a merged slice's text, so it had no plan row.

## Work
- [x] 1. Slice 490 (`docs/plan/slices/490-farsi-vowel-glossary-shipped-books.md:23`): orphan audio clips. goldilocks has 101 entries in `audio/fa` against 89 in its manifest, tortoise-and-hare 90 against 80. Find why, delete or reconcile the orphans, add a test that every clip file has a manifest entry. Verify: the counts match.
  - Done: the 19 orphans (10 goldilocks, 9 tortoise-and-hare) are deleted from `audio/fa`, `drop_stale` now deletes the old clip file, both books are off the allowlist; goldilocks fa 89 clips and tortoise-and-hare fa 80 clips match their manifests. The forced listen-track rebuild produced byte-identical tracks (orphans were never in them), so `check-audio-record.mjs` now lists changed files with `--diff-filter=ACMR` (deletions ignored; a removed used clip still fails after merge in `dino-store.yml` as `<book>/record`). Touches additions: `.github/scripts/check-audio-record*.mjs`, `.github/CLAUDE.md`, `tools/dino/premade-audio/clip_manifest.py`.
- [x] 2. Slice 508 (`docs/plan/slices/508-campaign-short-links.md:59`): the dashboard's "Top campaigns this month" table uses a rolling 30d range and counts `campaign=other` rows; retitle it or filter `campaign=other`. Verify: a dashboard test.
- [x] 3. Slice 512 (`docs/plan/slices/512-dino-review-skipped-follow-ups-466-473-500-506.md:25-26`): a Worker-wide renew limit keyed on the claim hash (the limit is per isolate and per IP today), and a hard cut must not split a surrogate pair. Verify: a Worker test for each.

*Changed while building:*
- The cloud attempt failed: the Claude GitHub App has no access to the `elinsoft-ltd` org (push 403), so the slice was built locally. The worker routine `run-wave-ReadTheStupidText-worker-1` now points at `elinsoft-ltd/ReadTheStupidText`.
- Item 3's surrogate-pair test is a `DinoReader.Tests` test (C# code), not a Worker test, as the plan-cleanup check said.
- Reading the manifests needs `git lfs pull --include "<path>" --exclude ""` (they are LFS pointers in a plain checkout).
- Item 1 root cause: `drop_stale` in `tools/dino/premade-audio/clip_manifest.py` dropped manifest entries without deleting the old clip files. Goldilocks: the manifest names 89 unique clips, the folder held 100 files including listen tracks, so 10 orphans; tortoise-and-hare: 80 against 90, so 9 orphans. Part 1 left them (they needed a listen-track rebuild); part 2 fixed `drop_stale` and deleted them (see item 1's Done note). 14 other books also hold orphans and stay on the allowlist in `tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs`.
- Part 2 tests: the Python failure `AccentTests` (gol-baghali-cat, happy-birthday-seagull missing from the pinned file) is pre-existing and not from this slice. Suite ran: python 137 ran, 1 pre-existing failure; `check-audio-record` test pass; `AudioClipManifestTests` 2 pass, 1 skip (the skip is expected while 14 books' manifests are LFS pointers). Output in `D:\ReadTheStupidText-worktrees\reviews\s546-2-suite.md`.
- `RENEW_LIMITER` (`wrangler.jsonc` and `wrangler.workers-dev.jsonc`, `namespace_id` 3462) goes live with the next deploy; a missing binding fails closed with 429.
- The `worker-configuration.d.ts` edit is by hand; the next `wrangler types` replaces it.
- Suite: this repo has no `run-suite.mjs`; the repo commands were run, output in `D:\ReadTheStupidText-worktrees\reviews\s546-suite.txt`.

## Review
Findings files: `D:\ReadTheStupidText-worktrees\reviews\s546-high.md`, `D:\ReadTheStupidText-worktrees\reviews\s546-medium.md` (part 1, merged), `D:\ReadTheStupidText-worktrees\reviews\s546-2-high.md` and `D:\ReadTheStupidText-worktrees\reviews\s546-2-medium.md` and `D:\ReadTheStupidText-worktrees\reviews\s546-2-medium-final.md` (part 2).

*From review:*
- review read: `reviews/s546-high.md` findings 5/5 "The new orphan-clip tests do nothing in a normal checkout or in CI."
- review read: `reviews/s546-medium.md` findings 4/4 "RENEW_LIMITER only applies when a claim is present"
- High #1-#4 and medium #3: applied (no skip recorded for them in the brief; no fixer report was read, so the code was not checked by this pass).
- Skipped #5 (`reviews/s546-high.md`): "The Worker-wide limiter runs before the claim is known to exist" - the item's own text (Slice 512, item 3 above) asks for a limit "keyed on the claim hash", so one claim shares one budget across isolates and IPs; the limiter runs before the claim lookup because the key is the hash. No Decision records it.
- Skipped #2 (`reviews/s546-medium.md`): "renewLimitFor awaits limiter.limit() with no try/catch" - a binding error gives a 500 on a renew; accepted for now.
- Skipped #1 (`reviews/s546-medium.md`): "a renew with only oldProof skips it" - pre-existing: old-proof-only renews skipped the limit before this slice; they keep the per-isolate limit.
- Skipped #4 (`reviews/s546-medium.md`): "reconcile that the remaining" - reconciled: the manifests name fewer unique clips than the folders held files, because the folders also hold listen tracks, so the orphans are exactly the 19 files left for the resume (counts are in the Changed-while-building note and the slice's own check).
- review read: `reviews/s546-2-high.md`
- review read: `reviews/s546-2-medium.md` findings 5/5 "5 findings, none blocking (1 minor-important, 4 nits)."
- Part 2 medium #4 and #3: applied (delete_clip refuses a clip name that is not a plain file name, with a test; the docstring no longer overclaims).
- Skipped #1 (`reviews/s546-2-medium.md`): "tools/dino/premade-audio/clip_manifest.py:89, severity nit (self-healing), drop_stale deletes clip files before the" - self-healing: the matches check drops an entry whose clip is missing, so the next run repairs it.
- Skipped #2 (`reviews/s546-2-medium.md`): "tools/dino/premade-audio/clip_manifest.py:90, severity nit, no run-level test and no lock on deletion." - same as before for the manifest file itself (no lock there either); accepted.
- Skipped #5 (`reviews/s546-2-medium.md`): ".github/scripts/check-audio-record.mjs:37, severity nit, --diff-filter=ACMR hides deletion of a still-used clip at PR time." - accepted: `dino-store.yml` catches it after merge as `<book>/record`.
- Not this diff: AccentTests.test_every_casts_farsi_delivery_is_byte_identical (gol-baghali-cat) fails on main too; no cast file is touched here.
- Skipped #3 (`reviews/s546-2-high.md`): "The CI check no longer catches a pure deletion of a used clip" - accepted: documented in `diffArgs`, and `dino-store.yml` catches it after merge as `<book>/record`.
- review read: `reviews/s546-2-medium-final.md` findings 4/4 "Findings: 4 (none blocking)."
- Skipped #1 (`reviews/s546-2-medium-final.md`): "drop_stale deletes a dropped entry's clip, which was the only cache of that wording." - accepted cost: reverting a say or voice change re-renders and bills the line again, but the item's own resume note required that `drop_stale` delete the old clip file.
- Skipped #2 (`reviews/s546-2-medium-final.md`): "files are deleted before the manifest is saved." - self-healing: the next run drops the entry whose clip is missing and repairs the manifest.
- Skipped #3 (`reviews/s546-2-medium-final.md`): "the test only asserts the argument array holds the flag." - accepted: the flag is what the check relies on, and `dino-store.yml` still catches a used clip's deletion after merge.
- Skipped #4 (`reviews/s546-2-medium-final.md`): "has no collision test and does an O(clips x sentences) scan." - accepted: the scan is over one book's clips and sentences, so the cost is small.

#### Not yet verified
- [chrome] LFS-less CI shows a visible skip for the orphan tests (without LFS the manifests are pointers, so the tests skip; whether CI shows that skip is not checked).

#### Outstanding work
- Proposed follow-up slice (not yet written, not in `plan.md`): clean the 14 books still on the orphan allowlist (each needs its orphans deleted and, where the listen track changes, a rebuild). Part 2 fixed `drop_stale` and cleaned goldilocks and tortoise-and-hare.
