### Slice 718 — Dino: release order and leftovers from night 2026-12-21-2247

**Product:** Dino

*Planned (new 2026-12-23, feedback loop 2026-12-21-2247; no outside waits).*

**Untried:** none

**Touches:** `.github/workflows/release-dino.yml` (over 20 lines), `.github/scripts/test-map.mjs` (under 20 lines), `.claude/skills/reader-schema-bump/SKILL.md` (under 20 lines), `docs/store-listings/**`, `docs/plan/unverified.md` (under 20 lines)

**Migrations:** none

**Work items:**
1. A release that raises `ReaderSchema.Version` must not reach testers before the sound packs for that version are in the store: check it in the release pipeline and say it in the `reader-schema-bump` skill. Dino 1.149.11 offered no book sound for about 6 hours. Verify: the check fails for a schema with no packs and passes once they are published.
2. The public Play screenshot captions still say "15 languages". Find the current count, correct the captions and pictures in the repo. No store write without the owner's ask.
3. After Slice 707 part B, check that `.github/scripts/test-map.mjs` matches ClaudeSkills `origin/main` (707 owns the copy; on 2026-12-23 it still differed, so its runs ignore the PC lock). Also correct the stale "Slice 560 part C not built" line in `docs/plan/slices/707-test-picker-copy-after-claudeskills-564.md`.
4. `dino-tests` took 599.8 s of its 600 s cap: split it or raise the cap with a reason.
5. Slice 695's all-books listening-track rebuild stopped at 20 of about 42 books and had to be restarted: find the cause in that run's log and record it, or fix it.
6. The Slice 504 device test drove the store app, so it may count in production usage (`docs/plan/slices/504-dino-ages-1-to-9-and-apple-kids-category.md`): read `dino_usage` for that run and make device checks use a build that does not report.
7. The Slice 504 runs left uncommitted screenshot copies under `store-listings/screenshots/dino/` in `D:\DinoMarketing` (dino-marketing PR 8 was open): commit them through that PR or discard them after comparing.
8. The same runs left draft `store-shots-dino-*` GitHub releases dated 2026-12-22: list them and delete the drafts once the pictures are confirmed saved.
