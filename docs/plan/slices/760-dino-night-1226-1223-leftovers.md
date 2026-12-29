### Slice 760: Dino: leftovers from night 2026-12-26-1223

**Product:** Dino

*Built 2026-12-29, merged as PR #2732 (d813d79f9); only item 14 is open, and it waits on the owner (one listen).*

*Planned by the feedback loop, 2026-12-27. Entry and line numbers are in [the note](../notes/2026-12-26-1223-feedback-loop.md). Items marked (check first) come from the audit and were not re-read by the loop: confirm, then fix or tick with the reason.*

*Checks of items 1, 3, 4 and 17 passed on 2026-12-29.*

**Untried:** none

**Analytics:** none: fixes to checks, records, tooling notes and layout of existing screens; no new screen, button or choice

**Migrations:** none

**Touches:** `tools/**`, `docs/plan/**`, `.github/**`, `site/dino/index.html`, `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/**` (item 16, small), `tests/Dino/DinoReader.Tests/**` (item 16, small), `.maestro/dino/**` (items 2, 3 and 16, small), `docs/analytics/**` (item 16, small), `worker/sonos-fault-usage.ts` (item 16, small), `worker/sonos-fault-usage.test.mjs` (item 16, small), `.claude/test-map.json` (small)

## Work

- [x] 1. (check first) The iOS simulator step "Cold-start the app without Maestro" hit its 6-minute limit in three runs on different branches. Find the cause; the only record is one line in the Slice 741 file.
  - Found (run logs 52058399324 and 52051092184, read 2026-12-29): the step lost its 6 minutes in one unbounded `xcrun simctl` call each time, but not the same one: in the first the call after the 20 s sleep never answered (no `cold start: app alive` line, launch had taken 15 s), in the second `simctl launch` itself took 5.5 min (03:41:19 to 03:46:48). Likely a wedged CoreSimulatorService on the Mac; the logs show no cause. Changed: the launch and the `launchctl list` call run through `retry.mjs` with their own limits (90 s and 60 s, 2 tries), the step limit is 10 minutes (`.github/workflows/dinoreader-ios-sim.yml`, test `ios-sim-scheme-approval.test.mjs`).
  - Verified on `main`, 2026-12-29 (run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52577587012, iPad Pro 13-inch, `ios-open-book-swipe-back.yaml` PASS): the cold-start step took 59 s, its log shows both `retry.mjs` commands and `cold start: app alive after 20 s`, no timeout. The same line is in six other runs after the merge.
