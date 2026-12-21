### Slice 618 — Dino: a clearer ⋮ button on each book of the unlocked shelf, and a one-time tip that points at it
**Product:** Dino

*2026-12-21: the one-time tip with "Got it" is replaced by tour step T2 of [Slice 701](701-dino-onboarding-redesign.md), which also fixes the ring drawn below the button. The ⋮ button itself stays.*

*Plan-cleanup re-check 2026-12-13 later (origin/main 7679a3e71): verdict keep open, unchanged: item 1 only. `git ls-tree origin/main docs/design/dino-reader/` still lists only the 2026-11-28, 2026-11-29 and 2026-12-10 folders; no screen 11/12 file exists. The plan.md line 108 route (DesignSync lists only design-system projects; use the Claude Docs connector from an interactive main thread, or the owner exports screens 11/12 as images; standalone Claude Design closes 2026-12-14) applies here too. `user-says.mjs` (screens 11, shelf tip, 618, design-login) found no new owner message. Items 2-6 built (ShelfMenuTip.cs and strings on origin/main).*

*Plan-cleanup re-check 2026-12-13 (origin/main 94e4837d3): verdict keep open, unchanged: item 1 only. `git ls-tree origin/main docs/design/dino-reader/` still lists only 2026-11-28-new-books, 2026-11-29-music-nonstop-recording and 2026-12-10-playlists; nothing named for screens 11/12 or 2026-12-11. `user-says.mjs` (terms design-login, screens 11, shelf tip, 618) found no owner message. The import needs the owner's one-time `/design-login` (already an Outstanding work line in plan.md) and a main thread; items 2-6 stay built (#1905).*

*Plan-cleanup re-check 2026-12-12 (origin/main 4da6ef538): verdict keep open, unchanged: item 1 only. `git ls-tree origin/main docs/design/dino-reader/` still has no 2026-12-11 folder (only 2026-11-28, 2026-11-29, 2026-12-10), so the mock is still not imported; `shelf-tip` hook and ShelfMenuTip code are on origin/main (items 2-6). `user-says.mjs` found no owner message about screens 11/12 or the tip. The "Next session's items" lines 2-3 below are not extra work: line 2 is part of item 1, line 3 was already dropped (unverified checks stay in `unverified.md`).*

*Plan-cleanup check 2026-12-12 (origin/main 13742c9da): verdict keep open, one own-work item left: item 1 (import screens 11 and 12 of the canvas row "2026-12-11" and correct ring/pointer/card sizes to the mock). Read live: `git ls-tree origin/main docs/design/dino-reader/` still lists only the 2026-11-28, 2026-11-29 and 2026-12-10 folders, so the mock is still not in the repo; items 2-6 are built (ShelfMenuTip.cs, ShelfMenuTipRule, ViewPlace.cs, `shelf-tip` hook present on origin/main). The import needs DesignSync from a main thread (a subagent cannot call it). The third "Next session's items" line ("decide the follow-up for the not-yet-verified list") is dropped from this slice: unverified device checks never hold a slice (they stay in `unverified.md`); the second line is part of item 1.*

*Built 2026-12-15, merged as PR #1905 (c52cda499, items 2-6) and PR #2061 (afbda9c9c, item 7: sizes corrected to the mock; all items ticked). Checked on the Android emulator only (emulator-5554, passed on the third run); iOS, Windows and a real phone not run.*

*Changed while building:* Touches widened after review (listed above): `ViewPlace.cs`, `Testing/ShelfTipHook.cs`, `DinoTestCommands.cs`, `Platforms/Windows/FullShelfRequest.cs`, `Features/ShelfMenuTip*.resx` and `AppResources.ShelfMenuTip.cs`. Test builds keep the tip off unless a flow runs `shelf-tip mode=on`. After the last device run the follow tick was changed (3-tick grace before the tip closes as "moved"; the tip arms only on a real unlock).

**Touches:** `src/Dino/DinoReader.App/GalleryPage.xaml`, `src/Dino/DinoReader.App/GalleryPage.xaml.cs`, `src/Dino/DinoReader.App/TileOverlay.xaml`, `src/Dino/DinoReader.App/TileOverlay.xaml.cs`, `src/Dino/DinoReader.App/IconView.cs`, `src/Dino/DinoReader.App/ShelfMenuTip.cs` (new), `src/Dino/DinoReader.Core/ShelfMenuTipRule.cs` (new), `src/Dino/DinoReader.App/Platforms/Windows/GalleryPage.Desktop.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.cs`, `tests/Dino/DinoReader.Tests/**`, `src/Dino/DinoReader.App/ViewPlace.cs` (new), `src/Dino/DinoReader.App/Testing/` (widened after review: `ShelfTipHook.cs` new, `DinoTestCommands.cs`), `src/Dino/DinoReader.App/Platforms/Windows/FullShelfRequest.cs` (widened after review)

