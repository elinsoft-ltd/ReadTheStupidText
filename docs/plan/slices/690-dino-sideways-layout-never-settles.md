### Slice 690 — Dino: the Books, Store and Settings tabs held sideways stop redrawing once they are drawn
**Product:** Dino

*In progress (claimed).*

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/CornerTabs.cs`, `src/Dino/DinoReader.App/LockBar.cs`, `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/dino-redesign-store-settings.yaml`

**Source.** Found while testing Slice 648 part C (2026-12-19), then run on `main` (4ab8f39c4) to compare: the same failure, so part C did not cause it.

**Seen (Android emulator RTST_Test, Debug, flow `dino-redesign-store-settings`).**
- Phone held sideways, grown-ups corner open: `[Layout] slow page=GalleryPage passes=` climbs 40, 80, 160 ... 2560 and had not stopped when the phone went upright again. On `main` it reached 2560 in 22 s on the Store tab and in 18 s on the Settings tab. Upright, the Store tab peaks at 160 and settles.
- The flow then fails at `assertVisible id: LockChip` on the Reading speed page, although the chip is drawn in the part C run's pictures. The same assertion failed on the S21 on 2026-12-11 (Slice 556, *Follow-ups*).
- Logs of the `main` run: `D:\ReadTheStupidText-worktrees\reviews\s648m-logs\`.
- The Books tab loops too (2026-12-20, found in Slice 648 part D). On `main` 6e3510886 (without part D), flow `dino-landscape-store`, Books tab turned sideways before the Store is opened: passes 80, 160, 320, 640, 1280 (1280 at 11.6 s), still climbing to 2560 at 21.5 s after the Store tap, settling only once upright; the flow itself passes. Log: `D:/ReadTheStupidText-worktrees/reviews/s648m-logs/books-landscape-main.log`; part D's log shows the same pattern: `D:/ReadTheStupidText-worktrees/reviews/s648d-logs/`. Hint for work item 1, not a finding: the cause is not in a single tab's content.

**Why.** A page that never stops laying out keeps the processor busy all the time a parent holds the phone sideways there, and it may be what keeps the check from passing.

**Not known yet.** What restarts the layout, whether the endless layout is what hides the chip from the check, and whether it happens on iPhone, on Windows or in a Release build.

**Work**
- [ ] 1. Find what restarts the layout: name the element that invalidates (extend the Debug-only trace if it cannot), and write it here before any fix. Candidates to check first, none shown yet: the side rail, the size-changed handlers, `AspectRatioView` (it measures and arranges in the same traces), the chip's once-a-second text.
- [ ] 2. Fix it in the shared code, for Android and iOS.
- [ ] 3. Make the flow fail when the passes keep climbing after the tab is drawn, on both platforms.
- [ ] 4. If the chip assertion still fails once the layout settles, find its own cause and fix it.

**Verification**
- `dino-redesign-store-settings` passes 3 times in a row on the Android emulator, and no `passes=320` or higher line appears while sideways.
- `dino-landscape-store` shows no `passes=320` or higher line while sideways (it passes today even while the count climbs).
- The same sideways steps on the iPhone simulator through `dinoreader-ios-sim.yml`.
- The Dino tests pass.
