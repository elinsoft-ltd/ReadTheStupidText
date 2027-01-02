# Slice 841 — Dino: on a sideways phone at large text the side menu draws "Locked" over Store and Settings

**Product:** Dino

*Planned 2027-01-02 from the Slice 830 part B device run.*

**Untried:** none

**Analytics:** none: only the layout of an existing menu changes

**Touches:** `src/Dino/DinoReader.App/CornerTabs.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.Core/LabelFit.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/LabelFitTests.cs` (under 20 lines), `.claude/test-map.json` (generated)

**Seen:** Android emulator, debug build of feat/s830b (09ec74f95, which has part A of Slice 830), Persian, phone held sideways, 320 dp high, font scale 2.0: the side menu's names take more height than the screen has. The second name wraps to two lines over the divider, the foot's "Locked" row is drawn on top of "Store" so neither reads, and Settings is not visible at all. Nothing in the menu scrolls.

Slice 821 made the names whole by width; this is about height.

## Work items

- [x] **1.** The side menu never draws one row over another: when its rows and the "Locked" foot do not fit the window's height, the rows above the foot scroll (or the menu shrinks them by the same pure rule the labels use), and every row, Settings included, is reachable. Android and iOS; the Windows head uses the same menu and keeps its look when everything fits.
- [x] **2.** The same menu while unlocked (the open lock is bigger) and in reorder mode.

**Verification:** on a phone sideways at the largest text size, Persian and English, Books, Playlists, Store, Settings and the lock are each whole (after a scroll at most) and none overlaps another; at normal text size the menu looks as before.
