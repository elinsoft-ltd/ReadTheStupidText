# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

### Slice 688: Dino: a book's spoken title, ending and "now, the story" line reading-only spelling

- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:191` cast path rebuilt as `<audio folder>/../../audio-cast.json` (reviews/s688-high.md #2)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:206` `SpokenSaysIn` throws on a non-string `say` (reviews/s688-high.md #3)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:191` magic strings where constants exist (reviews/s688-high.md #4)
- `tools/dino/premade-audio/test_premade_audio.py:289` the variants test does not test its name (reviews/s688-high.md #5)
- `docs/plan/slices/688-dino-spoken-piece-reading-spelling.md:30` the "fail on main" line was unchecked; now confirmed on `origin/main` by the implement agent (reviews/s688-high.md #6)
- `tools/dino/DinoReader.BookBuilder/AudioCoverage.cs:102` an empty-string manifest `say` is reported stale (reviews/s688-medium.md #1)

### Slice 691: Dino: every touch keeps the grown-up lock open, and the Store gets 2 minutes

- src/Dino/DinoReader.Core/LockClock.cs:254 a second finger or button overwrites the remembered time (every Down replaces `_beforeTouch`) (reviews/s691-high.md #4)
- src/Dino/DinoReader.App/GrownUpMode.cs:104 `_previewOnTop` is cleared only through `ForgetPreviewPage`; Enter, Leave and Lock do not reset it (reviews/s691-high.md #5)
- src/Dino/DinoReader.App/GrownUpTouch.cs:47 the text-change mapper counts every `Text` mapping, not only typing (reviews/s691-high.md #6)
- src/Dino/DinoReader.App/Platforms/iOS/SceneDelegate.cs:92 the iOS touch watcher fails on the first finger lifted and is attached once to the window found at WillConnect (reviews/s691-high.md #7)
- src/Dino/DinoReader.App/GrownUpTouch.cs:28 `Log` builds its string in Release before the `#if DEBUG` inside it drops it (reviews/s691-high.md #8)
- src/Dino/DinoReader.App/GrownUpMode.cs:107 a reading page shown before the old preview leaves would keep the Store's time on a story; no flow reaches it (reviews/s691-medium-2.md #1)
- src/Dino/DinoReader.Core/LockClock.cs:232 coming back to the Store from UpdatePage or CloseQuestion keeps at most 30 s until the next touch (reviews/s691-medium-2.md #2)
- src/Dino/DinoReader.Core/LockClock.cs:256 a finger-up that never arrives leaves `_fingerDown` set; the worst outcome is an early lock (reviews/s691-medium-2.md #3)
- src/Dino/DinoReader.Core/LockClock.cs:229 `SetArea` clears the remembered touch even when the area is unchanged (reviews/s691-medium-2.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:82 `PointerCaptureLost` in the middle of a hold counts as an Up (reviews/s691-medium-2.md #5)
- .maestro/dino/lock-store.yaml:176 nothing proves the Part 4 tap loop lasts longer than the 20 s short time (reviews/s691-medium-3.md #1)
- .maestro/dino/lock-store.yaml:97 the scroll loops are sized by guess against 20 s (reviews/s691-medium-3.md #2)
- .maestro/dino/helpers/locks-by-itself.yaml:28 the helper cannot tell an early lock from an on-time one (reviews/s691-medium-3.md #3)
- .maestro/dino/lock-store.yaml:10 the marker `HOOK lock-seconds` also matches the `real` line (reviews/s691-medium-3.md #4)
- .maestro/dino/lock-store.yaml:213 a retry after a failure inside the reader fails with a misleading error (reviews/s691-medium-3.md #5)
- .maestro/dino/lock-store.yaml:270 on iOS a missing `left=120` marker only warns (reviews/s691-medium-3.md #6)
- .maestro/dino/lock-store.yaml:222 no wait or retry in the new flow is bounded against the 20 s short time on a very slow device (reviews/s691-medium-3.md #7)

### Slice 692: Dino: no phone notification pop-up when a story starts

- tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:65 guard scan for the notification permission has holes (four markers, only `src/Dino`, controller file skipped whole) (reviews/dino-no-play-notification-popup-high.md #3)
- src/Dino/DinoReader.App/OnboardingNotifyPage.cs:166 no test pins one `notify_ask` per answer and none for a closed page (reviews/dino-no-play-notification-popup-high.md #4)
- site/dino/privacy.html:89 "counted the same whatever the answer" then an answer-dependent count reads as a contradiction (reviews/dino-no-play-notification-popup-medium.md #1)
- .maestro/dino/ios-notify-ask-unlock.yaml (reviews/dino-no-play-notification-popup-flows-medium.md, 0 important, 5 small):
  - :107 the "no system dialog" check can't fail on iOS, which never had the play-time pop-up; `notify-ask-onboarding.yaml` on Android is the real guard.
  - :96 nothing shows that the second unlock reached the first-unlock code, so "not back at a second unlock" is weak proof.
  - :57 the menu tip after Not now is optional, and nothing asserts it stays away while the page is up.
  - :24 no clean-up when the flow fails.
  - :100 the 8 s wait isn't tied to the page's own retry loop.

### Slice 693: Dino: every new book gets its inside pictures, and the free preview works for members and in the child's language

- .github/scripts/publish-store-books.mjs:279 putMissingInside never replaces an existing bucket picture; a same-version book with a redrawn page 1-3 keeps the old one (reviews/s693-medium.md #1)
- tools/dino/prepare-story-pictures.ps1:75 Save-InsideAvailable's `continue` branch is dead (Get-SourceFiles already throws on a missing page); every normal run re-encodes pages 1-3 (reviews/s693-medium.md #5)
- .github/scripts/publish-store-books.mjs:311 a persistent 401/403/429/5xx from the live check counts as "present" with a warning only, so the run stays green (reviews/s693-medium-2.md #1)
- .github/scripts/publish-store-books.mjs:311 a 404 is read as missing, but a Worker with no `heldInside` also answers 404, so every picture would be put again each run (reviews/s693-medium-2.md #2)
- .github/scripts/publish-store-books.mjs:285 putMissingInside stops at the first failed picture of a book; the failure names only that one (reviews/s693-medium-2.md #3)
- .github/scripts/publish-store-books.mjs:273 insideExists defaults to packageExists (default `() => false`), so a caller passing none re-puts every picture (reviews/s693-medium-2.md #4)
- .github/scripts/publish-store-books.test.mjs:438 no test pins main's order (dry run sends no HEAD request or put) (reviews/s693-medium-2.md #5)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:265 leaving the page during a switch does not cancel the sound download (reviews/s693b-high.md #3; the gate's `Interrupt` on leaving later covered the cancel)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:288 every failed switch says "no internet", also for a failed pack, a 404 or an unsupported pack (reviews/s693b-high.md #4)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:214 the preview can open in a language that is not in its own language list (reviews/s693b-high.md #5)
- Part B: src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:109 a member's "Get for free" still raises `PreviewEndChoice.Buy`, counted as `preview_end_choice` "buy" (reviews/s693b-high.md #6)
- Part B: src/Dino/DinoReader.App/Reading/StoryLanguageChoice.cs:127 a preview switch still leaves the `UiUsage.Tap` and wait_shown / wait_cancelled counts (reviews/s693b-high.md #7)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:258 failure reasons are free strings and `SwitchPreviewLanguageAsync` is over 30 lines (reviews/s693b-high.md #8)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:262 the failure branch resumes a paused session without `MayStartPreviewRead` (reviews/s693b-medium-2.md #1)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:285 a non-cancel exception from `preview.OpenIn` leaves the read paused (reviews/s693b-medium-2.md #2)
- Part B: src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:272 a sheet that opens during the page rebuild leaves the page in the new language, one during the download keeps the old (reviews/s693b-medium-2.md #3)
- Part B: tests/Dino/DinoReader.Tests/FreePreviewTests.cs:347 the page wiring has no unit test, only the gate's state machine (reviews/s693b-medium-2.md #4)
- .github/workflows/tools-selftests.yml:91 `inside/` is missing from the picture-only exemption, so a pin that moves only inside pictures starts the audio checks (reviews/dino-content-6-high.md #1)
- tests/Dino/DinoReader.Tests StoreClientQuickSwitchWiringTests.TheGrownUpsOwnCancel_IsNotASwitch is a 5 ms timing test that fails under load (seen 2026-12-19 and 2026-12-20; no findings file)
- Part B: .maestro/dino/ios-preview-language.yaml:131 the first language tap still races the 7 s read (reviews/s693b-medium-3.md #2)
- Part B: .maestro/dino/ios-preview-language.yaml:159 a comment says the switch starts the read again (reviews/s693b-medium-3.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:160 "Play" after the second switch proves no read started, not "still paused" (reviews/s693b-medium-4.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:146 the "No internet" check is almost redundant (reviews/s693b-medium-5.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:8 the LIMIT comment overstates what the failed-switch check adds (reviews/s693b-medium-5.md #2)
- Part B: .maestro/dino/ios-preview-language.yaml:157 the switch back has no matching "No internet" check (reviews/s693b-medium-5.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:141 the comment "stays paused" is wrong: the switch stops the read (reviews/s693b-medium-6.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:141 no step checks the sentence is the same after a switch (reviews/s693b-medium-6.md #2)
- Part B: .maestro/dino/ios-preview-language.yaml:112 the Pause tap can still race the end sheet on a slow simulator (reviews/s693b-medium-6.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:8 no iPhone step covers a switch while playing (reviews/s693b-medium-6.md #4)
- Part B: .maestro/dino/ios-preview-language.yaml:103 the direct All books tap first had no settle wait (reviews/s693b-medium-7.md #2; 300 ms added with the fix)
- Part B: .maestro/dino/ios-preview-language.yaml:98 the short-home fix sits in one flow, not in `helpers/open-store-book.yaml` (reviews/s693b-medium-7.md #3)
- Part B: .maestro/dino/ios-preview-language.yaml:98 the All books guard is checked once with no wait (reviews/s693b-medium-7.md #4)
- Part B: .maestro/dino/ios-preview-language.yaml:112 the optional wait for All books is 10 s, was 30 s (reviews/s693b-medium-8.md #1)
- Part B: .maestro/dino/ios-preview-language.yaml:95 the two comments over the All books tap contradict each other (reviews/s693b-medium-8.md #2)

### Slice 699: The tests to run are chosen from one list of folders and files, on the PC and in CI

- Part A: Skipped #6 (`reviews/s699a-high.md`): "`.claude/test-map.json:22` `tests/Shared/Shared.Windows.Tests/**` picks `shared-windows-tests` only." - small: CI's `sharedtests` group also runs `Shared.Tests` there; `$testRules` agrees with the map; decide in part C.
- Part A: Skipped #7 (`reviews/s699a-high.md`): "`.claude/test-map.json:42-45` `worker-node` is limited to `worker/**`, `site/**` and root config files, but `site-checks.yml` has only `paths-ignore`" - small: narrower than CI on purpose (the point of the slice); a Worker test reading a file outside `worker/` and `site/` would not be picked.
- Part B: Skipped #2 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:130 a file name with a comma is split by pick" - small: only widens the selection; `pick` splits on commas and `test-map.mjs` stays a byte copy.
- Part B: Skipped #3 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-test-targets.ps1:25 the self-test hard-codes the list's commands, and CI does not run it when the list changes" - small, not promoted by the coordinator: the `tools-selftests.yml` trigger edit is part C's file, so it is decided there.
- Part B: Skipped #4 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:131 the pick-failure fallback has no self-test and is narrower than its note says" - small: the self-test half is added with finding 1; a malformed list is a real error and stays one.
- Part B: Skipped #5 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:134 a picked group with no `command` prints an empty line" - small: no such group exists today (the picked commands are now filtered for empties anyway).
- Part B: Skipped #6 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-targets.ps1:122 Windows PowerShell 5.1 reads the list and node's JSON without UTF-8" - small: all ASCII today.
- Part B: Skipped #10 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/CLAUDE.md:28 the `-Checks` sentence became a run-on rule" - small: wording only.
- Part B: Skipped #11 (`D:/ClaudeSkills-worktrees/reviews/s699b-high.md`): "tools/test-test-targets.ps1:61 a dropped self-test case: a `content/dino` book file" - small, not promoted by the coordinator: no real change set holds such a path because that folder is git-ignored since Slice 675.
- Part B: Found while running the checks (decided nothing, for part D): `content/dino/**/book.json` matches no line in `.claude/test-map.json` today because the folder is git-ignored, so an edit there picks every group - small.
- Part D: Small finding 1: The `content/dino/**` gap: no `none` line can exist (`check` fails a line that matches no tracked file), so an edit there still picks every group (see D2).
- Part D: Small finding 2: `tools/test-test-targets.ps1:33` no self-test asserts the four new add lines.
- Part D: Small finding 3: `DinoReader.Tests` does not reference `DinoReader.App`, so no test compiles the registration files; a typo in an `AddTransient` line passes the text-reading tests. Whether the App builds are chosen outside test groups (`test-targets.ps1 -Checks` prints the Dino builds) is not confirmed here.
