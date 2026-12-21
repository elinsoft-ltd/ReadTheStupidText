### Slice 690 — Dino: the Books, Store and Settings tabs held sideways stop redrawing once they are drawn
**Product:** Dino

*Built 2026-12-21, merged as PR #2327 (543c8ef8d). Items 1-4 built; `dino-redesign-store-settings` passed once on the Android emulator; the repeat runs, `dino-landscape-store` and the iPhone simulator are not yet run (see *Not yet verified*).*

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/CornerTabs.cs`, `src/Dino/DinoReader.App/LockBar.cs`, `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs`, `src/Dino/DinoReader.Core/LockBadgePlacement.cs`, `tests/Dino/DinoReader.Tests/`, `.maestro/dino/dino-redesign-store-settings.yaml`, `.maestro/dino/dino-landscape-store.yaml` (the last two widened in pass 2: the Core file for the pure placement, the flow for item 3's header lines)

**Source.** Found while testing Slice 648 part C (2026-12-19), then run on `main` (4ab8f39c4) to compare: the same failure, so part C did not cause it.

**Seen (Android emulator RTST_Test, Debug, flow `dino-redesign-store-settings`).**
- Phone held sideways, grown-ups corner open: `[Layout] slow page=GalleryPage passes=` climbs 40, 80, 160 ... 2560 and had not stopped when the phone went upright again. On `main` it reached 2560 in 22 s on the Store tab and in 18 s on the Settings tab. Upright, the Store tab peaks at 160 and settles.
- The flow then fails at `assertVisible id: LockChip` on the Reading speed page, although the chip is drawn in the part C run's pictures. The same assertion failed on the S21 on 2026-12-11 (Slice 556, *Follow-ups*).
- Logs of the `main` run: `D:\ReadTheStupidText-worktrees\reviews\s648m-logs\`.
- The Books tab loops too (2026-12-20, found in Slice 648 part D). On `main` 6e3510886 (without part D), flow `dino-landscape-store`, Books tab turned sideways before the Store is opened: passes 80, 160, 320, 640, 1280 (1280 at 11.6 s), still climbing to 2560 at 21.5 s after the Store tap, settling only once upright; the flow itself passes. Log: `D:/ReadTheStupidText-worktrees/reviews/s648m-logs/books-landscape-main.log`; part D's log shows the same pattern: `D:/ReadTheStupidText-worktrees/reviews/s648d-logs/`. Hint for work item 1, not a finding: the cause is not in a single tab's content.

**Why.** A page that never stops laying out keeps the processor busy all the time a parent holds the phone sideways there, and it may be what keeps the check from passing.

**Not known yet.** What restarts the layout, whether the endless layout is what hides the chip from the check, and whether it happens on iPhone, on Windows or in a Release build.

**Work**
- [x] 1. Find what restarts the layout: name the element that invalidates (extend the Debug-only trace if it cannot), and write it here before any fix. See *Cause (item 1)* below.
- [x] 2. Fix it in the shared code, for Android and iOS (built; one `dino-redesign-store-settings` pass on the emulator at cache key d9761801c20c showed no climb; repeat x3, `dino-landscape-store` and the iPhone simulator are owed).
- [x] 3. Make the flow fail when the passes keep climbing after the tab is drawn, on both platforms (both flows carry the header lines: `tab settled ... chrome=rail` expected, `passes=1280` forbidden).
- [x] 4. If the chip assertion still fails once the layout settles, find its own cause and fix it. Cause: the chip's row is hidden by design under a sub page beside a rail; the flow step asserts `GalleryLock` instead (see *Item 4* below; passed in that one emulator run, repeats owed).

**Cause (item 1), written in builder pass 2.**
- Confirmed by the log (`D:\ReadTheStupidText-worktrees\.emulator\logcat-i1\dino-dino-redesign-store-settings.log`, lines 182-196, Settings tab sideways, rail): `[Layout] source page=GalleryPage passes=160 top=Grid@1 m=80 s=0; Grid@2 m=79 s=0; VerticalStackLayout@4 m=78 s=174; Grid@5 m=78 s=78; Border#LapsedLockBadge@6 m=78 s=0`, doubling at 320 (VerticalStackLayout@4 s=351, Grid@5 s=156), 640, 1280, 2560. The page and the content column (Grid@1, Grid@2, s=0) keep their size; the one thing that changes size on every pass is a story tile: its cover `Grid` (Grid@5, `s` equals `m`, one size change per measure) and the tile's `VerticalStackLayout` (@4, two per pass), and the invalidated leaf under it is `Border#LapsedLockBadge`. The tiles are the locked ("lapsed") ones of `GalleryStories` (`StoryTemplate` in `GalleryPage.xaml`, lines 53-96).
- Read from code, NOT shown by the log: `OnTileCoverSizeChanged` (GalleryPage.xaml.cs) is raised by that cover grid's `SizeChanged` and wrote `badge.Margin = new Thickness(0, tile.Height * 0.22, 0, 0)`. A margin is part of the badge's measure, so the write invalidates the badge and the grid; the grid's new size raises `SizeChanged` again. It is the only handler in that subtree that writes a layout property from a size, and it matches the trace (badge `m` equals the grid's `s`). Why the rail makes the margin never reach a fixed point (the tile gets a constrained, changing height beside the rail) is NOT shown; the fix removes the feedback instead of explaining it. The earlier candidate `AspectRatioView` is not what the trace names.
- Why Books, Store and Settings all climbed: the shelf (and its locked tiles) is laid out under every tab, only hidden; the burst at the Books and Store tabs topped out at outer wrappers and settled in the log, so the sustained loop is the Settings-tab one above.
- Fix: the badge is placed with `TranslationY = LockBadgePlacement.TopOffset(tile.Height)` (new pure `src/Dino/DinoReader.Core/LockBadgePlacement.cs`, 22% of the cover height as before, same picture); a translation never enters measure, so the badge no longer feeds the tile's size.

