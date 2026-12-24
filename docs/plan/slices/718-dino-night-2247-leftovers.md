### Slice 718 — Dino: release order and leftovers from night 2026-12-21-2247

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/check-schema-packs.mjs` (over 20 lines), `.github/scripts/check-schema-packs.test.mjs` (over 20 lines), `.claude/test-map.json` (over 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/ship-targets.test.mjs` (under 20 lines), `.github/scripts/test-map-areas.test.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 20 lines), `.claude/skills/store-listing/SKILL.md` (under 20 lines), `docs/store-listings/screenshots/captions.json` (over 20 lines), `tools/dino/promo/store/index.html` (under 20 lines), `tools/dino/promo/store/preview-captions.json` (under 20 lines), `tools/dino/promo/store/preview-locales.test.mjs` (under 20 lines), `tools/dino/promo/store/variants/duo.html` (under 20 lines), `tools/dino/promo/store/variants/ipad.html` (under 20 lines), `tools/emulator/test-store-captions.ps1` (under 20 lines), `tools/CLAUDE.md` (under 20 lines), `docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md` (under 20 lines), `docs/plan/slices/695-dino-farsi-speaker-line-before-its-quote.md` (under 20 lines), `docs/plan/slices/504-dino-ages-1-to-9-and-apple-kids-category.md` (under 20 lines), `docs/plan/unverified.md` (under 20 lines)

**Migrations:** none

**Analytics:** none: nothing a user sees in the app changes (release pipeline, test list, store picture captions and docs only).

**Decisions (2026-12-24, night 2026-12-24-0033):**
- Item 1: the gate is one job in `release-dino.yml` that all three submit jobs need, so it runs before any build reaches testers (Play internal and alpha, TestFlight, Microsoft Store). It reads the live story list the app reads and applies the app's own rule (`BookSchema.Supports`): a pack counts when its `Schema-version` equals the app's number or its `Compatibility-Schema-Versions` lists it. Every pack under a listed story's `audio` must count, and there must be at least one; `previewAudio` has no schema fields and is not checked. A failed read fails the job. The submit jobs run under `!cancelled()`, so each also tests the gate's `result == 'success'` in its `if`. On a failure the message names the packs and says to publish the books, then rerun the failed jobs of the same run. Live on 2026-12-24: 483 packs, all version 2, so today's release passes.
- Item 2: the captions say 21, the number of languages in the app and in the live store list on 2026-12-24. Slice 664 part H changes it to 22 with Hindi and owns the listing texts (`docs/store-listings/dino/**`), so this slice changes only the picture captions, their copies and their tests.
- Item 3: `.github/scripts/test-map.mjs` equals ClaudeSkills `origin/main` (same blob `fea3d4c1`, 2026-12-24), so the copy needs no change; only the stale line in the 707 file does.
- Item 4: `dino-tests` is split in `.claude/test-map.json`. The cap is a constant in the copied `test-map.mjs`, which must stay equal to ClaudeSkills, so it is not raised here.

**Work items:**
1. A release that raises `ReaderSchema.Version` must not reach testers before the sound packs for that version are in the store: check it in the release pipeline and say it in the `reader-schema-bump` skill. Dino 1.149.11 offered no book sound for about 6 hours. Verify: the check fails for a schema with no packs and passes once they are published.
2. The public Play screenshot captions still say "15 languages". Find the current count, correct the captions and pictures in the repo. No store write without the owner's ask.
3. After Slice 707 part B, check that `.github/scripts/test-map.mjs` matches ClaudeSkills `origin/main` (707 owns the copy; on 2026-12-23 it still differed, so its runs ignore the PC lock). Also correct the stale "Slice 560 part C not built" line in `docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md`.
4. `dino-tests` took 599.8 s of its 600 s cap: split it or raise the cap with a reason.
5. Slice 695's all-books listening-track rebuild stopped at 20 of about 42 books and had to be restarted: find the cause in that run's log and record it, or fix it.
6. The Slice 504 device test drove the store app, so it may count in production usage (`docs/plan/slices/504-dino-ages-1-to-9-and-apple-kids-category.md`): read `dino_usage` for that run and make device checks use a build that does not report.
7. The Slice 504 runs left uncommitted screenshot copies under `store-listings/screenshots/dino/` in `D:\DinoMarketing` (dino-marketing PR 8 was open): commit them through that PR or discard them after comparing.
8. The same runs left draft `store-shots-dino-*` GitHub releases dated 2026-12-22: list them and delete the drafts once the pictures are confirmed saved.
