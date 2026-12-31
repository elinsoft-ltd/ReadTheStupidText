### Slice 794 — Dino: leftovers of night 2026-12-30-0443

**Product:** Dino

*In progress (claimed).* Planned 2026-12-31. From the feedback loop (`docs/plan/notes/2026-12-30-0443-feedback-loop.md`).

**Untried:** none

**Touches:** `.github/scripts/**`, `.github/workflows/**`, `tools/**`, `worker/**`, `src/Dino/**`, `src/Shared/**`, `tests/**`, `site/dino/**`

**Analytics:** none: fixes to tooling and review leftovers, nothing new a reader sees

## Part A: found by the loop

- [x] A1. Several `build-audio` runs in one book folder fail: `FrozenReader.cs` loads every book there while `ListBook` locks only one. Verify with two parallel builds in one folder. **Cloud:** `dump-sentences` of the frozen builder loads every book folder under `source/content/dino`, while `ListBook` locked per book (key = stem), so a second book copied into that folder was read half-copied. Fix: one lock per commit folder (`FrozenReader.BookLockFile`), test `Every_book_of_one_commit_takes_the_same_lock...`. Two real parallel builds were not run here: see To check on the PC.
- [ ] A2. The `dino-onboarding-keys` flow failed once ("the voice step did not end setup in the Store"), cause not looked into (Slice 774). Find the cause; verify with repeated runs.
- [x] A3. The iOS queue script gave up on an early "not found" from GitHub (session of 2026-12-31 06:45). Check whether commit e3e6d0833 fixed it; if not, fix with a test. **Cloud:** e3e6d0833 did not fix it (its only queue file change is one test list entry). The cause was `readGh`: the first HTTP 404 on `gh run view` threw `RunGoneError` at once. Now a 404 is read again after a pause and counts as gone only when all `GH_TRIES` said so; test `a first HTTP 404 on a run just dispatched is read again`. Also closes the Part B (part N) 404 item.
- [x] A4. `site/dino/privacy.html`: check that it covers the `lock_closed` event of Slice 774 in plain words. **Cloud:** already covered in plain words: `site/dino/privacy.html:111` ("the lock closed again (after a tap on it, after buying, because the app went to the background, or because a story was opened)") and `STORE.md:880`. The details sent (`tap`, `after_buying`, `background`, `story`) match `LockVisit.cs`. No change.
- [ ] A5. Microsoft add-ons were reported unfinished for five books in run 52961659440 (Partner Center refuses the add-on list). For those sold one by one (not Dino Plus only, Slice 793), find why. No store write without the owner's ask.
- [x] A6. A device test on the real Sonos pressed Reset in the speaker's EQ (bass and treble now 0, Loudness on, old values never read). Any check that touches the real speaker reads its settings first and restores them. **Cloud:** no script in this repo drives a speaker (searched `tools/`, `worker/`, `src/Dino`), so no check to fix; the rule is written in `tools/CLAUDE.md` (read bass, treble, loudness first, restore in a `finally`, never press Reset).
- [x] A7. Store covers are blank in the test store (Slice 778; noted in Slice 757 for Android too). Find the cause on Android and iOS. **Cloud, likely cause (not confirmed on a device):** `TestStore.CoverUrlOfAsync` (`src/Dino/DinoReader.App/Testing/TestStore.cs:309`) returns null unless the store mode is `Rich` (hook `store-fake ... books=rich`, only with `downloads=ok`); in the default test store no book has a `CoverUrl`, so the Store card shows a blank cover on Android and iOS alike. It is by design (Debug flows list books without covers). The look with `books=rich` is a PC check.
- [ ] A8. The iOS build fails or warns on this PC only (`IosSystemTheme.cs`), and each session re-diagnoses it. Make the local iOS compile match CI, or record the known local-only error.
- [ ] A9. The worktree or branch `book-emperors-new-clothes` is merged but could not be deleted (two housekeeping reports, cause not shown). Find the cause and remove it.

## Part B: small review findings (moved from small-findings.md)

Fix or drop each with a reason. Lines that concern only RTST are dropped.

#### Slice 750: Dino: leftovers of the 2026-12-24-0033 night