**Pass 3, one device run of `dino-redesign-store-settings` on the fixed build (emulator, cache key d9761801c20c): no climb past the finite bursts was seen in that run's log.** Two failures were left; both read from the run's logs and pictures. This is one run, not the three the Verification asks for.

**Item 1 remainder: the `passes=320` / `640` bursts under the Store page are a one-off fan-out, not a loop.**
- Confirmed by the log (`dino-dino-landscape-store.log` lines 150-191, `dino-dino-redesign-store-settings.log` lines 145-158): the burst follows `[Layout] tab settled tab=store`, comes with 17 `[StoreSale] row state=NotForSaleNow` lines (the rows' plan applied after the test store's prices failed, `[StorePrices] failed notice shown=True`), and ends with `[StoreHome] shown ... tiles=6`, `[Layout] after name=RenderStore`, a 321 ms `[Main] stall ... spans=RenderStore:238x1,StoreRow.Apply:5x23`. Sources: `VerticalStackLayout@10/9/8, ScrollView@7, Grid#StoreHome@6 m=160 s=0`, then `Grid@5, StorePage@4, ContentView@3 m=320 s=0`: the same count at every ancestor is one count of leaf invalidations bubbling up, with no size change (s=0). No further `[Layout] slow` line follows it (the next is the tab change 7 s later).
- Confirmed by the redesign log: the same 320 burst happens UPRIGHT (`[Layout] slow ... passes=320` at 11:05:28.295, chrome=bar, before the phone is turned), so it is not caused by the rail or by sideways. The earlier line here "upright it peaks at 160" was wrong for this build (160 was the first Store render only; the price apply after it adds the rest).
- Inferred, NOT shown: the count scales with the cards on the home (about 22: 4 free, 3 highlight rows, plus the tiles) times the properties a row's `Apply` sets on each card; no run varied the card count.
- Decision: the loop is detected by the `[Layout] tab settled` line (a loop never goes 400 ms without an event; the flows expect it on Store and Settings) and the count guard moves from 320 to `passes=1280` (the loop reached 1280 at about 11.6 s and 2560 at about 21.5 s on `main`; the largest finite burst seen is the 640 report, so 1280 sits above it). The settled expectations name `chrome=rail`, because the upright `chrome=bar` lines start with the same words. The two flows' `expect-no-log` now say `passes=1280`. Follow-up, not built (outside this slice, a Store-page change that would need its own device run): apply the rows' plan once per render instead of once per card property.

**Item 4: the chip is not absent by accident; the flow step was wrong.**
- Confirmed by the run's hierarchy dump and picture (`step-031-assertCondition-LockChip`): sideways with the Reading speed page open, the rail shows `GalleryLock` ("Unlocked", with the "Tap to lock. Locks itself in 581s" tip) and the page's own header (`GrownUpBack`, `SettingsTitleReadingSpeedPage`); there is no `LockChip` in the tree and nothing covers it.
- Confirmed by code: `ApplyTabShape` sets `ContentHeader.IsVisible = ShelfPageRules.RailTitleRowShown(rail, settingsSub, ...)`, which is false while a Settings sub page is open beside a rail (Slice 648 D: "a sub page of any tab hides the content title row beside a rail", `ShelfUiPass.cs:104`). The chip lives in that row (`MoveFlagAndChip`). So the layout loop was never the cause; the same assertion failed on the S21 on 2026-12-11 for this reason.
- Fix: the flow asserts `GalleryLock` (in the rail and in the bar, `CornerTabs.Ids`) on the Reading speed page instead of `LockChip`; the two earlier and the last `LockChip` asserts (Store tab, the Settings list) stay, they pass. No app code changed for item 4.
- Found, not edited (outside Touches): `dino-landscape-settings.yaml` asserts `LockChip` with the Animal sounds sub page open sideways (its line 67), the same state, so on a phone rail it should fail the same way; not run here.

