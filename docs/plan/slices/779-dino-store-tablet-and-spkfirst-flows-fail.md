### Slice 779 — Dino: the `store-tablet` and `spkfirst-pages` flows fail

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Touches:** `.maestro/dino/store-tablet.yaml` (under 20 lines), `.maestro/dino/spkfirst-pages.yaml` (under 20 lines), `.maestro/dino/dino-tablet-upright-pages.yaml` (under 20 lines); `src/Dino/DinoReader.App/StorePage*` only if the app is at fault.

**Analytics:** none: test flows; a user-facing change found here adds its own.

**Found** by the final live checks of 2026-12-30, on debug builds of 05f6d6129 (source-equal, not the released build). Logs: `D:\ReadTheStupidText-worktrees\reviews\lc-fin-bb74e\`. Causes (read from the failed runs' logs and screenshots):

- `store-tablet`, tablet emulator: `scrollUntilVisible StoreThemeShortReads` (yaml line 106) did not find the row in 60 s, after `shot-PadMain`; the app logged `shape=tablet columns=4 themes=3`. The app is fine: the tile was fully visible in `shot-PadMain` and at the page's bottom (y 1856-1976). **Likely cause, not proven until a device run:** `centerElement: true` on a tile at the end of the page, which can never reach the centre, so Maestro keeps swiping. Maestro's source (`Orchestra.scrollUntilVisible`) loops until the timeout with no end-of-list stop, and gives up centring only after about 4 tries, so the exact path is unconfirmed. Fix: `centerElement` dropped. It is the only scroll in the flow.
- `spkfirst-pages`, S21: the flow waited for `StoryTile` before `import-test-book`. No book ships in the app (`items=0`, empty "My stories"), so it passed only with books left over from earlier flows. Fix: wait for `GalleryTitle`, import, then wait for `StoryTile` (90 s, a slow first import took over 20 s). No `clearState`, retry block kept.
- `dino-tablet-upright-pages`: same fault (clearState plus skip-first-run, then `StoryTile` with no import, and the shelf is empty). Fixed: it waits for `GalleryTitle` (the header container in `ShelfHeader.cs` always carries it, books or not). The rest of the flow (LockChip, Settings, Backup) needs no book. PR #2814 claims the file only by a glob and does not change it.

**Found, not fixed here:** `spkfirst-play.yaml` and `spkfirst-action-after.yaml` wait for `StoryTile` before `import-test-book` (same fault as `spkfirst-pages`).

**Work items**

- [x] 1. Find why each flow fails (flow, test data or app) and fix it.
- [ ] 2. Run `store-tablet` to its end and `spkfirst-pages`; then run `dino-tablet-upright-pages`, which got no result (cut by the time limit).

**Done when** all three flows pass.
