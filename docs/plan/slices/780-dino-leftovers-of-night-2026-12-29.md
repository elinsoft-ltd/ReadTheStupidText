### Slice 780 — Dino: leftovers of night 2026-12-29-1927

**Product:** Dino

*Built* (2026-12-30, branch `feat/s780`), not merged; some checks are open, see *Not yet verified*. From the feedback loop (`docs/plan/notes/2026-12-29-1927-feedback-loop.md`).

**Untried:** none

**Touches:** `.github/workflows/release-dino.yml`, `.github/scripts/**`, `tools/emulator/**`, `tools/dino/**`, `worker/sonos*`, `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/**`, `tools/lease-common.ps1`, `tools/test-targets.ps1`, `tests/Dino/**`, `docs/plan/slices/769*`, `docs/plan/slices/771*`, `.maestro/dino/dino-shelf-columns.yaml`, `.maestro/dino/dino-shelf-columns-sideways.yaml`, `.maestro/dino/dino-landscape-shelf.yaml`, `.maestro/dino/helpers/shelf-columns-setup.yaml`, `tools/desktop-vm/checks/dino-store.ps1`, `tools/desktop-vm/checks/dino-keyboard.ps1`, `tools/desktop-vm/checks/_lib.ps1`, `tools/desktop-vm/test-check-dryrun.ps1`, `docs/plan/unverified.md`, `worker/events/lists.ts`, `worker/events-ui.test.mjs`, `docs/analytics/events.md`, `.claude/test-map.json`.

**Analytics:** `sonos_link:callback_failed` when the page could not open the Sonos app's address, once per try, Android and iPhone (no extra fields): how often a finished link never gets back to Sonos

## Part A: found by the loop

- [x] A1. A Dino release step stayed green while Play refused every upload (1.150.10 to .15 never reached Play): the step fails, or warns loudly, when Play refuses. Fixed (batch 1): `play-upload.mjs` printed a warning and exited 0 when Play answered `CHANGES_ALREADY_IN_REVIEW`; it now exits 1 (`exitCodeFor`, test). `play-test-dino` is a job no other job needs, so the other stores and the GitHub Release are not held back; the run ends red. Not run: no release or store call.
- [x] A2. The emulator flow `dino-shelf-columns` cannot finish in its 422 s budget, and `dino-landscape-shelf` timed out: fix or split, then run both.
  Built (batch 2, on the PC): `dino-shelf-columns` is split into an upright flow and `dino-shelf-columns-sideways`, with the shared setup in `.maestro/dino/helpers/shelf-columns-setup.yaml`. `dino-landscape-shelf` is unchanged: it timed out because it had only 121.6 s of the run's budget left. All three pass on the emulator (2026-12-30): `dino-shelf-columns` 177.2 s, `dino-shelf-columns-sideways` 286.3 s, `dino-landscape-shelf` 73.0 s. The run's budget also counts the wait behind another session's emulator, so give a run `-Budget 20` to `25` when one is busy.
- [x] A3. The `dino-store` VM check of Slice 769 was not run: run it.
  Passed (2026-12-30, Hyper-V VM, 309 s with the setup checks): home, All books with two filters, 10 rounds of "Back to the store", the book page, Dino Plus, the preview with its end pop-up, the Books row, Buy, the member sheet and the 1024 width. Three earlier runs that night failed in the check script, never in the app: it looked once for something while the page was being redrawn. Every such place in `dino-store.ps1` now polls, and `_lib.ps1` repeats a window look that comes back empty and a search that throws (the passing run had 2 empty looks and 0 thrown searches).
