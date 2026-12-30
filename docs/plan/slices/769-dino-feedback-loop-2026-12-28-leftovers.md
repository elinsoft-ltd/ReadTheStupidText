# Slice 769 — Dino: leftovers of night 2026-12-28-1931 and the open small review findings
**Product:** Dino

*Both parts done* (2026-12-30): Part A built 2026-12-29 (PR #2779), Part B built on branch `feat/s769-2` in its own pull request. Planned 2026-12-29 by the feedback loop. Each part builds and merges alone.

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
- [phone] A1: `dino-shelf-columns` timed out at 6 minutes and `dino-landscape-shelf` at 2 minutes on the emulator during the check, so neither has a pass from this slice; `dino-shelf-columns` also timed out twice at 422 s in Part B.
- [phone] B1: the Store with TalkBack and VoiceOver on real phones; the fix was proven by screen dumps on the emulator only.

## Review

*From review:*
- review read: D:/ReadTheStupidText-worktrees/reviews/s769-b3-high.md findings 6/6 "The edit dropped the space before the comment"
- Last review of the whole branch (high, `reviews/s769-b3-high.md`): 0 important findings, 6 small, listed below.
- The batch 1 review and the A6 review of PR #2740 have no findings file under `reviews/` on this PC, so they were not read again for this list; it takes their findings from the results lines written for them.
- Part B's reviews: `reviews/s769-2-high.md` (1 important, fixed by reverting the accessibility change of the locked reading page; 5 small), `reviews/s769-2-medium.md` (0 findings), `reviews/s769-2-fix-medium.md` (1 important, fixed: the outdated assertion in `StoreListChangeGuardTests.cs` now asserts `CoveredView.SetHidden(ListPanel,`; 1 small, not fixed).
- Skipped #2 (`reviews/s769-2-fix-medium.md`): "summary says it hides from UI Automation, but MAUI's Windows mapper for ExcludedWithChildren is empty." - small, not promoted to important
- review read: D:/ReadTheStupidText-worktrees/reviews/s769-2-high.md findings 6/6 "The commit retry resends the commit when `readState` fails"
- review read: D:/ReadTheStupidText-worktrees/reviews/s769-2-medium.md findings 0/0 "No new findings."
- review read: D:/ReadTheStupidText-worktrees/reviews/s769-2-fix-medium.md findings 2/2 "the Dino test run fails"
- `reviews/s769-2-fix2-medium.md` (the corrected assertion and the `test-map.json` line for `CoveredViewGuardTests`): 0 findings.
- `reviews/s769-2-fix3-medium.md` (the `scan-tests-picked.test.mjs` entry for the same test class): 0 findings.
- Skipped #2 (`reviews/s769-2-high.md`): "The commit retry resends the commit" - small, not promoted; listed under *Small findings of Part B's reviews*.
- Skipped #3 (`reviews/s769-2-high.md`): "The new 200-char limit check" - small, not promoted; listed under *Small findings of Part B's reviews*.
- Skipped #4 (`reviews/s769-2-high.md`): "equals the job's 75 minutes" - small, not promoted; listed under *Small findings of Part B's reviews*.
- Skipped #5 (`reviews/s769-2-high.md`): "still read as safe" - small, not promoted; listed under *Small findings of Part B's reviews*.
- Skipped #6 (`reviews/s769-2-high.md`): "into the printed command" - small, not promoted; listed under *Small findings of Part B's reviews*.
- Skipped #2 (`reviews/s769-2-fix-medium.md`): "MAUI's Windows mapper for ExcludedWithChildren is empty" - small, not promoted; listed under *Small findings of Part B's reviews*.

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

- For `src/Dino/DinoReader.App/CLAUDE.md`: Hide a covered view from screen readers only through `CoveredView.SetHidden`; MAUI on Android never undoes `ExcludedWithChildren` when it goes back to false. (Slice 769: docs/plan/slices/769-dino-feedback-loop-2026-12-28-leftovers.md)

### README lines to lift

none

## Part B: the open small findings

- [x] B1. Take every open line of `docs/plan/small-findings.md`: fix it, or drop it with a one-line reason here (RTST-only lines are dropped). Delete each handled line from that file. Verify: no line that was open when this part started is left.

#### B1 results

Built in the cloud on 2026-12-29 (batch 1). The two lines of Slice 504 (dino-marketing) are now settled and the PC checks ran on 2026-12-29/30, see *PC checks*. Hold time read from the code: `HoldTracker.GateHold` is 1 second (Slice 767).

**Slice 768 (5)**
- fixed: `ios-no-runner.test.mjs` (the failure() assertion now reads the publish job's own text; a renamed or removed job fails, `testflight-submit-dino-mac` is in the list; the Publish step has no `if:` and no step of the job runs on `always()`).
- dropped: release-dino.yml:269 `IOS_NO_RUNNER` true when iOS is not due: it is read only inside the two steps gated on iOS due and signed (the test now holds those `if:`), so the value never matters.
- dropped: ios-no-runner.test.mjs:68 wiring test blind to a reworded gating step: the Slice 768 tests evaluate the real `if:` text for every iPhone result, so a reworded condition that changes behaviour fails them; one that does not change behaviour needs no test.

**Slice 763 (14)**
- fixed: `dino-keyboard.ps1` reads the Books tab name inside `Invoke-UiaRetry` and polls it up to 3 s (:424, :425); the lock-row failure names how many restarts passed (:419); the comments of :413, :170/:376 and :191/:188 now say what is true (first stage, not "last that restarts", 1 s hold, one aside).
- dropped: dino-keyboard.ps1:25 expected name English only: the VM runs English (tools/desktop-vm/CLAUDE.md, the alerts are matched by English text too).
- dropped: dino-keyboard.ps1:422 looks once for the lock row: `Wait-VisibleId` waits `$LockRowSeconds` (10 s) per restart, not once.
- dropped: dino-keyboard.ps1:578 a lock-row failure stops later stages: every stage of this check throws at its first failure by design (`Invoke-Stage`); running on after a failed stage would hide which one broke.
- dropped: dino-keyboard.ps1:7 header does not say the first stage replaces the `dino-launch` process: the header (line 12) now says the first stage restarts the app many times.
- dropped: lock-row-after-restart.yaml:21 and :24 no `clearState`: the first `launchApp` passes `skip-first-run` and `lang: en`, which sets the language and puts the test books on the shelf; later restarts keep both, and a `clearState` would delete what the kills are meant to test.
- dropped: lock-row-after-restart.yaml:8 `expect-log` checked once per flow: the runner reads one log per flow; a per-start marker needs a runner change, and each start also asserts the lock and the selected Books tab on screen.
- dropped: lock-row-after-restart.yaml:20 uses the `skip-first-run` hook for setup: that is its stated design (header line 2), the check is about restarts, not setup.

**Slice 767 (16)**: all fixed, comments only. "3 s hold", "3 second hold", "2 s", "hold 2 s" now say 1 s in `pass-grown-up-gate.yaml`, `store-get-gate.yaml` (:1, :65), `lock.yaml`, `dino-landscape-gate.yaml`, `dino-tablet-upright-cards-gate.yaml`, `ios-landscape-gate.yaml`, `ios-lock-gate-card.yaml`, `ios-sonos-gate.yaml`, `ios-notify-ask-unlock.yaml`, `GatePage.xaml`, `GatePage.GateSolve.cs`, `DinoKeyMap.cs`, `dino-keyboard.ps1`, `dino-settings.ps1`, `_lib.ps1`; also `src/Dino/DinoReader.App/CLAUDE.md` and `Testing/CLAUDE.md`. The note that Maestro's 3000 ms `longPressOn` falls short is gone (it does not: 1 s); the 3600 ms swipe stays.

**Slice 746 (12)**
- fixed: `CornerTabs.Rebuild` (:354) split into `BuildShape` and `ApplyFullWidthEdges`, whole blocks, same order; `ios-release-stall-spans.yaml` accepts "Hear Dino read" or "Read Pip’s line" and taps Continue only on the first (:22).
- dropped: ShelfOrderGrid.cs:89 reorder tiles 3 to 9 dp lower than the shelf: a layout difference that needs a device to measure and judge.
- dropped: GalleryPage.xaml.cs:382 other replays skip the 300 ms delay and use up tries: timing of the bounded pass retry; changing it needs a Windows device run.
- dropped: GalleryPage.xaml.cs:303 the fourth failed pass drops a handler event's replay: intended; a pass that threw is asked again by its bounded retry only, and the give-up is logged and reported (`LayoutFailed`).
- dropped: CornerTabs.cs:215 `AskTipFit` does not check the Grid's `Handler`: the tip is a child of that Grid, so a tip with a native side means the Grid has one.
- dropped: PassRetryTests.cs:236 fake page does not mirror `EndUiPass`'s streak reset: the streak rule is tested in `PassRetry` itself (lines 22 to 54); the fake only drives it.
- dropped: CornerLayoutTests.cs:216 invented rail heights: they are the mock's lock row (52) and a three-line tip (54); a measured rail would need the device.
- dropped: ios-release-stall-spans.yaml:95 3 s wait before the "no tour card" branch: it is `waitForAnimationToEnd` with a limit, which returns when the screen stops moving; a longer limit would only slow a pass.
- dropped: CornerTabs.cs:356 a running lock pulse lost when the rebuild throws: restarting the ring on a Grid that threw part-way calls the same code that may throw again; the failed build is retried by the bounded pass retry.
- dropped: CornerTabs.cs:102 a click from a replaced build is dropped but already counted: a replaced build's views are out of the tree, so only a click already in flight in the same frame can reach it.
- dropped: CornerTabsLabelFitTests.cs:12 stays green if `SizeChanged` stops fitting: it is a source-text test because CornerTabs is MAUI code the test project cannot load; the fit rule itself is tested (`LabelFit`).

**Slice 762 (8)**
- fixed: `store-listings.mjs` `mergeListings` comment names the `titles` pass and `log` (:169); a corrupt `public-name.json` says "not valid JSON" and a name over 200 characters is an error (:230, test lines added to the existing `dinoTitles` test); `titleLog` lost its aliases (:219).
- dropped: slice 762 item 1 ticked without the submission history and two dates for the reservation: a statement in a closed slice; reading the history needs Microsoft's API, which this batch never calls.
- dropped: store-submit.yml:107 single path in the sparse checkout, no test: the same job runs the script, which fails the release step with "missing publicName" when the file is not there, so it cannot go unnoticed.
- dropped: store-listings.mjs:204 (two lines) warning for a language the caller gave no title for, and prefix matching: the only caller passes both titles or none (`dinoTitles` errors on a missing one), so neither case is reachable.
- dropped: store-listings.test.mjs:360 no test with one title: the same, the caller never passes one.

**Slice 761 (3)**
- fixed: `tools-selftests.yml` `groups_to`: a crash of `groups.mjs` now ends the step red (the jobs below do not start) instead of writing an empty list.
- dropped: tools-selftests.yml:198 a trimmed space on the first or last group name: whether GitHub trims a step output is only provable in a run, which this batch must not dispatch; the value is written with its spaces and the probe that was run found a middle name.
- dropped: test-map-selftests.test.mjs:19 no test reads the `if:` of the fetch, Python, Pillow and ffmpeg steps: the file is changed by pull request #2747 and the test would be over 20 lines.

**Slice 755 (16)**
- fixed: `PagePictureSwap.Retire` also sets `ExcludedWithChildren` (the old page's words); the `Begin` comment of `PageSwap.cs` names `OnPicture`, `EndAdd` and the limit; the two-asides comment of dino-keyboard.ps1:188 is rewritten.
- dropped: PagePictureSwap `OnImage` waits for an image with no source: whether a `Source` is set when `Show` runs is not provable without a device; a guess would make a real picture swap early.
- dropped: PageSwap `OnTick` used only by tests: it carries 8 test lines of the limit rule; removing it is a cosmetic rewrite of the tests.
- dropped: an already loaded picture never counts as started (waits 300 ms, `by=limit`): the designed rule, the 8 S21 turns were `by=loaded`.
- dropped: PageSwap.cs:71 same-page redraw holds until the limit: ended normally on the device; at most 300 ms.
- dropped: PagePictureSwap.cs:53 `_layout` takes the new size when the old view is kept: no shipped path makes two small resizes in 300 ms (the finding says so).
- dropped: PageSwap.cs:58 `Classify` depends on direction: the `Far` answer is the safe swap at once.
- dropped: PageSwapTests.cs:170 and :228 and :251 test gaps for `Forget`, `Show` and a double load: `PagePictureSwap` is MAUI code the test project cannot load; a source-text test of call order would only restate the code.
- dropped: PagePictureSwap.cs:62 iOS layout pass before the swap: unconfirmed, needs a device.
- dropped: ios-read-audio.yaml:17 one `by=loaded` satisfies the marker: tightening needs a device run to learn how many lines a pass writes.
- dropped: the two "seen on Windows" and "seen on the S21" lines: observations from recordings, not defects found in code; a fix needs a wait for the first drawn frame on Windows, which needs eyes on the VM.

**Slice 753 (10)**
- fixed: `ShelfColumnsCheck.WidthProblem` takes the first positive width as the reference (:105, test added); `dino-shelf-columns.yaml` returns the phone to portrait in `onFlowComplete` (:243).
- dropped: ShelfColumns.cs:307 the 3 s timeout does not cancel the scroll-and-read, and :339 scrolls by cover height: a Debug hook; the scroll puts the list back by itself and `Combine` uses the measured distance.
- dropped: ShelfColumnsCheck.cs:135 and :121 edge distance and a short middle row: the rule judges columns and gaps; a wrapping list cannot show a short middle row, and the edge needs the page's padding, which the rule does not have.
- dropped: ShelfColumns.cs:171 inline "any"/"up"/"down"/"same", "on"/"off": a Debug-only switch next to its parser; constants would change unbuilt MAUI code for no behaviour.
- dropped: dino-shelf-columns.yaml 8 s wait, :181 steps pass if nothing was saved: flow steps that need a device run to change safely.
- dropped: ShelfNativeList.cs:89 iOS `VisibleCells` order: iOS only, needs a device.

**Slice 765 (5)**
- dropped: the hidden Back of the locked reading page stays listed to assistive technology: a first fix (`ExcludedWithChildren` on Back, view switch, transport) was reverted after review 1 (#1): `dino-playlists` proves "Back does nothing while locked" by clicking the found Back, and an excluded Back may not be found, so the proof would pass without running; whether UI Automation still finds an excluded element cannot be shown here. It needs a VM run first, then the check and the app change together.
- dropped: dino-playlists.ps1:93 `Restore-KidsShelf` does not close an open gate card and may pass the 240 s limit: needs a VM run to design.
- dropped: :72 `Find-ReadingLock` walks the whole tree: a hand-written `FindAll` by `NameProperty` is refused by `_dryrun.ps1` (use `Find-UiaExact`), and nothing breaks.
- dropped: :98 clean-up does not see the reading page without `ReadingPlaylistLine`: `ReadingBack` may also be in the tree behind the shelf, so it is no proof of the page; needs the VM.
- dropped: :108 the 30 s auto-lock in the clean-up's gate steps: adds only a clean-up note.

**Slice 760 (9)**
- fixed: `queue.mjs` doc comment moved above `runQueue` and corrected (:837); `dinoreader-ios-sim.yml` cold start says when `launchctl list` could not be read twice, not that the app crashed (:472); `lease-common.ps1`: `dumpsys battery set|unplug|reset` and `dumpsys deviceidle force-idle|unforce|enable|disable|step` count as writes (:427; no script of the repo calls them; `logcat -c` stays a read, 6 repo scripts call it under their own owner), and `cmd <service> status` is a read (:453); an asynchronous animal clip failure now reports `speech:animal_clip_play_failed` (`ReadingSession.Premade.cs`, the existing event; nothing new for the user).
- dropped: dino-store-story-language.yaml:115 and ios-store-story-language.yaml:104 flags below the blurb: scrolling to the flags would push the page's own language button out of view and break the steps after it; needs a device.
- dropped: stop-idle.ps1:25 raw adb or Maestro with no lease writes no stamp: documented (a tool that drives an emulator without a lease calls `Set-EmulatorLastUsed`); no helper can see raw calls.
- dropped: stop-idle.ps1:34 a lease taken after the second look: the take does not use the emulator mutex, so closing it changes every lease script.
- dropped: phone/common.ps1:157 a forgotten emulator is never stopped while something reads it: by design, reads count as use.

**Slice 743 part B (6)**
- fixed: `test-map.json` Info.plist line runs `dino-own` instead of `dino-tests-1` (dino-own picks `IosTestHookSchemeTests` and four more readers, checked with the program).
- dropped: dino-own-tests.mjs:267 `Shared.Windows.Tests` classes have no group: a group per class needs a Windows job of its own.
- dropped: dino-own-tests.mjs:24 `PICK_PROJECTS` repeats `PROJECTS`: `dino-own-tests` imports `test-map-areas`, which imports `ship-targets`: the cycle the finding names is real.
- dropped: test-map.json:89 extension methods named through an instance: a name match cannot see them; the scanners and `shared-guards` run anyway.
- dropped: ship-targets.mjs:337 `shared-debug-hooks` left out by name: one group, its reason is in the comment.
- dropped: test-test-targets.ps1:116 checks the command only: the picking is tested in `dino-own-tests.test.mjs`; the PowerShell self-test cannot run here.

**Slice 743 part A (11)**
- fixed: `test-targets.ps1` hands `--base $Base` (not a fixed `origin/main`) for an unreadable change (:214; the default is the same).
- dropped: ship-targets.mjs:372 `OWN_GROUPS` twice and dino-own never falling back to the whole project: the import cycle above; the owner's rule is that a Dino change runs its own tests.
- dropped: test-map-areas.mjs:201 "run by no group" can hardly fail: it is the check; it fails for a class no group and no `SCANNER_READS` entry names.
- dropped: dino-own-tests.mjs:162 `ownTests` is 33 lines: it shares five maps between its blocks; splitting needs a state object, not whole blocks.
- dropped: dino-own-tests.mjs:265 no test for a file only prints: documented in tests/CLAUDE.md.
- dropped: dino-own-tests.mjs:156 `App.cs` matches `App.csproj`: more classes, never fewer.
- dropped: dino-own-tests.mjs:218 `--unshallow` with a base with no `origin/`: `ship-targets.mjs` always passes `origin/main`.
- dropped: dino-own-tests.mjs:61 `where T : class` read as a declaration: only widens.
- dropped: dino-own-tests.mjs:277 the 8000-character split limits the printed line only: `test-targets.ps1` splits the printed lines already; a wide change fails loudly.
- dropped: test-map.mjs:789 one command line over 8000 characters: `test-map.mjs` is a byte copy of ClaudeSkills' file (`test-map-copy.test.mjs`); it is changed there.
- dropped: dino-own-tests.mjs:241 `--run` with no file exits with an error: that error is deliberate (an unfilled `{changed}`).

**Slice 710 (9)**
- fixed: `release-dino.yml` upload step has `timeout-minutes: 30` (setup 5 + upload 30 + confirm 40 = the job's 75; a hung upload fails the step, the job fails and the Mac fallback runs), with a test that fails for 45 (shown); `testflight-upload-api.mjs` sends a commit Apple did not apply again (3 more tries, same checksum; :333) and a part refused with 408 or `RequestTimeout` again (:298), tests added, one test updated (429 now 4 commits); `asc-confirm-build.mjs` no longer says "will ask again" for the one ask of `--check` (:85, test); the `rerun-no-runner.test.mjs` stray `RELEASE_JOBS.length > 0 &&` is gone; the Mac job comment says 30 minutes; `.github/CLAUDE.md` names `release-ios-marker.test.mjs` in the removal rule.
- dropped: asc-confirm-build.mjs:85 `--check` reads only `/v1/builds`: a build Apple holds but has not listed would be uploaded again, and Apple refuses a duplicate build number, so the cost is a red fallback, not a bad build.
- dropped: testflight-upload-api.mjs:368 reservation left after a failed upload: whether it blocks a later upload is unconfirmed, and finding out needs Apple's API.

**Slice 622 (6)**
- fixed: `fetch-live-audio-packs.mjs` accepts a non-empty file for an entry with no byte count and never reuses it (:43); an unknown option or a `--book` with no id is an error (:108); tests added.
- dropped: UsageCounter.cs:390 and :679 first or repeat `premade_audio` row lost on a kill during a lookup: the stamp after the lookup is the design (Slice 622 decision); changing it reorders the counter.
- dropped: LiveAudioCheck.cs:181 exit 0 with a text never compared: a book not in the live list is a new unpublished one; skipped languages are counted in the totals line.
- dropped: fetch-live-audio-packs.mjs:109 folder not checked and `check-audio --live` reads no custom folder: the cache folder is the shared default; a typo makes a new folder and the check then fails to find files.

**Slice 698 (16)**
- fixed: `StorePage.SyncCoveredPages` also excludes `TwoPaneTitle` and `MemberBadgeRow` (the title, badge and language button) under a covering page (:1493); the `ApplyTwoPaneBar` comment names the book page (:2723).
- dropped: GalleryPage.xaml.cs:1113 `LogShelfPanes` and StorePage.Panes.cs:453 `LogDuoPage` over 30 lines: Debug loggers in unbuilt MAUI code.
- dropped: GalleryPage.TourWide.cs:41 logs `[Tour] shelf gap=` outside the tour: a Debug log label.
- dropped: StorePage.AllBooks.cs:114, StorePage.Shape.cs:28, StoreCardView.cs:121, xaml:316, ReadingScreenLayout.cs:283 and :45: layout and rebuild timing that need a device to judge.
- dropped: StorePage.BookPage.cs:50 and :114 scroll positions: the same book is kept in place on purpose (the comment above `ScrollBookPageToTop`); a change needs a device.
- dropped: StorePage.xaml.cs:1930 `[StoreDuo]` log line not rewritten: a Debug log.
- dropped: StorePaneState.cs:62 the two-pane member sheet hides the left page: which pane the sheet covers is only visible on a fold-out device.
- dropped: StorePage.BookPage.cs:138 comment names a case no longer possible: the comment names the fold return and the first-book rebuild, both still there.

**Slice 504, dino-marketing (2)**
- dropped: menu dots cover cover titles on shot 6: looked at the iPhone 6.9 picture of 27 December: the round menu buttons lie over the ends of the titles because that is the app's own shelf design, the picture shows the app as it is (the iPad picture was not looked at).
- dropped: `iphone-duo-inner-captioned` has no `hi` folder: nothing uses one: `.github/scripts/asc-duo-media.json`, the list of Duo pictures sent to Apple, names 14 languages and no `hi`, for the inner and the outer set alike.

**Counts:** fixed 54, dropped 94, left 0: 54 + 94 = 148.

**Changed behaviour a user can meet (no new screen, button or choice):** the covered Store home's title and member badge row (with the language button) are hidden from screen readers under a covering page (platform property `ExcludedWithChildren`, as `StorePage` already does for the list); TalkBack users can read the Store again after a book page closes; a failed animal clip reports the existing `speech:animal_clip_play_failed` count. Nothing else: no analytics event is new; no book reading changed (`ReaderSchema.Version` unchanged).

**Built since the cloud batch (MAUI):** the cloud did not build `PagePictureSwap.cs`, `CornerTabs.cs` (split of `Rebuild`), `StorePage.xaml.cs`, `ReadingSession.Premade.cs` or `GalleryPage.xaml.cs` (comment); they are now built on Windows and Android, and on iOS by the simulator run under *PC checks*. In the cloud, core, tests and the node scripts were run: `ShelfColumnsCheckTests`, `PageSwapTests` (42 passed), the script tests of `store-listings`, `ios-no-runner`, `rerun-no-runner`, `asc-confirm-build`, `testflight-upload-api`, `fetch-live-audio-packs`, `test-map-selftests`. PowerShell: `tools/emulator/test-lease.ps1` does not run on Linux (`Start-Process -WindowStyle`), so only the changed function was run through `pwsh` (the new write and read lines give the wanted answers); `test-targets.ps1`, `dino-keyboard.ps1` and `dino-playlists.ps1` were not run here.

**Small findings of Part B's reviews (not fixed)**
- .github/scripts/testflight-upload-api.mjs:332 the commit retry can meet a 409 after a first commit that Apple applied but whose answer was lost, so a received upload is reported as failed (reviews/s769-2-high.md #2)
- .github/scripts/store-listings.mjs:230 the 200-character limit is checked for the English title only, and a `public-name.json` holding JSON `null` is called "not valid JSON" (reviews/s769-2-high.md #3)
- .github/workflows/release-dino.yml:529 setup 5 + upload 30 + confirm 40 fills the job's 75 minutes with no slack (reviews/s769-2-high.md #4)
- tools/lease-common.ps1:432 `Test-DumpsysWrites` leaves `deviceidle whitelist`, `tempwhitelist` and `battery ac|usb|status|level` as reads (reviews/s769-2-high.md #5)
- tools/test-targets.ps1:205 the `-Base` value is printed unquoted in the command (reviews/s769-2-high.md #6)
- src/Dino/DinoReader.App/CoveredView.cs:8 on Windows MAUI ignores the property, so Narrator still reads covered Store pages (reviews/s769-2-fix-medium.md #2; the comment at line 3 still names UI Automation)

**Triage of review 1** (`/root/reviews/s769-2-high.md`, 1 important, 5 small): #1 fixed by reverting the accessibility change of the locked reading page and the `dino-playlists.ps1` comment (both files equal `origin/main` again); #2 to #6 small, listed above.

**PC checks (2026-12-29/30)**
- Windows Release build passed; VM `dino-keyboard` passed, 14 restarts in 57 s showed the lock row and the selected Books tab.
- PowerShell 5.1 parse of 6 scripts: 0 errors; `test-lease.ps1` and `test-test-targets.ps1` passed in 5.1 and 7; flow lint: 11 flows, 0 findings; actionlint on the 3 changed workflows passed.
- iOS simulator, `ios-release-stall-spans.yaml` on a Release build: run 52637253805 passed.
- Android Debug build passed. Store home under a book page: FAILED first, then fixed. After the first book page closed, the Store's list stayed hidden from TalkBack (compressed screen dumps: "Free books" 1/0/0, "See all" 3/0/0 for before / book page / after). Cause: MAUI on Android writes "hide with children" for true but nothing for false. The list already had this fault before Slice 769; B1 had extended it to the title and badge row. Fix: `CoveredView.SetHidden` puts Android's value back, used for all five calls in `StorePage.SyncCoveredPages`; `CoveredViewGuardTests` keeps other code from calling the property directly. Rechecked on the emulator with two open and close rounds: 1/0/1/1 and 3/0/3/3. iOS restores the value itself (read in MAUI's source, not run on a device).
- `onFlowComplete` of `dino-shelf-columns`: shown with a short test flow using the same block: portrait after a pass and after a failed step, and still sideways without the block. The full flow `dino-shelf-columns` timed out twice at its 422 s budget with no failed step (one run ended before `landscape-reorder`).
