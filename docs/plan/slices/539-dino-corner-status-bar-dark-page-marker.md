### Slice 539 — Dino: the grown-ups corner never logs its dark status-bar page
**Product:** Dino

**Plan-cleanup check 2026-12-08 (verdict: keep open, item 1 answered, scope rewritten):** the marker is not missing and there is no defect. `GalleryPage.xaml.cs` on origin/main has `bool IInkUnderStatusBar.InkUnderStatusBar => false;` with the comment "Slice 418: there is no ink corner header any more" (commit a02001778), and `ApplyBarColours` paints Cream (Books) or Sand (Store, Settings), so the real line is `bg=#FFF6E6 ... darkIcons=True`: dark icons on a light page, which is readable. The stale part is `.maestro/dino/dino-corner-status-bar-and-tabs.yaml` line 7 (`expect-log: [StatusBar] page=GalleryPage bg=#2B2540 flag=True darkIcons=False`, from Slice 349's removed ink header). Android and iOS share `SystemBarIcons.ForPage`, so no per-platform app change.

**Plan-cleanup check 2026-12-09 (verdict: keep open, items 2 and 3 are the slice's own work):** re-read origin/main 8bef7eb0e. `.maestro/dino/dino-corner-status-bar-and-tabs.yaml` line 7 still expects `bg=#2B2540 flag=True darkIcons=False` and its header says "light over the ink"; `tools/emulator/screenshot-frames.json` lines 43-45 still say "ink status bar". `GalleryPage.xaml.cs` line 19 still `InkUnderStatusBar => false`. No outside waits, no moved items.

**Touches:** `.maestro/dino/dino-corner-status-bar-and-tabs.yaml`, `tools/emulator/screenshot-frames.json` (the item 2 rewrite is flow and label text only; no app code changes).

Source: live check 2026-12-08 on emulator-5554 (origin/main fb5795278, Debug build), recorded in [Slice 349](349-dino-corner-status-bar-and-tab-labels.md) *Not yet verified*. Slice 349 is closed, so no wave would pick the failure up (feedback loop 2026-12-07-2319, [note](../notes/2026-12-07-2319-feedback-loop.md)).

## Work items

1. [x] (answered 2026-12-08, see the check note above: no defect, the flow is stale) Find why, after `HOOK enter-grown-up entered`, no `[StatusBar] page=GalleryPage bg=#2B2540 flag=True darkIcons=False` line appears (the log only shows `bg=#FFF6E6 ... darkIcons=True` and later `bg=#F3EFE6`): is the corner page's status bar still drawn with dark icons on a dark background (unreadable icons, a real defect), or does the marker only miss a log line? Read the code and the logcat first.
2. [ ] Rewritten, no app fix: update the flow `.maestro/dino/dino-corner-status-bar-and-tabs.yaml` (header comment, `expect-log` line 7 and any other ink/`#2B2540` expectation) to the current corner: `[StatusBar] page=GalleryPage bg=#FFF6E6 flag=False darkIcons=True` on Books, and the sand colour on Store and Settings; fix the matching frame labels in `tools/emulator/screenshot-frames.json` if they say ink.
3. [ ] Verify: flow `dino-corner-status-bar-and-tabs` passes on the emulator with the updated marker, and a screenshot of the corner shows dark status-bar icons on the cream page.