**Built in builder pass 1 (no device run; superseded by *Cause (item 1)* above, which names the element).**
- Item 1 was not done in pass 1: the element was not named yet. What the logs of the `main` runs show (`s648m-logs`, `s648d-logs`): the climb starts exactly when the rail appears (tablet log: `[Landscape] shelf layout=rail` at 01:31:09.117, `passes=123` at 01:31:09.580) and not before, in the grid and bar layouts the same page settles at 160; there are about 110 events a second all the time (40 to 80 in 50 ms, 1280 at 11.6 s, 2560 at 21.5 s), no `[Main] stall` line during the climb (the main thread is not stuck, it is asked again and again), and no `[Layout] after` / `[Redesign]` line (so `ApplyTabShape`, `ApplyChromeCore` and the shelf's own apply code do not run again): the loop is inside measure/arrange, not in the page's apply code. It is the same on the Books, Store and Settings tabs and with the kids' rail (grownUp=False), so it belongs to what the rail adds (the rail column, `CornerTabs` rows, `ShelfHeader` beside a rail, `ContentHeader`, the top safe-area edge the content keeps beside a rail), not to a tab's content. Candidate read from code only, NOT confirmed: `AspectRatioView` + `DeferredRemeasure` can ping-pong between two widths (a measure at another width than the one asked for clears the guard in `Measured`, so a parent that offers one width to measure and another to arrange posts a remeasure for ever); but Settings has no `AspectRatioView`, so it cannot be the only one.
- The Debug trace now names it: `LayoutPassTrace` (Debug) watches every element under the page from the first slow report on and each later `[Layout] slow` line is followed by `[Layout] source page=GalleryPage passes=<n> top=<Type#AutomationId@depth m=<measure invalidations> s=<size changes>; ...>` (five busiest elements since the line before; the deeper element among equal `m` started it; pure part `LayoutSourceTally`, tests `LayoutSourceTallyTests`). One sideways run of `dino-redesign-store-settings` on the emulator (or `dino-landscape-store`) prints the element; write it here, then do items 2 and 4.
- Item 3, built for `dino-redesign-store-settings` only: `GalleryPage.NoteTabSettled` (Debug) writes `[Layout] tab settled tab=<tab> chrome=<bar|rail>` once no layout event came for 400 ms after a tab was drawn, and the flow expects it for Store and Settings and expects no `[Layout] slow page=GalleryPage passes=...` line at the first threshold (`expect-no-log`; 320 in pass 1, 1280 now); on iOS the same `# expect-log` markers are read by `dinoreader-ios-sim.yml`. `dino-landscape-store.yaml` now carries the same two header lines (`tab settled tab=store chrome=rail`, `passes=1280`).

**Changed while building.**
- The plan said to find the restarting element and fix it; the cause was one element (the locked-tile badge, `LapsedLockBadge`) writing `Margin` from the cover grid's `SizeChanged`. The fix is `TranslationY` from the new pure `LockBadgePlacement` in `DinoReader.Core`, which widened Touches by that file and the two flows.
- The Store-page burst of 320-640 is a one-off fan-out, not a loop, so the flow guard is `expect-no-log passes=1280` plus `expect-log` `tab settled ... chrome=rail` for Store and Settings (builder pass 1 had 320, review pass 3 had `2560` and no `chrome=rail`).
- The `LockChip` assertion was a wrong flow step (the title row is hidden beside a rail by design); the flow now asserts `GalleryLock`. No app code changed for item 4.
- The Debug trace was extended (`LayoutPassTrace`, `LayoutSourceTally`) to name the element.
- Checks: Shared.Tests 1886 pass; Dino tests 6678 pass, 452 fail only because this worktree has no `content/dino` (CI has it).

## Review
Findings files: `D:\ReadTheStupidText-worktrees\reviews\690-medium.md`, `690-medium-2.md`, `690-medium-3.md`, `690-high.md` (high review: 1 important, fixed: the rail-only `chrome=rail` expectations and the `GalleryLock` assert broke `dino-redesign-store-settings` on RTST_Tablet; removed, the flow keeps the `passes=1280` guard; 4 small, listed below). Three reviews: the first two found no important finding; the third (on the device-fix files) found 2 important ones (the `tab settled` expectations matched the upright `chrome=bar` lines, and `passes=2560` would pass a shorter loop), both fixed and then device-verified in the one emulator run.

#### From review
- review read: D:\ReadTheStupidText-worktrees\reviews\690-medium.md findings 5/5 "can name the wrong element"
- review read: D:\ReadTheStupidText-worktrees\reviews\690-medium-2.md findings 3/3 "The comment about the grid holding the cover alone was left above the Debug MeasureOverride block"
- review read: D:\ReadTheStupidText-worktrees\reviews\690-medium-3.md findings 6/6 "GalleryLock is valid on both bar and rail"
- Applied: 690-medium-3 #1 and #2 (important: `chrome=rail` expectations and `passes=1280` guard in both flows) and #3 (stale paragraphs and ticks in this file).
- Small findings left, not fixed: see *Small review findings (not fixed)*; 690-medium-3 #5 and #6 are carried as *Not yet verified* lines instead.

#### Small review findings (not fixed)
- src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:108 `[Layout] source` can name the wrong element: counts are never reset between bursts (reviews/690-medium.md #1)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2738 `[Layout] tab settled` can be written twice for one tab (A, B, A within 400 ms) (reviews/690-medium.md #2)
- src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:62 `Walk` subscribes handlers at each slow report on the main thread and never removes them (reviews/690-medium.md #3, 690-medium-2.md #3)
- tests/Dino/DinoReader.Tests/LayoutSourceTallyTests.cs:7 indents with spaces, no test for the `ThenByDescending(Size)` tie-break (reviews/690-medium.md #4)
- .maestro/dino/dino-redesign-store-settings.yaml:18 the count guard only trips at the chosen limit; a burst below it passes (reviews/690-medium.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2221 the cover-grid comment is stranded above the Debug MeasureOverride block (reviews/690-medium-2.md #1)
- src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:97 `NoteWhenSettled` re-posts every 400 ms with no retry cap (reviews/690-medium-2.md #2)
- .maestro/dino/dino-redesign-store-settings.yaml:109 `GalleryLock` proves the control exists, not the "Unlocked" chip; no `LockChip` assert where the title row is shown (reviews/690-medium-3.md #4)

- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2737 the settled line can be written before the post-apply layout has started (reviews/690-high.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2731 `_settledWatch` is never cleared, so a later visit to the same tab and chrome writes no second settled line (reviews/690-high.md #3)
- src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:91 the settled check uses one static last-event time shared by all attached pages (reviews/690-high.md #4)
- .github/workflows/dinoreader-ios-sim.yml:807 the iOS simulator marker step reads only `# expect-log:` lines, so the `passes=1280` guard is Android-only (reviews/690-high.md #5)

#### Not yet verified
- The Settings-tab rail settled line is no longer asserted in `dino-redesign-store-settings` (it also runs on RTST_Tablet, bar sideways); it is proved by the `passes=1280` guard only. The Store-tab rail settled line stays in `dino-landscape-store` (phone).
- `dino-redesign-store-settings` three passes in a row on the Android emulator (one pass so far, cache key d9761801c20c, after the final flow edit).
- `dino-landscape-store` on the emulator (writes `tab settled tab=store chrome=rail`, no `passes=1280`).
- The same sideways steps on the iPhone simulator through `dinoreader-ios-sim.yml`; iOS compile of the Debug trace (`-p:IncludeIos=true` not built here).
- `.maestro/dino/dino-landscape-settings.yaml` line 67 asserts `LockChip` with a sub page open sideways and should fail on a phone rail (use `GalleryLock`; outside Touches, not edited, not run).
- The lock badge's drawn position and tap target at several real tile sizes (the placement is 22% of the cover height as before, covered by `LockBadgePlacementTests` only).
- The item 4 chip step beyond that one run.
- Follow-up, not built: apply the Store rows' plan once per render instead of once per card property (needs its own device run).

#### For CLAUDE.md
- A tile element whose position follows its parent's `SizeChanged` is moved with `TranslationY`/`TranslationX`, never `Margin`: a margin enters measure and can feed the size back (`GalleryPage.xaml.cs` lock badge, `LockBadgePlacement` in `DinoReader.Core`). (Slice 690: docs/plan/slices/690-dino-sideways-layout-never-settles.md)

**Verification**
- `dino-redesign-store-settings` passes 3 times in a row on the Android emulator, (on the phone rail `dino-landscape-store` asserts `tab settled tab=store chrome=rail`), and no `passes=1280` or higher line appears (the Store's one-off row apply may report 320 or 640, upright as well).
- `dino-landscape-store` writes `tab settled tab=store chrome=rail` and no `passes=1280` or higher line.
- The same sideways steps on the iPhone simulator through `dinoreader-ios-sim.yml`.
- The Dino tests pass.
