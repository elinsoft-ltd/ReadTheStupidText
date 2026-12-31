# Small review findings (not fixed)

Findings the reviewers marked small and nobody promoted, moved here from each merged slice's file. The feedback loop plans a slice at 10 or more open lines.

All 396 lines open on 2026-12-26 were triaged by Slice 750 (`docs/plan/slices/750-dino-feedback-loop-2026-12-24-leftovers.md`, item A5): 8 were already fixed and deleted, 388 are in its parts B to U. Lines held by Slice 704 part A, 719 or 746 stay in those slices' files. The lines open on 2026-12-30 are in Slice 780. A new section goes below, newest first.

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part D)

- `tests/Dino/DinoReader.Tests/ThankYouTests.cs:81` the new wiring test matches source text and passes even if the `OnModeChanged` refresh is removed (`reviews/s775d-medium-2.md` #1)
- `src/Dino/DinoReader.App/Store/StorePage.ThankYou.cs:102` the shelf is rebuilt at lock time, when the just bought book's download may not have finished; unconfirmed (`reviews/s775d-medium-2.md` #2)
- `src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:76` `JustBoughtBooks` is never cleared, so every later shelf rebuild in the run puts the same books first again (`reviews/s775d-medium-2.md` #3)
- `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:303` `FillBookBlurb` and `FillBookFlags` still set the headings' visibility; only the hidden right column keeps them off a one-pane page (`reviews/s775d-medium-3.md` #3)
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs:128` an `offer=` entry for an unknown book name adds nothing and the Debug hook still logs ok (`reviews/s775d-medium-3.md` #4)
- `src/Dino/DinoReader.App/StorePage.xaml:458` the "This book" card is probably about 6 dp taller than the mock for a plain price; unconfirmed (`reviews/s775d-medium-3.md` #5)
- `src/Dino/DinoReader.App/Store/StorePage.BookPage.cs:401` `PlaceBlurbInButtons` removes and inserts the blurb again on every full redraw of a phone's book page (`reviews/s775d-medium-4.md` #1)
- `src/Dino/DinoReader.App/StorePage.xaml:463` `BookBuyButton` grows by 4 and makes the "This book" card 4 taller than the mock (`reviews/s775d-medium-6.md` #2)
- `.maestro/dino/store-thank-you.yaml:163` `index: 0` on `StoryTileTitle` does not prove the first place on the shelf; the Windows check does (fixer report)
- `src/Dino/DinoReader.App/StorePage.xaml:741` on two panes the pane line draws 1 px over "Thank you!" (fixer report)

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part B)

- src/Dino/DinoReader.Core/BookPrice.cs:257 `AskAsync` clears `_asking` only after a narrow catch; an unlisted exception keeps the country blocked for the session. Nothing shipped throws one: `AskAsync` in `AppleOfferClient` already turns Http, IO, timeout and cancel into null, and its Uri is a constant. If a platform handler ever throws another type (for example an ObjectDisposedException in a cancel race), `GBR` stays in `_asking`, `Ask` returns early for good, and the iPhone shows the plain price until restart. Fix: `try`/`finally` around the `_asking.Remove`, and a broad catch with a `// no-fallback:` reason. (reviews/s775b-b1-high.md #1) Not fixed: small, listed only by the gate's triage. Effect if it happened: that country's offers are not asked again until the app restarts, and the plain price shows.
- src/Dino/DinoReader.Core/BookPrice.cs:244 A failed ask is stamped like an answered one, so it is not repeated for 5 minutes and a failure raises no re-read. Failure scenario: the first ask after launch times out on a weak network; the network recovers; the store page is reopened within 5 minutes; no new ask, so a running offer shows no crossed-out price until a later read. The 5-minute rule is written in the doc comment and in a test, and the safe state is StoreKit's price, so this is a choice to confirm, not wrong behaviour. Fix, if wanted: stamp `_askedAt` only on an answer, or use a 30 s back-off after a failure. (reviews/s775b-b1-high.md #2) Not fixed: small, listed only by the gate's triage. Effect: after a failed ask a running offer can stay unmarked for 5 minutes or more, with StoreKit's price shown.
- worker/apple-prices.ts:80 One stored date that matches the job's shape check but is not a calendar date (for example `2026-13-45`) makes `isoOf` throw a RangeError inside `offersOf`, so the whole country answers 500 and every book of it loses its offer. `book-prices.ts` accepts any `\d{4}-\d{2}-\d{2}` shape, so only a bad date from the price job reaches it (the job writes Apple's own dates); nothing shipped writes one. Fix: `offerFor` returns null when `whenMs` of the offer's `valid_from` or `valid_to` is NaN. (reviews/s775b-b1-high.md #3) Not fixed: small, listed only by the gate's triage. Effect if a bad date were stored: no book of that country shows an offer; StoreKit's prices still show.
- worker/apple-prices.ts:36 Kosovo is mapped from `XKX`, while this repo's own Apple country table (`worker/store-notifications/countries.ts`) writes Kosovo as `XKS`. If StoreKit's `countryCode` for Kosovo is `XKS`, `countryOf` returns null and a Kosovo buyer gets the plain price with no crossed-out price. Unconfirmed which code StoreKit gives (the job's own table `.github/scripts/book-prices-countries.mjs` also uses `XKX`, so the stored `XK` rows may exist); the effect is that one offer is not shown, never a wrong price. Fix: add `XKS: "XK"` and keep `XKX`. (reviews/s775b-b1-high.md #4) Not fixed: small, listed only by the gate's triage. Effect: if StoreKit says `XKS`, a buyer in Kosovo sees the plain price only.
- src/Dino/DinoReader.App/Purchases/AppleOfferClient.cs:43 The catch lists four exception types; `AppleOffers.Parse` and the Uri build can throw others only on input nobody ships (a constant base address, a body that already parsed as JSON). Same cause as 1; fixing 1 with a broad catch in the feed covers it, so this needs no separate change. (reviews/s775b-b1-high.md #5) Not fixed: small, listed only by the gate's triage. Effect: none on shipped input; otherwise the same as the first line.

### Slice 732: Dino: the stores get 22 languages

- .github/scripts/asc-listing.mjs:470 no progress line while a locale uploads its pictures and waits for Apple to process them (reviews/s732-2-b1-high.md #1)
- .github/scripts/asc-listing.mjs:490 the dry run prints only the kind of change per locale, not which fields change (reviews/s732-2-b1-high.md #2)
- .github/scripts/asc-listing.mjs:368 a new version is read at once; if Apple copies its localizations late, a create gets 409 and the run stops; a rerun repairs it (reviews/s732-2-b1-high.md #3)
- .github/scripts/asc-listing.test.mjs:494 no test of a new version that inherits the live locales and pictures, a failed screenshot or a rejected upload (reviews/s732-2-b1-high.md #4)
- .github/scripts/asc-listing.mjs:527 a dry run on an app with no version at all throws a TypeError instead of a refusal (reviews/s732-2-b1-high.md #5)
- .github/scripts/asc-listing.mjs:294 read-back rests on Apple returning the same lowercase MD5; answered for the form by the read-only call under item 4, a real run is not proven (reviews/s732-2-b1-high.md #6)
- .github/scripts/asc-listing.mjs:474 old pictures are deleted before the new ones are uploaded, so an interrupted run leaves a set partly empty; a rerun repairs it (reviews/s732-2-b1-high.md #7)
- .github/scripts/asc-listing.mjs:196 git's stderr is discarded, so a read failure never names the picture or folder (reviews/s732-2-b1-high.md #8)
- .github/scripts/asc-listing.mjs:315 `en-US`, `IOS` and `AFTER_APPROVAL` are inline strings, not named constants (reviews/s732-2-b1-high.md #9)
- .github/scripts/test-map-selftests.test.mjs:101 the `test-map.mjs` citation points at an error message, not the line that reads the script (reviews/s732-2-check2-medium.md #1)
- .github/scripts/test-map-selftests.test.mjs:120 the `path-length.ps1` citation points at a comment, one line above the load (reviews/s732-2-check2-medium.md #2)
- .github/scripts/test-map-selftests.test.mjs:205 the `lint-flows.ps1` citation points at the step's `if:` line, one above the command (reviews/s732-2-check2-medium.md #3)

### Slice 774: Dino: the lock asks once per visit, with a multiplication in words

- src/Dino/DinoReader.App/Reading/PlaylistReading.cs:129 playlist next and previous lock the shelf (reviews/s774a-high.md #4)
- src/Dino/DinoReader.App/GrownUpMode.cs:36 a forced-update takeover is counted as `lock_closed` `background` (reviews/s774a-high.md #5)
- src/Dino/DinoReader.App/GrownUpMode.cs:43 `Background()` repeats `LockVisit.Background()` (reviews/s774a-high.md #6)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:176 comments still name the lock timer and lock hold (reviews/s774a-medium.md #6)
- docs/analytics/events.md:86 `lock_closed` has no line in `site/dino/privacy.html` or `STORE.md` (reviews/s774a-high.md #8)
- src/Dino/DinoReader.App/CornerTabs.cs:414 missing space (reviews/s774a-high.md #9)
- src/Dino/DinoReader.App/RateReminder/RateReminderHost.cs:200 the guard also wraps the store call for a dismissed card (reviews/s774a-medium.md #3)
- tests/Dino/DinoReader.Tests/UiUsageLockWiringTests.cs:15 deny-list words are raw substrings (reviews/s774a-medium.md #4)
- src/Dino/DinoReader.App/App.xaml.cs:124 a recreated Android activity skips the late-sheet check (reviews/s774a-b3-medium.md #1)
- src/Dino/DinoReader.App/GalleryPage.xaml.cs:510 a failed shelf refresh delays a story's "Locked." (reviews/s774a-b3-medium.md #2)
- src/Dino/DinoReader.Core/LockVisit.cs:57 the 5 second wall-clock grace is unconfirmed (reviews/s774a-b3-medium.md #3)
- src/Dino/DinoReader.App/ScreenReader.cs:31 only two exact Samsung accessibility service ids are known (reviews/s774b-medium-2.md #1)
- src/Dino/DinoReader.App/GatePage.xaml.cs:824 wrong tries are unlimited (reviews/s774b-high.md #3)
- src/Dino/DinoReader.Core/GateOrigin.cs:13 `store_tab`, `settings_tab` and `playlists_tab` are in the policy, but no code sends them (reviews/s774b-high.md #4)
- src/Dino/DinoReader.Core/LockVisit.cs:10 the `lock_closed` detail `after_buying` is listed, but no app code sends it yet (not in a review file; see part A's open choice 2)
- src/Dino/DinoReader.App/Resources/Strings/Features/Gate.fr.resx:7 the French question has a normal space before "?" (reviews/s774b-high.md #5)
- src/Dino/DinoReader.App/GatePage.xaml.cs:209 on an open foldable every gap between the pad's columns is as wide as the crease gap (reviews/s774b-high.md #6)
- src/Dino/DinoReader.App/Platforms/Windows/DinoKeyboard.cs:243 a digit character typed with Ctrl or AltGr held goes into the answer (reviews/s774b-high.md #7)
- src/Dino/DinoReader.App/GatePage.xaml.cs:472 `gate_left` also counts leaving at the hold step (not in a review file)
- src/Dino/DinoReader.App/App.xaml.cs:104 "went to the background" in the privacy text also covers a new window and the update page (not in a review file; the update page is also in part A's small findings)
- src/Dino/DinoReader.App/GatePage.xaml.cs:821 the direction set repeats what `TextFlowHandlers` already does (reviews/s774b-medium.md #1)
- src/Dino/DinoReader.App/GatePage.xaml.cs:821 a page-set direction could go stale after a later direct text write; none exists today (reviews/s774b-medium.md #2)
- src/Dino/DinoReader.App/GatePage.xaml.cs:281 on the short card a right-to-left question aligns right while the English title stays left (reviews/s774b-medium.md #3)
- tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs:138 the direction test only matches source text (reviews/s774b-medium.md #4)
- tests/Dino/DinoReader.Tests/UiUsageGatePageTests.cs:105 the switch-control asserts check source text, not behaviour (reviews/s774b-medium-2.md #2)

### Slice 729: Dino: build the iOS app with Xcode 27.3

- .maestro/dino/leave-book-stops-read.yaml:50 this flow, `default-view-per-book.yaml` and `ios-leave-book-stops-read.yaml` still open the locked `good-enough` (reviews/s729-high.md #1)
- .github/workflows/dinoreader-windows.yml:300 the NuGet cache key holds neither the SDK version nor the workload set, so the new runtime packs are never saved (reviews/s729-high.md #2)
- .github/workflows/dinoreader-windows.yml:186 the comment says `SDK_VERSION` and `WORKLOAD_SET` "must match each other", but they are now 11.0.101 and 11.0.101.2 (reviews/s729-high.md #3)
- src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs:28 the value is light until a scene connects, so a dark cold launch is to be confirmed on a device (reviews/s729-b3-medium.md #1)
- src/Dino/DinoReader.App/Platforms/iOS/IosSystemTheme.cs:28 the cached style is used after the last scene is gone (reviews/s729-b3-medium.md #2)
- tools/cloud/ensure-dotnet.sh:57 relies on the ascending order of `--list-sdks`; an image below the floor gives a misleading error (reviews/s729-b3-medium.md #4)

### Slice 782: Dino: the spoken "story of" lines have wrong grammar in five languages

- .claude/skills/add-dino-language/SKILL.md:20 still names the deleted `FlavourWords` ("nothing reads `FlavourWords`") (noted while building; also in reviews/s782-high.md, checked list)
- docs/plan/slices/782-dino-story-of-lines-grammar.md:7 Touches lists `ReaderSchemaTests.cs`, which this slice does not edit (reviews/s782-medium.md #2)
- src/Dino/DinoReader.Core/StoryEndingLine.cs:79 a title ending in "!" or "?" gives "?."; older than this slice, every language (reviews/s782-medium.md #3)
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:298 the missed-line output names no book, language or reader (reviews/s782-high.md #1)
- tools/dino/DinoReader.BookBuilder/FrozenReader.cs:175 the total for a reader without the language leaves out the spoken lines (reviews/s782-high.md #2)
- tests/Dino/DinoReader.Tests/FrozenReaderSpokenTests.cs:50 only the `ending` line is tested, not `nowStory` or `title` (reviews/s782-high.md #3)
- destination-seagull-island/audio/pt/manifest.json:1480 (and pl, in dino-content) a title with its own colon gives two colons in both story-of lines; worth one listen (reviews/s782-content-high.md #1)
- .maestro/dino/reading-sound-getting.yaml:23 sends `skip-first-run` with no wait for the first-run screen; may flake (reviews/s782-check.md #1)
- .github/workflows/tools-selftests.yml:212 the `lock` flag is read from `files-audio-alignment.txt` (files changed since that job last passed), but the job starts on the expanded list and `check-audio-record.mjs` compares with the pull request's base; so a second push that leaves `content.lock` alone, while another job's list still names it, starts the job without its `npm ci` and it fails (run 52803161309, 2026-12-30). The push after a failure takes the whole pull request again. Fix: always install, or set the flag from the pull request's own diff (found while shipping, cause read from the workflow)

### Slice 764: Dino on Windows: one window however often it is started, and a start that is not slow

- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:71 the redirect result is never read; a hung first copy makes later starts end silently (reviews/s764-high.md #2)
- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:124 the window is read only from `Window.Created`, with no `HandlerChanged` fallback (reviews/s764-high.md #3)
- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:90 two starts at once after a crash can open two windows (reviews/s764-high.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs:137 a start between the close and `Window.Destroying` opens no window (reviews/s764-high.md #5)
- src/Dino/DinoReader.App/StartTimeWatch.cs:32 local times, so a clock change moves the count; the handler stays subscribed (reviews/s764-high.md #6)
- tools/desktop-vm/checks/dino-force-end.ps1:136 the check can pass without the second start reaching the app (reviews/s764-medium.md #2)
- tools/desktop-vm/checks/dino-force-end.ps1:12 wording left from the two-copies behaviour (reviews/s764-medium.md #3)
- tools/desktop-vm/_common.ps1:413 the desktop wait returns at first sight of the shell, while logon work may still run (reviews/s764-medium-2.md #1)
- tools/desktop-vm/_common.ps1:411 the desktop wait prints nothing (reviews/s764-medium-2.md #2)
- tools/desktop-vm/_common.ps1:417 a timeout with no screenshot ends in an empty `screen:` (reviews/s764-medium-2.md #3)
- src/Dino/DinoReader.App/StartTimeWatch.cs:22 the picture detail is read before `Close()`, a narrow race (reviews/s764-item6-medium.md #1)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:134 nothing checks that the picture is visible, takes no focus and sits under the app's window (reviews/s764-item6-high.md #2)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:35 the picture mutex and the single-instance key are claimed separately (reviews/s764-item6-high.md #3)
- src/Dino/DinoReader.App/App.xaml.cs:113 a root page replaced before its first layout leaves the picture up to 60 s (reviews/s764-item6-high.md #4)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:113 the window class has no cursor (reviews/s764-item6-high.md #5)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:236 a throw inside the `Canvas` constructor leaks its GDI+ objects until the process ends (reviews/s764-item6-high.md #6)
- src/Dino/DinoReader.App/Platforms/Windows/StartPicture.cs:409 the P/Invoke declarations were written with no documentation lookup (reviews/s764-item6-high.md #7)

### Slice 783: Dino: the Microsoft Store takes the listing texts, and a refused update says why

- `.github/workflows/store-submit.yml:287` The publish output is printed only after `msstore publish` exits, so a stall that hits the step's 40-minute limit (or a cancel) leaves no output and no reason in the log (reviews/s783-b1-high.md #2)
- Partly fixed by the redesign: no line is dropped after an address; when the address ends at a line end the next line loses its first word, so a one-word line such as `Error!` there is still emptied (reviews/s783-b1-high.md #4)
- `.github/workflows/store-submit.yml:340` A transient 5xx on the `full` update is treated like a content refusal, so the release can send less text (reviews/s783-b1-high.md #5)
- `.github/workflows/store-submit.yml:361` `text_note` can hold an exception message and is not passed through `msstore-output.mjs clean` (reviews/s783-b1-medium.md #3)
- Accepted by the redesign: by its one model an address never holds a quote, so a quote ends it; the reviewer's made-up input (a line cut right after a closing quote) still prints the next line (reviews/s783-b1-medium.md #4)
- `.github/scripts/msstore-output.mjs:64` Short fragments of a wrapped access token still reach the log; not confirmed that `msstore -v` prints a token at all (reviews/s783-b1-redesign.md #1)
- `.github/scripts/msstore-output.mjs:31` A secret in backslash-escaped JSON is not removed (reviews/s783-b1-redesign.md #2)
- `.github/scripts/msstore-output.mjs:47` A lone carriage return is not treated as a line break (reviews/s783-b1-redesign.md #3)
- `.github/scripts/msstore-output.mjs:23` A line ending in the word `HTTP` makes the next line lose its first word (reviews/s783-b1-redesign.md #4)
- `.github/scripts/msstore-output.mjs:29` A reason loses a word or a target where no secret is present (reviews/s783-b1-redesign.md #5)

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part C)

- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2314 `LockedShelfKey` looks only at locked copies, so a lapsed plan or a purchase can leave a store tile with its old tap result until the next appearing or lock change (reviews/s775c-high.md #2)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:55 `ShelfBooks.Build` gets no `justBought`, so the app passes no bought ids (reviews/s775c-high.md #3)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:201 a free store book not on the phone downloads on a child's tap, outside `_busy`, with no cellular check, and a failure says nothing (reviews/s775c-high.md #5)
- src/Dino/DinoReader.App/NewBooks/StorePage.JustArrived.cs:64 `ClearJustArrived` keeps `_handedBookId` and the hand-off, so an old book's page can open after a later unlock (reviews/s775c-high.md #6)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:40 `ChildShelfTiles` is over 30 lines (reviews/s775c-high.md #7)
- src/Dino/DinoReader.App/GalleryPage.xaml:89 a screen reader cannot tell that a book only previews: the lock mark is hidden from it and the cover's name says only "New" (reviews/s775c-high.md #8)
- src/Dino/DinoReader.App/GalleryPage.ShelfPreview.cs:88 a cover fetch that keeps failing is retried in every build and takes budget before later books (reviews/s775c-medium.md #2)
- tests/Dino/DinoReader.Tests/LockedScreenTests.cs:164 the cover-budget test reads source wording, not behaviour (reviews/s775c-medium.md #3)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:390 the quiet link's lock is the app's own, not the board's stroke (reviews/s775c-b3-medium-2.md #1)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:353 whether a long translation wraps in the icon row is not proven (reviews/s775c-b3-medium-2.md #2)
- .maestro/dino/store-preview.yaml:116 the short preview can end by itself before Pause is tapped (reviews/s775c-b3-medium-2.md #3)
- tools/desktop-vm/checks/dino-store.ps1:384 the sells-nothing check scans the whole window, not only the pop-up (reviews/s775c-b3-medium-2.md #4)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:176 the end page stays inside the safe area, so the S21 shows a dark status-bar strip above the picture (reviews/s775c-b3-medium-2.md #5)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:83 the end page has no close control, so an iPhone leaves it only by the two choices or the edge swipe (reviews/s775c-b3-medium-2.md #9)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:119 a reopen after a turn or resize can log the old shape, Debug only (reviews/s775c-b4-medium.md #1)
- .maestro/dino/shelf-new-books.yaml:7 the `[Preview] end sheet shape=page` log step was removed because the first opening used to log before the view had a size; the app now logs once it has a size, so the line could return, and `store-preview` covers the page shape (reviews/s775c-b4-medium.md #2)
- src/Dino/DinoReader.App/Reading/PreviewEndSheet.cs:318 `NewPageCover` copies the cover-frame code of `PictureTextPages.PreviewCoverPicture` (reviews/s775c-b4-medium.md #4)

### Slice 778: Dino: the tour after setup has two stops and ends on the locked shelf

- src/Dino/DinoReader.App/GalleryPage.xaml.cs:2860 a throwing `ToggleLockAsync` after "done" leaves the shelf unlocked until the next start (reviews/s778-high.md #2)
- src/Dino/DinoReader.App/Resources/Strings/Features/TourWide.resx:10 the stop-2 hint "Tap ⋮ to try it." was not compared with the board (reviews/s778-high.md #3)
- tools/desktop-vm/checks/_lib.ps1:243 an unused variable and helper of the deleted stops, and comments that still say "five-step tour" (reviews/s778-high.md #4)
- tests/Dino/DinoReader.Tests/TourSessionTests.cs:223 the "no done count" test reads only a 260-character window (reviews/s778-high.md #6)
- .maestro/dino/ios-onboarding-tour.yaml:63 both iOS flows pick the free card by position with no title check (reviews/s778-medium-2.md #2)
- .maestro/dino/ios-fold-onboarding-tour.yaml:53 the comment speaks of a restart this flow never does (reviews/s778-medium-2.md #3)
- src/Dino/DinoReader.App/Tour/StorePage.Tour.cs:23 `TourShowHomeTop` does not close an open book page or the Dino Plus page (reviews/s778-medium-2.md #4)
- src/Dino/DinoReader.App/Tour/TourSession.cs:96 a second prepare after a lock clears the All books filter (reviews/s778-medium-2.md #5)
- tests/Dino/DinoReader.Tests/TourSessionTests.cs:297 the scroll test only scans source text (reviews/s778-medium-2.md #6)
- src/Dino/DinoReader.App/Tour/StorePage.Tour.cs:19 `TourFreeShelf` and `TourFreeRow` read `IsVisible`, which does not mean the Store is in front (reviews/s778-medium-3.md #2)
- tools/desktop-vm/checks/dino-old-user-tour.ps1:141 the hidden-Store step was not shown to fail without the fix (reviews/s778-medium-4.md #1)
- tools/desktop-vm/checks/dino-old-user-tour.ps1:121 a home scrolled past every card still fails the wait (reviews/s778-medium-5.md #1)

### Slice 781: Dino: `spkfirst-play` and `spkfirst-action-after` flows need the clean start

- .maestro/dino/spkfirst-action-after.yaml:1 the read section has no `# expect-log: HOOK read start`, so nothing proves a read began (reviews/s781-high.md #2)
- .maestro/dino/spkfirst-play.yaml:71 the retry loop repeats `open-book ... play: page`, so a slow reading surface may start the read again (reviews/s781-high.md #4)
- .maestro/dino/spkfirst-play.yaml:22 (same text in spkfirst-action-after.yaml:21) the comment's "no pack check" is broader than the code: `OpenBookAsync` first waits for any `fetch-audio-pack` in flight (reviews/s781-medium.md #2)

### Slice 780: Dino: leftovers of night 2026-12-29-1927

- tools/emulator/run-flows.ps1:500 `Test-FlowRotates` follows a sub-flow only one level (reviews/s780-high.md #2): small, no run has shown it
- .github/workflows/play-submit.yml:77 the comment and the grep are stale now that `play-upload.mjs` exits 1 when Play refuses (reviews/s780-high.md #3): outside the slice's Touches
- worker/sonos-link.ts:842 a refused refresh with a part of the login missing is counted `login_missing`, a browse counts it `login_partial` (reviews/s780-high.md #4): small, no run has shown it
- .github/scripts/ios-sim-replace.sh:124 the 240 s warm-up limit is below the driver's own 300 s startup limit (reviews/s780-high.md #5): small, no run has shown it
- .github/scripts/testflight-upload-api.mjs:339 a 409 on a commit first sends a second commit without the checksum, which the comment does not say (reviews/s780-high.md #6): small, no run has shown it
- worker/sonos.ts:53 with telemetry on and no dataset the D1 read still runs and its result is dropped (reviews/s780-high.md #7): small, no run has shown it
- tools/lease-common.ps1:435 `Test-DumpsysWrites` still reads some writing `dumpsys` forms as reads (reviews/s780-high.md #8): small, no run has shown it
- src/Dino/DinoReader.App/App.xaml.cs:31 `IsLive` does not check that the live window is still open (reviews/s780-high.md #9): small, no run has shown it
- .maestro/dino/dino-shelf-columns-sideways.yaml:33 `landscape-start` reads `tiles=any`, so a tile lost by rotating is not caught (reviews/s780-flows-medium.md #1): small, no run has shown it
- .maestro/dino/dino-shelf-columns-sideways.yaml:5 no run shows the split sideways flow failing with `SPACING=off` (reviews/s780-flows-medium.md #2): small, no run has shown it
- .maestro/dino/helpers/shelf-columns-setup.yaml:1 the header says it ends upright but it does not set the orientation (reviews/s780-flows-medium.md #3): small, no run has shown it
- .maestro/dino/dino-shelf-columns-sideways.yaml:24 the `landscape-*` steps pass even if the screen never rotates (reviews/s780-flows-medium.md #4): older than the slice
- .maestro/dino/dino-shelf-columns-sideways.yaml:131 the reorder step passes even if the move is never delivered (reviews/s780-flows-medium.md #5): older than the slice
- tools/desktop-vm/checks/_lib.ps1:240 a search inside another retry does not get a fresh window on retry (reviews/s780-late-high.md #1): small, no run has shown it
- tools/desktop-vm/checks/dino-keyboard.ps1:30 a dead app is retried about 5 s and reported as a failing search (reviews/s780-late-high.md #2): small, no run has shown it
- tools/desktop-vm/checks/dino-store.ps1:216 the wait for the first chip's bounds accepts empty bounds at once (reviews/s780-check-medium.md #1): small, no run has shown it
- tools/desktop-vm/checks/dino-store.ps1:584 the home-card filter calls `.StartsWith` on a name that can be null (reviews/s780-check-medium.md #2): older than the slice
- tools/desktop-vm/checks/dino-store.ps1:518 a window full of failed reads is taken as the element being absent (reviews/s780-check-medium.md #3): small, no run has shown it
- tools/desktop-vm/checks/dino-store.ps1:538 an empty grid now ends in another failure message (reviews/s780-check-medium.md #4): small, no run has shown it

### Slice 779: Dino: the `store-tablet` and `spkfirst-pages` flows fail

- .maestro/dino/spkfirst-pages.yaml:55 the StoryTile wait after the import cannot show the tortoise landed (reviews/s779-medium-2.md #1)
- .maestro/dino/spkfirst-pages.yaml:5 the expect-log line is tied to the typed id (reviews/s779-medium-2.md #2)

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part A)

- src/Dino/DinoReader.Core/BookAccess.cs:421 the dead stubs `OwnProductsToAsk` and `MissingGroupReport.Take` and their comments stay (reviews/s775a-b1-high.md #7)
- src/Dino/DinoReader.App/Testing/FakePurchases.cs:264 the pretend store sends a currency, so its prices are saved up to 24 h; no harm found (reviews/s775a-b1-high.md #6)
- src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs:226 the `no_price` trace list also names plan ids and cached ids, trace noise only (reviews/s775a-b1-medium.md #2)
- src/Dino/DinoReader.App/Testing/FakePurchases.Ownership.cs:116 the pretend store's early price answer has no `Details`, Debug only (reviews/s775a-b1-medium.md #3)

### Slice 773: Dino: people who already have the free books keep them, and new users get two others

- `.maestro/dino/high-res-limited-then-wifi.yaml:6` the header says `high-res-swap-on-wifi` needs the downloaded book's high-res pack; any due book satisfies it (`reviews/s773c-medium-4.md` #1).
- `src/Dino/DinoReader.App/Testing/DinoTestCommands.cs:804` once A6 is built, the two `open-book` calls of the three high-res flows may push two reading screens (read from the code, not run) (`reviews/s773c-medium-4.md` #2).
- src/Dino/DinoReader.App/StoreClient.cs:1312 `kept_free` `refused` also counts a final 429 or 503, once per request, so one outage over-counts (reviews/s773a-medium-2.md #1; PR #2818 comment 8211603502 #4)
- tests/Dino/DinoReader.Tests/KeptFreeBooksTests.cs:47 the wiring tests copy the app's conditions instead of calling app code (PR #2818 comment 8211603502 #5)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:19 a kept book downloaded or updated before the settings load is not counted (reviews/s773a-medium.md #1)
- src/Dino/DinoReader.App/StoreClient.cs:259 before the shelf has been read, an unrecorded kept copy is taken as not kept; the next try works (reviews/s773a-medium-2.md #2)
- src/Dino/DinoReader.App/StoreClient.cs:1038 `_keptHold` has one slot per book id, so one finishing run drops another run's hold on the same book (reviews/s773a-medium-2.md #3)
- src/Dino/DinoReader.Core/SubscriptionAccess.cs:355 a shelf stamp between a download's import and `RecordUnlock` could write `Free` for a subscriber's copy; not reproduced (reviews/s773a-medium-2.md #4)
- src/Dino/DinoReader.Core/StoreFileProof.cs:22 the `IsKeptRequest` comment still says "no proof" (reviews/s773a-medium-2.md #5)
- src/Dino/DinoReader.App/StoreClient.cs:1461 `Fetchable` and `BookUpdater`'s `MayUpdate` can give two "on shelf" answers for one book; no shipped caller shows it (reviews/s773a-medium-2.md #6)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:66 a backup made before the first store read misses an unrecorded kept copy (reviews/s773a-medium-2.md #7)
- src/Dino/DinoReader.App/Purchases/BookSales.Kept.cs:15 the comments of `IsKeptForRequest` and `IsKeptAndSold` no longer describe the request-time answer; only the comments are stale (as part A recorded it)
- tools/phone/checks/kept-free-books.ps1:193 the `[StoreOrder]` line cannot show whether a kept book would lose its Buy button (reviews/s773a-medium-3.md #1)
- tools/phone/checks/kept-free-books.ps1:194 the "no record" assertion also passes when the records cannot be read (reviews/s773a-medium-3.md #2)
- tools/phone/checks/kept-free-books.ps1:73 `banners locked=1` does not say which book is locked; only the third process ties it to the control (reviews/s773a-medium-3.md #3)
- tools/phone/checks/kept-free-books.ps1:173 the record checks after removal and re-download cannot fail, since the hook skips the app's record clean-up (reviews/s773a-medium-3.md #4)
- tools/phone/checks/kept-free-books.ps1:196 the check ends with the dev app running and its state changed (reviews/s773a-medium-3.md #5)
- tools/phone/checks/kept-free-books.ps1:159 the added sound listing assumes the phone's sound language is English (reviews/s773a-medium-3.md #6)
- worker/events/dino.ts:221 the comment says the book is one of the 4, but the rule accepts `kept_free` about any store book (reviews/s773b-medium.md #2)
- worker/stories.test.mjs:235 no test of the listening route with the header, nor of a refused proof on audio (reviews/s773b-medium.md #3)
- worker/kept-free.ts:18 the header can be made up by anyone, which opens those 4 books only; the recorded design, Decision 181 (reviews/s773b-medium.md #4)
- worker/stories.ts:1281 a kept request that also carries a proof gets 503 or 429 when the store cannot be asked or the limit is reached; as B1 says (reviews/s773b-high.md #1)