- [x] 2. (check first) The "open book" test link reached the app 41 s late; only a retry was added. Find why.
  - Found in the job log of run 52053027210 (iPad simulator, `ios-open-book-swipe-back.yaml`; the record is the night's `slice-741.md`): the `openLink` step finished at 04:12:06.45 and "Open" was tapped at 04:12:11.58, but the app logged `HOOK fold-state ok duo-inner` only at 04:12:47.28. Its main thread answered test queries at 04:12:41, so the app was not frozen: the 41 s went by before iOS handed it the link. The log does not say why iOS held it; likely the "Open in Dino?" sheet, which item 3 takes away. The retry stays. No code change here.
- [x] 3. (check first) iOS "Open in Dino?" sheet failed the Slice 757 and Slice 596 iPad checks: apply the iPhone Duo suppression to every simulator run.
  - Found: the Duo run wrote the URL-scheme approval and Reduce Motion before the first boot (`ios-sim-store-prefs.sh` through `SIM_BEFORE_BOOT_SCRIPT`); the plain boot step and a replacement simulator did not. Changed: the plain boot step now passes the same script with `STORE_PREFS_SCHEME_ONLY=1` (approval only, no Reduce Motion, so the plain flows behave as before), and `ios-sim-replace.sh` `use_scheme_approval` does the same for a replacement simulator unless the caller (the Duo replace script) already chose its own boot script. Test `.github/scripts/ios-sim-scheme-approval.test.mjs`.
  - iPad run on main, checked 2026-12-29: no "Open in Dino?" sheet, scheme approval written before the first boot, flow passed ([run 52577587012](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52577587012)).
  - Replacement simulator, checked 2026-12-29 with `force_sim_loss=true` on an iPad Pro 13-inch ([run 52609518908](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52609518908), attempt 3): `REPLACEMENT SIM` in the log, the scheme approval written on both simulators, and a `dino-test://` link reached the app on the replacement (`HOOK fold-state ok none`) with no "Open in Dino?" sheet. The run itself is red for another reason, see *Small review findings*. An earlier try, run 52598558222, never got a Mac.
- [x] 4. (check first) The book page "Languages" heading differs from design board 5. The mock wins: build it as drawn.
  - Found (board 5 `Book_fa.dc.html`): buttons, then "About this book" (16, semibold) and the blurb, then "Languages" (16) and the flags, all in the page column. The phone-size page had the flags beside the cover under the info and neither heading. Changed: `PlaceBookHeadings` (`Store/StorePage.BookPage.cs`, called from `ApplyBookPageSizes`) moves both headings and the flags into the page column around the blurb on a one-pane page whose blurb is not beside the cover; Windows and two panes keep their placement. Both headings' texts (`BookPage_About`, `TourWide_LanguagesTitle`) already exist in every app language, so no new string.
  - Changed while building: the first S21 run failed (neither heading showed and the flags were beside the cover), because a phone's sizes never change from the start, so `ApplySizes` never ran there. The `StorePage` constructor now calls `PlaceBookHeadings(_sizes)`; a test in `StorePaneRulesTests.cs` fails without it; `store-book-page.yaml` now asserts both headings.
  - Verified on the S21, 2026-12-29: `PASS store-book-page (119.0 s)`; the picture shows buttons, "About this book", blurb, "Languages", flags, as on board 5.
  - Verified on an iPhone simulator, 2026-12-29: `store-book-page.yaml` PASS (121 s) in run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52463341138. That run is red because of another flow in it, `ios-open-book-swipe-back.yaml` started without the iPad it needs.
- [x] 5. (check first) The Slice 704a testing found three Windows large-text layout faults and one test-script fault. Confirm each is recorded, then fix.
  - Checked: all four faults are recorded in `docs/plan/slices/704-dino-small-review-findings.md` lines 130 to 135 and are open lines a to d of `docs/plan/slices/746-dino-small-review-findings-held-by-704-a-and-c.md` (lines 42 to 45), a planned slice that owns the fix. Not fixed here, as the batch brief says.
- [x] 6. `site/dino/index.html:161` says the Books tab is behind the grown-ups' gate (it is not), and lines 163, 169 and 173 say fifteen languages (there are 22). Correct all of them.
  - Fixed `site/dino/index.html`: the grown-ups line names the Store and Settings tabs (not Books), the meta description, the card and the heading say 22 languages, the chips list holds all 22 (Italian, Polish, Ukrainian, Romanian, Turkish, Korean, Hindi added), and the line below says "all 22". Prices and other claims untouched. The Alexa and other pages with "fifteen" (`site/index.html` is RTST's) were not part of this item.
- [x] 21. Two tests in `.github/scripts/ios-sim-duo-replace.test.mjs` fail on every Windows checkout (CRLF); noted only as a small finding in the Slice 750 file.
  - Already fixed: `.github/scripts/ios-sim-duo-replace.test.mjs:11` turns CRLF into LF when it reads the workflow (`replaceAll('\r\n', '\n')`); with the workflow file turned to CRLF all 16 tests pass (run 2026-12-29).
- [x] 7. `src/Dino/DinoReader.App/CLAUDE.md` has no Android Debug build command (no `install-debug` or `BuildOnly` line, read 2026-12-27).
  - Added the "Android Debug build" paragraph to `src/Dino/DinoReader.App/CLAUDE.md`: `pwsh tools/emulator/install-debug.ps1 -App dino -BuildOnly` (flags as in `tools/emulator/README.md` and `tools/CLAUDE.md`, nothing new).
- [x] 8. (check first) Editing `src/Dino/DinoReader.App/Testing/CLAUDE.md` changed the device build key, so a device run was refused as stale. Leave `.md` files out of the key.
  - Found: `Get-BuildInputTree` (`tools/emulator/build-cache.ps1`) takes the whole `src` tree, so a CLAUDE.md under it changed the key. Changed: the throw-away index drops every `.md` except under a `Resources` folder (`$script:BuildKeyIgnoredPathspecs`, a wildcard in the csproj can pack those); checked with git on a sample repo (only `src/Resources/Raw/p.md` and `src/a.txt` stay). Test lines added to `tools/emulator/test-build-key.ps1`.
  - Verified: the self-tests `test-build-key.ps1` and `test-worktree-mark.ps1` exit 0 in `pwsh` and `powershell`.
- [x] 9. Write in the emulator tool notes that `emu network speed` answers OK and does nothing; slowing the network needs `tc`.
  - Added to `tools/CLAUDE.md` (the "Device leftovers" and the `adb emu network speed` bullets): `network speed` answers OK and does nothing, slow a download with `tc` (`Start-DownloadHold`).
- [x] 10. (check first) GitHub checkout steps hung or hit job limits (28 min once; the 5-minute `scope` job; the 10-minute `shared-debug-hooks` job twice).
  - Found (jobs API, 2026-12-29): the `Checkout` step itself hung. `release-scripts` run 52101091359 `test` 29 min; `tools-selftests` run 52086311283 `scope` stopped at its 5 min limit (the next attempt took 13 s); `shared-debug-hooks` runs 51966796425 and 52072273734 `changed` stopped at 10 min; the same in `dinoreader-windows` run 52074777887 and `pr-gate` run 51961394817. None of these checkouts had a step limit or a second try; only the Mac jobs did (Slice 733 part f).
  - Changed: 10 gate jobs in `release-scripts`, `tools-selftests`, `shared-debug-hooks`, `dinoreader-windows` and `pr-gate` try the checkout 3 times (2 min each, waits of 20 s and 40 s, 7 min at most); `release-scripts` `test` has a 15 min limit, `actionlint` 10.
  - Still one checkout (`SINGLE_TRY_JOBS` in the test): `tools-selftests` `reader-schema-selftest`, `audio-alignment`, `content-from-bucket`, `flow-lint`, `tool-tests`, `selftests`, `selftests-slow`; `dinoreader-windows` `version`, `build`; `pr-gate` `all-checks`.
- [x] 11. An Android emulator left running (6 GB) held night slots idle for hours, and a second time kept the Windows VM checks from running. Stop an emulator that no lease holds.
  - Done: `tools/emulator/stop-idle.ps1` (`-Instance`, `-MinIdleMinutes 45`, `-DryRun`), with the pure verdict `Get-IdleEmulatorVerdict` in `tools/lease-common.ps1`. It stops only an emulator whose state file says `startedBy: start-warm` (an adopted one is never stopped), whose recorded `pid` and start time (`procStart`) still match, where that process or its child owns the port, with no live lease, no registered flows run, and a last-used stamp (`last-used-<serial>.stamp`, one per emulator) at least 45 minutes old. No stamp keeps it. Nothing is written before the stop, so `-DryRun` changes nothing.
  - Verified on the emulator: a dry run after use said `keep-not-idle-long-enough`; leased, `keep-leased`; an unleased dry run said `stop` and stopped nothing; the real run said `Stopped emulator pid 31904` and nothing else was stopped. `test-lease.ps1` passes in `pwsh` and `powershell`.
  - The ClaudeSkills part (the night driver runs the script) is in the list below the work items.
- [x] 12. (check first) Device helpers ignored a refused lease: one cleared app data on the shared emulator, another sent input into another run. Make raw `adb` writes respect the lease.
  - Done: `Test-AdbWriteArguments` (it reads a one-string shell command segment by segment) and `Get-AdbWriteVerdict` (pure) and `Assert-AdbWriteAllowed` in `tools/lease-common.ps1`; called from `Invoke-EmulatorAdbText` (`tools/emulator/common.ps1`, so `store-screenshots.ps1`, `reset-dino-language.ps1` and the others), from the phone `Invoke-Adb` for an emulator serial (`tools/phone/common.ps1`) and before the `pm clear` of `record-reel.ps1`. A write is refused when another owner holds a live lease and the caller's `RTST_DEVICE_OWNER` or `RTST_PHONE_OWNER` is set; with no owner variable the caller cannot be told from the holder and is allowed (reads are always free). Not changed: `tools/phone/*` writes to a real phone (its own `Assert-PhoneLease`).
  - Verified on the emulator: a write by another owner is refused (`adb write refused: emulator-5554 is leased by 's760-other' ... not by 's760'`, exit 1, nothing changed); after the release, `in-app language is en`, exit 0.
  - The ClaudeSkills part (the device-test agents export `RTST_DEVICE_OWNER`) is in the list below the work items.
- [x] 13. A 14 s check waited about 2 h in the PC test queue although short runs should skip the line, and one run ended with no result. Find why, and do not queue again what GitHub already passed.
  - Done here: the group `skill-size` (a 0.1 s node test, `.claude/test-map.json` line 20) is now `"short": true`, so it takes the short lock instead of the host line. The wait itself and the run that ended with no result live in the test tool, which is not in this repository.
  - The repo part (the `skill-size` group is short) is done; the rest is the ClaudeSkills part, in the list below the work items.
  - Checked: the group list's own `node .github/scripts/test-map.mjs check` passes. The wait in the queue is held by ClaudeSkills Slice 612 item 58, which owns the test tool.
- [ ] 14. Night fact still unchecked: the animal sounds on Windows were claimed before the report was read and never checked on real Windows. Play one on the Windows build and record the result.
  - Verified in the Windows VM: `dino-open-book` PASS (its first try failed at the setup voice step after a 60 s wait, cause unknown; the next two runs passed).
  - Result in the Windows VM: `dino-animal-sound` (new, `tools/desktop-vm/checks/dino-animal-sound.ps1`) FAILS: `pig.m4a` was copied and then deleted before the page turned. The VM has 0 sound devices, the likely cause.
  - On this PC, which has a sound device, the packaged `animal-pig.m4a` played to its end in the same Windows MediaPlayer, in a probe outside the app.
  - Not yet verified (the only thing left of this item): the app itself playing the animal sound on a PC with a sound device. No session can run it: the VM has no sound device, and `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md` keeps the checks off the PC's own desktop. So it is one listen by the owner, in *Not yet verified* below. The installed Store copy (1.150.15) has the recording in its package (`animal-pig.m4a`, read 2026-12-29).
- [x] 15. (check first) Read the Microsoft Store state in Partner Center (read only): a submit conflict and a 1.150.8 publish that the session said nothing had asked for (`release-dino.yml`'s `store-submit-dino` submits on release by the owner's rule, so that alone explains a publish).
  - Read through the submission API, 2026-12-29 02:52Z: the last published submission is "Submission 196" (1.150.15), nothing is pending, nothing is stuck. 1.150.8 never reached the store: run 51939564594 (the push of PR #2610) failed at submit with `Conflict` and there is no `dino-store-v1.150.8` tag. The same happened to 1.150.6 (run 51925997981).
  - Likely cause, from the times only: 1.150.7 had been submitted 34 minutes earlier (run 51935644209) and was still being processed. So the automatic submit on release explains both the publish and the conflict, and a conflict can come back when two releases land close together; the next release then carries the change (1.150.9 to 1.150.15 submitted fine). Nothing to fix here.
- [x] 22. Check whether the Play change for Slice 480 still waits for the owner to send it: the owner's last words the loop read (26th 23:00) were "no. instead, cancel...", while `plan.md` and the Slice 480 file say the owner sends it. Read the Play Console and the later session, then reword.
  - `plan.md`, `unverified.md` and Slice 480 part D were already corrected on 2026-12-28: the saved change holds the silent, Windows-only video and is not sent; the owner watches the two new trailers first. One old sentence was left in the Slice 480 file (part C, *Owner*) and now says it is superseded.
  - Not read: the Play Console page itself (the night's Chrome was not available, `chrome.md` 2026-12-28-1931), so whether the unsent change is still saved there was not seen.
- [x] 24. `release-dino` run 52134094237 ended in failure: the `testflight-submit-dino` job was cancelled because no hosted macOS runner took it. Confirm a later release sent the build to the testers.
  - Confirmed in the logs: `testflight-external` run 52352112852 (2026-12-28 17:53Z) reports build 1.150.14 submitted for the outside testers, `WAITING_FOR_REVIEW`; run 52358073257 uploaded 1.150.15 and Apple accepted it (`VALID`). No log shows 1.150.15 sent to the outside testers yet; the daily job does that.
- [x] 23. Slice 596 and Slice 750 part D merged a minute apart without being tested together: run their checks on current `main`.
  - Run together on the S21, build 6722d304f (app code as `main` e5917ca2b), 2026-12-29: `background-first-book`, `background-first-book-fails`, `book-text-and-sound-in-step`, `notify-ask-blocked-unlock`, `notify-ask-stalled`, `notify-ask-unlock`, `new-books-push-tap` and `new-books-banner` all pass (the last one alone, after the first run reached its 10 minutes). Logs: `reviews/s760-device/`.
- [x] 17. (check first) About 40 `ios-sim-shots` draft releases have piled up, some noted as empty or finished with: delete those and add the cleanup to the job.
  - Checked: the step "Delete old screenshot drafts" (`dinoreader-ios-sim.yml`) covered only `ios-sim-shots-dino-*`, not the Duo store-shot drafts (`store-shots-dino-iphone-duo-<display>-<run>-<attempt>`) this workflow also makes, and deleted one by one with no budget, so a backlog ended at the step limit. Changed (`.github/scripts/ios-sim-shot-drafts.mjs`): both prefixes, the current run's own draft kept by `-<run id>-<attempt>` at the tag's end, oldest first, and a 150 s budget after which the rest waits for the next run, with a total line. Tests in `ios-sim-shot-drafts.test.mjs`. No release was deleted. The count and tags are in a PR comment (read 2026-12-29: 194 drafts, 109 `ios-sim-shots-dino-*`, 15 Duo store-shot drafts, the rest other products' store shots and clips, `duo-probe`, version drafts).
  - Nothing deleted by hand: of the 109 `ios-sim-shots-dino-*` drafts none is empty and none is older than the 7 days the job keeps (oldest 2026-12-22), so the job's own step removes each when it is due (table: `reviews/s760-ios-sim-drafts.md`). The 22 empty drafts are older store-shot and store-clip drafts, outside this item.
  - Verified on `main`, 2026-12-29: run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52577587012 logs `old screenshot drafts deleted: 3 of 3 due`.
- [x] 18. (check first) The iOS queue runner has no remove command, so two entries were left "waiting", and one `run` call also started another branch's entry.
  - Added `queue.mjs remove <id>` (refuses a running entry), `run <id>...` now batches only those ids (a waiting entry of another branch or id no longer joins), a plain `run` covers only the entries of the branch it was started on (an entry with no branch is main's), and `run --all` covers everything; `.claude/wave-end.json` now runs `run --all` so the wave end still runs every branch. Tests in `tools/dino/ios-queue/queue.test.mjs` (62 pass). `.github/CLAUDE.md` line 206 still says plain `run` runs everything waiting: the owner or a docs slice should change that sentence (not edited here, the batch brief excludes that file).
- [x] 19. (check first) The `device-test-running-*` marker is empty and names no owner; a coordinator searched session logs to find who held it.
  - Found: the marks `run-flows.ps1` and `Invoke-DesktopTest.ps1` write held one text line `<owner> pid <pid> started <time>` (no worktree, no command); the empty marker is the agents' own (`agents/device-test.md`, ClaudeSkills). Changed: both scripts write one JSON line with owner, pid, worktree, command line and start time (a reader that only looks for the file is unaffected); `tools/emulator/test-worktree-mark.ps1` checks the fields.
  - Verified: the self-tests pass in both PowerShells.
  - The ClaudeSkills part (the device-test marker fields) is in the list below the work items.
- [x] 20. (check first) Ending the tour through the test hook (`Testing/TourHook.cs`) asks for no layout pass and leaves a narrow rail (a "Known" note in the Slice 757 file).
  - Found: the chrome is chosen in `GalleryPage.ApplyShapeOnce` from `TourChrome` (narrow rail while `TourSession.Current` is set), and `TourHook.Apply` changed the saved tour without asking for that pass. Changed: `TourHost.Relayout` (set to `RequestChrome` by the page) is called from `TourSession.RewindForTest`, which the hook already calls (`Tour/TourHost.cs`, `Tour/TourSession.cs`, `Tour/GalleryPage.Tour.cs`).
  - Verified on the `fold8-inner` emulator: during the tour `chrome=rail railWidth=84`; after `HOOK tour ok done`, `chrome=bar railWidth=0`. On `duo-inner` the rail stays by design (`GalleryPage.xaml.cs` `DuoChrome`).
- [x] 16. Sort the open lines of `docs/plan/small-findings.md` written since Slice 750's triage (the Slice 704, 633, 596, 741, 757, 752, 756, 751, 748, 747, 736, 480 and 749 sections) into this slice: fix, or drop with the reason, and remove the line.

  - **Slice 704**
  - dropped `LockClock.cs:380` FingerIsDown after 10 s: the 10 s is the rule that a missed Up cannot keep the shelf open for ever (`StaleFingerMilliseconds`); fixed the contradicting comment at `LockClock.cs:291` (it now says a hold is forgotten after 10 s)
  - fixed `ReadingPage.Preview.cs:336` `PreviewPhoneOffline` now calls `NetworkProbe.IsOffline()` (the same probe and Debug fake-offline hook as the shelf)
  - dropped `GrownUpMode.cs:43` `Leave()` clears `_previewOnTop`: the area reads None until the preview page leaves; no book, count or hang is affected
  - dropped `LayoutPassTrace.cs:178` handlers never detached: held by Slice 746 (its line `LayoutPassTrace.cs:180`); Debug trace only
  - dropped `LockClockAreaTests.cs:535` and `:553` test gaps and the `>= 20` assert: test-only, no fault; the lock rules are covered by the existing cases
  - dropped `LockClock.cs:263` Move with no finger leaves an older remembered time, `:271` Down before a tap's press runs UndoTouch, `:263` comment length: each needs a touch sequence no shipped input makes (a Move without a Down); no wrong lock time was shown
  - dropped `tools/desktop-vm/checks/dino-reorder.ps1:137` English hint wording: a Windows VM check that runs on the PC; wording only
  - dropped `WindowsOnlyTestsGuardTests.cs:14` guard skips the whole lock wiring test file: a Windows-only guard; the file is run in the Windows tests
  - **Slice 633**
  - dropped `PricesNoticeView.cs:14` and `PurchaseCatches` file move (`PriceReadRetry.cs:240`): test and file layout only
  - fixed the draft backlog line (`dinoreader-ios-sim.yml` "Delete old screenshot drafts"): item 17 (budget, oldest first, Duo drafts too)
  - **Slice 596**
  - dropped `GalleryPage.xaml.cs:2377` staged copy not swapped on return to Books: the copy is swapped at the next Books pass; the book is never lost; no report of it
  - dropped `BackgroundBooks.Arrivals.cs:196` `download_plan` twice: the two sends are the judged plan (`Link.Judge` is true once per run) and the high-only plan (`_highOnlyCounted` Interlocked), two different events by design
  - dropped `FirstBookPrefetch.cs:367` `store_download` twice on a joined job: cannot be shown without a device run of a joined resume; the count has no money effect (needs a device: `store-download-resume` check)
  - dropped `GalleryPage.Arrivals.cs:265` pop-up used up unread, Back not counted: a missing count of one dismissal; no hang
  - fixed `DownloadQuality.cs:3` the second `using DinoReader.Core;` removed
  - dropped `StarterStories.cs:416` swapped book can drop out of a playlist in two narrow cases: needs a kill inside the swap; held by the interrupted-swap recovery already; no proof of a real path
  - fixed `StarterStories.cs:335` a swap marker with no FreshId deleted every copy but OldId even when OldId was gone (a child's only copy): it now deletes only when the OldId copy exists
  - dropped `TourSteps.cs:178` wait has no time limit: the download's own stall timeout (`StallTimeout`) ends a trickle; the hold ends with the page; no hang seen
  - dropped `TourSession.cs:11` class comment, `TourSession.cs:201` no event for T2's wait, `TourSteps.cs:182` doc space (the text now reads "at T1 (Slice 701", fixed by a different edit in this slice): comment and event wish only
  - dropped `TourSession.cs:181` unanswered slow-internet pop-up drops the wait hold so the shelf locks: the lock is the owner's rule (the grown-up lock is never kept open by a pop-up)
  - fixed `BackgroundBooks.Arrivals.cs:36` a second `AddFromStoreAsync` for one book left the first caller waiting for ever: the earlier ride now ends with the new one
  - dropped `PurchaseStoreCodeSourceTests.cs:138` no assert that userStarted reaches DownloadAsync: test gap
  - dropped `.maestro/dino/book-text-and-sound-in-step.yaml:25` real packs before the test store is on: a flow ordering note for the PC device run
  - **Slice 741**
  - dropped all six lines (`ios-open-book-swipe-back.yaml:15`, `:36`, `:38`, `:199`, `ios-picture-swipe-back.yaml:4`, `SwipeBackHoldsTests.cs:128`): flow and test hardening of passing checks; the flows ran green on the simulator (run 52063041691); no app fault
  - **Slice 757**
  - dropped `OnboardingShell.Edges.cs:8` strong references until unpair, `:42` descendants read once per Place, `:63` unconfirmed mixed edges, `OnboardingShell.cs:94` comment: the setup shell lives for one setup; no wrong layout was shown (the unconfirmed one has no proof)
  - dropped `StorePage.TourHome.cs:120`, `:138`, `:129` room width, kept scroll views, unreachable fallback: tour layout details with no shown fault; the store page releases them with the tour
  - dropped `OnboardingDemo.cs:59` and `OnboardingDemoTests.cs:89` public-for-tests and weak Pip tests: test tightening only
  - dropped `TourWideLayout.cs:270` Math.Floor edge: no shipped width hits it
  - **Slice 752**
  - dropped all ten lines (`run-checks.ps1:601`, `:602`, `common.ps1:1223`, `run-flows.ps1:326`, `:341`, `:627`, `test-build-key.ps1:178`, `common.ps1:268` x2, `common.ps1:87`): message wording and counts of a refused device run, found on a PC-only path; none runs a wrong build (the refusal itself works); needs a PowerShell run to change safely (not built here)
  - **Slice 756**
  - dropped `InstallCampaign.cs:42` test ad link reported as `other`: test links only
  - dropped `UsageLaunch.cs:197` `install_source` marked sent when queued: the queue delivers or the next launch's weighted send covers it (`NotPicked`); at most one lost count of one install
  - dropped `UsageCounter.cs:87` sampleRate 0 never sends install_source: rate 0 means counting is off for everyone, so nothing is sent by design
  - dropped `ads.json:13` purchases column and `ninjalog-queries.md:165` wording: dashboard definitions that need the live query tool to check
  - **Slice 751**
  - dropped all four lines (`BookPagePlan.cs:203` x2, `StoreCatalog.cs:27`, `BookPagePlanTests.cs:313`): no shipped book reaches them; by design or test gaps
  - **Slice 748**
  - dropped `ios-sim-replace.sh:98`, `:47`, `:50`, `:101`, `:72`, `dinoreader-ios-sim.yml:772`, `:563`, `:866`, `ios-sim-replace.test.mjs:45`: replacement-simulator hardening that needs a Mac run to prove; the replacement works (`force_sim_loss` proof, Slice 748); item 3 now also gives the replacement the URL-scheme approval
  - **Slice 747**
  - dropped all three lines (`publish-store-books.test.mjs:836`, `publish-store-books.mjs:1518`, `:1463`): store upload retry tuning; reads older than the slice; a failed book ends the job red and is retried by the daily run
  - **Slice 736**
  - dropped all eleven `store-captions.ps1` and `test-store-captions.ps1` lines: caption line-breaking details of store pictures that were checked by eye and shipped; a PowerShell and drawing change that cannot be proven here
  - **Slice 480 (marketing repository: not doable from here)**
  - PC: `.claude/skills/ad-builder/SKILL.md:35` in elinsoft-ltd/dino-marketing, the flyer copy's languages heading still says "Stories in 15 languages" (reviews/s480-trailer-medium.md #4)
  - PC: `tools/dino/promo/youtube/lib/channel.mjs:16` in elinsoft-ltd/dino-marketing, the channel description (line 16) and the banner text (line 49) still say 15 languages (reviews/s480-trailer-high.md #4)
  - PC: some ad packs under docs/marketing/packs/ in elinsoft-ltd/dino-marketing also say 15 languages (index pass 2026-12-26)
  - PC: the app screen in store phone picture 3 is English in every language; nobody checked whether that is intended (Slice 736 record, 2026-12-26)
  - **Slice 749**
  - dropped `worker/sonos-fault-usage.ts:34` and `sonos-fault-usage.test.mjs:60` the 20 action names copied by hand, twice: the test's own list is a deliberate pin against the WSDL; no plain improvement with a passing test

#### Left for the ClaudeSkills repo

- Item 11: the night driver (`skills/run-all-waves`, when it frees slots and before it starts the Windows VM checks) calls `tools/emulator/stop-idle.ps1` on this repository's checkout; nothing here calls it on its own.
- Item 12: the device-test agents and skills (`agents/device-test.md`) export `RTST_DEVICE_OWNER` for every helper they start, so the check has a name to compare.
- Item 13: `skills/test-map/test-map.mjs` (the copy here is `.github/scripts/test-map.mjs`) waits for the short group: (1) find why a 14 s group waited about 2 h: read `asShort` at the `isShort(list, name) && !(record.groups[name]?.ms > shortLimitMs())` line, a group with no earlier record or one over the limit goes in the ordinary line, and a short group must also skip the line when the host lock is held by a long group; (2) a group that GitHub already passed on the same pull request must not be queued again (the "skipped job counts as passed" rule applies only to a skipped job); (3) a run that ended with no result needs an exit line naming the group.
- Item 19: `agents/device-test.md` writes the marker fields (owner, pid, worktree, command line, start time) into its own `device-test-running-*` file.

## Review

Findings files, in `D:\ReadTheStupidText-worktrees\reviews\` (no cloud review there):

- `760-high.md`: 4 important, all fixed.
- `760-check.md`: 0 important, 5 small.
- `760-device-check.md`: 0 findings.

*From review:*

- Applied: `reviews/760-high.md` #1 to #4 (its Outcome section): a one-string shell write is now seen by the lease check; idle time now counts from the last use; `stop-idle.ps1` checks the recorded process and start time; a plain `queue.mjs run` with nothing of its branch waiting now lists the others.
- No findings skipped: there was no other important finding. The small ones are listed below.
- review read: reviews/760-high.md findings 10/10 "a non-holder can still write to a leased emulator when the shell command is passed as one string"
- review read: reviews/760-check.md findings 5/5 "a session that does not hold the lease can still clear the holder's log"
- review read: reviews/760-device-check.md findings 0/0 "A second placement is safe"

#### Small review findings (not fixed)

- 9 lines, moved to docs/plan/small-findings.md; the `.github/CLAUDE.md:206` one was fixed in the index pass
- `.github/scripts/ios-sim-replace.sh:120` on the replacement simulator `ios-open-book-swipe-back.yaml` failed ([run 52609518908](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52609518908)): the `open-book` launch left the app on the shelf for 120 s; the first simulator opened the book in 18 s in run 52577587012. The app was alive with no crash report. Cause not shown by the log (its app lines start after the launch). Likely: the replacement skips the cold start and the driver warm-up (Slice 748, skipped finding #6). The three flows of Slice 748's proof runs passed on a replacement.

#### Not yet verified

- **You:** listen for the pig in Dino Reader on this PC | Item 14: open Dino Reader from the Start menu, open The Three Little Pigs and let it read page 5; right after "Not by the hair of my chinny chin chin!" you should hear a pig. Say yes or no.

#### Index notes (for the index pass)

*Done in the index pass of 2026-12-29.*

- `.github/CLAUDE.md` line 206: change the sentence that says a plain `run` runs everything waiting. A plain `run` covers only the entries of the current branch; `run --all` covers everything (item 18).
- `docs/plan/unverified.md`, Slice 745 block: the `dino-open-book` line is verified; the animal-sound line becomes "the app plays the animal sound on a PC with a sound device".
- `docs/plan/unverified.md`: add the lines under *Not yet verified* above (items 1, 3, 4 on iPhone, 14, 17).

*To do, from the checks of 2026-12-29 (evening):*

- `docs/plan/unverified.md`, Slice 760 block: remove the lines for items 1, 3, 4 and 17 (all passed).
- `docs/plan/unverified.md`, Slice 750 block: the animal-sound line becomes the `**You:**` line under *Not yet verified* above; it is one step, so list it once.
- `plan.md`, row 760: only item 14 is left (the owner listens for the pig).
- `docs/plan/small-findings.md`: add the `ios-sim-replace.sh:120` line under *Small review findings* above.
