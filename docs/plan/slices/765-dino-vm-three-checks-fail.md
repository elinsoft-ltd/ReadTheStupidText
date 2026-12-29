### Slice 765 — Three Windows VM checks of the full Dino list fail

**Product:** Dino

*Planned (new 2026-12-28, found by the Slice 750 part L test run). No outside waits.*

**Untried:** that the playlist lock row can be found by UI Automation on Windows at all (read in code below, no probe run); the causes of all three failures.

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

#### Work

- [ ] 1. Probe: run the three checks on the Windows VM, and for failure 2 dump whether UI Automation lists `ReadingPlaylistLock` while the playlist reading page is open. Find each cause, app or check script, and write it here before changing anything. For failures 1 and 3, also run them with the check scripts from before Slice 750 part L.
- [ ] 2. Fix failure 2 where the cause is.
- [ ] 3. Fix failure 1 where the cause is. The mock's 270 dp rail stays; a check is not loosened to hide an app fault.
- [ ] 4. Confirm failure 3 goes away with item 2; if not, find and fix its own cause. A failed check must not leave the app in a state that fails the next one.
- [ ] 5. An app fix also gets a unit test that fails without it.
- [ ] 6. Close the open `dino-playlists` lines under Slices 650 and 598 in `docs/plan/unverified.md`.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: the full default Dino list (`tools/desktop-vm/Invoke-DesktopTest.ps1`) passes.
