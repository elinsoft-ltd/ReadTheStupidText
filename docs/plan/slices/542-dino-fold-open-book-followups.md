# Slice 542 — Dino: fold open-book follow-ups (Slice 403 review leftovers)
**Product:** Dino

*Built 2026-12-08, merged as PR #1701 (9f75b16). Checked on the emulator (Fold8 inner profile); a physical foldable is not yet reached.*

*Plan-cleanup check 2026-12-10 (verdict: close; all 6 own-work items are ticked and merged in PR #1701).* The only open line was `[owner] A physical foldable`. Read live: memory and `origin/main` docs name no foldable the owner has (device is the S21, R3CR30FQT0V); `user-says` (foldable, fold, hinge) finds only the owner asking on 2026-11-19 "are we using samsung fold?" for iPhone Duo screenshots, never a statement that they own one; Slice 538 item 85 already calls tagging a physical foldable `[owner]` an update-docs error. No Firebase Test Lab or Samsung Remote Test Lab route exists in the repo (only analytics blocks that ignore Test Lab traffic). So this is an accepted gap, verified on the Fold8 inner AVD (`tools/emulator/fold-profiles.json`) and the flow-hook fold and unfold; nobody here can reach a real hinge. Same untagged gap sits in Slice 403's real-Fold swipe line (not this slice).

**Touches:** `src/Dino/DinoReader.App/{FirstBooksPage.cs,FirstBooksPage.Views.cs,ReadingPage.xaml.cs,SpreadPages.cs,ReadingSurface.cs,TextPages.cs,BackCoverPages.cs}`, `src/Dino/DinoReader.Core/FoldLayout.cs`, `tests/Dino/DinoReader.Tests/FoldBookTests.cs`

## Why
Slice 403 shipped the foldable layouts (#1430). Six small review follow-ups were left; each is still true on origin/main (read 2026-12-08).

## Work
- [x] 1. `FirstBooksPage.cs:192` calls `OnboardingLayout.Shape(width, height, DesktopTips.IsWindows, intro: false)` without `FoldState.Screen, FoldState.Gutter` and has no `FoldLayout.ContentLeftInset` padding; apply both (Slice 460 has merged).
- [x] 2. `ReadingPage.xaml.cs:1832` wander pill prints `_follower.ReadingPage + 1`, so the text-only open book's pages 3-4 show "Page 2"; show 2*spread+1 when `FoldLayout.ViewOf(_mode) == WordsAcross`.
- [x] 3. `SpreadPages.Compose` (line 47) paginates the same text twice at the same width; compose once and share the pages.
- [x] 4. `ReadingPage.ShowBackCoverText` (line 1261) fills text only when the arrangement changes; refresh it in `RenderChrome`/`RefreshOpenBook` while on the back cover.
- [x] 5. `ReadingSurface.cs:268` fold/unfold in text-only view re-anchors on `FirstSentenceOf(page)` (the spread's left page); anchor on the shown page.
- [x] 6. `ReadingPage.ApplyOpenBook` runs inside `OnSizeAllocated` and may reset columns and retrigger the surface size change; check on a Fold8 inner AVD for a layout cycle (continuous resize) and fix only if seen. Checked on the emulator at the Fold8 inner profile (wm 2250x1688/420): no resize or layout cycle in logcat, so no fix was needed.

## Verification
Unit tests for the page-number and anchor rules; the existing `dino-fold-open-book` flow still passes.

Suite (`s542-suite.md`): Dino 5808 passed, Shared 1813 passed, 0 failed. Device: PASS for `dino-fold-open-book` and `first-books-picker`; fold and unfold through the flow hook passed.

*Changed while building (from the fix passes):*
- The first-books relayout now comes from one `FoldState` read and also runs on `FoldState.Changed`, so the page padding, shape and cards no longer go stale on span or unspan.
- The wander pill clamps to the last spread.
- `ReadingSurface.Show` resets `_sentence`, so a fold right after opening a book does not anchor on the previous book's sentence.

## Review
Files (outside the repo, in `D:\ReadTheStupidText-worktrees\reviews\`): `s542-review-1.md` (high), `s542-review-2.md` (medium), suite `s542-suite.md`.

*From review:*
- review read: D:\ReadTheStupidText-worktrees\reviews\s542-review-1.md findings 5/5 "Fold anchor trusts _sentence, which Show() does not reset."
- review read: D:\ReadTheStupidText-worktrees\reviews\s542-review-2.md findings 6/6 "Padding follows FoldState.Screen each call but shape/cards recompute only on size change"
- Review 1 #1 and #3 applied (card width and gutter in `PlaceCards`; `_sentence` reset in `Show`); #5 applied (Touches line above).
- Review 2 #1, #2 and #4 applied (gutter check, relayout from one `FoldState` read and on `FoldState.Changed`, pill clamp).
- Skipped #2 (`reviews/s542-review-1.md`): "Wander pill always names the spread's first page." - this matches the wording of item 2 ("show 2*spread+1").
- Skipped #4 (`reviews/s542-review-1.md`): "Only the two pure FoldLayout helpers are tested." - reconstructed: nit, left as is; the pure page-number and anchor rules are covered.
- Skipped #3 (`reviews/s542-review-2.md`): "ShowPage anchors on spoken sentence's page even when child is browsing that spread" - intended: a fold keeps the page being read (item 5).
- Skipped #5 (`reviews/s542-review-2.md`): "AdoptLayout assumes both columns share text/font/inset; no assert or test." - nit, left as is.
- Skipped #6 (`reviews/s542-review-2.md`): "no tests for SpreadPages.ShownTextPageOf, ShowPage anchor, AdoptLayout" - nit, left as is.

## Not yet verified
- ~~[owner] A physical foldable: the real hinge was not reached~~ (moved 2026-12-10: no foldable owned, so not an owner step; accepted gap, see the note under `**Product:**`). The emulator Fold8 inner profile and the flow-hook fold and unfold passed.
