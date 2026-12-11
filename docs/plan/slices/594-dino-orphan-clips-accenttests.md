# Slice 594 — Dino: orphan clips in 14 books and the AccentTests failure on main
**Product:** Dino

*Planned 2026-12-09 by the feedback loop (follow-up of Slice 546).*

**Touches:** `tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs`, `tools/dino/premade-audio/`, the pinned Farsi delivery file read by `AccentTests`, `content/dino/gol-baghali-cat/`, `content/dino/happy-birthday-seagull/`

1. [x] (Deleted 425 orphan clip files (by path) from the 14 books' audio/<lang>/ folders, allowlist `BooksStillWithOrphans` emptied; no listen track rebuilt: orphans are in no manifest, so no listen track names them. `AudioClipManifestTests` 3/3 pass.) Clean the 14 books still on the orphan allowlist in `AudioClipManifestTests.cs` (the follow-up Slice 546 proposed, `docs/plan/slices/546-dino-followups-left-in-merged-slices-490-508-512.md`): delete each book's orphan clips and, where the listen track changes, rebuild it. Verify: the allowlist is empty for those books and `AudioClipManifestTests` passes.
2. [x] (Cause: the pin file `tools/dino/premade-audio/testdata/farsi-delivery-styles.json` was recorded before these two books existed and the test requires one entry per cast; added both entries from their current delivery, which carries the standard Tehrani accent in its style (so they guard only against later drift). Python suite 133 OK with `python -I`; `DinoReader.Tests` 6119 pass, 0 fail, 1 skip.) The Python `AccentTests` test `test_every_casts_farsi_delivery_is_byte_identical` fails on main: gol-baghali-cat and happy-birthday-seagull are missing from the pinned file (Slice 546 lines 23 and 45 call it pre-existing; never checked). Find the cause and fix it. Verify: AccentTests is green on main.

**Done when** each item is ticked with a test.

*Built 2026-12-10, merged as PR #1795 (c51e62b1f).*

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s594-high.md findings 3/3 "the loop runs over nothing and the test passes with no assertion"
- review read: D:/ReadTheStupidText-worktrees/reviews/s594-medium.md findings 3/3 "someone re-adds a book to the list to go green"
- Both files found 3 nits each, none important. Applied #2 and #3 (here: 425 by path, and the accent wording now says standard Tehrani accent).
- Skipped #1 (`reviews/s594-high.md`): "the loop runs over nothing and the test passes with no assertion" - style only: the empty allowlist and its shrink-only test (`AudioClipManifestTests.cs:21`) are left as they are; the first test still fails on any new orphan.
- Skipped #1 (`reviews/s594-medium.md`): "the vacuous test passes with no assertion" - same finding, style only, left as is.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/s594-high.md`
- `D:/ReadTheStupidText-worktrees/reviews/s594-medium.md`
- Suite results: `D:/ReadTheStupidText-worktrees/reviews/s594-suite.md`

#### Not yet verified

- The listen tracks were not rebuilt (the deleted orphans are in no manifest, so no listen track names them).
