### Slice 752 — A device flow never runs on a build that is not the one under test
**Product:** Dino

*Plan cleanup 2026-12-26 (origin/main 307dd3b17): keep open, all 5 work items unbuilt; no open PR touches the `Touches` files and nothing is waited on. The table's `Invoke-DesktopTest.ps1` lines 323-335 are now 362-373 (same behaviour).*

*Built 2026-12-27 (PR #2644).*

**Untried:** none

**Analytics:** none: test tooling only; nothing a user of the app sees or does.

**Touches:** `tools/emulator/run-flows.ps1` (over 20 lines), `tools/emulator/common.ps1` (over 20 lines), `tools/emulator/install-debug.ps1` (under 20 lines), `tools/emulator/test-build-key.ps1` (over 20 lines), `tools/lease-common.ps1` (under 20 lines), `tools/phone/run-flows.ps1` (over 20 lines), `tools/phone/run-checks.ps1` (under 20 lines), `tools/phone/common.ps1` (over 20 lines), `tools/phone/checks/_lib.ps1` (over 20 lines), `tools/phone/test-run-flows.ps1` (over 20 lines), `tools/phone/test-run-checks.ps1` (under 20 lines), `tools/CLAUDE.md` (under 20 lines)

**Migrations:** none

**Why.** On 2026-12-25 the 701b emulator check gave no valid result: four flows ran on another worktree's APK (`s704e-base`). The agent had run `install-debug`, then `run-flows` without `-Install` (session 0b83b601). The screens showed the other build's text.

**What the code does today** (read 2026-12-26 on origin/main 6deb33ca6)

| Path | Today |
| --- | --- |
| Emulator, `tools/emulator/run-flows.ps1` | Compares a host file (`installed-<app>-i<n>.key`, `common.ps1:54-70`) with this tree's key once, before the first flow (line 726), and after an emulator restart (line 310). It never asks the device. `install-debug.ps1:118-127` installs without the emulator lease, so another session can replace the APK after line 726. An install by any other route leaves the file as it was. |
| Phone, `tools/phone/run-flows.ps1` | Refuses a build that changed after the lease was taken (lines 365-385; `common.ps1:1208-1263`). The baseline is whatever was installed then (`lease.ps1:84`, `run-flows.ps1:408-411`). Without `-Install` it only checks installed and debuggable (lines 181-187). So a build another session installed before the lease runs. |
| Phone, `tools/phone/run-checks.ps1` | Refuses or replaces a foreign build when it first picks a variant (`checks/_lib.ps1:566-576`, `run-checks.ps1:713-724`). It does not look again between checks of the same variant (`run-checks.ps1:567`). |
| `tools/phone/audio-timing.ps1 -SkipInstall` | Already refuses: compares the file hash of the installed APK with the cached one (lines 137-147, 400-403). |
| Desktop VM, `Invoke-DesktopTest.ps1` | Restores a clean checkpoint and installs on each run, under the VM lock (lines 323-335). |
| iOS simulator, `.github/workflows/dinoreader-ios-sim.yml` | Installs on the job's own simulator before the flows (line 454). |

The install route behind the 2026-12-25 run was not proven. The likely one is another session's `install-debug` landing while the flows ran, since that script takes no lease.

**Work items**

- [x] 1. *Built: `Save-InstalledKey` writes key, `worktree=` and `identity=` lines; `Get-InstalledKey` returns line 1 only; `Read-InstalledRecord`, `Get-DeviceBuildIdentity`; `Get-InstalledBuildIdentity` moved to `tools/lease-common.ps1`; `install-debug.ps1` saves all three.* Emulator record holds what was installed: `install-debug.ps1` saves the build key (first line, so `Get-InstalledKey` keeps its meaning), the worktree path it built from, and the device's `versionCode` and `lastUpdateTime`. Move the pure `Get-InstalledBuildIdentity` to `tools/lease-common.ps1`, which both `common.ps1` files load.
- [x] 2. *Built: pure `Get-InstalledBuildProblem` (record, key, worktree, device identity); the pre-first-flow check reinstalls on another key, another identity or an old record; `Invoke-FlowOnBuildUnderTest` checks before and after every flow (crash retries included) and returns a `BuildMismatch` NOTRUN result, the rest NOTRUN, exit 1. An unreadable identity never matches. The refusal says `unknown, installed outside install-debug; device shows ...` when the record no longer matches the device. The summary line says `build mismatch` (with a skip label after it when flows were skipped), not `app crashed`.* Emulator `run-flows.ps1` checks before and after every flow that the record's key is this tree's key and the device still shows the recorded identity. The check before the first flow keeps reinstalling a stale build, and also does so when the identity differs. After that, a mismatch never reinstalls: the flow that was running is not reported as PASS or FAIL, the rest are NOTRUN, and the run exits non-zero. The message names both builds: under test (key, this worktree) and installed (key and worktree from the record or "unknown, installed outside install-debug", `versionCode`, `lastUpdateTime`).
- [x] 3. *Built: marker helpers moved to `tools/phone/common.ps1` (`test-run-checks.ps1` now loads it first); `Get-RunChecksMarkerProblem` is called from `Get-DevAppProblem`, so a refusal prints `NOT READY: REFUSED ...` and exits 5; `run-flows.ps1` loads `build-cache.ps1` and calls `Set-PhoneBuildKeyInputs`.* Phone `run-flows.ps1`: before the flows, the installed app must carry the `run-checks` marker on the phone (`checks/_lib.ps1:531-545`) with this tree's build key and the installed `lastUpdateTime`. Else it runs no flow, exits 5 (not ready), names both keys (or "no run-checks marker") and says to run with `-Install`. It loads `build-cache.ps1` and calls `Set-PhoneBuildKeyInputs` so the key matches the one `run-checks` wrote. Move the marker helpers it needs from `checks/_lib.ps1` to `common.ps1`. The per-flow lease-record check stays.
- [x] 4. *Built: `$script:KnownUpdate` is set on its own install and on a keep; `Invoke-PlannedCheck` calls `Get-InstalledChange` after `Switch-ToVariant` and stops (code `ExitSomeSkipped`) with `Get-InstalledChangeProblem` text, installing nothing.* Phone `run-checks.ps1` reads the installed `lastUpdateTime` before each check (after line 588) and, when it moved since its own install or keep, stops with both builds named and installs nothing over it.
- [x] 5. *Built: one rule line in `tools/CLAUDE.md`.* `tools/CLAUDE.md`: one rule line for the three runners.

**Verification**

- `tools/emulator/test-build-key.ps1` (fake device text, state dir seam `RTST_EMULATOR_STATE_DIR`): same key and identity passes; another key, another `lastUpdateTime` and a record with no identity are each refused, the message holding both builds; `Get-InstalledKey` still returns only the key; a change found after a flow gives no PASS.
- `tools/phone/test-run-flows.ps1`: matching marker runs; other key, moved `lastUpdateTime` and no marker each run no flow, exit 5 and name the builds.
- `tools/phone/test-run-checks.ps1`: a build changed between two checks of one variant stops the run and installs nothing.
- `node .github/scripts/test-map.mjs run`, both PowerShell forms.
- One emulator run: `run-flows.ps1 -NoBuild`, then `adb install` another tree's APK between two flows, and read the refusal.

### Verified

2026-12-27.

- PowerShell self-tests green in pwsh and Windows PowerShell 5.1 on 5b6d8bc45 (GitHub `tools-selftests`, https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52045410791). `test-map.mjs run` exit 0, its 11 groups read from GitHub.
- Emulator, 5b6d8bc45: another tree's APK was installed after the runner's start and before the first flow ran. Result: `NOTRUN app-name-close-dialog`. The BUILD MISMATCH text names under test (key f46d30a1eb09, worktree s752) and `Installed: unknown, installed outside install-debug; device shows versionCode=1 lastUpdateTime=...`. The second flow was NOTRUN, the summary `dino: 0 passed, 0 failed, 2 not run (build mismatch)`, exit 1.
- Emulator, 5b6d8bc45: starting with the foreign build installed reinstalls this tree's build, then the flow passes, exit 0. Two flows with no swap pass, exit 0.
- Emulator, 8fdde235d (before the last fixes): the APK was swapped while the flow `close-question-no-crash` was running: NOTRUN, no PASS or FAIL. The text then still named this tree's build as the installed one; fixed in 3ea304f94.

### Not yet verified

- The swap while a flow is running, repeated on 5b6d8bc45 (new text and the exit code in that case): `run-flows.ps1 -App dino -NoBuild -Flow app-name-close-dialog,close-question-no-crash`, then `adb install -r` another tree's APK about 5 s after the `LIMIT app-name-close-dialog` line (about 2 minutes after the start). Two tries on 2026-12-27 did not reach it: the swap window ended before the flow began, then the PC lock was held by another slice.

## Review

Findings files (in `D:/ReadTheStupidText-worktrees/reviews/`):

- `reviews/s752-high.md`: high, on 1fc95c46b, 3 important, all fixed in 8fdde235d.
- `reviews/s752-medium.md`: check pass on 8fdde235d, 0 important, 5 small not fixed (`reviews/s752-b3-medium.md` is the same review saved again).
- `reviews/s752-b3-medium-2.md`: check pass on 3ea304f94, 1 important (a skip next to a refusal still said `app crashed`), `Fixed finding #1` in 5b6d8bc45 with tests; 3 small.
- `reviews/s752-check.md`: check pass on that last fix (3ea304f94..5b6d8bc45), 0 important, 0 small.

*From review:*

- review read: reviews/s752-high.md findings 6/6 "The before/after build check runs ahead of the emulator health guard"
- review read: reviews/s752-medium.md findings 5/5 "Two of the four REFUSED texts"
- review read: reviews/s752-b3-medium-2.md findings 4/4 "when any flow in the run was skipped"

#### Small review findings (not fixed)

- tools/phone/run-checks.ps1:601 a changed build is looked for only before each check, so a swap during a check or during the last one is not seen (reviews/s752-high.md #4)
- tools/phone/run-checks.ps1:602 a changed build ends the stage with `ExitSomeSkipped`, the same code as ordinary skipped checks (reviews/s752-high.md #6)
- tools/phone/common.ps1:1223 two of the four REFUSED texts (unreadable package, key differs) say "Run with -Install", the other two name `run-checks.ps1 -Prepare -Reinstall` (reviews/s752-medium.md #1)
- tools/emulator/run-flows.ps1:326 the build check calls `Confirm-EmulatorHealthy` on an empty identity, which counts a death and probes health even when the app is only not installed (reviews/s752-medium.md #2)
- tools/emulator/run-flows.ps1:341 `New-BuildMismatchResult` drops the flow's own `CrashLog`, `RetryLogs`, `Retried` and `Seconds` (reviews/s752-medium.md #3)
- tools/emulator/run-flows.ps1:627 `Build-BeforeLease` checks only that the record has an identity, not that it matches the device, so that case reaches the install step after the lease (reviews/s752-medium.md #4)
- tools/emulator/test-build-key.ps1:178 the `Build-BeforeLease` assertion is a greedy regex that could still pass with the identity clause removed (reviews/s752-medium.md #5)
- tools/emulator/common.ps1:268 a real failure followed by a refused flow is labelled `build mismatch` only; the counts still print (reviews/s752-b3-medium-2.md #3)
- tools/emulator/common.ps1:87 "installed outside install-debug" asserts a cause; any identity difference gives that text (reviews/s752-b3-medium-2.md #4)

Also found in the device run, on origin/main before this slice, small and not fixed:

- tools/emulator/common.ps1:268 an all-pass run's summary still ends with `(app crashed)` (`Format-FlowsSummary`).

**Out of scope:** making `install-debug.ps1` take the emulator lease (the checks above stop a wrong result without it).
