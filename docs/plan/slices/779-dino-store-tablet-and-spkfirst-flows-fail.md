### Slice 779 — Dino: the `store-tablet` and `spkfirst-pages` flows fail

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Touches:** `.maestro/dino/store-tablet.yaml`, `.maestro/dino/spkfirst-pages.yaml`; `src/Dino/DinoReader.App/StorePage*` only if the app is at fault.

**Analytics:** none: test flows; a user-facing change found here adds its own.

**Found** by the final live checks of 2026-12-30, on debug builds of 05f6d6129 (source-equal, not the released build). Logs: `D:\ReadTheStupidText-worktrees\reviews\lc-fin-bb74e\`. The causes are not established.

- `store-tablet`, tablet emulator: `scrollUntilVisible StoreThemeShortReads` (yaml line 106) did not find the row in 60 s, after `shot-PadMain`; the app logged `shape=tablet columns=4 themes=3`.
- `spkfirst-pages`, S21: after skip-first-run the shelf showed an empty "My stories" (`items=0`), so `StoryTile` was not visible. Likely leftover dev-app data from earlier flows (the flow does not clear state).

**Work items**

- [ ] 1. Find why each flow fails (flow, test data or app) and fix it.
- [ ] 2. Run `store-tablet` to its end and `spkfirst-pages`; then run `dino-tablet-upright-pages`, which got no result (cut by the time limit).

**Done when** all three flows pass.
