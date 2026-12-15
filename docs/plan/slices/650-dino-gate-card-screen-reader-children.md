### Slice 650 — Dino: the grown-ups' gate card keeps its controls reachable by screen reader

**Product:** Dino

*Status: planned (Slice 561 batch 12, item 8 of its new-slices list; read from code, never run).*

`src/Dino/DinoReader.App/GatePage.xaml:19` sets `SemanticProperties.Description` on the card `Border`. MAUI's accessibility docs (as quoted in `reviews/s561-medium-23.md` #1) say that on iOS a Description on a control with children makes the children unreachable, so the hold ring (or Continue), the answer keys and Cancel are likely unreachable with VoiceOver on the centred card (iPad and sideways iPhone). This repo met the same on the reading header (Slice 441).

## Work items

- [ ] 1. Move the description so the card's children are reachable, on iOS and Android. Verify: `ios-landscape-gate.yaml` asserts the child controls again and passes on the simulator; the Android gate flow passes.

**Touches:** `src/Dino/DinoReader.App/GatePage.xaml`, `.maestro/dino/ios-landscape-gate.yaml`

resume: 2026-12-15T06:55:36.761Z work saved after a usage limit: 2 uncommitted file(s) committed and pushed to feat/s650; read the diff against origin/main and continue from the ledger stage.
