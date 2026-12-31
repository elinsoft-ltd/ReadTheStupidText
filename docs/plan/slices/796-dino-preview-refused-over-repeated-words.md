### Slice 796 — Dino: the free preview of The Ant and the Grasshopper is made

**Product:** Dino

*In progress (claimed).*

**Untried:** none

**Analytics:** none: the preview's own events exist already (Slice 648), nothing new to see or tap.

**Touches:** `tools/dino/DinoReader.BookBuilder/PreviewPack.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PreviewPackTests.cs` (its test) (under 40 lines)

**Waits for:** none

Found when the book went live, 2026-12-31: `dino-store.yml` run [52984918194](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52984918194) uploaded six new books, then ended red because this one book has no preview: "2 pages: piece 17 of a later page is in the cut", and the same for 3 pages. The other five got theirs. Until this is fixed the book has no free preview, and a run that tries it again can end red the same way.

`PreviewPack.Leaks` calls a later page's piece leaked when its text is found anywhere inside a text of the cut. Likely cause, from reading the code: a short later piece whose words also stand inside a sentence of the first pages. Those words are in the first pages anyway, so nothing of a later page is given away.

- [x] **1.** Run `preview-needs ant-and-grasshopper` on this PC (that book's folder only, never the whole library) and look at piece 17 to confirm the cause.
  Result (run on the PC, 2026-12-31): the 2-page and 3-page cuts both fail with piece 17 (from 0), a 10-word spoken line on page 4 whose words page 1 says too, as whole words between quote marks (split into 2 pieces with another speaker).
  It matches only through the page text of the cut; the exact-match `kept` set misses it. Cause confirmed.
- [x] **2.** The check no longer refuses words that the kept pages say themselves; it still refuses a later page's text left in a page, a translation key or a cast name. A test for each side.
- [ ] **3.** After the merge the store run ends green and the book has its preview.

**Verification:** `node .github/scripts/test-map.mjs run`; the preview is proved for every paid book.
