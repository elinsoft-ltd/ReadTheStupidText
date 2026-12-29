# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. A new section goes below, newest first.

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

### Slice 704: Dino: the small review findings left open since Slice 664

- `src/Dino/DinoReader.Core/LockClock.cs:380` `LockClock.FingerIsDown` drops a finger after 10 s without a touch event, so a still hold over 10 s counts as lifted (the doc comment of `UndoTouch` still says a long still hold is never aged). (reviews/s704a-high.md #2)
- `src/Dino/DinoReader.App/Reading/ReadingPage.Preview.cs:336` `PreviewPhoneOffline` reads `Connectivity` directly, not `NetworkProbe.IsOffline()` and the Debug fake-offline hook. (reviews/s704a-high.md #3)
- `src/Dino/DinoReader.App/GrownUpMode.cs:43` `GrownUpMode.Leave()` clears `_previewOnTop` although a preview page may still be up (the area then reads the story's None until the preview leaves). (reviews/s704a-high.md #4)
- `src/Dino/DinoReader.App/Testing/LayoutPassTrace.cs:178` `LayoutPassTrace` walks the tree once per burst but never detaches its handlers (Debug trace only). (reviews/s704a-high.md #5)
- `tests/Dino/DinoReader.Tests/LockClockAreaTests.cs:535` `LockClockAreaTests` has no test for an Up then a Down within the grace window beyond the flick test added after the review; the iOS, Windows and Gallery fixes are pinned only by source-text tests. (reviews/s704a-high.md #6, #7)
- `src/Dino/DinoReader.Core/LockClock.cs:263` a Move with no finger down restarts the time but leaves an older remembered time (reviews/s704a-medium.md #1)
- `src/Dino/DinoReader.Core/LockClock.cs:271` a Down that comes before the last tap's press has run `UndoTouch` remembers the already-full time (reviews/s704a-medium.md #2)
- `src/Dino/DinoReader.Core/LockClock.cs:263` the inline comment is over 150 characters and the `Touch` doc comment does not say that a Down after an Up remembers anew (reviews/s704a-medium.md #3)
- `tests/Dino/DinoReader.Tests/LockClockAreaTests.cs:553` the flick test asserts `>= 20`, not an exact figure, and no test covers Down, Up, a quick second Down, then `UndoTouch` (reviews/s704a-medium.md #4)
- `tools/desktop-vm/checks/dino-reorder.ps1:137` the check still finds the reorder hint by its English wording (reviews/s704a-check2.md #1)
- `tests/Dino/DinoReader.Tests/WindowsOnlyTestsGuardTests.cs:14` the guard now skips the whole lock wiring test file (reviews/s704a-check2.md #2)

### Slice 633: Small tooling and cleanup follow-ups

- src/Dino/DinoReader.Core/PricesNoticeView.cs:14 `Changes(shownNow, wanted)` is only `shownNow != wanted` and `PurchaseCatches.BuyThrew` is a constant, so a test of either checks nothing the compiler does not (reviews/s633-high.md #5)
- src/Dino/DinoReader.App/Purchases/PriceReadRetry.cs:240 `PurchaseCatches` (the Buy and price-read catch decisions) sits in the price-retry file only because the tests already link it; move it to its own file (reviews/s633-high.md #6)
- .github/workflows/dinoreader-ios-sim.yml "Delete old screenshot drafts": a backlog over about 65 drafts reaches the step's 3-minute limit, which shows a red error line on a green run and prints no total; stop after a fixed number per run instead (run 52103685690)

### Slice 596: Dino: onboarding with a bundled Three Little Pigs page, no waiting, and books that download in the background

- `src/Dino/DinoReader.App/GalleryPage.xaml.cs:2377` A copy staged while another tab is open is not swapped in on return to Books. (`reviews/s596-onb-bg-dl-high.md` #9)
- `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs:196` `download_plan` can be sent twice in one run. (`reviews/s596-onb-bg-dl-high.md` #10)
- `src/Dino/DinoReader.App/FirstBookPrefetch.cs:367` `store_download` is counted twice when a Store Get joins an already running resumed job. (`reviews/s596-onb-bg-dl-high.md` #11)
- `src/Dino/DinoReader.App/GalleryPage.Arrivals.cs:265` The slow-internet pop-up can be used up unread, and Back or Esc is not counted. (`reviews/s596-onb-bg-dl-high.md` #12)
- `src/Dino/DinoReader.App/DownloadQuality.cs:3` The fix added a second `using DinoReader.Core;` (compiler warning CS0105). (`reviews/s596-onb-bg-dl-check.md` #3)
- `src/Dino/DinoReader.App/StarterStories.cs:416` A swapped book can still drop out of a playlist in two narrow cases. (`reviews/s596-onb-bg-dl-check.md` #4)
- `src/Dino/DinoReader.App/StarterStories.cs:335` A swap marker with no FreshId deletes every copy whose id is not OldId, without checking that the OldId copy exists. (`reviews/s596-onb-bg-dl-check.md` #5)
- `src/Dino/DinoReader.Core/TourSteps.cs:178` The wait has no time limit: a trickling download keeps the hold for as long as it lasts. (`reviews/s596-onb-bg-dl-check2.md` #2)
- `src/Dino/DinoReader.App/Tour/TourSession.cs:11` The class comment still says a target that cannot be measured lets the hold go; the new hold exists with no layer at all. (`reviews/s596-onb-bg-dl-check2.md` #3)
- `src/Dino/DinoReader.App/Tour/TourSession.cs:201` No event says that T2 waited for its book or how the wait ended. (`reviews/s596-onb-bg-dl-check2.md` #4)
- `src/Dino/DinoReader.Core/TourSteps.cs:182` The `TourFreeShelf` doc comment lost a space: "at T1(Slice 701 ...". (`reviews/s596-onb-bg-dl-check2.md` #5)
- `src/Dino/DinoReader.App/Tour/TourSession.cs:181` An unanswered slow-internet pop-up drops the wait hold, so the shelf locks. (`reviews/s596-onb-bg-dl-check3.md` #1)
- `src/Dino/DinoReader.App/BackgroundBooks.Arrivals.cs:36` A second caller overwrites the earlier ride without ending it, so the background fetch never finishes. (`reviews/s596-onb-bg-dl-check4.md` #1)
- `tests/Dino/DinoReader.Tests/PurchaseStoreCodeSourceTests.cs:138` Nothing asserts that the ride's userStarted flag reaches DownloadAsync. (`reviews/s596-onb-bg-dl-check4.md` #2)
- `.maestro/dino/book-text-and-sound-in-step.yaml:25` On the cleared app a fa audio run downloads real packs from the live store before the test store is on. (`reviews/s596-onb-bg-dl-check5.md` #2)

### Slice 741: Dino: on an iPhone a right swipe on the picture leaves the book

- .maestro/dino/ios-open-book-swipe-back.yaml:15 the `expect-log` markers match the whole run's log, so they pass if only one right swipe reached the surface (reviews/s741-2-medium.md #3)
- .maestro/dino/ios-open-book-swipe-back.yaml:36 the import guard can run before the Gingerbread Man tile is drawn and import without need (reviews/s741-b3-medium.md #1)
- .maestro/dino/ios-open-book-swipe-back.yaml:38 the conditional import has no `expect-log` line or `stopApp: false`, so a failing import shows only as a timeout (reviews/s741-b3-medium.md #2)
- .maestro/dino/ios-picture-swipe-back.yaml:4 the flow has only a "run it alone" comment, not the guarded import (reviews/s741-b3-medium.md #3)
- .maestro/dino/ios-open-book-swipe-back.yaml:199 the words-only asserts depend on the iPad's layout and the header names no device; a layout change could fail a correct app (reviews/s741-3-medium.md #2)
- tests/Dino/DinoReader.Tests/SwipeBackHoldsTests.cs:128 the source-text tests can pass with the call commented out, and nothing tests the iOS `Sync` itself beyond the shared helpers (reviews/s741-medium.md #1, reviews/s741-high.md #3)

### Slice 757: Dino: the paired (Duo) setup and tour match the boards

- src/Dino/DinoReader.App/OnboardingShell.Edges.cs:8 `_bottomKept` keeps strong references to layouts that left the pane's tree while paired, released only on unpair (reviews/s757-medium.md #2)
- src/Dino/DinoReader.App/OnboardingShell.Edges.cs:42 the pane's descendants are read once per Place, so a layout added later keeps the default bottom inset until the next Place; reach not shown (reviews/s757-medium.md #3)
- src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs:120 the right room is `pages.Right.Width`, not the grid column's real width, and `_tourNarrowed` keeps scroll views of rebuilt rows (reviews/s757-medium.md #4)
- src/Dino/DinoReader.Core/OnboardingDemo.cs:59 `PipColumns` is public only for tests, and the Pip pixel constants are tied to one bundled picture, so a recropped picture passes unnoticed (reviews/s757-medium.md #5)
- src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs:138 `_tourNarrowed` keeps scroll views of rebuilt rows until `RestoreTourRows` (reviews/s757-medium-2.md #1)
- src/Dino/DinoReader.App/Tour/StorePage.TourHome.cs:129 the `_tourSizes ?? _sizes` fallback is unreachable and `_tourSizes` is not cleared when the tour ends (reviews/s757-medium-2.md #2)
- src/Dino/DinoReader.Core/TourWideLayout.cs:270 `Math.Floor` of a float division can drop one cover on a room that is mathematically n covers; no shipped width hits it (reviews/s757-medium-2.md #3)
- src/Dino/DinoReader.App/OnboardingShell.Edges.cs:63 unconfirmed: a picture-pane ScrollView now holds mixed Default and None edges on iOS, which might change how top or side insets apply; no wrong behaviour shown (reviews/s757-medium-3.md #1)
- tests/Dino/DinoReader.Tests/OnboardingDemoTests.cs:89 three of the four Pip cases pass without the fix, and nothing asserts the 16 dp margin (reviews/s757-high.md #4; its #2 and #3 repeat s757-medium.md #4 and s757-medium-2.md #1)
- src/Dino/DinoReader.App/OnboardingShell.cs:94 the comment still says the picture pane always reaches the bottom edge (reviews/s757-check.md #1)

### Slice 752: A device flow never runs on a build that is not the one under test

- tools/phone/run-checks.ps1:601 a changed build is looked for only before each check, so a swap during a check or during the last one is not seen (reviews/s752-high.md #4)
- tools/phone/run-checks.ps1:602 a changed build ends the stage with `ExitSomeSkipped`, the same code as ordinary skipped checks (reviews/s752-high.md #6)
- tools/phone/common.ps1:1223 two of the four REFUSED texts (unreadable package, key differs) say "Run with -Install", the other two name `run-checks.ps1 -Prepare -Reinstall` (reviews/s752-medium.md #1)
- tools/emulator/run-flows.ps1:326 the build check calls `Confirm-EmulatorHealthy` on an empty identity, which counts a death and probes health even when the app is only not installed (reviews/s752-medium.md #2)
- tools/emulator/run-flows.ps1:341 `New-BuildMismatchResult` drops the flow's own `CrashLog`, `RetryLogs`, `Retried` and `Seconds` (reviews/s752-medium.md #3)
- tools/emulator/run-flows.ps1:627 `Build-BeforeLease` checks only that the record has an identity, not that it matches the device, so that case reaches the install step after the lease (reviews/s752-medium.md #4)
- tools/emulator/test-build-key.ps1:178 the `Build-BeforeLease` assertion is a greedy regex that could still pass with the identity clause removed (reviews/s752-medium.md #5)
- tools/emulator/common.ps1:268 a real failure followed by a refused flow is labelled `build mismatch` only; the counts still print (reviews/s752-b3-medium-2.md #3)
- tools/emulator/common.ps1:87 "installed outside install-debug" asserts a cause; any identity difference gives that text (reviews/s752-b3-medium-2.md #4)
- tools/emulator/common.ps1:268 an all-pass run's summary still ends with `(app crashed)` (`Format-FlowsSummary`); found in the device run, on origin/main before this slice

### Slice 756: Dino: usage counts say which campaign an install came from (part A)

- src/Dino/DinoReader.Core/InstallCampaign.cs:42 a test version of an ad link, such as `test-meta-parents-en-2701`, is reported as `other` (reviews/s756a-high.md #4)
- src/Dino/DinoReader.App/UsageLaunch.cs:197 `install_source` is marked sent when queued, not delivered (reviews/s756a-high.md #5)
- src/Dino/DinoReader.App/UsageCounter.cs:87 with telemetry on and `sampleRate` 0, every launch counts as "not picked", so `install_source` is marked sent on every install and never sent (reviews/s756a-high.md #6)
- docs/analytics/ninjalog-dashboards/ads.json:13 the `purchases` column leaves out trials that later become paid (reviews/s756a-high.md #7)
- docs/analytics/ninjalog-queries.md:165 existing installs count as "installs" whenever they update, not only in "the first weeks", and what Play answers after its 90 days was not probed (reviews/s756a-high.md #8)

### Slice 751: Dino: books by different authors grouped as one author in the shop

- src/Dino/DinoReader.Core/BookPagePlan.cs:203 only a retelling credit beside "Traditional" is ignored; other reteller names would still group (no shipped book reaches it) (reviews/s751-medium.md #1)
- src/Dino/DinoReader.Core/BookPagePlan.cs:203 a real writer named beside the marker is dropped too (by design) (reviews/s751-medium.md #2)
- src/Dino/DinoReader.Core/StoreCatalog.cs:27 `AuthorNames` returns `Authors` untrimmed (from before this change) (reviews/s751-medium.md #3)
- tests/Dino/DinoReader.Tests/BookPagePlanTests.cs:313 no test for the marker as second name or in other letter case inside `Authors` (reviews/s751-medium.md #4)

### Slice 748: Dino: an iOS simulator run survives a simulator that dies mid-batch

- .github/scripts/ios-sim-replace.sh:98 the replacement boot and install bypass `retry.mjs`, so a boot that hits its cap gets no `OUTSIDE_CAUSE` marker and no rerun (reviews/s748-high.md #3)
- .github/scripts/ios-sim-replace.sh:47 the cap warning names the first word of the command (`env`), not what was capped (reviews/s748-high.md #4)
- .github/scripts/ios-sim-replace.sh:50 the KILL pass misses children re-parented after TERM (reviews/s748-high.md #5)
- .github/workflows/dinoreader-ios-sim.yml:772 the replacement simulator skips the cold start and the Maestro driver warm-up (reviews/s748-high.md #6)
- .github/workflows/dinoreader-ios-sim.yml:563 the 200 min step cap does not count replacement time (reviews/s748-high.md #7)
- .github/scripts/ios-sim-replace.test.mjs:45 test gaps in the contract with the workflow, partly covered since (reviews/s748-high.md #8)
- .github/scripts/ios-sim-replace.sh:101 a capped `log show` drops the partial log (reviews/s748-medium.md #1)
- .github/scripts/ios-sim-replace.sh:72 two 20 s list timeouts can delete a healthy simulator (reviews/s748-medium.md #2)
- .github/workflows/dinoreader-ios-sim.yml:866 other `simctl` and Maestro calls in the flow loop are uncapped, older code (reviews/s748-medium.md #3)

### Slice 747: Dino: the store book job retries a failed upload

- .github/scripts/publish-store-books.test.mjs:836 the tests build their own `put` from `putWithRetries`, so the wrapping inside `putToBucket` / `putToFreeBucket` itself is not run by a test (reviews/s747-medium.md #1, reviews/s747-high.md #3)
- .github/scripts/publish-store-books.mjs:1518 bucket reads during an upload (`packageInBucket`, `packageSizeInBucket`, `metaInBucket`) are still tried once, so a 502 on a read can still fail a book; older than this slice, which covers uploads and copies only (reviews/s747-high.md #1)
- .github/scripts/publish-store-books.mjs:1463 a put that keeps failing costs 3 wrangler runs and 20 s of waiting per file, with no overall cap (reviews/s747-high.md #2)

### Slice 736: Dino: store phone pictures with captions that fit, saying 22 languages, Hindi included

- tools/emulator/store-captions.ps1:274 a Japanese or Chinese caption may be broken between two Latin letters or digits (reviews/s736-high.md #2)
- tools/emulator/store-captions.ps1:268 the break loop can cut a surrogate pair in Japanese or Chinese (reviews/s736-high.md #3)
- tools/emulator/store-captions.ps1:309 `MeasureString` padding makes lines break or shrink a little early (reviews/s736-high.md #4)
- tools/emulator/store-captions.ps1:259 an explicit break skips the Japanese and Chinese line rules, and a lone `\r` is not split (reviews/s736-high.md #6)
- tools/emulator/store-captions.ps1:303 a Vazirmatn caption block sits about 6 px lower than centred (reviews/s736-medium.md #1)
- tools/emulator/store-captions.ps1:297 the comment still says a line's height is ascent plus descent, and the line 41 comment has a leftover (reviews/s736-medium.md #2)
- tools/emulator/store-captions.ps1:41 the 1.15 line-pitch floor applies to every font, tall stacked marks included (reviews/s736-medium.md #3)
- tools/emulator/store-captions.ps1:278 any punctuation, a middle dot or a version dot included, counts as a clause end in Japanese and Chinese (reviews/s736-b3-medium.md #1)
- tools/emulator/store-captions.ps1:279 a punctuation-ending pair wins however uneven it is (reviews/s736-b3-medium.md #2)
- tools/emulator/test-store-captions.ps1:123 three paths of the Japanese and Chinese punctuation preference have no test (reviews/s736-b3-medium.md #3)
- tools/emulator/store-captions.ps1:281 a sentence-end break has no minimum first-line length, so a short opening word can stand alone (reviews/s736-b4-medium.md #1)

### Slice 480: Dino: record the landscape trailer again, alone on the machine, and make every video recording run alone

- .claude/skills/ad-builder/SKILL.md:35 in elinsoft-ltd/dino-marketing, the flyer copy's languages heading still says "Stories in 15 languages" (reviews/s480-trailer-medium.md #4)
- tools/dino/promo/youtube/lib/channel.mjs:16 in elinsoft-ltd/dino-marketing, the channel description (line 16) and the banner text (line 49) still say 15 languages (reviews/s480-trailer-high.md #4)
- Some ad packs under docs/marketing/packs/ in elinsoft-ltd/dino-marketing also say 15 languages (index pass 2026-12-26)
- The app screen in store phone picture 3 is English in every language; nobody checked whether that is intended (Slice 736 record, 2026-12-26)

### Slice 749: Dino Sonos: Sonos calls a method the service does not support

- worker/sonos-fault-usage.ts:34 the 20 unanswered action names are copied by hand from the Sonos WSDL (reviews/s749-medium.md #1)
- worker/sonos-fault-usage.test.mjs:60 the test's name list duplicates the production list (reviews/s749-medium.md #2)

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
