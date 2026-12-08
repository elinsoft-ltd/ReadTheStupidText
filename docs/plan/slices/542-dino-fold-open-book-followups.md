# Slice 542 — Dino: fold open-book follow-ups (Slice 403 review leftovers)
**Product:** Dino

*Planned 2026-12-08 (plan-cleanup, moved out of Slice 403 when it closed). Not started.*

**Touches:** `src/Dino/DinoReader.App/{FirstBooksPage.cs,ReadingPage.xaml.cs,SpreadPages.cs,ReadingSurface.cs}`

## Why
Slice 403 shipped the foldable layouts (#1430). Six small review follow-ups were left; each is still true on origin/main (read 2026-12-08).

## Work
- [ ] 1. `FirstBooksPage.cs:192` calls `OnboardingLayout.Shape(width, height, DesktopTips.IsWindows, intro: false)` without `FoldState.Screen, FoldState.Gutter` and has no `FoldLayout.ContentLeftInset` padding; apply both (Slice 460 has merged).
- [ ] 2. `ReadingPage.xaml.cs:1832` wander pill prints `_follower.ReadingPage + 1`, so the text-only open book's pages 3-4 show "Page 2"; show 2*spread+1 when `FoldLayout.ViewOf(_mode) == WordsAcross`.
- [ ] 3. `SpreadPages.Compose` (line 47) paginates the same text twice at the same width; compose once and share the pages.
- [ ] 4. `ReadingPage.ShowBackCoverText` (line 1261) fills text only when the arrangement changes; refresh it in `RenderChrome`/`RefreshOpenBook` while on the back cover.
- [ ] 5. `ReadingSurface.cs:268` fold/unfold in text-only view re-anchors on `FirstSentenceOf(page)` (the spread's left page); anchor on the shown page.
- [ ] 6. `ReadingPage.ApplyOpenBook` runs inside `OnSizeAllocated` and may reset columns and retrigger the surface size change; check on a Fold8 inner AVD for a layout cycle (continuous resize) and fix only if seen.

## Verification
Unit tests for the page-number and anchor rules; the existing `dino-fold-open-book` flow still passes.
