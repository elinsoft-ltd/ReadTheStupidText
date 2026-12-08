### Slice 539 — Dino: the grown-ups corner never logs its dark status-bar page
**Product:** Dino

**Touches:** `src/Dino/DinoReader.App` status-bar code and the corner pages; `tools/**/flows/dino-corner-status-bar-and-tabs*`.

Source: live check 2026-12-08 on emulator-5554 (origin/main fb5795278, Debug build), recorded in [Slice 349](349-dino-corner-status-bar-and-tab-labels.md) *Not yet verified*. Slice 349 is closed, so no wave would pick the failure up (feedback loop 2026-12-07-2319, [note](../notes/2026-12-07-2319-feedback-loop.md)).

## Work items

1. [ ] Find why, after `HOOK enter-grown-up entered`, no `[StatusBar] page=GalleryPage bg=#2B2540 flag=True darkIcons=False` line appears (the log only shows `bg=#FFF6E6 ... darkIcons=True` and later `bg=#F3EFE6`): is the corner page's status bar still drawn with dark icons on a dark background (unreadable icons, a real defect), or does the marker only miss a log line? Read the code and the logcat first.
2. [ ] Fix the cause on Android and iOS (same behaviour on both).
3. [ ] Verify: flow `dino-corner-status-bar-and-tabs` passes on the emulator with the marker, and a screenshot of the corner shows light status-bar icons on the dark page.