- [x] A4. The Windows x64 build failed once with XARLP7028 in the shared `obj\lean` folder and passed on rerun: find the shared write. Checked, cause not shown, nothing changed (batch 1): `Sirous.Reading.Mobile.Shared.csproj` sets `IntermediateOutputPath` to `obj\lean\<Platform>\<Configuration>\` for the lean variant, with no target framework in the path; but the lean variant is switched on only when `SharedSwitchesApply` is true, and that is true for the android and ios target frameworks only, so a Windows (`net11.0-windows`) build of Mobile.Shared never uses `obj\lean`. XARLP7028 is an Android task's code. So the failed build was most likely an Android (or a multi-target) build of the same checkout running at the same time as another Android build of the same configuration; which two builds ran together is not in the code, and the failed log is not in the repository. Still unknown: which two commands wrote `obj\lean` at once. To find it, read the failed run's log for the two `dotnet build` command lines and their times. A guess is not recorded as the cause.
- [x] A5. The Shop language button sits slightly past the right margin on narrow phones.
  Built (batch 1), to check: on a narrow phone, open a book page in the Store and compare the language button's right edge with the page's right margin (portrait, and with an app language that reads right to left; layout never mirrors, so both are the same side). Change: the book page's button margin used the home's 18 dp (`ShopButtonSide`) while the page's own side is `BookSide` = 20 dp on a phone (`StoreLayout`); it now uses `_sizes.BookSide` (`StorePage.Panes.cs`). That this is the 2 dp seen is likely, not measured. Home and All books already use their own side (18). Not built here.
  Fixed (2026-12-30, on the PC): the emulator showed the button still at 342 dp instead of 340 on a 360 dp phone, because the batch 1 change ran only when the sizes change, and a phone starts with the right ones. The first build of the button and the later layout now use one helper, `PlaceBookLanguage` (`StorePage.Panes.cs`), so they cannot differ; test in `ShopStoryLanguageTests`. Measured again (2026-12-30, emulator at 360 dp, first opening of the page): the button ends at 340 dp in English and in Farsi; on All books it ends at 342 dp, that page's own margin.
- [x] A6. The Slice 771 file fails `check-review-skips` (no "From review" section), on `main` too: fix after 771 merges. Fixed: the section is written from the review files and the code; the check exits 0.
- [x] A7. The unverified count script's "tagged You" pattern misses 2 lines: fix with a test. Fixed in ClaudeSkills (https://github.com/ashkansirous/ClaudeSkills/pull/1119, merged as f9edcb31): "tagged You" goes from 127 to 128, `--write` keeps the text after `[owner]`, tests added. No source names the "2 lines"; a count of the old commit that skips struck lines gives 129. The next index pass runs the script with `--write` for this repo's `plan.md`.
- [x] A8. Live checks overwrote older notes in `docs/plan/unverified.md` with "release not live": restore the replaced reasons (the script fix is ClaudeSkills Slice 612 item 59). Done: 99 lines carry their replaced reason again, read from the file's git history; the newer "release not live" note stays after it.

## Part B onward: the open small review findings

Each line below is one item: fix it, or drop it with a reason written beside it. Build in lettered parts by area (B Worker, C app, D tools and CI).

### Slice 766: Dino on Sonos: a book plays on the owner's real Sonos, proven through the S21

- [x] worker/sonos.ts:72 a refused `refreshAuthToken` gets no `login_*` reason (reviews/s766-high.md #1) Fixed: a refused refresh is counted with its login reason (no login, no key, an unlinked household, an old token), `noteRefusedRefresh` in sonos-link.ts, test in sonos-link.test.mjs.
- [x] worker/sonos-link.ts:635 `login_other_home` also covers a home that was unlinked or purged, so read it as "no linked home for this household" (reviews/s766-high.md #3) Fixed: the reading note is in the comment of `LinkStep` in worker/sonos-fault-usage.ts (docs/analytics/events.md is claimed by PR #2801): `login_other_home` means "no linked home for this household".
- [x] worker/sonos.ts:46 a refused login costs one extra D1 read even when no row can be written (reviews/s766-high.md #4) Fixed: the reason is read from D1 only after the telemetry switch says a row can be written.
- [x] worker/sonos-soap.ts:83 the comment on `SonosRequest.login` still says a missing part makes it null (reviews/s766-high.md #5) Fixed: the `SonosRequest.login` comment now says a missing key alone gives `key: null` (same fix closes the duplicate worker/sonos-soap.ts:66 line below).
- [x] src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:284 a page pop that threw after the result was set would skip closing the screen; no path found (reviews/s766-result-high.md #3) Fixed: such a throw is caught and logged, and the screen still closes (`LeaveBeforeFinishAsync`), test in `SonosLinkWiringTests`.
- [x] src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:250 if the Sonos-started screen ends while the grown-up gate is open, the callback address is opened as before (reviews/s766-result-high.md #4) Dropped: turning, folding or resizing does not recreate the activity, and a screen that has ended cannot answer its own gate; when there is no Sonos caller left to answer, opening the address is the right way back.
- [x] src/Dino/DinoReader.App/App.xaml.cs:520 a language change, first run or forced update inside the Sonos-started window acts on the first window (reviews/s766-result-high.md #5) Fixed: a language change, the first run and a forced update act on the live window (`LiveWindow()`, set when a window is activated), not on the first one. Built (batch 1), to check: Android device with a Sonos-started window (not built here).
- [x] src/Dino/DinoReader.App/App.xaml.cs:115 a late stop of an ending Sonos window pauses background work and counts one `app_backgrounded` too many (reviews/s766-result-high.md #6) Fixed: a stop of a window that is no longer the live one is ignored for the background count, the book-update cancel and the repair tick (`IsLive`). Built (batch 1), to check: a Sonos-started window ending on Android (not built here).
- [x] src/Dino/DinoReader.Core/SonosLink.cs:54 a space in Sonos's `state` would come back as `+`; none seen (reviews/s766-result-high.md #8) Already fixed by Slice 766 items 6 and 7 (commit 5045ccc50), not by #2801: the Worker writes the state with `encodeURIComponent` (`worker/sonos-link.ts:334`), so a space is `%20`; `SonosLinkTests` covers the app's reading. No change here.
- [x] src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs:72 a link from a browser can open in the hidden window while a Sonos-started screen is left open; a second tap works (reviews/s766-result-medium.md #1) Dropped: no cause can be shown from the code: the activity is SingleTop and `OnNewIntent` hands every link to `SonosLinkRouter.Receive`, so the miss would be in which window holds the handler at that moment, which only a device run can show; a second tap works. Not changed (a guess is not a fix).
- [x] src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:258 a callback address that fails to open is not counted (reviews/s766-result-medium.md #2) Fixed: `sonos_link:callback_failed` is counted in `ShowNotOpened` for a refusal and for an error, on Android and iPhone; in the Worker's list and `docs/analytics/events.md`; test in `SonosLinkWiringTests`. Shown on the emulator (2026-12-30): without a Sonos caller one `callback_failed` and the 'Try again' line; with a caller the result returns and none is counted.
- [x] tools/emulator/sonos-caller/README.md:51 no step says how to close Dino before the "closed" run (reviews/s766-result-check2.md #1) Fixed: the README now names the close step (`adb shell am force-stop uk.sirous.dinoreader.dbg`) and how to check it.
- [x] worker/sonos-link.ts:703 `getAppLink` refuses a callback with no readable state (`refused:app_link:no_state`); real Sonos callbacks carry one (items 6 to 8 batch 1, review 1 #1; that review's skill fork was not run, see the PR comment) Fixed: the reading note is in the comment of `LinkStep` in worker/sonos-fault-usage.ts: `refused:app_link:no_state` is a callback with no readable state; real Sonos callbacks carry one.
- [x] worker/sonos-link.ts:936 a confirm that throws writes `refused:confirm:unavailable` but not `confirm_refused` (batch 1 review #3; reviews/s766-applink-pc-high.md #5) Fixed: a confirm that throws now also writes `confirm_refused`, test in sonos-link.test.mjs.
- [x] worker/sonos-link.ts `refused:confirm:*` also counts a first refused call of a link that then succeeds, so read it as refused calls, not failed adds (reviews/s766-applink-pc-high.md #3) Fixed: the reading note is in the comment of `LinkStep` in worker/sonos-fault-usage.ts: `refused:confirm:*` counts refused calls, not failed adds.
- [x] src/Dino/DinoReader.App/SonosLinkPage.xaml.cs `OpenSonosAsync` and `OnConnectClicked` are over 30 lines (reviews/s766-applink-pc-high.md #6) Fixed: both are split (`GateThenActAsync`, `ActAfterGateAsync`, `LeavePageAsync`) and at most 30 lines.
- [x] src/Dino/DinoReader.App/Testing/CLAUDE.md:26 on Android without a Sonos caller the test address opens nothing, so it is a failed hand-back, not "stays in front" (reviews/s766-applink-pc-medium.md #1) Fixed: the line now says so.
- [x] src/Dino/DinoReader.App/Testing/DinoTestCommands.Sonos.cs:5 the hook comment still describes the old order and address (reviews/s766-applink-pc-medium.md #2) Fixed: the comment gives today's order (gate first) and address.
- [x] src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:308 an opening answered with false writes no failure event, only the log (reviews/s766-applink-pc-medium.md #4) Fixed with the `callback_failed` line above.
- [x] src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:321 when Sonos cannot be opened, the error line blames the internet ("Dino could not reach its server ..."); it reuses `SonosLink_Failed` (emulator check, 2026-12-29) Already fixed by #2801: `SonosPlus_NotOpened` in all 22 languages (`Features/SonosPlus*.resx`), used at `SonosLinkPage.xaml.cs:543` and `:565`.
- [x] worker/sonos-link.test.mjs:181 a lost space in `done =await` (reviews/s766-applink-pc-medium.md #5) Fixed: the space is back (`done = await`).

### Slice 769: Dino: leftovers of night 2026-12-28-1931 and the open small review findings

- [x] src/Dino/DinoReader.App/ReadingPage.xaml.cs:1120 `Landed(..., _readRequests + 1)` relies on `StartReadAtAsync` doing exactly one `_readRequests++` before its first await, and no test covers the pairing (reviews/s769-b3-high.md #1) Fixed: a comment at the one `_readRequests++` of `StartReadAtAsync` names the pairing; no test of the pairing was added (the page cannot be built in a unit test here).
- [x] src/Dino/DinoReader.App/ReadingPage.xaml.cs:95 the space before the trailing comment on `_readRequests` was dropped (reviews/s769-b3-high.md #2) Fixed: the space is back.
- [x] tools/emulator/run-flows.ps1:553 rotation settings are read around every flow, not only `setOrientation` flows; the read has no timeout and the restore warning shows only `system <key>` for a delete command (reviews/s769-b3-high.md #3) Fixed: the rotation settings are read only for a flow (or a flow file it runs) that holds `setOrientation` (`Test-FlowRotates`), and the restore warning names the whole command. The read still has no timeout of its own (adb has none here; not changed). Not run here: the emulator scripts need Windows.
- [x] tests/Dino/DinoReader.Tests/StoreBodyReaderTests.cs:96 the test name still says "slow but moving ... timer restarts", but it only checks the byte counts given to `chunkDone` (reviews/s769-b3-high.md #4) Fixed: the test is renamed for what it checks.
- [x] tools/dino/DinoReader.BookBuilder/Books.cs:152 the skip exception thrown inside the `Lazy<>` factory is cached, so a static initializer reading `Books.All` would report a failure, not a skip (reviews/s769-b3-high.md #5) Fixed: `Lazy` is `PublicationOnly`, which never caches a thrown exception.
- [x] tools/emulator/lint-flows.ps1:598 `Test-PlainScalarColon` does not track multi-line flow maps or plain scalars, so it could flag valid YAML (reviews/s769-b3-high.md #6) Dropped: no flow under .maestro has a multi-line flow map or plain scalar (grep, 2026-12-30), so the lint cannot flag one today; a false flag would show at once in the lint that runs on every flow.
- [x] worker/sonos-soap.ts:156 a browse call now needs only token and household; record that as a decision in the slice (A6 review of PR #2740, #1) Fixed: decision recorded here: a browse call needs only the login token and the household id; the key is needed by `refreshAuthToken` alone (Slice 759).
- [x] worker/sonos-link.ts:556 a keyless refresh returns null before any count; add a `login_*` step (A6 review of PR #2740, #2) Fixed: a refused refresh gets its `login_*` step, a keyless one `login_partial` (same change as worker/sonos.ts:72).
- [x] worker/sonos.ts:52 `countRefusedLogin` reads D1 on every refused call even with telemetry off, and the promise floats without `usage.defer` (A6 review of PR #2740, #3) Fixed: the D1 read waits for the telemetry switch. The promise is not forced into `usage.defer`: when there is none the count is started and left to finish, as every other count here does (`recordLinkStep`).
- [x] worker/sonos-link.test.mjs:1411 the exact-order row expectation waits a fixed 20 ms for a deferred read (A6 review of PR #2740, #4) Fixed: the tests hand the counts to a `defer` and wait for them (`drain`), no fixed 20 ms in the counted-world and paid-world tests (one fixed wait is left in the failing-D1 test).
- [x] worker/sonos-soap.ts:66 the comment on `SonosRequest.login` still says a missing part makes the login null (A6 review of PR #2740, #5) Fixed: same comment fix as worker/sonos-soap.ts:83.
- [x] .github/scripts/testflight-upload-api.mjs:332 the commit retry can meet a 409 after a first commit that Apple applied but whose answer was lost, so a received upload is reported as failed (reviews/s769-2-high.md #2) Fixed: a 409 on a commit sent again reads the upload's state: received counts as sent, else it fails as before; test added.
- [x] .github/scripts/store-listings.mjs:230 the 200-character limit is checked for the English title only, and a `public-name.json` holding JSON `null` is called "not valid JSON" (reviews/s769-2-high.md #3) Fixed: the 200-character limit also holds for the German title, and JSON `null` is reported as a missing name, not invalid JSON; test added.
- [x] .github/workflows/release-dino.yml:529 setup 5 + upload 30 + confirm 40 fills the job's 75 minutes with no slack (reviews/s769-2-high.md #4) Fixed: the job limit is 85 minutes (10 of slack); the two steps keep their own limits.
- [x] tools/lease-common.ps1:432 `Test-DumpsysWrites` leaves `deviceidle whitelist`, `tempwhitelist` and `battery ac|usb|status|level` as reads (reviews/s769-2-high.md #5) Fixed: `battery ac|usb|wireless|status|level`, `deviceidle whitelist +/-pkg` and `tempwhitelist <pkg>` count as writes; cases in test-lease.ps1 (checked by hand here, the self-test needs Windows).
- [x] tools/test-targets.ps1:205 the `-Base` value is printed unquoted in the command (reviews/s769-2-high.md #6) Fixed: a `-Base` with a space or a shell character is quoted in the printed command.
- [x] src/Dino/DinoReader.App/CoveredView.cs:8 on Windows MAUI ignores the property, so Narrator still reads covered Store pages (reviews/s769-2-fix-medium.md #2; the comment at line 3 still names UI Automation) Fixed: the comment now says Windows ignores the property (Narrator and UI Automation still read a covered page) and no longer names UI Automation as hidden. The Windows behaviour is not changed.

### Book: The North Wind and the Sun (PR #2714)

- src/Dino/DinoReader.Core/StoryEndingLine.cs:30 the spoken "that was the story of ..." and "now the story of ..." lines have wrong grammar in German, French, Italian, Portuguese and Polish when a title starts with an article ("die Geschichte von Der Nordwind"); every such book has it; the fix sets the title off after a colon and records those clips again (reviews/wind-content-high.md #1) Not built here, still open: changing the words means recording the ending and "now the story of" clips again and raising the version of every such book in five languages in the private book store, which is a slice of its own; the index pass gives it a number.

### Slice 760: Dino: leftovers from night 2026-12-26-1223

- [x] `.github/scripts/ios-sim-replace.sh:120` on the replacement simulator `ios-open-book-swipe-back.yaml` failed ([run 52609518908](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52609518908)): the `open-book` launch left the app on the shelf for 120 s; the first simulator opened the book in 18 s in run 52577587012. The app was alive with no crash report. Cause not shown by the log (its app lines start after the launch). Likely: the replacement skips the cold start and the driver warm-up (Slice 748, skipped finding #6). The three flows of Slice 748's proof runs passed on a replacement. Fixed: the replacement now warms up the Maestro driver (`SIM_REPLACE_WARM_SECONDS`, 240 s by default in ios-sim-replace.sh; the Duo caller sets 0; the workflow file is claimed by PR #2747 so it is unchanged); the cold start of the first simulator is not repeated. That the missing warm-up caused the 120 s wait is likely, not shown. Test added; needs a macOS run to check.

*Changed while building:*

- After merging main, the test "Slice 750 K2" failed on main's own change (Slice 773 moved the lines of `tools/phone/test-run-checks.ps1`); both cited line numbers (`.claude/test-map.json` and `.github/scripts/test-map-selftests.test.mjs`) are corrected to 692.

## Not yet verified

- [session] iPhone: the warm-up of a replacement simulator (`ios-sim-replace.sh`, 240 s) and the hand-back to Sonos on iOS have only tests and GitHub's build; the warm-up needs a run in which the first simulator is replaced.
- [session] A1: a real Play refusal turning the release step red (only unit tests; no store call was made).
- [session] Windows Store book page: "Inside the book" shows three blank boxes in the VM picture taken soon after opening; the pictures are downloaded and no later picture of the page exists, so whether they fill is unknown. Evidence: `reviews/s780-device/vm-store4/store-04-book-page.png`.
- [session] Windows member sheet: its dimming leaves the left rail and the Store header bright, unlike the end pop-up; not compared with the mock. Evidence: `reviews/s780-device/vm-store4/store-08-member-sheet.png`.
- [phone] A Sonos-started window on Android (`App.xaml.cs`, batch 1): a language change, first run or forced update acting on the live window, and an ending Sonos window not counting as a background; the two item lines above say "to check" and no run of them is recorded here.

## Review

- `reviews/s780-high.md`: high, 1 important (fixed), 8 small.
- `reviews/s780-medium.md`: medium, check pass on the fix, 0 important, no findings.
- `reviews/s780-flows-medium.md`: medium, the flow files, 0 important, 5 small.
- `reviews/s780-vm-medium.md`: medium, `dino-store.ps1`, 0 important, 1 small (fixed).
- `reviews/s780-late-high.md`: high, the later changes, 0 important, 2 small.
- `reviews/s780-check-medium.md`: medium, check pass, 0 important, 4 small.
- `reviews/s780-check2-medium.md`: medium, check pass on the last fix and the merge resolution, 0 important, no findings.

*From review:*

- review read: reviews/s780-high.md findings 9/9 "awaits a D1 read before it throws the fault"
- review read: reviews/s780-medium.md findings 0/0 "the refusal path throws the SoapFault straight after"
- review read: reviews/s780-flows-medium.md findings 5/5 "nothing checks that rotating keeps every tile"
- review read: reviews/s780-vm-medium.md findings 1/1 "A failed run does not report how many empty window looks happened"
- review read: reviews/s780-late-high.md findings 2/2 "no longer gets a freshly fetched window on retry"
- review read: reviews/s780-check-medium.md findings 4/4 "The new wait for the first chip's bounds never waits for them"
- review read: reviews/s780-check2-medium.md findings 0/0 "it covers what main's dropped `Test-WaitMet` line did"
- Fixed #1 of `reviews/s780-high.md` (commit f65a99d9d, confirmed by the check pass `reviews/s780-medium.md`): a refused refresh no longer waits for the D1 read before it answers.
- Fixed #1 of `reviews/s780-vm-medium.md`.

#### Small review findings (not fixed)

- not fixed: tools/emulator/run-flows.ps1:500 `Test-FlowRotates` follows a sub-flow only one level (reviews/s780-high.md #2): small, no run has shown it
- not fixed: .github/workflows/play-submit.yml:77 the comment and the grep are stale now that `play-upload.mjs` exits 1 when Play refuses (reviews/s780-high.md #3): outside this slice's Touches
- not fixed: worker/sonos-link.ts:842 a refused refresh with a part of the login missing is counted `login_missing`, a browse counts it `login_partial` (reviews/s780-high.md #4): small, no run has shown it
- not fixed: .github/scripts/ios-sim-replace.sh:124 the 240 s warm-up limit is below the driver's own 300 s startup limit (reviews/s780-high.md #5): small, no run has shown it
- not fixed: .github/scripts/testflight-upload-api.mjs:339 a 409 on a commit first sends a second commit without the checksum, which the comment does not say (reviews/s780-high.md #6): small, no run has shown it
- not fixed: worker/sonos.ts:53 with telemetry on and no dataset the D1 read still runs and its result is dropped (reviews/s780-high.md #7): small, no run has shown it
- not fixed: tools/lease-common.ps1:435 `Test-DumpsysWrites` still reads some writing `dumpsys` forms as reads (reviews/s780-high.md #8): small, no run has shown it
- not fixed: src/Dino/DinoReader.App/App.xaml.cs:31 `IsLive` does not check that the live window is still open (reviews/s780-high.md #9): small, no run has shown it
- not fixed: .maestro/dino/dino-shelf-columns-sideways.yaml:33 `landscape-start` reads `tiles=any`, so a tile lost by rotating is not caught (reviews/s780-flows-medium.md #1): small, no run has shown it
- not fixed: .maestro/dino/dino-shelf-columns-sideways.yaml:5 no run shows the split sideways flow failing with `SPACING=off` (reviews/s780-flows-medium.md #2): small, no run has shown it
- not fixed: .maestro/dino/helpers/shelf-columns-setup.yaml:1 the header says it ends upright but it does not set the orientation (reviews/s780-flows-medium.md #3): small, no run has shown it
- not fixed: .maestro/dino/dino-shelf-columns-sideways.yaml:24 the `landscape-*` steps pass even if the screen never rotates (reviews/s780-flows-medium.md #4): older than this slice
- not fixed: .maestro/dino/dino-shelf-columns-sideways.yaml:131 the reorder step passes even if the move is never delivered (reviews/s780-flows-medium.md #5): older than this slice
- not fixed: tools/desktop-vm/checks/_lib.ps1:240 a search inside another retry does not get a fresh window on retry (reviews/s780-late-high.md #1): small, no run has shown it
- not fixed: tools/desktop-vm/checks/dino-keyboard.ps1:30 a dead app is retried about 5 s and reported as a failing search (reviews/s780-late-high.md #2): small, no run has shown it
- not fixed: tools/desktop-vm/checks/dino-store.ps1:216 the wait for the first chip's bounds accepts empty bounds at once (reviews/s780-check-medium.md #1): small, no run has shown it
- not fixed: tools/desktop-vm/checks/dino-store.ps1:584 the home-card filter calls `.StartsWith` on a name that can be null (reviews/s780-check-medium.md #2): older than this slice
- not fixed: tools/desktop-vm/checks/dino-store.ps1:518 a window full of failed reads is taken as the element being absent (reviews/s780-check-medium.md #3): small, no run has shown it
- not fixed: tools/desktop-vm/checks/dino-store.ps1:538 an empty grid now ends in another failure message (reviews/s780-check-medium.md #4): small, no run has shown it

#### For CLAUDE.md

- `src/Dino/DinoReader.App/Testing/CLAUDE.md` (line 30, the Slice 753 shelf hooks): it names only the upright flow; the flows are `dino-shelf-columns.yaml` (upright) and `dino-shelf-columns-sideways.yaml` (sideways). (Slice 780: docs/plan/slices/780-dino-leftovers-of-night-2026-12-29.md)

#### Lift later (index pass)

- `plan.md` needs the ClaudeSkills unverified count script run with `--write` (item A7).
- The `StoryEndingLine` wording (*Book: The North Wind and the Sun*, above) needs a new slice number.
