### Slice 765 — Three Windows VM checks of the full Dino list fail

**Product:** Dino

*Built 2026-12-29 (PR #2737); all 15 checks of the full Dino list passed on the Windows VM, across two sessions.*

**Untried:** an Invoke press on the hidden Back of the locked page (`ReadingBack` has no Invoke pattern); the clean-up after a failed `dino-playlists` (it passed in both VM runs).

**Analytics:** none: check scripts, or an existing screen made to work as designed; nothing new to see or tap.

**Touches:** `tools/desktop-vm/checks/dino-desktop-polish.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-playlists.ps1` (under 20 lines), `tools/desktop-vm/checks/dino-lock-touch.ps1` (under 20 lines), `src/Dino/DinoReader.App/Reading/PlaylistScreen.cs` (under 20 lines, only if the fault is in the app), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines, only if the fault is in the app)

#### What was seen

2026-12-28, the full default Dino list on the Windows VM, run from the branch of Slice 750 part L (PR #2711). Evidence: `D:\ReadTheStupidText-worktrees\reviews\s750l-device\run10\` (`vm.log`, `results.txt`, `crash-evidence-*`). The playlists evidence has no Application-log error naming the app.

1. `dino-desktop-polish`: "the first book starts 262 dp from the window's left edge, the mock's 270 dp rail plus 32 dp puts it at 302 or more" (`Test-RailWidth`, mock from Slice 420; Slice 420 measured 322 dp). The columns, hover and Tab-and-Enter stages passed first.
2. `dino-playlists`: "the reading page did not open in playlist mode (no lock row) (waited 60 s)" (`dino-playlists.ps1:62`, id `ReadingPlaylistLock`). The UI dump of the same moment shows "Locked. Tap to unlock.", "Back to playlists", "All books on the shelf · story 1 of 2" and "This part has no sound", so a playlist reading page was open.
3. `dino-lock-touch`: "the lock is not on the shelf (waited 15 s)". The app was still on a playlist reading page ("story 2 of 2"). Inferred: only a leftover of failure 2.

Not checked: whether failures 1 and 3 happened before Slice 750 part L. That part changed no app code, but it did change `dino-keyboard.ps1` and `_lib.ps1`. Failure 2 also showed in the Slice 650 run (2026-12-15); `docs/plan/unverified.md` has open lines for it under Slices 650 and 598.

#### Read in code (not proven)

- `PlaylistScreen.BuildPlaylistLock` sets `ReadingPlaylistLock` on a `HorizontalStackLayout`. A MAUI layout may not appear in Windows UI Automation, which would make failure 2 a fault of the check, not of the app.
- While locked, Back and the playback buttons are hidden by opacity and input transparency, so the dump still lists them. `Test-ReadingLock` presses Back through UI Automation, which may not respect that; check this once the check gets that far.

#### Causes found (probe on the Windows VM, 2026-12-29)

Evidence: `D:\ReadTheStupidText-worktrees\reviews\s765-device\probe1\messages.txt`.

- **Failure 1: a fault of the check.** `Test-RailWidth` (`dino-desktop-polish.ps1`) runs after the gate, so it measures the unlocked grown-ups' corner, whose rail is 210 dp by design (`CornerLayout.WindowsCornerRail`, Slice 648 F1, boards newer than WL1/WL2). Measured in the corner: first tile 254 dp from the client edge (262 from the window's left edge, the check's number), rail rows 158 wide. On the locked kids' shelf: first tile 311 dp from the client edge, rail rows 194 wide, so the 270 dp rail is still there where the mock wants it. The script from before Slice 750 part L fails with the same 262 against 302, so part L did not cause it.
- **Failure 2: a fault of the check, twice.**
  - UI Automation never lists the id `ReadingPlaylistLock`, unlocked or locked (the whole raw tree, 55 nodes, was walked): it sits on a MAUI layout. What is listed is a Text named "Unlocked. Tap to lock." or "Locked. Tap to unlock.".
  - `Get-VisibleNames` returns "Type:Name" strings, so `-contains 'Locked'` can never match.
  - The app behaves: on the locked page two mouse clicks on the hidden Back did not leave the page, and a click on the lock opened the gate ring.
  - Limit: `ReadingBack` has no Invoke pattern (only ScrollItem), so no Invoke press was tested.
  - Small finding, not fixed here: the hidden Back stays listed to assistive technology while locked.
- **Failure 3: caused by failure 2's check.** The `dino-lock-touch` from before Slice 750 part L passes when no playlist check ran before it. `dino-playlists` ends on the locked playlist page (on a pass too) and nothing cleans up.

#### Fix plan (from the causes)

All in `tools/desktop-vm/checks`, no app change, so work item 5 (a unit test for an app fix) does not apply.

- `dino-desktop-polish.ps1`: measure the rail twice, each against its own mock: 270 dp on the locked kids' shelf (before the gate) and 210 dp on the unlocked corner, each with a lower and an upper bound so that a rail of the wrong width fails either way. The measured UI Automation rows (194 and 158 wide) are narrower than the layout's rows (the script's comment expects 222 on the shelf), so take the lower bounds from measured values.
- `dino-playlists.ps1`: find the lock by its two accessible names (the existing `$script:LockedLockName` and `$script:UnlockedLockName` in `_lib.ps1`) and assert the locked state by the locked name. Keep the check that Back does not leave the locked page, proving "still on the page" by `ReadingPlaylistLine`. Then a clean-up that always runs, on pass and on failure: through the gate, Back to the shelf, shelf locked. A clean-up failure is reported without hiding the check's own failure.
- `dino-lock-touch.ps1`: only if needed after that.

#### Work

- [x] 1. Probe: run the three checks on the Windows VM, and for failure 2 dump whether UI Automation lists `ReadingPlaylistLock` while the playlist reading page is open. Find each cause, app or check script, and write it here before changing anything. For failures 1 and 3, also run them with the check scripts from before Slice 750 part L.
- [x] 2. Fix failure 2 where the cause is. (Proven on the VM, 2026-12-29: `dino-playlists.ps1` finds the lock by its two accessible names, asserts the locked state by the locked name and proves Back by `ReadingPlaylistLine`.)
- [x] 3. Fix failure 1 where the cause is. (Proven on the VM, 2026-12-29: `dino-desktop-polish.ps1` measures the rail twice, 270 dp on the locked shelf before the gate and 210 dp on the unlocked corner after it, each with lower and upper bounds.) The mock's 270 dp rail stays; a check is not loosened to hide an app fault.
- [x] 4. (Proven on the VM, 2026-12-29: `Restore-KidsShelf` in `dino-playlists.ps1` leaves the kids' shelf locked, and `dino-lock-touch`, unchanged, passed right after `dino-playlists`.) Confirm failure 3 goes away with item 2; if not, find and fix its own cause. A failed check must not leave the app in a state that fails the next one.
- [x] 5. An app fix also gets a unit test that fails without it. (Does not apply: no app change.)
- [x] 6. Close the open `dino-playlists` lines under Slices 650 and 598 in `docs/plan/unverified.md`. (Both removed, 2026-12-29.)
  - Slice 650's line said the VM checks `dino-keyboard` and `dino-playlists` failed in its run. Both pass now.
  - Slice 598's line said `dino-playlists.ps1` was written but not run. It has now run and passed on the VM.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: the full default Dino list (`tools/desktop-vm/Invoke-DesktopTest.ps1`) passes.

Results, 2026-12-29, head `e764e1151`, package `dino-windows-605cf5da90f8` (no build, because `src` is unchanged):

- All 15 checks passed on this head, across two sessions, not as one uninterrupted run. The list no longer fits the 10-minute limit on a device run.
- Run 2, the full default list, was cut by the 525 s cap: 13 of 15 checks passed, none failed. `dino-lock-touch` was cut mid-run and `dino-icon-capture` was not reached. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s765-device/run2/`.
- Run 3, one session with `dino-onboarding-keys`, `dino-onboarding`, `dino-launch`, `dino-playlists`, `dino-lock-touch`, `dino-icon-capture` in that order: 6 of 6 passed, harness exit 0, 282 s. `dino-lock-touch` passed right after `dino-playlists`. Evidence: `D:/ReadTheStupidText-worktrees/reviews/s765-device/run3/`.
- `dino-icon-capture` only takes pictures. They were not copied out and nobody looked at them (this slice does not touch that check).
- Measured rail: 270 dp on the locked shelf (rows 194 dp wide, ending at 236 dp, first book at 311 dp); 210 dp on the unlocked corner (158, 184 and 254 dp).
- `test-map`: no local group left to run. Its three self-test groups passed on GitHub (run 52460961997).
- `test-refresh-disk.ps1`, `test-recording-lock.ps1` and `test-build-key.ps1`, which failed on Linux in the cloud batch, pass on Windows in both pwsh 7 and Windows PowerShell 5.1.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/765-medium.md`: 1 important finding, fixed in `e84e47b92`.
- `D:/ReadTheStupidText-worktrees/reviews/765-medium-2.md`: check pass, 0 important.

*From review:*

- review read: `reviews/765-medium.md` findings 3/3 "Restore-KidsShelf does not close an open gate card"
- review read: `reviews/765-medium-2.md` findings 3/3 "Find-ReadingLock walks the whole tree with TrueCondition"
- Applied #1 (the shelf's own lock has the same two names as the reading page's lock): fixed in `e84e47b92`, confirmed by the check pass (`reviews/765-medium-2.md`).
- Applied #3 of the first pass (the Back wait accepts the locked shelf): fixed in `e84e47b92`, confirmed by the check pass (`reviews/765-medium-2.md`).
- The other findings are small and are listed below.

#### Small review findings (not fixed)

- `tools/desktop-vm/checks/dino-playlists.ps1:93` `Restore-KidsShelf` does not close an open gate card; the worst failure path may also run past the check's 240 s limit (`reviews/765-medium.md` #2)
- `tools/desktop-vm/checks/dino-playlists.ps1:72` `Find-ReadingLock` walks the whole UI tree on every poll; a property condition would be faster, nothing breaks (`reviews/765-medium-2.md` #1)
- `tools/desktop-vm/checks/dino-playlists.ps1:98` the clean-up does not see the reading page when `ReadingPlaylistLine` is missing, so it skips Back; the check's own failure is still reported (`reviews/765-medium-2.md` #2)
- `tools/desktop-vm/checks/dino-playlists.ps1:108` a 30 s auto-lock during the clean-up's gate steps can make the Back wait throw, which adds only a clean-up note (`reviews/765-medium-2.md` #3)

#### For CLAUDE.md

For `tools/desktop-vm/CLAUDE.md`:

- Windows UI Automation does not list an AutomationId set on a MAUI layout: find such an element by its accessible name. A check that ends on a locked page cleans up after a pass and after a failure, so the next check starts from the locked kids' shelf. (Slice 765: docs/plan/slices/765-dino-vm-three-checks-fail.md)

#### Not yet verified

- [session] An Invoke press on the hidden Back of the locked playlist page: `ReadingBack` has no Invoke pattern, so none was tried.
- [session] The clean-up after a failed `dino-playlists`: the check passed in both VM runs, so that path did not run.