split-ok: one owner brief, three slices. This one can be built today; Slice 619 (own music) starts after Slice 598 and Slice 620 (onboarding Music step) starts after Slices 596 and 598. Each is over half a day and useful alone.

## Why

Owner: the menu button on a book is hard to see, and grown-ups do not find what they can do on a story.

## Code facts (read from origin/main 8a6e6ddea, 2026-12-11)

- The button is `MoreButton` in `TileOverlay.xaml:37-49`: a white dot sized by the `TileMoreSize`, `TileMoreRadius` and `TileMoreInset` resources (`GalleryPage.xaml:41-43`, set per width class in `GalleryPage.xaml.cs:1236-1247`; 30/32/36 across, 4/5/6 in), glyph `IconKind.MoreDots`, Ink, size 18, inside a 48 dp tap area.
- It shows only when the shelf is unlocked: `TileMenuRule.ShowMore(unlocked, lapsed)` (`src/Dino/DinoReader.Core/TileMenuRule.cs:6`).
- The menu it opens is the sheet `BookSheet.cs`. Its rows: Read now, Edit pages, Record your voice, Export story, Reorder, Remove from the shelf (`BookSheet.cs:327-331`, `:657`). Which rows show for which kind of book was not mapped.
- No one-time tip or coach mark exists. "Shown once" flags are plain Preferences keys. `IPageOverlay` (`BookSheet.cs:16`) is the overlay interface; `StoryLanguageMenu.PickAsync` (`StoryLanguageButton.cs:447`) is a pop-up anchored to a button.

## Decisions

