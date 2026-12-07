### Slice 537 — Dino's name in Persian and Arabic script: داینو / داينو, never دینو / دينو
**Product:** Dino

*Planned 2026-12-07 from the owner's correction while making the first flyers: "it is dino- read as daino! not read as dino!". The name is said "Dai-no"; دینو / دينو read "Dee-no".*

**Touches:** `src/Dino/DinoReader.App/Resources/Strings/AppResources.fa.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.ar.resx`, `docs/store-listings/dino/fa.md`

## Work

1. `AppResources.fa.resx`: every `دینو` becomes `داینو` (23 lines hold it, counted with `grep -c` on 2026-12-07).
2. `AppResources.ar.resx`: every `دينو` becomes `داينو` (24 lines).
3. `docs/store-listings/dino/fa.md`: the 2 lines with `دینو` use `داینو`. The repo text only; pushing it to the stores is a store write and waits for the owner's own ask that turn (`home/rules/store-publishing.md`).
4. Grep the rest of the repo (book texts in `content/dino/*/translations/`, the Farsi review tables, the Worker and `site/`) for either wrong spelling and fix any found in the same pass; a Farsi pronunciation table that already maps the Latin "Dino" stays as it is.
5. Check the Persian and Arabic app screens that show the name on the S21 (`device-test`), Dino dev build.

## Not in this slice

- The flyers and the `ad-builder` skill already use the right spelling (PR #1660).
