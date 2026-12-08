### Slice 537 — Dino's name in Persian and Arabic script: داینو / داينو, never دینو / دينو
**Product:** Dino

*Claimed by a night run 2026-12-08.*

*Plan-cleanup check 2026-12-08: keep open, nothing built. origin/main still holds دینو on 23 lines (fa.resx), دينو on 24 (ar.resx), ディノ on 14 (ja.resx), دینو on 2 lines (store-listings fa.md). Item 4's grep also finds the old spelling in `worker/sonos-labels.ts` (lines 36, 37, 128, 129) and the asserts in `worker/sonos-link.test.mjs:1116` and `worker/sonos-shelves.test.mjs:97`: part of item 4. No book text or `site/` hit.*

*Planned 2026-12-07 from the owner's correction while making the first flyers: "it is dino- read as daino! not read as dino!". The name is said "Dai-no"; دینو / دينو read "Dee-no".*

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.fa.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.ar.resx`, `docs/store-listings/dino/fa.md`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.ja.resx`

*Japanese added 2026-12-08: the owner chose ダイノ ("Dai-no") over the app's ディノ ("Di-no") when the Japanese flyer was made ("\"Dai-no\"").*

## Work

1. `AppResources.fa.resx`: every `دینو` becomes `داینو` (23 lines hold it, counted with `grep -c` on 2026-12-07).
2. `AppResources.ar.resx`: every `دينو` becomes `داينو` (24 lines).
3. `docs/store-listings/dino/fa.md`: the 2 lines with `دینو` use `داینو`. The repo text only; pushing it to the stores is a store write and waits for the owner's own ask that turn (`home/rules/store-publishing.md`).
4. Grep the rest of the repo (book texts in `content/dino/*/translations/`, the Farsi review tables, the Worker and `site/`) for either wrong spelling and fix any found in the same pass; a Farsi pronunciation table that already maps the Latin "Dino" stays as it is.
5. Check the Persian, Arabic and Japanese app screens that show the name on the S21 (`device-test`), Dino dev build.
6. `AppResources.ja.resx`: every `ディノ` becomes `ダイノ` (14 lines, counted with `grep -c` on 2026-12-08; no other repo file holds `ディノ`). Item 4's grep covers Japanese too.

## Not in this slice

- The flyers and the `ad-builder` skill already use the right spelling (PR #1660).
