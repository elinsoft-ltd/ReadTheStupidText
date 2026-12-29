### Slice 763 — Dino on Windows: the lock is missing from the shelf after a restart

**Product:** Dino

*In progress (claimed).*

**Untried:** that a Debug build, killed and started again on the Windows VM the same way, loses the lock row too and writes the test-hook line `[Redesign] pass=failed` naming the exception (the fault was seen only on a Release package).

**Analytics:** none: the existing lock row comes back, nothing new to see or tap; a failed layout pass is already reported as `ui:layout_failed`.

**Touches:** `tests/Dino/DinoReader.Tests/CornerRailRebuildTests.cs` (new) (over 20 lines), `tools/desktop-vm/checks/dino-keyboard.ps1` (over 20 lines), `.claude/test-map.json` (under 20 lines)

#### What was seen (device)

Twice on 2026-12-28, Windows VM, Release package of the current app code, a 1024 x 720 window maximised at 100% scale:

- Setup finished, the app was killed and started again.
- The kids' shelf shows Books, Playlists, Store and Settings, but no lock row at the rail's foot. No `GalleryLock` element for 30 s.
- The Books row has no selected pill.
- In the process that ran setup, the lock shows.
- No crash event.

Evidence copies: `D:\ReadTheStupidText-worktrees\reviews\s750l-device\run3\` (`shots\keyboard-restart.png` against `shots\onboarding-shelf.png`, and `vm.log`).

#### Read in code

- Ctrl+L still opens the gate. Tapping the faded Settings row only shows the hint and pulse, so a touch-only parent cannot unlock.
- No setting or intended state hides the lock.

#### Likely cause (not proven)

`CornerTabs.RebuildRail` (`src/Dino/DinoReader.App/CornerTabs.cs`, about lines 336-356) throws after the four tab rows and before the foot is added: in `DetachRoot`, in `BuildRailLock` / `GlyphWithRing` moving `Pulse.Ring`, or in the foot's `Add`. `GalleryPage.xaml.cs` `ReportPassFailure` (about line 348) swallows it and reports the fallback `ui:layout_failed`; nothing retries until a size or handler event.

#### Live data

`dino_usage`, 2026-11-28 to 2026-12-28: 9 `ui:layout_failed` rows, all Windows, about 6 sessions, versions 1.137.2 to 1.139.6, against about 37 Windows app starts. None on Android or iOS; none after 12-14. Whether those rows are this same fault is not known.

#### Work

- [x] 1. Probe: a Debug build on the Windows VM, set up, killed and started again the same way; read the test-hook log line `[Redesign] pass=failed`, which names the exception. Write it here before item 2. If the Debug build does not show the fault, say so here and get the exception from the Release form before changing code.
  - Answered 2026-12-29 by Slice 746 line g, not by a Debug run (none was made for this item): a Release build with a file log lost the lock row in 2 of 7 cold starts. The first throw is `COMException 0x800F1000` from `Children.Insert` in the second build of the bottom bar: Windows refuses to insert the native view of a tab kept from an earlier build, and every later build fails on that same view (`D:/ReadTheStupidText-worktrees/reviews/s746-vm/s746g-diag`). So the *Likely cause* above had the right place, not the right reason.
- [ ] 2. Fix it: after a kill and restart the rail has its lock row at the foot and the Books row its selected pill.
  - The code is on `main` since PR #2738 (053ae1d41, Slice 746 line g): every build makes its own tab items, hit buttons and pulse ring. 20 of 20 cold starts on the VM had the lock row and Settings. Left here: the same proof on this slice's own path (setup, kill, start again), with the Books row's selected pill. No app code changes unless that check fails.
- [ ] 3. A test for the fix that fails without it.
- [ ] 4. A new stage in `tools/desktop-vm/checks/dino-keyboard.ps1` that kills and restarts the app and asserts the lock row shows; then update the comment of its `Open-GateByCtrlL` workaround. The workaround and the helpers `Restart-Dino` and `Get-ShelfState` come with PR #2711 (Slice 750 part L); this is a note, not a wait.
- [ ] 5. Check the same path (setup, kill, start again) on the rail layouts of an Android tablet and an iPad, and fix it there too if it shows.

#### Verification

- `node .github/scripts/test-map.mjs run`.
- Windows VM: the new `dino-keyboard` stage passes on the fixed build and fails without the fix.
- Android tablet and iPad: after a kill and restart the rail shows the lock row.
