### Slice 820 — Dino: the free preview label breaks into two lines on a phone
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: a layout fix on an existing screen.

**Touches:** `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs` (over 20 lines)

**Kind:** bug

#### Where it was found

S21, Play build 1.152.7, English, phone upright, 2027-01-01 17:23. Board card `readthestupidtext/bug-dino-preview-chip-wraps`.

#### Evidence

- Picture `D:/ReadTheStupidText-worktrees/_shots/previews/01-fox-preview.png`.
- `ReadingPage.Preview.cs`, `MarkPreview`: the chip has a fixed height (`ChipHeight`, 30) and its label has no line limit and no shrinking; `RenderPreviewChip` writes the page and the count into it. Likely the label gets less width than the words need, and wraps.

#### How to see it

On a phone held upright, open the free preview of a book that is not owned and look at the label at the top of the page.

#### Work

- [ ] **1.** The label stays on one line inside its chip: the chip gets the width it needs, and the text gets smaller when there is no more room. The page number and the count are never cut.
- [ ] **2.** Check it in the languages with the longest wording of `Preview_Chip` and in Persian.

**Verification:** S21 upright, screenshots of a preview in English, Persian and the longest language: one line, the page and the count whole, nothing over the other buttons.
