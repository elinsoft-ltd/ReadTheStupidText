# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. A new section goes below, newest first.

### Book: The North Wind and the Sun (PR #2714)

- src/Dino/DinoReader.Core/StoryEndingLine.cs:30 the spoken "that was the story of ..." and "now the story of ..." lines have wrong grammar in German, French, Italian, Portuguese and Polish when a title starts with an article ("die Geschichte von Der Nordwind"); every such book has it; the fix sets the title off after a colon and records those clips again (reviews/wind-content-high.md #1)

### Slice 768: Dino releases Android and Windows when GitHub gives no Mac to the iPhone build

- .github/workflows/release-dino.yml:269 `IOS_NO_RUNNER` is true when iOS is not due; safe today, because it is read only inside the iOS-due-and-signed branch (reviews/s768-high.md #4)
- .github/scripts/ios-no-runner.test.mjs:185 the `failure()` assertion checks nothing, and its comment is misleading (reviews/s768-medium.md #1)
- .github/scripts/ios-no-runner.test.mjs:188 a renamed or removed job is passed over without a test failure; `testflight-submit-dino-mac` is not in the list (reviews/s768-medium.md #2)
- .github/scripts/ios-no-runner.test.mjs:172 nothing asserts that the Publish step has no `if:` or that no step before it has `if: always()` (reviews/s768-medium.md #3)
- .github/scripts/ios-no-runner.test.mjs:68 the wiring test cannot see a gating step whose `if:` was reworded (reviews/s768-medium.md #4)

### Slice 763: Dino on Windows: the lock is missing from the shelf after a restart

- tools/desktop-vm/checks/dino-keyboard.ps1:424 the Books tab's Name is read once, with no wait (reviews/s763-medium-medium.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:425 the Name is read outside `Invoke-UiaRetry` (reviews/s763-medium-medium.md #2)
- tools/desktop-vm/checks/dino-keyboard.ps1:25 the expected name is English only (reviews/s763-medium-medium.md #3)
- .maestro/dino/lock-row-after-restart.yaml:21 no `clearState`, so the English name depends on the stored language (reviews/s763-flow-medium.md #2)
- .maestro/dino/lock-row-after-restart.yaml:24 no `clearState`, so an install past first run may have no test books (reviews/s763-flow-medium.md #3)
- .maestro/dino/lock-row-after-restart.yaml:8 the `expect-log` markers are checked once for the whole flow (reviews/s763-flow-medium.md #4)
- .maestro/dino/lock-row-after-restart.yaml:20 the flow uses the `skip-first-run` hook for setup (reviews/s763-flow-medium.md #5)
- tools/desktop-vm/checks/dino-keyboard.ps1:422 the stage looks once for the lock row (reviews/s763-b3-medium.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:578 a lock-row failure stops the later keyboard stages (reviews/s763-b3-medium.md #3)
- tools/desktop-vm/checks/dino-keyboard.ps1:413 "straight after setup" holds only in a single-check run (reviews/s763-b3-medium.md #4)
- tools/desktop-vm/checks/dino-keyboard.ps1:7 the header comment does not say the first stage replaces the `dino-launch` process (cloud review of 782ee0ff6 #4, PR #2753 comment)
- tools/desktop-vm/checks/dino-keyboard.ps1:419 a failure inside `Restart-Dino` or the Books tab lookup does not name the restart (reviews/s763-high.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:170 the comment's "so this stage is the last" does not follow, also line 376 (reviews/s763-high.md #2)
- tools/desktop-vm/checks/dino-keyboard.ps1:191 the comment says the gate hold is 2 s, it is 1 s (reviews/s763-high.md #3)

### Slice 767: Dino: the grown-up hold takes 1 second instead of 2

Comments only: nothing a user sees and no behaviour.

- `.maestro/dino/helpers/pass-grown-up-gate.yaml:13` comment says "3 s hold", and that Maestro's 3000 ms longPressOn falls short of it (reviews/767-high.md #1)
- `.maestro/dino/store-get-gate.yaml:1` comment says "3 s hold" (reviews/767-high.md #1)
- `.maestro/dino/store-get-gate.yaml:65` comment says "3 s hold", and that Maestro's 3000 ms longPressOn falls short of it (reviews/767-high.md #1)
- `.maestro/dino/lock.yaml:3` comment says "3 s hold" (reviews/767-high.md #1)
- `.maestro/dino/dino-landscape-gate.yaml:3` comment says "3 s hold" (reviews/767-high.md #1)
- `.maestro/dino/dino-tablet-upright-cards-gate.yaml:2` comment says "3 s hold" (reviews/767-high.md #1)
- `.maestro/dino/ios-landscape-gate.yaml:3` comment says "3 s hold" (reviews/767-high.md #1)
- `.maestro/dino/ios-lock-gate-card.yaml:2` comment says "3 s hold" (reviews/767-high.md #1)
- `src/Dino/DinoReader.App/GatePage.xaml:13` markup comment says "a 3 second hold" (reviews/767-high.md #2)
- `tools/desktop-vm/checks/dino-keyboard.ps1:188` comment says "full 2 s" (reviews/767-medium.md #1)
- `src/Dino/DinoReader.App/Testing/GatePage.GateSolve.cs:8` doc comment says "the real 2 s hold" (reviews/767-medium.md #2)
- `tools/desktop-vm/checks/dino-settings.ps1:2` header says "hold 2 s" (reviews/767-medium.md #3)
- `tools/desktop-vm/checks/_lib.ps1:406` comment says "hold 2 s" (reviews/767-medium.md #3)
- `src/Dino/DinoReader.Core/DinoKeyMap.cs:116` comment says "3 second hold" (noticed by the coordinator, in no review file)
- `.maestro/dino/ios-sonos-gate.yaml:2` comment says "3 s hold" (noticed by the docs step, in no review file)
- `.maestro/dino/ios-notify-ask-unlock.yaml:2` comment says "3 s hold" (noticed by the docs step, in no review file)

### Slice 746: Dino: small review findings held by Slice 704 parts A and C

- src/Dino/DinoReader.Core/ShelfOrderGrid.cs:89 the reorder tiles start 3 to 9 dp lower than the shelf covers they overlay, and at 225% the reorder rows are further apart than the shelf's (reviews/s746-b1-high.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:382 other replays skip the 300 ms delay and use up tries (reviews/s746-g-medium.md #1)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:303 the fourth failed pass drops a handler event's replay (reviews/s746-g-medium.md #2)
- src/Dino/DinoReader.App/CornerTabs.cs:215 `AskTipFit` no longer checks the Grid's own `Handler`, only the tip's (reviews/s746-g-medium.md #3)
- tests/Dino/DinoReader.Tests/PassRetryTests.cs:236 the fake page does not mirror `EndUiPass`'s streak reset (reviews/s746-g-medium.md #4)
- tests/Dino/DinoReader.Tests/CornerLayoutTests.cs:216 the rail heights are invented, not derived from a real rail; the 852x411 phone is near the edge (reviews/s746-b3-medium.md #3)
- .maestro/dino/ios-release-stall-spans.yaml:95 the 3 s wait before the "no tour card" branch could race a late tour card (reviews/s746-b3-medium.md #4)
- .maestro/dino/ios-release-stall-spans.yaml:22 the flow requires "Hear Dino read", the tour flow also accepts "Read Pip's line" (reviews/s746-b3-medium.md #5)
- src/Dino/DinoReader.App/CornerTabs.cs:356 a running lock pulse is lost when the rebuild throws (reviews/s746-g2-medium.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:102 a click from a replaced build is dropped but already counted (reviews/s746-g2-medium.md #2)
- tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:12 stays green if `SizeChanged` no longer fits the bar label (reviews/s746-g2-medium.md #3)
- src/Dino/DinoReader.App/CornerTabs.cs:354 `Rebuild` is about 43 lines (reviews/s746-g2-medium.md #4)

### Slice 762: Dino: the Microsoft Store's English name is still the old one

- .github/scripts/store-listings.mjs:169 the `mergeListings` comment still says Dino's `en` and `de` are kept exactly and does not describe `titles` or `log` (reviews/s762-high.md #2)
- .github/scripts/store-listings.mjs:230 a corrupt `public-name.json` is reported as "missing publicName", and neither title is length-checked (reviews/s762-high.md #3)
- .github/scripts/store-listings.mjs:219 pointless aliases `read` and `sent`, and the `Listings` lookup is repeated (reviews/s762-high.md #4)
- docs/plan/slices/762-dino-microsoft-store-english-name.md (item 1) ticked though the submission history was not read, and the name reservation is dated differently in `microsoft.md` and the probe notes (reviews/s762-high.md #5)
- .github/workflows/store-submit.yml:107 a single file path in the sparse checkout, with no test tying it to what the script reads (reviews/s762-high.md #6)
- .github/scripts/store-listings.mjs:204 a warning fires for a language the caller gave no title for (reviews/s762-medium.md #1)
- .github/scripts/store-listings.mjs:204 the warning check matches by prefix, unlike the targeting (reviews/s762-medium.md #2)
- .github/scripts/store-listings.test.mjs:360 no test with only one of the two titles (reviews/s762-medium.md #3)

### Slice 761: A changed device script runs only the GitHub tool tests that read it

- `.github/workflows/tools-selftests.yml:198` the probe showed only a middle group name matching, not the first or last of the list, so a trimmed space would skip that group silently (`reviews/761-high.md` #2)
- `.github/workflows/tools-selftests.yml:198` a crash of the step's `groups.mjs` would write an empty group list with `scope` still green, so the self-tests would be skipped silently (`reviews/761-high.md` #3)
- `.github/scripts/test-map-selftests.test.mjs:19` no test reads the `if:` of the fetch, Python, Pillow or ffmpeg steps in `tool-tests`, so a group dropped from one of them later would fail no test (`reviews/761-check.md` #1)

### Slice 755: Dino: leftovers from night 2026-12-26-0118

- tools/desktop-vm/checks/dino-keyboard.ps1:188 the comment has two bracketed asides back to back and reads badly (reviews/s755-medium.md #3)
- src/Dino/DinoReader.App/PagePictureSwap.cs `Retire` hides only the old view's root from the accessibility tree, so for up to 300 ms a screen reader can still find the old page's words (reviews/s755b3-high.md #4)
- src/Dino/DinoReader.App/PagePictureSwap.cs `OnImage` needs every found image to start loading, so an image with no source would make every turn wait 300 ms (reviews/s755b3-high.md #5)
- src/Dino/DinoReader.Core/PageSwap.cs `OnTick` is now used only by tests, the app calls `Expire` (reviews/s755b3-medium.md #1)
- src/Dino/DinoReader.App/PagePictureSwap.cs an already loaded picture never counts as started, so the swap waits the full 300 ms and ends `by=limit`; designed rule, the 8 S21 turns were all `by=loaded` (reviews/s755b3-medium.md #2)
- src/Dino/DinoReader.Core/PageSwap.cs:71 a same-page redraw after a small resize holds the old page until the 300 ms limit if the new picture never reports loading; on the device it ended normally (see Windows turn 1 under item 9) (reviews/s755b4-high.md #2)
- src/Dino/DinoReader.App/PagePictureSwap.cs:53 `_layout` takes the new card size even when the old view is kept, so two small resizes inside 300 ms can leave a small page in a much larger card; no shipped path found that makes them (reviews/s755b4-high.md #3)
- src/Dino/DinoReader.Core/PageSwap.cs:58 `Classify` measures the quarter against the old size only, so it depends on direction; the `Far` answer is the safe swap at once (reviews/s755b4-high.md #4)
- tests/Dino/DinoReader.Tests/PageSwapTests.cs:170 only the pure rules are tested: `PagePictureSwap.Forget` and the `mine`/`Classify` choice in `Show` have no test (reviews/s755b4-high.md #5)
- src/Dino/DinoReader.App/PagePictureSwap.cs:62 on iOS the swap runs before the new view has had a layout pass, so a frame could show the picture re-cropped or the card moving; unconfirmed (reviews/s755c-medium.md #1)
- .maestro/dino/ios-read-audio.yaml:17 one `by=loaded` line satisfies the marker, so turns that still wait 300 ms can pass (reviews/s755c-medium.md #2)
- tests/Dino/DinoReader.Tests/PageSwapTests.cs:228 no test fails if `Show` listens after the add again or skips `EndAdd` (reviews/s755c-medium.md #3)
- tests/Dino/DinoReader.Tests/PageSwapTests.cs:251 no test loads one picture twice while another is still waiting (reviews/s755c-medium.md #4)
- src/Dino/DinoReader.Core/PageSwap.cs:68 the comment of `Begin` does not name `OnPicture` and `EndAdd` as what ends a swap (reviews/s755c-medium.md #6)
- Seen on Windows, not a review finding: one page turn in three recordings showed an empty picture for one frame (under 95 ms; before this slice up to about 200 ms on the turns recorded). Likely cause, not proven: MAUI reports the file as loaded before WinUI has drawn it, because the new page is invisible (Opacity 0) until the swap. It would take a wait for the first drawn frame on Windows.
- Seen on the S21, not a review finding, not a page turn, by design of 9b line 3 (a mode change swaps at once): switching picture+text to picture-only shows an empty page for 2 frames (42 ms); not compared with an older build (board card slice-755/bug-mode-switch-blank)

### Slice 753: Dino: shelf covers go out of line and touch after the list changes

- src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs:307 the 3 s timeout does not cancel the scroll-and-read (reviews/s753-medium.md #1)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs:339 scrolls by the cover height, not the row pitch, and accepts any non-zero move (reviews/s753-medium.md #2)
- src/Dino/DinoReader.Core/ShelfColumnsCheck.cs:105 a first cover of width 0 makes every later cover read as differing (reviews/s753-medium.md #3)
- src/Dino/DinoReader.Core/ShelfColumnsCheck.cs:135 the distance from the list edge to a row's first cover is not checked directly (reviews/s753-medium.md #4)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.ShelfColumns.cs:171 inline literals "any"/"up"/"down"/"same" and "on"/"off" (reviews/s753-medium.md #5)
- .maestro/dino/dino-shelf-columns.yaml the 8 s wait is a fixed guess at the reorder view's build time (reviews/s753-medium-2.md #1)
- src/Dino/DinoReader.Core/ShelfColumnsCheck.cs:121 a short row in the middle of the shelf is accepted (reviews/s753-check.md #1)
- src/Dino/DinoReader.App/Testing/ShelfNativeList.cs:89 iOS frames keep `VisibleCells` order, which `SameFrames` relies on (reviews/s753-check.md #2)
- .maestro/dino/dino-shelf-columns.yaml:181 the reorder steps would still pass if nothing was saved (reviews/s753-check.md #3)
- .maestro/dino/dino-shelf-columns.yaml:243 a run that stops in the sideways half leaves the device in landscape (reviews/s753-check.md #4)

### Slice 765: Dino: three checks of the Windows VM list fail

- `tools/desktop-vm/checks/dino-playlists.ps1:93` `Restore-KidsShelf` does not close an open gate card; the worst failure path may also run past the check's 240 s limit (`reviews/765-medium.md` #2)
- `tools/desktop-vm/checks/dino-playlists.ps1:72` `Find-ReadingLock` walks the whole UI tree on every poll; a property condition would be faster, nothing breaks (`reviews/765-medium-2.md` #1)
- `tools/desktop-vm/checks/dino-playlists.ps1:98` the clean-up does not see the reading page when `ReadingPlaylistLine` is missing, so it skips Back; the check's own failure is still reported (`reviews/765-medium-2.md` #2)
- `tools/desktop-vm/checks/dino-playlists.ps1:108` a 30 s auto-lock during the clean-up's gate steps can make the Back wait throw, which adds only a clean-up note (`reviews/765-medium-2.md` #3)
- the hidden Back of the locked reading page stays listed to assistive technology (app finding from the Windows VM check, `docs/plan/slices/765-dino-vm-three-checks-fail.md`)

### Slice 760: Dino: leftovers from night 2026-12-26-1223

- `tools/dino/ios-queue/queue.mjs:837` the doc comment of `runQueue` sits above `entriesOfBranch` and still says later entries ride along (reviews/760-high.md #7)
- `.github/workflows/dinoreader-ios-sim.yml:472` when `launchctl list` hangs on both tries, the step reports that the app exited or crashed although it was never checked (reviews/760-high.md #8)
- `.maestro/dino/dino-store-story-language.yaml:115` the flags moved below the blurb, but the flow asserts `StoreBookLanguages` without scrolling; it may fail on a small phone, also `ios-store-story-language.yaml:104` (reviews/760-high.md #9)
- `tools/lease-common.ps1:427` `logcat -c`, `dumpsys battery unplug/set` and `dumpsys deviceidle force-idle` count as reads, so a non-holder can clear the holder's log or change battery and idle state (reviews/760-check.md #1)
- `tools/emulator/stop-idle.ps1:25` an emulator driven by raw `adb` or Maestro with no lease writes no stamp, so a hand-run stop-idle can stop it while in use after 45 minutes (reviews/760-check.md #2)
- `tools/lease-common.ps1:453` some harmless `cmd` reads, such as `cmd wifi status`, are refused on another owner's emulator (reviews/760-check.md #3)
- `tools/phone/common.ps1:157` a forgotten emulator is never stopped while something keeps reading it, because every adb helper call stamps it (reviews/760-check.md #4)
- `tools/emulator/stop-idle.ps1:34` a lease taken just after the second look does not block the stop (reviews/760-check.md #5)
- `src/Dino/DinoReader.App/Reading/ReadingSession.Premade.cs:185-193` an asynchronous `MediaFailed` deletes the clip and reports no fallback (found in the device check)
- `.github/scripts/ios-sim-replace.sh:120` on the replacement simulator `ios-open-book-swipe-back.yaml` failed ([run 52609518908](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52609518908)): the `open-book` launch left the app on the shelf for 120 s; the first simulator opened the book in 18 s in run 52577587012. The app was alive with no crash report. Cause not shown by the log (its app lines start after the launch). Likely: the replacement skips the cold start and the driver warm-up (Slice 748, skipped finding #6). The three flows of Slice 748's proof runs passed on a replacement.

### Slice 743: The shared code Dino is built from (part B)

- .github/scripts/dino-own-tests.mjs:267 the picked `Shared.Windows.Tests` classes have no group of their own; the whole one-class project runs in job `shared-windows` and the pick is only printed (reviews/s743b-high.md #1)
- .github/scripts/dino-own-tests.mjs:24 `PICK_PROJECTS` and `canCompileType` repeat `PROJECTS` and `canCompile` of `test-map-areas.mjs`; a circular import forbids the spread (reviews/s743b-high.md #2)
- .claude/test-map.json:89 extension methods called through an instance never name the static class, so a name match misses the test (reviews/s743b-high.md #3)
- .claude/test-map.json:110 the `Info.plist` line for `IosTestHookSchemeTests` still runs `dino-tests-1` (reviews/s743b-high.md #4)
- .github/scripts/ship-targets.mjs:337 `shared-debug-hooks` is left out of the `shared` job by name; a second Debug-only group would need the same (reviews/s743b-high.md #5)
- tools/test-test-targets.ps1:116 checks the command only, not that `SherpaVersionPinTests` is picked by it (reviews/s743b-check.md #1)

### Slice 743: A changed Dino file runs only its own tests (part A)

- .github/scripts/ship-targets.mjs:372 `OWN_GROUPS` is defined twice (also in `test-map-areas.mjs`), and `dino-own` counts as one narrow group, so a pull request touching dozens of Dino files never falls back to the whole project (reviews/s743a-high.md #5)
- .github/scripts/test-map-areas.mjs:201 the "class run by no group" check counts the rest and whole-project groups, so it can hardly fail on the real list (reviews/s743a-high.md #6)
- .github/scripts/dino-own-tests.mjs:162 `ownTests` is 33 lines, over the 3-30 line limit (reviews/s743a-high.md #7)
- .github/scripts/dino-own-tests.mjs:265 a changed Dino file with no test of its own only prints a line and the run is green; a type used only through extension methods, reflection or XAML is not found by the name match (reviews/s743a-medium.md #1)
- .github/scripts/dino-own-tests.mjs:156 `readsFile` has no end boundary, so `App.cs` also matches `App.csproj`: more classes picked than needed, never fewer (reviews/s743a-medium.md #2)
- .github/scripts/dino-own-tests.mjs:218 the `--unshallow` fetch is wrong for a `--base` with no `origin/` prefix; `ship-targets.mjs` always passes `origin/main` (reviews/s743a-medium.md #3)
- .github/scripts/dino-own-tests.mjs:61 `where T : class` followed by an identifier can be read as a type declaration, which only widens the pick (not run to confirm) (reviews/s743a-medium.md #4)
- .github/scripts/dino-own-tests.mjs:277 the 8000-character split limits the printed line only, not the inner `dotnet test` command, so a very wide change fails loudly on the PC (reviews/s743a-check.md #1)
- tools/test-targets.ps1:214 the line printed for an unreadable change (`--base origin/main`) covers committed changes only and ignores the script's own `-Base` (read from the code, not run) (reviews/s743a-check.md #2)
- .github/scripts/test-map.mjs:789 `test-map.mjs run` puts every changed file on one command line without splitting, so over about 8000 characters `cmd.exe` refuses it (reviews/s743a-check.md #3)
- .github/scripts/dino-own-tests.mjs:241 `test-map.mjs run --group dino-own` (or `shared-own`) with no changed file exits with an error instead of running nothing (read from the code, not run) (reviews/s743a-check.md #4)

### Slice 710: Dino: the TestFlight upload stops waiting for a Mac

All small, not fixed. The first is the one to fix first if the upload ever hangs.

- .github/workflows/release-dino.yml:479 the upload step has no `timeout-minutes` of its own, so a job that hits its 75-minute limit ends `cancelled` and the Mac fallback is skipped (reviews/s710-high-2.md #1)
- .github/scripts/asc-confirm-build.mjs:85 `--check` reads only `/v1/builds`, so the Mac job can upload a build Apple has but has not listed yet (reviews/s710-high-2.md #2)
- .github/scripts/testflight-upload-api.mjs:333 a commit answered 429 or 5xx that Apple did not apply is never sent again (reviews/s710-high-2.md #3)
- .github/scripts/testflight-upload-api.mjs:368 an upload that fails after the reservation stays in Apple's account; whether that blocks a later upload is not confirmed (reviews/s710-high-2.md #4)
- .github/scripts/asc-confirm-build.mjs:85 with `--check`, a failed API request is logged as "will ask again" and then "is not in App Store Connect" (reviews/s710-high-2.md #5)
- .github/scripts/testflight-upload-api.mjs:298 a part refused with a temporary 4xx (408, `400 RequestTimeout`) is not sent again (reviews/s710-high-2.md #6)
- .github/scripts/rerun-no-runner.test.mjs:314 the new test passes without any change in this diff and has a stray `RELEASE_JOBS.length > 0 &&` (reviews/s710-high-2.md #7)
- .github/workflows/release-dino.yml:601 the Mac job's comment says the confirm step waits up to 10 minutes; it waits 30 (reviews/s710-high-2.md #8)
- .github/CLAUDE.md:252 the removal rule names only the test in `ios-no-runner.test.mjs`; `release-ios-marker.test.mjs:129` also lists the fallback job (reviews/s710-high-2.md #9)

### Slice 622: Dino: pre-made voice that does not match the book's text on old app versions, and text updates that stay "behind"

- `src/Dino/DinoReader.App/UsageCounter.cs:390` a shelf book's first `premade_audio` row is stamped (seq, time, screen) after the background lookup, and a kill during the lookup loses it (reviews/622-2-high.md #1)
- `src/Dino/DinoReader.App/UsageCounter.cs:679` repeat rows now wait up to 2 s behind a pending lookup, so a suspend or kill in that window loses them (reviews/622-2-high.md #2)
- `tools/dino/DinoReader.BookBuilder/LiveAudioCheck.cs:181` `check-audio --live` can exit 0 with a book's text never compared (reviews/622-2-high.md #3)
- `.github/scripts/fetch-live-audio-packs.mjs:43` a null `bytes` in the live list makes a good file fail three times (reviews/622-2-high.md #4)
- `.github/scripts/fetch-live-audio-packs.mjs:109` the folder argument is not checked, and `check-audio --live` cannot read a custom folder (reviews/622-2-high.md #5)
- `.github/scripts/fetch-live-audio-packs.mjs:108` a mistyped `--book` silently fetches every book (reviews/622-2-high.md #6)

### Slice 504: Dino for ages 1 to 9, Apple Kids category and the iOS resubmission

- store-listings/screenshots/dino/iphone-6.9-captioned/en/store-dino-iphone-6.9-6-ages.png:1 (dino-marketing) menu dots cover book-cover titles on shot 6, iPhone and iPad (reviews/s504-dm-redraw-medium.md #1)
- store-listings/screenshots/dino/iphone-duo-inner-captioned:1 (dino-marketing) no `hi` folder (reviews/s504-dm-redraw-medium.md #2)

### Slice 698: Dino: the shop shows book titles, texts and previews in the story language (part C)

- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1113 `LogShelfPanes` is over the 30-line method limit, Debug only (reviews/rtst-698c-shelf-high.md #3)
- src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs:41 `PadTourTiles` pads the Duo shelf outside the tour but logs `[Tour] shelf gap=` (reviews/rtst-698c-shelf-high.md #4)
- src/Dino/DinoReader.App/Store/StorePage.AllBooks.cs:114 the All books first row is not rebuilt when only the two-pane width changes (reviews/rtst-698c-shelf-high.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2723 the `ApplyTwoPaneBar` comment does not name the book page among the places that hide the bar (reviews/rtst-698c-shelf-high.md #6)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:50 "See all" from a book opened from All books keeps the grid's old scroll position (reviews/rtst-698c-duofix-medium.md #2)
- src/Dino/DinoReader.App/Store/StoreCardView.cs:121 All books cards on the Duo keep the big pill, "On your shelf" can wrap (reviews/rtst-698c-device-medium.md #1)
- src/Dino/DinoReader.App/Store/StorePage.Shape.cs:28 a retry after folding back compares equal sizes and skips the rebuild (reviews/rtst-698c-device-medium.md #2)
- src/Dino/DinoReader.App/StorePage.xaml.cs:1930 the `[StoreDuo]` log line is not rewritten when a notice goes away (reviews/rtst-698c-device-medium.md #3)
- src/Dino/DinoReader.App/Store/StorePage.Panes.cs:453 `LogDuoPage` is over 30 lines (reviews/rtst-698c-device-medium.md #4)
- src/Dino/DinoReader.App/StorePage.xaml.cs:1493 the home's title, badge and language button stay reachable by a screen reader under a book page (reviews/rtst-698c-covered-medium.md #1)
- src/Dino/DinoReader.Core/StorePaneState.cs:62 the two-pane member sheet hides the visible left page from screen readers (reviews/rtst-698c-covered-medium.md #2)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:114 the same book reopened after closing keeps the right screen scrolled (reviews/rtst-698c-scroll-medium.md #1)
- src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:138 the comment names a case no longer possible (reviews/rtst-698c-scroll-medium.md #2)
- src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:283 the Duo switch row's height is not recomputed when `SettlePreviewLanguage` places the switch on its own (reviews/rtst-698c-high.md #3)
- src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:45 the empty header column leaves an 8 dp gap before the Duo preview title (reviews/rtst-698c-high.md #4)
- src/Dino/DinoReader.App/StorePage.xaml:316 `AllBooksLeft` cannot scroll, so many chips can push the first covers off screen (reviews/rtst-698c-high.md #7)
