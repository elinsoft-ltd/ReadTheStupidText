### Slice 824 — Dino: on a two-screen phone the "prices did not load" message lies across the fold
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: a layout fix on an existing screen.

**Touches:** `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StorePaneRulesTests.cs` (under 20 lines)

**Kind:** bug

#### Where it was found

Slice 698 part C, the two-screen emulator `duo-inner`, live store, Persian, 2026-12-27. Board card `readthestupidtext/slice-698/part-C/bug-duo-banner-hinge`.

#### Evidence

- Picture `duo-home-fa.png` of that run: the message and its Try again button lie over the fold.
- `PricesFailedBlock` and `PricesLoadingBlock` (`StorePage.xaml`) stand in the store home's full-width column. `PlaceNotices` (`Store/StorePage.Panes.cs`) keeps the loading, offline and empty messages on the left screen, and does not handle these two (likely cause).
- Read on `origin/main` 2027-01-02: that cause is out of date. `d66db1fd8` (2026-12-27 19:53Z, Slice 698 part C) gives both messages the left screen's margin in `ApplyHomeSizes` (`Store/StorePage.Shape.cs`) and ends `ApplyPricesNotice` (`StorePage.xaml.cs`) with `ScheduleDuoLog()`. Whether the picture is older than that commit is not recorded. So the emulator check below runs first, on the code as it is; code changes only if it fails.

- Emulator run 2027-01-02, `duo-inner`, today's code, English and Persian: both messages lie wholly on the left screen (x 263 to 1072 px, the fold is at 1125 px); on one screen the message spans the page with 28 dp margins. So item 1 holds with no code change. The Persian page is not mirrored: only its text is right-to-left.
- The same run shows item 2 is not done: after `[StorePrices] loading notice shown=True` a `[StoreDuo]` line follows, but after `failed notice shown=True` none does, in both languages. Likely cause (read in the code): `LogDuoPage` (`Store/StorePage.Panes.cs`) writes a line only when it differs from the last one, and swapping the strip for the message leaves the text the same (`hinge=clear ... notices=2`).

#### How to see it

Open the store on the `duo-inner` emulator with both screens in use while the prices cannot load.

#### Work

- [x] **1.** With two screens in use, both price messages stand in one screen's column, never over the fold, in left-to-right and right-to-left languages; on one screen nothing changes.
- [ ] **2.** The `[StoreDuo]` log line is written again when one of them appears, so a check can read whether the fold is clear. How: in `ApplyPricesNotice`, when either message changes from hidden to shown, forget the last written line before `ScheduleDuoLog()`, so the next one is written even when its text is the same. When nothing newly appears, a repeated line is still left out. Debug only.

**Built, item 2:** `ApplyPricesNotice` (`StorePage.xaml.cs`) remembers whether each message was shown before and, when either one newly appears, sets `_lastDuoLine = null` before `ScheduleDuoLog()`, so the `[StoreDuo]` line is written again with the same text. A message that only goes away, or no change, still leaves a repeated line out. All inside `#if DEBUG`. Test: `StorePaneRulesTests.A_price_message_that_newly_appears_forgets_the_last_duo_line_in_debug_only` (fails without the change, passes with it). Item 2 stays unticked until the `duo-inner` emulator check on the PC.

## Review

Cloud review medium (s824-medium.md): Important findings: 0.

#### Small review findings (not fixed)

- `StorePaneRulesTests.cs:564`: the test matches source text and its `"} #endif"` assertion proves little; it is the repo's usual source-scan style, a test-quality nit only.

Not built here: the MAUI app, and `Shared.Windows.Tests` (`shared-windows-tests` needs Windows).

**Verification:** `duo-inner` emulator with prices that fail, in English and Persian: a screenshot with the message on one screen, and the log line says the fold is clear with at least one message up.
