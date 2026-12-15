# iOS `(TestFlight)` lines in `unverified.md`: what needs a real iPhone, what runs on the simulator (Slice 561 item 1)

Read from `docs/plan/unverified.md` in the Slice 561 worktree on 2026-12-09: 64 lines carry the `(TestFlight)` tag. Line numbers are that file's. The sorting is by each line's own text; a simulator line that fails on its first run is a bug (its own slice), and its line stays.

Why each class: the simulator has no microphone input, no real purchases (no App Store account), no VoiceOver speaker, no cellular link, no lock-screen audio and no notch hardware; it does run the Debug app with the `dino-test://` hooks, Maestro taps, orientation and the live store over the runner's network.

## A. Simulator, batch 1 (built in this slice: `.maestro/dino/ios-*.yaml`)

| unverified.md line | Check | iOS flow (new) | Android flow it mirrors |
|---|---|---|---|
| 532 (Slice 382) | iOS pan: scroll view waits for the cover's pan, a tap on a cover still lifts | `ios-shelf-reorder-pan.yaml` | `shelf-reorder.yaml` |
| 878 (Slice 230) | back up, restore, recordings come back | `ios-backup-restore-recordings.yaml` | `dino-backup-restore-recordings.yaml` |
| 680 (Slice 324) | fresh install shows 1x on the Reading speed page (the pre-made clip at normal speed is not in this flow) | `ios-reading-speed-row.yaml` | `settings-reading-speed-row.yaml` |
| 904 (Slice 226) | a settings row with the button text left null keeps its height; the speed row opens on iOS | `ios-reading-speed-row.yaml` (row opens; the height look stays with the owner) | `settings-reading-speed-row.yaml` |
| 924 (Slice 171) | line reader and the card's scroll, English and Farsi | `ios-line-reader-card.yaml` (a crash or dead page; the look of the scroll is a screenshot read) | none |

## B. Simulator, later batches (flow to write, mirror named)

