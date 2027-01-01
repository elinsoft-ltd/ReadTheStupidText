### Slice 825 — Dino: four test scripts that fail, or cannot run, with nothing wrong in the app
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: test tooling only.

**Touches:** `.maestro/dino/helpers/hold-grown-up-gate.yaml` (under 20 lines), `tools/desktop-vm/Invoke-DesktopTest.ps1` (over 20 lines), `.maestro/dino/record-save-fails.yaml` (under 20 lines), `tools/emulator/start-warm.ps1` (over 20 lines), `tools/emulator/test-snapshot-health.ps1` (new) (over 20 lines)

**Kind:** bug

Each part builds and merges alone. Each one made an agent report an app fault, or lose a run, for nothing.

#### Part A. The grown-up gate helper misses the ring on a tablet

- **Found:** `close-after-gate-no-crash` failed on the tablet emulator `RTST_Tablet`, x86_64 Debug build, 2027-01-01. Board card `readthestupidtext/bug-gate-helper-tablet`.
- **Evidence:** `hold-grown-up-gate.yaml` presses a fixed place (50%, 74%) for 3.6 s. On the tablet the ring is likely not there.
- [ ] **A1.** Press the ring by its id. Both exist in `GatePage.xaml`: `GateHoldRing` (the sheet) and `GateCardHoldRing` (the card). `dino-fold-old-install-tour.yaml` already does it.
- **Check:** `close-after-gate-no-crash` passes on the tablet emulator and on a phone emulator.

#### Part B. The full list of Windows checks is longer than its time limit

- **Found:** Slice 765, Windows VM, 2026-12-29. Board card `readthestupidtext/slice-765/bug-vm-full-list-over-cap`.
- **Evidence:** `D:/ReadTheStupidText-worktrees/reviews/s765-device/run2/drive.log`: the run was cut at 525 s inside `dino-lock-touch`; 13 of the 15 default Dino checks had passed and `dino-icon-capture` was never reached.
- [ ] **B1.** `Invoke-DesktopTest.ps1` gets named groups of the Dino checks, each under 10 minutes and each with the checks it needs first. `dino-icon-capture`, which only takes a picture, leaves the default list.
- **Check:** every group ends with exit code 0 under the limit in the VM, and the groups together hold every default check.

#### Part C. A flow says it runs on the iPhone simulator, and it cannot

- **Found:** Slice 735, GitHub run 51847574008, 2026-12-26. Board card `readthestupidtext/slice-735/bug-ios-hook-not-delivered`.
- **Evidence:** `record-save-fails.yaml` line 2 names the iOS simulator. It sends its test commands to an app that is already running, which likely does not arrive on iOS, and the simulator has no microphone.
- [ ] **C1.** The flow's header says Android only, and it is left out of the iPhone simulator's list. The iPhone half stays on `docs/plan/unverified.md` under Slice 735.
- **Check:** the flow lint passes, and the flow still passes on the Android emulator.

#### Part D. The emulator starts from a saved state whose system is dead

- **Found:** Slice 641, 2026-12-14, `emulator-5554`: "Can't find service: package"; starting with `-ColdBoot` fixed it. Board card `readthestupidtext/slice-641/bug-emulator-snapshot-dead`.
- **Evidence:** `Start-FromSnapshot` in `tools/emulator/start-warm.ps1` accepts the saved state once `sys.boot_completed` is 1. `common.ps1` notes that this stays 1 when the system service has died, and already holds the better question (`PmPathPattern`).
- [ ] **D1.** After a start from the saved state, ask the package service for the path of `android`. No answer means: stop the emulator, drop the saved state and take the existing cold start.
- [ ] **D2.** A self-test with a stubbed failing answer, next to the other `tools/emulator/test-*.ps1`.
- **Check:** the self-test passes, and one normal start from the saved state still works.

**Verification:** the **Check** line of each part.
