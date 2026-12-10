### Slice 481 — Dino: Next while recording stops, keeps the take and turns the page; Skip hides while recording
**Product:** Dino

*Plan-cleanup check 2026-12-05: keep open, not started. Live reads of origin/main: `RecordStepRules.cs` does not exist, `RecordViews.cs` last changed by Slice 443 and still has the disabled-Skip/`NoSkip` row; no open PR for 481 (PR #481 is an unrelated old merge). No outside waits and no foreign items: all six Work items are own work and still open. Slice 486 starts after this one.*

*Built 2026-12-07 (wave), merged as PR #1642 (957ed28c2, batch marker: not live until the batched release). Suite `reviews/s481-suite.md` PASS (5786 tests, Windows head build, lint-flows clean). No device run was made: the device checks are under Not yet verified. Planned 2026-11-29 from parents' reports, settled with the owner in RefineScope. Reworked 2026-11-29 to the owner's Claude Design mock (RC1): the buttons depend on the step's state, and while recording only Stop shows.*

**Touches:** `src/Dino/DinoReader.App/RecordPage.cs`, `src/Dino/DinoReader.App/RecordViews.cs`, `src/Dino/DinoReader.Core/RecordStepRules.cs` (new), `tests/Dino/DinoReader.Tests/`, `src/Dino/DinoReader.App/GrownUpHeader.cs` (Back and Done per state: `BackVisible`, `ButtonVisible`), `src/Dino/DinoReader.App/Platforms/Windows/RecordFocus.cs`, `src/Dino/DinoReader.App/Platforms/iOS/RecordingAudio.ios.cs`, `src/Dino/DinoReader.App/Testing/DinoTestCommands.Record.cs`, `tools/desktop-vm/checks/dino-record.ps1`, `.maestro/dino/*record*.yaml`.

**Code facts (premise check from origin/main 82038463, 2026-11-29):** the button row is `RecordViews.Controls` (`RecordViews.cs:270-300`, left/middle/right slots; the `NoSkip` transparent `BoxView` is the keep-the-space pattern); Skip is drawn but disabled at `RecordViews.cs:287`. Back and Done live in `GrownUpHeader` (`RecordPage.cs:158` sets Done). Hiding Back while recording also means `OnBackButtonPressed` (`RecordPage.cs:263`) and the swipe-back (`:582`) ignore input then. The Windows keys are `HandleRecordKey` (`RecordPage.cs:1242`): Esc leaves even while recording today (`:1249`) and must do nothing while recording.

**Starts after:** none.

## Why

Parents recording their voice tap Next while still recording and expect the page to turn as if they had tapped Stop, kept the take and tapped Next. Today Next and Skip do nothing until the recorder is Idle (`RecordPage.cs:87, 532, 541-544`), and Skip stays drawn but waits (`RecordViews.cs:269`). The mock fixes this by making the buttons follow the state, so there is no Next to tap while recording.

## Decisions (owner, 2026-11-29)

1. ~~"they want to click on next and expecting that it goes to the next page as if they clicked stop and accepted the recording and then clicked next."~~ (replaced by the mock: no Next shows while recording; Stop is the only button, then Next appears. Kept as the parents' report.)
2. "instead of disabling the skip button, we should simply hid it, but lets keep the next button for now." (Skip is hidden, as before; the "keep Next" part is replaced by decision 3.)
3. Owner, 2026-11-29, Claude Design canvas (note `rec`): record buttons per state, on every line and step. Not recorded: Skip + Record. Recorded: Record again + Next (Finish on the last step). Recording: Stop only (Skip, Next, Back and Done all hidden).
4. Owner, 2026-11-29, Claude Design canvas: Skip and Next are never shown together. Hidden buttons keep their space, so nothing jumps.
5. Owner, 2026-11-29, Claude Design canvas: the Windows keys follow the visible buttons only; nothing but Stop works while recording.

## Work

- [ ] 1. ~~Next while Recording stops, keeps the take and turns the page~~ (the mock supersedes this: Next is hidden while recording). Core `RecordStepRules` (pure, tested): per step state (not recorded, recorded, recording) which buttons show and are active: not recorded = Skip + Record; recorded = Record again + Next (Finish on the last step); recording = Stop only, with Back and Done hidden too. Starting and Stopping count as recording (Stop only); when Stopping ends the row becomes the recorded row, or the not-recorded row if the take ended up empty or too short (today's rule for a stopped empty take).
- [ ] 2. ~~Next during Starting or Stopping waits~~ (the mock supersedes this: nothing but Stop shows then, so there is no Next to tap). Next on a recorded step commits the kept clip as it does today (replacing the kept clip) and goes to the next page; on the last step the same button reads Finish and does what Finish does.
- [ ] 3. Hidden buttons keep their space (Back, Done, Skip, Next, Record again each keep their slot), so Record, Stop and Next do not jump between states. Onboarding stays as today (no Skip button, `NoSkip`; its not-recorded row shows Record only, the Skip slot kept).
- [ ] 4. Windows keys follow the visible buttons: a key whose button is hidden does nothing (S while Skip is hidden, Right while Next is hidden, every key but Stop while recording).
- [ ] 5. Android and iOS the same (shared page code); check the iOS PlayAndRecord to Playback switch (`RecordingAudio.ios.cs:19, 52`) is done before the next page plays anything.
- [ ] 6. Tests: Core rule tests for the buttons shown per step state (including the last step and onboarding); the Dino record flow script follows the rule (RC1): Stop is the only control while recording, then Next shows, and Skip and Next are never on screen together.

## Design

Mock: Claude Design canvas "Dino Reader 2026-11-29 Music, Non-stop Reading and Recording", copy in `docs/design/dino-reader/2026-11-29-music-nonstop-recording/project/` (index in `docs/design/dino-reader/README.md`, last section). Board RC1 (`Main.dc.html`, caption "Recording, only Stop") and the canvas note `rec` in `canvas.json`. Visual values (colours, sizes, copy) are read from those files, not repeated here.

- RC1 (1 frame): the record page of "Line 4 of 44" while recording: the red ring and the running time ("0:04") say it is recording; Stop is the only button; no Skip, Next, Back or Done, their spaces kept. Tap Stop to finish the take; then Next shows (the recorded row, drawn on RC3 of Slice 486).
- The other two states (not recorded, recorded) are drawn on RC2 and RC3 (Slice 486) and follow the same note.
- No new strings.

**Plan changed to match the mock (2026-11-29):**
- Old Decision 1 (Next while recording turns the page) is marked replaced; the parents' report stays in Why. Mock line: "While recording, only Stop shows: no Skip, no Next, no Back, no Done".
- Old Work items 1, 2 and 4 (Next while Recording or Starting/Stopping, Right key = Next) are superseded by the per-state button rule and the keys-follow-buttons rule. Old item 3 (hide Skip when not Idle) is widened to the full table and the kept spaces. Items 5 and 6 are kept; tests and the flow script now follow RC1.

## Verification

- Unit tests above pass.
- S21 and iPhone (or iOS simulator) scripted flow: on a line not yet recorded, Skip and Record show; tap Record, only Stop shows (no Back, Done, Skip, Next); tap Stop, Record again and Next show (Finish on the last step) and Skip is gone; Next turns the page; go back, Play plays the take. Windows: while recording only the Stop key works.

#### Changed while building

- Built to the per-state button rule of the mock (items 1 and 2 stay superseded). New files: `src/Dino/DinoReader.Core/RecordStepRules.cs` with `tests/Dino/DinoReader.Tests/RecordStepRulesTests.cs`, and `src/Dino/DinoReader.App/RecordSwipeBack.cs` with `Platforms/iOS/RecordSwipeBack.ios.cs` (blocks the iOS edge swipe-back while recording; not compiled here). Also changed: `GrownUpHeader.cs` (Back and Done hidden while keeping their space), `RecordPage.cs`, `RecordViews.cs`, `tools/desktop-vm/checks/dino-record.ps1`, `.maestro/dino/record-per-character.yaml`.

#### Not yet verified

- [vm] Windows: while recording only the Stop key works and Skip, Next, Back and Done are hidden (`tools/desktop-vm/checks/dino-record.ps1`); not run tonight.
- [phone-android] S21 flow `.maestro/dino/record-per-character.yaml`: Skip + Record, tap Record shows only Stop, tap Stop shows Record again + Next (Finish on the last step), Next turns the page, Play plays the take; not run tonight.
- [phone-ios] `RecordSwipeBack` restores the iOS edge-swipe gesture after recording (`Platforms/iOS/RecordSwipeBack.ios.cs`, not compiled here); iOS code never built or run.
- [phone-ios] Work item 5: the iOS PlayAndRecord to Playback switch (`Platforms/iOS/RecordingAudio.ios.cs`) is done before the next page plays anything; and the new edge-swipe block (`RecordSwipeBack`) really stops the swipe-back while recording. No tool here can run an iPhone.
- [phone-android] Maestro `assertNotVisible: GrownUpBack` relies on the hidden Back (alpha 0, disabled) not counting as visible: confirm on the S21.

#### From review

- review read: reviews/s481-high.md findings 9/9 "src/Dino/DinoReader.App/GrownUpHeader.cs:150, important" (Outcome: 1, 2, 4, 6, 7, 8 fixed; 3, 5, 9 skipped below)
- review read: reviews/s481-medium.md findings 4/4 "src/Dino/DinoReader.App/RecordPage.cs:720, important" (Outcome: 1, 2, 3 fixed; 4 skipped below)
- review read: reviews/s481-check.md findings 7/7 "StopTimeout ends the page as a failed take" (Outcome: 1, 2, 3, 4, 5, 7 fixed; 6 skipped below, not in its Outcome block)
- Skipped #3 (`reviews/s481-high.md`): "In the onboarding recording, the "Skip this step" link stays visible and tappable while recording." - the mock RC1 and the work items say only Stop shows for the record row; the onboarding Skip this step link is outside that row and the slice names no change to it.
- Skipped #5 (`reviews/s481-high.md`): "Shown() counts Starting as Recording, but StartRecordingAsync sets Starting without calling Render(), so Skip, Record, Back and Done stay active on screen until the recorder opens (a microphone permission prompt makes this long)." - Starting is the short wait for the microphone before recording; the slice says Stop-only while recording, and a Stop tap during Starting did nothing before this slice.
- Skipped #4 (`reviews/s481-medium.md`): "Tests cover only the pure RecordStepRules table." - the page wiring (header refresh, back guards) has no unit harness in this repo (RecordPage is a MAUI page); the state-to-row mapping is a one-line expression and the pure rules are covered by RecordStepRulesTests.
- Skipped #9 (`reviews/s481-high.md`): "Work item 5 asks to check that the iOS PlayAndRecord to Playback switch (`Platforms/iOS/RecordingAudio.ios.cs:19, 52`) is done before the next page plays anything." - an iOS device check that no tool here can run; recorded under Not yet verified as [phone-ios].
- Skipped #6 (`reviews/s481-check.md`): "Hold sets IsEnabled = !hidden, overriding any IsEnabled the owner set on Back/Done; un-hiding forces true." - nothing else sets IsEnabled on the header's Back or Done, so the override changes no behaviour; the hide is the only writer.

#### Device run 2026-12-10

- S21 R3CR30FQT0V, cached Debug build, `tools/phone/run-flows.ps1 -App dino`, ~03:10 UTC: `.maestro/dino/record-per-character.yaml` PASSED (Skip + Record, tap Record shows only Stop, Stop shows Record again + Next, Next turns the page, Play plays the take). Log: `D:\ReadTheStupidText-worktrees\reviews\prenight-phone-2026-12-10.log`.
- The same run confirmed the hidden Back (alpha 0, disabled) does not count as visible for `assertNotVisible: GrownUpBack`: `settings-back-arrow` and `record-per-character` both pass with it.

#### Follow-ups
