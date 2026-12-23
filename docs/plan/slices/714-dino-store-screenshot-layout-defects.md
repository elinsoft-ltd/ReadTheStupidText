# Slice 714 — Dino: store screenshot layout defects (Duo titles and menu dots, caption clips the icon)

**Product:** Dino

*Planned (new 2026-12-23, plan cleanup); not started.*

**Touches:** `src/Dino/DinoReader.App/**/*Shelf*` (shelf layout on iPhone Duo), `tools/dino/promo/store/*`, `tools/emulator/*.ps1` (caption rendering), `docs/store-listings/screenshots/dino/*`

**Untried:** none

## Why

Found while running Slice 504 Part B (2026-12-22), moved out by the plan cleanup 2026-12-23. These are layout defects in store screenshots, not part of the "ages 1 to 9" work.

## Work

- [ ] 1. iPhone Duo store shots (run 50968868672): book titles are truncated and the menu dots overlap the covers. Reproduce, then fix the layout. Verify: retaken Duo shots viewed.
- [ ] 2. Captioned phone shot 6: the caption band clips the top of the Dino icon. Fix the caption rendering, re-render, verify every captioned phone language set with the size check and a viewed sheet.
