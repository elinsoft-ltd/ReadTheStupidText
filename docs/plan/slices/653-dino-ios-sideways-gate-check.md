### Slice 653 — Dino iOS: the sideways gate check passes

**Product:** Dino

*Status: planned (Slice 561 batch 12, item 11 of its new-slices list; flow or app bug, not yet known).*

`ios-landscape-gate` failed in runs 49440974697 and 49450801677 (364 s, `StoryTile` not visible, cause not read).

## Work items

- [ ] 1. Read the run's log and shots, find the cause, fix the flow or the app (Android too if the app). Verify: PASS with the gate `Sheet` and `ShortCard` markers.

**Touches:** `.maestro/dino/ios-landscape-gate.yaml`, `src/Dino/DinoReader.App/GatePage.xaml`