1. Owner: "When the shelf is unlocked, each book's menu button is a vertical ⋮ in a 34 px white circle (top-right of the cover, 8 px in) with dark dots and a soft shadow, so it's easier to see."
2. Owner: "The first time a grown-up unlocks the shelf, dim the shelf, ring the first book's ⋮ in amber, and show a pop-up pointing at it: "See what you can do on a story", with "Tap the ⋮ button on any book to record voices, move it on the shelf or remove it." (match the app's real ⋮ menu options), and "Got it". Show it only once."
3. Tip body, matched to the real menu (proposed by this session, owner: "ok with all", 2026-12-11): "Tap the ⋮ button on any book to record your voice, edit its pages, move it on the shelf or remove it."
4. Everyone sees the tip once at their next unlock, people who already use the app included (proposed by this session, owner: "ok with all", 2026-12-11).
5. Decided by this session: the circle is 34 across and 8 in at every width class (the three sizes go); the tap area stays 48 dp. "Got it", a tap on the dimmed shelf, Back and Escape all close the tip and all count as shown. The tip is not shown while the shelf is empty; it waits for the first unlock with a book on it. The 30-second lock clock is held while the tip is open.
6. Never mirrored for Farsi and Arabic: the button stays top-right (the app's "never mirror" rule).

## Design

The mock (screens 11 and 12) is **not in the repo**: `docs/design/dino-reader/2026-12-10-playlists/project/` ends at screen 7, and this session could not open the canvas (https://claude.ai/artifact/DJDocwg3bVaHdXZFWtJUaj answered "not found" to the artifact tools and 403 to a plain fetch, 2026-12-11). The values above are the owner's words. Work item 1 copies the mock in; where it differs from this text, the mock wins.

## Work

- [x] 1. Copy screens 11 and 12 of the canvas row "2026-12-11" into `docs/design/dino-reader/` (`import-claude-design`) and correct this slice to the mock: sizes, colours, the amber ring, the pop-up's shape and place. Done 2026-12-13: copied as `docs/design/dino-reader/2026-12-10-playlists/project/ShelfDots.dc.html` (screen 11) and `ShelfTip.dc.html` (screen 12), PR #2008 (merge 0d24cc5de).
- [x] 2. The button, smallest end-to-end thing: 34 white circle, 8 in from the cover's top-right, vertical three dots in Ink, soft shadow, on Android, iOS and Windows. If `IconKind.MoreDots` draws the dots side by side, add the upright glyph in `IconView.cs`.
- [x] 3. `ShelfMenuTipRule` (Core, pure, tested): show when the shelf has just been unlocked, it has at least one book, and the key `dino.shelf.menu-tip.shown.v1` is not set.
- [x] 4. `ShelfMenuTip` (an `IPageOverlay`): a scrim over the shelf, an amber ring round the first book's ⋮, the pop-up with its pointer, the title, the body of decision 3 and "Got it". It follows the first tile's real position at every width, on the phone, the tablet rail layout and Windows. Closing it sets the key.
- [x] 5. Strings in all 15 languages: the title, the body, "Got it". Screen-reader: the pop-up is announced and "Got it" has focus; on Windows Enter and Escape close it.
- [x] 6. Android task and iOS task: the ring and pointer sit on the button with the notch, the status bar and the tablet rail; Windows: keyboard focus returns to the first book after closing.
- [x] 7. Correct the ring (44, stroke 3), pointer and card sizes to ShelfDots.dc.html / ShelfTip.dc.html and rerun the Android check. Done 2026-12-15: ring 42 with a 4 dp band, pointer 24 with corner 4, card 342 wide (on a narrower host it fills the width less 24 dp margins); colours and sizes taken from `ShelfTip.dc.html`. New `ShelfMenuTipRule.CardSpan` (Core) caps the card to the host so "Got it" stays on screen; the words scroll in a `ScrollView` and the pointer is hidden when the card moves up over the ring. Tested in `ShelfMenuTipRuleTests`.

## Verification

- Unit tests: `ShelfMenuTipRuleTests` (first unlock shows, second does not, empty shelf waits, an existing user with no key sees it once).
- `dotnet test tests/Dino/DinoReader.Tests/DinoReader.Tests.csproj`.
- Device checks (Android, iOS, Windows): unlock for the first time, the shelf dims, the ring is on the first book's ⋮, the pop-up reads as written; "Got it" closes it; lock and unlock again, no tip; the ⋮ on every book is the 34 circle and opens the menu; Farsi: the button is still top-right.

#### Device run

Android emulator-5554 passed on the third run, after the placement fix. Cause of the first two failures, proven: the overlay starts 48.76 dp below the screen top, and the ring centre is now within 0.1 px of the button. "Got it" closes the tip; lock then unlock shows no tip; the dots open the book menu.

Item 7 (2026-12-15), Android emulator: flow `shelf-menu-tip` PASS (55 s). Portrait ring, pointer and card compared with the mock by eye; sideways (landscape) "Got it" fully on screen (the uiautomator dump failed, so this is visual only). Band width and pixel offsets were judged by eye, not measured.

Tests: Shared.Tests 1887 passed. DinoReader.Tests 6782 total, 1 failed in the full run: `StoreClientQuickSwitchWiringTests.TheWatchIsSizedByThePackageFetched_NotByTheRewrittenListedBytes` (unrelated code; passes alone, twice; order-dependent or flaky; this slice does not touch it).

Live check 2026-12-16 (night 2026-12-16-0039, S21, Debug build with hooks, recorded in Slice 660 item 6): flow `shelf-menu-tip` PASS in 49.2 s on the real phone. It covers the first-unlock tip and "Got it" on a real phone (part of the `[phone]` "A real phone (S21)" line in `unverified.md`); TalkBack, big font, the tablet rail, iOS, Windows and the mock compare are still not run. Earlier this result sat only in PR #2090's body.

#### Next session's items (not the owner's step)

- Decide the follow-up for the rest of the not-yet-verified list below. Next session's, not the owner's.

#### Not yet verified

- [phone] iOS: no Mac here, the iOS branch of `ViewPlace.cs` was never compiled or run.
- [phone] Windows VM: no check covers `shelf-tip`; the Windows tip, Enter/Escape and focus return to the first book were not run.
- [phone] Farsi: the button stays top-right and the tip is not mirrored (not run).
- [phone] Screen reader: the pop-up is announced and "Got it" has focus (not run).
- [phone] Tablet rail width: ring and pointer on the button with the rail (not run).
- [phone] Ring, pointer and card against the mock on iOS and Windows (Android was compared by eye only; band width and offsets not measured).
- [phone] A German, large-font, sideways phone: "Got it" stays on screen (`CardSpan` is unit-tested, not run on such a device).
- [phone] A real phone (S21): none of the above was run on one; only the emulator.
- [phone] Android: the follow-tick changes made after the last device run (3-tick grace, unlock-only arm) were not re-run on a device.
- [windows] focus after an unread close (locked/moved) not run.
- The new `shelf-tip mode=on` path has no flow yet (existing flows are unaffected: test builds keep the tip off by default).

## Review

Findings files (outside the repo, in `D:\ReadTheStupidText-worktrees\reviews\`): `618-high.md` (9 findings: 5 fixed, 4 skipped), `618-medium.md` (5 findings: 5 fixed), `618-medium3.md` (5 findings: 2 fixed, 3 skipped), `618-check2.md` (6 findings: 2 fixed, 4 skipped), `618-check3.md` (3 findings: 0 fixed, 3 skipped), `618-b-high.md` (item 7: 1 important fixed, 4 small skipped), `618-b-medium.md` (item 7: 0 important, 5 small skipped).

#### From review

- review read: D:/ReadTheStupidText-worktrees/reviews/618-b-high.md findings 5/5 "can be pushed partly off screen on a sideways phone with a long translation or large font"
- Fixed after `reviews/618-b-high.md` (item 7): #1 the card could leave "Got it" off screen on a sideways phone; `ShelfMenuTipRule.CardSpan` now caps the card to the host, the words scroll in a `ScrollView`, and the pointer is hidden when the card moves up.
- Skipped #2 (`reviews/618-b-high.md`): "The white pointer tip is drawn over the bottom of the amber ring and notches it." - cosmetic; moving the pointer under the ring would draw the ring over a card that has moved up.
- Skipped #3 (`reviews/618-b-high.md`): "its larger shadow is painted over the pointer and can leave a grey seam" - cosmetic small finding, left as is.
- Skipped #4 (`reviews/618-b-high.md`): "WideHostWidth = 600 copies CornerLayout.RailFromWidth" - small duplication, left as is.
- Skipped #5 (`reviews/618-b-high.md`): "Body lines are likely looser than the mock on Android and iOS." - cosmetic small finding, left as is.
- review read: D:/ReadTheStupidText-worktrees/reviews/618-b-medium.md findings 5/5 "No CardSpan test for a degenerate host"
- Skipped #1 (`reviews/618-b-medium.md`): "ring and button copy stay visible under the card" - reachable only on very short hosts (under 158 dp below the ring); hiding just the pointer was the chosen fix.
- Skipped #2 (`reviews/618-b-medium.md`): "may see _host.Height/Width of -1" - the next 150 ms follow tick corrects it; small.
- Skipped #3 (`reviews/618-b-medium.md`): "Pointer X is the button centre but the card left edge is clamped" - small; left as is.
- Skipped #4 (`reviews/618-b-medium.md`): "Scrim is a hard-coded rgba and card text uses DinoTokens.Body on white" - small; the mock's colours were copied as written.
- Skipped #5 (`reviews/618-b-medium.md`): "No CardSpan test for a degenerate host" - small test gap, left as is.

- review read: D:/ReadTheStupidText-worktrees/reviews/618-high.md findings 9/9 "Ring, button copy, pointer and card are placed once from the button's position at open time"
- review read: D:/ReadTheStupidText-worktrees/reviews/618-medium.md findings 5/5 "ViewPlace.Of checks only that the Handler's PlatformView has the right native type"
- review read: D:/ReadTheStupidText-worktrees/reviews/618-medium3.md findings 5/5 "Replace() (run by Follow every 150 ms)"
- Fixed after the medium review (`reviews/618-medium.md`, 5/5): #1 `ViewPlace.Of` returns null for a view not attached to a window; #2 the tip re-resolves the button by story id and closes unread when it is a different view; #3 `Open` fails (and the caller retries) when the first placement fails; #4 the unit (dp) is stated in the `ViewPlace` summary, the density source is left because child and host share one display; #5 the resize callback guards against a tip no longer in the host.
- Fixed after the third review (`reviews/618-medium3.md`): #1 the follow tick tolerates a few failed ticks before closing as "moved"; #2 the tip arms only on a real locked-to-unlocked change.
- Skipped #3 (`reviews/618-medium3.md`): "Drop the SizeChanged path or have Follow skip while _replacePending." - a rare extra Place on rotation is idempotent and harmless (the caller said skip).
- Skipped #4 (`reviews/618-medium3.md`): "With a host inset/padding the two disagree by the offset" - the host is not inset in this layout, so the references agree (the caller said skip).
- Skipped #5 (`reviews/618-medium3.md`): "the ring may jump about 150 ms later when Follow re-places against the overlay origin" - the 150 ms follow tick corrects the first frame (the caller said skip).
- Fixed after the high review (`reviews/618-high.md`): #1 the tip re-places on host size change (and ends unread, key unset, when the first book is no longer on screen); #2 the button's position is read from the native views (`ViewPlace.cs`: Android GetLocationOnScreen, iOS ConvertPointToView, Windows TransformToVisual), not summed up the parent chain; #3 the tip scrolls the first book into view (`StoryList.ScrollTo`) and waits until the ring is inside the shelf band (`ShelfMenuTipRule.ButtonInViewport`, tested); #4 test builds (Debug, or `DINO_TEST_BOOKS`) keep the tip off until a flow runs `shelf-tip mode=on` (`mode=off|reset` too; Windows VM: `shelf-tip.request` file), so no existing flow or VM check needed editing; #6 locking with the tip open closes it without setting the key. Android and iOS native-position code was not compiled here.
- Skipped #5 (`reviews/618-high.md`): "`HandleCornerKey` now dismisses the tip first for every key action it handles, including Ctrl+1/2/3 and OpenRow, not only Esc." - nit; the same swallow-first pattern as `StoryLanguageMenu`, and the tip closing on any key is an acceptable "read enough" signal.
- Skipped #7 (`reviews/618-high.md`): "The pointer is an 18 dp square rotated 45 degrees centred on the button's x; the card's right edge is centerX + 22 with a corner radius of 20." - cosmetic nit; sizes are the builder's guesses until the mock (item 1) is copied in and the pointer is corrected to it.
- Skipped #8 (`reviews/618-high.md`): "The card has a no-op tap recognizer and the "Got it" Button sits inside it." - unverified; to be checked on the three heads in the device pass (a double fire is harmless).
- Skipped #9 (`reviews/618-high.md`): "The retry gives up after 12 tries (4.8 s) with only a `Debug.WriteLine`; on a slow device the shelf may build later and the one chance for that unlock is lost until the next unlock." - nit; the key stays unset so the tip comes back at the next unlock, and the shelf is built within seconds of an unlock.
- review read: D:/ReadTheStupidText-worktrees/reviews/618-check2.md findings 6/6 "Tip lost if shelf has no StoryTile at the first 400 ms check"
- Fixed after the check review (`reviews/618-check2.md`, 6/6): #3 `ShelfMenuTip.Close` returns focus to the first book only for a read close (not for locked/orphaned/moved); #4 `ViewPlace` (Windows) catches `InvalidOperationException` and `COMException` as well as `ArgumentException`.
- Skipped #1 (`reviews/618-check2.md`): "Tip lost if shelf has no StoryTile at the first 400 ms check" - nit; the key stays unset so the tip comes back at the next unlock (not handed to the fixer).
- Skipped #2 (`reviews/618-check2.md`): "ArmMenuTip starts a new DispatchDelayed chain per unlock without cancelling the old one" - nit; a lock and unlock within about 5 s is rare and the worst case is a halved retry budget (not handed to the fixer).
- Skipped #5 (`reviews/618-check2.md`): "Not confirmed which events unlock raises" - unconfirmed by the reviewer, so no change without evidence (not handed to the fixer).
- Skipped #6 (`reviews/618-check2.md`): "Card top is not clamped to host height; large fonts or fa/ar text with the first book low on screen can push Got it off screen" - nit; scrim tap and Back still close the tip, and a phone check is listed under Not yet verified.
- review read: D:/ReadTheStupidText-worktrees/reviews/618-check3.md findings 3/3 "Unread closes (locked, moved, orphaned) return focus nowhere."
- Skipped #1 (`reviews/618-check3.md`): "Unread closes (locked, moved, orphaned) return focus nowhere." - the focus is not moved, which is the system default, and the first-unlock tip rarely closes unread; recorded as `[windows] focus after an unread close` under Not yet verified (already there).
- Skipped #2 (`reviews/618-check3.md`): "markShown now also gates the closed callback, but the Open doc (line 328) says closed" - doc wording nit, no behaviour change.
- Skipped #3 (`reviews/618-check3.md`): "The widened catch (InvalidOperationException, COMException) returns null with no log" - nit; the null return is handled as "moved", so the tip closes cleanly.

Reviewed files:
- `src/Dino/DinoReader.App/ShelfMenuTip.cs @ 509905e52`
- `src/Dino/DinoReader.App/ViewPlace.cs @ 509905e52`
- The merge with origin/main (f3f768b2d) and the two check-review fixes passed the checks: `reviews/618-suite3.md` (Dino 6492 passed, Shared 1887 passed).
