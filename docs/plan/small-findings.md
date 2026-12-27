# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

The lines open on 2026-12-21 are planned in Slice 704 (`docs/plan/slices/704-dino-small-review-findings.md`); those added after it, up to 2026-12-23, in Slice 719 (`docs/plan/slices/719-dino-small-review-findings-since-704.md`).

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

### Slice 713: The VM, emulator, phone and recording locks ask the PC lock first

- tools/lease-common.ps1:127 the PC-lock wait has no deadline, so the callers' own time limits do not bound it (reviews/s713-high.md #2)
- tools/pc-lock-check.ps1:99 an "inside" marker is checked only for a live PID, so it can outlive the lease it stood for (reviews/s713-high.md #3)
- tools/emulator/activity.ps1:144 the PC lock is taken before the wait for work already running, so that wait counts against the 60-minute locked limit (reviews/s713-high.md #4)
- tools/pc-lock-check.ps1:78 any lock of the same session passes, including a `tools: ` one taken by a sibling process (reviews/s713-high.md #5)
- tools/pc-lock-check.ps1:120 a same-session lock that is not yet `locked`, or belongs to another agent's step, yields a no-op handle (reviews/s713-high.md #6)
- tools/pc-lock-check.ps1:13 after a self-test runs in-process in a terminal, processes started from that terminal skip the PC lock silently (reviews/s713-high.md #7)
- tools/emulator/common.ps1:75 `stop.ps1` waits for the PC lock when adb shows no emulator (reviews/s713-high.md #8)
- tools/emulator/start-warm.ps1:164 the clean snapshot can now be saved while another session holds the PC lock (reviews/s713-check.md #1)
- .claude/test-map.json:284 a local `test-map.mjs run` after changing only start-warm.ps1 does not run test-pc-lock-check (reviews/s713-check-2.md #1)

### Slice 498: Dino: the new app icon everywhere (B2)

- tools/phone/checks/themed-icon.ps1:129 the check can pass without a picture of the dev app's icon (reviews/498-high.md #2)
- tools/phone/checks/_themedicon.ps1:48 any non-empty dump without the Apply button counts as Apply finished (reviews/498-high.md #3)
- tools/phone/checks/themed-icon.ps1:223 the check reports PASS even when every crop reads FullColour or -1 hues (reviews/498-high.md #4)
- tools/phone/checks/_themedicon.ps1:137 a blank or grey crop (-1 hues) is reported "Themed" (reviews/498-high.md #5)
- tools/phone/checks/_themedicon.ps1:95 the crop takes in drawer background around the icon (reviews/498-high.md #6)
- tools/phone/checks/_themedicon.ps1:86 failure messages quote up to 12 labels from the screen (reviews/498-high.md #7)
- tools/phone/checks/themed-icon.ps1:43 a check of about three minutes prints no progress line (reviews/498-high.md #8)
- tools/phone/checks/themed-icon.ps1:193 a retry cannot put themed back once the master is off (reviews/498-check.md #1)
- tools/phone/checks/themed-icon.ps1:79 failed dumps on the first switch read no longer say why (reviews/498-check.md #3)
- tools/phone/checks/themed-icon.ps1:97 failed dumps use up the Settings scroll attempts (reviews/498-check.md #4)
- tools/phone/checks/themed-icon.ps1:159 any non-empty dump counts as a read drawer page (reviews/498-medium2.md #2)
- tools/phone/checks/themed-icon.ps1:146 DrawerPollSeconds (5 s) does not bound a round, and EstimateSeconds is still 180 (reviews/498-medium2.md #3)
- tools/phone/checks/themed-icon.ps1:171 the failure message counts every swipe sent but calls them "sideways pages" (reviews/498-medium3.md #1)
- tools/phone/checks/_themedicon.ps1:80 with no dump naming the current page, a lost swipe or a later start page ends the search early (reviews/498-medium3.md #2)

### Slice 744: Dino: "Not now" on an iPhone sends nothing to Google

- src/Dino/DinoReader.Core/NewBooksPush.cs:272 A clean-up still pending from an older "not now" runs DeleteData first, which can register the phone before deleting it (reviews/s744-high-2.md #4)
- src/Dino/DinoReader.Core/NewBooksPush.cs:359 If leaving the topic fails but the delete works, the topic stays saved and the next start tries to leave it again (reviews/s744-high-2.md #5)
- site/dino/privacy.html:139 "the single request" is not exact for an iPhone whose older "not now" left a clean-up pending (reviews/s744-medium.md #2)
- elinsoft-site src/pages/dino/privacy.astro:215 "downloads no such packs, so nothing starts that component" is false on Android: the background music download starts the foreground download service (D:/elinsoft-site-worktrees/reviews/s744-high.md #3)
- elinsoft-site src/pages/dino/privacy.astro:65 The pages do not say which outside links open without the grown-ups gate during first setup and its tour (D:/elinsoft-site-worktrees/reviews/s744-medium.md #1)
- site/dino/index.html:139 The public site still says a new install starts by choosing books in the story store; that step is gone (code check, 2026-12-26)
- elinsoft-site src/pages/dino/privacy.astro:212 The network permission is said to be used only for downloads, counts, reports and the offline check, but purchases, Sonos, the notification and the settings fetch use it too (D:/elinsoft-site-worktrees/reviews/s744-high.md #5)
- elinsoft-site src/pages/dino/privacy.astro:61 Only the anonymous counts are said to carry settings off the device, but after a yes the app language goes to Google in the topic name (D:/elinsoft-site-worktrees/reviews/s744-high.md #6)
- elinsoft-site src/pages/dino/privacy.astro:75 "Buying books" leaves out that Android also sends a bought book's proof after the purchase to ask whether it was a test one (D:/elinsoft-site-worktrees/reviews/s744-high.md #7)
- elinsoft-site src/pages/dino/privacy.astro:44 The summary's exceptions leave out the settings file fetched at every start, `/api/app-config` (D:/elinsoft-site-worktrees/reviews/s744-high.md #8)

### Slice 686: Night 2026-12-18-0330 follow-ups

- .maestro/dino/read-aloud-card-pause.yaml:51 The comment quotes "Skipped 95 frames", a figure from the builder's own reproduction run that is not in the kept logs the reviewer read (reviews/686-s686-card-pause-medium.md #1)

### Slice 742: GitHub's job picker counts an earlier pass by the same rule as the merge check

- .github/scripts/changed-since-pass.mjs:80 `speaksAgainst` sees only the latest attempt of a run; `verify` walks every attempt (reviews/742-high.md #2)
- .github/scripts/changed-since-pass.mjs:82 a skipped matrix leg is not mapped to its plain job name (no caller asks for a leg) (reviews/742-high.md #3)

### Slice 740: Dino: the caption card on the sideways reading page shows half a line

- .maestro/dino/text-card-cut-lines.yaml:461 the flow never swipes sideways on the card, or on the blank area below the last whole line (reviews/s740-high.md #2)
- src/Dino/DinoReader.App/PictureTextPages.cs:977 Windows sizes these cards from the estimated line height only, so a blank strip or a cut line is possible (reviews/s740-high.md #3)
- src/Dino/DinoReader.Core/PictureTextBook.cs:85 `WholeLinesHeight` repeats the rule of `UprightCardHeight`, and the wiring is untested (reviews/s740-high.md #5)
- src/Dino/DinoReader.App/PictureTextPages.cs:1006 the free card and `PanelContent` now set `_scrollPad` differently with no comment there (reviews/s740-medium.md #1)
- src/Dino/DinoReader.App/PictureTextPages.cs:976 with lines of different heights (fallback glyphs) the top line can show cut on the sideways and stacked cards (reviews/s740-check.md #1)
- src/Dino/DinoReader.Core/PictureTextBook.cs:85 no test covers the padding wiring: the padding back on the label margin would keep every test green (reviews/s740-check.md #2)
- src/Dino/DinoReader.App/PictureTextPages.cs:976 seen on the S21 after a slow drag: a 1 dp sliver of the highlight of the line above can show at the card's top edge, with no letters cut (`s21-2-after-drag.png`)
- src/Dino/DinoReader.App/PictureTextPages.cs:976 seen on the emulator: a "Reading page 5" pill lies over the card's first line (`card-26`, `card-27`); not checked whether it predates this slice

### Slice 737: Dino: the privacy page the stores link matches the app's, and stays matched

- `check-elinsoft-privacy.test.mjs:30`: the test name says equal, but it first asserts a difference.
- `check-elinsoft-privacy.mjs:75`: the live fetch has no timeout (the job limit is 5 minutes).
- elinsoft-site `src/data/links.ts:72`: offers a problem report with no platform limit, though the policy gives it to Android and iPhone only.

### Slice 633: Small tooling and cleanup follow-ups

- .github/workflows/tools-selftests.yml:144 The `tooling` flag still turns true for any `tools-selftests-*` group, including the three groups that now belong to `selftests-slow`, so a change that picks only a slow group also starts the whole `selftests` job (reviews/s633-2-high.md #2)
- tools/desktop-vm/checks/dino-keyboard.ps1:267 The Store page scroll only saves a second screenshot and asserts nothing, so the check still cannot fail on a missing paid row (reviews/s633-2-high.md #3)
- .github/workflows/tools-selftests.yml:566 The comment says the two scans took 2-4 min each, but in run 51792545785 they took 3 s and 8 s (powershell); the `tool-tests` comment on line 300 also lost an "and" (reviews/s633-2-check.md #2)
- .github/workflows/tools-selftests.yml:566 The comment's "neither job's Windows PowerShell leg passes 8 min" is not true of run 51792545785: selftests-slow (powershell) took 8m51s (reviews/s633-2-check.md #3)

### Slice 739: Dino: book downloads are not held back by the store page (part A)

- src/Dino/DinoReader.App/AudioPackStore.cs:936 The `audio_unpack` time also includes the manifest check and publishing the folder (reviews/s739a-high.md #3)

### Slice 706: Dino: the caption card on the upright reading page cuts the next line in half

- tests/Dino/DinoReader.Tests/PictureTextBookTests.cs:349 a page with one taller line can still be cut by the story's own scroll (constructed test data) (reviews/706-high.md #4)
- src/Dino/DinoReader.App/PictureTextPages.cs:495 the Debug cut verdict can fire just after a late finger lift (reviews/706-check.md #1)

### Slice 727: Dino: book content is shared and linked into a worktree, copied only when a worktree changes books

- `tools/dino/content/shared.mjs:187` on Linux and macOS only files are chmod 0444, so a rename-over writer changes the shared version; small: the shared folders several worktrees read exist only on the Windows PC, and CI's `--from-bucket` pull never links (`reviews/s727-high.md` #2)
- `tools/dino/picture-lessons/run.ps1:93` the logs-only pull now links, building the whole shared version, and `--include` is ignored; small: harmless on this PC whose cache is full, its comment goes to the small-findings list (`reviews/s727-high.md` #3)
- `tools/dino/content/pull.mjs:386` a `pull --own` that fails while placing files leaves a half copy and does not restore the link; small: no data is lost and a rerun finishes it (`reviews/s727-high.md` #4)
- `tools/dino/content/shared.mjs:280` a leftover that cannot be deleted fails a pull whose link succeeded, or hides the build error; small: needs a held file, and a later prune removes the leftover (`reviews/s727-high.md` #5)
- `tools/dino/content/shared.mjs:124` clearing a dead lock can overwrite a newer holder's lock, so two pulls hold it; small: needs a dead lock and three pulls in one narrow window (`reviews/s727-high.md` #6)
- `.claude/skills/dino-cover/SKILL.md:75` some book-writing routines and hints still do not say `pull --own`; small: hints only, the write is refused either way (`reviews/s727-high.md` #7)
- `tools/dino/premade-audio/clip_manifest.py:79` the unreadable-manifest rename skips the shared-books guard: raw `PermissionError`, no hint, nothing lost; small: listed, not fixed (`reviews/s727-check.md` #1)

### Slice 720: Dino: the week's crashes and silent books (Windows store crash, Windows crash reports, reading before the voice is in)

- site/dino/privacy.html:119 the list of what a report holds omits build number, memory and app state; the same gap already existed for phones (reviews/720b-high.md #2)
- site/dino/privacy.html:126 "test devices store review tools use send none" has no check on Windows; unconfirmed whether Microsoft certification runs a Store-signed install (reviews/720b-high.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/StoreUpdater.windows.cs:62 an in-app Store update may be reported as an unclean exit; unconfirmed, needs a Store install (reviews/720b-high.md #5)
- src/Dino/DinoReader.App/SettingsPage.cs:426 and ReportProblemPage.cs:14 stale comments, comments only; the builder also named stale comments in InstallChannel.cs and AppTrace.cs, and tools/crashes/report.mjs:127, which would label Windows unclean exits with source "play" (reviews/720b-high.md #6)
- src/Shared/Sirous.Reading.Application/Crashes/LogLineFormatter.cs:31 an unquoted path whose user name has a space leaves one word of it; existing scrubber shared with phones (reviews/720b-check.md #2)
- tools/desktop-vm/checks/dino-force-end.ps1:142 a failed run can leave two copies or none for later checks; opt-in check, run last (reviews/720b-check.md #5)
- tests/Shared/Shared.Tests/Crashes/LogUserTextTests.cs:110 the guard test matches only the literal `RollingFileSystemLog.ToCurrent()`, so a writer built another way would pass it; none exists today (reviews/720b-check2.md #1)
- tools/desktop-vm/checks/dino-store.ps1:379 `Find-LikeCards` searches by name with its own `FindAll`, which the folder rule says the dry run fails; it needs tree order (reviews/s720a-high.md #2)
- tools/desktop-vm/checks/dino-store.ps1:213 a one-off UI Automation error while a page is drawn fails the check (reviews/s720a-check-2.md #1)
- tools/desktop-vm/checks/dino-store.ps1:229 the grid failure message reads the grid again after the wait, so it can contradict itself (reviews/s720a-check-2.md #2)
- tools/desktop-vm/checks/dino-store.ps1:518 later All books rounds do not confirm the opened page is the chosen book (reviews/s720a-check-2.md #3)
- tools/desktop-vm/checks/dino-store.ps1:586 the failed round's seconds are not reported (reviews/s720a-check-2.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:73 after a text swap a family language with no pack installed is not planned again; the filter predates part D (reviews/720d-high.md #2)
- src/Dino/DinoReader.Core/ShelfAudioPlan.cs:91 the rejected record and `MustFit` apply only while the book is in `textBehind`, so a failed text check downloads a rejected pack again and installs it unchecked (reviews/720d-high.md #3)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:736 a pack is downloaded in full when the phone's texts are already known to be null (reviews/720d-high.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:152 a removed book keeps asking for its own-language run (reviews/720d-high.md #5)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:631 the log line still says a behind book's packs wait, and the summary comments of `BookUpdater.SyncTextAsync` and `FetchAndStageAsync` describe the old hold-back (reviews/720d-high.md #6)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:431 untick then re-tick shows a card for the opened books only, a gap, then a second card (reviews/720d-check.md #1)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:422 every later save restarts a live own-language run that was never a family language (reviews/720d-check.md #2, reviews/720d-check2.md #1)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:431 the stopped run's joined scope is applied twice (reviews/720d-check.md #3, reviews/720d-check2.md #2)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:416 `FetchAgain` comes from a `LiveCodes` snapshot, but `Stop` retires whatever run is live later (reviews/720d-check.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:467 two saves in a row can leave two runs for one language running at once (reviews/720d-check.md #5)
- src/Dino/DinoReader.App/OnboardingListenPage.cs:464 The first-run listen step now holds Continue dim while the demo pack downloads (reviews/720c-high.md #8)
- src/Dino/DinoReader.App/AudioPackStore.cs:706 A disk error from the new version lookup escapes `InstallAsync` (reviews/720c-high.md #9)
- src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs:104 `pack_wait` is also sent for the onboarding demo read, which the other reading counts leave out (reviews/720c-check.md #2)
- src/Dino/DinoReader.App/Reading/ReadWaitOverlay.cs:82 The reported seconds include the time the read was held after the download ended (reviews/720c-check.md #3)
- tools/phone/checks/first-run-voice.ps1:43 A pack already in when the book opens still fails the check on a working build (reviews/720c-check.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:536 A book the live run planned without is fetched only after all the others (reviews/720c-check2.md #2)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:606 A wake that arrives while the listing request is in flight is lost (reviews/720c-check2.md #3)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:534 `MayRun` now runs before the run is retired (reviews/720c-check2.md #4)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:690 A very narrow window where a read starts silent although its pack is retried at once (reviews/720c-check3.md #1)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:690 The new call to `Handled` in `FetchAllAsync` has no test of its own (reviews/720c-check3.md #2)
- src/Dino/DinoReader.App/ShelfAudioPacks.cs:452 Saving the story languages restarts an opened book's own-language download; came with part D (reviews/720c-check5.md #2)
- docs/analytics/dino-voice-queries.md:10 Says `fallback` has no `double4` while line 8 differs (reviews/720c-check6.md #2)
- worker/crashes.ts:10 the documented query rule for double4 keeps the -1 unknown rows and drops a real 0 whose memory answer is unknown; it should say always drop -1, and 0 counts only where blob13 or blob14 is non-empty (reviews/720e-high.md #2)
- src/Shared/Sirous.Reading.Mobile.Shared/Crashes/CrashReporter.cs:373 minutes in use may stop counting after a return that raises only Resumed; unconfirmed (reviews/720e-high.md #4)
- tools/phone/test-run-checks.ps1:688 a change to the test books only does not run the package id check (reviews/720e-medium3.md #2)
- tools/phone/checks/memory-read.ps1:74 `skip-first-run` does not change a stored language other than `fa` (reviews/720e-medium3.md #1)
- tools/phone/checks/memory-read.ps1:13 the comment says hiding the listing keeps the fixture packs in place; it only stops the open-book trigger (reviews/720e-medium4.md #1)
- tools/phone/checks/memory-read.ps1:12 the comment says no record is written, but the import before it records the books (reviews/720e-medium4.md #2)
- src/Dino/DinoReader.App/Testing/TestStore.cs:450 `FixtureListing` sets no reader schema; also a Slice 720 line in unverified.md (noted in reviews/720e-medium2.md, not a numbered finding)

### Slice 721: Dino: purchases that never finish (every purchase says how it ended, and why)

- src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs:276 iOS Ask to Buy, with the app killed while the sheet is open, reads as `abandoned`, not `pending`; very narrow, since the pending mark lives only in memory and is set from an answer (reviews/s721a-high.md #6)
- src/Dino/DinoReader.App/Platforms/iOS/Purchases/IosPurchases.cs:185 an iOS failure or cancel that arrives after the wait was cancelled loses its code and reads as `abandoned`; not reachable today, since every `BuyAsync` caller passes `CancellationToken.None` (reviews/s721a-high.md #7)
- src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs:71 `BuyAsync` is far over the 30-line method rule; a code-shape point with no wrong behaviour named, and only important findings are fixed (reviews/s721a-high.md #10)
- src/Dino/DinoReader.App/Purchases/SwitchablePurchases.cs:31 missing space before `=>`; spelling of the code only, no effect on behaviour (reviews/s721a-high.md #11)
- src/Dino/DinoReader.App/Purchases/BuyAnswers.cs:36 a second `Next` drops the waiting attempt, whose `Answer` then never completes; no reachable path was found, since both Buy surfaces run under a busy guard and the wait overlay (reviews/s721a-check.md #3)
- src/Dino/DinoReader.App/Purchases/OpenPurchases.cs:163 an older try left to a newer one is settled only by the next store read, with a larger seconds value; nothing is lost while the app is opened again (reviews/s721a-check2.md #1)

### Slice 717: Dino: Chinese books play with no voice on every app older than 1.149.9

- `StoreCatalogLanguageLimitTests.cs:1`: no test asserts `languagesCut` above 0 (the cut branches at `StoreCatalog.cs:251` and `:330`).
- `StoreClient.cs:417`: the B4 trace leaves out one edge: a failed try with no recorded listed version is retried at the hourly tick or at once on opening the book.
- `StoreCatalog.cs:114` and `:117`: the comments still name `MAX_TITLE_LANGUAGES` and `MAX_AUDIO_LANGUAGES`, now `MAX_LANGUAGES_PER_MAP`.
- `.claude/test-map.json:151`: a change to only `worker/stories.ts` does not pick `StoreCatalogLanguageLimitTests`, which compares the app limit with the Worker limit.
- worker/catalogue.test.mjs:10 The test's own copy of the 21 codes still lists `ko` after `uk` (compared after `.sort()`, so it still passes), and the comment above it says 15 languages (reviews/s717c-medium.md #1)
- site/dino/books.html:215 The comment above `LANGUAGE_ORDER` says fifteen languages by total speakers; there are 21 and Korean is last by the Slice 717 part C rule (reviews/s717c-high.md #1)

### add-dino-language (PR #2473): Dino: translations keep the English speakers

- tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:35 a new speaker-first language gets no speaker check, although SKILL.md:72 calls this test "the whole speaker check" (reviews/add-language-medium.md #3)
- .claude/test-map.json:167 the voice check does not run on a PR that only moves the book pin (`content.lock`) (reviews/add-language-medium.md #4)
- tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:37 a missing audio manifest is skipped silently; `compared > 0` is met by the older languages alone (reviews/add-language-medium.md #5)
- tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:19 the "no new parser" guard compares only `SpeechVerbs`, although SKILL.md:21 says the test fails a new parser (reviews/add-language-medium.md #6)
- src/Dino/DinoReader.Core/CLAUDE.md:14 broken sentence left by the rewrite: "Also, and every shipped book needs a translation table" (reviews/add-language-medium.md #7)
- tests/Dino/DinoReader.Tests/TranslationOnlyLanguageTests.cs:10 the comment says "hi" was built in Slice 664 part G, but Hindi is not on origin/main (no `HindiRules.cs` here; it is on the unmerged branch feat/s664g) (reviews/add-language-medium.md #8)
- tests/Dino/DinoReader.Tests/AudioPackWaitTests.cs:129 `CancelOrLeave_EndsAHeldRead(Cancelled)` failed once in a full dino-tests run under load (`MissesPack` True), 35/35 passed when the class ran alone, 2026-12-24; not from this change

### Slice 726: A changed tools or flow file runs only the test groups that read it

- .github/scripts/test-map-selftests.test.mjs:114 the loop at the end of the A3 test cannot fail; the assertions above it do the real check (reviews/s726a-high.md #1)
- .claude/test-map.json:206 a change to the test list alone runs no test, so neither guard of the list runs; pre-existing (reviews/s726b-high.md #2)
- .github/scripts/test-map-selftests.test.mjs:251 the reader guard only checks that each cited `file:line` is a non-blank line (reviews/s726b-high.md #3)
- tools/test-targets.ps1:15 the help still says a tools change gets `tools-node` and `tools-selftests`, untrue for narrowed paths (reviews/s726b-high.md #4)
- .claude/test-map.json:286 flow files that Dino .NET tests read pick no `dino-tests`; pre-existing (reviews/s726b-high.md #5)
- .github/workflows/tools-selftests.yml:91 `scope` never sees a renamed file's old name; pre-existing; if ClaudeSkills fixes finding 2, add `--no-renames` here (reviews/s726c-medium.md #3)
- tests/Dino/DinoReader.Tests/WindowsOnlyTestsGuardTests.cs:27 the guard matches file names, not classes, and knows only three markers (reviews/s726d-high.md #3)
- .claude/test-map.json:198 a change to `dinoreader.yml` alone does not pick the guard that reads it (reviews/s726d-high.md #4)
- .github/scripts/test-map-selftests.test.mjs:17 missing space after a comma in `NOT_REPRODUCED` (reviews/s726d-check.md #2)

### Slice 664: Dino: seven new languages, parts G (Hindi) and H (22 everywhere)

- docs/store-listings/screenshots/captions.json:97 the new Hindi caption says 15 languages; the app now has 22 (part H1 handles the count) (reviews/664g-high.md #3)
- src/Dino/DinoReader.App/LockBar.cs:100 `FontFamily = DinoFonts.Ui` keeps Hindi text off the bundled Noto, so the system font draws it; also LockBar.cs:102, OnboardingListenPage, OnboardingNotifyPage, OnboardingSteps, OnboardingSteps.Languages, OnboardingVoicePage and PackRepairCard; Korean has the same gap (reviews/664g-high.md #4)
- src/Dino/DinoReader.Core/HindiNames.cs:161 a new name in "टिंकू हँसकर बोला", "काँव-काँव करता कौआ बोला", "टिंकू तो बोला" or "टिंकू फिर से बोला" still gets the previous character's voice, and "शेर आया और दहाड़ा फिर बोला" gives nobody; accepted by the coordinator (reviews/664g-check2.md #2)
- src/Dino/DinoReader.Core/HindiNames.cs:376 missing space in `&&!key.EndsWith`; the findings file's Outcome says fixed, but the line still has it (reviews/664g-check2.md #3)
- Noto Sans Devanagari has no Latin letters, so the system font draws them (noted in reviews/664g-high.md, not a numbered finding)
- a closing quote after a sentence end goes to the next phrase, in every language (from the build, not a numbered finding; not read in the code)
- src/Dino/DinoReader.App/Resources/Strings/AppResources.hi.resx:132 character names before की are not in the oblique form (also lines 126, 136 and 254) (from the build, not a numbered finding)
- .claude/skills/store-listing/SKILL.md:77 and :128 still say 15 languages (reviews/664h-medium.md #4)
- src/Dino/DinoReader.Core/UiLanguage.cs:6 (also :14, :23) comments keep the old count; also worker/CLAUDE.md, .claude/agents/dino-story-writer.md:3 and worker/sonos-link.ts:41 (reviews/664h-medium.md #5)
- reviews/664h-index-after-release.patch no longer applies at site/dino/index.html:160; the lines are written out in step a of After the release with Hindi (part H) - small; the coordinator listed it and did not promote it (reviews/664h-check.md #2)
- README.md:29 says the live app works in 22 languages, ahead of the release - small; the coordinator listed it and did not promote it (reviews/664h-check.md #3)
- README.md:29 "It ships four starter stories" is wrong, a release build bundles no book (predates this diff) - small; the coordinator listed it and did not promote it (reviews/664h-check.md #4)
- sirous.uk src/data/products.ts:371 says "free story store" though 19 of 23 books are paid
- elinsoft-site privacy.astro:31 effective date unchanged
- elinsoft-site privacy.astro:106 language count typed by hand

### Slice 715: Helper board reports under `agent-<id>` are refused on a slice card

- plugin/scripts/hooks/session-done.mjs:319 outside an orchestrator session, a brief with `Board parent:` for another card and no `Board step:` still gets the row id, so its steps can be refused (reviews/s715-check.md #1)
- plugin/scripts/report-progress.test.mjs:184 two test names cite "Slice 715" in the public repo (reviews/s715-check.md #2)
- plugin/scripts/report-progress.mjs:841 on a board with no projects list, the raw key prefix is sent as the project (reviews/s715-check.md #3)
- src/domain/steps.ts:638 there before this slice: a report under a step replaces other helpers' rows there (reviews/s715-high.md #1)
- plugin/scripts/report-progress.mjs:839 `--key` still needs a git folder and the docs do not say so (reviews/s715-high.md #2)

### Slice 714: Dino: store screenshot layout defects

- src/Dino/DinoReader.App/TileOverlay.xaml:38 The four menu-circle resources have no default in XAML (reviews/s714-high.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1128 Comment still says "Duo's 40 pt island strip" (reviews/s714-high.md #3)
- src/Dino/DinoReader.Core/ShelfTitleRules.cs:167 A space was lost in the `ShelfSizes` doc comment (reviews/s714-high.md #4)
- dino-marketing store-listings/screenshots/dino/phone/store-dino-phone-6-ages.png:1 Menu dots cover part of two book titles on the two column phone shelf (reviews/s714-dm-medium.md #3)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 White menu circles cover the ends of printed titles on the covers (reviews/s714-dm-high.md #4)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 Beside "My stories" is a pill holding only a lock icon (reviews/s714-dm-high.md #5)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1302 every tab switch on the closed Duo resizes the hidden covers list by about 84 pt (reviews/s714-full-high.md #3)
- src/Dino/DinoReader.App/ShelfEdges.cs:19 `Apply(root, false)` clears any layout equal to None, not only the ones it set (reviews/s714-full-high.md #4)
- src/Dino/DinoReader.App/StoryLanguageButton.cs:364 the flag pill's chevron stroke and ring strength differ from mock F (reviews/s714-full-check.md #2)
- src/Dino/DinoReader.App/Platforms/iOS/Folding/IosFoldAdapter.cs:41 The window is compared with the app's main display, not with the screen the scene is on (reviews/s714-full-check2.md #1)
- src/Dino/DinoReader.App/Platforms/iOS/Folding/IosFoldAdapter.cs:26 A window that turns into a non-foldable shape keeps the last published `FillsDisplay` (reviews/s714-full-check2.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2808 The Debug `[Fold] insets` line lost the space before `header=` (reviews/s714-full-check2.md #3)

### Slice 716: Dino: the new logo on Sonos

- tools/dino/icon/make-sonos-logos.mjs:266 a rename of the app leaves the support banner's dino at the old x (reviews/s716-high.md #1)
- .claude/test-map.json:274 `sonos-logos.test.mjs` is not picked for this change, so no CI job runs it; fix: send `tools/dino/icon/*sonos-logos*.mjs` to `tools-node` (reviews/s716-high.md #2)
- tools/dino/icon/sonos-logos.test.mjs:12 `full-logo.svg` is pinned at 180 x 20, but `make-wordmarks.mjs` computes the width from the app name (reviews/s716-high.md #3)
- tools/dino/icon/sonos-logos.test.mjs:52 the solid-white test reads only explicit `fill=` attributes, so a path with no fill passes (reviews/s716-high.md #4)
- tools/dino/icon/make-sonos-logos.mjs:317 `--sheet` with no file name writes all 12 files, then throws (reviews/s716-high.md #5)

### Slice 718: Dino: release order and leftovers from night 2026-12-21-2247

- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:103 the lock wait retries every `IOException` for 30 minutes, not only a held lock
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:87 the `built` marker holds the lock path instead of the commit, and `.lock` files pile up
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs `CopyBook` deletes and copies a book's folder outside the lock, so two builders on the same book and commit can still collide (already so before this slice)
- tools/CLAUDE.md:49 the store-app rule does not say that `pm clear` or a reinstall wipes the `no-usage` marker, so it must be written again after either
- .github/workflows/dinoreader.yml:81 the comment still names the group `dino-tests`

### Slice 728: Do more with fewer GitHub Mac jobs (parts A and D)

- tools/dino/ios-queue/queue.mjs:522 A file held open during cleanup can leave a full checkout behind and delays deleting the throwaway branch (reviews/728a-high.md #4)
- tools/dino/ios-queue/queue.mjs:522 A `run` killed during `git worktree add` leaves a locked worktree that is retried for ever (reviews/728a-high.md #5)
- tools/dino/ios-queue/queue.mjs:700 A dispatched batch whose run was deleted blocks the queue until `ios-queue.json` is edited by hand (reviews/728a-high.md #6)
- tools/dino/ios-queue/queue.mjs:196 `ios-preview-language` can share a run with another store flow (reviews/728a-high.md #7)
- tools/dino/ios-queue/queue.mjs:610 On `main`, a dispatch with no printed run address waits for every `main` run, then says the run could not be started and drops it (reviews/728a-high.md #8)
- tools/dino/ios-queue/queue.mjs:583 A finished run whose log can never be downloaded keeps the batch and stops every later `run` (reviews/728a-check.md #1)
- tools/dino/ios-queue/queue.mjs:655 A broken branch with more entries than one batch holds is merged again by the same `run` (reviews/728a-check.md #2)
- tools/dino/ios-queue/queue.mjs:737 `run <id>` with an open entry returns only when the whole queue is done (reviews/728a-check.md #3)
- tools/dino/ios-queue/queue.mjs:259 A failed code step is judged by name only, so an outside failure in the build or cold start answers every branch entry FAIL (reviews/728a-check.md #4)
- tools/dino/ios-queue/queue.mjs:511 A flow deleted from `main` stays waiting, not GONE, when its batch also merges a branch (reviews/728a-check.md #5)
- tools/dino/ios-queue/queue.mjs:588 A jobless view that already says attempt 4 is not waited on (reviews/728a-check2.md #1)
- tools/dino/ios-queue/queue.mjs:583 The re-read checks only `status`, not `attempt` or the job list, so a later attempt that finished meanwhile is read as giving no answer (reviews/728a-check2.md #2)
- .github/scripts/mac-minutes.mjs:33 A hand-typed `--to` of today or later counts unfinished days as whole ones, so an unfinished week can print as complete (reviews/728d-high.md #1)

### Slice 486: Dino: families record the title and the ending line too

- Small 4 (`reviews/486-high.md`): title said again when a recorded page 1 fails while paused and the user taps Play. Needs a corrupt recording plus a pause in the same instant.
- Small 5 (`reviews/486-high.md`): dropped spaces (`inPage =StoryRecordings`, `UseDinoInk=`, the shot-195 row of `screenshot-frames.json`). Formatting only.
- Small 6 (`reviews/486-high.md`): a book update that rewords a translated title keeps family clips that say the old name. Nothing shipping is known to reword a translated title now.
- Small 7 (`reviews/486-high.md`): `HasFamilyLine` now restarts a voiced read when the screen text arrives, which can say the title again. Reach unconfirmed, bundled translations are normally instant.
- Small 8 (`reviews/486-high.md`): a book fully recorded before this slice (or one whose ending was passed with Skip) gets the new step only by walking "Record again" through every line. The slice does not say how such a book adds them.
- `reviews/486-check.md` #1: "the iOS edge swipe leaves the title or ending step"
- `reviews/486-check-2.md` #2: "caption has no key hint, though R still triggers it"
- `reviews/486-check-2.md` #3: "Japanese and Chinese lines may sit tighter than the board on Android and iOS" (not measured on a device)
- `reviews/486-check-2.md` #4: "the recorded row is 352 units wide" (reach unconfirmed)
- `reviews/486-check-3.md` #1: "the flow header says a recorded step has no Play; true only once saved"

### Slice 672: Dino: main-thread stalls on the Store page and after a background return (item 2)

- `StorePage.xaml.cs:487`: the handler cost now falls on the main thread at the first tap of All books, the book page, the filter sheet or Plus, with no loading state; fine only if each page stays under 500 ms, unmeasured (`StorePage.AttachPage` was not named by any stall). (reviews/s672-2-high.md)
- `StorePage.xaml.cs:451`: `ApplyBoldTree(this)` runs before `DeferHiddenPages`; the show paths re-apply it only to PlusPage, MemberSheetView, BookPage, FilterSheetCard, FilterPanelView and AllBooksChips, so static bold words elsewhere (e.g. AllBooksPage's Back button and count label) may keep their first-pass font; not confirmed. (reviews/s672-2-high.md)
- `DeferredChildrenTests.cs:30`: the tests cover only the pure index rule, not where a page lands next to the wait overlay or PaneLine (correct today by hand check). (reviews/s672-2-high.md)

### Slice 712: Dino: count the new-books pop-up and notification taps

- `NewBooksPushRouter.cs:42`: the tests cover `NewBooksTapCount` alone, so the wiring (`Receive`, `AttachUsage` in `App.xaml.cs`) has only the device check.
- `NewBooksFlow.cs:127`: if `RecordShown` throws after a successful push, the pop-up is on screen and uncounted (as before this change).

### Slice 724: Dino: count the screens and presses that send nothing today (parts A-E)

- src/Dino/DinoReader.App/RateReminder/RatePopupPage.cs:72 Android Back (and Esc at :93) count `tap rate_popup:not_now` even when the press is ignored (card closing, or held by the Store dialog) (reviews/s724b-medium.md #1)
- tests/Dino/DinoReader.Tests/UiUsageTests.cs:293 one test greps the source of `RatePopupPage.cs` instead of pressing (reviews/s724b-medium.md #2)
- docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md B1-B3 are ticked while the device check is open (reviews/s724b-medium.md #3)
- src/Dino/DinoReader.App/GrownUpMode.cs:107 `SetPreviewOnTop` still reads `UiScreen.Current`, not `UiScreen.ForLock` (reviews/s724b-check.md #1)
- src/Dino/DinoReader.App/UiUsage.cs:75 closing the rate popup counts `screen <beneath>:shown` once more (reviews/s724b-high.md #2)
- tests/Dino/DinoReader.Tests/UiUsageTests.cs:285 nothing guards the app's `ForLock` reads by a test (reviews/s724b-high.md #4)
- src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:41 a first press on the preselected yearly plan counts, repeat presses on the chosen plan do not (reviews/s724c-high.md #1)
- tests/Dino/DinoReader.Tests/UiUsageTests.cs:318 the new tests read the handler source instead of pressing (reviews/s724c-high.md #2)
- src/Dino/DinoReader.App/StorePage.xaml.cs:758 a stray blank line (reviews/s724c-high.md #3)
- docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md C1-C3 are ticked while the device check is open (reviews/s724c-high.md #5)
- tests/Dino/DinoReader.Tests/UiUsageTests.cs:376 the part A press and origin tests only grep source text (reviews/s724a-high.md #2)
- src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:44 `ClearJustArrived` returns early when `_justArrivedIds` is empty, so a hold can stay set (reviews/s724a-high.md #3)
- docs/plan/slices/724-dino-count-uncounted-screens-and-presses.md:12 the Analytics line and A1/A3 still list `screen new_books` (reviews/s724a-high.md #4)
- tools/dino/dino-usage-report.ps1:92,137 still query the removed `voice_changed` and `voice_pack_download`, so they return only old rows (part D's D5 finding, left by part E: outside its Touches)
- (part D) `SonosLinkPage.xaml.cs:72`: the Connect tap is counted before the already-linked / no-code guard, so a press that does nothing still counts.
- (part D) `PlaylistsTab.cs:312`: the reorder tap is sent before the drop decides whether the card moves, and `_dragging` can stay set after a drag that ended outside any card.
- (part D) `MusicSettingsPage.cs:803`: a tick already in the asked state can still send `music_track`.
- (part D) `SettingsSonosPlaylistCountsTests.cs` checks the source text, not that a press sends an event.

### Slice 709: Dino: "Yes, tell me" never waits for the push service

- `src/Dino/DinoReader.Core/NewBooksPush.cs:171` a "no" is stored before its clean-up mark, so a kill between the two writes loses the clean-up (reviews/s709-high.md #2)
- `tests/Dino/DinoReader.Tests/NewBooksPushTests.cs:667` two new checks still pass with their rule broken, and the new retry condition has no test (reviews/s709-high.md #3)
- `src/Shared/Sirous.Reading.Mobile.Shared/Waiting/WaitController.cs:31` the `counted` option has no caller and no test any more (reviews/s709-high.md #4)
- `.maestro/dino/notify-ask-blocked-unlock.yaml:57` the menu tip gets only 3 s after OK, while `notify-ask-unlock.yaml` allows 30 s for it (reviews/s709-check-2.md #2)

### Slice 704: Dino: the small review findings left open since Slice 664 (parts B, C, D, E)

- `.github/scripts/publish-store-books.mjs:346` a publish run still passes when only some inside-picture requests are refused; the fix covers the all-refused case only (reviews/704b-high.md #1)
- `tools/dino/DinoReader.BookBuilder/BookHash.cs:34` `inside/` is not part of the content hash, so the reason given above for closing s693-medium #1 has a gap: a change to only `inside/` gets no new version (reviews/704b-high.md #2)
- `tools/dino/DinoReader.BookBuilder/AudioAlignment.cs:217` `check-audio` now passes a cast whose `spoken` entry has a non-string `say`, `kind` or `lang` (reviews/704b-high.md #3)
- `.github/scripts/publish-store-books.test.mjs:567` the B3 test pins the privacy page wording, but a change under `site/` does not run it (reviews/704b-high.md #4)
- `site/dino/privacy.html:89` the reworded sentence says the answer count is "described next", but another item comes first (reviews/704b-high.md #5)
- `.github/scripts/publish-store-books.test.mjs:563` neither `test-map.json` nor `release-scripts.yml` runs the B3 test when `privacy.html` changes; the same gap as 704b-high.md #4 (reviews/704b-check.md #1)
- `.claude/test-map.json:216` a list-only change still runs no node test that reads the list (reviews/s704d-medium.md #1)
- `tools/test-targets.ps1:139` a malformed list makes `-Checks` print no lines (reviews/s704d-medium.md #2)
- `tools/test-targets.ps1:153` PowerShell 5.1 decodes node output as non-UTF-8 (reviews/s704d-medium.md #3)
- `tools/test-targets.ps1:61` `Get-ShipRuns` still pipes names, so 5.1 hands a non-ASCII name to `ship-targets.mjs` as `?`; old behaviour, and no tracked file name is non-ASCII today (not a numbered finding in reviews/s704d-medium.md)
- tests/Dino/DinoReader.Tests/CornerTabsLabelFitTests.cs:12 the tests only check that the source text holds the call strings and the formula, so they cannot fail on wrong behaviour; a pure Core helper for the shrink size would give a real test (reviews/s704e-high.md #1)
- src/Dino/DinoReader.App/CornerTabs.cs:94 the shrink has no lower limit, so a long word in a narrow column can get very small (reviews/s704e-high.md #2)
- src/Dino/DinoReader.App/CornerTabs.cs:84 `FitBarLabel` reads and sets `FontSize` without the "Grid only while Handler is attached" guard the app `CLAUDE.md` asks of `CornerTabs`; harmless, it does nothing with no handler (reviews/s704e-high.md #3)
- tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs:158 the E3 test only greps `GalleryPage.xaml.cs` for the call text, so it cannot fail on behaviour (reviews/s704e-high.md #4)
- tests/Dino/DinoReader.Tests/TurkishLanguageTests.cs:134 `new CultureInfo("crh")` is not a defined culture on every Windows version and can throw there (reviews/s704e-high.md #5)
- src/Dino/DinoReader.Core/TurkishRules.cs:70 a speaker followed by a listener that is not in the first-name list ("dedi Pip Zeki'ye") still gets no speaker, the same silent miss as before (reviews/s704e-high.md #6)
- `.github/workflows/dinoreader-ios-sim.yml:1159` `exit 1` runs before the `[Record] intro` and `[Shelf]` dumps, so they are skipped when this step fails (reviews/s704c-high.md #2)
- `.github/workflows/dinoreader-ios-sim.yml:1149` the forbidden check passes with no warning when the log could not be read (reviews/s704c-high.md #3)
- `.maestro/dino/helpers/open-store-book.yaml:24` a missed tap on All books waits the full 30 s with no touch, long enough for a 20 s lock (reviews/s704c-high.md #4)
- `.maestro/dino/helpers/locks-by-itself.yaml:32` the 8 s early-lock wait counts from when the chip is seen, not from the unlock, so a slow simulator can go red on a correct build (reviews/s704c-high.md #5)
- `.maestro/dino/ios-notify-ask-unlock.yaml:28` the clean-up checks `LockChip` straight after `ReadingBack`, so it can skip the lock; the comment at line 10 names a flow that does it differently (reviews/s704c-high.md #6)
- `.maestro/dino/ios-notify-ask-unlock.yaml:3` the LIMIT line still says the iOS job reads no log line; the same is in `ios-lock-gate-card.yaml:3` and `ios-preview-language.yaml:8` (reviews/s704c-high.md #7)
- `.github/workflows/dinoreader-ios-sim.yml:1154` a forbidden marker ending in `=` would never match on iOS, unlike the Android matcher; no flow has one (reviews/s704c-high.md #8)
- `docs/plan/slices/704-dino-small-review-findings.md:147` some C3 and C4 "fixed" or "closed" lines describe code already on the base or in files this part does not change (reviews/s704c-high.md #9)
- `.github/workflows/dinoreader-ios-sim.yml:1153` the skip compares whole lines while the check matches by word boundary, so a list with `close-question-no-crash` and `first-run-to-settings` would fail; no iOS list holds both (reviews/s704c-medium.md #1)
- `.github/workflows/dinoreader-ios-sim.yml:1153` the skip turns the guard off for the whole list, including the flow that forbids the line (reviews/s704c-medium.md #2)
- `.github/workflows/dinoreader-ios-sim.yml:1158` a skipped marker is not counted in the step summary (reviews/s704c-medium.md #3)
- `.github/workflows/dinoreader-ios-sim.yml:1153` the expected markers are read again on every loop pass (reviews/s704c-medium.md #4)
- `.maestro/dino/lock-store.yaml:100` the comment says the longest gap is about 3 s plus one swipe, but the cap limits only the settle wait (reviews/s704c-medium-2.md #1)
- `.maestro/dino/lock-store.yaml:99` the comment holds run history instead of only the rule (reviews/s704c-medium-2.md #2)
- `.maestro/dino/lock-store.yaml:106` the 300 is written on six swipes in three loops, so a later change can miss one (reviews/s704c-medium-2.md #3)

### Slice 698: Dino: the shop shows book titles, texts and previews in the story language (parts A, B)

- `src/Dino/DinoReader.App/StorePage.xaml.cs:83` `ShopContentLanguage` reads `Preferences` on each property read (reviews/s698a-high.md #6)
- `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:158` `BookInfo` and `BookLanguages` take direction only from the global handler (reviews/s698a-check.md #1)
- `tools/emulator/screenshot-frames.json:136` the three new frames' board names (Home_fa, All_fa, Book_fa) were not checked against the mock file names (reviews/s698a-medium.md #1)
- `.maestro/dino/dino-store-story-language.yaml:103` the final English check assumes the live catalogue still lists the three pigs title (reviews/s698a-medium.md #2)
- `src/Dino/DinoReader.App/Store/StorePage.Shape.cs:144` the author line keeps 13.5 on every size class, while the lines under it are resized (reviews/s698a2-medium.md #1)
- `tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:34` `ShopStoryLanguage.TextOf` is used by tests only, so the Farsi title, credits and about tests do not run the code the app reads them with, and "button and price labels stay English" is checked by source lines only (reviews/s698a2-medium.md #2)
- `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:170` the book page author line hides when the story language has no credits, while the card falls back to the book's own language (reviews/s698a2-medium.md #3)
- `.maestro/dino/dino-store-story-language.yaml:1` and `.maestro/dino/ios-store-story-language.yaml:1` the flow header says the shop has no language button, although the header shows a flag button (part A brief, no findings file)
- "Prices couldn't load" shows on the dev app (no store products; not checked) (part A brief, no findings file)
- tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:192 B5 stays unticked: no test runs a switch updating each page and the shelf or a restart keeping the pick, and the page wiring is checked on source text (reviews/s698b-high.md #2)
- src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs:81 a menu pick of the language already shown records no `shop_language_pick` (reviews/s698b-high.md #4)
- src/Dino/DinoReader.App/StorePage.xaml.cs:84 `ShopText` builds a full `BookText` on every `Title` and `Credits` read (reviews/s698b-high.md #6)
- src/Dino/DinoReader.Core/ShopStoryLanguage.cs:33 the "app text stays in the app language" test cannot fail on a real regression (reviews/s698b-medium.md #1)
- src/Dino/DinoReader.App/ShelfHeader.cs:362 on the Store home the title fit still reserves the shelf button's width, so the wider shop button can be squeezed on a narrow phone; not seen on a device (reviews/s698b-check.md #1)
- src/Dino/DinoReader.App/StorePage.xaml.cs:1213 unfolding with a book page open leaves the two-pane home's own button hidden until the book page is backed out (reviews/s698b-check.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:161 the shelf's flag tap counts no `UiControls.Language` (`origin/main` behaves the same) (cloud review on PR #2563, medium at `e34e9d199`, #3)
- src/Dino/DinoReader.App/Store/StorePage.ShopLanguage.cs:56 `ApplyShopLanguageButtons` sets the home button twice per call (same PR #2563 review, #5)
- src/Dino/DinoReader.App/ShelfHeader.cs:205 `ApplyFlagShape` sets the shelf colour on every non-shop apply, safe today (same PR #2563 review, #6)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1334 `ApplyBarHeaderRow` re-runs `ApplyLanguageButton` on every pass, idempotent (same PR #2563 review, #7)
- .maestro/dino/ios-store-story-language.yaml the flow title regex was unverified on a device; the Android flow has since passed on the emulator, the iOS one has not run (same PR #2563 review, #8)
- .maestro/dino/helpers/open-store-book.yaml the fast scroll in All books can jump past a card; two of seven emulator runs stopped there (likely, not proven; no app fault seen)
- src/Dino/DinoReader.App/ReadingPage.xaml.cs the tablet's `SideTitle` takes no script font, so a Farsi title there would likely draw in a system font (not seen on a device; predates this part) (reviews/s698b-medium2.md #1)
- src/Dino/DinoReader.App/Store/StorePage.Shape.cs:85 `ApplyHomeSizes` redraws the home without bolding it, so headings likely lose bold after a fold or resize; read from code, same on `origin/main` (part B brief, no findings file)
- Farsi card titles look lighter than the bold English ones: seen on the emulator, not compared with the board (part B brief, no findings file)
- The Windows VM run of the dino-store check failed at the store-fake redraw ("no book in All books has both a free preview and cards in its If you like this one row"); not confirmed whether `main` does the same (part B brief, no findings file)
- tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:427 the wiring between `StoryLanguages` and `StoryPick` is checked by text only, not that the read, write and remove lambdas all use `PickKey` (reviews/s698b-2-high.md #1)
- tests/Dino/DinoReader.Tests/ShopStoryLanguageTests.cs:435 the source check asserts exact text, so a parameter rename or a method-group subscription fails it with no behaviour change (reviews/s698b-2-high.md #2)
- src/Dino/DinoReader.App/StoryLanguages.cs:21 `Current()` and `Rules.Current()` mean different things and read alike; rename the field or the `StoryPick` method (reviews/s698b-2-high.md #4)
- src/Dino/DinoReader.Core/StoryPick.cs:15 the constructor takes four delegates with no null checks (reviews/s698b-2-high.md #5)
- .maestro/dino/helpers/open-store-book.yaml:57 the new `when: notVisible` guard waits about 6 s on every passing call (43 calls in 25 flows); a bare UP `scrollUntilVisible` should not (reviews/s698b-2-flowfix.md #1)
- .maestro/dino/helpers/open-store-book.yaml:54 a title swiped off by the centring costs the full 60 s before the UP scroll starts, and a missing title fails after about 120 s (reviews/s698b-2-flowfix.md #2)

### Slice 734: GitHub checks run only when the change can affect what they check (parts A, B, C)

- `.github/scripts/changed-since-pass.test.mjs:134` no end-to-end test of the skip decision (the success path of `filesSincePass` and the `build=` output) (reviews/s734b-high.md #2)
- `.github/scripts/changed-since-pass.mjs:174` a merge of `main` alone never re-checks the merged result (accepted, Decision 2) (reviews/s734b-high.md #3)
- `.github/scripts/pr-gate.mjs:39` a draft iPhone run now ends `success`, so it can supersede an older cancelled run on the same commit (reviews/s734b-check3.md #1)
- `.github/scripts/changed-since-pass.mjs:118` `readPullRequestPaths` takes the first 4-space `paths:` line under any trigger (reviews/s734b-check4.md #1)
- `.github/scripts/changed-since-pass.test.mjs:170` the real-workflow test counts items by the reader's own rule, so a badly indented line would still pass (reviews/s734b-check4.md #2)
- `.github/scripts/ship-targets.mjs:532` `releaseWorkflows` counts a release file by its own rule, apart from `shipTargets` (harmless: ignored files are filtered first) (reviews/s734a-high.md #1)
- `.claude/test-map.json:161` `site-checks.yml` lists `alexa/skill-package/**` and `tests/contracts/store/**`, which Worker tests read, but the test list never sends them to `worker-node`, so the PC run picks nothing for them (GitHub does run it) (reviews/s734c-high.md #1)
- `docs/plan/slices/734-checks-run-only-when-affected.md:139` C3 is ticked on unit tests only; the live pushes are under *Not yet verified* (reviews/s734c-high.md #2)

### Slice 719: Dino: the small review findings left open since Slice 704

- .github/scripts/check-reader-schema.mjs:22 `AnimalSoundTables.cs` and `AnimalSoundWords.cs` are not in `READER_SET`, although `KoreanNames.cs` reads animal names from them (reviews/s719-high.md #2)
- .claude/test-map.json:42 the local `dino-content` group runs only `AudioClipManifestTests`, while the CI job also runs `FarsiGlossaryTests` (reviews/s719-high.md #3)
- .claude/skills/create-dino-story/fa-forbidden.json:40 the `forms` list of one forbidden phrase leaves out five verb forms (reviews/s719-high.md #4)
- tools/dino/DinoReader.BookBuilder/BookCommands.cs:470 with `wholeWord`, compounds and stretched spellings are no longer caught (reviews/s719-high.md #5)
- tools/phone/check-flow-ids.mjs:72 `isBuiltFromName` accepts any capital or digit ending after a built prefix, so a misspelled id passes (reviews/s719-high.md #6)
- tools/phone/check-flow-ids.mjs:122 missing space in `) :textExists(` (reviews/s719-high.md #7)
- src/Dino/DinoReader.Core/Story.cs:60 deleting `PageDraft.cs` leaves `PageRegion.Toggled()` and `ImportedText.PageText` (`ImportedText.cs:7`) with callers only in tests (reviews/s719-2-high.md #5)
- .github/scripts/publish-store-books.mjs:1924 a book skipped for an inside-picture, high-res-picture or shared-id problem still shows `<text hidden>` as the reason (reviews/s719-2-check.md #1)
- .github/workflows/tools-selftests.yml:351 with no `if:`, the download-hold self-test is skipped when an earlier setup step fails, while the test steps after it still run (reviews/s719-2-check.md #2)
- content/dino/happy-birthday-seagull/audio/ko/manifest.json:782 it and good-enough still speak their Korean ending and now-story lines with a sentence-like title bare; they need `spoken` forms and 4 new clips (reviews/s719k-content-high.md #1)

### Slice 733: Mac jobs: publish Dino without the iPhone build, and retry every step (parts A, B, C, D, E, F, G)

- (part A) `reviews/s733a-high.md` finding 2: `mark_ios` can log "Marked ..." when the tag lookup failed, because `|| echo` turns off `set -e` inside it.
- (part A) `reviews/s733a-high.md` finding 3: `name-cancelled-builds-dino` still fails attempt 2 when the iPhone build was cancelled, so a release that published fine ends with a red run; the slice and `.github/CLAUDE.md` do not say so.
- (part A) `reviews/s733a-high.md` finding 4: the already-published guard gives a bare `gh` error if the draft is missing, and prints no line saying the store and Play jobs are left out on purpose.
- (part A) `reviews/s733a-high.md` finding 5: the workflow wiring test only matches strings; the `mark_ios` and `seed_ios_marker` shell has no test.
- (part A) `reviews/s733a-high.md` finding 6: the reviewer did not re-check the `release-shared.yml` claim that its draft step skips a published release (`proceed=false`).
- (part B) High review finding 6: `ios-sim-install-maestro.sh:21` the fallback `bash '$0' --from-zip` re-runs the script tail (`GITHUB_PATH` append, `maestro --version`) and the parent runs it again; the checksum line format (`grep ' [*]?maestro\.zip$' | shasum -c -`) and the 150 s limit for the 349 MB release zip plus unzip were not shown on a Mac.
- (part B) Check pass finding 1: `.github/scripts/retry.mjs:111` the `::error::<label> failed after <n> tries` line is also printed for a `--cause none` call, so a best-effort upload that the step turns into `exit 0` or `|| true` leaves a red error annotation on a green job; should be `::warning::` when `options.cause === 'none'`.
- (part B) Check pass finding 2: `.github/workflows/dinoreader-ios-sim.yml:62` the comment says the step caps (build 45 + boot 10 + warm-up 20 + flow 200 = 275) fit inside the job, but the boot cap is now 22 and the book fetch 41, so the sum is about 287 (332 with release_spans) and can pass the 330/360 job limit in a run where every retry is used; update the comment and the arithmetic.
- (part B) Extra check finding 1: `docs/plan/slices/733-mac-jobs-retry-every-step.md:87` the `third review:` line renders as part of the B4 item (no bullet or blank line); kept as is on purpose.
- (part B) Merge check finding 1: `.github/scripts/ios-sim-install-maestro.sh:27` `--from-zip` should exit after `install_from_zip` (the same fallback as high review finding 6).
- (part B) Merge check finding 2: `.github/workflows/dinoreader-ios-sim.yml:359` `duo_upload` passes `--cause none` although a failed upload fails the run, so a GitHub upload outage there writes no outside-cause marker.
- (part B) Merge check finding 3: `.github/scripts/retry.mjs:59` the child runs detached and the helper forwards no SIGTERM/SIGINT, so a cancelled job may leave the child group running.
- (part D) Finding 1: `.github/scripts/mac-preflight.test.mjs:75` the test 'the real marker line goes to GITHUB_ENV on failure only' cannot fail on what it names: it runs an unknown job (exit 2), checks no file was written and greps the source for `OUTSIDE_CAUSE_LINE`; the default `writeMarker` (`mac-preflight.mjs:82`) is never run. Should run `preflight()` with a fetch that answers 503 and `GITHUB_ENV` set, then read the file.
- (part D) Finding 2: `.github/scripts/mac-preflight.mjs:22` the 'Cloudflare (book store)' probe asks only the Worker; the book fetch also runs `wrangler r2 object get --remote` against the Cloudflare API, which is never probed, so an outage there passes the preflight and then costs a Mac.
- (part D) Finding 3: `.github/scripts/mac-preflight.mjs:19` the Java probe is the fixed `aka.ms` redirect for microsoft-jdk-21 macOS aarch64, not the URL `setup-java` resolves from its manifest (same vendor, not the same URL). From the review sandbox the proxy blocked aka.ms, Maestro, Homebrew, the Worker and the .NET hosts, so it could not check them.
- (part E) `reviews/s733e-high.md` finding 1: `.github/scripts/pr-gate.mjs:158` `standMinutesFor` lets any failed Actions job with the marker stand 45 minutes, even in workflows `rerun-no-runner` never reruns, or after the one rerun failed again, so the gate waits for a rerun that will not come.
- (part E) `reviews/s733e-high.md` finding 2: `.github/scripts/pr-gate.mjs:127` `readFailedJobs` makes one jobs API call per failed run on every poll while the gate is failing with nothing running (up to 45 minutes); it could cache by run id.
- (part E) `reviews/s733e-high.md` finding 3: `.github/scripts/rerun-no-runner.mjs:100` `readEarlierJobs` has no test with a partial-rerun job list (only the rerun jobs, or carried-over jobs); the real rerun is on the not-yet-verified list.
- (part E) `reviews/s733e-high.md` finding 4: `.github/scripts/pr-gate.test.mjs:1` the tests cover the pure functions only; nothing runs `main()`, so the wiring of `standMinutesFor` into `failureHasStood` (45 against 10) is untested.
- (part C) `reviews/s733c-high.md` finding 1: `.github/scripts/setup-retry.test.mjs:55` the test never checks the fallback step's body (the Java `JAVA_HOME_21_arm64` branch, the Node major match) or that the original `if` is kept on tries 2 and 3 and on the wait steps.
- (part C) `reviews/s733c-high.md` finding 2: `.github/workflows/store-screenshots.yml:114` (also `dinoreader-ios.yml:129` and `:173`, `dinoreader-ios-sim.yml:96` and `:189`) the 2-minute limit on checkout and `setup-dotnet` is a guess; a slow Mac runner could pass it three times and fail a job that used to pass.
- (part C) `reviews/s733c-high.md` finding 3: `.github/scripts/ship-targets.test.mjs:1431` the relaxed `continue-on-error` guard accepts any checkout or setup action within its line window, so an unrelated `continue-on-error` near a setup step passes; it should match the step's own `id`.
- (part C) `reviews/s733c-high.md` finding 4: `.github/workflows/dinoreader-ios-sim.yml:77` the recorded worst case is 456 min against a 360/330 job limit, so a run whose every try fails ends at the job limit and the `Outside cause` step does not run.
- (part G) `reviews/s733g-medium.md` finding 1: a finished run whose log stays unreadable and that has a job which failed in another way (not a no-runner one) still keeps its batch; no real run of that kind with an unreadable log was found.
- (part F) `.github/workflows/dinoreader-ios-sim.yml:708` the second Duo try runs on the same simulator with no restart, so a stuck simulator or a left-over alert would fail it the same way; not reproduced (reviews/s733f-high.md #3)
- (part F) `.github/workflows/dinoreader-ios-sim.yml:704` the fit check does not count a failed try's diagnosis, kill grace and picture upload (reviews/s733f-high.md #4, reviews/s733f-medium-2.md #1)
- (part F) `.github/workflows/dinoreader-ios-sim.yml:630` `DUO_STEP_START` is taken after the step's setup, so those seconds are not counted against the step limit (reviews/s733f-medium-2.md #4, reviews/s733f-medium.md #3)
- (part F) `.github/workflows/dinoreader-ios-sim.yml:596` a failed upload marks the try failed, so a flow that passed runs again whole (reviews/s733f-medium.md #2)
- (part F) `.github/workflows/dinoreader-ios-sim.yml:631` `DUO_FLOW_COUNT=7` and the literal 1200 repeat the flow glob and the flow limit, and nothing checks them (reviews/s733f-high.md #7, reviews/s733f-medium-2.md #2)
- (part F) `.github/workflows/dinoreader-ios-sim.yml:690` after a second try the draft can hold one try's video beside the other try's `commands.json` (reviews/s733f-high.md #6)
- (part F) `.github/scripts/ios-sim-store-shots.sh:723` when shot 1 (which fills the shelf) fails twice, every later shot still runs twice on a short shelf and uses up the budget (reviews/s733f-high.md #5)
- (part F) `.github/scripts/ios-sim-store-shots.sh:717` no single end-of-device error line when every attempted shot or clip failed (reviews/s733f-medium.md #4)
- (part F) `.github/scripts/ios-sim-duo-retry-fits.test.mjs:85` the workflow wiring test does not check the 5th argument or the `flow_index` increment (reviews/s733f-medium-2.md #3)
- (part F) `.github/scripts/ios-sim-duo-retry-fits.test.mjs:10` the test calls plain `bash` with a Windows path, which from PowerShell may resolve to WSL bash; not run that way (reviews/s733f-high.md #8)

### Slice 731: Dino: a sideways swipe on the caption card does not turn the page

- src/Dino/DinoReader.App/ReadingSurface.cs:615 The open book's right-page words probably have the same dead swipe (older than this change). (reviews/s731-high.md #2)
- src/Dino/DinoReader.Core/CaptionDrag.cs:54 A curved swipe that starts upward turns nothing on the card but turns on the picture. (reviews/s731-high.md #3)
- src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:57 Unconfirmed: the iOS pan decides from `TranslationInView` inside `ShouldBegin`; on the iOS simulator (2026-12-25, run 51804350929) card swipes turned one page, but the log line `text-card swipe holds the scroll` was not obtained. (reviews/s731-high.md #4)
- docs/plan/slices/731-dino-swipe-on-caption-card-turns-page.md:33 Work item 1's iOS and Windows answer is not recorded; what is known is now under *Findings so far*; the iOS simulator swipe ran on 2026-12-25 on the built code, and the Windows head is still not run. (reviews/s731-high.md #6)
- src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:45 Unconfirmed: iOS card swipe now needs 100 pt; the picture likely turns on a shorter flick. (reviews/s731-check.md #1)
- src/Dino/DinoReader.App/PictureTextPages.cs:946 A second finger can likely still turn the page through the card's padding or the picture (older than this change). (reviews/s731-check.md #2)
- src/Dino/DinoReader.App/AndroidCardScroll.cs:101 With a thumb resting elsewhere, a one-finger card swipe is ignored on Android but turns on iOS. (reviews/s731-check.md #3)
- src/Dino/DinoReader.App/Platforms/iOS/IosCardScroll.cs:45 No space between the statement and its trailing comment. (reviews/s731-check.md #4)

### Slice 701: Dino: onboarding redesign (parts A, B, C, D, E, F)

- src/Dino/DinoReader.App/StoreClient.cs:871 code left dead by the picker removal (`RemoveFromShelfAsync`, `allowQuick`, `BookAccess.FirstRunOffer`); left for a later cleanup, small (reviews/701a-high.md #4)
- src/Dino/DinoReader.App/OnboardingSteps.Route.cs:244 comments and docs still describe the old setup (also `Testing/CLAUDE.md`, `DinoTestCommands.FirstBooks.cs`, `StoreClient.cs`); wording only, small (reviews/701a-high.md #5)
- tools/desktop-vm/checks/dino-onboarding.ps1:33 `Press-Present` presses a button with empty bounds, so the check no longer proves "All books" and "Get" can be reached; check script only, small (reviews/701a-check2.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:345 the Ctrl+L failure text and the comment at line 327 still name the `LockChip`; failure wording only, small (reviews/701a-check2.md #2)
- .maestro/dino/ios-onboarding-phone.yaml:5 the LIMIT comment still speaks of the removed "always on" chip text; comment only, small (reviews/701a-check2.md #3)
- tools/desktop-vm/checks/dino-onboarding-keys.ps1:1 the header says the check "returns at once" after a done first run, but it throws; comment only and older than this change, small (reviews/701a-check2.md #4)
- tools/desktop-vm/checks/dino-keyboard.ps1:267 will likely fail on the Store tab because `main`'s Windows Store hides the lock chip (not caused by this part; `Test-UnlockedCornerShown` can replace the check; found on the way, not run)
- tools/phone/check-flow-ids.mjs reports `FilterSheetKidsFavourite` as missing (`store-home.yaml`:104, `store-tablet.yaml`:148) because it cannot follow the id chosen by a condition at `src/Dino/DinoReader.App/Store/StorePage.Filter.cs`:226; the same on `main`, not caused by this part
- tools/desktop-vm/checks/dino-store.ps1:166 would tap the lock and lock an already unlocked Store, same cause (`Test-UnlockedCornerShown` can replace the check; found on the way, not run)
- tools/dino/new-books-push/send.mjs:88 an old-shape week state can be recounted to include books already announced; a one-time transition, avoided by a merge before 26 December 2026 03:00 UTC or after 27 December 05:45 UTC (#2527 merged 2026-12-25), small (reviews/701c-high.md #2)
- src/Dino/DinoReader.App/OnboardingNotifyPage.cs:203 the blocked state can leave an empty tinted panel with very large text or a short window, small (reviews/701c-high.md #3)
- src/Dino/DinoReader.App/OnboardingListenPage.cs:620 Enter as Continue is not counted on Windows (reviews/701b-high.md #5)
- src/Dino/DinoReader.App/OnboardingListenPage.cs:530 `ReadIn` lacks the `_left` check that Continue and Space have, so a flag tapped just after Continue restarts the audio (reviews/701b-high.md #6)
- tests/Dino/DinoReader.Tests/OnboardingSampleTests.cs:55 `page.jpg` is only checked to exist, not to be the published picture (reviews/701b-high.md #7)
- src/Dino/DinoReader.App/SentenceBoxes.cs:18 the Android `Read` and `ShowLine` exceed the 30-line method rule (reviews/701b-check.md #2)
- src/Dino/DinoReader.App/OnboardingListenPage.cs:444 the panel is not refitted on a text size change in place; not reproduced (reviews/701b-device-check.md #1)
- src/Dino/DinoReader.App/OnboardingListenPage.cs:436 pixel rounding could make the panel's text scroll by a pixel or a line; inferred, not reproduced (reviews/701b-device-check.md #2)
- src/Dino/DinoReader.App/OnboardingVoicePage.cs:279 Windows: a held Enter that left the listen step can press Record on the voice page; not reproduced (reviews/701b-device-check2.md #1)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:1514 Windows: Ctrl+Tab and Ctrl+1 to 4 still switch tab under the layer, so T1 is left, small (reviews/701d-high.md #2)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:728 a lock press at T5 with no layer up, or while another action is running, ends the tour, small (reviews/701d-high.md #3)
- src/Dino/DinoReader.App/Tour/TourSession.cs:40 `tour_step` is counted before the step's layer shows, small (reviews/701d-high.md #5)
- src/Dino/DinoReader.App/Tour/TourSession.cs:1 `TourSession`, `TourLock` and `TourOverlay` have no unit tests, small (reviews/701d-high.md #6)
- src/Dino/DinoReader.App/Tour/TourSession.cs:244 the Store is pulled for a free book only once per run, with no hint afterwards, small (reviews/701d-medium.md #2)
- src/Dino/DinoReader.App/Tour/TourSession.cs:291 after backoff the ring can be up to 5 s late, small (reviews/701d-medium.md #3)
- src/Dino/DinoReader.Core/TourSteps.cs:179 T1's baseline is never reset outside the test rewind, small (reviews/701d-medium.md #4)
- src/Dino/DinoReader.App/Tour/TourSession.cs:205 after setup and between steps the lock hold drops for one poll, small (reviews/701d-check.md #1)
- src/Dino/DinoReader.App/Tour/TourOverlay.cs:123 a screen reader may announce a pop-up not yet shown, then stay silent when it shows, small (reviews/701d-check.md #2)
- src/Dino/DinoReader.App/Tour/TourSession.cs:12 comments still say the layer is removed (also `src/Dino/DinoReader.App/CLAUDE.md`), small (reviews/701d-check.md #3)
- src/Dino/DinoReader.Core/TourGeometry.cs:108 "0:30" may clip at a large system text size, small (reviews/701d-check2.md #2)
- src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:51 the tour begins after the question with no second check that the shelf is still unlocked, so a lock right after the answer saves T1 and counts `free_book` with nothing shown (reviews/701f-high.md #1)
- src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:40 if a modal stays up past the shelf wait (about 4.8 s), the tour is not offered again until a lock and a new unlock (reviews/701f-high.md #2)
- src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs:31 `RunUnlockStepsAsync` is about 32 lines and does more than one thing (reviews/701f-high.md #3)
- docs/plan/slices/701-dino-onboarding-redesign.md:417 the order of question, tour and lock close is unit-tested only by source-text checks; the Android and iPhone flows have run since the review, the Windows check has not (reviews/701f-high.md #4)
- src/Dino/DinoReader.App/OnboardingVoicePage.cs:89 on layouts that are not paired, Skip is drawn over the record button's row with no width cap, so a long word in a large system font could reach over the button (reviews/701e-high.md #3)
- tests/Dino/DinoReader.Tests/OnboardingShapeTests.cs:76 no row of this test uses a real Windows window size any more (reviews/701e-high.md #4)
- src/Dino/DinoReader.App/Tour/TourOverlay.Wide.cs:109 `LogPlaced` builds its log line on every layout pass, also in release builds where nothing records it (reviews/701e-high.md #5)
- src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs:23 during the Duo tour the Reorder layer's cells sit about 23 px off the covers; no tour step opens Reorder (reviews/701e-medium.md #1)
- src/Dino/DinoReader.App/Tour/GalleryPage.TourWide.cs:46 a tile whose book is not found keeps its fold padding until it is bound again (reviews/701e-medium.md #2)
- src/Dino/DinoReader.App/FirstRunPage.xaml.cs:197 in a sideways phone window the first language page is not laid out for about 2 s after start on a Debug emulator. Likely cause, read from code and frames: the page's shell is measured before the first `LayOut`/`Place`. Part E did not change the file (seen on the emulator, not from a review file).
- tools/desktop-vm/checks/dino-old-user-tour.ps1:4 its comment says `dino-onboarding-keys` leaves the tour done; it now leaves it at T1 (reviews/701e-merge.md #2)

### Slice 723: Dino: the test sound packs carry the app's reader version

- `.maestro/dino/update-blocked-by-sound-reader.yaml`:15 the `skipped_schema` log marker no longer pins the two numbers (app:book), so a gate that wrote the wrong pair would still pass (reviews/s723-high.md #1)
- `docs/plan/slices/723-dino-test-sound-packs-carry-the-reader-version.md`:11 Touches lists `DinoTestCommands.cs`, which the diff does not change (reviews/s723-high.md #3)
- `.maestro/dino/reading-sound-getting.yaml`:60 the last log marker fits only because of the runner's default 40 s log wait; a shorter `-LogTimeoutSeconds` would fail the flow, and the comment does not name the margin (reviews/s723-medium2.md #1)

### Slice 725: Dino: first-run language names are cut off, and the iPad onboarding flow fails

- src/Dino/DinoReader.App/OnboardingSteps.Languages.cs:276 `FitName`: sideways in 3 columns "Nederlands", "Українська" and "Português" are drawn at roughly 55-70% of the other names although there is spare room; cause not established (likely the fit shrinking more than needed; read from the picture, not measured); small (S21 check 2026-12-25, board card bug-language-names-shrunk-sideways)

### Slice 735: Dino: a recording survives a failed save

- `RecordPage.cs`: with an unsaved take on a page that is not visible, only `shown` is counted, no outcome.
- `RecordPage.cs`: "Record again" over an unsaved take drops it with no `left_unsaved` count.
- `RecordSaveRulesTests.cs`: the "Keep the old one" test covers only the slot's Drop, not the page's count and file delete.
- `RecordPage.cs`: Undo of "Use Dino's voice" drops a held new take on another line and leaves its temp file (older than this slice; needs record, stop and Undo within 4 seconds).
- `RecordPage.cs`: the edge swipe can turn on again if the page redraws while a save is in flight. The other redesign-review notes are in `s735-check-redesign.md`.
- `RecordSplitTests.cs`: the source check of the saving rule would still pass if the condition were inverted.
- `RecordPage.cs`: during a save from Next or Finish the recorder state stays idle and the wait overlay only shows after 500 ms, so Skip and Record again stay live for that time (`SkipAsync` and `StartRecordingAsync` do not look at `_busy`). Read in the code, not run.
- `RecordPage.cs`: when a first take does not save, the dialog opens while the state is still `Stopping`, so the recording layout is what shows behind it. Read in the code, not run.

### Slice 749: Dino Sonos: Sonos calls a method the service does not support

- worker/sonos-fault-usage.ts:34 the 20 unanswered action names are copied by hand from the Sonos WSDL (reviews/s749-medium.md #1)
- worker/sonos-fault-usage.test.mjs:60 the test's name list duplicates the production list (reviews/s749-medium.md #2)
