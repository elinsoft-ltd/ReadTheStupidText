### Slice 824 — Dino: on a two-screen phone the "prices did not load" message lies across the fold
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: a layout fix on an existing screen.

**Touches:** `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines)

**Kind:** bug

#### Where it was found

Slice 698 part C, the two-screen emulator `duo-inner`, live store, Persian, 2026-12-27. Board card `readthestupidtext/slice-698/part-C/bug-duo-banner-hinge`.

#### Evidence

- Picture `duo-home-fa.png` of that run: the message and its Try again button lie over the fold.
- `PricesFailedBlock` and `PricesLoadingBlock` (`StorePage.xaml`) stand in the store home's full-width column. `PlaceNotices` (`Store/StorePage.Panes.cs`) keeps the loading, offline and empty messages on the left screen, and does not handle these two (likely cause).
- Read on `origin/main` 2027-01-02: that cause is out of date. `d66db1fd8` (2026-12-27 19:53Z, Slice 698 part C) gives both messages the left screen's margin in `ApplyHomeSizes` (`Store/StorePage.Shape.cs`) and ends `ApplyPricesNotice` (`StorePage.xaml.cs`) with `ScheduleDuoLog()`. Whether the picture is older than that commit is not recorded. So the emulator check below runs first, on the code as it is; code changes only if it fails.

#### How to see it

Open the store on the `duo-inner` emulator with both screens in use while the prices cannot load.

#### Work

- [ ] **1.** With two screens in use, both price messages stand in one screen's column, never over the fold, in left-to-right and right-to-left languages; on one screen nothing changes.
- [ ] **2.** The `[StoreDuo]` log line is written again when one of them appears, so a check can read whether the fold is clear.

**Verification:** `duo-inner` emulator with prices that fail, in English and Persian: a screenshot with the message on one screen, and the log line says the fold is clear with at least one message up.
