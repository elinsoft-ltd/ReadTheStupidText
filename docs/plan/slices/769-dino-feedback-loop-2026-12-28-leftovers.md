# Slice 769 — Dino: leftovers of night 2026-12-28-1931 and the open small review findings
**Product:** Dino

*In progress* (claimed 2026-12-29, branch `feat/s769`): Part A first, Part B in its own pull request after it. Planned 2026-12-29 by the feedback loop. Each part builds and merges alone.

**Untried:** none

**Analytics:** none: test tooling and fixes to existing screens, no new screen, button or choice

**Touches:** `.maestro/dino/**`, `tools/emulator/**`, `tools/desktop-vm/**`, `tests/Shared/**`, `src/Dino/DinoReader.App/**` (under 20 lines), `docs/plan/small-findings.md`, `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/dino/DinoReader.BookBuilder/Books.cs` (under 20 lines), `.github/actions/dino-content/action.yml` (under 20 lines), `.github/scripts/dino-content-expected.test.mjs` (under 20 lines), `tools/test-recording-lock.ps1` (over 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines), `src/Dino/DinoReader.Core/SkipPlanner.cs` (under 20 lines), `src/Dino/DinoReader.Core/LeftStepBack.cs` (over 20 lines, new), `tools/phone/**` (over 20 lines)

## Part A: what the night left

- [ ] A1. Sideways phone: saved screen dumps show the rail's lock row overlapping Settings (seen while testing Slice 763, not checked further). Reproduce on the sideways emulator; fix it if it is real. Verify: the two rows' bounds do not intersect.
- [ ] A2. `tools/emulator/lint-flows.ps1` passes a flow Maestro cannot parse, which cost a blocked device run (Slice 753). Verify: that flow fails the lint.
- [ ] A3. A flow that uses `setOrientation` likely leaves the phone's auto-rotate changed (Slices 753, 755). The flow runner saves and restores the setting. Verify: the value is the same before and after a run. On the S21 it read 1 (on) on 2026-12-29.
- [x] A4. Cloud runs fail about 296 Dino tests because `content/dino` is not there, which hid a real failure in Slice 750 part R. Tests that need the private content skip, saying why, when it is absent. Verify: the suite without `content/dino` has no failures.
- [ ] A5. Two tests failed once and passed on a rerun (Slice 750 part L and the night's housekeeping 3): `StoreBodyReaderTests.ASlowButMovingPart_IsNotAStall...` and `tools/test-recording-lock.ps1` (four key presses at a 60 ms grab). Make both independent of timing; also `tools/desktop-vm/checks/dino-keyboard.ps1:253`, which reads `LockChip` without waiting after `StoryTile` shows (failed once in two, cause likely). Verify: 20 runs in a row pass.
- [ ] A7. In a Windows page-turn check, 8 Left presses logged "used" but the story stayed on the Pip page (cause not checked; a later recording's 3 back turns passed). Reproduce first; fix it if it is real. Verify: Left turns back from that page every time.
- [x] A6. PR #2740 (Slice 759, Worker change) merged with no review file on record. Run one `medium` review of that diff and fix its important findings.

**Cloud batch 1 (built, not run on a device or with PowerShell: no `pwsh` here).**

- A2 *Not yet verified*: `Test-PlainScalarColon` in `lint-flows.ps1` refuses a plain value holding `: ` (the unquoted `evalScript` of Slice 753's `dino-shelf-columns.yaml`); fixture `plain-colon.yaml` and its case in `test-lint-flows.ps1`. A Python port of the rule found no hit in the flows now in `.maestro`. Run `test-lint-flows.ps1` on the PC.
- A3 *Not yet verified*: the phone runner already saved and restored both settings after every flow, at the end and in the `finally`; the emulator runner had nothing, so `run-flows.ps1` now restores them in every flow's `finally` (`common.ps1` helpers, cases in `test-no-voice-skip.ps1`). Needs a run on the emulator and S21 (value before equals value after).
- A4 done: `DinoReader.Tests` without `content/dino`: 296 failed before, 0 failed and 324 skipped (28 + 296) now; with `DINO_CONTENT_EXPECTED=1` the same 296 fail. `Shared.Tests` 0 failed, 0 skipped. The `dino-content` action sets the variable; a node test holds it and that every job that runs `DinoReader.Tests` uses the action.
- A5 *Not yet verified* for the PowerShell parts: `StoreBodyReaderTests` 20 runs in a row passed (no clock now); `test-recording-lock.ps1` runs its clips on a virtual clock (`Get-ClipSeconds`), `dino-keyboard.ps1` waits for `LockChip` after `StoryTile`. Run both 20 times on the PC.
- A6 done: review of PR #2740 (merge `aa114a07`): 0 important findings, so no fix. Small findings, not fixed: (1) `sonos-soap.ts:156` a browse call now needs only token and household, record that as a decision in the slice; (2) `sonos-link.ts:556` a keyless refresh returns null before any count, add a `login_*` step; (3) `sonos.ts:52` `countRefusedLogin` reads D1 on every refused call even with telemetry off and the promise floats without `usage.defer`; (4) `sonos-link.test.mjs:1411` the exact-order row expectation waits a fixed 20 ms for a deferred read; (5) `sonos-soap.ts:66` the comment on `SonosRequest.login` still says a missing part makes the login null.
- Review of this batch's own code (high): 2 important (discovery-time `CjkBooks` data, skip everywhere without the variable) fixed; small, not fixed: the skip exception cached by `Books.All`'s `Lazy`; `Test-PlainScalarColon` could flag a line inside a multi-line scalar; the rotation reads run for every flow, not only `setOrientation` flows.

## Part B: the open small findings

- [ ] B1. Take every open line of `docs/plan/small-findings.md`: fix it, or drop it with a one-line reason here (RTST-only lines are dropped). Delete each handled line from that file. Verify: no line that was open when this part started is left.
