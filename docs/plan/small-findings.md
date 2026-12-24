# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

The lines open on 2026-12-21 are planned in Slice 704 (`docs/plan/slices/704-dino-small-review-findings.md`); those added after it, up to 2026-12-23, in Slice 719 (`docs/plan/slices/719-dino-small-review-findings-since-704.md`).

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
- tools/emulator/test-store-captions.ps1:145 A caption that shrinks is printed but does not fail the test (reviews/s714-check.md #1)
- tools/emulator/store-captions.ps1:8 The help text still says the Play phone band is 15% and the status bar is cut off; the comment at line 58 is out of date too (reviews/s714-check2.md #1)
- dino-marketing store-listings/screenshots/dino/phone-captioned/ko/store-dino-phone-2-voices.png:1 Korean captions wrap inside a word; Chinese shot 3 leaves one character alone (reviews/s714-dm-medium.md #1)
- dino-marketing store-listings/screenshots/dino/phone-captioned/uk/store-dino-phone-1-picture.png:1 Small one-line captions in pl, ro, uk, ru, ar, fa (reviews/s714-dm-medium.md #2)
- dino-marketing store-listings/screenshots/dino/phone/store-dino-phone-6-ages.png:1 Menu dots cover part of two book titles on the two column phone shelf (reviews/s714-dm-medium.md #3)
- dino-marketing store-listings/screenshots/dino/phone-captioned/ko/store-dino-phone-1-picture.png:1 Korean captions break inside a word; Chinese shot 3 leaves one character alone (reviews/s714-dm-high.md #1)
- dino-marketing store-listings/screenshots/dino/phone-captioned/uk/store-dino-phone-1-picture.png:1 Captions in uk, ro, ru, pl, ar, fa are forced onto one small line; the cause is `$MaxLineHeights = 3.0` (`tools/emulator/store-captions.ps1:39`), two lines measure 3.35 x the font size in Andika and 3.25 x in Vazirmatn (reviews/s714-dm-high.md #2)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-4-language.png:1 Shot 4 says "15 languages" in all 21 languages (reviews/s714-dm-high.md #3)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 White menu circles cover the ends of printed titles on the covers (reviews/s714-dm-high.md #4)
- dino-marketing store-listings/screenshots/dino/phone-captioned/en/store-dino-phone-6-ages.png:1 Beside "My stories" is a pill holding only a lock icon (reviews/s714-dm-high.md #5)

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