- [ ] tools/pc-lock-check.ps1:20 the self-test switch-off is written once at load, so a self-test running over 10 minutes would then ask the real `pc-lock.mjs` (reviews/s750b-high.md #1)
- [ ] tools/emulator/common.ps1:114 `Lock-Emulator` uses `$TimeoutSeconds` for the PC-lock wait and again for the mutex wait, so a caller can wait twice that long (reviews/s750b-high.md #2)
- [ ] tools/phone/checks/_themedicon.ps1:150 `Get-IconCropBox` computes right and bottom before clamping, so a box starting off-screen loses width (reviews/s750b-high.md #3)
- [ ] tools/test-pc-lock-check.ps1 a `Start-Emulator` stub is defined and at once replaced, so it tests nothing (reviews/s750b-high.md #4)
- [ ] .github/scripts/test-map.mjs:2538 the comment line above `cloudPasses` is written twice; fix in the ClaudeSkills original (reviews/s750b-medium.md #1)
- [ ] src/Dino/DinoReader.Core/PackWait.cs:155 `_settledAt` is never cleared when a later look says Wait again, so `pack_wait` can report too few seconds in a narrow case; only an analytics figure (reviews/rtst-750g-high.md #2, reviews/rtst-750g-medium.md #3)
- [ ] src/Dino/DinoReader.App/ShelfAudioPacks.cs:783 the early stop of a visible run ends its card while the rest still downloads, and logs "finished"; needs a failed pack then an open (reviews/rtst-750g-high.md #3)
- [ ] docs/plan/unverified.md:352 still names the removed `OpenedBookAudio.DroppedBy`; left for the index pass (reviews/rtst-750g-high.md #4)
- [ ] src/Dino/DinoReader.App/ShelfAudioPacks.cs:238 `Forget` uses the ids read before the pass, so a book added meanwhile is forgotten until the page registers it again; brief (reviews/rtst-750g-high.md #5)
- [ ] tools/phone/checks/first-run-voice.ps1:44 a correct build on a very fast line is still reported FAIL; a possible false FAIL is kept over a false PASS in a hand-run check (reviews/rtst-750g-medium.md #1)
- [ ] src/Dino/DinoReader.Core/ShelfRunBook.cs:98 `NapAsync` clears `_woken` after the nap, erasing a `Wake()` that lands in between; nil in effect, the run goes on to its listing request (reviews/rtst-750g-medium.md #2)
- [ ] src/Dino/DinoReader.Core/PackWait.cs:126 `WaitedFor` reads the injectable clock with `Stopwatch.GetElapsedTime`, so a test clock must use Stopwatch ticks; matters only to tests (reviews/rtst-750g-medium.md #3)
- [ ] tools/phone/checks/pack-no-ask.ps1:104 the behind-text pattern lost its suffix and matches any book's line; a hand-run check, the next wait would then say why it failed (reviews/rtst-750g-medium.md #4)
- [ ] src/Dino/DinoReader.App/ShelfAudioPacks.cs:67 `TextChanged` plans every family language, on purpose; no defect found, a plan test would pin it (reviews/rtst-750g-medium.md #5)
- [ ] src/Dino/DinoReader.Core/ShelfAudioPlan.cs:103 a rejected pack is skipped only when the text check failed (`textBehind` null); meant, and nothing shipped reaches a loop (reviews/rtst-750g-medium-2.md #1)
- [ ] tests/Dino/DinoReader.Tests/ShelfAudioPlanTests.cs:204 the renamed test covers only the null case; the empty set is pinned in `BookTextCurrencyTests.cs` (reviews/rtst-750g-medium-2.md #2)
- [ ] src/Dino/DinoReader.App/ShelfAudioPacks.cs:757 the log line "packs planned as before" is no longer exact after a failed text check; a log line only (reviews/rtst-750g-medium-2.md #3)
- [ ] .github/scripts/changed-since-pass.mjs:258 the jobs are fetched with `per_page=100` and no paging, so a run with more than 100 job records over all attempts could lose the newest attempt and be judged from an older one; unlikely at today's job counts, guard mode only (reviews/s750k-high.md #1; reviews/s750k-high2.md #6)
- [ ] .github/scripts/test-map-selftests.test.mjs:294 the glob branch of `citedLineRefersTo` accepts a cited file inside the glob's folder (or starting with its literal) whatever the line says, so the K2 guard cannot catch drift for glob paths (reviews/s750k-high.md #2; reviews/s750k-high2.md #4)
- [ ] .github/scripts/test-map-selftests.test.mjs:10 `trackedFiles`, `pathMatches`, `fileURLToPath` and `pickingLines` may be unused after the loop was dropped (not verified by the review); a search on 2026-12-28 found all four still used (reviews/s750k-high.md #3)
- [ ] .claude/test-map.json:86 the reason on the `ios-subscription-flip.yaml` line is false: `dino-other` already runs `IosFlipBaselineGuardTests` (`Ios*` filter), so the line only adds a second run in `dino-scanners`; the K2 Closed line and the assertion at `tools/test-test-targets.ps1:123` say the same (reviews/s750k-high2.md #2)
- [ ] .claude/test-map.json:180 an interaction-model change picks `worker-node` only, not `tools-node`, which also reads the models (`tools/dino/alexa-book-names.test.mjs:35`); predates this slice (reviews/s750k-high2.md #3)
- [ ] .github/scripts/test-map-selftests.test.mjs:298 a cited line that only names the parent folder (`phone`, `emulator`, `tool`) satisfies the reader guard (reviews/s750k-high2.md #5)
- [ ] .github/scripts/changed-since-pass.test.mjs:560 the end-to-end test leaves `out-<ms>.txt` and its `.summary` in the system temp folder on every run (reviews/s750k-high2.md #7)
- [ ] src/Dino/DinoReader.App/ReadingPage.xaml.cs:478 the comment's "like the header title" holds only for previews (reviews/s750s-high.md #2)
- [ ] .maestro/dino/helpers/open-store-book.yaml:76 a title only partly on screen makes the flow scroll up and could fail; not seen (reviews/s750s-high.md #3)
- [ ] tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:457 the wiring test accepts any method group subscribed to `Changed` (reviews/s750s-high.md #4)
- [ ] tools/desktop-vm/checks/dino-store.ps1:177 Ctrl+L is sent once, with no focus wait and no retry; not seen (reviews/s750s-pc-medium.md #1)
- [ ] src/Dino/DinoReader.App/StoryCover.xaml:25 a generated Farsi or Arabic cover title is still variable Vazirmatn plus Bold (reviews/s750s-b3-medium.md #1)
- [ ] src/Dino/DinoReader.Core/UiBoldRules.cs:30 a Vazirmatn label with Cyrillic or CJK words loses its Bold attribute; inferred, no shipped case (reviews/s750s-b3-medium.md #2)
- [ ] src/Dino/DinoReader.App/ShelfHeader.cs:451 a right-to-left header title has its family written twice on every `Fit` (reviews/s750s-b3-medium.md #3)
- [ ] src/Dino/DinoReader.App/Reading/ReadingScreenLayout.cs:440 a comment gives the wrong cause for a Farsi preview header title (reviews/s750s-b4-medium.md #1)
- [ ] .maestro/dino/ios-preview-language.yaml:127 when the pause lands on page 2 the switches are made from a stopped read, not a paused one (reviews/s750s-b4c-medium.md #1)
- [ ] (part R) tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:542 the no-app-resource test checks line by line, so a call split over two lines would pass (reviews/s750r-high.md #4)
- [ ] (part R) src/Dino/DinoReader.App/ShelfHeader.cs:69 the re-fit might miss a squeezed shop button; the check pass read that the button is not squeezed (reviews/s750r-medium.md #1)
- [ ] (part R) tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:569 the `SizeChanged` hook is pinned by exact source text (reviews/s750r-medium.md #2)
- [ ] (part R) src/Dino/DinoReader.App/GalleryPage.xaml.cs:161 the shelf flag tap uses `UiUsage.Tap`, which on Settings and Playlists also counts as a grown-up tap (reviews/s750r-check.md #1)
- [ ] (part R) tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:539 the scanned shop files are a hand-written list that leaves out `StorePage.BuyCheck.cs`, `StorePage.VisitCounts.cs` and later files (reviews/s750r-check.md #2)
- [ ] (part R) .maestro/dino/helpers/open-store-book.yaml:56 `centerElement: false` may stop with the card still partly under the fixed header; not proven on a simulator (reviews/s750r-b3-medium.md #1)
- [ ] (part R) .maestro/dino/helpers/open-store-book.yaml:56 on iOS a card scrolled in from below may stop at the bottom edge; speculative (reviews/s750r-b3-medium.md #2)
- [ ] (part R) .maestro/dino/helpers/open-store-book.yaml:74 the comment on the UP scroll speaks of centring, which is now Android only (reviews/s750r-b3-medium.md #3)
- [ ] (part R) .maestro/dino/helpers/open-store-book.yaml:47 the scroll step is written twice, differing only in `centerElement` (reviews/s750r-b3-medium.md #4)
- [ ] (part P) src/Dino/DinoReader.App/OnboardingListenPage.cs:670 Enter as Continue counts the `Continue` tap before the `_left` / busy guard, so a held Enter counts once per key repeat while `ContinueAsync` acts once (reviews/s750p-high.md #2)
- [ ] (part P) tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:1 the new source-string tests prove text, not behaviour, and break on a harmless reformat (reviews/s750p-high.md #3, reviews/s750p-medium.md #1)
- [ ] (part P) tests/Dino/DinoReader.Tests/UiUsageTests.cs:157 the lazy `(?s).*?` gap is not bound to ReadIn's body, so a record in another method with the same shape would satisfy it (reviews/s750p-medium-b3.md #1)
- [ ] (part P) tests/Dino/DinoReader.Tests/UiUsageTests.cs:157 the regex skips the `_left` guard but never asserts it exists (reviews/s750p-medium-b3.md #2)
- [ ] (part P) tools/desktop-vm/checks/dino-onboarding.ps1:42 the Invoke fallback is gone, the check fails when a button has no bounds and ScrollItem is unsupported (reviews/s750p-medium-2.md #1)
- [ ] (part P) src/Dino/DinoReader.App/OnboardingVoicePage.cs:110 CapSkip measures the record button, not the wider record block (reviews/s750p-medium-2.md #3)
- [ ] (part P) tests/Dino/DinoReader.Tests/OnboardingSampleTests.cs:110 the picture test reads the JPEG as text (reviews/s750p-medium-2.md #5)
- [ ] (part P) src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:192 the repeat swallow runs before the modifier check, so held Ctrl/Alt+Enter/Space repeats are swallowed too when no text field has focus (reviews/s750p-r3-high.md #1)
- [ ] (part P) tools/desktop-vm/checks/dino-onboarding-keys.ps1:147 no baseline for the `Enter used (OnboardingVoicePage` trace line, so a stale line from an earlier run gives a false FAIL (reviews/s750p-r3-high.md #2)
- [ ] (part P) src/Dino/DinoReader.App/FirstFrameWatch.cs:43 `placed` does not say the guessed size was right, so a wrong guess still passes the Maestro flow (reviews/s750p-r3-high.md #3)
- [ ] (part P) src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:36 the first-frame marker name `story-languages` differs from the same page's `[Redesign]` marker `page=languages` (reviews/s750p-r3-high.md #4)
- [ ] (part P) src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:262 where the insets cannot be read at the first placement, two columns can still show before three (reviews/s750p-r3-check.md #1)
- [ ] (part P) src/Dino/DinoReader.App/FirstRunPage.xaml.cs:249 the `columns=` marker can come from the guess, so the flow passes even if the columns change after it (reviews/s750p-r3-check.md #2)
- [ ] (part Q) src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:70 `ShelfIsFreeAsync` is an unbounded `while (true)` that ends only when the shelf locks, and `_notifyAskOpen` stays true for the whole wait; a test or a cancellation token would make it safer (reviews/s750q-high.md #2)
- [ ] (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:59 the bare `catch` hides the real exception, so any failure reads as "no tour card" (reviews/s750q-check.md #1)
- [ ] (part Q) tests/Dino/DinoReader.Tests/TourSessionTests.cs:231 the `#if`/`#endif` balance check counts only lines starting at column 0, so an indented or mispaired directive can slip past (reviews/s750q-check.md #2)
- [ ] (part Q) src/Dino/DinoReader.Core/WindowShape.cs:150 the `ShelfOrderGrid.Fit` cref lists nine parameters and the method now has ten; harmless while Core generates no doc file (reviews/750q-2-high.md #1)
- [ ] (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:57 no Tab key is handled in the Dino code, so the Ctrl+Tab press does not exercise `TabKeyAllowed` (reviews/750q-2-high.md #2)
- [ ] (part Q) src/Dino/DinoReader.App/GalleryPage.xaml.cs:1108 the comment on `DuoReorder` is now false: it says the Reorder layer has one gap for all its columns, and `ShelfOrderGrid` now takes a fold gap (reviews/750q-2-medium.md #1)
- [ ] (part Q) src/Dino/DinoReader.App/GalleryPage.xaml.cs:1109 (pre-existing) on an unfolded Surface Duo outside the tour the Reorder cells sit off the covers; the new `FoldGap` makes it fixable (reviews/750q-2-medium.md #2)
- [ ] (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:58 the wrong-key check has no positive control, and its `$Log` parameter is unused (reviews/750q-2-medium.md #3)
- [ ] (part Q) docs/plan/slices/701-dino-onboarding-redesign.md:417 the order of question, tour and lock close is checked in unit tests only by source text; no unit test runs it (reviews/701f-high.md #4)
- [ ] (part Q) tools/desktop-vm/checks/dino-old-user-tour.ps1:5 its comment says `tour.request` has `reset` and `done` only; it also takes `step1` to `step5` and `state` (`TourHook.cs:8`). Found while writing this record, not by a review
- [ ] (part N) tools/dino/ios-queue/queue.mjs:696 `locateRun` on `main` can fall back to a run made before the dispatch and adopt a hand-made run as the batch's run (reviews/s750n-high.md #1)
- [ ] (part N) tools/dino/ios-queue/queue.mjs:649 `logFailures` is counted while a rerun attempt is starting, so a log that is not lost can give the batch up and cost another Mac run (reviews/s750n-high.md #2)
- [ ] (part N) .github/scripts/mac-preflight.mjs:25 the unsigned HEAD probe of the Cloudflare API has no confirmed status from a runner; a 403 or no answer would fail every sim and shots preflight. Three HEAD requests from this PC on 2026-12-27 each answered 400, which the probe counts as up; not tried from a GitHub runner (reviews/s750n-high.md #3)
- [ ] (part N) tools/dino/ios-queue/queue.mjs:270 the outside cause is judged per run, not per step, so a later real build or cold-start failure in that job is not answered FAIL (reviews/s750n-high.md #4)
- [ ] (part N) tools/dino/ios-queue/queue.mjs:611 the first HTTP 404 on `gh run view` gives the batch up with no retry (reviews/s750n-high.md #5)
- [ ] (part O) .github/workflows/dinoreader-ios-sim.yml:728 `UPLOAD_FAILED` is never cleared, so a failed first-try diagnosis upload fails a run whose later try passed (reviews/s750o-high.md #1)
- [ ] (part O) .github/scripts/ios-sim-store-shots.sh:733 `stop_when_first_shot_failed` says "failed twice" also for the no-time or SIM_BROKEN case, a misleading line (reviews/s750o-high.md #2)
- [ ] (part O) .github/scripts/ios-sim-duo-retry-fits.test.mjs:1 the new wiring tests only grep the workflow text (reviews/s750o-high.md #3)
- [ ] (part J) src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:44 the origin hold is cleared even when the group is empty, a latent ordering risk; no path that fires it was found (reviews/s750j-high.md #3)
- [ ] (part J) src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs:303 a Back or Esc the card ignores no longer puts the grown-up lock time back (reviews/s750j-high.md #4)
- [ ] (part J) tests/Dino/DinoReader.Tests/RateReminder/RateCardLifecycleTests.cs:29 the `expected` parameter is always true, and the popup and page checks count source text (reviews/s750j-high.md #5)
- [ ] (part J) src/Dino/DinoReader.App/Playlists/PlaylistsTab.cs:340 `DropOnAsync` reads `_dragging` later than the drop, so a new drag in that gap would be consumed (reviews/s750j-medium.md #1, reviews/s750j-b3-medium.md #1)
- [ ] (part J) tests/Dino/DinoReader.Tests/SettingsSonosPlaylistCountsTests.cs:65 the drag-token check only looks for source text (reviews/s750j-medium.md #2, reviews/s750j-b3-medium.md #2)
- [ ] (part J) src/Dino/DinoReader.Core/OnboardingLayout.cs:387 `CheckedNameSize` keeps a name that may still overflow when the checked width did not fall (reviews/s750j-b3-2-medium.md #1, reviews/s750j-b3-medium-2.md #1)
- [ ] (part J) tests/Dino/DinoReader.Tests/OnboardingLayoutTests.cs:204 one case sits on a rounding step, and the two boundary cases of `CheckedNameSize` have no test (reviews/s750j-b3-2-medium.md #2, reviews/s750j-b3-medium-2.md #2)
- [ ] (part J) src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:324 the Debug log reads `cell.Name.Text.Length` with no null guard (reviews/s750j-b3-2-medium.md #3, reviews/s750j-b3-medium-2.md #3)
- [ ] (part J) tests/Dino/DinoReader.Tests/UiScreenTrackerUsageTests.cs:40 the slow-popup test puts Shelf beneath it, the real one is CornerBooks (reviews/s750j-b4-fix-medium.md #1)
- [ ] (part J) src/Dino/DinoReader.Core/OnboardingLayout.cs:186 on a small phone held sideways long names are still very small in two columns; worked out, not measured (reviews/s750j-b4-redesign-high.md #2)
- [ ] (part M) .github/workflows/dinoreader-ios-sim.yml:1196 `log_matches` is case-sensitive with an ASCII `\w`, unlike `Test-LogMarker`; no shipped marker is affected (reviews/s750m-high.md #4)
- [ ] (part M) .github/workflows/dinoreader-ios-sim.yml:1203 the expect-log found check is a plain substring `grep -qF`, not the word-boundary matcher (reviews/s750m-high.md #5)
- [ ] (part M) .github/workflows/dinoreader-ios-sim.yml:1193 the header filter also runs over `test-hook.log` and the saved lost-simulator log, so an app line starting `Error: ` or `Log ` is dropped; no flow has such a marker (reviews/s750m-high.md #6)
- [ ] (part M) .github/workflows/dinoreader-ios-sim.yml:1222 a forbidden marker inside any expected line is not judged for any flow of the list (reviews/s750m-high.md #7)
- [ ] (part M) .maestro/dino/helpers/locks-by-itself.yaml:36 a lock that fires 4 to 8 s after the chip is seen is no longer caught here; the gap is not measured (reviews/s750m-high.md #8)
- [ ] (part M) .github/workflows/dinoreader-ios-sim.yml:1193 a `log show` header line not in the filter would count as an app line (reviews/s750m-medium.md #1)
- [ ] (part M) .github/scripts/ios-sim-expect-log.test.mjs:50 on Windows the child env may hold both `Path` and `PATH`; it works because Node keeps `PATH` (reviews/s750m-medium.md #2)
- [ ] (part I) src/Dino/DinoReader.App/RecordPage.cs:1139 for a moment after a failed save the slot is empty and `_saving` is 0, so an iOS swipe in that gap could leave with the failed take in no slot and no dialog; very narrow (reviews/s750i-high.md #3)
- [ ] (part I) src/Dino/DinoReader.App/RecordPage.cs:1481 a failed save from Undo is counted and told as a Next failure (reviews/s750i-high.md #4)
- [ ] (part I) src/Dino/DinoReader.App/RecordPage.cs:1044 a page left more than once while not visible can count one unsaved take more than once; unconfirmed on a device (reviews/s750i-high.md #5)
- [ ] (part I) src/Dino/DinoReader.App/Purchases/BuyAnswers.cs:46 two overlapping `BuyAsync` calls on Android share one `LastBuyNote`, so the first can write its note over the second's; no reachable path to overlapping Buys was found (reviews/s750i-high.md #6)
- [ ] (part I) src/Dino/DinoReader.Core/RecordSaveRules.cs:121 `OldTakeButtonsShown` is an identity function and its test repeats the body (reviews/s750i-high.md #7)
- [ ] (part I) tests/Dino/DinoReader.Tests/RecordSplitTests.cs:333 the check that replaced the inverted-condition one is still a whitespace-sensitive regex over the page's source (reviews/s750i-high.md #8)
- [ ] (part I) src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs:216 `_titleSaidAt` stays set until the next read of any kind, so a later read from sentence 0 that is not the Play after the failure skips the title (reviews/s750i-medium.md #1)
- [ ] (part I) src/Dino/DinoReader.App/RecordPage.cs:294 a window close or a pop while a queued Back still waits for `_busy` can add a second or an unprompted `back` count (reviews/s750i-medium.md #2)
- [ ] (part I) tests/Dino/DinoReader.Tests/RecordSplitTests.cs:488 the new test only looks for source strings and never runs a paused failed page 1 or the swipe (reviews/s750i-medium.md #3)
- [ ] (part I) src/Dino/DinoReader.App/Reading/ReadingSession.Recordings.cs:14 `_titleSaidAt` is a plain int written by the recording-failed callback and read elsewhere, as the neighbouring fields are (reviews/s750i-medium.md #4)
- [ ] .github/scripts/ios-sim-duo-replace.test.mjs:171 two of the 16 tests fail on a Windows checkout (CRLF workflow file, the patterns expect a bare newline); they pass on Linux, where CI runs them. Fix: turn CRLF into LF when the test reads the workflow, line 11 (reviews/s750a-a7-medium.md #1)
- [ ] .github/scripts/ios-sim-duo-replace.test.mjs:178 the `bash -e` test runs a copy of the pattern, not the workflow's own line (reviews/s750a-a7-medium.md #2)
- [ ] .github/workflows/dinoreader-ios-sim.yml:720 when the time limit cuts the replacement before it prints its udid, the loop keeps the old simulator (reviews/s750a-a7-medium.md #3)
- [ ] iPhone Duo outer picture 6, all 22 sets: the round three-dot buttons of the unlocked shelf hide part of each cover title; a raw taken in the locked state, as picture 5 is, has none (reviews/s750a-marketing-high-2.md #1)
- [ ] docs/store-listings/screenshots/captions.json:143 the Arabic and Farsi captions of picture 6 have no full stop at the end, the English has one (reviews/s750a-marketing-high-2.md #2)
- [ ] tools/emulator/store-captions.ps1:124 a language with no raw of its own for picture 3 falls back to the shared raw with no warning (reviews/s750-medium.md #1)
- [ ] tools/emulator/store-captions.ps1:106 the per-language suffix pattern takes two letters while `-Lang` accepts longer codes; no shipped language reaches it (reviews/s750-medium.md #2)
- [ ] tools/emulator/store-captions.ps1:118 `-eq` is case-insensitive, so a hand-typed upper-case `-Lang` writes to an upper-case folder (reviews/s750-medium.md #3)
- [ ] tools/emulator/store-captions.ps1:16 the header does not mention the per-language raw or that its output takes the shared name (reviews/s750-medium.md #4)
- [ ] tools/emulator/test-store-captions.ps1:46 the tests cover only the pure selector, not the main script's wiring (reviews/s750-medium.md #5)
- [ ] .github/workflows/dinoreader-ios-sim.yml:709 retries of flows 1 to 7 keep no room for the three record-language flows, so the step's time cap can cut one mid-flow (reviews/s750-b2-medium.md #1)
- [ ] the iPhone Duo `captions.json`, picture 3: the French, Ukrainian and Turkish captions use another form of "you" than the app text in the picture (reviews/s750-marketing-high.md #1)
- [ ] iPhone Duo outer picture 3, the 21 non-English sets: the book title and "Wolf" stay English (reviews/s750-marketing-high.md #2)
- [ ] iPhone Duo outer picture 3, Arabic: the app says "25 أسطر" and should say "سطرًا"; an older app text, not from this slice (reviews/s750-marketing-high.md #3)
- [ ] tools/dino/content/shared.mjs:118 `putLockBack` falls over on a filesystem that refuses hard links (EPERM) and the lock is lost; nothing shipped reaches it (reviews/s750f-high.md #1)
- [ ] tools/dino/content/shared.mjs:132 the lock-clearing race is narrowed, not closed: with three pulls at once two can believe they hold the lock (reviews/s750f-high.md #2)
- [ ] tools/dino/DinoReader.BookBuilder/BookCommands.cs:474 the whole-word regex can backtrack heavily on a long made-up chain and has no match timeout (reviews/s750f-high.md #3)
- [ ] tools/dino/DinoReader.BookBuilder/BookCommands.cs:470 the compound tail is a closed list, so a compound with a person ending is still not caught (reviews/s750f-high.md #4)
- [ ] tools/dino/DinoReader.BookBuilder/FrozenReader.cs:75 the lock kinds, folder name and bucket mask are inline literals, repeated in the tests (reviews/s750f-high.md #5)
- [ ] tools/dino/DinoReader.BookBuilder/FrozenReader.cs:74 two commits or books that share one of the 16 lock files wait for each other, and the old per-commit `.lock` files stay (reviews/s750f-high.md #6)
- [ ] tools/dino/content/shared.mjs:228 `makeReadOnlyPosix` sits between the Windows doc comment and `makeReadOnly`, so that comment reads as the wrong function's (reviews/s750f-high.md #7)
- [ ] src/Dino/DinoReader.App/AudioPackStore.cs:933 the `audio_unpack` time is now also recorded for a pack thrown away as not fitting (reviews/s750f-high.md #8)
- [ ] tools/phone/check-flow-ids.mjs:78 an id built at run time from a value never written out in the source is now reported missing; no shipped flow changes (reviews/s750f-high.md #9)
- [ ] content/dino/love-from-seagull-island/audio/ko/manifest.json:1382 a third Korean book still speaks its ending and now-story lines with a phrase-like title bare (older than part F); it needs `spoken` forms with the title quoted and followed by 라는, 2 new clips, and the book and ko pack version bumps (reviews/s750f-content-high.md #1)
- [ ] .github/workflows/dinoreader-ios-sim.yml:621 the retry reserve keeps room for flows 2 to 7 only, and since A8 the one-try sum is the whole 14400 s, so a retry can cut the record-language flows short (reviews/s750a-high.md #2)
- [ ] .github/workflows/dinoreader-ios-sim.yml:711 a `simctl list devices booted` that hangs past 20 s makes a healthy simulator count as lost (reviews/s750a-high.md #3)
- [ ] .github/workflows/dinoreader-ios-sim.yml:716 a simulator lost on the second try is replaced only before the next flow's second try, and a replacement skips the Maestro driver warm-up (reviews/s750a-high.md #4)
- [ ] .github/scripts/ios-sim-duo-replace.test.mjs:184 the replacement-time test compares literals and does not read the caps from `ios-sim-replace.sh` (reviews/s750a-high.md #5)
- [ ] .github/scripts/ios-sim-duo-record-names.sh:16 a `takeScreenshot` written another way gives fewer names, so a lost picture could pass; no shipped flow is written that way (reviews/s750a-high.md #6)
- [ ] .github/scripts/ios-sim-duo-replace.sh:23 the `mktemp` file is never removed (reviews/s750a-high.md #7)
- [ ] .github/scripts/ios-sim-duo-replace.test.mjs:171 the loop test only matches the workflow text and does not run the replacement block under `bash -e` (reviews/s750a-medium.md #2)
- [ ] .github/scripts/ios-sim-duo-replace.sh:37 a call cut off during the shelf copy prints no udid, so the loop keeps the old one while GITHUB_ENV names the new one (reviews/s750a-medium.md #3)
- [ ] .github/workflows/dinoreader-ios-sim.yml:729 after a replacement with failed packages the log says "no usable replacement simulator", and nothing marks that later flows run without the full shelf (reviews/s750a-medium.md #4)
- [ ] tools/emulator/store-captions.ps1:429 on the ring path a clock reaching below row 458 can be accepted and left on the cover; no shipped raw does this (reviews/s750a-a6-medium.md #1)
- [ ] tools/dino/promo/store/store-media.mjs:55 `stills` and `cut` still paint the whole StatusBox, which would cut the new cover's top if the preview were redone from shots taken after A1 (reviews/s750a-a6-medium.md #2)
- [ ] tools/emulator/test-store-captions.ps1:357 no test goes through `New-FramedShot` with a ring picture (reviews/s750a-a6-medium.md #3)
- [ ] src/Dino/DinoReader.App/ReadingPage.xaml:42 open, part E: held sideways, the "Reading page N" pill (`WanderPill`, centred, top margin 18) covers the first words of the caption card's first line; a layout bug older than this slice, not on part E's Touches (seen on the S21, E1)
- [ ] src/Dino/DinoReader.Core/PictureTextBook.cs:131 the `ScrollTargetFor` fallback compares the start line's unrounded top with rounded offsets; same claim as `s750e-medium-8bafab707.md` #1 under *From review* (reviews/s750e-high.md #2)
- [ ] src/Dino/DinoReader.Core/CaptionDrag.cs:99 `BeginsSideways` lets the velocity override the translation, so a mostly vertical drag with a sideways jitter at its start can begin the iOS pan as sideways (reviews/s750e-high.md #3)
- [ ] src/Dino/DinoReader.Core/PictureTextBook.cs:91 the padding wiring tests cannot catch the padding put back on the label while the same methods are still called (reviews/s750e-high.md #4)
- [ ] src/Dino/DinoReader.App/AndroidCardScroll.cs:27 `SecondFinger` is cleared only by the next window-level Down, so a late swipe answer after a two-finger touch is dropped silently (reviews/s750e-high.md #5)
- [ ] src/Dino/DinoReader.App/ReadingSurface.cs:574 the touch number is read when the recogniser answers, so an answer that arrives after the next Down carries the new number (reviews/s750e-medium.md #1)
- [ ] src/Dino/DinoReader.Core/CaptionDrag.cs:176 `sameTouch` never expires: a swipe with no Down seen would be refused from then on; no shipped path reaches it (reviews/s750e-medium.md #2)
- [ ] tests/Dino/DinoReader.Tests/PictureTextBookTests.cs:775 no test of a two-finger refusal followed by a valid swipe on a touch number (reviews/s750e-medium.md #3)
- [ ] src/Dino/DinoReader.App/ReadingSurface.cs:574 a swipe that turns nothing (first or last page) still blocks the next swipe for 200 ms on iOS and Windows (reviews/s750e-medium-8bafab707.md #2)
- [ ] src/Dino/DinoReader.App/AndroidCardScroll.cs:140 a second finger's PointerDown replaces the first finger's press, so with a thumb on the picture a card touch can follow the second finger (reviews/s750e-medium-8bafab707.md #3)
- [ ] src/Dino/DinoReader.Core/CaptionDrag.cs:34 the blank line between `SwipeLength` and `_startX` is gone (reviews/s750e-medium-8bafab707.md #4)
- [ ] src/Dino/DinoReader.App/PictureTextPages.cs:1029 at the very end of a long page with equal line boxes the fade covers 14 dp of the first visible line box; not reached on the S21, not checked on iOS or Windows (reviews/s750e-medium-device-fixes.md #1)
- [ ] src/Dino/DinoReader.App/PictureTextPages.cs:42 the fade's 4 dp soft tail reaches past the 3 dp the code treats as blank above the letters (`BlankAboveLetters`), so tall accents or Farsi marks could be faintly covered (reviews/s750e-medium-device-fixes.md #3)
- [ ] .maestro/dino/text-card-cut-lines.yaml:463 the flow still passes when every swipe turns two pages, and its comment says it would not; an `expect-no-log` for the turns 9 to 10 and 6 to 7 would catch it (reviews/s750e-medium-flow-step14.md #1)
- [ ] .maestro/dino/text-card-cut-lines.yaml:461 "a sideways swipe moved the card" means step 14's drag or fling with the phone held sideways, not a page swipe (reviews/s750e-medium-flow-step14.md #2)
- [ ] .maestro/dino/text-card-cut-lines.yaml:482 the drag and the fling write the same `page=3` marker, so one of the two missing the card goes unnoticed (reviews/s750e-medium-flow-step14.md #3)
- [ ] (part D) src/Dino/DinoReader.Core/NewBooksPush.cs:206 a kill between the two writes of a no keeps the yes (reviews/s750d-high.md #1)
- [ ] (part D) src/Dino/DinoReader.Core/NewBooksUsage.cs:31 a failed save of the shown time is swallowed with no log (reviews/s750d-high.md #2)
- [ ] (part D) src/Dino/DinoReader.Core/NewBooksPush.cs:397 that topic subscriptions go with the token is assumed, not proven (reviews/s750d-high.md #3)
- [ ] (part C) site/dino/privacy.html:44 the summary (also elinsoft-site `privacy.astro:44`) says the settings file is fetched at every start, but it is also fetched when the app comes back to the front (reviews/s750c-medium.md #1, reviews/s750c-el-high.md #4)
- [ ] (part C) site/dino/privacy.html:65 names the subscription card's links, though Slice 648 removed that card (reviews/s750c-medium.md #2)
- [ ] (part C) site/dino/privacy.html:125 the memory the phone had left is loosely worded, on iPhone it is the app's own headroom; in elinsoft-site `privacy.astro:123` the summary also does not list the new report fields (reviews/s750c-medium.md #3, reviews/s750c-el-high.md #3)
- [ ] (part C) site/dino/privacy.html:219 the permission paragraph leaves out the read-aloud foreground service, wake lock and vibrate permissions; older than part C (reviews/s750c-medium.md #4)
- [ ] (part C) site/dino/index.html:139 says the tour picks a first free book; the person taps one, and offline none shows (reviews/s750c-medium.md #5)
- [ ] (part C) site/dino/index.html:161 says the Books tab is behind the grown-ups gate, but Books is never locked and Playlists is (`CornerTabs.cs:502`, `GalleryPage.xaml.cs:2358`); older than this slice (found by reviews/s750c-uk-high.md #1)
- [ ] (part C) .github/scripts/check-elinsoft-privacy.test.mjs:41 no test covers a stalled answer body (reviews/s750c-medium.md #6)
- [ ] (part C) .github/scripts/test-map.mjs:488 the header comment names only the worktree location of the test record; fix in the ClaudeSkills original first (reviews/s750c-medium-2.md #1)
- [ ] (part C) elinsoft-site src/data/links.ts:70 the purchases row says they sit behind the gate, with no mention of the one-time store tour (reviews/s750c-el-high.md #1)
- [ ] (part C) elinsoft-site src/pages/dino/privacy.astro:64 the sentence about no links for children is stronger than the exceptions that follow it; fix the source page here first (reviews/s750c-el-high.md #2)
- [ ] (part C) elinsoft-site src/pages/dino/privacy.astro:217 says the progress notice shows, which it may not with notifications refused (reviews/s750c-el-high.md #5)
- [ ] (part C) elinsoft-site src/pages/dino/privacy.astro:140 the three exceptions omit the Sonos hand-off and the store redeem pages; older than part C (reviews/s750c-el-high.md #6)
- [ ] (part C) sirous.uk src/data/products.ts:372 one-off purchase or subscription reads as two different sets of books (reviews/s750c-uk-high.md #2)
- [ ] (part C) sirous.uk src/data/products.ts:372 says buying is behind the gate, with no mention of the one-time store tour (reviews/s750c-uk-high.md #3)
- [ ] (part C) sirous.uk src/data/products.ts:339 says ages 3 to 9 (also line 346), the app's own site says 1 to 9; older than part C (reviews/s750c-uk-high.md #4)
- [ ] (part C) sirous.uk src/data/products.ts:372 the store claims have no source inside that repo; the high review checked them against this one (reviews/s750c-uk-medium.md #1)
- [ ] (part C) sirous.uk src/data/products.ts:372 lines 372 and 403 listed different things behind the gate; the fix rewrote both, and only 372 names buying and backup (reviews/s750c-uk-medium.md #2)
- [ ] (part C) sirous.uk src/data/products.ts:372 the card text is much longer than its sibling cards (reviews/s750c-uk-medium.md #3)
- [ ] (part C) sirous.uk src/data/products.ts:339 the description reads clumsily around the free stories aside (reviews/s750c-uk-medium.md #4)
- [ ] (part D) tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:249 the source-reading helper runs into the next member for expression-bodied methods (reviews/s750d-high.md #4)
- [ ] (part T) src/Dino/DinoReader.App/OnboardingVoicePage.cs:124 two statements on one line (reviews/s750t-high-2.md #3)
- [ ] (part T) tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:90 a truncated narrator track still passes for fa/ar (reviews/s750t-medium.md #1)
- [ ] (part T) src/Dino/DinoReader.Core/LabelFit.cs:28 the 0.75 floor cuts a label longer than that with "...", as the Turkish "Çalma list..." did on the emulator (cloud review of ee1108d9, PR #2703 comment, #2)
- [ ] (part T) tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:35 `RuleDifferences` compares a reference-typed rule member other than a string collection with `Equals`, so a new translation-only language with its own instance would be reported as having a speaker parser; test noise only (cloud review of ee1108d9, PR #2703 comment, #6)
- [ ] (part L) tools/desktop-vm/checks/_lib.ps1:321 `Wait-Until` does not catch errors from its condition, so a UI Automation exception while the rail is rebuilding ends the 10 s look-again on the first look; inferred from code (reviews/s750l-pc-medium-5.md #1)
- [ ] (part L) tools/desktop-vm/checks/_lib.ps1:325 the diagnostic re-read in the `catch` is unguarded: a UI Automation error there replaces the `FAIL Enter-KidsShelf` message (reviews/s750l-pc-medium-5.md #2)
- [ ] (part L) tools/desktop-vm/checks/_lib.ps1:318 (older than this change) with no countdown chip, one look that finds the lock reading neither state still returns as if the shelf were locked (reviews/s750l-pc-medium-5.md #3)
- [ ] (part T) src/Dino/DinoReader.Core/HindiNames.cs:142 some new names still get the earlier character, as on origin/main (reviews/s750t-hindi-medium.md #5)
- [ ] (part T) src/Dino/DinoReader.Core/HindiNames.cs:171 an unlisted how-much word before a manner word (हल्का, अत्यंत मुस्कुराकर) now gets nobody (reviews/s750t-hindi-check.md #1)
- [ ] (part T) src/Dino/DinoReader.Core/HindiNames.cs:179 a place word after a sound phrase (चीं-चीं करते वहीं) is read as a new name (reviews/s750t-hindi-check.md #2)
- [ ] (part T) src/Dino/DinoReader.Core/HindiNames.cs:166 a degree word alone before the verb (खूब बोला) is still read as a new name (reviews/s750t-hindi-check.md #3)

#### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part D)

- [ ] `tests/Dino/DinoReader.Tests/ThankYouTests.cs:81` the new wiring test matches source text and passes even if the `OnModeChanged` refresh is removed (`reviews/s775d-medium-2.md` #1)
- [ ] `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs:102` the shelf is rebuilt at lock time, when the just bought book's download may not have finished; unconfirmed (`reviews/s775d-medium-2.md` #2)
- [ ] `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:76` `JustBoughtBooks` is never cleared, so every later shelf rebuild in the run puts the same books first again (`reviews/s775d-medium-2.md` #3)
- [ ] `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:303` `FillBookBlurb` and `FillBookFlags` still set the headings' visibility; only the hidden right column keeps them off a one-pane page (`reviews/s775d-medium-3.md` #3)
- [ ] `src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs:128` an `offer=` entry for an unknown book name adds nothing and the Debug hook still logs ok (`reviews/s775d-medium-3.md` #4)
- [ ] `src/Dino/DinoReader.App/StorePage.xaml:458` the "This book" card is probably about 6 dp taller than the mock for a plain price; unconfirmed (`reviews/s775d-medium-3.md` #5)
- [ ] `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:401` `PlaceBlurbInButtons` removes and inserts the blurb again on every full redraw of a phone's book page (`reviews/s775d-medium-4.md` #1)
- [ ] `src/Dino/DinoReader.App/StorePage.xaml:463` `BookBuyButton` grows by 4 and makes the "This book" card 4 taller than the mock (`reviews/s775d-medium-6.md` #2)
- [ ] `.maestro/dino/store-thank-you.yaml:163` `index: 0` on `StoryTileTitle` does not prove the first place on the shelf; the Windows check does (fixer report)
- [ ] `src/Dino/DinoReader.App/StorePage.xaml:741` on two panes the pane line draws 1 px over "Thank you!" (fixer report)

#### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part B)

- [ ] src/Dino/DinoReader.Core/BookPrice.cs:257 `AskAsync` clears `_asking` only after a narrow catch; an unlisted exception keeps the country blocked for the session. Nothing shipped throws one: `AskAsync` in `AppleOfferClient` already turns Http, IO, timeout and cancel into null, and its Uri is a constant. If a platform handler ever throws another type (for example an ObjectDisposedException in a cancel race), `GBR` stays in `_asking`, `Ask` returns early for good, and the iPhone shows the plain price until restart. Fix: `try`/`finally` around the `_asking.Remove`, and a broad catch with a `// no-fallback:` reason. (reviews/s775b-b1-high.md #1) Not fixed: small, listed only by the gate's triage. Effect if it happened: that country's offers are not asked again until the app restarts, and the plain price shows.
- [ ] src/Dino/DinoReader.Core/BookPrice.cs:244 A failed ask is stamped like an answered one, so it is not repeated for 5 minutes and a failure raises no re-read. Failure scenario: the first ask after launch times out on a weak network; the network recovers; the store page is reopened within 5 minutes; no new ask, so a running offer shows no crossed-out price until a later read. The 5-minute rule is written in the doc comment and in a test, and the safe state is StoreKit's price, so this is a choice to confirm, not wrong behaviour. Fix, if wanted: stamp `_askedAt` only on an answer, or use a 30 s back-off after a failure. (reviews/s775b-b1-high.md #2) Not fixed: small, listed only by the gate's triage. Effect: after a failed ask a running offer can stay unmarked for 5 minutes or more, with StoreKit's price shown.
- [ ] worker/apple-prices.ts:80 One stored date that matches the job's shape check but is not a calendar date (for example `2026-13-45`) makes `isoOf` throw a RangeError inside `offersOf`, so the whole country answers 500 and every book of it loses its offer. `book-prices.ts` accepts any `\d{4}-\d{2}-\d{2}` shape, so only a bad date from the price job reaches it (the job writes Apple's own dates); nothing shipped writes one. Fix: `offerFor` returns null when `whenMs` of the offer's `valid_from` or `valid_to` is NaN. (reviews/s775b-b1-high.md #3) Not fixed: small, listed only by the gate's triage. Effect if a bad date were stored: no book of that country shows an offer; StoreKit's prices still show.
- [ ] worker/apple-prices.ts:36 Kosovo is mapped from `XKX`, while this repo's own Apple country table (`worker/store-notifications/countries.ts`) writes Kosovo as `XKS`. If StoreKit's `countryCode` for Kosovo is `XKS`, `countryOf` returns null and a Kosovo buyer gets the plain price with no crossed-out price. Unconfirmed which code StoreKit gives (the job's own table `.github/scripts/book-prices-countries.mjs` also uses `XKX`, so the stored `XK` rows may exist); the effect is that one offer is not shown, never a wrong price. Fix: add `XKS: "XK"` and keep `XKX`. (reviews/s775b-b1-high.md #4) Not fixed: small, listed only by the gate's triage. Effect: if StoreKit says `XKS`, a buyer in Kosovo sees the plain price only.
- [ ] src/Dino/DinoReader.App/Purchases/AppleOfferClient.cs:43 The catch lists four exception types; `AppleOffers.Parse` and the Uri build can throw others only on input nobody ships (a constant base address, a body that already parsed as JSON). Same cause as 1; fixing 1 with a broad catch in the feed covers it, so this needs no separate change. (reviews/s775b-b1-high.md #5) Not fixed: small, listed only by the gate's triage. Effect: none on shipped input; otherwise the same as the first line.

#### Slice 732: Dino: the stores get 22 languages

- [ ] .github/scripts/asc-listing.mjs:470 no progress line while a locale uploads its pictures and waits for Apple to process them (reviews/s732-2-b1-high.md #1)
- [ ] .github/scripts/asc-listing.mjs:490 the dry run prints only the kind of change per locale, not which fields change (reviews/s732-2-b1-high.md #2)
- [ ] .github/scripts/asc-listing.mjs:368 a new version is read at once; if Apple copies its localizations late, a create gets 409 and the run stops; a rerun repairs it (reviews/s732-2-b1-high.md #3)
- [ ] .github/scripts/asc-listing.test.mjs:494 no test of a new version that inherits the live locales and pictures, a failed screenshot or a rejected upload (reviews/s732-2-b1-high.md #4)
- [ ] .github/scripts/asc-listing.mjs:527 a dry run on an app with no version at all throws a TypeError instead of a refusal (reviews/s732-2-b1-high.md #5)
- [ ] .github/scripts/asc-listing.mjs:294 read-back rests on Apple returning the same lowercase MD5; answered for the form by the read-only call under item 4, a real run is not proven (reviews/s732-2-b1-high.md #6)
- [ ] .github/scripts/asc-listing.mjs:474 old pictures are deleted before the new ones are uploaded, so an interrupted run leaves a set partly empty; a rerun repairs it (reviews/s732-2-b1-high.md #7)
- [ ] .github/scripts/asc-listing.mjs:196 git's stderr is discarded, so a read failure never names the picture or folder (reviews/s732-2-b1-high.md #8)
- [ ] .github/scripts/asc-listing.mjs:315 `en-US`, `IOS` and `AFTER_APPROVAL` are inline strings, not named constants (reviews/s732-2-b1-high.md #9)
- [ ] .github/scripts/test-map-selftests.test.mjs:101 the `test-map.mjs` citation points at an error message, not the line that reads the script (reviews/s732-2-check2-medium.md #1)
- [ ] .github/scripts/test-map-selftests.test.mjs:120 the `path-length.ps1` citation points at a comment, one line above the load (reviews/s732-2-check2-medium.md #2)
- [ ] .github/scripts/test-map-selftests.test.mjs:205 the `lint-flows.ps1` citation points at the step's `if:` line, one above the command (reviews/s732-2-check2-medium.md #3)

#### Slice 774: Dino: the lock asks once per visit, with a multiplication in words

- [ ] src/Dino/DinoReader.App/Reading/PlaylistReading.cs:129 playlist next and previous lock the shelf (reviews/s774a-high.md #4)
- [ ] src/Dino/DinoReader.App/GrownUpMode.cs:36 a forced-update takeover is counted as `lock_closed` `background` (reviews/s774a-high.md #5)
- [ ] src/Dino/DinoReader.App/GrownUpMode.cs:43 `Background()` repeats `LockVisit.Background()` (reviews/s774a-high.md #6)
- [ ] src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:176 comments still name the lock timer and lock hold (reviews/s774a-medium.md #6)
- [ ] docs/analytics/events.md:86 `lock_closed` has no line in `site/dino/privacy.html` or `STORE.md` (reviews/s774a-high.md #8)
- [ ] src/Dino/DinoReader.App/CornerTabs.cs:414 missing space (reviews/s774a-high.md #9)
- [ ] src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:200 the guard also wraps the store call for a dismissed card (reviews/s774a-medium.md #3)
- [ ] tests/Dino/DinoReader.Tests/UiUsageLockWiringTests.cs:15 deny-list words are raw substrings (reviews/s774a-medium.md #4)
- [ ] src/Dino/DinoReader.App/App.xaml.cs:124 a recreated Android activity skips the late-sheet check (reviews/s774a-b3-medium.md #1)
- [ ] src/Dino/DinoReader.App/GalleryPage.xaml.cs:510 a failed shelf refresh delays a story's "Locked." (reviews/s774a-b3-medium.md #2)
- [ ] src/Dino/DinoReader.Core/LockVisit.cs:57 the 5 second wall-clock grace is unconfirmed (reviews/s774a-b3-medium.md #3)
- [ ] src/Dino/DinoReader.App/ScreenReader.cs:31 only two exact Samsung accessibility service ids are known (reviews/s774b-medium-2.md #1)
- [ ] src/Dino/DinoReader.App/GatePage.xaml.cs:824 wrong tries are unlimited (reviews/s774b-high.md #3)
- [ ] src/Dino/DinoReader.Core/GateOrigin.cs:13 `store_tab`, `settings_tab` and `playlists_tab` are in the policy, but no code sends them (reviews/s774b-high.md #4)
- [ ] src/Dino/DinoReader.Core/LockVisit.cs:10 the `lock_closed` detail `after_buying` is listed, but no app code sends it yet (not in a review file; see part A's open choice 2)
- [ ] src/Dino/DinoReader.App/Resources/Strings/Features/Gate.fr.resx:7 the French question has a normal space before "?" (reviews/s774b-high.md #5)
- [ ] src/Dino/DinoReader.App/GatePage.xaml.cs:209 on an open foldable every gap between the pad's columns is as wide as the crease gap (reviews/s774b-high.md #6)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:243 a digit character typed with Ctrl or AltGr held goes into the answer (reviews/s774b-high.md #7)
- [ ] src/Dino/DinoReader.App/GatePage.xaml.cs:472 `gate_left` also counts leaving at the hold step (not in a review file)
- [ ] src/Dino/DinoReader.App/App.xaml.cs:104 "went to the background" in the privacy text also covers a new window and the update page (not in a review file; the update page is also in part A's small findings)
- [ ] src/Dino/DinoReader.App/GatePage.xaml.cs:821 the direction set repeats what `TextFlowHandlers` already does (reviews/s774b-medium.md #1)
- [ ] src/Dino/DinoReader.App/GatePage.xaml.cs:821 a page-set direction could go stale after a later direct text write; none exists today (reviews/s774b-medium.md #2)
- [ ] src/Dino/DinoReader.App/GatePage.xaml.cs:281 on the short card a right-to-left question aligns right while the English title stays left (reviews/s774b-medium.md #3)
- [ ] tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs:138 the direction test only matches source text (reviews/s774b-medium.md #4)
- [ ] tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs:105 the switch-control asserts check source text, not behaviour (reviews/s774b-medium-2.md #2)

#### Slice 729: Dino: build the iOS app with Xcode 27.3

- [ ] .maestro/dino/leave-book-stops-read.yaml:50 this flow, `default-view-per-book.yaml` and `ios-leave-book-stops-read.yaml` still open the locked `good-enough` (reviews/s729-high.md #1)
- [ ] .github/workflows/dinoreader-windows.yml:300 the NuGet cache key holds neither the SDK version nor the workload set, so the new runtime packs are never saved (reviews/s729-high.md #2)
- [ ] .github/workflows/dinoreader-windows.yml:186 the comment says `SDK_VERSION` and `WORKLOAD_SET` "must match each other", but they are now 11.0.101 and 11.0.101.2 (reviews/s729-high.md #3)
- [ ] src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs:28 the value is light until a scene connects, so a dark cold launch is to be confirmed on a device (reviews/s729-b3-medium.md #1)
- [ ] src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs:28 the cached style is used after the last scene is gone (reviews/s729-b3-medium.md #2)
- [ ] tools/cloud/ensure-dotnet.sh:57 relies on the ascending order of `--list-sdks`; an image below the floor gives a misleading error (reviews/s729-b3-medium.md #4)

#### Slice 782: Dino: the spoken "story of" lines have wrong grammar in five languages

- [ ] .claude/skills/add-dino-language/SKILL.md:20 still names the deleted `FlavourWords` ("nothing reads `FlavourWords`") (noted while building; also in reviews/s782-high.md, checked list)
- [ ] docs/plan/slices/782-dino-story-of-lines-grammar.md:7 Touches lists `ReaderSchemaTests.cs`, which this slice does not edit (reviews/s782-medium.md #2)
- [ ] src/Dino/DinoReader.Core/StoryEndingLine.cs:79 a title ending in "!" or "?" gives "?."; older than this slice, every language (reviews/s782-medium.md #3)
- [ ] tools/dino/DinoReader.BookBuilder/FrozenReader.cs:298 the missed-line output names no book, language or reader (reviews/s782-high.md #1)
- [ ] tools/dino/DinoReader.BookBuilder/FrozenReader.cs:175 the total for a reader without the language leaves out the spoken lines (reviews/s782-high.md #2)
- [ ] tests/Dino/DinoReader.Tests/FrozenReaderSpokenTests.cs:50 only the `ending` line is tested, not `nowStory` or `title` (reviews/s782-high.md #3)
- [ ] destination-seagull-island/audio/pt/manifest.json:1480 (and pl, in dino-content) a title with its own colon gives two colons in both story-of lines; worth one listen (reviews/s782-content-high.md #1)
- [ ] .maestro/dino/reading-sound-getting.yaml:23 sends `skip-first-run` with no wait for the first-run screen; may flake (reviews/s782-check.md #1)
- [ ] .github/workflows/tools-selftests.yml:212 the `lock` flag is read from `files-audio-alignment.txt` (files changed since that job last passed), but the job starts on the expanded list and `check-audio-record.mjs` compares with the pull request's base; so a second push that leaves `content.lock` alone, while another job's list still names it, starts the job without its `npm ci` and it fails (run 52803161309, 2026-12-30). The push after a failure takes the whole pull request again. Fix: always install, or set the flag from the pull request's own diff (found while shipping, cause read from the workflow)

#### Slice 764: Dino on Windows: one window however often it is started, and a start that is not slow

- [ ] src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:71 the redirect result is never read; a hung first copy makes later starts end silently (reviews/s764-high.md #2)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:124 the window is read only from `Window.Created`, with no `HandlerChanged` fallback (reviews/s764-high.md #3)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:90 two starts at once after a crash can open two windows (reviews/s764-high.md #4)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:137 a start between the close and `Window.Destroying` opens no window (reviews/s764-high.md #5)
- [ ] src/Dino/DinoReader.App/StartTimeWatch.cs:32 local times, so a clock change moves the count; the handler stays subscribed (reviews/s764-high.md #6)
- [ ] tools/desktop-vm/checks/dino-force-end.ps1:136 the check can pass without the second start reaching the app (reviews/s764-medium.md #2)
- [ ] tools/desktop-vm/checks/dino-force-end.ps1:12 wording left from the two-copies behaviour (reviews/s764-medium.md #3)
- [ ] tools/desktop-vm/_common.ps1:413 the desktop wait returns at first sight of the shell, while logon work may still run (reviews/s764-medium-2.md #1)
- [ ] tools/desktop-vm/_common.ps1:411 the desktop wait prints nothing (reviews/s764-medium-2.md #2)
- [ ] tools/desktop-vm/_common.ps1:417 a timeout with no screenshot ends in an empty `screen:` (reviews/s764-medium-2.md #3)
- [ ] src/Dino/DinoReader.App/StartTimeWatch.cs:22 the picture detail is read before `Close()`, a narrow race (reviews/s764-item6-medium.md #1)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:134 nothing checks that the picture is visible, takes no focus and sits under the app's window (reviews/s764-item6-high.md #2)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:35 the picture mutex and the single-instance key are claimed separately (reviews/s764-item6-high.md #3)
- [ ] src/Dino/DinoReader.App/App.xaml.cs:113 a root page replaced before its first layout leaves the picture up to 60 s (reviews/s764-item6-high.md #4)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:113 the window class has no cursor (reviews/s764-item6-high.md #5)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:236 a throw inside the `Canvas` constructor leaks its GDI+ objects until the process ends (reviews/s764-item6-high.md #6)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:409 the P/Invoke declarations were written with no documentation lookup (reviews/s764-item6-high.md #7)

#### Slice 783: Dino: the Microsoft Store takes the listing texts, and a refused update says why

- [ ] `.github/workflows/store-submit.yml:287` The publish output is printed only after `msstore publish` exits, so a stall that hits the step's 40-minute limit (or a cancel) leaves no output and no reason in the log (reviews/s783-b1-high.md #2)
- [ ] Partly fixed by the redesign: no line is dropped after an address; when the address ends at a line end the next line loses its first word, so a one-word line such as `Error!` there is still emptied (reviews/s783-b1-high.md #4)
- [ ] `.github/workflows/store-submit.yml:340` A transient 5xx on the `full` update is treated like a content refusal, so the release can send less text (reviews/s783-b1-high.md #5)
- [ ] `.github/workflows/store-submit.yml:361` `text_note` can hold an exception message and is not passed through `msstore-output.mjs clean` (reviews/s783-b1-medium.md #3)
- [ ] Accepted by the redesign: by its one model an address never holds a quote, so a quote ends it; the reviewer's made-up input (a line cut right after a closing quote) still prints the next line (reviews/s783-b1-medium.md #4)
- [ ] `.github/scripts/msstore-output.mjs:64` Short fragments of a wrapped access token still reach the log; not confirmed that `msstore -v` prints a token at all (reviews/s783-b1-redesign.md #1)
- [ ] `.github/scripts/msstore-output.mjs:31` A secret in backslash-escaped JSON is not removed (reviews/s783-b1-redesign.md #2)
- [ ] `.github/scripts/msstore-output.mjs:47` A lone carriage return is not treated as a line break (reviews/s783-b1-redesign.md #3)
- [ ] `.github/scripts/msstore-output.mjs:23` A line ending in the word `HTTP` makes the next line lose its first word (reviews/s783-b1-redesign.md #4)
- [ ] `.github/scripts/msstore-output.mjs:29` A reason loses a word or a target where no secret is present (reviews/s783-b1-redesign.md #5)

#### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part C)

- [ ] src/Dino/DinoReader.App/GalleryPage.xaml.cs:2314 `LockedShelfKey` looks only at locked copies, so a lapsed plan or a purchase can leave a store tile with its old tap result until the next appearing or lock change (reviews/s775c-high.md #2)
- [ ] src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:55 `ShelfBooks.Build` gets no `justBought`, so the app passes no bought ids (reviews/s775c-high.md #3)
- [ ] src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:201 a free store book not on the phone downloads on a child's tap, outside `_busy`, with no cellular check, and a failure says nothing (reviews/s775c-high.md #5)
- [ ] src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:64 `ClearJustArrived` keeps `_handedBookId` and the hand-off, so an old book's page can open after a later unlock (reviews/s775c-high.md #6)
- [ ] src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:40 `ChildShelfTiles` is over 30 lines (reviews/s775c-high.md #7)
- [ ] src/Dino/DinoReader.App/GalleryPage.xaml:89 a screen reader cannot tell that a book only previews: the lock mark is hidden from it and the cover's name says only "New" (reviews/s775c-high.md #8)
- [ ] src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:88 a cover fetch that keeps failing is retried in every build and takes budget before later books (reviews/s775c-medium.md #2)
- [ ] tests/Dino/DinoReader.Tests/LockedScreenTests.cs:164 the cover-budget test reads source wording, not behaviour (reviews/s775c-medium.md #3)
- [ ] src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:390 the quiet link's lock is the app's own, not the board's stroke (reviews/s775c-b3-medium-2.md #1)
- [ ] src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:353 whether a long translation wraps in the icon row is not proven (reviews/s775c-b3-medium-2.md #2)
- [ ] .maestro/dino/store-preview.yaml:116 the short preview can end by itself before Pause is tapped (reviews/s775c-b3-medium-2.md #3)
- [ ] tools/desktop-vm/checks/dino-store.ps1:384 the sells-nothing check scans the whole window, not only the pop-up (reviews/s775c-b3-medium-2.md #4)
- [ ] src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:176 the end page stays inside the safe area, so the S21 shows a dark status-bar strip above the picture (reviews/s775c-b3-medium-2.md #5)
- [ ] src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:83 the end page has no close control, so an iPhone leaves it only by the two choices or the edge swipe (reviews/s775c-b3-medium-2.md #9)
- [ ] src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:119 a reopen after a turn or resize can log the old shape, Debug only (reviews/s775c-b4-medium.md #1)
- [ ] .maestro/dino/shelf-new-books.yaml:7 the `[Preview] end sheet shape=page` log step was removed because the first opening used to log before the view had a size; the app now logs once it has a size, so the line could return, and `store-preview` covers the page shape (reviews/s775c-b4-medium.md #2)
- [ ] src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:318 `NewPageCover` copies the cover-frame code of `PictureTextPages.PreviewCoverPicture` (reviews/s775c-b4-medium.md #4)

#### Slice 778: Dino: the tour after setup has two stops and ends on the locked shelf

- [ ] src/Dino/DinoReader.App/GalleryPage.xaml.cs:2860 a throwing `ToggleLockAsync` after "done" leaves the shelf unlocked until the next start (reviews/s778-high.md #2)
- [ ] src/Dino/DinoReader.App/Resources/Strings/Features/TourWide.resx:10 the stop-2 hint "Tap ⋮ to try it." was not compared with the board (reviews/s778-high.md #3)
- [ ] tools/desktop-vm/checks/_lib.ps1:243 an unused variable and helper of the deleted stops, and comments that still say "five-step tour" (reviews/s778-high.md #4)
- [ ] tests/Dino/DinoReader.Tests/TourSessionTests.cs:223 the "no done count" test reads only a 260-character window (reviews/s778-high.md #6)
- [ ] .maestro/dino/ios-onboarding-tour.yaml:63 both iOS flows pick the free card by position with no title check (reviews/s778-medium-2.md #2)
- [ ] .maestro/dino/ios-fold-onboarding-tour.yaml:53 the comment speaks of a restart this flow never does (reviews/s778-medium-2.md #3)
- [ ] src/Dino/DinoReader.App/Tour/StorePage.Tour.cs:23 `TourShowHomeTop` does not close an open book page or the Dino Plus page (reviews/s778-medium-2.md #4)
- [ ] src/Dino/DinoReader.App/Tour/TourSession.cs:96 a second prepare after a lock clears the All books filter (reviews/s778-medium-2.md #5)
- [ ] tests/Dino/DinoReader.Tests/TourSessionTests.cs:297 the scroll test only scans source text (reviews/s778-medium-2.md #6)
- [ ] src/Dino/DinoReader.App/Tour/StorePage.Tour.cs:19 `TourFreeShelf` and `TourFreeRow` read `IsVisible`, which does not mean the Store is in front (reviews/s778-medium-3.md #2)
- [ ] tools/desktop-vm/checks/dino-old-user-tour.ps1:141 the hidden-Store step was not shown to fail without the fix (reviews/s778-medium-4.md #1)
- [ ] tools/desktop-vm/checks/dino-old-user-tour.ps1:121 a home scrolled past every card still fails the wait (reviews/s778-medium-5.md #1)

#### Slice 781: Dino: `spkfirst-play` and `spkfirst-action-after` flows need the clean start

- [ ] .maestro/dino/spkfirst-action-after.yaml:1 the read section has no `# expect-log: HOOK read start`, so nothing proves a read began (reviews/s781-high.md #2)
- [ ] .maestro/dino/spkfirst-play.yaml:71 the retry loop repeats `open-book ... play: page`, so a slow reading surface may start the read again (reviews/s781-high.md #4)
- [ ] .maestro/dino/spkfirst-play.yaml:22 (same text in spkfirst-action-after.yaml:21) the comment's "no pack check" is broader than the code: `OpenBookAsync` first waits for any `fetch-audio-pack` in flight (reviews/s781-medium.md #2)

#### Slice 780: Dino: leftovers of night 2026-12-29-1927

- [ ] tools/emulator/run-flows.ps1:500 `Test-FlowRotates` follows a sub-flow only one level (reviews/s780-high.md #2): small, no run has shown it
- [ ] .github/workflows/play-submit.yml:77 the comment and the grep are stale now that `play-upload.mjs` exits 1 when Play refuses (reviews/s780-high.md #3): outside the slice's Touches
- [ ] worker/sonos-link.ts:842 a refused refresh with a part of the login missing is counted `login_missing`, a browse counts it `login_partial` (reviews/s780-high.md #4): small, no run has shown it
- [ ] .github/scripts/ios-sim-replace.sh:124 the 240 s warm-up limit is below the driver's own 300 s startup limit (reviews/s780-high.md #5): small, no run has shown it
- [ ] .github/scripts/testflight-upload-api.mjs:339 a 409 on a commit first sends a second commit without the checksum, which the comment does not say (reviews/s780-high.md #6): small, no run has shown it
- [ ] worker/sonos.ts:53 with telemetry on and no dataset the D1 read still runs and its result is dropped (reviews/s780-high.md #7): small, no run has shown it
- [ ] tools/lease-common.ps1:435 `Test-DumpsysWrites` still reads some writing `dumpsys` forms as reads (reviews/s780-high.md #8): small, no run has shown it
- [ ] src/Dino/DinoReader.App/App.xaml.cs:31 `IsLive` does not check that the live window is still open (reviews/s780-high.md #9): small, no run has shown it
- [ ] .maestro/dino/dino-shelf-columns-sideways.yaml:33 `landscape-start` reads `tiles=any`, so a tile lost by rotating is not caught (reviews/s780-flows-medium.md #1): small, no run has shown it
- [ ] .maestro/dino/dino-shelf-columns-sideways.yaml:5 no run shows the split sideways flow failing with `SPACING=off` (reviews/s780-flows-medium.md #2): small, no run has shown it
- [ ] .maestro/dino/helpers/shelf-columns-setup.yaml:1 the header says it ends upright but it does not set the orientation (reviews/s780-flows-medium.md #3): small, no run has shown it
- [ ] .maestro/dino/dino-shelf-columns-sideways.yaml:24 the `landscape-*` steps pass even if the screen never rotates (reviews/s780-flows-medium.md #4): older than the slice
- [ ] .maestro/dino/dino-shelf-columns-sideways.yaml:131 the reorder step passes even if the move is never delivered (reviews/s780-flows-medium.md #5): older than the slice
- [ ] tools/desktop-vm/checks/_lib.ps1:240 a search inside another retry does not get a fresh window on retry (reviews/s780-late-high.md #1): small, no run has shown it
- [ ] tools/desktop-vm/checks/dino-keyboard.ps1:30 a dead app is retried about 5 s and reported as a failing search (reviews/s780-late-high.md #2): small, no run has shown it
- [ ] tools/desktop-vm/checks/dino-store.ps1:216 the wait for the first chip's bounds accepts empty bounds at once (reviews/s780-check-medium.md #1): small, no run has shown it
- [ ] tools/desktop-vm/checks/dino-store.ps1:584 the home-card filter calls `.StartsWith` on a name that can be null (reviews/s780-check-medium.md #2): older than the slice
- [ ] tools/desktop-vm/checks/dino-store.ps1:518 a window full of failed reads is taken as the element being absent (reviews/s780-check-medium.md #3): small, no run has shown it
- [ ] tools/desktop-vm/checks/dino-store.ps1:538 an empty grid now ends in another failure message (reviews/s780-check-medium.md #4): small, no run has shown it

#### Slice 779: Dino: the `store-tablet` and `spkfirst-pages` flows fail

- [ ] .maestro/dino/spkfirst-pages.yaml:55 the StoryTile wait after the import cannot show the tortoise landed (reviews/s779-medium-2.md #1)
- [ ] .maestro/dino/spkfirst-pages.yaml:5 the expect-log line is tied to the typed id (reviews/s779-medium-2.md #2)

#### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part A)

- [ ] src/Dino/DinoReader.Core/BookAccess.cs:421 the dead stubs `OwnProductsToAsk` and `MissingGroupReport.Take` and their comments stay (reviews/s775a-b1-high.md #7)
- [ ] src/Dino/DinoReader.App/Testing/FakePurchases.cs:264 the pretend store sends a currency, so its prices are saved up to 24 h; no harm found (reviews/s775a-b1-high.md #6)
- [ ] src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs:226 the `no_price` trace list also names plan ids and cached ids, trace noise only (reviews/s775a-b1-medium.md #2)
- [ ] src/Dino/DinoReader.App/Testing/FakePurchases.Ownership.cs:116 the pretend store's early price answer has no `Details`, Debug only (reviews/s775a-b1-medium.md #3)

#### Slice 773: Dino: people who already have the free books keep them, and new users get two others

- [ ] `.maestro/dino/high-res-limited-then-wifi.yaml:6` the header says `high-res-swap-on-wifi` needs the downloaded book's high-res pack; any due book satisfies it (`reviews/s773c-medium-4.md` #1).
- [ ] `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs:804` once A6 is built, the two `open-book` calls of the three high-res flows may push two reading screens (read from the code, not run) (`reviews/s773c-medium-4.md` #2).
- [ ] src/Dino/DinoReader.App/StoreClient.cs:1312 `kept_free` `refused` also counts a final 429 or 503, once per request, so one outage over-counts (reviews/s773a-medium-2.md #1; PR #2818 comment 8211603502 #4)
- [ ] tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs:47 the wiring tests copy the app's conditions instead of calling app code (PR #2818 comment 8211603502 #5)
- [ ] src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:19 a kept book downloaded or updated before the settings load is not counted (reviews/s773a-medium.md #1)
- [ ] src/Dino/DinoReader.App/StoreClient.cs:259 before the shelf has been read, an unrecorded kept copy is taken as not kept; the next try works (reviews/s773a-medium-2.md #2)
- [ ] src/Dino/DinoReader.App/StoreClient.cs:1038 `_keptHold` has one slot per book id, so one finishing run drops another run's hold on the same book (reviews/s773a-medium-2.md #3)
- [ ] src/Dino/DinoReader.Core/SubscriptionAccess.cs:355 a shelf stamp between a download's import and `RecordUnlock` could write `Free` for a subscriber's copy; not reproduced (reviews/s773a-medium-2.md #4)
- [ ] src/Dino/DinoReader.Core/StoreFileProof.cs:22 the `IsKeptRequest` comment still says "no proof" (reviews/s773a-medium-2.md #5)
- [ ] src/Dino/DinoReader.App/StoreClient.cs:1461 `Fetchable` and `BookUpdater`'s `MayUpdate` can give two "on shelf" answers for one book; no shipped caller shows it (reviews/s773a-medium-2.md #6)
- [ ] src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:66 a backup made before the first store read misses an unrecorded kept copy (reviews/s773a-medium-2.md #7)
- [ ] src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:15 the comments of `IsKeptForRequest` and `IsKeptAndSold` no longer describe the request-time answer; only the comments are stale (as part A recorded it)
- [ ] tools/phone/checks/kept-free-books.ps1:193 the `[StoreOrder]` line cannot show whether a kept book would lose its Buy button (reviews/s773a-medium-3.md #1)
- [ ] tools/phone/checks/kept-free-books.ps1:194 the "no record" assertion also passes when the records cannot be read (reviews/s773a-medium-3.md #2)
- [ ] tools/phone/checks/kept-free-books.ps1:73 `banners locked=1` does not say which book is locked; only the third process ties it to the control (reviews/s773a-medium-3.md #3)
- [ ] tools/phone/checks/kept-free-books.ps1:173 the record checks after removal and re-download cannot fail, since the hook skips the app's record clean-up (reviews/s773a-medium-3.md #4)
- [ ] tools/phone/checks/kept-free-books.ps1:196 the check ends with the dev app running and its state changed (reviews/s773a-medium-3.md #5)
- [ ] tools/phone/checks/kept-free-books.ps1:159 the added sound listing assumes the phone's sound language is English (reviews/s773a-medium-3.md #6)
- [ ] worker/events/dino.ts:221 the comment says the book is one of the 4, but the rule accepts `kept_free` about any store book (reviews/s773b-medium.md #2)
- [ ] worker/stories.test.mjs:235 no test of the listening route with the header, nor of a refused proof on audio (reviews/s773b-medium.md #3)
- [ ] worker/kept-free.ts:18 the header can be made up by anyone, which opens those 4 books only; the recorded design, Decision 181 (reviews/s773b-medium.md #4)
- [ ] worker/stories.ts:1281 a kept request that also carries a proof gets 503 or 429 when the store cannot be asked or the limit is reached; as B1 says (reviews/s773b-high.md #1)
