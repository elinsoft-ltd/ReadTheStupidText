### Slice 780 — Dino: leftovers of night 2026-12-29-1927

**Product:** Dino

*In progress (claimed 2026-12-30, branch `feat/s780`).* From the feedback loop (`docs/plan/notes/2026-12-29-1927-feedback-loop.md`).

**Untried:** none

**Touches:** `.github/workflows/release-dino.yml`, `.github/scripts/**`, `tools/emulator/**`, `tools/dino/**`, `worker/sonos*`, `src/Dino/DinoReader.App/**`, `src/Dino/DinoReader.Core/**`, `tools/lease-common.ps1`, `tools/test-targets.ps1`, `tests/Dino/**`, `docs/plan/slices/771*`.

**Analytics:** none: leftovers; a user-facing change found here adds its own.

## Part A: found by the loop

- [ ] A1. A Dino release step stayed green while Play refused every upload (1.150.10 to .15 never reached Play): the step fails, or warns loudly, when Play refuses.
- [ ] A2. The emulator flow `dino-shelf-columns` cannot finish in its 422 s budget, and `dino-landscape-shelf` timed out: fix or split, then run both.
- [ ] A3. The `dino-store` VM check of Slice 769 was not run: run it.
- [ ] A4. The Windows x64 build failed once with XARLP7028 in the shared `obj\lean` folder and passed on rerun: find the shared write.
- [ ] A5. The Shop language button sits slightly past the right margin on narrow phones.
- [ ] A6. The Slice 771 file fails `check-review-skips` (no "From review" section), on `main` too: fix after 771 merges.
- [ ] A7. The unverified count script's "tagged You" pattern misses 2 lines: fix with a test.
- [ ] A8. Live checks overwrote older notes in `docs/plan/unverified.md` with "release not live": restore the replaced reasons (the script fix is ClaudeSkills Slice 612 item 59).

## Part B onward: the open small review findings

Each line below is one item: fix it, or drop it with a reason written beside it. Build in lettered parts by area (B Worker, C app, D tools and CI).

### Slice 766: Dino on Sonos: a book plays on the owner's real Sonos, proven through the S21

- worker/sonos.ts:72 a refused `refreshAuthToken` gets no `login_*` reason (reviews/s766-high.md #1)
- worker/sonos-link.ts:635 `login_other_home` also covers a home that was unlinked or purged, so read it as "no linked home for this household" (reviews/s766-high.md #3)
- worker/sonos.ts:46 a refused login costs one extra D1 read even when no row can be written (reviews/s766-high.md #4)
- worker/sonos-soap.ts:83 the comment on `SonosRequest.login` still says a missing part makes it null (reviews/s766-high.md #5)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:284 a page pop that threw after the result was set would skip closing the screen; no path found (reviews/s766-result-high.md #3)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:250 if the Sonos-started screen ends while the grown-up gate is open, the callback address is opened as before (reviews/s766-result-high.md #4)
- src/Dino/DinoReader.App/App.xaml.cs:520 a language change, first run or forced update inside the Sonos-started window acts on the first window (reviews/s766-result-high.md #5)
- src/Dino/DinoReader.App/App.xaml.cs:115 a late stop of an ending Sonos window pauses background work and counts one `app_backgrounded` too many (reviews/s766-result-high.md #6)
- src/Dino/DinoReader.Core/SonosLink.cs:54 a space in Sonos's `state` would come back as `+`; none seen (reviews/s766-result-high.md #8)
- src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs:72 a link from a browser can open in the hidden window while a Sonos-started screen is left open; a second tap works (reviews/s766-result-medium.md #1)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:258 a callback address that fails to open is not counted (reviews/s766-result-medium.md #2)
- tools/emulator/sonos-caller/README.md:51 no step says how to close Dino before the "closed" run (reviews/s766-result-check2.md #1)
- worker/sonos-link.ts:703 `getAppLink` refuses a callback with no readable state (`refused:app_link:no_state`); real Sonos callbacks carry one (items 6 to 8 batch 1, review 1 #1; that review's skill fork was not run, see the PR comment)
- worker/sonos-link.ts:936 a confirm that throws writes `refused:confirm:unavailable` but not `confirm_refused` (batch 1 review #3; reviews/s766-applink-pc-high.md #5)
- worker/sonos-link.ts `refused:confirm:*` also counts a first refused call of a link that then succeeds, so read it as refused calls, not failed adds (reviews/s766-applink-pc-high.md #3)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs `OpenSonosAsync` and `OnConnectClicked` are over 30 lines (reviews/s766-applink-pc-high.md #6)
- src/Dino/DinoReader.App/Testing/CLAUDE.md:26 on Android without a Sonos caller the test address opens nothing, so it is a failed hand-back, not "stays in front" (reviews/s766-applink-pc-medium.md #1)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.Sonos.cs:5 the hook comment still describes the old order and address (reviews/s766-applink-pc-medium.md #2)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:308 an opening answered with false writes no failure event, only the log (reviews/s766-applink-pc-medium.md #4)
- src/Dino/DinoReader.App/SonosLinkPage.xaml.cs:321 when Sonos cannot be opened, the error line blames the internet ("Dino could not reach its server ..."); it reuses `SonosLink_Failed` (emulator check, 2026-12-29)
- worker/sonos-link.test.mjs:181 a lost space in `done =await` (reviews/s766-applink-pc-medium.md #5)

### Slice 769: Dino: leftovers of night 2026-12-28-1931 and the open small review findings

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
- .github/scripts/testflight-upload-api.mjs:332 the commit retry can meet a 409 after a first commit that Apple applied but whose answer was lost, so a received upload is reported as failed (reviews/s769-2-high.md #2)
- .github/scripts/store-listings.mjs:230 the 200-character limit is checked for the English title only, and a `public-name.json` holding JSON `null` is called "not valid JSON" (reviews/s769-2-high.md #3)
- .github/workflows/release-dino.yml:529 setup 5 + upload 30 + confirm 40 fills the job's 75 minutes with no slack (reviews/s769-2-high.md #4)
- tools/lease-common.ps1:432 `Test-DumpsysWrites` leaves `deviceidle whitelist`, `tempwhitelist` and `battery ac|usb|status|level` as reads (reviews/s769-2-high.md #5)
- tools/test-targets.ps1:205 the `-Base` value is printed unquoted in the command (reviews/s769-2-high.md #6)
- src/Dino/DinoReader.App/CoveredView.cs:8 on Windows MAUI ignores the property, so Narrator still reads covered Store pages (reviews/s769-2-fix-medium.md #2; the comment at line 3 still names UI Automation)

### Book: The North Wind and the Sun (PR #2714)

- src/Dino/DinoReader.Core/StoryEndingLine.cs:30 the spoken "that was the story of ..." and "now the story of ..." lines have wrong grammar in German, French, Italian, Portuguese and Polish when a title starts with an article ("die Geschichte von Der Nordwind"); every such book has it; the fix sets the title off after a colon and records those clips again (reviews/wind-content-high.md #1)

### Slice 760: Dino: leftovers from night 2026-12-26-1223

- `.github/scripts/ios-sim-replace.sh:120` on the replacement simulator `ios-open-book-swipe-back.yaml` failed ([run 52609518908](https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/52609518908)): the `open-book` launch left the app on the shelf for 120 s; the first simulator opened the book in 18 s in run 52577587012. The app was alive with no crash report. Cause not shown by the log (its app lines start after the launch). Likely: the replacement skips the cold start and the driver warm-up (Slice 748, skipped finding #6). The three flows of Slice 748's proof runs passed on a replacement.
