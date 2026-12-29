# Slice 769 — Dino: leftovers of night 2026-12-28-1931 and the open small review findings
**Product:** Dino

*In progress* (Part B claimed 2026-12-29, branch `feat/s769-2`): Part A built 2026-12-29 (PR #2779), Part B is being built in its own pull request. Planned 2026-12-29 by the feedback loop. Each part builds and merges alone.

**Untried:** none

**Analytics:** none: test tooling and fixes to existing screens, no new screen, button or choice

**Touches:** `.maestro/dino/**`, `tools/emulator/**`, `tools/desktop-vm/**`, `tests/Shared/**`, `src/Dino/DinoReader.App/**` (under 20 lines), `docs/plan/small-findings.md`, `tests/Dino/DinoReader.Tests/**` (over 20 lines), `tools/dino/DinoReader.BookBuilder/Books.cs` (under 20 lines), `.github/actions/dino-content/action.yml` (under 20 lines), `.github/scripts/dino-content-expected.test.mjs` (under 20 lines), `tools/test-recording-lock.ps1` (over 20 lines), `.github/scripts/scan-tests-picked.test.mjs` (under 20 lines), `src/Dino/DinoReader.Core/SkipPlanner.cs` (under 20 lines), `src/Dino/DinoReader.Core/LeftStepBack.cs` (over 20 lines, new), `tools/phone/**` (over 20 lines), `src/Dino/DinoReader.Core/**` (under 20 lines), `tools/lease-common.ps1` (under 20 lines), `tools/test-targets.ps1` (under 20 lines), `tools/test-test-targets.ps1` (under 20 lines), `tools/dino/ios-queue/**` (under 20 lines), `tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs` (under 20 lines), `.github/scripts/dino-own-tests.mjs` (under 20 lines), `.github/scripts/store-listings.mjs` (under 20 lines), `.github/scripts/store-listings.test.mjs` (under 20 lines), `.github/scripts/testflight-upload-api.mjs` (under 20 lines), `.github/scripts/asc-confirm-build.mjs` (under 20 lines), `.github/scripts/fetch-live-audio-packs.mjs` (under 20 lines), `.github/scripts/ship-targets.mjs` (under 20 lines), `.github/scripts/test-map.mjs` (under 20 lines), `.github/scripts/test-map-areas.mjs` (under 20 lines), `.github/scripts/test-map-selftests.test.mjs` (under 20 lines), `.github/scripts/rerun-no-runner.test.mjs` (under 20 lines), `.github/scripts/ios-no-runner.test.mjs` (under 20 lines), `.github/workflows/release-dino.yml` (under 20 lines), `.github/workflows/store-submit.yml` (under 20 lines), `.github/workflows/tools-selftests.yml` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `.github/CLAUDE.md` (under 20 lines), `.claude/test-map.json` (under 20 lines), `docs/plan/slices/762-dino-microsoft-store-english-name.md` (under 20 lines)

## Part A: what the night left

- [x] A1. Sideways phone: saved screen dumps show the rail's lock row overlapping Settings (seen while testing Slice 763, not checked further). Reproduce on the sideways emulator; fix it if it is real. Verify: the two rows' bounds do not intersect.
- [x] A2. `tools/emulator/lint-flows.ps1` passes a flow Maestro cannot parse, which cost a blocked device run (Slice 753). Verify: that flow fails the lint.
- [x] A3. A flow that uses `setOrientation` likely leaves the phone's auto-rotate changed (Slices 753, 755). The flow runner saves and restores the setting. Verify: the value is the same before and after a run. On the S21 it read 1 (on) on 2026-12-29.
- [x] A4. Cloud runs fail about 296 Dino tests because `content/dino` is not there, which hid a real failure in Slice 750 part R. Tests that need the private content skip, saying why, when it is absent. Verify: the suite without `content/dino` has no failures.
- [x] A5. Two tests failed once and passed on a rerun (Slice 750 part L and the night's housekeeping 3): `StoreBodyReaderTests.ASlowButMovingPart_IsNotAStall...` and `tools/test-recording-lock.ps1` (four key presses at a 60 ms grab). Make both independent of timing; also `tools/desktop-vm/checks/dino-keyboard.ps1:253`, which reads `LockChip` without waiting after `StoryTile` shows (failed once in two, cause likely). Verify: 20 runs in a row pass.
- [x] A7. In a Windows page-turn check, 8 Left presses logged "used" but the story stayed on the Pip page (cause not checked; a later recording's 3 back turns passed). Reproduce first; fix it if it is real. Verify: Left turns back from that page every time.
- [x] A6. PR #2740 (Slice 759, Worker change) merged with no review file on record. Run one `medium` review of that diff and fix its important findings.

**Cloud batch 1 (built) and what the PC found after it (batch 3 fixes the failures).**

- A1 passed on the sideways emulator: 5 screen dumps, no overlap of the lock row and Settings (already fixed on main by commit 32871f666). Guard not added: a check of the two rows' bounds needs a device run to prove it passes (a `# layout-check` header on a sideways flow), which a cloud batch cannot do.
- A2 passed: `test-lint-flows.ps1` exit 0, `lint-flows.ps1` 336 flows with 0 findings. `Test-PlainScalarColon` in `lint-flows.ps1` refuses a plain value holding `: `; fixture `plain-colon.yaml`.
- A3: passed on the S21 (1 and 0 before and after), failed on the emulator (auto-rotate 1 before, 0 after, `adb.exe: unknown command s`). Cause (F1): the restore helper returned its list with `return`, so one command was unwrapped into its words. Batch 3: both twins (`common.ps1`, `flows-lib.ps1`) emit each command with `Write-Output -NoEnumerate`, the runners loop over `@(...)`, and the tests loop exactly as the runners do for 0, 1 and 2 commands. PC run 2026-12-29, emulator: the runner restored both settings after `onboarding-landscape-start` (uses `setOrientation`), with `accelerometer_rotation`/`user_rotation` at 1,1 before and after and at 0,0 before and after, and no `unknown command` line. The 0,0 run proves less, because the flow ends in portrait. `test-no-voice-skip.ps1`, `tools/phone/test-run-flows.ps1` and `test-check-dryrun.ps1` pass in Windows PowerShell 5.1 and pwsh. The S21 was not rerun after the batch 3 change of `tools/phone/flows-lib.ps1` (only its self-test).
- A4 done: `DinoReader.Tests` without `content/dino`: 296 failed before, 0 failed and 324 skipped (28 + 296) now; with `DINO_CONTENT_EXPECTED=1` the same 296 fail. `Shared.Tests` 0 failed, 0 skipped. The `dino-content` action sets the variable; a node test holds it and that every job that runs `DinoReader.Tests` uses the action.
- A5: `test-recording-lock.ps1` passed 20 of 20, `StoreBodyReaderTests` 20 of 20, `dino-keyboard` 1 of 1 (one whole run takes 375 s, so 20 whole runs do not fit). Batch 3 (F4): opt-in `tools/desktop-vm/checks/dino-lock-chip-repeat.ps1` repeats only the `LockChip` step 20 times in one VM session. This folder shares no code between checks, so its helpers are a copy of `dino-keyboard.ps1`'s, not shared lines. PC run 2026-12-29 (Windows VM): `dino-lock-chip-repeat` 20 of 20, longest `LockChip` wait 37 ms (limit 5 s). The first try stalled about 4 minutes at the earlier check `dino-launch` and was stopped before the 20 rounds began; the rerun of the same command did not stall; cause unknown.
- A7 reproduced in 2 of 2 Windows VM runs: The Three Little Pigs page 2, story reading, Left every 1.3 s: 8 of 8 presses used and page 1 never showed; presses 0.3 s apart and presses while paused worked. Cause (from the code): a Left restarts the read one sentence back, and the read moves on one sentence before the next press. Fix (F2): `LeftStepBack` in `DinoReader.Core`: a Left within 3 s of the previous one steps back from where that one landed; dropped by Next, a pause or stop, any other read start (the page's read counter changes) and another book; a hook of 17 lines in `ReadingPage.xaml.cs` (`SkipAsync`, `SkipFrom`); unit tests in `LeftStepBackTests`. `dino-left-back` (F3): its "just opened" case sends the first Left while the play button is not on Pause when the app allows it, and says in its line when the state was already reading; the app writes no current-sentence line, so none is printed. PC run 2026-12-29: the MAUI build compiles; `dino-left-back` passed 4 of 4 cases in the Windows VM, page 1 showing at the third Left press in each (reading with presses 1.3 s apart, reading 0.3 s apart, paused, just opened).
- A6 done: review of PR #2740 (merge `aa114a07`): 0 important findings, so no fix. Its 5 small findings are under *Small review findings* below.
- Review of this batch's own code (high): 2 important (discovery-time `CjkBooks` data, skip everywhere without the variable) fixed; its 3 small ones are the same as #3, #5 and #6 of the last review under *Small review findings* below.

## Not yet verified

- [session] A7: a Left while the story is still loading. The "just opened" case found the read already started at its first Left. `LeftStepBackTests` covers the class only with the flag that playing and loading share (`playing: true`); no test covers `ReadingPage.SkipAsync` setting it in the loading state.
- [phone] A3: the phone runner's restore on a real phone after the batch 3 change of `tools/phone/flows-lib.ps1`.
- [phone] A1: `dino-shelf-columns` timed out at 6 minutes and `dino-landscape-shelf` at 2 minutes on the emulator during the check, so neither has a pass from this slice.

## Review

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s769-b3-high.md findings 6/6 "The edit dropped the space before the comment"
- Last review of the whole branch (high, `reviews/s769-b3-high.md`): 0 important findings, 6 small, listed below.
- The batch 1 review and the A6 review of PR #2740 have no findings file under `reviews/` on this PC, so they were not read again for this list; it takes their findings from the results lines written for them.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/ReadingPage.xaml.cs:1120 `Landed(..., _readRequests + 1)` relies on `StartReadAtAsync` doing exactly one `_readRequests++` before its first await, and no test covers the pairing (reviews/s769-b3-high.md #1)
- src/Dino/DinoReader.App/ReadingPage.xaml.cs:95 the space before the trailing comment on `_readRequests` was dropped (reviews/s769-b3-high.md #2)
- tools/emulator/run-flows.ps1:553 rotation settings are read around every flow, not only `setOrientation` flows; the read has no timeout and the restore warning shows only `system <key>` for a delete command (reviews/s769-b3-high.md #3)
- tests/Dino/DinoReader.Tests/StoreBodyReaderTests.cs:96 the test name still says "slow but moving ... timer restarts", but it only checks the byte counts given to `chunkDone` (reviews/s769-b3-high.md #4)
- tools/dino/DinoReader.BookBuilder/Books.cs:152 the skip exception thrown inside the `Lazy<>` factory is cached, so a static initializer reading `Books.All` would report a failure, not a skip (reviews/s769-b3-high.md #5)
- tools/emulator/lint-flows.ps1:598 `Test-PlainScalarColon` does not track multi-line flow maps or plain scalars, so it could flag valid YAML (reviews/s769-b3-high.md #6)
- worker/sonos-soap.ts:156 a browse call now needs only token and household; record that as a decision in the slice (A6 review of PR #2740, #1)
- worker/sonos-link.ts:556 a keyless refresh returns null before any count; add a `login_*` step (A6 review of PR #2740, #2)
- worker/sonos.ts:52 `countRefusedLogin` reads D1 on every refused call even with telemetry off, and the promise floats without `usage.defer` (A6 review of PR #2740, #3)
- worker/sonos-link.test.mjs:1411 the exact-order row expectation waits a fixed 20 ms for a deferred read (A6 review of PR #2740, #4)
- worker/sonos-soap.ts:66 the comment on `SonosRequest.login` still says a missing part makes the login null (A6 review of PR #2740, #5)

### Rules to lift

none

### README lines to lift

none

## Part B: the open small findings

- [ ] B1. Take every open line of `docs/plan/small-findings.md`: fix it, or drop it with a one-line reason here (RTST-only lines are dropped). Delete each handled line from that file. Verify: no line that was open when this part started is left.