| line | Check | Mirror |
|---|---|---|
| 480, 492 (Slice 405) | back cover in Farsi and Japanese | `back-cover-fa.yaml`, `back-cover-ar.yaml`, `back-cover.yaml`; iOS flow `ios-back-cover.yaml` (English, Farsi, Japanese; already built before batch 11) PASS in runs 48304210898 and 48320106732, its shots `ios-back-cover-*` are kept in the draft release of later runs for a person to read; batch 11 run 49189248646: Farsi passed on the shot, Japanese breaks the author's name mid-name |
| 890 (Slice 237), 594, 604 (Slice 359) | back cover page and its drawn picture | `back-cover.yaml`, `back-cover-picture.yaml` |
| 528 (Slice 381) | notch / Dynamic Island: the first-run tour copies on their targets (Pro Max pattern) | `onboarding-phone.yaml`, `ios-shelf-fit.yaml`; iOS flow `ios-onboarding-phone.yaml` built (batch 9), PASS in run 49038822202 (263 s); no screenshot or log line is read, so the notch / Dynamic Island look is not proven and the line stays open |
| 636 (Slice 349) | corner status bar and tabs | `dino-corner-status-bar-and-tabs.yaml` |
| 666, 669 (Slice 325) | home bar and island insets, landscape flip, kids' shelf (an iPhone 8 is a simulator device; the real glass is not) | `dino-landscape-*.yaml`, `dino-redesign-*.yaml`; iOS flow `ios-insets-shelf-corner.yaml` and first-run shots in `ios-onboarding-phone.yaml` built (batch 11), both PASS in run 49194894024 (iPhone 11 Pro Max simulator); the shots show cream strips and a locked portrait shelf with no header, so the lines stay open; no iPhone 8 runtime on the runner |
| 854, 867, 870 (Slice 232) | 854 gate, intro and first run sideways; 867 Record sideways (Cast and the text editor are gone, Slice 278 part B); 870 reading screen sideways | `dino-landscape-*.yaml`, `record-page-shows-words.yaml`; iOS flows `ios-landscape-reading.yaml` (870), `ios-landscape-shelf.yaml` (shelf, no line), PASS in run 48908233727, markers not read; `ios-landscape-record.yaml` (867) and `ios-landscape-gate.yaml` (854, gate only; intro and first run need a fresh install, not built) built in batch 12, not run |
| 676, 677 (Slice 323) | Farsi shelf titles (Vazirmatn font) and picking فارسی | `shelf-titles-follow-story-language.yaml`; iOS flow `ios-shelf-titles-follow-story-language.yaml` PASS (run 48471422503, 318 s); the Vazirmatn font look stays a person's read |
| 730 (Slice 285) | changing the app language fetches the books' sound | `language-change-fetches-audio.yaml`; iOS flow `ios-language-change-fetches-audio.yaml` PASS (runs 48805038217 and 49189248646; the second read the log markers) |
| 781 (Slice 262) | shelf-audio card and runner | `shelf-audio-on-start.yaml`; iOS flow `ios-shelf-audio-on-start.yaml` PASS (runs 48805038217 and 49189248646; the second read the log markers) |
| 788 (Slice 261) | first-run book picker | `first-books-picker.yaml` |
| 808 (Slice 255) | animal clip playback | `animal-clip-plays.yaml`; iOS flow `ios-animal-clip-plays.yaml` PASS (run 48464596446, 170 s); the marker `[Reading] animal clip Pig plays` was read in the CI log of that run (the flow itself cannot read it), so the line passed on that log read |
| 814 (Slice 248) | leaving a book stops its read | `leave-book-stops-read.yaml`; iOS flow `ios-leave-book-stops-read.yaml` PASS (run 48464596446, 187 s; proves only "second book opens idle"); the log marker `[Reading] left the page, read stopped` was not seen then; it was found in batch 11 run 49189248646 (one log for the whole batch) |
| 840 (Slice 246) | pre-made audio rate and playback; live store download | `premade-audio-plays.yaml`, `ios-read-audio.yaml` |
| 844 (Slice 244) | the three-time Back / re-read / background run on Farsi Three Little Pigs (the iPhone 8 is a device pattern) | `ios-read-back-reread-background.yaml` (exists, add the Farsi variant) |
| 652 (Slice 322), 620 (Slice 352) | `Window.Stopped` / `Resumed` handlers and the `DidEnterBackground` flush | `ios-read-back-reread-background.yaml` |
| 625 (Slice 351), 212 (Slice 500) | usage context fields, fallback reasons and new events | `usage-context.yaml`, usage flows |
| 580 (Slice 364), 1096 (Slice 357) | server-error messages, one refused Get | the `status*` store-mode flows |
| 484 (Slice 396) | Store Restore link and its result message (the link, not a purchase) | `dino-redesign-store-settings.yaml`; iOS flow `ios-store-settings-restore.yaml` built (batch 5), not yet run (portrait part plus the Restore link; no purchase, no landscape half) |
| 1131 (Slice 297), 1134 (Slice 300), 1110 (Slice 320) | wizard layout; shared code runs; new hooks tried | `onboarding-phone.yaml`, `first-run.yaml`; iOS flows `ios-onboarding-phone.yaml`, `ios-onboarding-skip.yaml`, `ios-skip-first-run-persists.yaml` built (batch 9), all three PASS in run 49038822202 (263 s, 123 s, 221 s); no recording on the simulator (page not ported), no log line read, so the lines stay open |
| 1013, 1014 (Slice 379) | status-bar icon colour per page; NavigationPage / TabbedPage handlers | any shelf and reading flow, with a screenshot read; iOS flow `ios-status-bar-icons.yaml` built (batch 11), PASS in run 49189248646: system dark mode, shots `ios-status-*`; light pages pass, the night reading page is cream (fail, needs its own slice) |
| 1062 (Slice 370) | upgrade over an older build (needs an older simulator build to install first) | none |
| 662 (Slice 321) | reorder layer on phone and tablet (an iPad simulator); struck through since (ran in production, the look has no event) | `shelf-reorder.yaml`; iOS flow `ios-shelf-reorder-pan.yaml`, run on the phone; the iPad run of the same flow (with the shot `ios-reorder-layer`) is planned in batch 12, not run |
| 217 (Slice 466), 880 (Slice 230), 689, 704, 742 | layouts and "same flow on an iPhone" lines whose text names no hardware: run the matching flow, read screenshots. 689 is Slice 313 (book text and sound match), 704 is Slice 305 (TestFlight look, struck through since) | the slice's own flows |
| (no line: Slice 375, "Device: parts B-D") | an iPad on an unmetered link chooses the high-res package directly (the standard-then-swap half is not covered by the simulator); the test store has no high-res pack, the live store does | iOS flow `ios-two-picture-sizes.yaml` built (batch 12), not run |

## C. Needs a real iPhone, a store account or a person

| line | Why |
|---|---|
| 18 | the umbrella pointer line of Slice 519 (the owner's one sitting); stays until every check under it is gone |
| 44, 1265, 1267 | RTST (maintenance mode): parked, not Dino |
| 329 (Slice 441), 879 (Slice 230) | VoiceOver on an iPad and on the new Record/Backup lines: a screen reader needs a person |
| 476, 487 (Slices 397, 396), 516 (Slice 384), 1027 (Slice 378) | real store purchases, Restore and Redeem, sandbox plans, a TestFlight build with the gate on |
| 496 (Slice 402) | how the pictures look in App Store search on an iOS 27 device |
| 500 (Slice 401), 554 (Slice 362), 718 (Slice 286) | the microphone permission prompt and recording: no microphone on the simulator |
| 520 (Slice 383), 1006 (Slice 379), 1224 (Slice 183) | audio with the iPhone locked, the background download session, a StoreKit sheet, document scanner: need a locked real device |
| 570 (Slice 360) | the cellular pack download: no cellular link on the simulator |
| 1103 (Slice 295) | the Slice 274 crash path on a Release TestFlight build |

Counts: A 5 lines (batch 1), B 40 lines, C 19 lines; total 64.
