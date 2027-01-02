### Slice 825 — Dino: four test scripts that fail, or cannot run, with nothing wrong in the app
**Product:** Dino

*In progress (claimed).*

**Type:** bug

**Untried:** none

**Analytics:** none: test tooling only.

**Touches:** `.maestro/dino/helpers/hold-grown-up-gate.yaml` (under 20 lines), `tools/desktop-vm/Invoke-DesktopTest.ps1` (over 20 lines), `.maestro/dino/record-save-fails.yaml` (under 20 lines), `tools/emulator/start-warm.ps1` (over 20 lines), `tools/emulator/test-snapshot-health.ps1` (new) (over 20 lines), `tools/desktop-vm/_groups.ps1` (new) (over 20 lines), `tools/desktop-vm/test-check-groups.ps1` (new) (over 20 lines), `tools/emulator/common.ps1` (under 20 lines), `tools/emulator/speed.ps1` (10 lines), `.github/scripts/ios-sim-flows.mjs` (under 20 lines), `.github/scripts/ios-sim-flows.test.mjs` (under 20 lines), `.claude/test-map.json` (2 lines), `.github/workflows/tools-selftests.yml` (under 20 lines)

**Kind:** bug

Each part builds and merges alone. Each one made an agent report an app fault, or lose a run, for nothing.

#### Part A. The grown-up gate helper misses the ring on a tablet

- **Found:** `close-after-gate-no-crash` failed on the tablet emulator `RTST_Tablet`, x86_64 Debug build, 2027-01-01. Board card `readthestupidtext/bug-gate-helper-tablet`.
- **Evidence:** `hold-grown-up-gate.yaml` presses a fixed place (50%, 74%) for 3.6 s. On the tablet the ring is likely not there.
- [x] **A1.** Press the ring by its id. Both exist in `GatePage.xaml`: `GateHoldRing` (the sheet) and `GateCardHoldRing` (the card). `dino-fold-old-install-tour.yaml` already does it.
- **Check:** `close-after-gate-no-crash` passes on the tablet emulator and on a phone emulator.

#### Part B. The full list of Windows checks is longer than its time limit

- **Found:** Slice 765, Windows VM, 2026-12-29. Board card `readthestupidtext/slice-765/bug-vm-full-list-over-cap`.
- **Evidence:** `D:/ReadTheStupidText-worktrees/reviews/s765-device/run2/drive.log`: the run was cut at 525 s inside `dino-lock-touch`; 13 of the 15 default Dino checks had passed and `dino-icon-capture` was never reached.
- [x] **B1.** `Invoke-DesktopTest.ps1` gets named groups of the Dino checks, each under 10 minutes and each with the checks it needs first. `dino-icon-capture`, which only takes a picture, leaves the default list.
- **Check:** every group ends with exit code 0 under the limit in the VM, and the groups together hold every default check.

#### Part C. A flow says it runs on the iPhone simulator, and it cannot

- **Found:** Slice 735, GitHub run 51847574008, 2026-12-26. Board card `readthestupidtext/slice-735/bug-ios-hook-not-delivered`.
- **Evidence:** `record-save-fails.yaml` line 2 names the iOS simulator. It sends its test commands to an app that is already running, which likely does not arrive on iOS, and the simulator has no microphone.
- [x] **C1.** The flow's header says Android only, and it is left out of the iPhone simulator's list. The iPhone half stays on `docs/plan/unverified.md` under Slice 735.
- **Check:** the flow lint passes, and the flow still passes on the Android emulator.

#### Part D. The emulator starts from a saved state whose system is dead

- **Found:** Slice 641, 2026-12-14, `emulator-5554`: "Can't find service: package"; starting with `-ColdBoot` fixed it. Board card `readthestupidtext/slice-641/bug-emulator-snapshot-dead`.
- **Evidence:** `Start-FromSnapshot` in `tools/emulator/start-warm.ps1` accepts the saved state once `sys.boot_completed` is 1. `common.ps1` notes that this stays 1 when the system service has died, and already holds the better question (`PmPathPattern`).
- [x] **D1.** After a start from the saved state, ask the package service for the path of `android`. No answer means: stop the emulator, drop the saved state and take the existing cold start.
- [x] **D2.** A self-test with a stubbed failing answer, next to the other `tools/emulator/test-*.ps1`.
- **Check:** the self-test passes, and one normal start from the saved state still works.

**Verification:** the **Check** line of each part.

#### Built (batch 1)

