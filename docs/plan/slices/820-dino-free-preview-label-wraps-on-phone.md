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

- [x] **1.** The label stays on one line inside its chip: the chip gets the width it needs, and the text gets smaller when there is no more room. The page number and the count are never cut.
- [ ] **2.** Check it in the languages with the longest wording of `Preview_Chip` and in Persian.

#### Built, item 1

- `DinoReader.Core/PreviewChipFit.cs`: the pure sizing rule (`SizeFor`, `RoomFor`); tests in `PreviewChipFitTests.cs`.
- `ReadingPage.Preview.cs`: the chip's label is `NoWrap`, `MaxLines` 1. `RenderPreviewChip` puts the size back to 13, measures the words once and fits them; `FitPreviewChip` runs again when Header, HeaderControls or Root change size and when the chip changes parent (header, trailing row, back). The room is the page's width (`Root.Width`) less the header padding, back button, gaps, controls and chip padding, never the chip's or the floating header's own width, so there is no loop. A bigger system text size measures wider and shrinks the same way.
- Not built here (no MAUI heads on Linux): the Android, iOS and Windows heads. Item 2 is the phone check on the PC; not ticked.

## Review

Review 1 (high, 3 important, fixed) and review 2 (medium, 1 important, fixed). Small findings, not fixed:

- The duo (two-pane) preview still subtracts the back button's width, which has moved out of the header: the chip may shrink a little early, never clipped.
- The size floor (6) still clips if nothing fits; an exact fit has no margin beyond the 2% kept in `PreviewChipFit`.
- The words are measured per page text, so the size can differ between pages; a change of only the system font scale is not re-measured until the text is rendered again.
- Five anonymous size handlers are not removed when the page goes (they live as long as the page).
- A change of only `Header.Margin` or `Transport.Margin` fires no SizeChanged, so the fit does not rerun (no path changes only a margin).
- A fill header may read a stale `Header.Width` for one pass when the layout goes from floating to fill; it corrects itself.
- The **Touches** line omits `src/Dino/DinoReader.Core/PreviewChipFit.cs` and `tests/Dino/DinoReader.Tests/PreviewChipFitTests.cs`.

**Verification:** S21 upright, screenshots of a preview in English, Persian and the longest language: one line, the page and the count whole, nothing over the other buttons.
