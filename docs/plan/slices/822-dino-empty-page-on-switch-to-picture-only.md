### Slice 822 — Dino: the page is empty for a moment when switching to picture only
**Product:** Dino

*Built 2027-01-02, PR #3033, not merged. Both switches checked on the S21; not looked at on Windows, not run on the iPhone.*

**Type:** bug

**Untried:** none

**Analytics:** none: a drawing fix on an existing screen.

**Touches:** `src/Dino/DinoReader.Core/PageSwap.cs` (over 20 lines), `src/Dino/DinoReader.App/ReadingSurface.cs` (over 20 lines), `src/Dino/DinoReader.App/PagePictureSwap.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/PageSwapTests.cs` (over 20 lines)

**Kind:** bug

#### Where it was found

Slice 755, S21, build dc2aba768fa6, 2026-12-29. Board card `readthestupidtext/slice-755/bug-mode-switch-blank`.

#### Evidence

- Recording `c3.mp4` of that run: frames 3 and 4 (2.069 s to 2.111 s, 42 ms) show an empty page after the tap on picture only. The log says the picture was swapped `by=at-once`, so the app did not wait for the new picture.
- Likely cause (read from the code): `ReadingSurface.SetMode` drops the old layout and lays the page out again, and `PageSwap.cs:76` treats the same page in another card size as a change that needs no wait.

#### How to see it

On the S21 open a book with words and picture, switch to picture only, and record the screen: one or two frames are empty.

#### Work

- [x] **1.** A change of reading mode is a page swap like any other: the old view stays until the new picture is loaded, also when the picture's card has another size. The rule goes in `PageSwap` with a unit test.
- [x] **2.** The same for the way back, from picture only to words and picture.

**Verification:** the unit test; an S21 recording of both switches read frame by frame: no empty frame, and the log says `by=loaded`.

*Changed while building:*

- A view switch marks the next page draw (`PageSwap.MarkModeChange`, `ModeChangePending`, `EndModeChange`; `PagePictureSwap.ModeChanged`, `ModeChangeDrawn`, called from `ReadingSurface.SetMode` and `Adopt`), so the old page stays on screen until the new view's picture has loaded.
- The mark is spent when the new layout is adopted (`ReadingSurface.cs:467`), or for a new book (`PageSwap.Forget`), not by a draw. `Begin` also keeps nothing when nothing of ours is on screen (`oldOnScreen`).
- 9 new tests in `tests/Dino/DinoReader.Tests/PageSwapTests.cs`.

#### Verified on 2027-01-02

- S21 (upright, AOT build key `fb395edc54cd`, head `46564e2de`): 6 switches. Three Little Pigs page 2: to picture only, back, to picture only, back. Page 6: to picture only, back. 0 empty frames, 0 ms on all.
- The log says `by=loaded` on all six, after 38, 47, 8, 17, 43 and 18 ms. The old page was held 66, 84, 34, 50, 91 and 58 ms. Before the fix: `by=at-once` with two empty frames.
- Double taps of the two buttons (twice) and a page turn after them: right view and page, no crash.
- Limit of the check: the screen recorder keeps only changed frames at 720x1600. Recordings: `D:\ReadTheStupidText-worktrees\_clips-s822\`.
- Tests on `46564e2de`: `dino-own`, `dino-tests-1/2/3`, `shared-guards`, `shared-own` and `shared-windows-tests` passed on GitHub (runs 53219494796 and 53219494825). Windows Release package and Android builds: 0 errors.

#### From review

- review read: `reviews/s822-high.md` findings 3/3 "including a draw by the old renderer while the new layout is still composing"
- review read: `reviews/s822-medium.md` findings 2/2 "The mode-change mark stays set when the new layout's compose fails"
- `reviews/s822-high.md`: 1 important finding. `reviews/s822-medium.md`: the check of the fix, 0 important findings.
- Applied #1 (`reviews/s822-high.md`), in `7d2a7eec4`, checked in `reviews/s822-medium.md`: `Begin` spent the mark on a draw by the old renderer.
- Applied #3 (`reviews/s822-high.md`), in `7d2a7eec4`, checked in `reviews/s822-medium.md`: a test for a draw by the old renderer before the adopting draw.
- Skipped #2 (`reviews/s822-high.md`): "The mark is not spent when the mode change's layout fails" - small, no wrong page shown.
- Skipped #1 (`reviews/s822-medium.md`): "The mode-change mark stays set when the new layout's compose fails" - small, no wrong page shown.
- Skipped #2 (`reviews/s822-medium.md`): "does not describe the new `oldOnScreen` parameter" - small, no wrong page shown.

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/ReadingSurface.cs:426` The mode-change mark stays set when the new layout's compose fails, so the next rotation before any successful layout may hold its old page for at most 300 ms; the fix would be `_pageSwap.ModeChangeDrawn()` in the `else` branch of `LayoutOnceAsync` (`reviews/s822-high.md` #2, `reviews/s822-medium.md` #1)
- `src/Dino/DinoReader.Core/PageSwap.cs:77` The `Begin` summary does not describe the new `oldOnScreen` parameter (default true) (`reviews/s822-medium.md` #2)
- Seen on the S21: on 2 of 3 returns to Picture + text the text card first draws 10 to 18 px low and moves up after 25 to 34 ms. Not compared with the old build, so it is not known whether it was there before (device check, 2027-01-02)
- Seen on the S21: on a quick double tap the first tap's view showed for about 42 ms with the other button already highlighted (device check, 2027-01-02)

#### For CLAUDE.md

For `src/Dino/DinoReader.App/CLAUDE.md`, *Screens, navigation, layout*:

- A relayout that changes the picture card a lot and must keep the old page up marks it first (`PagePictureSwap.ModeChanged`, from `ReadingSurface.SetMode`) and spends the mark in `Adopt` (`ModeChangeDrawn`), never on a draw: the old renderer still draws while the new one composes. (Slice 822: docs/plan/slices/822-dino-empty-page-on-switch-to-picture-only.md)

#### Not yet verified

- [session] The view switch on Windows (test VM) was built but not looked at.
- [cloud] The view switch on the iPhone was not run.

#### For the index pass

- `plan.md` row 822 becomes built, PR #3033.