- **A1:** `hold-grown-up-gate.yaml` now runs `longPressOn` by id on `GateCardHoldRing` when it is on screen, and on `GateHoldRing` when it is, after the same waits; the waits after the press are unchanged. Callers read: `pass-grown-up-gate.yaml`, `new-books-banner.yaml` (twice), `rate-reminder-card(-ja).yaml`, `onboarding-tour.yaml`, `notify-ask*.yaml`, `store-get-gate.yaml`, `close-after-gate-no-crash.yaml` use it by file only, so the interface is the same (the Japanese hold-line wait is kept). Hold length: the app needs 1 s (`HoldTracker.GateHold`); Maestro's `longPressOn` is not read from its source here (no Maestro or docs tool in this cloud session), so it is not confirmed how long it holds. The old 3.6 s swipe is gone; a longPress shorter than 1 s would fail the hold, so the tablet and phone runs in **Check** must show it. If it is too short, add a `swipe` with equal start and end on the ring's point instead.
- **B1:** new `tools/desktop-vm/_groups.ps1` holds the default Dino list (14 checks, `dino-icon-capture` removed; it still runs with `-Check`) and the groups `reading` (9 checks with the base chain), `shelf` (7) and `window` (4, `dino-window` last). `Invoke-DesktopTest.ps1 -App dino -Group <name>` runs one; `-Group` with `-Check`, with `-App auto` or `-App rtst`, and an unknown group are refused with a plain message; help text updated. Self-test `tools/desktop-vm/test-check-groups.ps1` (no VM; picked by the desktop-vm group's `-Only ./tools/desktop-vm/`) proves the groups together hold every default check, each group starts with the base chain and has every prerequisite before its check, `dino-icon-capture` is in none, and an unknown name is refused. The largest group is 9 checks against the 13 that took about 500 s, so each is well under 10 minutes; the VM timings are for the PC.
- **B1 (review 1 finding 1, fixed):** `-App dino` with neither `-Group` nor `-Check` no longer runs the 14 checks in one VM session. `Invoke-DesktopTest.ps1` finds or builds the package once (`Find-Package`), then runs `reading`, `shelf` and `window` one after another through itself, each with its own VM start, printing `DINO GROUP <name> (i of n): starting` and `DINO GROUP <name>: PASS|NO-GO|FAIL (exit n)`, then one `DINO GROUPS:` line. A failing group does not hide the next. `-App auto` gets the same through its `-App dino` call, and its own exit-code loop now uses the same `Get-CombinedExitCode`. The logic is in `_groups.ps1` (`Resolve-DinoRunGroups`, `Get-CombinedExitCode`, `New-GroupRunArguments`), tested with no VM in `test-check-groups.ps1`. Exit: 1 when any group failed, else 3 when one was a preflight NO-GO, else 0. Options: all go on unchanged (`-Sabotage`, `-Processors`, `-SkipPreflight`, `-MinFreeMemoryGB`, `-VmRoot`, `-WithPack`, `-WithShelfPackages`, `-WithShelfAudio`); `-Package` is the one package found once; `-KeepRunning` reaches only the last group (every start restores `clean`, so a VM left on earlier would only be shut down by the next start), so nothing needs refusing and `-App auto -KeepRunning` still works; `-CopyOut` gets a sub-folder per group so the repeated base checks and each group's crash evidence never overwrite one another. `-CharacterShotsOnly` and `-FeatureClips` need `-Check` and so never reach several groups. Not run here (no VM): the real several-group run.
- **C1:** no list in the repo names `record-save-fails`. `.github/scripts/ios-sim-flows.mjs` now refuses a flow whose text carries `# android-only: <reason>` (alone or in a list); the marker is in `record-save-fails.yaml` and the header no longer says iOS; tests added to `ios-sim-flows.test.mjs` (fake and the real file). The line in `docs/plan/unverified.md` is untouched.
- **D1:** `Wait-PackageService` and `Get-PackageServiceProblem` in `tools/emulator/common.ps1` ask `pm path android` through `Resolve-HealthProblem` (same `PmPathPattern`), for up to `$script:PackageServiceWaitSeconds` (20 s, in `speed.ps1`). `Start-FromSnapshot` calls it after `Wait-BootCompleted`; a dead answer stops the emulator (new `Stop-ResumedEmulator`, also used by the old path), drops the saved state at once and returns `$null`, so the existing cold start runs and saves a new one. The slow-under-load keep-and-count rule is unchanged. `tools/test-pc-lock-check.ps1` still passes.
- **D2:** `tools/emulator/test-snapshot-health.ps1` passes in `pwsh` (stubbed dead, silent, late-good and good answers; starts no emulator). It is wired: `&& pwsh -NoProfile -File tools/run-selftests-ci-form.ps1 -Shell <pwsh|powershell> -Only test-snapshot-health` is appended to both `tools-selftests-emulator-rest-*` commands in `.claude/test-map.json` (only those two lines touched), and `tools-selftests.yml` has the step "Emulator saved-state health self-test" after the auto-app step. `test-map-selftests.test.mjs` passes (39/39).

#### Rules to lift

- `tools/desktop-vm/CLAUDE.md`: "`Invoke-DesktopTest.ps1 -App dino` with no `-Group` and no `-Check` (and `-App auto` for a Dino change) runs the groups `reading`, `shelf` and `window` one after another, each with its own VM start; one run under a 10 minute limit uses `-Group <name>`. `-KeepRunning` applies to the last group, `-CopyOut` gets a sub-folder per group. (Slice 825 part B)"
