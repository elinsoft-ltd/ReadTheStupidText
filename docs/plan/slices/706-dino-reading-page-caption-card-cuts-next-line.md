### Slice 706 — Dino: the caption card on the upright reading page cuts the next line in half
**Product:** Dino

*Plan cleanup 2026-12-23: keep open, items 1-4 are not started. `gh pr list` and the remote branches show none for this slice, and no commit on `origin/main` since it was planned names a fix. The 664d sighting is recorded in `664-dino-seven-new-languages.md`, part D. `user-says` found no owner report about it.*

*In progress (claimed).*

**Untried:** none

**Touches:** `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/PictureTextBook.cs`, `src/Dino/DinoReader.Core/TextLines.cs`, `tests/Dino/DinoReader.Tests/**`

**Analytics:** none: a layout fix of an existing card, nothing new to see or tap

**Why.** The Slice 664d session saw it on the S21 (debug build of `feat/s664d`, upright reading page, The Gingerbread Man with the sound pill shown): the caption card cuts the next caption line through the middle, in English too. It was not checked on a released build, and no cause is known.

**Work items**

- [ ] **1.** Reproduce it on the upright reading page with the sound pill shown.
- [ ] **2.** Find the cause.
- [ ] **3.** Fix it on Android and iOS, and on the Windows head if it shares the layout.
- [ ] **4.** Device check: the upright reading page with the sound pill shown.
