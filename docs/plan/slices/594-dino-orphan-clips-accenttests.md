# Slice 594 — Dino: orphan clips in 14 books and the AccentTests failure on main
**Product:** Dino

*Planned 2026-12-09 by the feedback loop (follow-up of Slice 546).*

**Touches:** `tests/Dino/DinoReader.Tests/AudioClipManifestTests.cs`, `tools/dino/premade-audio/`, the pinned Farsi delivery file read by `AccentTests`, `content/dino/gol-baghali-cat/`, `content/dino/happy-birthday-seagull/`

1. [ ] Clean the 14 books still on the orphan allowlist in `AudioClipManifestTests.cs` (the follow-up Slice 546 proposed, `docs/plan/slices/546-dino-followups-left-in-merged-slices-490-508-512.md`): delete each book's orphan clips and, where the listen track changes, rebuild it. Verify: the allowlist is empty for those books and `AudioClipManifestTests` passes.
2. [ ] The Python `AccentTests` test `test_every_casts_farsi_delivery_is_byte_identical` fails on main: gol-baghali-cat and happy-birthday-seagull are missing from the pinned file (Slice 546 lines 23 and 45 call it pre-existing; never checked). Find the cause and fix it. Verify: AccentTests is green on main.

**Done when** each item is ticked with a test.
