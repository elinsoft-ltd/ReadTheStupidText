# Not yet tried on a device

Every slice's open Not yet verified checks, newest slice first. A line leaves when the check passes on a device or the user confirms it; plan.md's Outstanding work keeps only the count. The user (2026-11-01 07:31): "I dont have time to check your shit on ios"; the lines stay here until a device run or the user clears them.

**Only what can be tested stays here** (the user, 2026-11-08: "keep only whatever I can test"). Each line starts with who tests it: **You** (the user: the iPhone, the S21 by hand, the Echo, the Sonos, an English or Farsi read, a decision or account only you hold) or **Device** (Claude, on the Android emulator or tablet AVD, the S21 by script, or the Windows VM). Checks nobody here can test were removed; behaviours only real use shows are watched in production data instead; checks that need the user's ear are listening-page slices 330-343. All three lists are in the [record](notes/2026-11-08-unverified-triage.md). Earlier on 2026-11-08: triaged 2026-11-08: 106 lines removed as replaced, already done, proven in production or not a check; the real gaps moved to [Slice 316](slices/316-unverified-triage-gaps.md); the Slice 43-95 lines that were still open moved here from [outstanding-older](notes/2026-10-25-outstanding-older.md) ([record](notes/2026-11-08-unverified-triage.md)). The 2026-11-08 device run (emulator, S21, VM) passed 49 more and the user's iPhone session 2 more; same record.

**Read The Stupid Text dropped 2026-12-18** (owner: "w the fuck the lines are parked?! the fucking project is dead! I might even delete it! drop any work relevant to RTST part! I only care about dino!"): 25 RTST-only check lines were removed from this file, and the 30 `[phone]` checks in the old RTST note are not to be run either. Nothing is listed, run or chased for RTST.

## For the owner

*Slice 519 (2026-12-06): these are the only lines that become "Needs you" cards. Each groups one sitting; the detail of every check is the line of the same slice below, tagged `**For the owner (<group>):**`, which makes no card of its own. Claude's own checks (S21 by script, emulator, Windows VM, curl, Chrome, CI and store read APIs) were re-tagged `[phone]`, `[cloud]`, `[chrome]` or `[session]`.*

*Hands-on page (2026-12-18, after the owner said "I dont know how to test 3. give me a page with actions 1 by 1 where I can click done! or write a text if something can fail or should be checked"): a private checklist page, https://claude.ai/artifact/8QmQ14iaNjzczt6tcxuhNx ("Dino hands-on checks"), holds 92 of the 112 open `**For the owner (<group>):**` lines as plain numbered steps with Done / It failed and a note. A session reads the owner's ticks and notes from the page's database (collection `results`, document id `u<line number on 2026-12-18>`), then strikes the matching lines here with his note and the date. The other 19 lines were struck or retagged `[chrome]` or `[session]` on 2026-12-18 (see each line).*

*The owner reads and listens only in English and Farsi (owner, 2026-12-06: "I dont review anything other than these 2 languages"). Machine drafts in the other 13 languages ship as they are and are never an owner step; a `(native read)` line below asks only for its Farsi and English parts.*

### Slice 606: Dino iOS main-thread stalls ([slice](slices/606-dino-ios-remaining-main-thread-stalls.md))
- [owner] ~~**You:** buy, then cancel, a subscription on your iPhone with the newest TestFlight Dino build.~~ Done 2026-12-16: owner, "I did that just now."

### Slice 648: Dino store redesign ([slice](slices/648-dino-store-redesign.md))
- [session] Not an owner step yet (owner, 2026-12-17: "why the fuck do I have a card for something I cannot fucking do?"): once the story-writer has filled part A2, the session adds an `[owner] **You:**` line here asking the owner to read the English and Farsi book blurbs as one list (the other languages are not the owner's to review). (live check 2026-12-29: release not live)

### Slice 520: Feedback loop 2026-12-06-0113 tooling leftovers ([slice](slices/520-feedback-loop-2026-12-06-0113-leftovers.md))


### Slice 519: What the owner sits down to do, in 10 groups ([slice](slices/519-owner-cards-triage.md))
- [owner] **You:** Farsi read and listen | read the machine-drafted Farsi text and listen to the Farsi audio of Slices 112, 159, 228, 230, 260, 286, 291 (Microsoft Store notes), 374 (`fa` store listings), 491 (ear check), 343 (comma fix ear check), the Slice 43-95 block (Farsi keyboard and first-run page) and the Farsi halves of the 14-language slices 325, 355, 357, 358, 362, 364, 396, 397, 398, 399, 403, 405, 413, 418 and 433, one slice at a time; each check is the line tagged `(Farsi)` or `(native read)` under its slice below (12 Farsi and 24 native-read lines, read 2026-12-10).
- [owner] **You:** TestFlight session on your iPhone | one sitting with the newest Dino TestFlight build for the iOS checks of Slices 171, 183, 204, 226, 230, 232, 237, 248, 255, 261, 262, 279, 285, 286, 295, 297, 300, 305, 313, 320, 321, 322, 323, 324, 325, 349, 351, 352, 357, 360, 362, 379, 383, 401, 441 (iPad VoiceOver) and the Slice 43-95 block; each check is the line tagged `(TestFlight)` under its slice below (66 lines, Slice 482 joined 2026-12-10).
- [owner] **You:** Echo session | on your Echo run the checks of Slices 282 and 457 (open, yes, no, search, favourites, repeat, next, end-of-story clip, a real signed request); each check is the line tagged `(Echo)` under its slice below (5 lines).
- [chrome] **You:** Sonos portal | in the Sonos portal the checks of Slices 410 (upload and Self Test), 438 (switch to AppLink) and 440 (search capabilities); a session does them in Chrome once you are signed in to developer.sonos.com (the sign-in line under Slice 479); each is the line tagged `(Sonos)` under its slice below (the 4 open portal lines became `[chrome]` on 2026-12-18: the owner is signed in to developer.sonos.com, so a session does them). The in-app Sonos checks of Slices 289, 436, 437, 439 and 440 moved to `[phone]` on 2026-12-18 (an agent runs them on the S21's Sonos app). (live check 2026-12-30: unreachable: developer.sonos.com is not a domain in .claude/live-checks.local.json)
- [owner] **You:** iPhone and Microsoft sandbox purchases | on your iPhone with the TestFlight build: buy, restore (also on a second install), code redemption and the plan's real end date; on Windows: sign in to the Microsoft Store sandbox test account and buy, restore and redeem (Slices 346, 384, 390, 396, 397 and 455); each check is the line tagged `(real store purchases)` under its slice below (8 lines). The Play purchases are Claude's, on the S21 with Play's test cards (`[phone]` lines; owner, 2026-12-06: "why the fuck does it need me").
- [owner] ~~console and account steps~~ Dropped 2026-12-16, owner: "we are passed the auto submition for review. we should just auto submit for our testers every day" (testers get the newest build daily from the scheduled `testflight-external.yml`, 4 successful runs on 2026-12-16; `appstore-submit.yml` stays a manual button, never run by a session). Old text: your go for one store write: the first `appstore-submit.yml` run. (The Play Console privacy URL field is done: owner "go" 2026-12-16; read in Chrome, it already holds https://dinoreader.sirous.uk/privacy, actioned 2026-10-21.) Old text: your go for two store writes: the Play Console privacy URL field (Slice 43-95 block) and the first `appstore-submit.yml` run; each is the line tagged `(console and account steps)` under its slice below (5 lines). The `pt=` token and the Sonos portal text were done in your Chrome on 2026-12-06; the YouTube look and the privacy sentence are Claude's (`[session]`).
- [owner] **You:** Windows PC session | on a real Windows PC run the real mouse hover, key repeat, title bar, 1100 x 760 opening and real microphone checks of Slices 235 and 279; each is the line tagged `(Windows PC)` under its slice below (3 lines; the title bar colour by eye moved to `[phone]`, the VM run covers it).
- [owner] **You:** real hardware session | with a cellular-only phone and a phone in your hand: the mobile-data prompts of Slices 173, 182, 262 and 278; each is the line tagged `(real hardware)` under its slice below (5 lines).

### Slice 520: feedback loop 2026-12-06-0113 tooling leftovers ([slice](slices/520-feedback-loop-2026-12-06-0113-leftovers.md))
- [owner] ~~ClaudeSkills checks are off: the owner disabled the `tests` and `tests-windows` workflows (`disabled_manually`, read 2026-12-08 15:04Z, https://github.com/ashkansirous/ClaudeSkills/actions); ClaudeSkills PRs (#666 merged; #671 open) merge on the local suite. No billing step is needed while they stay off.~~ Done 2026-12-16: read live, `gh workflow list` for ashkansirous/ClaudeSkills shows `tests` and `tests-windows` disabled_manually; a status note, no action is waiting.

## Dino Reader

### Slice 828: Dino: a message for people who already have the app ([slice](slices/828-dino-changes-message.md))

- [phone] The message waiting for a tour saved part way has not been seen on a device.
- [session] The real grown-up gate before the message on iPhone: the simulator flow's unlock hook stands in for it.
- [session] Persian on iPhone beyond the first version: only the first version was run.
- [session] The row of 3 covers: the Debug hook seeds 2 old free books.
- [session] Windows at 225% text size: scrolling to the last row (the rows run past the area above OK there; the page has a scroll view).
- [session] Tablet and open foldable pictures are the phone emulator resized to those sizes, not real tablet or foldable profiles.

### Slice 814: Dino: a book opens on its cover, the buttons turn whole pages, and it ends on its back cover ([slice](slices/814-dino-cover-whole-pages-back-cover.md))
- [session] iPhone simulator: `ios-page-buttons-and-front-cover.yaml` passed on 7a6a87336 (run 53244093056, silent cover in English only); Persian, the title and ending sound and "Read again" were not run on iPhone.
- [phone] No device run on the code after the last merge of main (7a6a87336); its build and GitHub checks are green.
- [session] Windows VM: the title and ending sound; Persian on Windows.
- [phone] Leaving the front cover by a swipe and by closing the book.
- [phone] A real fold phone (only the open foldable emulator was run).
- [phone] The page-buttons-and-front-cover flows were not re-run after their log marker fix.

### Slice 789: Dino: the book list lives in a database on the phone (part D) ([slice](slices/789-dino-book-database-on-the-phone.md))
- [phone] **An earlier date (Android, iPhone, Windows; D3):** with a book and its English sound on the phone, move the server's book file of one book to an EARLIER date (`files.book.date` in `/api/books/<id>`) and the sound's the same way; on each head start the app, wait for the list read and the background update: the server's `api_requests` must show one `books_file` request and the story route's 200 for that book and one `books_sound` for the sound, the book shows its new text and plays its new sound; a second start shows none. Then put the server's dates back to the ones the phone holds before it has fetched anything: no request. A book that is not on the phone and a language the family does not use: no request.
- [phone] **A paid book arrives whole (Android, iPhone, Windows):** on each head, with an account that holds a real purchase or subscription, download a paid book in the app and open it: the server's `api_requests` shows `books_file` 307, then the story route's `download` 200 (the proof went to that address), and the book opens whole. The refusal without proof is verified on the server (402).
- [phone] **A download that resumes (Android, iPhone, Windows):** start a book download in the app, stop the app part-way (not with Cancel, and never by cutting the device's network), start it again and let it finish: `api_requests` shows `download` 206 and the book opens. In the app only the server's side was read so far.
- [phone] **A file that changed during a stopped download (Android, iPhone, Windows):** stop a book download part-way the same way, change that book's file on the server, start the app again: the download starts from byte 0 (200, not 206), one `.src` file is beside the part, and the book opens with the new text.
- [phone] **Update from the last released build (iPhone, Windows):** install the last released build, download books and sounds, install this build over it and start it: no file downloads again (sizes and times unchanged), `book_list_sync` is `first:ok`, `dino.books.legacy.done` is true, and `api_requests` shows one `books` read, one `stories` read and no `download` or `audio` request. Passed on the S21, from the build before part D.
- [phone] **The update when the first read fails (Android, iPhone, Windows):** needs a test hook or a fake server that fails the first `/api/books` read after the update, never a cut network on a device. Expected: the shelf and shop are as before and nothing downloads; with the read working again the step completes and nothing downloads again.
- [phone] **A new install (iPhone, Windows):** install fresh, start it and wait for the shelf: `api_requests` shows no `stories` request from that device. Android is verified.
- [phone] **Start time on the S21:** run the script of Slice 775 C1e under the PC lock, 23 and 200 books (part C: `reviews/s789c-probe/probe-db.mjs`): the shelf is drawn no later than 2311 and 2322 ms. Not run for part D.
- [session] **Start time on Windows, like for like:** run `dino-start-time` in the same VM on the build before part D and on this build, with the same processor count (2, then 4) and a similar PC load, and compare the cold start and the warm median: this build is not slower.
- [session] **`book_list_sync` from real phones:** only after a release, query the Ninjalog index `dino_usage` for `book_list_sync` rows from a production build: `first` and `changes` results with their counts and seconds.

### Slice 826: Dino: the parent chooses how the grown-up lock opens (part A) ([slice](slices/826-dino-lock-ways.md))
- [owner] **You:** On a real iPhone, once the lock screens are built (part A has no screen, so there is nothing to try yet): a real Face ID and Touch ID match and failure; Face ID lockout after repeated failures and the fall to the phone's code; adding a second face or finger in iOS Settings and meeting the "another way once" ask.
- [session] Part A: the iOS code was never run through the Debug hook on a device or the iOS simulator.
- [phone] Part A: real fingers and faces, and whether an added finger is detected, on a real Android phone (the S21 was not run).
- [phone] Part A: the ask on an Android API 28 emulator.
- [owner] **You:** Once Dino on your Windows PC has the new lock screens, check its window is in front after the Windows Hello box | When a Dino build with the lock screens (Slice 826 parts D and E, not built yet) is on your PC: choose Windows Hello as the way to open the grown-up lock, open the lock, pass Hello, and say whether the Dino window is in front without clicking it. No Debug build is needed. Slice: https://github.com/elinsoft-ltd/ReadTheStupidText/blob/main/docs/plan/slices/826-dino-lock-ways.md

### Slice 826: Dino: the parent chooses how the grown-up lock opens (part C) ([slice](slices/826-dino-lock-ways.md))
- [session] Part C: `ios-notify-ask-unlock` on the iOS simulator (the iOS build and flows did not run).
- [phone] Part C: the `notify-ask-unlock` layout check failed. Likely not from this part, not compared with an old build: on the emulator without billing, the Store price notice's Try again button (`StorePricesTryAgain`, `src/Dino/DinoReader.App/StorePage.xaml:173`) covers the tour card's text "Start with a free book".
- [phone] Part C: nothing was run on the S21.
- [session] Part C: nothing was run on the Windows VM.

### Slice 789: Dino: the book list lives in a database on the phone (part C) ([slice](slices/789-dino-book-database-on-the-phone.md))
- [phone] The update from the released build itself (1.152.10) to this one on a real phone, offline.
- [session] `dino-book-database` in the Windows VM (needs a probe build).
- [phone] The S21 and iPhone simulator checks ran before the last merge of main, whose app changes are in other screens.

### Slice 825: Dino: four test scripts that fail, or cannot run, with nothing wrong in the app ([slice](slices/825-dino-test-scripts-that-fail-without-an-app-fault.md))
- [session] `Invoke-DesktopTest.ps1 -App dino` with no `-Group` (the five groups one after another, each with its own VM start) has not been run on the VM: each group ran with `-Group`, and the loop's logic has the self-test with no VM.

### Slice 823: Dino: Back on the Sonos link screen does not go back to the Sonos app ([slice](slices/823-dino-sonos-back-does-not-return-to-sonos-app.md))
- [owner] **You:** On your iPhone, tap iOS's "back to Sonos" on Dino's Sonos link screen | When you open Dino from the Sonos app on your iPhone (for example during the Slice 771 Connect step), first tap the small "back to Sonos" control at the top left instead of Connect, and say whether you land in the Sonos app. Dino from TestFlight: https://testflight.apple.com/v1/app/6825053435. Slice 823 did not change iOS, so you need not wait for a new build. (needs your iPhone and your real Sonos; no signed-in device: nothing on this PC drives a real iPhone)
- [phone] Android: Back on the Sonos link screen with books on the shelf was not run, nor the back gesture (the emulator script sent the Back key only).

### Slice 818: Dino: on Windows the grown-up gate draws the Enter key empty in Persian ([slice](slices/818-dino-windows-gate-enter-key-empty-in-persian.md))
- [session] A hint wrapping onto a second line on a real screen in Persian and Arabic.
- [session] Windows Narrator speaking the hint. UI Automation gives the whole sentence as one exact name in English, Persian and Arabic (`dino-gate-languages`); Narrator itself was not run.
- [session] A look at the gate on an iPad (compiled and covered by shared tests; the same code passed on an Android tablet).

### Slice 827: Dino: a "Rate Dino" row in Settings ([slice](slices/827-dino-rate-dino-row.md))
- [phone] The row below the new-books alerts card, on a device.
- [session] Windows VM: the Store's review box is asked for, and the wait overlay's Cancel (the VM was held: under 8 GB of PC memory).
- [phone] Persian: the Play page itself after the "Open with" sheet.
- [phone] Screenshot of Settings with the row on a tablet.
- [session] Screenshot of Settings with the row on Windows.
- [phone] Bedtime colours: Settings has no dark handling and stayed in day colours with the phone in dark mode.

### Slice 821: Dino: the side menu's words are cut ([slice](slices/821-dino-side-menu-labels-cut.md))
- [cloud] The side menu on an iPad, the iPhone Duo and iOS in general was not run (needs an iOS build and a simulator run, `dinoreader-ios-sim.yml`).
- [phone] No language other than English was seen on screen in the side menu.
- [phone] The tour's Store rows after a 180-degree turn were not checked.
- [session] The system text size changed while the app is open was not tried (Windows VM).

### Slice 822: Dino: the page is empty for a moment when switching to picture only ([slice](slices/822-dino-empty-page-on-switch-to-picture-only.md))
- [session] The view switch on Windows (test VM) was built but not looked at.
- [cloud] The view switch on the iPhone was not run (needs an iOS build and a simulator run, `dinoreader-ios-sim.yml`).

### Slice 820: Dino: the free preview label breaks into two lines on a phone ([slice](slices/820-dino-free-preview-label-wraps-on-phone.md))
- [cloud] iPhone: the preview chip was not looked at on a device or simulator (the iOS head was not built here; needs an iOS build and a simulator run, `dinoreader-ios-sim.yml`).
- [phone] The preview chip in landscape and in the two-pane layouts was not looked at on a device.

### Slice 789: Dino: the book list lives in a database on the phone (part B) ([slice](slices/789-dino-book-database-on-the-phone.md))
- [session] The live server: the date tables exist after the deploy (the deploy applies `worker/schema/books.sql` only when the build variable `D1_SCHEMA_GATE=1` is set, `docs/DEPLOYING.md`). The answer and its size were read 2027-01-02 (200; 50,336 bytes uncompressed, above the 30 KB aim).
- [session] One real Workers D1 run of the date statements (`json_each` with `ON CONFLICT` in `worker/book-dates.ts`): tested on SQLite only. After the first hourly update the log line `book sync: ... file dates written` shows a number and `book_file_dates` holds rows for schemas 1 to 4.
- [phone] A paid book's download keeps the `X-Purchase-Proof` header across the 307 on each platform's HTTP stack (Android, iPhone, Windows): proven on the server side only. It is checked in part D, which is the first code to call the addresses.
- [session] `wrangler d1 execute --command "a; b"` with two statements (`tools/dino/authors/author-names.mjs`, `tools/dino/paperbacks/paperbacks.mjs`): each tool's SQL is now two statements in one call, tested on SQLite only.
- [session] The test group `dino-tests-2` has no pass on fb04f6db6 (600 s limit reached twice on the PC): read the result of GitHub's `suite` job of `dinoreader.yml` after the push.

### Slice 817: Dino: old apps' false "price missing" reports stay out of the alarms ([slice](slices/817-dino-old-apps-false-price-missing-rows-out-of-alarms.md))
- [session] A `store:prices_missing:none` row from 1.152.5 or newer is counted: not seen live, since none has been sent. It follows from the version match in item 2.

### Slice 816: Dino: the server-error alarm ignores Sonos's expected answers ([slice](slices/816-dino-server-alarm-leaves-out-expected-sonos-faults.md))
- [session] After the Worker deploy, a live `api_requests` row of a Sonos fault shows `fault`, and `test_alert` of the saved query counts no `Client.*` row and does count a row without `fault`. (The Worker was deployed 2027-01-02 from 0cbde956a; the saved query is item 3, not done yet.)

### Slice 813: Dino: an alarm when people get no sound, a fallback or a crash ([slice](slices/813-dino-alarms-on-app-failures.md))
- [session] After the next Worker deploy, the Ninjalog index `app_crashes` gets rows (the crash row was not live at the merge, which skipped the deploy). (Deployed 2027-01-02 from 0cbde956a; can be run now.)
- [phone] Whether the test alert's notification made a sound or a pop-up on the phone was not checked.

### Slice 810: Dino: sideways, the free preview's buttons never cover the first line ([slice](slices/810-dino-sideways-preview-bar-covers-words.md))
- [session] Windows: the look in a small sideways window was not checked.

### Slice 806: Dino: every app version you still allow keeps the newest books, sounds and previews it can read (parts A, B and D) ([slice](slices/806-dino-book-copies-per-reader-schema.md))
- [phone] The test-book break on the Android emulator, apps 1.150.18 and 1.152.5; needs a test book published to a store.
- [cloud] Part D, iPhone simulator: nothing of part D was run; needs an iPhone simulator run on CI.
- [phone] Part D: a tap on the words on the book page reaches the app's store page through the grown-ups' gate (on the S21 it opened Android's store chooser with the app unlocked).
- [phone] Part D: the dimmed Store cover over real cover art (on the phone it was seen only over the test store's blank covers).
- [phone] Part D: a kept preview opens offline after an update.
- [session] Part D, Windows VM: nothing downloads for a book that needs a newer app.
- [session] Part D: the Worker's `needsNewerApp` on `/api/books` is live only after a Worker deploy (PR #3071 was merged with `[skip ci]`).
- [session] Part B: that the Worker log has no `free_files fallback` line for a free download through `dinoreader.sirous.uk` (the download gave 200 on 2027-01-02 05:38 UTC; the log was not read then).
- [session] Part B, after the first publish run that withdraws a book: it is gone from `/api/stories?schema=latest`, and its cover and package give 404 (slice file, Not yet verified).
- [x] ~~[owner] **You:** say go for the live fill of older book editions | Reply "go for the live fill". It adds 33 edition files (today's state of each of the 33 books, 0 older editions) to the private book storage; nothing is overwritten. An agent then runs `node .github/scripts/fill-editions.mjs --content-repo <dino-content clone> --held-from-bucket --report <file> --apply` and reads the live `book_editions` table back. It does not close the gap of 45 book and language pairs that schema 1 cannot read. Code: https://github.com/elinsoft-ltd/ReadTheStupidText/pull/3031~~ Done: the owner, 2027-01-02: "806 ok"; filled the same day.

### Slice 805: Dino: the shelf holds only the books the family got, every other book lives in the Store ([slice](slices/805-dino-shelf-only-the-familys-books.md))
- [cloud] iPhone simulator: the shelf rule after a restart and offline.
- [cloud] iPhone simulator: why the test books sometimes show only on the parents' shelf as "Locked"; needs an iPhone simulator run on CI.
- [phone] Android: the parents' greyed view of a locked book was not looked at (the automated `paid-shelf-locked` check passed).
- [session] Windows VM: why the preview opened from the book page said it had no sound.
- [cloud] iPhone simulator: not run after the join with Slice 801 part B.
- [session] Windows VM and Android emulator: not run after the join with Slice 801 part B.

### Slice 801: Dino keeps a book closed until its sound in the reading language is on the phone ([slice](slices/801-dino-books-silent-wrong-audio-language.md))
- [owner] **You:** VoiceOver on a dark cover. On a [TestFlight](https://testflight.apple.com/v1/app/6825053435) build that holds Slice 801 (it is in dino-v1.152.10): turn on airplane mode, change to a book language whose sound is not on the iPhone, wait for the retry badge on a dark cover, [turn VoiceOver on](https://support.apple.com/guide/iphone/iph3e2e415f/ios) and swipe to that cover. Say whether you can reach and press "Try again"; a cover that is only downloading must not offer it. An agent records the answer in the slice.
- [phone] `read-long-lock` on Android was not run (it needs over 10 minutes).
- [session] iOS simulator: `reading-sound-retry-on-open` failed twice the same way (runs 53188772636 and 53195577978; opening the test link timed out just after the first launch; probably the simulator, not proven). It passed on Android.
- [session] iOS simulator: `reading-sound-getting` and `read-long-lock` failed in run 53143577285 for the script reason and were not rerun.
- [session] iOS simulator: no run was found for `silent-piece-beat-lock`, `read-while-locked`, `read-aloud-card-pause`, the `record-*` flows or the `playlists-*` flows.
- [session] `dino-animal-sound` on Windows: it failed on the VM, which has no sound device.
- [session] A closed cover on Windows.
- [session] The privacy sentence added in `site/dino/privacy.html` must also go into `src/pages/dino/privacy.astro` of `elinsoft-ltd/elinsoft-site` (the sentence is in the slice file).
- [session] Part C: a real `dino-store.yml` run with the new hidden-packs step.

### Slice 809: Dino: a sound word the voice gets wrong comes from a kept recording, never from the voice ([slice](slices/809-dino-kept-word-recordings.md))
- [owner] Nobody has listened to a clip built from a kept recording: the next Farsi render builds one and the owner hears it on the review page. A rejected recording is replaced under `tools/dino/premade-audio/words/fa/` (that file and nothing else); the next render rebuilds the affected lines under new names. Checked 2027-01-01: owner-only; nothing to do until a Farsi render puts a kept clip on a review page (none built yet).
- [owner] The run report also names «به» lines as "the owner has to hear this one" (19 lines in shipped books), because «به» has no recording. Checked 2027-01-01: owner-only (needs your ear); no listening page exists yet.

### Slice 800: Dino: rewording a shared spoken line uploads only the sound packs whose clips changed ([slice](slices/800-dino-reworded-line-reuploads-only-changed-packs.md))
- [session] At the next real raise of the reader number, read https://dinoreader.sirous.uk/api/stories: unchanged languages keep their version and list the new number; record the count of uploaded packs and the run time in the slice file.
- [session] The next `dino-store.yml` run with part B's code (its `--refresh-readers` step).

### Slice 776: Dino store: search in every story language, author pages, new rows and filters (part C) ([slice](slices/776-dino-store-search-authors-filters.md))
- [phone] Part C: On offer appears after a late price read without moving the covers in view, and each row keeps its sideways position.
- [session] Part C, iPhone: On offer fills only from the checked offers.
- [session] Part C: "Show N books" follows a late offer read while the filter sheet is open.
- [phone] Part C: the author list finds a writer by a name typed in another story language (the test store's writers have only test names; neither the flow nor the VM check types one).
- [session] Part C: `store_row_shown`, `store_row_opened`, `author_pick_shown`, `author_pick_left` and the new `filter_applied` values arrive live (the Worker change is live only after a merge without the skip marker starts Workers Builds).
- [session] Part C, Windows: whether the book page's own crossed-out price shows the same thin line the card price had (not checked).

### Slice 802: Dino: on an iPad the Japanese text card cuts its last line, with room left in the card ([slice](slices/802-dino-ipad-japanese-text-card-cuts-last-line.md))
- [session] Windows: The Three Little Pigs pages 6 and 16, Japanese, in a wide and a narrow window. Never seen, before or after the fix.
- [phone] Android tablet emulator, English: not checked for the cut.

### Slice 807: Dino: the grown-up lock asks a simpler sum, with an answer of 50 at most ([slice](slices/807-dino-lock-sums-up-to-50.md))
- [phone] The lock on a real Android phone.
- [phone] What TalkBack says aloud for the sum.
- [session] What Narrator says for the sum: the spoken text was read from the accessibility tree only.
- [session] The lock on iOS (simulator).
- [owner] **You:** What VoiceOver says aloud for the sum on a real iPhone. | On a [TestFlight](https://testflight.apple.com/v1/app/6825053435) build that holds Slice 807, [turn VoiceOver on](https://support.apple.com/guide/iphone/iph3e2e415f/ios), open the grown-ups' lock and listen: it should say "What is N plus N?" in the app's language, not the symbols. Send what you heard; an agent then writes it into the slice.

### Slice 776: Dino store: search in every story language, author pages, new rows and filters (part B) ([slice](slices/776-dino-store-search-authors-filters.md))
- [phone] Author page on the live store: a free book and a Plus book show their Free and Plus pills on the cards.
- [phone] Author page: Newest's order on a device (the two test books sort the same as A–Z; only tests cover the order).
- [phone] Author page: the open story-language list closes when the page is closed by a tab change or the grown-up lock.

### Slice 803: Dino: the grown-up lock asks an addition written in digits ([slice](slices/803-dino-lock-addition-in-digits.md))
- [phone] Android phone layout of the lock, and the `gate-solve` helper on it.
- [phone] What TalkBack actually says aloud for the sum.
- [owner] **You:** What VoiceOver says aloud for the sum on a real iPhone. | On a [TestFlight](https://testflight.apple.com/v1/app/6825053435) build that holds Slice 803, [turn VoiceOver on](https://support.apple.com/guide/iphone/iph3e2e415f/ios), open the grown-ups' lock and listen: it should say "What is N plus N?" in the app's language, not the symbols. Send what you heard; an agent then writes it into the slice.

### Slice 804: Dino: a free preview never loses its sound when a book gets new sound ([slice](slices/804-dino-preview-keeps-its-sound.md))
- [session] A3: a real send with `upload-store-story.ps1` was not done; only `-CheckOnly` was run on the PC (2027-01-01).
- [session] A1/A2: `dino-store.yml` run 53173501977 (holds part A) sent preview files before `meta.json` for the one book sent (fisherman-and-his-wife); the order for an already-live paid book with new sound is still unproven.
- [session] B1's bucket probe and B2's read-back step have not run in a `dino-store.yml` run yet; the first store run on a commit holding part B proves them (`check-hidden-packs.mjs --read-back` run by hand on 2027-01-01 passed).
- [session] Part C: the two counts appear in `dino_usage` from a production build, in the first Dino release that carries this; until the Worker with the two new reasons is deployed they are not stored.
- [phone] Part C: a really silent preview sends its row on a device; only unit tests cover that, the emulator run had sound.
- [session] Part C: the iOS head was not built on this PC.

### Slice 777: Dino Plus: "The growing library" page, with real savings and a day-5 reminder (part B) ([slice](slices/777-dino-plus-growing-library.md))
- [owner] **You:** the day-5 reminder and the Dino Plus page on a real iPhone. | Once a Dino release holds PR 2940, open Dino Plus in the [TestFlight](https://testflight.apple.com/v1/app/6825053435) build with notifications allowed and say if the "In 5 days" line or the reminder is wrong.
- [phone] A real Google Play trial on the test track, once the new Worker is live: the reminder is set after buying, and gone after cancelling in Play and opening the app again (needs a signed-in Play test account; the phone check uses the pretend store).
- [session] A Windows toast due while the PC is off: Microsoft's docs say one more than about 5 minutes late is dropped (not tried); the app then shows it once at its next start while the first payment is ahead.
- [owner] **You:** the "In 5 days" line for a real Windows Store account (`WindowsPurchases.cs:41` leaves `TrialAvailable` empty until the A1 reading below). | Only answer A1: say whether the Microsoft Store account on your PC ever had the Dino Plus trial in [Dino Reader](https://apps.microsoft.com/detail/9N9VHRLCZXN5). An agent then settles whether Windows can show the trial text, and reads the line once a release holds PR 2940.
- [phone] S21 `subscription-renew` (stopped twice by its time budget, no step failed).
- [phone] S21 `dino-plus-languages` (not run on part B's code).

### Slice 776: Dino store: search in every story language, author pages, new rows and filters (part A) ([slice](slices/776-dino-store-search-authors-filters.md))
- [x] ~~[owner] **You:** read the five Farsi author names once. | The names are live (read 2027-01-01): open https://dinoreader.sirous.uk/api/stories, read the `fa` name of each of the five writers under `authorNames` / `writerNames` (or read them in the chat report) and say which one is wrong; a session then changes it with the skill `author-names`.~~ Done: the owner, 2027-01-02: "776 they are right".
- [phone] Store search on the live store: a typed writer name shows an author row that opens that writer's books, and a Farsi word finds a Farsi title (no device run covered either).
- [session] iPhone simulator: the keyboard is gone after the search's header Back (`ios-store-search.yaml` does not assert it).

### Slice 788: Dino on Windows: a book moved in reorder mode never disappears ([slice](slices/788-dino-windows-reorder-books-disappear.md))
- [session] After the release, `analytics-query`: a Windows send with more than 11 rows.
- [session] After the release, `analytics-query`: `reorder_*` rows from Windows.
- [session] `reorder_cover_restored` being sent is covered by tests only.
- [session] No iOS build was run.
- [session] Touch or pen dragging on Windows was not tried.

### Slice 777: Dino Plus: "The growing library" page, with real savings and a day-5 reminder (part A) ([slice](slices/777-dino-plus-growing-library.md))
- [owner] **You:** the Dino Plus page on a real iPhone, with and without a trial. | Once a Dino release holds PR 2935, open Dino Plus in the [TestFlight](https://testflight.apple.com/v1/app/6825053435) build, once with an Apple account that can still have the trial and once with one that cannot, and say if anything is wrong.
- [owner] **You:** A1: a Windows store account that never had the trial and one that had it (until then Windows shows no trial text). | Say whether the Microsoft Store account on your PC ever had the Dino Plus trial (it owns neither plan and was offered 2 offers per plan, trial and no trial, on 2027-01-01). The other case needs an account that had the trial, started by you in [Dino Reader](https://apps.microsoft.com/detail/9N9VHRLCZXN5); an agent then reruns the read.
- [session] The page on real Windows, where plan prices carry no amount, so the badge, the per-month line and the comparison do not show there.

### Slice 795: Dino: the Russian and Ukrainian "the story of" lines ([slice](slices/795-dino-ru-uk-story-of-line.md))
- [session] The 203 new clips were matched by text, not heard.
- [x] ~~[session] The reader-4 sound packs are not published yet: after `dino-store.yml`, `schema-packs-gate` has to pass before the Dino release.~~ Done: read 2027-01-02, every book's `ru`, `uk`, `ro` and `fi` packs are live at reader 4.

### Slice 794: Dino: leftovers of night 2026-12-30-0443 ([slice](slices/794-dino-leftovers-of-night-1230.md))
- [session] iOS simulator: the `ios-fold-onboarding-tour` flow, and the test store covers on iOS (A7).
- [phone] The Farsi cover title and the Persian cover.
- [session] The start picture cursor on Windows.
- [session] Workflows `dinoreader-ios-sim.yml`, `dinoreader-windows.yml` and `store-submit.yml` were not run by hand after the change (never dispatch `store-submit` for this: it is a store write).
- [session] iOS simulator: the full-page end goes edge to edge with its status icons, and the page is restored on close.
- [session] iOS simulator: held sideways with the card beside the picture, the "Reading page N" pill sits over the picture.
- [session] iOS simulator: the failed-download toast wraps.
- [session] iOS simulator: the `ios-leave-book-stops-read` flow.
- [session] VM: kill the app in the middle of `dino-keyboard`; the failure must say the app died at once.
- [phone] A successful store-book download from the shelf against the live store.
- [phone] A lock that fires 4 to 8 s after the chip is seen is no longer caught by `.maestro/dino/helpers/locks-by-itself.yaml`: measure the gap.
- [phone] With a thumb resting on the picture, touch the card: does the card follow the second finger (`AndroidCardScroll.cs:140`)?
- [session] Windows and iOS device: at the very end of a long page with equal line boxes, does the fade cover the first visible line box (`PictureTextPages.cs:1029`)?
- [phone] Tall accents or Farsi marks under the fade: are they faintly covered (`PictureTextPages.cs:42`)?
- [phone] The 5 second wall-clock grace of `LockVisit.cs:57`.
- [phone] Samsung accessibility services other than the two ids `ScreenReader.cs:31` knows: needs a Samsung or Android device that has them.
- [session] On an open foldable, the gaps between the gate pad's columns (`GatePage.xaml.cs:209`): needs a foldable.
- [session] A dark cold launch on an iOS device: the theme value is light until a scene connects (`IosSystemTheme.cs:28`).
- [session] On an iOS device, the cached style after the last scene is gone (`IosSystemTheme.cs:28`).
- [session] VM: the start picture is visible, takes no focus and sits under the app's window (`StartPicture.cs:134`). The trace shows the picture shown before the first page; visibility, focus and z-order were not captured.
- [session] VM: a root page replaced before its first layout, and whether the picture then stays up to 60 s (`App.xaml.cs:113`).
- [phone] A long translation in the end page's icon row: does it wrap (`PreviewEndSheet.cs:353`)?
- [session] VM: revert the fix and run `dino-old-user-tour`; the hidden-Store step must be shown failing.

### Slice 789: Dino: the book list lives in a database on the phone (part E) ([slice](slices/789-dino-book-database-on-the-phone.md))
- [phone] Android emulator flows `dino-landscape-store` and `dino-store-story-language`, NOT RUN in two tries because another job held the PC lock: `pwsh -NoProfile -File tools/emulator/run-flows.ps1 -App dino -Install -Budget 10 -Flow dino-landscape-store,dino-store-story-language`
- [session] The released Windows app itself receiving the compressed list.

### Slice 789: Dino: the book list lives in a database on the phone (part A) ([slice](slices/789-dino-book-database-on-the-phone.md))
- [phone] The database on a real iPhone, in the TestFlight build of the first part that uses the database in the app (the probe is in no TestFlight build).

### Slice 793: Dino: new books only via Dino Plus (parts A, B and C) ([slice](slices/793-dino-new-books-are-dino-plus-only.md))
- [session] Part B (B1, B2): no test hook can make a paid book with no product id on a locked shelf (`fake-purchases` gives every paid book a product), so only unit tests cover them; to check it, add a Debug hook word that lists a sold test book with no product id, download it under an active fake subscription, end the subscription, then look at the shelf tile and banner and read the log for no `store:prices_missing`.
- [session] Part B (B4): the Debug log line shows `dino_plus_opened detail=book_page` but not the book; only unit and Worker tests cover the book.
- [session] Part B: after the release carrying this, read the live analytics once for `dino_plus_opened` and subscription `purchase` rows that name a book, production rows only.
- [x] ~~[session] Part A (A5): after the merge the `dino-store.yml` run succeeds, and https://dinoreader.sirous.uk/api/stories lists the five held books with no `productId` and the 23 older books with theirs unchanged.~~ Done 2027-01-02: run 53252015537 succeeded; the live list holds 33 books, 23 with `productId`, 10 without.
- [x] ~~[session] Part A: each of the five held books passes the audio gate on that run; only the A5 live read shows it.~~ Done 2027-01-02: all five are on the live list.
- [chrome] Part C: after the merge and the Workers Builds deploy, https://dino.elinsoft.co.uk/ and https://dino.elinsoft.co.uk/privacy show the "some books" wording.
- [chrome] Part C: once the five books are listed with no `productId`, https://dino.elinsoft.co.uk/books shows Dino Plus for them and a price for the books that keep their product.

### Slice 791: Dino: the old Mac TestFlight upload job is removed ([slice](slices/791-dino-remove-mac-testflight-job.md))
- [session] The next Dino release run uses the changed `release-dino.yml`, with the Mac job gone, and its `testflight-submit-dino` upload is green.

### Slice 790: Dino: unreleased iOS builds and unstamped test builds stay out of the production usage counts ([slice](slices/790-dino-test-installs-out-of-usage-counts.md))
- [session] After a Workers Builds run of `main` and the next Dino release: a build above the public version lands in `dino_usage_beta` and none of its rows in `dino_usage`. (Seen 2027-01-02: iPhone rows of 1.152.3 on 31 Dec and 1.152.5 on 1 Jan, US, one session each, are in production `dino_usage` while the App Store shows 1.150.6; not checked whether the Worker with Slice 790 was live then.)
- [phone] The `.dbg` rule reads the real package id on a phone (no device check was run; the pure rule is covered in `UsageEligibilityTests`).

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part E) ([slice](slices/775-dino-shelf-preview-book-page.md))
- [session] On an iPhone simulator: the paperback row, its words and right to left, and a tap opening the browser; no iOS build of this part was compiled on this PC.
- [session] Tapping the paperback row on Windows (the VM test package writes no usage line and has no network).
- [phone] E7: the four paperback links are live (2027-01-01); the paperback row on these real books, in a build with part E (`dino-v1.152.5`, test tracks), is not looked at on a device yet.

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part D) ([slice](slices/775-dino-shelf-preview-book-page.md))
- [phone] `store-preview`, `subscription-renew` and `dino-plus-page` on the S21.
- [phone] The book page's price on the S21 and the tablet emulator is whole (`$0.99`, not `$0.9`), read from a screenshot: the flows read the text only, and that was whole even when the picture was cut. Not an owner step.
- [phone] The book page's look on a 360 x 640 phone with the offer, long translations (de, ru, fa, ar) and large text.
- [phone] A real cover on "Thank you!" on Android (the flow's test store has none; Windows showed one).
- [phone] Tablet emulator: `store-preview`, `store-fold`, `store-server-errors`, `dino-plus-page`.
- [cloud] The iOS compile and, on the iPhone simulator, `ios-store-thank-you`, `ios-preview-language`, `ios-store-not-for-sale`, `ios-store-prices-retry`, `ios-store-ownership-silent`, `ios-store-payments-blocked`, `ios-store-purchase-finishing` (needs an iOS build and a simulator run, `dinoreader-ios-sim.yml`).
- [session] A real purchase with a test account ending on "Thank you!".
- [session] The Worker's side (`worker/events/dino.ts`, `lists.ts`) is not live until a merge to `main` without the CI skip marker deploys the Worker (the Workers Builds check on the merge read `skipped`); until then the server drops `book_offer_state` and `after_purchase_choice`.

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part B) ([slice](slices/775-dino-shelf-preview-book-page.md))
- [session] The route is live (2026-12-31, HTTP 200, `{"offers":[]}`); it has not yet answered a real offer.
- [session] On an iPhone build: the `price fields` trace line shows `storefront=GBR` and `normal=True` for a book with a running offer (needs a running offer; seen 2026-12-31 on the iPhone simulator, run 52917715340: `storefront=USA`).

### Slice 787: Dino: Google audio goes by batch only (half price), and no service listens to clips ([slice](slices/787-dino-audio-batch-only.md))
- [session] The first real `--variants` run gives one job and one file per candidate, and Google's spend page shows it at the batch price.

### Slice 786: Dino: the books live in database tables, the list answers at once, and the server's times reach Ninjalog (parts A, B, C, E, F and G) ([slice](slices/786-dino-books-in-database-tables.md))
- [session] The next single-book sale shows as a `store` row in the analytics.
- [session] A changed book that is published is in the tables at once.
- [session] A book changed without the publish call is in the tables after the next hourly run.
- [session] A1: how long the list's database reads take from the US, Asia and Australia, read from part C's `ms` and `colo` per request once part C is live; write the times into the slice file.
- [session] The header's value as the server receives it, from a store build (`release`) and a test install (`test`) on Android, iPhone and Windows: read by a tool from the `api_requests` rows once part C is live, no owner step.
- [phone] `dino-store-story-language` was cut by the time budget after the live store home, book page and preview had shown; it is a scripted flow, rerun with the next emulator batch.
- [session] With the merged Worker live: the after numbers of `GET /api/stories` with the same filters as the before ones, written beside them under B5.
- [session] With the merged Worker live: the Done-when check over 3 days of customer requests outside GB (none read the bucket for the list, median under 200 ms, 95 in 100 under 500 ms).
- [session] With the merged Worker live: a book published now is in the live list within 5 minutes, and `--verify` and `check-schema-packs.mjs` pass live.
- [session] After a Workers Builds run of `main` succeeds, one run of `dino-book-prices.yml` is green and D1 `dino-stats` `product_prices` holds a normal price of every paid book for Apple and Google in GB.
- [session] The deployed Worker behaves as the probe did: a hang-up on a slow request (a download over a weak connection) gives a `client_gone` row. Read `index=api_requests outcome=client_gone` once part C is live.
- [session] The first live rows reach Ninjalog (right index, fields, `timestamp` read as the event time): read `index=api_requests` and `index=book_sync` after the deploy and the next hourly run.
- [session] The day's row count against the Ninjalog plan limit once real numbers exist, and whether the cover sampling can go.

### Slice 784: Dino: one list of Farsi words the voice must be asked to say another way ([slice](slices/784-dino-farsi-say-words.md))
- [session] The five joined clips (gol-baghali-cat 35 and 43, little-red-hen 3 and 97, love-from-seagull-island 24), and the clip fox-and-crow 11 now reuses, were not heard by a model: Gemini has answered "exceeded its monthly spending cap" since 2026-12-30 21:14.
- [session] After the merge, the `dino-store.yml` run uploads the 15 books (run 52874787825 was still in progress when read on 2026-12-31).

### Slice 774: Dino: the lock asks once per visit, with a multiplication in words ([slice](slices/774-dino-lock-once-per-visit.md))
- [phone] A1 on the S21: the real buying sheet (which lifecycle events, open 3 minutes, password or bank screen), with a real store account and a test-track or released build; also confirms the 5 second `ResumeGrace`.
- [owner] **You:** wait for the first iPhone build newer than 1.152.0 (dino-v1.152.0 does not hold PR 2837), install it from [TestFlight](https://testflight.apple.com/v1/app/6825053435), unlock the shelf, press Buy on a paid book, enter your password if asked, leave Apple's sheet open 3 minutes, then cancel it and say whether the shelf is still unlocked. After that an agent writes the result into Slice 774 A1. (read 2026-12-30: no iPhone attached to this PC and no tool drives its screen)
- [session] After the first Microsoft Store release newer than 1.152.0 is installed on this PC (read 2026-12-30: installed Store app 1.150.16.0, and dino-v1.152.0 does not hold PR 2837), an agent unlocks the shelf, opens the buying sheet of a paid book, leaves it 3 minutes, cancels without buying and records whether the shelf is still unlocked: https://apps.microsoft.com/detail/9N9VHRLCZXN5 . A password or bank screen is the owner's to do if the sheet asks for one.
- [session] The lock flows on an iPhone build: the code compiles, nothing ran on iOS.
- [phone] Part B: the exact 3 minute wait in the Store with no touch (130 s was tested).
- [phone] Part B: the look of the hold card and the question on the Android layouts (only the Windows ones were looked at).
- [phone] Part B: a physical keyboard on the gate on an Android tablet and on an iPad (the iPad part needs an iPad or an iOS simulator run).
- [phone] Part B: what TalkBack, VoiceOver and Narrator actually say on the gate, and Samsung's Universal Switch on a real phone.
- [session] Part B: the gate at 225% text size on Windows.
- [phone] Part B: the number pad on a foldable.
- [session] Part B: VM checks not run: `dino-lock-chip-repeat`, `dino-record`, `dino-reorder`, `dino-old-user-tour`, `dino-store-cancel`, `dino-animal-sound`, `dino-desktop-polish`, `dino-store-shots`.
- [phone] Part B: Android flows not run: `dino-landscape-gate`, `dino-tablet-upright-cards-gate`.
- [owner] **You:** once a release holds PR 2881, open the lock in the app ([TestFlight](https://testflight.apple.com/v1/app/6825053435) or [Microsoft Store](https://apps.microsoft.com/detail/9N9VHRLCZXN5)), read the question once in Farsi and once in English, and say if a word is wrong.

### Slice 782: Dino: the spoken "story of" lines have wrong grammar in five languages ([slice](slices/782-dino-story-of-lines-grammar.md))
- [session] The 250 new story-of clips (de, fr, it, pt, pl) were made and matched by hash, not heard. Among them, in pt and pl, the `destination-seagull-island` title has its own colon, so both lines carry two colons ("Agora, a história: Destino: Ilha das Gaivotas."): worth one listen.
- [phone] `reading-sound-retry-on-open` and `reading-sound-failed-404` were not run with an app at reader 3.

### Slice 764: Dino on Windows: one window however often it is started, and a start that is not slow ([slice](slices/764-dino-windows-starts-twice-and-slowly.md))
- [session] On a quiet PC (PC lock), run `dino-start-time -Processors 2` back to back on a build of `main` from before this slice and on the merged one; if the warm median is over 0.3 s slower, find the step.
- [session] The start time with the VM's default core count.
- [session] The start picture takes no focus, has no taskbar button and stays under the app's window (no check looks at these).
- [session] `dino-force-end` passed on the first fixed package `de1bb1aaa35a`; it has not run on the final one.
- [session] `start_time` has not been seen in live data: no VM check reads it (see the slice's *Watch* line in Verification).
- [session] The Windows App SDK and Win32 calls were written from memory in the cloud session. The Windows build and the VM runs prove only what they exercised; which thread `Activated` comes on and whether `UnregisterKey` leaves no gap in every timing are not proven.

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page (part C) ([slice](slices/775-dino-shelf-preview-book-page.md))
- [phone] C1: start-up with a shelf of 5, 23 and 200 books, measured (the box stays open for C1e).
- [phone] C1e: the order of all 196 books on the child's shelf on the S21 was not read (`uiautomator dump` was killed; the pictures reached the last book). Not an owner step.
- [session] The start on an iPhone with C1c and C1d: the shelf fills with its covers after the first layout (seen on the S21 and the Windows VM).
- [session] The start on Windows with a large saved store list, and a picture of the covers after a restart (the VM is offline and had 4 test books).
- [session] A preview from the child's locked shelf on Windows.
- [session] The end page on an iPhone: its shape and safe areas.
- [phone] Button text wrap in long languages (the icon rows in Farsi and Arabic too) and large text, and the picture's height on a 360 x 640 phone.
- [phone] A Plus member's tap on the shelf that downloads and opens a book.

### Slice 778: Dino: the tour after setup has two stops and ends on the locked shelf ([slice](slices/778-dino-tour-two-stops.md))
- [phone] Foldable emulator: a picture of the two cards and the locked shelf (`dino-fold-onboarding-tour.yaml`), and the retired step 3 (only `onboarding-tour.yaml` sets it).
- [session] Windows VM: a saved step 3, 4 or 5 (no check does it; `dino-onboarding` does not).

### Slice 780: Dino: leftovers of night 2026-12-29-1927 ([slice](slices/780-dino-leftovers-of-night-2026-12-29.md))
- [session] iPhone: the warm-up of a replacement simulator (`ios-sim-replace.sh`, 240 s) and the hand-back to Sonos on iOS have only tests and GitHub's build; the warm-up needs a run in which the first simulator is replaced.
- [session] A1: a real Play refusal turning the release step red (only unit tests; no store call was made).
- [session] Windows Store book page: "Inside the book" shows three blank boxes in the VM picture taken soon after opening; the pictures are downloaded and no later picture of the page exists, so whether they fill is unknown. Evidence: `reviews/s780-device/vm-store4/store-04-book-page.png`.
- [session] Windows member sheet: its dimming leaves the left rail and the Store header bright, unlike the end pop-up; not compared with the mock. Evidence: `reviews/s780-device/vm-store4/store-08-member-sheet.png`.
- [phone] A Sonos-started window on Android (`App.xaml.cs`): a language change, first run or forced update acting on the live window, and an ending Sonos window not counting as a background; no run of them is recorded.

### Slice 775: Dino: new books on the child's shelf, the preview's end, the book page ([slice](slices/775-dino-shelf-preview-book-page.md))
- [phone] A1, Google Play: which fields a released product gives (price, normal price, amount, currency) and what a made-up product id gives. After the release, install the store build and read the `[Purchases] price fields` lines in logcat, tag `RTST`; a discounted price can be read only while a real offer runs. Not an owner step.
- [session] A1, Microsoft Store and App Store: the same reading. On Windows the lines are in `%LOCALAPPDATA%\Packages\AshkanSirous.DinoReader_ddmqm8e4jr962\LocalState\purchase-trace.log`; no iOS route reads the real App Store today. Not an owner step.
- [phone] A2: the first price is not slower than today; time it from the line timestamps of a store-installed build.

### Slice 773: Dino: people who already have the free books keep them, and new users get two others ([slice](slices/773-dino-kept-free-books.md))
- [cloud] Part A: needs an iOS simulator flow for the kept-book behaviour (switch to paid, restart, download again), which has not run on iOS (`dinoreader-ios-sim.yml`); only `ios-read-audio` ran on the simulator (run 52988867277, 2026-12-31, today's live list).
- [phone] Part A, A6: `text-card-cut-lines` was not run: `run-flows.ps1 -App dino -Flow text-card-cut-lines` on the phone emulator.
- [phone] Part A, A6: `reel-prep`, `reel-lion` and `reel-pigs-read` were not run; run them through `tools/emulator/record-reel.ps1`, `reel-prep` with `-PushFrom` a folder of the paid books' packages (`.github/scripts/fetch-shelf-packages.mjs <folder>`).
- [phone] Part A, A6: every A6 flow again after the free list changes (the owner's go, C3); `full-shelf` downloads kept books without the hook and may need the same record then.
- [session] Part A, Windows VM: the free-to-paid switch, restart, remove and download again, and update of a kept book have not run (only `dino-store` did).
- [phone] Part A: The Lion and the Mouse and X Marks the Treasure were not on a device (the test store does not have them; unit tests cover them).
- [phone] Part A: the Worker download with the `X-Kept-Free` header was not exercised on a device.
- [phone] Part A: the Buy button of a kept book on a new phone was not pressed by the new check.
- [cloud] Part C: the seven iPhone simulator store flows named in the slice file (`dinoreader-ios-sim.yml`), on today's list and then, after the free list change, on the new list with the part A build, where the shelf shows a book at the start (needs that change for the second pass).
- [phone] Part C: the four high-res flows on the new list, only after the list change.
- [session] Part C: C3's real writes (products `--apply`, content push, the two merges) were not run; the folder, dry runs and proof line were (2027-01-02).
- [phone] Part C: `store-home`, `store-preview`, `dino-plus-page` and `ios-preview-language` were not run (only a comment changed).
- [session] Part C, Windows VM: run `dino-store-shots`, `dino-animal-sound` and `dino-left-back` once after the list change, to see the Three Little Pigs package still opens.

### Slice 772: Dino on Android: leave unused resources out of the release build ([slice](slices/772-dino-android-resource-shrinking.md))
- [phone] The lock-screen player and a push message with a shrunk release build that has the real app id (the Firebase strings are in the kept list, no push was tried).
- [phone] The same screens of an unshrunk build of the same commit beside `reviews/s772-s21/` (the 10 minutes ran out).

### Slice 771: Dino on Sonos: every book plays with Dino Plus, and each starts and ends with its name ([slice](slices/771-dino-sonos-needs-dino-plus.md))
- [phone] D5: Connect without Plus offers Dino Plus and does not link, then the Plus trip against the real Sonos on the S21, and whether the waiting Sonos activity survives it (Connect with a running plan passed 2027-01-02). Not an owner step.
- [phone] D5: with the rule on, a paid and a free book play from name to ending with Dino Plus, and without Plus nothing plays, on the real Sonos (when the speaker is free). Not an owner step.
- [phone] D5: a home over the reconnect limit is asked to connect again and works after it. Not run on a device: the Sonos service points at the live Worker only and the live limit must not be shortened; `worker/sonos-link.test.mjs` covers it. Not an owner step.
- [phone] D5: the rebuilt listening tracks (name at the start, ending at the end) are not yet heard on a real Sonos (part E). Not an owner step.
- [phone] D5: part D's Sonos listing without the Free shelf and the access words, on a real Sonos. Seen right on 2026-12-30 16:52Z in the home rows and the visible Ages 1-5 rows; the other shelves were not opened. Not an owner step.
- [phone] Part G, G3: after the Worker holding PR #3038 is live (it is: deployed 2027-01-02 from 0cbde956a; the speaker must be free), one free and one paid book played to the end on the real Sonos (read the speaker's state first and stop if it is playing; volume 8; never the EQ, never "Replace queue") give one `book_listened` row each, platform `sonos`. Gingerbread is a kept free book and may not count as the free one, so pick another free book. An agent can run it, no owner step.
- [phone] D5: the new spoken message playing on the real Sonos (its words are accepted by the owner), with the rule on. Not an owner step.
- [owner] **You:** press "Reauthorize account" once on your iPhone | In the Sonos app on your iPhone, open Dino Reader's account and press "Reauthorize account" once. It can be done now with Dino 1.150.18 from TestFlight (https://testflight.apple.com/v1/app/6825053435); say whether Sonos ends on its account page or shows an error. (no signed-in device: it needs your iPhone and your real Sonos, and nothing on this PC drives a real iPhone's screen)
- [owner] **You:** Connect from your iPhone against your real Sonos | Install Dino 1.152.3 or newer from TestFlight (https://testflight.apple.com/v1/app/6825053435), open the Sonos app, add Dino Reader and press Connect on Dino's page, with Dino Plus running. After that an agent reads the link's record to confirm it holds the subscription proof. (no signed-in device: it needs your iPhone and your real Sonos, and nothing on this PC drives a real iPhone's screen)

### Slice 769: Dino: leftovers of night 2026-12-28-1931 and the open small review findings ([slice](slices/769-dino-feedback-loop-2026-12-28-leftovers.md))
- [session] A7: a Left while the story is still loading. The "just opened" case found the read already started at its first Left. `LeftStepBackTests` covers the class only with the flag that playing and loading share (`playing: true`); no test covers `ReadingPage.SkipAsync` setting it in the loading state.
- [phone] A3: the phone runner's restore on a real phone after the batch 3 change of `tools/phone/flows-lib.ps1`. The auto-rotate-off case (`accelerometer_rotation` 0 before the run) has never run on a phone: the phone network guard refused `settings put system accelerometer_rotation 0`; only the auto-rotate-on run passed there (the emulator passed both).
- [phone] B1: the Store with TalkBack and VoiceOver on real phones; the fix was proven by screen dumps on the emulator only.

### Slice 766: Dino on Sonos: a book plays on the owner's real Sonos ([slice](slices/766-dino-sonos-works-on-a-real-speaker.md))
- [x] ~~[phone] After the Worker is live and the S21 has a Dino release with 495137b55 (it had 1.149.13), add Dino in the Sonos app: it must show Dino as added, with screenshots and the `dino_usage` rows of the same minutes (`handback`, then `token_ok`).~~ Done 2026-12-30 00:05-00:07 UTC on the S21 with 1.150.16: Sonos showed "Setup complete - You're all set"; Worker rows `confirm_ok` then `token_ok` (details in the slice file, item 8).
- [session] The app's own `screen` `sonos_link:handback` row for a real add: none reached `dino_usage` from the S21's 2026-12-30 00:06 add (no Android app row at all between 00:00 and 00:12 UTC; the app sends rows in batches, so it may come later). Read `dino_usage` for a `handback` row from Android 1.150.16 or newer; if none shows within a day of real adds, the send path needs a slice. Not an owner step.
- [phone] A second Sonos add with Dino already open in the background (the emulator showed it works; not run on the real Sonos for time). Not an owner step.
- [x] ~~[owner] check the Dino service's sign-in setting at Sonos~~ Done. Read 2026-12-31 01:47-02:11 UTC in the owner's Chrome (owner: "sonos is signed in again"), no setting changed: Authentication Method OAuth, Redirect `https://dino.elinsoft.co.uk/dino/sonos-link.html`, SMAPI endpoint `https://dino.elinsoft.co.uk/sonos`, `authentication: OAUTH` in the Service Configuration request body. No switch named "Application Link authentication" and no version manager on the pages opened (General Information, Sonos Music API, Integration Capabilities, Search Capabilities, Service Deployment Settings, Service Configuration, Test Results).

### Slice 767: Dino: the grown-up hold takes 1 second instead of 2 ([slice](slices/767-dino-grown-up-hold-one-second.md))
- [session] The hold text in the iOS build's strings, and the gate on an iOS device: no iOS build was read or run (`GalleryTests` tests the 1 second length). Not an owner step. (live check 2026-12-29: release not live)

### Slice 746: Dino: small review findings held by Slice 704 parts A and C ([slice](slices/746-dino-small-review-findings-held-by-704-a-and-c.md))
- [session] The menu (bottom bar and side rail) on iOS with the merged code, not an owner step: run `dinoreader-ios-sim.yml` with `ios-corner-tabs.yaml`, `ios-landscape-gate.yaml` and `ios-onboarding-tour.yaml`. GitHub runs 52490102627, 52493226333 and 52502393068 did not complete. (live check 2026-12-29: release not live)

### Slice 729: Dino: build the iOS app with Xcode 27.3 ([slice](slices/729-dino-ios-xcode-27-3.md))
- [x] ~~[owner] **You:** Install .NET SDK 11.0.101 on this PC~~ Done (owner, 2026-12-30: "installed donet"). Checked 2026-12-30: `dotnet --list-sdks` shows 11.0.101 next to 11.0.100, and outside the repo `dotnet workload list` reports workload version 11.0.101.2 with android, ios, maccatalyst, maui-android, maui-ios and maui-windows. Moving `global.json`, `tools/cloud/ensure-dotnet.sh` and its test to 11.0.101 is Slice 729's own work (draft PR #2747). The original step: paste this into PowerShell and press Yes on the one Windows prompt: `Start-Process pwsh -Verb RunAs -ArgumentList '-NoExit','-Command','winget install -e --id Microsoft.DotNet.SDK.11 --version 11.0.101; if ($LASTEXITCODE -eq 0) { dotnet workload install android ios maccatalyst maui-android maui-ios maui-windows --version 11.0.101.2 }'` (it installs the [SDK](https://builds.dotnet.microsoft.com/dotnet/Sdk/11.0.101/dotnet-sdk-11.0.101-win-x64.exe) and then the workloads). Afterwards an agent checks `dotnet --list-sdks` and `dotnet workload list`, and `global.json`, `tools/cloud/ensure-dotnet.sh` and its test can move to 11.0.101.
- [session] Light and dark on the iOS simulator, including a dark cold launch (neither the `dinoreader-ios-sim` workflow nor its flow switches the appearance).

### Slice 762: Dino: the Microsoft Store's English name is still the old one ([slice](slices/762-dino-microsoft-store-english-name.md))
- [chrome] Partner Center's submission history (and submission 107) was not read: Chrome was not connected. (live check 2026-12-30: unreachable: partner.microsoft.com is not a domain in .claude/live-checks.local.json)

### Slice 755: Dino: leftovers from night 2026-12-26-0118 ([slice](slices/755-dino-night-1226-leftovers.md))
- [phone] Item 9: sideways page turns on the S21 were not checked (the network guard refuses rotating it). (live check 2026-12-29: release not live)
- [cloud] Item 9: page turns on iOS were timed by the log only; no recording was looked at for an empty or shifting frame (needs a recording from an iOS simulator run; reviews/s755c-medium.md #1). (live check 2026-12-29: release not live)

### Slice 765: Dino: three checks of the Windows VM list fail ([slice](slices/765-dino-vm-three-checks-fail.md))
- [session] An Invoke press on the hidden Back of the locked playlist page: `ReadingBack` has no Invoke pattern, so none was tried. (live check 2026-12-29: release not live)
- [session] The clean-up after a failed `dino-playlists`: the check passed in both VM runs, so that path did not run. (live check 2026-12-29: release not live)

### Slice 760: Dino: leftovers from night 2026-12-26-1223 ([slice](slices/760-dino-night-1226-1223-leftovers.md))
- [x] ~~[owner] **You:** listen for the pig in Dino Reader on this PC | Item 14: open Dino Reader from the Start menu, open The Three Little Pigs and let it read page 5; right after "Not by the hair of my chinny chin chin!" you should hear a pig. Say yes or no.~~ Owner, 2026-12-31: yes, the pig is heard.

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part S) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] iPhone Duo simulator or device: scroll the covers to the bottom, open Settings, come back: position kept, no stall (S2 item 2, decides whether the list height needs a fix). (live check 2026-12-29: release not live)
- [phone] Tablet reading page with a Farsi and a Hindi title: the side title is in Vazirmatn or Noto, and back in Fredoka after them (the English one is seen). (live check 2026-12-29: release not live)
- [session] iOS: a Split View window turned plain no longer keeps `FillsDisplay`. (live check 2026-12-29: release not live)

### Slice 759: Dino Sonos: answer `getUserInfo` ([slice](slices/759-dino-sonos-answers-get-user-info.md))
- [phone] **You:** Link Dino on Sonos again | in the Sonos app on your phone, remove Dino Reader, add it again, then play a book on your Sonos. Tagged `[phone]` because a session can run the same link on the S21's Sonos app. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part J) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] An unchanged music tick sends no `music_track`; a Sonos Connect press that does nothing sends no tap; after leaving the store's just-arrived group, later store taps carry no new-books origin; the Dino Plus preselected yearly-plan press; playlist reorder moved and not moved; the rate popup's Back, Esc and card-closing presses (not reached by the emulator runs). (live check 2026-12-29: release not live)
- [cloud] J2 on iOS: the iOS build was not run on this PC (no Mac), and the sideways language names were not looked at on any iPhone or iPhone simulator. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part P) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [cloud] `OnboardingListenPage.cs:444`: a text size change in place while the listen step is open is not checked on iOS or Windows (Android emulator, 1.0 to 1.3, 2026-12-28: not reproduced, no code change); needs an iOS simulator run. (live check 2026-12-29: release not live)
- [phone] The columns of a sideways start on iOS and on Android 9 and 10: not run; two columns may still show briefly before three. (live check 2026-12-29: release not live)
- [phone] Turning the phone from upright to sideways on a language step draws two very wide columns over the heading for about 0.1 to 0.3 s, then three (seen on the emulator, 2026-12-29; small, not fixed). (live check 2026-12-29: release not live)
- [phone] The notify page's first frame sideways on Android, and all four pages' first frame on iOS: not looked at. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part T) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] Android: Hindi and Korean text draws in the bundled Noto, not the system font (a picture cannot tell them apart); the Hindi lock hint, the `hi-language-onboarding-read` flow and the paired onboarding pages with their logo name were not reached. (live check 2026-12-29: release not live)
- [session] iOS and Windows: the same Hindi and Korean texts (lock hint, lock toast, paired onboarding pages, logo name) draw in the bundled Noto. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part Q) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] Surface Duo emulator: during the tour the Reorder layer's cells lie on the covers (unit-tested in Core only; no scripted flow opens Reorder during the Duo tour). (live check 2026-12-29: release not live)
- [session] Windows VM: a lock press at T5 with no layer up, and with a busy action running, leaves the tour at T5 and the shelf still locks (`LockEndsTour`; unit-tested in Core only, no flow does it). (live check 2026-12-29: release not live)
- [phone] The chip's "0:30" at a large system text size is not clipped (`FontAutoScalingEnabled = false`; no large-text check has run). (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part B) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] Real mutexes between processes for `Lock-Emulator`, `Save-CleanSnapshotUnderLease` and `Enter-QuietMachine`. (live check 2026-12-29: release not live)
- [session] A real `pc-lock.mjs` (only the fake script ran): the same-session `tools: ` hold, the ancestor test of `Request-PcLock` (`Get-CimInstance` on Windows), the pending state. (live check 2026-12-29: release not live)
- [phone] Which evidence `Test-ApplyFinished` accepted on the real palette page: the step passed on the S21, but the check does not log which one. (live check 2026-12-29: release not live)
- [phone] The time of each quick drawer round: it is not logged. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part O) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] A real rerun of one job after an outside cause (attempt 2 listing only that job) and a real Duo run with a failed upload: the step fails without a second flow try. (live check 2026-12-29: release not live)
- [session] A real run where shot 1 fails twice on an iPhone or iPad device: the rest of that device stops with the one error line. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part N) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] A real Mac run of `ios-sim-install-maestro.sh` with the first source failing: the `maestro.zip` checksum line matches the pattern, download and unzip fit the 150 s limit, then `maestro --version` prints once. (live check 2026-12-29: release not live)
- [session] `queue.mjs run` against real GitHub: a `run` killed during `git worktree add` (locked worktree removed), and a deleted run (the real 404 text of `gh run view`). (live check 2026-12-29: release not live)
- [session] A real second release run of one published version: the guard line "left out on purpose" is printed and the store, Play and TestFlight jobs are skipped. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part G) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] Untick then tick a language while an opened book's own-language download runs: one card for the whole shelf, with no gap. No scripted check exists. (live check 2026-12-29: release not live)
- [phone] A book opened while a long run is on: its pack comes after the pack in flight. No scripted check exists. (live check 2026-12-29: release not live)
- [phone] Whether any platform raises only `Resumed` on return (`CrashReporter.cs`) is not shown. (live check 2026-12-29: release not live)

### Slice 698: Dino: the shop shows book titles, texts and previews in the story language (part C) ([slice](slices/698-dino-shop-story-language.md))
- [session] Part C on the iOS simulator at 867 x 613. (live check 2026-12-29: release not live)
- [phone] Part C on a real hinge device. (live check 2026-12-29: release not live)
- [phone] Part C: what a screen reader says on the two-screen book page. (live check 2026-12-29: release not live)

### Slice 622: Dino: pre-made voice that does not match the book's text on old app versions, and text updates that stay "behind" ([slice](slices/622-dino-text-mismatch-old-versions-and-stuck-text-updates.md))
- [chrome] Item 2: a live `premade_audio` first row with `double9` set, from the first Dino release that contains PR #2678.
- [phone] Item 2: the on-phone fallback itself. S21 on 2026-12-27, debug build `1d4e76098f1e`: `pack-no-ask` causes 4, 2 and 5 pass, no crash or ANR, but the pack was installed before each read, so no fallback and no `fallback versions` line appeared. It needs a scripted state where the pack fetch still fails when the book is read, which does not exist. (live check 2026-12-29: release not live)
- [cloud] Item 2: iOS was not compiled locally. (live check 2026-12-29: release not live)

### Slice 739: Dino: book downloads are not held back by the store page, and carry on after a dropped connection (parts C and D) ([slice](slices/739-dino-faster-book-downloads-that-resume.md))
- [session] C2 on Windows: a live book with its audio side by side was not seen (it compiled, and one test-store download was done). (live check 2026-12-29: release not live)
- [session] C2 with a paid book: the server's real 403 right after a purchase was not exercised; no audio request should arrive before the book's own 200. (live check 2026-12-29: release not live)
- [session] C2 on iOS: an audio pack starting during a live book's download was not timed there (the three simulator flows use the pretend store). (live check 2026-12-29: release not live)
- [phone] Part D: the VoiceOver reading order on iPhone. (live check 2026-12-29: release not live)
- [phone] Part D: "starts again from 0%" was not seen on screen, on any platform. (live check 2026-12-29: release not live)
- [cloud] Part D: the part file after a Cancel on iOS. (live check 2026-12-29: release not live)
- [session] Part D on Windows: Cancel during the audio and during the purchase wait (their hooks are Debug only). (live check 2026-12-29: release not live)
- [session] Part D on Windows: the network-wait stage (a Release build logs no usage lines, so no trace proves it). (live check 2026-12-29: release not live)
- [phone] Part D on Android: the network wait was proven with the hook, not with a real connection turned off. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part M) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [cloud] iPhone simulator: the edited flows (`open-store-book`, `locks-by-itself`, `ios-notify-ask-unlock`, `lock-store`) have no green run yet. Run 52172669268 attempt 2 (feat/s750m@fb816d37b) failed all three flows run, none at a line this part changed the behaviour of; the same three were queued on `main` for comparison as #98 to #100 (`node tools/dino/ios-queue/queue.mjs status`). Closes when `lock-store` and `ios-notify-ask-unlock` pass; a failure that comes back on `main` needs its cause found in the flow. Since Slice 826 part C (PR #3057) at most one of our pages shows per unlock; these flows' steps did not change. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part I) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] Android and iOS, Store: buy a book and press Buy again while the first sheet is up; the first call ends as unanswered and its late answer still settles it. The emulator flows use the pretend store, so the real Play sheet and Apple's are unseen. (live check 2026-12-29: release not live)
- [session] Windows, Record screen: the title step once saved shows "Record again · R" in the caption and R records again. (live check 2026-12-29: release not live)
- [phone] Record screen, 320 wide (iPhone SE size), a saved title step: the row fits, or at least the buttons stay tappable (352 units wide today). (live check 2026-12-29: release not live)
- [phone] Record screen, Japanese or Chinese app language: the title and ending lines sit as loosely as the board. (live check 2026-12-29: release not live)
- [phone] Record screen, first take over a line with no clip, `record-state clips=fail-next-save`: the idle layout (Record, not Stop) shows behind the dialog, and Record again counts `left_unsaved`. (live check 2026-12-29: release not live)
- [phone] Record screen, a line with an old clip: record, stop, Use Dino's voice on another line within 4 seconds, Undo; the held take is saved and no `new-*` file stays in the cache. (live check 2026-12-29: release not live)
- [cloud] iOS: during Next with a failing save, the edge swipe stays off. (live check 2026-12-29: release not live)
- [cloud] iOS, Record screen on the title or ending step: leaving by the left-edge swipe counts one `record_line` `back`; none for Back or Done, none with a dialog or page over the screen. (live check 2026-12-29: release not live)
- [phone] Reading page, a book whose page 1 has a corrupt family recording and a title: pause while the title plays, let the recording fail, tap Play; the page is read and the title is not said a second time. (live check 2026-12-29: release not live)

### Slice 704: Dino: the small review findings left open since Slice 664 (part A) ([slice](slices/704-dino-small-review-findings.md))
- [phone] A1, a real iPhone (none was reachable): scroll with two fingers in Settings, lift one, keep the other moving; the lock chip stays at its full time, and `[Lock] touch watcher: no window yet` is not logged after background and back. (live check 2026-12-29: release not live)
- [phone] A1, real fingers: a second finger on an empty spot as a cover is pressed, then release; the time is what it was before the first finger (on the emulator the cover does not open with two fingers down). (live check 2026-12-29: release not live)
- [cloud] A6 on iOS: open a book and come back to the same tab; `[Layout] tab settled` is written again (`ios-layout-walk` passed for tab changes only). (live check 2026-12-29: release not live)
- [phone] A5: `reorder-drag.ps1` once more on the emulator. Its swipe limit was fixed in 5ac2dab6a and it passes on the S21 (Slice 775, part C results); the emulator has not been run since.

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part U) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [owner] ~~**You:** merge agent-progress-board PR #326 (this deploys the progress board) | open https://github.com/ashkansirous/agent-progress-board/pull/326, press "Ready for review", then "Merge pull request"~~ Done 2026-12-27: owner, "Progress board fix is on you."; the session merged it (28e92a5), Workers Builds deploy success.

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part H) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] Windows VM `dino-store`: the opened-book check in the All books rounds, the polling after a one-off UI Automation error and the grid message in a real failure; waits for the shop-books repair in part R, S1. (live check 2026-12-29: release not live)
- [session] Windows VM `dino-force-end`: the clean-up after a failed step. (live check 2026-12-29: release not live)
- [phone] S21 `memory-read` on a phone whose stored language is English. (live check 2026-12-29: release not live)
- [session] A Store install of a newer package, to see whether the next start sends a false `unclean_exit`. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part E) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] Android open book (tablet or unfolded): a sideways swipe on the right-page words turns exactly one page; a curved swipe that starts upward and ends sideways turns one page on the card; two fingers on the card or the picture turn none; a thumb resting elsewhere does not stop a one-finger card swipe. (live check 2026-12-29: release not live)
- [cloud] iOS card swipes: the log line `text-card swipe holds the scroll`, one page per swipe, a flick of the length that turns the picture (if the picture turns on a flick shorter than 100 pt, the card needs a shorter length), a vertical drag still scrolls, a thumb elsewhere does not stop the swipe, and the open book's words turn the page. Also the fade at the very end of a long page. (live check 2026-12-29: release not live)
- [session] Windows head: built, not run; the card swipe, the open book's words and the fade at the very end of a long page. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part F) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] `FrozenReader.IsHeldByAnotherProcess`: the Windows HResult values 32 and 33 (and macOS 35) were not exercised by a run on their own. (live check 2026-12-29: release not live)
- [session] `tools/dino/picture-lessons/run.ps1` was not run on the PC. (live check 2026-12-29: release not live)
- [session] Nobody has listened to the 4 new Korean clips (not an owner step: the owner reviews only Farsi and English). (live check 2026-12-29: release not live)

### Slice 596: Dino: onboarding with a bundled Three Little Pigs page, no waiting, and books that download in the background ([slice](slices/596-dino-onboarding-bundled-page-and-background-downloads.md))
- [phone] Android, throttled link: the S21 judged the link slow and the book then landed in standard. Still open: the first book switches to low quality after 3 seconds and is replaced by standard at the end, with only the thin bar showing. (live check 2026-12-29: release not live)
- [phone] Android shelf: the clock was seen at about 10% and 60%. Still open: a comparison with SD1 with real cover art under the dark layer; 0, 25, 50, 75 and 100%; the failed cover with its banner and the updating bar against SD2-SD4; one of them in Farsi (the clock does not mirror). (live check 2026-12-29: release not live)
- [phone] Android: a book open while the update is staged is swapped after it is closed; no flow covers it yet. (live check 2026-12-29: release not live)
- [phone] Android tablet emulator on Wi-Fi: the pop-up showed once. Still open: the comparison with SD5, the other button (OK), what each button does to later downloads, book 1 switching to low on the slow link, and the normal link plan (book 1 in standard, the rest in high). (live check 2026-12-29: release not live)
- [cloud] iPhone simulator: the failed cover, the updating bar, the swap, and a comparison of the shelf with the mocks SD1-SD4. (live check 2026-12-29: release not live)
- [cloud] iPad simulator: the normal and slow plans, the pop-up and each of its buttons. (live check 2026-12-29: release not live)
- [session] Windows VM (it has no network, so none of this has run): a normal link gets book 1 in standard and the rest in high; a throttled link shows the pop-up once, each button works, and the dark cover draws as a clock. (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part D) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [phone] A no after a yes whose leave fails offline, then an online start: no second leave, no new token, and no topic message arrives. (live check 2026-12-29: release not live)

### Slice 757: Dino: the paired (Duo) setup and tour match the boards ([slice](slices/757-dino-duo-setup-and-tour-match-the-boards.md))
- [session] iOS: item 1 while turning between paired and unpaired. (live check 2026-12-29: release not live)
- [session] Windows: not run on a device. (live check 2026-12-29: release not live)

### Slice 752: A device flow never runs on a build that is not the one under test ([slice](slices/752-device-runners-check-the-build-under-test.md))
- [phone] Emulator: the APK swap while a flow is running, repeated on the final code (5b6d8bc45; new text and exit code): `run-flows.ps1 -App dino -NoBuild -Flow app-name-close-dialog,close-question-no-crash`, then `adb install -r` another tree's APK about 5 s after the `LIMIT app-name-close-dialog` line (about 2 minutes after the start). (live check 2026-12-29: release not live)

### Slice 750: Dino: leftovers of the 2026-12-24-0033 night (part A) ([slice](slices/750-dino-feedback-loop-2026-12-24-leftovers.md))
- [session] A Mac run in which an iPhone Duo flow's simulator is lost and replaced (A7): the book packages found on the new one, the second try passing, and the time of the whole step (up to 240 minutes; the loop has no switch to lose a simulator). The normal path, with no simulator lost, has not run on a Mac since these changes either. (live check 2026-12-29: release not live)

### Slice 754: Dino: the shop always shows books, prices and Buy (part E) ([slice](slices/754-dino-shop-always-shows-books-prices-and-buy.md))
- [phone] `store_offer` as `not_sold` or `loading`, and `store_list` as `none`: never seen on a device (unit tests only). (live check 2026-12-29: release not live)

### Slice 754: Dino: the shop always shows books, prices and Buy (part D) ([slice](slices/754-dino-shop-always-shows-books-prices-and-buy.md))
- [session] iPhone: "Purchases are turned off on this device" has unit tests only, never seen on a device. (live check 2026-12-29: release not live)
- [session] Windows: no run of the part D or E states is recorded; the Release package build passed before the part D review. (live check 2026-12-29: release not live)

### Slice 756: Dino: usage counts say which campaign an install came from ([slice](slices/756-dino-install-campaign.md))
- [session] **(after release)** Part B: after a version holding PR #3039 (first `dino-v1.152.12`) is public on the App Store, read `install_source` rows from iPhones in Ninjalog (project `dino-book-reader`, index `dino_usage`): `apple-ads` or `organic` shows a token was read on a real iPhone, `unavailable` shows it was not. Real users' installs answer it; no owner step (owner, 2027-01-02: "756, why the fuck so you srop the work for me to just open the fucking app?! you have the fucking tests on github!"). TestFlight installs do not help: their counts go to `dino_usage_beta`, which is not in Ninjalog. (live check 2027-01-02: App Store public version 1.150.6; no iPhone `install_source` row in Ninjalog yet)
- [phone] **(after release)** The text from a real campaign link, which needs the public Play version: install once from `https://go.elinsoft.co.uk/play/test-install-en-2701` on a phone that has never had the app; Ninjalog shows that campaign on `install_source` and on a later `book_opened`. (live check 2026-12-31: Play production and the public page serve 1.150.18, which holds part A; not yet run)
- [session] **(after release)** What a Google ad and a Facebook ad send: it can only be read from a real ad, on the first day of the ad test in the private marketing repo (read `install_source` in Ninjalog). (live check 2026-12-31: Play production and the public page serve 1.150.18, which holds part A; not yet run)

### Slice 751: Dino: books by different authors grouped as one author in the shop ([slice](slices/751-dino-books-grouped-under-the-wrong-author.md))
- [phone] The other eight "Traditional" books' pages were not opened on a device (same rule, covered by the unit tests). (live check 2026-12-29: release not live)
- [cloud] iOS was not run (shared code, no iOS-specific change). (live check 2026-12-29: release not live)

### Slice 745: Dino: animal sounds play on Windows ([slice](slices/745-dino-animal-sounds-play-on-windows.md))
- [cloud] iOS: the package holds `animal-pig.m4a`; pull requests build no iOS package, so list the next iOS build's contents. (live check 2026-12-29: release not live)

### Slice 480: Dino: record the landscape trailer again, alone on the machine, and make every video recording run alone ([slice](slices/480-dino-rerecord-landscape-trailer-alone.md))
- [session] The new `Test-ForeignBusy` path in `tools/recording-lock.ps1` (reused-PID check by StartTime) has unit tests only (`tools/test-recording-lock.ps1`), no live recording run. (live check 2026-12-29: release not live)
- [session] Windows VM: Esc and Back leaving the reading and recording pages after item 2f (the second back arrow removed) have not been reported from a live run. (live check 2026-12-29: release not live)
- [session] C3 with the new Windows file (stage, dry run, apply), after the owner's Microsoft yes.
- [session] The accepted draft differences (C3's script half) have unit tests only, no dry run since; that the Chinese title is published as sent with the trailer is known only from the read-back after the apply (C3).
- [session] A second take of a feature clip in `dino-store-shots.ps1` has unit tests only: the VM run of 2026-12-30 (`-FeatureClips all`, exit 0, 0 repeated frames) needed one take per clip.

### Slice 701: Dino: onboarding redesign (part E) ([slice](slices/701-dino-onboarding-redesign.md))
- [session] Windows: the tour's ring was not compared with its logged rectangle (that line is written only in Debug builds, the VM package is Release); the rings sit on their buttons by eye. (live check 2026-12-29: release not live)
- [session] Windows: whether Enter opens the dimmed story-language picker during the tour's first step; its focus outline and tooltip were on screen. (live check 2026-12-29: release not live)
- [session] iOS: `ios-onboarding-tour` on an iPhone ran (run 52007285686): T1 to T5 and the lock tap passed, the simulator died in the unlock after it; `ios-onboarding-phone` on an iPad Pro 13 (queue #65, the `pad_*` setup boards) was still running 2026-12-26. (live check 2026-12-29: release not live)
- [session] A fresh install with the network off walks all five setup steps and the page reads aloud: no flow or VM check in the record cuts the network. (live check 2026-12-29: release not live)
- [session] The fold boards were looked at on contact sheets only, not one by one. (live check 2026-12-29: release not live)
- [session] No flow or VM check takes a language, so Farsi O2 and T5 are not seen on the wide layout. (live check 2026-12-29: release not live)
- [session] No flow asserts that the shelf tiles' fold padding is gone after the tour. (live check 2026-12-29: release not live)
- [session] Vendor docs: `DisplayCutout.SafeInsetRight` is confirmed as used. `Element.ChildAdded` is confirmed as used, but its timing against the handler and `CollectionView` items is not. (live check 2026-12-29: release not live)
- [session] The 213 px logo on the Windows and Duo setup may look soft (`dino_logo.png`, csproj). (live check 2026-12-29: release not live)

### Slice 754: Dino: the shop always shows books, prices and Buy (part C) ([slice](slices/754-dino-shop-always-shows-books-prices-and-buy.md))
- [session] Windows is built and unit-tested, not tried by hand; every device try used the pretend store. (live check 2026-12-29: release not live)

### Slice 704: Dino: the small review findings left open since Slice 664 (part C) ([slice](slices/704-dino-small-review-findings.md))
- [cloud] The iOS marker step failing on a forbidden line: tried on made-up logs only; a red run on a real forbidden line has not been seen. (live check 2026-12-29: release not live)
- [cloud] The helper's tap-at-once path on All books (`helpers/open-store-book.yaml`). (live check 2026-12-29: release not live)

### Slice 744: Dino: "Not now" on an iPhone sends nothing to Google ([slice](slices/744-dino-iphone-not-now-sends-nothing-to-google.md))
- [session] That "Not now" makes no request to firebaseinstallations.googleapis.com on the wire: needs a signed build or a real iPhone. (live check 2026-12-29: release not live)
- [session] On an iPhone or a simulator build with Firebase, a no after a yes and the one-time delete of an older version's registration: no run is recorded; the test of the iOS file only reads its source. (live check 2026-12-29: release not live)

### Slice 735: Dino: a recording survives a failed save ([slice](slices/735-dino-recorded-take-survives-a-failed-save.md))
- [phone] iPhone: a failed save keeps the take with Try again, and leaving asks first. The simulator run was not repeated: the repo's iOS flows say the simulator has no microphone (not tried in this slice). `record-save-fails.yaml` is Android only since Slice 825 part C, so no flow covers this on iPhone. (live check 2026-12-29: release not live)
- [phone] iPhone edge swipe: with a new take waiting (saved or not), the swipe from the left edge does nothing, so the take is kept. (live check 2026-12-29: release not live)
- [session] The Windows head: Esc on the leaving dialog was not run. (live check 2026-12-29: release not live)
- [session] The Leave without saving and Not now paths are covered by unit tests only, not by a flow. (live check 2026-12-29: release not live)

### Slice 741: Dino: on an iPhone a right swipe on the picture leaves the book ([slice](slices/741-dino-ios-right-swipe-on-the-picture-leaves-the-book.md))
- [owner] A real iPhone: a right swipe turns back, and the left edge swipe still leaves.
- [owner] The open book on a real fold-out iPhone: a right swipe turns back a page and stays in the book; the simulator only forces the layout.

### Slice 701: Dino: onboarding redesign (part D) ([slice](slices/701-dino-onboarding-redesign.md))
- [session] iPad: the tour's look against the `pad_T*` boards (iOS simulator with an iPad device). (live check 2026-12-29: release not live)
- [session] The ring within 2 px of its button on an iPhone 8 size screen. (live check 2026-12-29: release not live)
- [phone] A Farsi run of O2 and T5. (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [phone] TalkBack on the tour (S21) and VoiceOver (a real iPhone). (live check 2026-12-29: release not live)
- [phone] The other Android flows this branch edited were not run. (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [session] Not checked against vendor docs (context7 quota used up): `UIView.ConvertPointToCoordinateSpace` and `UIScreen.CoordinateSpace`, `UIElement.TransformToVisual`, `PathF.AppendRoundedRectangle` with an EvenOdd fill, `AbsoluteLayout.SetLayoutBounds` and `SafeAreaEdges`. (live check 2026-12-29: release not live)

### Slice 698: Dino: the shop shows book titles, texts and previews in the story language (part B) ([slice](slices/698-dino-shop-story-language.md))
- [phone] Part B: the flag button on the preview with three story languages. (live check 2026-12-29: release not live)
- [phone] Part B: the loading overlay with Cancel while the other language's sound downloads. (live check 2026-12-29: release not live)
- [phone] A Farsi pick made in the shop, followed by the shelf and kept across a restart: on the emulator and the S21 those two steps ran with the pick at English. (live check 2026-12-29: release not live)
- [session] Part B design gap, now only on the phone-size book page: its "Languages" heading is as before, not changed to board 5, and it also lacks "About this book" (board 5). (live check 2026-12-29: release not live)

*In-progress and not-yet-indexed slices (Slice 636 item 53h): the open lines of Slices 604, 601, 606, 561 and 592 below, copied from each slice's own Not yet verified block so live checks see them. Slice 611 holds none (all 15 covers done and live).*

### Slice 738: Dino: on the open iPhone Duo the side menu and bottom bar reach the screen edge ([slice](slices/738-dino-inner-duo-side-menu-reaches-the-edge.md))
- [session] The 42 captioned inner shots are not added to the marketing repo and nothing is uploaded to a store. (live check 2026-12-29: release not live)
- [session] Item 3 is not fully shown: the hook "fold-state fold8-inner" answered ok but the insets log said device=None in the first run. (live check 2026-12-29: release not live)
- [phone] A fold-out phone with a left cutout in landscape: see small finding (a); the cut side-menu labels were Slice 821 (built): see that the side menu's words are whole in both landscape turns.
- [cloud] The inner iPhone Duo was photographed in one landscape rotation only; the other is unchecked, and small finding (a), the cut side-menu labels, may show there too. (live check 2026-12-29: release not live)

### Slice 740: Dino: the caption card on the sideways reading page shows half a line ([slice](slices/740-dino-sideways-caption-card-cuts-a-line.md))
- [cloud] iPhone simulator: the sideways card ends on a whole line at first draw, and after a drag or fling (a scripted drag there is untried). (live check 2026-12-29: release not live)
- [phone] The stacked card (800x1280 dp) after the fix: it has not been looked at. (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [session] Windows: it gives no line positions, so these cards are sized from the estimated line height only and stay where the hand leaves them; look at the sideways, stacked and split-preview cards there. (live check 2026-12-29: release not live)

### Slice 723: Dino: the test sound packs carry the app's reader version ([slice](slices/723-dino-test-sound-packs-carry-the-reader-version.md))
- [phone] The other flows that use `install-audio-pack` were not run (`premade-audio-three-clips` and `shelf-titles-follow-story-language` passed on the S21 2026-12-29). (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [cloud] `update-blocked-by-sound-reader` had no iOS run. Failed on 2026-12-26, follow-up in Slice 723. (live check 2026-12-29: release not live)

### Slice 739: Dino: book downloads are not held back by the store page (parts A and B) ([slice](slices/739-dino-faster-book-downloads-that-resume.md))
- [phone] The store card's ring on the Store home during a download (part A): not seen on a device, the download is too short to catch. (live check 2026-12-29: release not live)
- [session] Part A in the desktop VM (5d752d7c2): launch and onboarding passed, onboarding got its 2 books through the changed download path, no errors in the event log. The `dino-store` check stopped there before any store download; it has passed to its end since (652098c87, Slice 776). Left: the download ring on the book page and Buy, looked at in that run's pictures. Evidence of the first run: `reviews/s739a-dino-store`.
- [phone] Part B: an audio pack cut half-way and then continued was not reached in the 10-minute cap; unit tests only. (live check 2026-12-29: release not live)
- [phone] Part B: force-stop the app half-way through a download, then see it continue. (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [session] Part B: Cancel during a network wait was not run, because no button showed it then. The owner answered 2026-12-25 that book downloads should have one (part D), which checks it. (live check 2026-12-29: release not live)
- [session] Part B with a paid book: no debug hook gives a paid entitlement over real HTTP. (live check 2026-12-29: release not live)
- [phone] Part B: the flow `high-res-limited-then-wifi` was not run. (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [phone] Part B: `BackOnline` (`Connectivity.ConnectivityChanged` subscribed from a thread-pool thread) was not checked on its own, on Android, iOS or Windows. (live check 2026-12-29: release not live)
- [cloud] Part B: the cut-and-resume was not run on the iPhone simulator (no hook cuts its network). The flows `ios-store-server-errors` (#11, run 51836916099, 321 s) and `ios-store-payment-required` (#12, run 51843587105, 646 s) on 584d1af7f both PASSED 2026-12-25 (read in `ios-queue.json`). (live check 2026-12-29: release not live)
- [session] Part B was not run in the desktop VM. (live check 2026-12-29: release not live)
- [cloud] Part A on iPad: not run (the iPhone simulator passed, run 51823557888). (live check 2026-12-29: release not live)
- [session] Part A on iPad: not run (the iPhone simulator passed, run 51823557888). (live check 2026-12-29: release not live)

### Slice 731: Dino: a sideways swipe on the caption card does not turn the page ([slice](slices/731-dino-swipe-on-caption-card-turns-page.md))
- [owner] iPhone (physical): a level swipe and a slanted swipe on the caption card each turn one page (one turn per swipe), an up or down drag scrolls a card that has more text, a sentence tap reads; try 60-90 pt drags on the picture and on the card (the simulator run of 2026-12-25 covered the swipes, not the tap, a scrolling card or the drag length).
- [session] iOS simulator: the `[Reading] text-card swipe` log lines, `text-card swipe holds the scroll` among them, were not obtained in run 51804350929. (live check 2026-12-29: release not live)
- [session] Windows head: a sideways drag on the caption card. (live check 2026-12-29: release not live)
- [phone] The stacked card (a tablet held upright): a sideways swipe on it turns the page. (live check 2026-12-26: unreachable: no debug build was ready before the stop time) (live check 2026-12-29: release not live)
- [phone] A real second finger on the card turns nothing. (live check 2026-12-29: release not live)

### Slice 709: Dino: "Yes, tell me" never waits for the push service; the topic is joined behind the scenes ([slice](slices/709-dino-notify-yes-does-not-wait.md))
- [session] On iOS, Yes with the real pop-up allowed and denied, and the Settings switch. (live check 2026-12-29: release not live)
- [session] That the Settings switch reads off after Not now: the flow only checks that it is visible (screenshot `shot-notify-switch-off`). (live check 2026-12-29: release not live)

### Slice 698: Dino: the shop shows book titles, texts and previews in the story language (part A and follow-up 698a2) ([slice](slices/698-dino-shop-story-language.md))
- [session] Windows head of the right-to-left alignment (a one-line description beside the cover may sit at the left of its column): not looked at. (live check 2026-12-29: release not live)
- [phone] The language value `store_story_language` carries on a device: the Debug line does not print it. (live check 2026-12-29: release not live)
- [session] The author line (698a2) on an iPhone: seen on the Android emulator only. (live check 2026-12-29: release not live)

### Slice 704: Dino: the small review findings left open since Slice 664 (parts B, E) ([slice](slices/704-dino-small-review-findings.md))
- [session] The label fit on iOS. (live check 2026-12-29: release not live)
- [session] The label fit on the side rail. (live check 2026-12-29: release not live)
- [session] The label fit in other languages. (live check 2026-12-29: release not live)
- [session] The label fit at a large font scale. (live check 2026-12-29: release not live)
- [session] The locked "Kilitli" label at 411 dp after the fix. (live check 2026-12-29: release not live)
- [session] The offline subscription banner date on a device after a language change. (live check 2026-12-29: release not live)

### Slice 701: Dino: onboarding redesign (parts A, B, C) ([slice](slices/701-dino-onboarding-redesign.md))
- [session] The notifications page on a 375x667 phone in the longest language. (live check 2026-12-29: release not live)
- [phone] The notifications page with large text. (live check 2026-12-29: release not live)
- [session] The notifications page's column on an iPad. (live check 2026-12-29: release not live)
- [phone] The notifications page in a right-to-left language. (live check 2026-12-29: release not live)
- [phone] How the notifications page's blocked state looks: the flow checks it, no picture was taken. (live check 2026-12-29: release not live)
- [phone] A real weekly alert arriving with the new text (the first Saturday send after the merge). (live check 2026-12-26: unreachable: no Dino notification on the S21 at 09:25 UTC) (live check 2026-12-29: release not live)
- [phone] The bar shows 5 segments on a push-capable build (a store-track install on the S21); test and debug installs have no push. (live check 2026-12-26: unreachable: needs a first run of the store install, which means clearing its data) (live check 2026-12-29: release not live)
- [session] iPad and Fold look of the two language pages: `dinoreader-ios-sim` with an iPad device, and a fold-shaped emulator. (live check 2026-12-29: release not live)
- [phone] The iOS 26 swipe on the setup's Record page on a real iPhone; an iOS 26 simulator could try the gesture first. (live check 2026-12-29: release not live)
- [phone] TalkBack speech on the setup pages (S21) and VoiceOver speech (a real iPhone). (live check 2026-12-29: release not live)
- [phone] Language names at 360 dp width (S21). (live check 2026-12-29: release not live)
- [phone] Tiles dimmed once 2 more languages are picked (S21 or emulator screenshot). (live check 2026-12-29: release not live)
- [session] Windows: a story language stays picked after Space (the VM check only presses it), read from the tile's state by a Windows VM check. (live check 2026-12-29: release not live)
- [session] Part B, iOS: the look of the listen page and its language flags. Run 51795126523 took no screenshot of it: the flow's two listen shots run only when `OnboardingLanguage-zh` is visible, and that block was skipped; why is not checked. (live check 2026-12-29: release not live)
- [session] Part B, iOS and Windows: the sentence marker's timing against the voice, by eye. (live check 2026-12-29: release not live)
- [phone] Part B: the listen page in Farsi or Arabic and in Chinese, Japanese or Korean (S21 or emulator screenshots). (live check 2026-12-29: release not live)
- [phone] Part B: rotation and a text size change in place on the listen page. (live check 2026-12-29: release not live)
- [session] Part B, Windows: a real recording on the voice step and the Record screen (the VM has no microphone). (live check 2026-12-29: release not live)
- [session] Part B, Windows: the listen page's read is not heard (the VM has no sound). (live check 2026-12-29: release not live)

### Slice 719: Dino: the small review findings left open since Slice 704 ([slice](slices/719-dino-small-review-findings-since-704.md))
- [session] iOS: the `build` job passed on 422c57054 (run 51724506256, 2026-12-25); it was still not run on a device. (live check 2026-12-29: release not live)
- [session] The Linux/macOS time-out kill path of `.github/scripts/test-map.mjs` (`killTree`, line 583) has not been run anywhere. (live check 2026-12-26: unreachable: this PC has no Linux or macOS, only the docker-desktop WSL distro) (live check 2026-12-29: release not live)
- [phone] Cancel on the first-books page was not tapped. (live check 2026-12-29: release not live)
- [phone] The shelf redraw after `full-shelf ok already` was not seen on a device (it needs the paid books' packages, fetched by `tools/emulator/store-screenshots.ps1`). (live check 2026-12-29: release not live)

### Slice 724: Dino: count the screens and presses that send nothing today ([slice](slices/724-dino-count-uncounted-screens-and-presses.md))
- [phone] Part A: on-screen Back and Android Back again after the later `BackgroundWork` change (the check ran before it), the "+N" tap, `book_page_opened` detail `new_books` after a cover press (the flow opens no book page), and all of it on iOS. (live check 2026-12-29: release not live)
- [phone] Part B: the `[Usage] tap rate_popup:<choice>` lines for Rate, Don't ask again, Android Back and a tap outside (the flow presses only Not now), and all of it on iOS. (live check 2026-12-25: unreachable: `never` and `not_now` logged on the S21, Rate and tap outside not reached in time, iOS not run) (live check 2026-12-29: release not live)
- [phone] Part C: the `[Usage] tap corner_store:` lines for `plus_yearly`, `terms`, `privacy`, `manage_subscription` and `filter_clear` (no flow pressed them), and all of it on iOS. (live check 2026-12-25: unreachable: not reached in the phone run's time cap) (live check 2026-12-29: release not live)
- [session] Part D: Android emulator `[Usage]` lines not reached: `music_choice`, `music_track`, `music_repeat_track`, `music_playlist`, `music_own`, `playlist_lock_screen`, `new_books_notification`, `tap corner_playlists:reorder`. (live check 2026-12-29: release not live)
- [session] Part D: iOS `[Usage]` lines: `screen sonos_link`, `tap sonos_link:connect`, each `setting_changed` and `tap corner_playlists:reorder`. (live check 2026-12-29: release not live)
- [session] Part D: the live Worker accepting the new values after merge. (live check 2026-12-25: unreachable: proving it means posting a test count into production analytics) (live check 2026-12-29: release not live)
- [session] Part E: the three tiles are not yet saved to live Ninjalog (the PC runs `--upload` after the merge). (live check 2026-12-25: unreachable: auto mode blocked Ninjalog access with the repo token, so no upload was tried) (live check 2026-12-29: release not live)

### Slice 712: Dino: count the new-books pop-up and notification taps ([slice](slices/712-dino-count-new-books-popup-and-notification-taps.md))
- [phone] The two flows `new-books-banner` and `new-books-push-tap` on iOS: no iOS device or harness on the PC. (live check 2026-12-29: release not live)
- [phone] A real notification tap, on Android and iOS, including a tap that starts the app before the counter exists (the debug hook calls `Receive` after the app started). (live check 2026-12-29: release not live)
- [session] After release, `index=dino_usage name=new_books_shown` has rows with `count` 1 or more, and after the next Saturday notification `name=new_books_notification_opened` has rows (also a plan Watch line). (live check 2026-12-29: release not live)

### Slice 486: Dino: families record the title and the ending line too ([slice](slices/486-dino-family-records-title-and-ending.md))
- [owner] **For the owner (TestFlight):** iPhone: record a book's title and ending and play it (both in your voice), skip them on another book (the narrator says them), and check the ending step's buttons (Skip + Record, then Record again + Finish, only Stop while recording).
- [owner] **For the owner (Farsi read and listen):** a native read of the new fa strings.
- [session] The Windows head, run on a device. (live check 2026-12-29: release not live)
- [phone] Skipping both lines so the narrator says them (covered by unit tests only). (live check 2026-12-29: release not live)
- [phone] Play on a pending new take of the title or ending (added after the last device run, unit tests only). (live check 2026-12-29: release not live)
- [phone] The other edited `record-*.yaml` flows: only `record-only-the-words.yaml` of them was run on a device. (live check 2026-12-29: release not live)

### Slice 672: Dino: main-thread stalls on the Store page and after a background return ([slice](slices/672-dino-name-store-page-and-background-return-stalls.md))
- [phone] The member sheet (`MemberSheetView`) was not opened after the change. (live check 2026-12-29: release not live)
- [phone] No `StorePage.AttachPage` time was measured (no stall of 250 ms or more named it in the flows run). (live check 2026-12-29: release not live)

### Slice 730: Dino: a string that reads `undefined`, and six languages with no new-books notification ([slice](slices/730-dino-undefined-string-and-missing-push-languages.md))
- [cloud] The dry run of `dino-new-books-push` (`dry_run`) listing a topic for every app language of a due zone: not run; only the Saturday/Sunday windows have a due zone. (live check 2026-12-29: release not live)

### Slice 718: Dino: release order and leftovers from night 2026-12-21-2247 ([slice](slices/718-dino-night-2247-leftovers.md))
- [session] Item 5: the lock was tested with unit tests only, not with a real parallel all-books rebuild on the PC. (live check 2026-12-29: release not live)

### Slice 716: Dino: the new logo on Sonos, and Sonos opens the link page by itself ([slice](slices/716-dino-sonos-new-logo-and-link-page.md))
- [phone] After the Send: the Sonos app on the S21 shows the new logo and the new description. Not looked at on 2026-12-26. Failed on 2026-12-26, follow-up in Slice 716. (live check 2026-12-29: release not live)

### Slice 714: Dino: store screenshot layout defects ([slice](slices/714-dino-store-screenshot-layout-defects.md))
- [phone] Opening and closing a foldable with Reorder or the menu tip open. (live check 2026-12-29: release not live)
- [phone] The new layout on a real iPhone Duo or a closed Android foldable. (live check 2026-12-29: release not live)
- [session] The inner Duo shelf. (live check 2026-12-29: release not live)
- [session] On the closed Duo, the Playlists, Store and Settings tabs, Reorder, the shelf banners and the lock hint were not looked at. (live check 2026-12-29: release not live)
- [session] A Split View half of the inner Duo has not been seen on a simulator. (live check 2026-12-29: release not live)

### Slice 662: A book's store products are made when its Farsi text is approved ([slice](slices/662-book-store-products-at-text-approval.md))
- [session] First live run of `dino-book-store-products.yml`: whether the `AZURE_AD_*` secrets reach Partner Center and the job concludes `success` for destination-seagull-island (written 2026-12-16, not re-read). (live check 2026-12-26: unreachable: `gh run list` shows no run of the workflow, and a check does not start one) (live check 2026-12-29: release not live)
- [session] Apple IAP review approval for Destination Seagull Island, Love from Seagull Island and Happy Birthday Seagull (written 2026-12-16, not re-read). (live check 2026-12-29: release not live)

### Slice 664: Dino: seven new languages, parts G (Hindi) and H (22 everywhere) ([slice](slices/664-dino-seven-new-languages.md))
- [phone] Part G: rerun `.maestro/dino/hi-read-book.yaml` after dino-store publishes the Hindi packs. (live check 2026-12-29: release not live)
- [session] Part G: Hindi on the iOS simulator and the Windows head with the bundled font; the Hindi app name on iOS. (live check 2026-12-29: release not live)
- [session] Part H: look at the new "For parents" row on elinsoft.co.uk/dino in a browser, with the live read after elinsoft-site PR 17 merges. (live check 2026-12-26: unreachable: elinsoft-site PR 17 is still open) (live check 2026-12-29: release not live)

### Slice 732: Dino: the stores get 22 languages ([slice](slices/732-dino-stores-22-languages.md))
- [session] **Watch:** when 1.152.13 is public on the App Store (submitted 2027-01-02, `WAITING_FOR_REVIEW`, release after approval on), read the public page (22 languages, the age text, the pictures) and tick Slices 504 and 732.
- [owner] **You:** reserve the seven titles as names in Partner Center | Open https://partner.microsoft.com/en-us/dashboard/products/9N9VHRLCZXN5/names (menu: Product management > Manage app names). For each title, paste it in "Name", press "Check availability", then "Reserve product name". Or say "reserve the seven names" and an agent does it in your Chrome. Read 2026-12-31 05:25Z: none of the seven is reserved for this app yet. A reserved name is lost if the app is not submitted with it within three months. Titles: `Dino: Libri e Storie Bambini`; `Dino: Bajki dla dzieci`; `Dino: казки та книги дітям`; `Dino: 읽어 주는 동화책`; `Dino: Çocuk Masalları`; `Dino: Povești pentru copii`; `Dino: बच्चों की कहानियाँ`.

### Slice 706: Dino: the caption card on the upright reading page cuts the next line in half ([slice](slices/706-dino-reading-page-caption-card-cuts-next-line.md))
- [cloud] iOS on a device or simulator (compiled only). (live check 2026-12-29: release not live)
- [phone] Dragging by hand to the very end of a page. (live check 2026-12-29: release not live)
- [phone] A touch during the settling scroll on a device (unit tested only). (live check 2026-12-29: release not live)
- [phone] A released build. (live check 2026-12-29: release not live)

### Slice 721: Dino: purchases that never finish (every purchase says how it ended, and why) ([slice](slices/721-dino-purchases-that-never-finish.md))
- [phone] A1, two of six cases not reached: a book purchase sent to the background, and a book purchase with the declining test card. Google's one-time "Review and agree" terms screen comes before the payment sheet, and the owner does not have the phone (2026-12-26). No agent presses Agree for the owner. (live check 2026-12-29: release not live)
- [owner] iOS: the cancelled and failed cases of A2 and A3 on a sandbox account.
- [phone] The full ten-minute wait before `abandoned` in one run of the app. (live check 2026-12-29: release not live)
- [session] **Watch:** the week after the release, Ninjalog shows no `purchase.*.started` without an outcome on the fixed version, and every `failed` has a code. (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)

### Slice 727: Dino: book content is shared and linked into a worktree, copied only when a worktree changes books ([slice](slices/727-dino-shared-book-content-linked-into-worktrees.md))
- [session] `content.mjs shared --prune` on this PC, once a second content version exists. (live check 2026-12-29: release not live)
- [session] The disk space a linked pull takes, read from free space (under 400 MB for the first, under 1 MB for a second worktree): free-space readings on 2026-12-24 were not usable, a night run was writing to the same drive; `content.mjs shared` printed 38.8 MB of its own for the version. (live check 2026-12-29: release not live)
- [session] `content.mjs push --dry-run` not refusing an own copy: not run. (`pull --own` itself ran on the real books in a scratch worktree, 2026-12-24: a real, writable folder of 4,106,039,179 bytes in 32 seconds, 41,926 files from the cache; `git worktree remove --force` on it left the shared version at 43,579 files.) (live check 2026-12-29: release not live)

### Slice 720: Dino: the week's crashes and silent books (Windows store crash, Windows crash reports, reading before the voice is in) ([slice](slices/720-dino-week-crashes-and-silent-books.md))
- [session] A real Microsoft Store install ended by force shows one `windows` row in the crash reports at its next start. Needs a Store release with this code and the Worker live; it cannot be run on the VM's side-loaded package. (live check 2026-12-29: release not live)
- [session] On a Store install, a native access violation gives an `unclean_exit` row with the last screen. Only a forced end was run (on the VM, where nothing may be kept). (live check 2026-12-29: release not live)
- [session] On a Store install, sign-out, shutdown and an in-app Store update give no false unclean exit. (live check 2026-12-29: release not live)
- [session] The registration of `WindowsSystemLog` in `MobileSharedServices.Windows.cs` has no unit test; it was only compiled and started on the VM. (live check 2026-12-29: release not live)
- [phone] iOS: compiled only; the `pack-no-ask` behaviour on an iPhone or simulator is untried. (live check 2026-12-29: release not live)
- [phone] Saving the story languages during an opened book's own-language download on a device: the download must go on (Slice 750 part G). `OpenedBookAudio.LeftFamily` and `ActionFor` have unit tests, the wiring in `ShelfAudioPacks` has none, and no scripted check exists. (live check 2026-12-29: release not live)
- [phone] A book behind because a normal update is staged or its text fetch failed: the device run made it behind through a refused `skipped_schema` update only. (live check 2026-12-29: release not live)
- [session] `src/Dino/DinoReader.App/Testing/TestStore.cs` `FixtureListing` lists the fixture pack without a reader schema (only the `store-pack-schema` and `list-audio-pack` hooks set one), so other Debug flows that expect a test-store pack are probably broken since reader schema 2. Not checked. (live check 2026-12-29: release not live)
- [cloud] Part C: the wait on an iOS simulator or iPhone. (live check 2026-12-29: release not live)
- [session] Part C: the wait on Windows, through `tools/desktop-vm`. (live check 2026-12-29: release not live)
- [owner] Part C: opening a book with no network on a phone (the network is never cut there; unit tests cover the decision).
- [phone] Part C: Cancel of the wait on a phone (unit tests cover the decision). (live check 2026-12-29: release not live)
- [phone] Part E: the new crash-report fields in a real unclean-exit report from an Android device: the Debug build's reporter is off without the crash stub. (live check 2026-12-29: release not live)
- [phone] Part E: the new fields on iOS: compiled only, before the merge of `main`. (live check 2026-12-29: release not live)
- [session] Part E: the new fields on a Windows Store install: the test VM's side-loaded package keeps nothing. (live check 2026-12-29: release not live)

### Slice 717: Dino: Chinese books play with no voice on every app older than 1.149.9 ([slice](slices/717-dino-chinese-narration-missing-on-older-apps.md))
- [phone] Parts A and B: once part A is live, a `dino-v1.148.0` debug build (S21, dev app only, clean first run, Chinese picked) downloads and plays the `zh` pack of The Three Little Pigs. The cause has not been reproduced on a device. (live check 2026-12-29: release not live)
- [session] A week after the deploy, Ninjalog: `index=dino_usage language=zh name=audio_pack_download detail=done` has rows again on versions below 1.149.9, and new sessions have no `detail="premade_audio:no_pack" language=zh`. (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)
- [session] Part B: the report of languages cut at a limit can only fire above 50 listed languages; read `dino_usage` for it when the language count nears 50. (live check 2026-12-29: release not live)
- [phone] Part C: on the Windows VM the first-run language list ends Turkish, Korean. (live check 2026-12-29: release not live)

### Slice 711: Dino: the store book job finishes, and keeps what it has done ([slice](slices/711-dino-store-publish-saves-progress.md))
- [phone] Dino 1.149.11 or later downloads and plays a book's sound. (live check 2026-12-29: release not live)
- [session] Part B verification, "each book uploaded before the next is built": the log of the next run with packs behind shows it. (live check 2026-12-29: release not live)

### Slice 695: Dino: Farsi speaker line before its quote, and book titles from the book ([slice](slices/695-dino-farsi-speaker-line-before-its-quote.md))
- [phone] The shelf shows the Farsi title from the book. (live check 2026-12-29: release not live)
- [phone] The audio is heard in order with the new listening tracks (packs not published, the emulator had no pack). (live check 2026-12-29: release not live)
- [phone] Any real Android phone: Freddy in Farsi, pages 6, 7 and 11. (live check 2026-12-29: release not live)
- [owner] iOS: Freddy in Farsi, pages 6, 7 and 11 and the shelf title.

### Slice 686: Night 2026-12-18-0330 follow-ups ([slice](slices/686-night-2026-12-18-0330-follow-ups.md))
- [phone] Item 10: Pause after the read-aloud service has died has no hook and no flow. (live check 2026-12-29: release not live)
- [phone] Item 7: time `subscription` and `subscription-renew` on the iOS simulator (no Mac was available; both ran on the S21 in 289 s and 309 s). (live check 2026-12-29: release not live)

### Slice 697: Dino: a content-only pull request runs the clip checks ([slice](slices/697-dino-content-only-pr-skips-clip-orphan-test.md))
- [chrome] A scratch PR that adds one stray clip file and changes only `content.lock` fails the content check (needs a real PR after merge; not run).

### Slice 664: Dino: seven new languages, parts D (Korean), E (Turkish) and F (Romanian) ([slice](slices/664-dino-seven-new-languages.md))
- [cloud] Part D: the iOS simulator was not run: no screenshot with the Korean font. (live check 2026-12-29: release not live)
- [phone] Part D: the Windows head was not run: no screenshot with the Korean font. (live check 2026-12-29: release not live)
- [session] Part D: the Korean audio, including the re-recorded clips, was not listened to (not an owner step: the owner reviews only Farsi and English). (live check 2026-12-29: release not live)
- [phone] Part E: only the `tr-language-onboarding-read` flow ran on the S21; no other Turkish flow was run. (live check 2026-12-29: release not live)
- [phone] Part E: after the merge with the Romanian work (2026-12-21) no phone or Windows build was run; the unit tests of the touched areas passed. (live check 2026-12-29: release not live)
- [phone] Part F: the Windows head UI and the iOS simulator were not run. (live check 2026-12-29: release not live)

### Slice 690: Dino: the Books, Store and Settings tabs held sideways stop redrawing ([slice](slices/690-dino-sideways-layout-never-settles.md))
- [phone] `dino-redesign-store-settings` three passes in a row on the Android emulator (one pass so far, after the final flow edit); no `passes=1280` or higher line may appear. (live check 2026-12-23: unreachable: 1 pass on a debug build, source-equal; the second run hit the 10-minute cap) (live check 2026-12-29: release not live)
- [cloud] The same sideways steps on the iPhone simulator through `dinoreader-ios-sim.yml`, and the iOS compile of the Debug trace (`-p:IncludeIos=true` was not built). (live check 2026-12-29: release not live)
- [phone] The lock badge's drawn position and tap target at several real tile sizes (placement is 22% of the cover height as before; only `LockBadgePlacementTests` covers it). (live check 2026-12-29: release not live)
- [phone] The item 4 `LockChip` step beyond that one run. (live check 2026-12-29: release not live)
- [phone] `.maestro/dino/dino-landscape-settings.yaml` line 67 asserts `LockChip` with a sub page open sideways and should fail on a phone rail (use `GalleryLock`; outside the slice's Touches, not edited, not run). (live check 2026-12-29: release not live)

### Slice 689: Dino: the big-shelf test hook lists its pretend books ([slice](slices/689-dino-big-shelf-hook-lists-its-books.md))

### Slice 665: Dino: reorder mode, half-second hold drags, quick swipe scrolls ([slice](slices/665-dino-reorder-hold-to-drag-swipe-scrolls.md))
- [cloud] iOS simulator run of `dinoreader-ios-sim.yml` with the updated reorder flow (the sim hook never reaches the long-press recogniser, so it checks only the quick swipe). Merged with [skip ci] (#2323), so the build is not live until a merge to main without it. (live check 2026-12-29: release not live)
- [owner] **You:** on your iPhone with a TestFlight build made after that merge, open the shelf, turn on reorder mode, hold a book still for half a second, then drag it: it should start moving; a quick swipe on a book should scroll the shelf and move nothing. Direct link: https://testflight.apple.com/v1/app/6825053435
- [session] Owner, 2026-12-31: on their Windows PC with 1.150.16, moving books in reorder mode made the books disappear. Not passed; the fix is Slice 788.
- [phone] The new quick-swipe checks were not run against the pre-change build, so they are not shown to fail on the old behaviour. (live check 2026-12-29: release not live)

### Slice 648: Dino: store redesign ([slice](slices/648-dino-store-redesign.md))
- [phone] Part B: the whole `subscription` flow needs about 11-12 minutes on the S21, over the 10-minute cap: it ran to the 3x tab-switch repeat after the "See plans" step with no failure; everything after it (child-shelf lock, trial/grace/expired, offline banner, big-shelf, main-stall) was not reached on this build. (live check 2026-12-29: release not live)
- [cloud] Part B: iOS compile and the iOS flows (`dino-plus-page.yaml` on iOS, `subscription`) were not run (no Mac); the CI iOS run does them. (live check 2026-12-29: release not live)
- [session] Part C: the Windows look of the book page (desktop VM) was not seen. (live check 2026-12-29: release not live)
- [phone] Part C: a real store price on the book page and the Dino Plus button's "from <price>/month" (the emulator uses test prices). (live check 2026-12-29: release not live)
- [phone] Part D: TalkBack hiding of the covered home (the home stays out of the accessibility tree under All books, the filter sheet and a book page). (live check 2026-12-29: release not live)
- [session] Part D: Windows only compiled (Debug), not opened; `tools/desktop-vm/checks/dino-keyboard.ps1` not run in the VM. (live check 2026-12-29: release not live)
- [phone] Part D: the header's fit with the member badge in other languages; long text in uk, de, ru, fi and fa; Persian, Arabic and Turkish bold. (live check 2026-12-29: release not live)
- [phone] Part D: the Best value badge's margin right to left; the look of the payment-problem sheet. (live check 2026-12-29: release not live)
- [phone] Part D: the member sheet has no ScrollView and may clip Manage and Close on a short or sideways phone (candidate for part F). (live check 2026-12-29: release not live)
- [phone] Part D: status bar colour and top inset under the sub pages; Back keeps the home's scroll position; Back stays on top in a long All books list. (live check 2026-12-29: release not live)
- [phone] Part D: the Plus page covers on a 360 dp phone. (live check 2026-12-29: release not live)
- [phone] Part D: not run: `dino-redesign-store-settings` (fails on main, Slice 690) and `ios-subscription-flip` (known failure on main, Slice 689). The iPhone part of `subscription.yaml` cannot run on the simulator. (live check 2026-12-29: release not live)
- [phone] Part E, app half: a preview of a live store book with its real voices on Android and iOS (the test store's previews have no sound packs, so every run so far was silent). (live check 2026-12-29: release not live)
- [session] Part E, app half: the preview on Windows (part F checks the Windows boards). (live check 2026-12-29: release not live)
- [session] Part F piece 1: the tablet preview with real voices. (live check 2026-12-29: release not live)
- [session] Part F piece 1: the member pop-up on a tablet. (live check 2026-12-29: release not live)
- [session] Part F piece 1: the Playlists and Settings tabs shown selected in the tablet's bottom bar (no screenshot shows them). (live check 2026-12-29: release not live)
- [session] Part F piece 2: the filter panel refilling after a purchase or a language change on a running Windows app. (live check 2026-12-29: release not live)
- [session] Part F piece 2: a window under the narrow limit (chips row and filter pop-up, W6) on a running app. (live check 2026-12-29: release not live)
- [session] Part F piece 2: the preview with real voices on Windows. (live check 2026-12-29: release not live)
- [session] Part F piece 2: the preview rail following an automatic lock. (live check 2026-12-29: release not live)
- [session] Part F piece 2: Windows text scaling above 100%. (live check 2026-12-29: release not live)
- [session] Part F piece 2: right-to-left on Windows. (live check 2026-12-29: release not live)
- [phone] Part F piece 3: folding during a purchase or a download. (live check 2026-12-29: release not live)
- [owner] Part F piece 3: a real hinge device (the emulators' fold profiles only).
- [owner] Part F piece 3: a real fold-out iPhone: the iOS 27.2 runner has no iPhone Duo simulator ("Incompatible device"), so iOS was run on the iPad Pro 13-inch simulator only.
- [phone] Part F piece 3: the story-language button's order left of the chip and on the same row in two panes: both were shown, the bounds were not captured. (live check 2026-12-29: release not live)
- [session] Part F piece 3: the story-language button in the Windows split preview (not run on Windows). (live check 2026-12-29: release not live)

### Slice 694: Dino: marketing material, store pictures and picture logs move out of the public repo ([slice](slices/694-marketing-out-of-public-repo.md))
- [session] A test flyer pack made in `D:\DinoMarketing` with `ad-builder` (needs ChatGPT in Chrome). (live check 2026-12-23: unreachable: a flyer pack is marketing-repo work with ChatGPT drawing, not run unattended) (live check 2026-12-29: release not live)
- [session] A short reel rendered with `dino-reel` from a fresh emulator recording. (live check 2026-12-23: unreachable: recording and rendering a reel is marketing-repo work, not run unattended) (live check 2026-12-29: release not live)
- [session] The guard failing a sample PR that adds `docs/marketing/x.png`, run in CI. (live check 2026-12-23: unreachable: it needs a deliberately failing sample PR, which this run does not open) (live check 2026-12-29: release not live)
- [chrome] Part D: one real book picture drawn by the illustrator through the global ChatGPT drawer answers `SAVED`, `after-save.ps1` installs it and its row lands in `content/dino/<stem>/picture-log.jsonl` with `kept` (needs Chrome and the owner's ChatGPT session; restart Claude Code first so the global agents load). (live check 2026-12-30: unreachable: chatgpt.com is not a domain in .claude/live-checks.local.json)

### Slice 693: Dino: every new book gets its inside pictures, and the free preview works for members and in the child's language ([slice](slices/693-dino-preview-for-everyone.md))
- [phone] A paid book already on the shelf shows no preview button (not reached in the device time limit; unit-covered by `FreePreviewTests.cs:112`). (live check 2026-12-29: release not live)
- [phone] A second quick language tap while the first switch is still loading (not reached in the device time limit; the gate is unit-tested only). (live check 2026-12-29: release not live)
- [phone] Opening the end sheet during a language switch (the page wiring has no unit test, only the gate: reviews/s693b-medium-2.md #4). (live check 2026-12-29: release not live)
- [phone] On iPhone, a playing preview reads on in the new language after a switch (the iPhone flow switches while paused; heard only on the S21). (live check 2026-12-29: release not live)

### Slice 676: Dino iOS: every new App Store version carries the App Review notes from the repo ([slice](slices/676-ios-version-carries-review-notes.md))
- [session] After the next iOS version is created, an API read shows its App Review notes equal the text block of `docs/store-listings/dino/app-review-notes.md`. (live check 2026-12-29: release not live)
- [session] Apple's real behaviour: whether `GET /v1/appStoreVersions/{id}/appStoreReviewDetail` answers 200 with null data or 404, and whether a created review detail needs contact fields (the code copies them from the newest earlier version). (live check 2026-12-29: release not live)

### Slice 691: Dino: every touch keeps the grown-up lock open, and the Store gets 2 minutes ([slice](slices/691-dino-lock-every-touch-and-store-two-minutes.md))
- [session] Windows VM: holding the mouse on a cover leaves the lock time as it was. (live check 2026-12-29: release not live)
- [phone] Emulator or S21 with at least two owned books: while arranging books, Cancel restarts the lock time, and the time running out ends arranging cleanly (the S21's dev app had no owned book to arrange). (live check 2026-12-29: release not live)
- [phone] `[Layout] slow` lines in the Store compared with `main`: the runs logged some (GalleryPage up to 620 ms, ReadingPage 546 ms), with no baseline to compare. (live check 2026-12-29: release not live)

### Slice 692: Dino: no phone notification pop-up when a story starts ([slice](slices/692-dino-no-notification-popup-during-story.md))
- [owner] iPhone (physical): Slice 826 part C's one-page-per-unlock order | Nothing to do yet. Once an iPhone build holding Slice 826 part G is on TestFlight (https://testflight.apple.com/v1/app/6825053435), update Dino over your current install, unlock the grown-up lock once and check that only the choose-your-ways page shows, with no notification question or rating card along with it; the agent then marks this done. (needs your iPhone; nothing on this PC drives a real iPhone)
- [owner] iPhone (physical): a real notification permission answer (the simulator used a push stand-in).

### Slice 671: Dino: fast feature reels with music ([slice](slices/671-dino-feature-reels-with-music.md))
- [owner] Nobody has listened to any of the seven videos (the combined reel and the six single-feature ones): the sound was measured and checked by frame, never heard; only a person can judge the mix and the voice timing.
- [phone] `tools/emulator/record-reel.ps1` has not been run on the emulator since its last changes (the `-MaxMinutes` watchdog, capped adb calls, the `wm size` read-back); part D built them as code only. (live check 2026-12-29: release not live)
- [chrome] The six new tracked links `go.elinsoft.co.uk/dino/reel-<shelf|gentle|langs|readalong|playlist|music>-en-2612` were not opened (an agent never opens a campaign link): that they resolve is unproven; each QR was only decoded to its text. (live check 2026-12-23: unreachable: an agent never opens a campaign link)

### Slice 657: Dino store cover, eleven letters per line ([slice](slices/657-dino-store-cover-eleven-letters.md))
- [session] A rendered plain cover for "Destination Seagull Island" has the 11-letter line inside the 288 px edge and centred (item 1 was ticked from arithmetic only). (live check 2026-12-29: release not live)

### Slice 646: Dino iOS simulator bugs from Slice 561 ([slice](slices/646-dino-ios-sim-bugs-from-561.md))
- [cloud] Night reading page is dark on the iOS simulator run in CI (item 1). (live check 2026-12-29: release not live)
- [cloud] Japanese back cover shows the author name on one line, and the U+2060 word joiner renders zero width, on the iOS simulator run in CI (item 2). (live check 2026-12-29: release not live)
- [cloud] Store tab title shows in full on the iOS simulator run in CI (item 3). (live check 2026-12-29: release not live)
- [cloud] No cream safe-area strips at top and bottom on the iPhone 11 Pro Max simulator, and the lock overlay inset is right (item 4). (live check 2026-12-29: release not live)
- [cloud] The app follows a system light/dark change on the iOS simulator run in CI: toggle the appearance, the app switches (item 7, `IosSystemTheme`). (live check 2026-12-29: release not live)
- [cloud] Toggling system appearance in the iOS simulator makes the app follow (item 7). (live check 2026-12-29: release not live)
- [owner] ~~**You:** create one routine on the claude-b account for cloud builds (optional) | open https://claude.ai/code/routines, New routine, Default environment, any name, Save, never run it~~ Done 2026-12-22 by a session, not an owner step: the owner ran `/web-setup`, the session created a worker for each repo, and a read-only test run of each passed (ClaudeSkills Slice 107 item 1 holds what is still untried)

### Slice 666: Dino: a sold book opens only if bought or subscribed, old shelf copies included ([slice](slices/666-dino-paid-books-need-purchase.md))
- [phone] Seagull ownership after launch and after Restore purchases on the Play test account (the debug package cannot reach it). (live check 2026-12-29: release not live)
- [phone] Read, then cold restart offline: the buyer stays open (the `GalleryPage.OnPurchasesChanged` stamp). No Debug hook completes a read with a persisted offline state, so it was not run. (live check 2026-12-29: release not live)
- [phone] The grown-up Buy button on a locked book. (live check 2026-12-29: release not live)
- [session] Android and iOS targets were not compiled here; no iOS or Windows device run. (live check 2026-12-29: release not live)
- [session] Sonos and widgets have no local open path (not checked). (live check 2026-12-29: release not live)
- [session] Release `Build-TestPackage` not run. (live check 2026-12-29: release not live)
- [session] The hook cache clear (`SubscriptionStore.ClearUnlocksForTest`) and the in-process `_readCompletedThisSession` flag have no unit test (MAUI Preferences-bound); only the S21 check ran them. (live check 2026-12-29: release not live)

### Slice 625: Dino: scripted touch-drag and iOS simulator checks for reorder mode ([slice](slices/625-dino-reorder-touch-drag-and-ios-simulator-checks.md))

### Slice 639: Dino: keep 99.0.0 test-build events out of production analytics ([slice](slices/639-dino-keep-99-0-0-test-events-out-of-production-analytics.md))
- [phone] Item 4: the Debug app sends nothing (`UsageEligibility.cs`, `IsDebug`), so a stamped 99.0.0 Debug run cannot show the Worker filter. (live check 2026-12-29: release not live)
- [cloud] Production path of item 4: send one 99.0.0-stamped batch to the production ingest (needs the owner's ask that turn) and read that no `dino_usage` row with version 99.0.0 appears. (Slice 654 item 17) (live check 2026-12-29: release not live)

### Slice 650: Dino: the grown-ups' gate card keeps its controls reachable by screen reader ([slice](slices/650-dino-gate-card-screen-reader-children.md))
- [session] The Android gate flow never ran (no maestro on PATH, no cached Android build). (Slice 654 item 36) (live check 2026-12-29: release not live)

### Slice 649: Dino: an iPhone subscriber's purchase proof fits the Sonos link ([slice](slices/649-dino-sonos-link-iphone-proof-length.md))
- [session] No real Sonos or app request with a ~3 KB proof was run (the test's proof is built to Apple's shape, not a captured one). (live check 2026-12-29: release not live)

### Slice 643: Dino store tags worked out each day from real use ([slice](slices/643-dino-store-tags-from-stats.md))
- [session] Part B: the no-config state (no note, no count) is not checked on a device. (live check 2026-12-29: release not live)
- [session] Part A: after the worker ships, `GET` the production store list: The Lion and the Mouse has no tag, and only the 3 newest books or books under 30 days old say New; check the New badge on the device store page. (live check 2026-12-23: unreachable: the live store list has New only on the 7 books under 30 days old, and The Lion and the Mouse now carries KidsFavourite; the New badge on a device store page was not checked) (live check 2026-12-29: release not live)
- [cloud] Part A: the badges are not checked on iOS. (live check 2026-12-29: release not live)
- [session] Part C: after the worker ships, `GET` the production store list and check a newly added book is New at once and the saved Kids' favourite and Popular tags show; confirm the `store_tags` D1 table exists in production. (live check 2026-12-26: unreachable: the live store list shows New and Kids' favourite but no book holds a Popular tag, so that one cannot be seen) (live check 2026-12-29: release not live)

### Slice 655: Dino: "Esta tarde vi llover" leaves the music list, Dunes plays first ([slice](slices/655-dino-music-drop-esta-tarde-dunes-first.md))
- [phone] An update that lands well before a pause (only right after a pause was run on the S21). (live check 2026-12-16: unreachable: no flow, Slice 655) (live check 2026-12-29: release not live)
- [phone] Update with real own-music tracks (only a dummy file was used). (live check 2026-12-16: unreachable: no flow, Slice 655) (live check 2026-12-29: release not live)
- [phone] The unticked state (summer21) shown in the music settings list after the update (device run 2 read it only from prefs). (live check 2026-12-16: unreachable: no flow, Slice 655) (live check 2026-12-29: release not live)
- [phone] iOS: no iPhone run; check on the TestFlight build after merge. (live check 2026-12-16: unreachable: no flow, Slice 655) (live check 2026-12-29: release not live)

### Slice 647: Dino: store prices load reliably for new users ([slice](slices/647-dino-store-prices-load-reliably.md))
- [owner] ~~**You:** A1 (Microsoft only): find the Store ids of 16 Dino add-ons~~ Done 2026-12-18: owner, "for 2, I am logged in to ms partners in chrome. do it yourself"; the session read the 19 ids and prices from the Store's public add-on list instead (all 19 live at USD 0.99, `MICROSOFT_ADDON_IDS` set; table in Slice 647 A1). Old line: Play and App Store states were read 2026-12-18: Play all live; App Store 16 approved and 3 (`ali_cogia`, `bremen_town_musicians`, `fisherman_and_jinni`) waiting for Apple review, so not buyable yet; the Microsoft read failed because the script cannot list add-ons (a subscription add-on exists) and the Store ids of `ali_baba`, `billy_goats_gruff`, `destination_seagull_island`, `elves_and_shoemaker`, `freddy_and_the_slipper`, `gol_baghali_cat`, `goldilocks`, `good_enough`, `happy_birthday_seagull`, `jack_and_the_beanstalk`, `little_red_hen`, `love_from_seagull_island`, `red_riding_hood`, `tortoise_and_hare`, `town_mouse_country_mouse` and `ugly_duckling` are unknown. Open Dino's [add-ons in Partner Center](https://partner.microsoft.com/dashboard/products/9N9VHRLCZXN5/addons); each add-on's Store id is the last part of its link there. Send me the list (book, Store id) so it can go into `MICROSOFT_ADDON_IDS`, and tell me any add-on not live.
- [phone] Prices actually appear with no tap on an account-backed device (S21 or a released build). The emulator answers `BILLING_UNAVAILABLE` (code 3), so only the read and the `store:billing_error` count were seen; logcat shows the retried reads only as usage lines. (live check 2026-12-16: unreachable: no flow, Slice 647) (live check 2026-12-15: unreachable: S21 Play 1.139.1 read 15 prices at launch with no billing_error, but it predates part A and adb taps did not open the Store tab, so the price cards were not seen) (live check 2026-12-29: release not live)
- [phone] The message when Buy is pressed offline. (live check 2026-12-16: unreachable: no flow, Slice 647) (live check 2026-12-29: release not live)
- [session] Windows: the price-failure message on the Store page has not been seen. The VM has no network adapter and no Store account, so its Store page lists free books only. There `dino-onboarding-keys`, `dino-onboarding`, `dino-launch` and `dino-keyboard` pass (2026-12-19, after the check fixes in PRs #2264 and #2265). (live check 2026-12-29: release not live)
- [session] `dino-plus-page.yaml` on the emulator after Slice 689: not run (10-minute cap, flow untouched by that diff) ([slice](slices/689-dino-big-shelf-hook-lists-its-books.md)). `ios-subscription-flip`, the retries flow and the reorder flow passed on the iPhone simulator in Slice 689. (live check 2026-12-29: release not live)

### Slice 629: Dino: our own "Want to know when a new book is in?" page before the phone's notification prompt ([slice](slices/629-dino-notify-ask-page.md))
- [phone] Release build with push: the system permission dialog after "Yes, tell me". (Not live yet: merged after the 12:28Z batched release, ships with the next one.) (live check 2026-12-29: release not live)
- [phone] Release build with push: the topic subscribe. (live check 2026-12-29: release not live)
- [phone] Release build with push: "Open phone settings". (live check 2026-12-29: release not live)
- [phone] Release build with push: the blocked/denied path. (live check 2026-12-29: release not live)
- [phone] Release build with push: "Not now" holds across real restarts and unlocks. (live check 2026-12-29: release not live)
- [phone] Release build with push: the "Step 6 of 6" counter. (live check 2026-12-29: release not live)
- [phone] Release build with push: lock during the ask, then unlock. (live check 2026-12-29: release not live)
- [phone] Release build with push: Back after "Yes". (live check 2026-12-29: release not live)
- [phone] Emulator: Android 12 or older. (live check 2026-12-29: release not live)
- [owner] iOS: the page and the settings button (compiled, never run).
- [phone] Right-to-left: the position of "now" and its 18pt text. (live check 2026-12-14: unreachable: no scripted flow covers the notify-ask page in Farsi or Arabic; `notify-ask-onboarding` and `notify-ask-unlock` are English only) (live check 2026-12-29: release not live)

### Slice 642: Dino iOS: every TestFlight build since the Firebase config crashes at launch ([slice](slices/642-dino-ios-launch-crash-firebase-plist.md))
- [session] The iOS file `NewBooksPushPlatform.ios.cs` was compiled only in CI, not locally. (live check 2026-12-14: unreachable: iOS compiles only on a Mac; this PC is Windows) (live check 2026-12-29: release not live)
- [phone] A Debug run with `GOOGLE_APP_ID` removed from the config (app opens, fallback logged) has not been done. (live check 2026-12-29: release not live)

### Slice 638: Dino: Store Get behind the grown-up gate: scripted flow ([slice](slices/638-dino-store-get-behind-grown-up-gate-flow.md))
- [session] The iOS Debug build with the `gate-solve` hook was neither compiled nor run. (live check 2026-12-14: unreachable: iOS compiles only on a Mac; this PC is Windows, and the CI simulator workflow was not run in this docs-only session) (live check 2026-12-29: release not live)

### Slice 637: Dino: render many books' spoken clips in one Gemini batch round ([slice](slices/637-dino-render-many-books-in-one-batch-round.md))
- [owner] ~~**You:** create one cloud routine so night runs can use cloud slices | open https://claude.ai/code/routines , New routine, Default environment, save it (the account has none; RemoteTrigger create returned HTTP 400 without an environment id). I haven't seen that screen.~~ Done 2026-12-16: read live, RemoteTrigger list returns 14 routines on two environments (env_01HEPF..., env_019Eou...); an environment exists, so a cloud slice can be created.
- [session] The automatic file route for a total over 15 MB has not run against the real API (the route itself has, with `--file-input`). (live check 2026-12-29: release not live)

### Slice 619: Dino: parents add up to 5 of their own music files to the background music list ([slice](slices/619-dino-own-music.md))
- [owner] iOS was not compiled (no Mac): `MusicPlayer.ios.cs` (opening and measuring an own file) and the iOS picker types were checked by reading only.
- [phone] × on an own row removes it without picking the row: repeat under "Repeat the same" (the driver tapped rows hidden under the preview bar). (live check 2026-12-14: unreachable: no committed flow; a throw-away S21 flow saw × ask "Remove this music?" and remove the row, but stopped at `assertVisible "Track to repeat"` before the pick was read) (live check 2026-12-29: release not live)
- [phone] The screen after removing the last own track. (live check 2026-12-14: unreachable: no committed flow; the throw-away S21 flow stopped at its scroll to the last own row) (live check 2026-12-29: release not live)
- [phone] Preview of the M4A; a fifth file and the disabled Add button; × on the playing track; drag reorder; playback under a story and with the phone locked; a Drive file, and Cancel while it is fetched; the loading line. (live check 2026-12-29: release not live)
- [session] Windows VM: no check in `tools/desktop-vm/checks` reaches the music page. (live check 2026-12-29: release not live)
- [owner] iPhone: every device check above (no Mac).

### Slice 641: Dino: a reader schema version, book files that say which readers they support, and no book update the app cannot read ([slice](slices/641-dino-reader-schema-version.md))
- [owner] A purchase and a cancel on the owner's iPhone with a TestFlight build.

### Slice 598: Dino: playlists for grown-ups ([slice](slices/598-dino-playlists.md))
- [owner] iPhone: `IosNowPlaying.cs` and `MusicPlayer.ios.cs` are not compiled or run (no Mac); every iPhone line of the slice's Verification is open.
- [phone] Android phone with no screen lock, setting off: what the lock screen shows for a `VISIBILITY_SECRET` notification (not documented by Google). (live check 2026-12-29: release not live)
- [owner] iPhone, setting off: that the lock screen shows no player at all with no Now Playing info and no remote commands (not documented by Apple). If something still shows, it goes back to the owner with a screenshot.
- [session] The failure paths fixed after check pass 3 (`PlaylistReading` music stop when leaving during a failed move and the page re-check after `ReadAsync`; `PlaylistStore` IO-error handling, including the editor not opening on a failed read) have no test and were not run on a device. (live check 2026-12-29: release not live)

### Slice 636: Feedback loop 2026-12-11-1425 tooling, second half ([slice](slices/636-feedback-loop-2026-12-11-1425-leftovers-part-2.md))
- [cloud] Item 34: the CI icon check `check-ios-icon.mjs` reads `assetutil --info` JSON keys that were guessed, and `tools/dino/icon/old-ipa-icon-digests.txt` is empty; the first IPA run confirms the keys. Failed on 2026-12-26 (the digests file still held no digest), follow-up in Slice 636. (live check 2026-12-29: release not live)
- [cloud] `pull-app-records.test.ps1` is run by no workflow. Failed on 2026-12-26 (no file under .github named it), follow-up in Slice 636. (live check 2026-12-29: release not live)

### Slice 630: Dino: the store Get pill is reachable on iOS ([slice](slices/630-dino-store-get-pill-reachable-on-ios.md))

### Slice 604: Dino: reorder mode stalls on the owner's Pixel ([slice](slices/604-dino-reorder-freeze-on-pixel.md))
- [phone] Item 3: the `reorder-frames` run on the S21 (the pre-flight timed out that night). (live check 2026-12-13: unreachable: needs the Debug build with test hooks; `run-checks.ps1 -NoBuild` exited 8 "cache missed for dino debug, key 40cc89595cc6" and the live-check run builds nothing) (live check 2026-12-29: release not live)
- [cloud] Item 4: the same check on Android 17 / a Pixel-class arm64 device from Firebase Test Lab. (live check 2026-12-29: release not live)
- [phone] The frame probe on a real device: the Android (`Choreographer`) and iOS (`CADisplayLink`) branches of `ReorderFrameProbe` compile only; nobody has seen a `reorder_slow` or the `[Reorder]` lines from a real phone. (live check 2026-12-13: unreachable: the S21 logged a `[Reorder] shelf order` line but no `reorder_slow` or frame-probe line) (live check 2026-12-29: release not live)

### Slice 601: Dino: the app freezes after a subscription change on iOS ([slice](slices/601-dino-ios-freeze-after-subscription-change.md))
- [owner] A real purchase and a real cancel on the owner's iPhone (iOS 16.7.16) with the TestFlight build that holds this change; the simulator cannot buy.
- [owner] iOS 16 itself: the runner has no iOS 16 simulator, so only the owner's iPhone covers it.

### Slice 606: Dino: the remaining iOS main-thread stalls after a subscription change ([slice](slices/606-dino-ios-remaining-main-thread-stalls.md))
- [owner] ~~A purchase and a cancel on the owner's iPhone with a TestFlight build.~~ Done 2026-12-16: owner, "I did that just now."

### Slice 561: Dino: the iOS checks that need no real iPhone run on the simulator ([slice](slices/561-dino-ios-checks-on-the-simulator.md))
- [cloud] Not yet proven on the simulator: the drag drop slot (`swipe` moves nothing on iOS 27.2), the 1x default (the assert also matches the option label), the Farsi half of the line reader, and the pictures and looks the passed-lines paragraph names. (live check 2026-12-29: release not live)
- [cloud] Two picture sizes on an iPad: run 49440984394 proves the high-res size was chosen, not that the pictures were installed. (live check 2026-12-29: release not live)
- [session] The iPad reorder layer's empty left band (run 49414156210, shot `ios-reorder-layer`) was not compared with the mock. (live check 2026-12-29: release not live)
- [cloud] The intro wizard and first run held sideways on an iPhone: no iOS flow. (live check 2026-12-29: release not live)
- [cloud] The first-run pages after the voice intro: not shot. (live check 2026-12-29: release not live)
- [owner] Batch 4 lines 676/677 (Slice 323): the Vazirmatn font look is a person's read.

### Slice 485: Dino: the narrator says the book's name at the start and the ending line ([slice](slices/485-dino-spoken-title-and-ending.md))
- [phone] S21 and iPhone: the title plays over the cover page and the ending over the last page, with the highlight and page unmoved while they play (the session skips `MarkPiece` for them). Can run only after dino-store.yml publishes the packs; the merges of 2026-12-12/13 carry [skip ci], so it has not run yet. (live check 2026-12-29: release not live)
- [session] Items 2/2b coverage check that a manifest holds all three clips, and the `ListenTrack` join of the spoken clips, were left out as scope. (live check 2026-12-29: release not live)

### Slice 631: Dino: the slow app start (`since=setup` stalls), Android and iOS ([slice](slices/631-dino-slow-app-start-since-setup-stalls.md))
- [phone] Items 2 and 3, iOS part: the iOS simulator CI run (or a device) reading the `[Start]` lines and the `[Main]` `since=setup` stall lines in `layout-trace.log`, and a Release number for iOS. The S21 part is done (see the slice's Findings). A later session reads the CI run. (live check 2026-12-13: unreachable: the simulator job log prints no `[Start]` or `since=setup` lines, run 49101136167) (live check 2026-12-29: release not live)

### Slice 572: Dino: store books fall back from pre-made audio in production ([slice](slices/572-dino-premade-audio-fallbacks-in-production.md))
- [session] **Watch** (restored 2026-12-21 by Slice 700; it closes only at zero fallbacks): the fix is in dino-v1.139.4 (PRs #1969, #1972). `dino_usage` read with `analytics-query` on 2026-12-21, app 1.139.4 and later, last 14 days: `read_voice` 249 (weighted), `premade_audio` fallbacks 10, all on 1.140.4 and all `premade_audio:no_pack`. Not met: rerun the query (token and account: docs/plan/notes/2026-12-13-outstanding-detail.md) and find why those reads had no pack. All 10 `premade_audio` fallbacks came from one session (Android, UK, Farsi interface, two Farsi books, version 1.140.4, 2026-12-19 00:23 to 00:27 UTC). Failed on 2026-12-23, follow-up in Slice 572. (live check 2026-12-29: release not live)
- [session] Item 1: en `61bb25b8` (paid; the pack answers 402 without an entitlement) was not compared; the other seven named packs were. (live check 2026-12-29: release not live)
- [phone] Item 4: `missedPosition` on a real fallback row (a build with this change, a mismatching read, then `double11` read back with `analytics-query` on a `premade_audio` fallback row) is only covered by unit and Worker tests, not by a device or live row; the `StoryVoicing.ReportVoiceUsed` -> `ReadingCounts` wiring has no test of its own. The Worker change goes live by the normal deploy pipeline; the app part with the next release. (live check 2026-12-16: unreachable: `dino_usage` holds 114 `premade_audio` fallback rows in 14 days, all with `double9`/`double10`, but `double11` (missed position) is 0 on all of them, so no row with a real missed position was seen) (live check 2026-12-29: release not live)

### Slice 628: Dino: reorder mode moves a book with a plain drag (nothing pre-selected), and drops land where the finger is after scrolling ([slice](slices/628-dino-reorder-plain-drag-and-scrolled-drop.md))
- [owner] The owner retries reorder mode on the Pixel.
- [session] The iOS pan path of the plain drag and the scrolled drop runs on the iOS simulator (the `ios-sim` CI job or a Mac); it was only compile-checked on 2026-12-12 (no Mac). (Slice 635 item 22) (live check 2026-12-13: unreachable: `ios-shelf-reorder-pan` passed in run 49133144310, but no flow drives a scrolled drop on iOS, follow-up in Slice 628) (live check 2026-12-29: release not live)

### Slice 614: Dino: ChatGPT drawing judges accounts only by what happens ([slice](slices/614-chatgpt-accounts-by-what-happens.md))
- [session] A live run where one account is really blocked and the tool switches by itself. (live check 2026-12-29: release not live)

### Slice 624: Dino: reorder mode is too slow to use with more than 12 books on the shelf ([slice](slices/624-dino-reorder-slow-with-many-books.md))
- [phone] Item 3: a real touch drag on the 26-book shelf from the top and from the bottom part, Android (S21) and iOS; no scripted touch drag flow exists and the tile positions need an app hook. (live check 2026-12-13: unreachable: no scripted touch drag flow, Slice 624 item 3) (live check 2026-12-29: release not live)
- [phone] Item 4: `reorder-frames` on a release (AOT) build at 26 books; the S21 runs used the Debug + ReadyToRun build, the only one with the hooks, and a true 3-book control was not reached (the hook adds tiles, so 8 books is the smallest). (live check 2026-12-13: unreachable: a release build has no test hooks) (live check 2026-12-29: release not live)
- [phone] Item 4: the iOS simulator equivalent of `reorder-frames` (no simulator harness for the reorder mode exists in `tools/`). (live check 2026-12-13: unreachable: no simulator harness, Slice 624 item 4) (live check 2026-12-29: release not live)
- [owner] **You:** try reorder mode on your Pixel | install the newest Dino build on the Pixel (Android 17) from Play internal testing (Dino: https://play.google.com/console/u/0/developers/5892509739539100062/app/4974567301865424326/tracks/internal-testing), open a shelf with more than 12 books, long-press a book to enter reorder mode and drag one to a new place; say whether it is smooth. The Slice 604 usage events (`reorder_entered` 13_25 / 26_plus, `reorder_slow`) also show whether it holds (item 5; the build to try is named when the owner is answered). — done 2026-12-12, owner on 1.139.2: "It did not stall"; the two remaining problems moved to Slice 628.

### Slice 623: Dino: once an install makes a store test buy, all its counts go to the test dataset ([slice](slices/623-dino-tester-install-all-counts-to-beta.md))
- [phone] S21 Play license-tester check (first Verification line of the slice) not run on a device; the merge carried `[skip ci]`, so the change is not live until the batched release. (live check 2026-12-12: unreachable: needs a real Play purchase on the licence-tester account and no scripted buy exists; S21 now on Play 1.139.1) (live check 2026-12-29: release not live)
- [owner] iOS simulator StoreKit sandbox check (second Verification line of the slice) not run.

### Slice 618: Dino: a clearer ⋮ button on each book of the unlocked shelf, and a one-time tip that points at it ([slice](slices/618-dino-shelf-menu-button-and-first-unlock-tip.md))
- [phone] iOS: no Mac here, the iOS branch of `ViewPlace.cs` has never run (it compiled in release run 49129919883). (live check 2026-12-13: unreachable: no iOS flow drives the shelf tip, Slice 618) (live check 2026-12-29: release not live)
- [phone] Windows VM: no check covers `shelf-tip`; the Windows tip, Enter/Escape and focus return to the first book were not run. (live check 2026-12-29: release not live)
- [phone] Screen reader: the pop-up is announced and "Got it" has focus (not run). (live check 2026-12-12: unreachable: TalkBack is a device-wide change on the S21 and blocks uiautomator; never proven on an emulator, no flow) (live check 2026-12-29: release not live)
- [phone] Tablet rail width: ring and pointer on the button with the rail (not run). (live check 2026-12-29: release not live)
- [phone] Ring, pointer and card against the mock (the sizes are not corrected to the mock yet; item 7). (live check 2026-12-29: release not live)
- [phone] A real phone (S21): none of the above was run on one; only the emulator. (live check 2026-12-12: unreachable: the tip needs a first-ever unlock and a lock/unlock cycle, which no hook or flow drives on the Play build; a Debug build was not built in the 60-minute run) (live check 2026-12-12: unreachable: follow-tick and Farsi now passed on the S21 (Debug 99.0.0 dev build, hooks); TalkBack, big font, tablet rail and the mock compare are still not run on it) (live check 2026-12-29: release not live)
- [phone] Big font / Farsi: "Got it" stays on screen (the card is not clamped to the host height). (live check 2026-12-12: unreachable: Farsi at default font passed on the S21 ("فهمیدم" fully on screen); big font needs a device-wide font_scale change, not run) (live check 2026-12-29: release not live)
- [phone] Windows: focus after an unread close (locked/moved) not run. (live check 2026-12-29: release not live)
- [phone] The new `shelf-tip mode=on` path has no flow yet (existing flows are unaffected: test builds keep the tip off by default). (live check 2026-12-13: unreachable: no flow exists, Slice 618) (live check 2026-12-29: release not live)

### Slice 610: Dino: send ChatGPT one reference sheet, not five pictures ([slice](slices/610-chatgpt-one-reference-sheet.md))
- [chrome] One ChatGPT picture drawn with the single reference sheet, compared with a 5-attachment picture of the same book (item 4's live half). Needs a ChatGPT account with picture capacity, and the extension Reload (and ChatGPT tab reload) from item 3 first. (live check 2026-12-13: unreachable: this headless session has no Chrome tools, and chatgpt.com is not an allowed domain)

### Slice 617: Dino onboarding: a non-demo first book must not skip the listen and voice steps ([slice](slices/617-dino-onboarding-non-demo-first-book.md))
- [session] Device check not yet run: in onboarding untick The Three Little Pigs and tick two books that are not Pigs, Lion and Mouse, Gingerbread Man or X Marks the Treasure; after Continue the listen step and then the voice step show (log marker `[Onboarding] route demo other book page`), and a pick that includes a free book shows that book's demo page first. No flow covers this case yet (`.maestro/dino/onboarding-two-languages.yaml` ticks Pigs). (live check 2026-12-11: unreachable: no scripted flow on origin/main, flow need added to Slice 617) (live check 2026-12-29: release not live)

### Slice 615: Shared tests run on Linux ([slice](slices/615-shared-tests-run-on-linux.md))
- [cloud] A real cloud session on `main` runs `node .github/scripts/test-map.mjs run --group shared-tests` and `node .github/scripts/test-map.mjs run --group dino-tests` under the "Limited" network (restore works, `node` is on PATH for `SherpaVersionPinTests`), with counts and seconds recorded in the slice file. (live check 2026-12-13: unreachable: this headless run has no cloud session to start)

### Slice 607: Dino: a cover skill for front and back covers ([slice](slices/607-dino-cover-skill.md))
- [session] No real cover run has been done with the skill yet: the 5-ideas page and the series cover have not been drawn from it. (live check 2026-12-13: unreachable: the ideas run happened in Slice 611, no series cover has been drawn since the merge) (live check 2026-12-29: release not live)

### Slice 605: Dino: closed testing (Play alpha) always catches up with internal testing ([slice](slices/605-dino-play-alpha-catch-up.md))

### Slice 479: Dino: adding Dino Reader on Sonos opens the Dino app and finishes the link ([slice](slices/479-dino-sonos-link-opens-app.md))
- [owner] ~~**You:** Play app-signing certificate for the App Link | add the Play app-signing SHA-256 to `site/.well-known/assetlinks.json` (Play Console > App signing: https://play.google.com/console/developers/ then the Dino app > Test and release > App signing); until then a Play-installed build does not verify the App Link.~~ Done 2026-12-16: `assetlinks.json` on origin/main and live at dinoreader.sirous.uk/.well-known/ lists two fingerprints (commit 52282c4d4 added the app-signing SHA-256 read from the Play install on the S21); adb on the S21 (installer com.android.vending, 1.140.5): `pm get-app-links` says dinoreader.sirous.uk: verified and dino.elinsoft.co.uk: verified.
- [owner] ~~**You:** Associated Domains for iOS Universal Links | enable Associated Domains on the Dino App ID and regenerate `DinoReader_App_Store.mobileprovision`, then add `AppLinks.enabled` (Push plist needs the same key).~~ Done 2026-12-16 (owner: "why dont you turn on domains for 479"): the profile "Dino Reader App Store" (uuid c6f37c13, expires 2027-10-11) was regenerated with `com.apple.developer.associated-domains` and is in `D:\secrets` and the GitHub secret `DINOREADER_IOS_PROVISIONING_PROFILE_BASE64`; this PR adds `AppLinks.enabled` and the key in `Entitlements.Push.Release.plist`. The next signed iOS release run is the proof.
- [cloud] Next signed Dino iOS release run (`release-dino.yml` / `dinoreader-ios.yml`) signs with the new profile and passes Apple's entitlement check (Slice 479 A2); then the real iPhone Universal Link run goes with that TestFlight build. (live check 2026-12-23: unreachable: run 51345318685 built the signed iOS app, but its `testflight-submit-dino` job was cancelled and no real iPhone run was made) (live check 2026-12-29: release not live)
- [phone] A1 reproduction on the S21 (released tester build): add Dino Reader in the Sonos app, record what opens (Sonos's browser, Chrome, nothing) with logcat for `uk.sirous.dinoreader` and the Sonos app; then open the link page address in Chrome. (live check 2026-12-29: release not live)
- [owner] ~~**You:** sign in to the Sonos developer portal in Chrome at https://developer.sonos.com/s/detail/a6BPs000000qWNBMA2 so a session can change the integration (auth type, host, name, logos; Slice 479 item C1). It is the only owner step left for the Sonos link.~~ Done 2026-12-18 (owner signed in 2026-12-18; he said "2- done").
- [phone] Real-Sonos link run on the S21's Sonos app, after the portal change (Slice 479 C1): the Dino app's Link screen opens, Connect returns to Sonos, the root lists books, live D1 shows one `sonos_homes` row with a proof. Run by the owner and by an agent 2026-12-18 and failed: Sonos never called `getAppLink`, the tap showed grey boxes (see the slice's section of 2026-12-18). Rerun 2026-12-18 14:58Z after the portal change: failed, Sonos called `getAppLink` once and polled 20 times but opened nothing; rerun after item C2. (live check 2026-12-29: release not live)
- [phone] iOS simulator: the Universal Link opens the Link screen (the real iPhone run goes with the TestFlight build). (live check 2026-12-29: release not live)

### Slice 603: Dino: paid book downloads answered 503 on Android, the secret upload script put a file path on the Worker ([slice](slices/603-dino-paid-downloads-503-play-secret.md))
- [owner] ~~buy one paid book on the S21's account, then rerun the download tap~~ Done 2026-12-16: owner, "Book purchase: yes"; the session bought Destination Seagull Island (£0.89, Play test card, "This is a test order") on the S21, the pack installed for `en` and `fa` with no 503, and the reader opened (evidence `D:\ReadTheStupidText-worktrees\reviews\603-s21d\`, `logcat-603.txt`; no HTTP status is logged). Old line: buy one paid book or renew the Play subscription on the S21's account, then the session reruns the download tap (2026-12-16, session device check: app 1.140.5 from Play, `[Purchases] subscription Expired ... grants=False`; no paid book is owned or unlocked, so no paid download could be tried; the server answers 403 for a made-up proof).
- [session] Whether the Apple and Microsoft checks were also hurt by the same `--apply` run: probe a paid download with a made-up `ios:` and `windows:` proof after item 4 exists (expected 403). (live check 2026-12-10: unreachable: waits on item 4, whose --apply and --verify have not run) (live check 2026-12-29: release not live)
- [session] An alarm for a run of paid-gate 503s is not in this slice (the Worker logs cannot be read by the session today); item 5's log line is what such an alarm would read. (live check 2026-12-29: release not live)

### Slice 602: Dino: the ChatGPT drawing agent refuses a book picture whose prompt or pictures break the skill's template ([slice](slices/602-chatgpt-draw-template-guard.md))
- [session] The next real book picture drawn after merge passes the check (read its picture-log row). (live check 2026-12-13: unreachable: no picture-log row since the merge records the check; only the Slice 611 covers were drawn) (live check 2026-12-29: release not live)
- [session] The illustrator writes the `brief file:` line correctly in a real run. (live check 2026-12-13: unreachable: the repo records no illustrator ChatGPT run since the merge) (live check 2026-12-29: release not live)

### Slice 599: Every Dino release goes to Play internal and closed testing by itself; never to production ([slice](slices/599-play-test-tracks-automatic.md))
- [owner] ~~**You:** check the Play foreground-service declaration.~~ Done 2026-12-16 (session, Chrome): App content shows nothing under Need attention; under Actioned, Foreground service permissions (last edited Dec 10, 2026) declares FOREGROUND_SERVICE_DATA_SYNC and FOREGROUND_SERVICE_MEDIA_PLAYBACK.

### Slice 565: Dino: a billing error says which store error it was ([slice](slices/565-dino-billing-error-carries-store-code.md))
- [phone] Emulator check not reached: with no Play account signed in, the Debug marker `[Purchases] billing error prices code=3` should show code 3. No x86_64 Debug APK is cached and no flow asserts the marker; a new flow with `# expect-log:` is needed. (live check 2026-12-13: unreachable: the flow has not been written, Slice 565) (live check 2026-12-29: release not live)

### Slice 484: Dino: background music while a book plays, with parents' settings ([slice](slices/484-dino-background-music.md))
- [owner] iPhone: play and pause of the music, PlayAndRecord pausing it on a recording and resuming after, mixing with the voice, and the route-change observer (iOS was compiled, never run).
- [owner] S21: the loudness slider feel at the owner's level.
- [phone] S21: music settings (on/off, loudness, mode, order, ticks, repeat track) kept after an app restart. (live check 2026-12-11: unreachable: no scripted flow restarts the app with music settings, flow need added to Slice 484) (live check 2026-12-29: release not live)
- [owner] Windows head: music playback (the MSIX built, playback not run).

### Slice 593: Dino: follow-ups of slices 461 and 482 ([slice](slices/593-dino-461-482-followups.md))
- [phone] Items 1, 4, 5, 8, 9, 11 and 12 are checked only by reading page source (the pages are MAUI types the test project cannot load): a device check of auto-play on open (restart switch, idle skip, test-flag open, every open route) and of the Store restore notice in the phone flows. (live check 2026-12-29: release not live)

### Slice 591: Dino: one `book_update` `failed:17:18` in production ([slice](slices/591-dino-book-update-failed-17-18.md))
- [session] Item 2, the Ninjalog read: which of the five `Failed` sources produced the one `failed:17:18` row (404 give-up versus a transient failure); the night run could not reach Ninjalog, so the log was not read. Reopen the slice if the count grows or repeats per device. (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)

### Slice 590: Dino iOS: store prices missing ([slice](slices/590-dino-ios-store-prices-missing.md))
- [phone] The iOS price-load path on a device or TestFlight build. (live check 2026-12-29: release not live)
- [session] Why Saudi Arabia is the hot spot: read the `products response` trace lines in Ninjalog once released. (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)

### Slice 552: Dino: the reading screen's code, one file per feature ([slice](slices/552-dino-reading-code-one-file-per-feature.md))
- [phone] iOS simulator reading flows not run. (live check 2026-12-13: unreachable: run 49133144310 lost the simulator before the reading flow ran) (live check 2026-12-29: release not live)

### Slice 536: Draw any picture with ChatGPT (ads, flyers, store images) ([slice](slices/536-chatgpt-draw-any-picture.md))
- [session] One live flyer picture drawn through `chatgpt-picture` with a Real-ESRGAN x4plus high-res copy saved at 1792x2400 (or the size the brief asks), in the run's own tabs; then `node --test .claude/skills/create-dino-story/*.test.mjs` still passes. (live check 2026-12-13: unreachable: no flyer has been drawn through `chatgpt-picture` and this run draws none) (live check 2026-12-29: release not live)

### Slice 571: Dino: find and fix why the app dies in the foreground with no crash report ([slice](slices/571-dino-ios-foreground-deaths-no-stack.md))
- [session] Deploy order: the Worker (`worker/crashes.ts`) goes out through the release pipeline before the app release that sends `unclean_followup`; an older Worker answers 400 for the new kind and the follow-up is dropped (the first report is unaffected). (live check 2026-12-10: unreachable: the deployments list does not tell code deploys from secret puts, so the order cannot be read; the Worker (deploy 22:22 UTC) and 1.138.4 are both out now) (live check 2026-12-29: release not live)
- [phone] The Close flow on an Android phone: Gallery, grown-up gate, Close, then the next launch sends no `unclean_exit` (no device run in this slice). (live check 2026-12-12: unreachable: the Back-key "Close Dino" path passed on the S21 (`closing on purpose, run marker cleared`, next launch no `unclean_exit`); the grown-up gate Close path still has no flow, need in Slice 571) (live check 2026-12-29: release not live)
- [phone] The iOS MetricKit follow-up end to end on an iPhone (a real foreground death, the payload arriving, `unclean_followup` in R2); needs an iOS release and a death in the wild, see the first Watch line in plan.md. (live check 2026-12-29: release not live)

### Slice 570: Dino: free books and their audio come through Cloudflare's CDN with regional copies ([slice](slices/570-dino-edge-cache-book-downloads.md))
- [phone] The S21 download of a free book and a paid book (with proof) through the app routes, after the deploy. (live check 2026-12-12: unreachable: free half passed on Play 1.139.1 (Goldilocks from the Store tab reached the shelf in about 25 s; the Release build logs no download status line), the paid half needs a purchase proof the run does not hold) (live check 2026-12-29: release not live)

### Slice 477: Dino: a book keeps reading through a long lock, on battery, on every phone ([slice](slices/477-dino-long-locked-read.md))
- [phone] The 10-minute run on battery on the S21 (USB unplugged, wireless adb) with `.maestro/dino/read-long-lock.yaml`, the `dumpsys deviceidle force-idle` run, the emulator run, and a book longer than 10 minutes (the test book ends in about 99 s). The only device run so far was on USB power. (live check 2026-12-29: release not live)
- [phone] The notification-tap Pause on a fresh service (the tap with no page open), and the Loading card on a slow first load. (live check 2026-12-18: unreachable: no flow, check script or Debug hook taps the read-aloud card's Pause with no page open; needs a check that starts the service, force-stops the app and taps Pause in the shade; Slice 477) (live check 2026-12-29: release not live)
- [phone] `tools/phone/checks/read-aloud-card.ps1` step 5 (force-stop while paused) failed at "the card did not reach Paused before the kill", cause not diagnosed: fix the check (pause by media key with the screen awake), re-run it, and re-check that a swipe from recents removes a playing card. (live check 2026-12-13: unreachable: the check needs the Debug build with test hooks; `run-checks.ps1 -Checks read-aloud-card -NoBuild` exited 8 "cache missed for dino debug, key 40cc89595cc6" and the live-check run builds nothing) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iPhone: a book reads to the end with the phone locked for 10 minutes (TestFlight build); iOS Now Playing is compile-only so far (`-p:IncludeIos=true`).

### Slice 594: Dino: orphan clips in 14 books and the AccentTests failure on main ([slice](slices/594-dino-orphan-clips-accenttests.md))
- [session] The listen tracks were not rebuilt after the 425 orphan clips were deleted (the orphans are in no manifest, so no listen track names them); confirm one affected book's listen track still plays through. (live check 2026-12-29: release not live)

### Slice 577: Dino: the store download's stalled-part, wrong-size and purchase-lag retry out of StoreClient, with tests ([slice](slices/577-dino-store-download-retry-out-of-storeclient.md))
- [phone] A device store download on the S21 (a first-book download and a paid-book download) after the read-loop move; not run in this session, a later device check run owns it. (live check 2026-12-12: unreachable: a free store download passed on the S21 with Play 1.139.1 (Goldilocks, about 25 s, on the shelf); the paid-book download needs a purchase proof the run does not hold) (live check 2026-12-29: release not live)

### Slice 573: Dino: privacy page Kids-category line and store-text name fix ([slice](slices/573-dino-privacy-kids-line-and-store-name-fix.md))
- [owner] ~~Store push of the new App Store text.~~ Sent with Slice 732 and submitted for review 2027-01-02.
- [owner] The owner's Farsi and English native read of the store text.

### Slice 535: Dino pictures: draw with ChatGPT, then a high-res copy ([slice](slices/535-dino-chatgpt-draw-gemini-upscale.md))
- [session] `prepare-story-pictures.ps1 -HighRes` on a real ChatGPT png converted by `chatgpt-png-to-jpg.ps1`, and the halo glance on a small copy, not run (the Real-ESRGAN run itself passed: the Slice 611 high-res covers are 1792x2400). (live check 2026-12-13: unreachable: no new book page has been drawn to run it on) (live check 2026-12-29: release not live)
- [chrome] One live picture end to end (`chatgpt-draw` on a test stem outside `content/`, answers SAVED, check passes, picture log line `model ChatGPT`) was not run for the merged #1691 (the Chrome extension was not connected for the selector check). (live check 2026-12-13: unreachable: this headless session has no Chrome tools, and chatgpt.com is not an allowed domain)
- [chrome] A live account switch (to the other account and back, both names read from the page, no picture spent) was not run for #1691. (live check 2026-12-13: unreachable: this headless session has no Chrome tools, and chatgpt.com is not an allowed domain)
- [session] The Dino picture helper extension is reloaded so the merged `chatgpt-grab.js` loads (the owner said 2026-12-08: "I already did Reload the picture helper"; chrome://extensions). (live check 2026-12-29: release not live)

### Slice 549: Dino: Apple rejected 1.137.3, read why and fix ([slice](slices/549-dino-apple-rejected-1-137-3-read-why-and-fix.md))
- [owner] ~~decide the Dino privacy-policy address~~ Decided 2026-12-16, owner: "elinsoft is much newer than dinoreader": the store listings keep https://elinsoft.co.uk/dino/privacy; nothing changes. Old text: decide the Dino privacy-policy address. The "Device ID" part was decided 2026-12-16: owner said "it is ok to leave them. the important point is that I dont store deviceid for analytics". So Device ID stays listed (Firebase push keeps an installation ID with the APNs token, 1.139.5+). Analytics carry only the per-launch session id and coarse device facts, no device or install id (`worker/events/batch.ts:40-52`, read 2026-12-16). | Apple's reply (posted 2026-12-09) says no device ID and cites https://dinoreader.sirous.uk/privacy; App Privacy lists Device ID and the store listing uses https://elinsoft.co.uk/dino/privacy (an older page without the push text, not in this repo). Check both at https://appstoreconnect.apple.com/apps/6825053435/distribution/privacy, and compare with the thread https://appstoreconnect.apple.com/apps/6825053435/distribution/reviewsubmissions/details/b4e2d2c3-c545-48c5-850a-01fbf1143bf5. No resubmit is pending: Dino 1.137.3 went live 2026-12-14 (Slice 549 items 2 and 3).

### Slice 555: Dino: the store's logic out of the page, tested without a device ([slice](slices/555-dino-store-logic-out-of-the-page.md))
- [owner] iOS simulator store flows (browse, buy, restore, offline): no Mac was available.
- [phone] A successful book download and a cancel mid-download: no flow covers them. (live check 2026-12-13: unreachable: no flow covers them, Slice 555) (live check 2026-12-29: release not live)
- [phone] The S21 was not run. Failed on 2026-12-11, follow-up in Slice 556. (live check 2026-12-29: release not live)

### Slice 482: Dino: every book starts reading by itself when opened ([slice](slices/482-dino-book-auto-plays-on-open.md))
- [phone] S21: opening and closing the book sheet gives no second start, and lock and unlock carries on reading as today (the flow passed but does not cover these). (live check 2026-12-11: unreachable: no scripted flow covers sheet open/close or lock/unlock, flow need added to Slice 482) (live check 2026-12-29: release not live)
- [session] Windows VM: `tools/desktop-vm/checks/dino-open-book.ps1`. (live check 2026-12-16: unreachable: no cached Dino Windows MSIX for origin/main bf8c7c8fa; the run builds nothing) (live check 2026-12-29: release not live)

### Slice 470: Dino: a full-screen "new books" takeover when the app opens, and the weekly push (items 1-8 and P1-P8) ([slice](slices/470-dino-new-books-banner.md))
- [phone] The final opt-out ordering fix (the `Sync` generation counter) had no device run after it: it is ordering logic covered by unit tests only; run `new-books-push-tap` and a switch-off then switch-on on the S21 (the two Firebase config files are merged, PR #1842). (live check 2026-12-10: unreachable: new-books-push-tap passed on the S21 (dev build daba0e1b60e3); no scripted flow for switch-off then switch-on, follow-up in Slice 470) (live check 2026-12-29: release not live)
- [phone] the push offer and the Settings switch on a real store install (live check 2026-12-29: release not live)
- [session] iOS runtime or simulator run of `new-books-banner`. (live check 2026-12-29: release not live)
- [session] Windows head runtime (`Build-TestPackage.ps1`). (live check 2026-12-29: release not live)
- [phone] Screenshots of 1, 2, 3, 4, 5 and 7 new books compared with NB1-NB6+, and the Store with NB7 (including a 7-row "Just arrived" group). (live check 2026-12-29: release not live)
- [owner] ~~Play Data safety for push~~ Done 2026-12-16: owner, "Play Data safety for push: send it"; read in Chrome: nothing left to send. App content lists Data safety as actioned (last edited 2026-12-10), "Need attention" is empty, the Publishing overview shows no pending changes (managed publishing off) and the form has no draft. Old line: Play Data safety for push | saved in Chrome 2026-12-10 (owner: "do 470 in chrome"), not yet sent: "Device or other IDs" already existed (collected, not shared, optional, Analytics) and now also has App functionality. Not sent because Closed testing Alpha 1.138.x was in review; owner said yes 2026-12-10 ("then yes": send it once Alpha 1.138.x clears review), at https://play.google.com/console/u/1/developers/5892509739539100062/app/4974567301865424326/publishing (Slice 470 P7).
- [session] Real dry run (`dino-new-books-push` workflow, dry_run on), then a test-topic send received on the S21 and an iPhone; switch off, send again: nothing arrives; run `new-books-push-tap` on the emulator and an iOS simulator. (live check 2026-12-29: release not live)

### Slice 557: Dino: the family-recording logic out of the pages, tested without a device ([slice](slices/557-dino-recording-logic-out-of-the-pages.md))
- [phone] Undo of a take, listen back, and leaving the record page and coming back on the S21 (no Maestro flow covers them). (live check 2026-12-13: unreachable: no flow covers them, Slice 557) (live check 2026-12-29: release not live)
- [phone] iOS simulator record flows (not run; the Android and iOS head builds passed in release run 49129919883). (live check 2026-12-13: unreachable: this run's iOS simulator run held no record flow) (live check 2026-12-29: release not live)

### Slice 560: Dino: a new feature adds its own strings file and its own registration file ([slice](slices/560-dino-strings-and-registration-per-feature.md))
- [phone] Farsi and Japanese rate-reminder card render: no flow exists for language fa or ja. (live check 2026-12-13: unreachable: no flow for fa or ja, Slice 560) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** the language switch on a TestFlight build: the moved keys show in English, Farsi and Japanese.

### Slice 556: Dino: the shelf's logic out of the page, tested without a device ([slice](slices/556-dino-shelf-logic-out-of-the-page.md))
- [cloud] The iOS simulator shelf flows. (live check 2026-12-13: unreachable: `ios-shelf-reorder-pan` passed, run 49133144310 lost the simulator before the other shelf flows) (live check 2026-12-29: release not live)
- [phone] `lock.yaml` `LockChip` assertion is flaky (lines 104-105, failed once and passed 2 of 3 reruns, also seen 2026-12-07 before this change; second sighting 2026-12-10 on the S21: `Assert that id: LockChip is not visible` FAILED); suggest `extendedWaitUntil` with `notVisible`. (live check 2026-12-12: unreachable: flake not reproduced, 4 of 4 runs passed on the S21; the wait fix stays a follow-up in Slice 556) (live check 2026-12-29: release not live)

### Slice 415: Dino: paid books on Sonos and Alexa through the subscription, linked from the Dino app (Alexa items D, F, G) ([slice](slices/415-dino-speaker-subscription-link.md))
- [owner] ~~Amazon tax interview and Payment Information~~ Done 2026-12-16: owner, "tax identity is filled for amazon developer" and "415 done"; the session read Royalty, Canada and Service Tax Interview all "Completed", and Amazon's skill validation ddd97e33 (en-US, en-GB) ended SUCCESSFUL (only the RECOMMENDED "update your live skill instantly" check failed). Next: `ask smapi submit-skill-for-certification`, sent only on the owner's own ask that turn.
- [owner] **You:** after certification passes, one test purchase in the Test tab https://developer.amazon.com/alexa/console/ask, en-US then en-GB: ask for a paid book, expect the offer, buy, ask again, expect it plays; record what Amazon shows on en-GB. The ISP submit and icon checks are closed (yearly detached, monthly COMPLETE, icons on main and in Amazon's definition, read 2026-12-10); the US/UK offer simulation is own work in Slice 415.
- [owner] ~~**You:** confirm the US prices and whether the yearly plan is offered~~ Done 2026-12-09 (owner: "yes" to US only at $1.99 a month and $9.99 a year). PR #1775 made both ISP files US only at those prices; both products were created and associated on the skill's development stage with `ask smapi` and read back COMPLETE at 1.99 and 9.99 USD.
- ~~[session] ISP files under `alexa/skill-package/isps/subscription/` were written from Amazon's docs; key names unconfirmed~~ Done 2026-12-09: Amazon accepted both files through `ask smapi create-isp-for-vendor` after `promotableState` was fixed (NOT_PROMOTABLE is not a valid value; monthly IN_SKILL_ONLY, yearly ALL_AMAZON_CHANNELS, PR #1775). `ask deploy` of the package does not create ISPs.

### Slice 546: Dino: follow-ups left only in merged slices' text ([slice](slices/546-dino-followups-left-in-merged-slices-490-508-512.md))

### Slice 461: Dino: after onboarding a new parent sees a book to play, and the store doesn't look empty ([slice](slices/461-dino-after-onboarding-next-book-and-store.md))
- [phone] **Device:** Item 1 (the box stays unticked in the slice file): a fresh German, then English, install on Android shows the shelf highlight and a free-first store; check the corner store (prices loading, failed, offline) and Restore with nothing bought; count which books have German text and audio per page on a device. (live check 2026-12-29: release not live)
- [phone] **Device:** A real-store timeout and a late Restore (the 120 s cap, the detached call merging its answer) on a real Play account. (live check 2026-12-13: unreachable: needs a real Play account and no scripted flow can force the timeout) (live check 2026-12-29: release not live)
- [phone] **Device:** Redeem a code on a device. (live check 2026-12-13: unreachable: redeeming spends a real code in the store's own screen, which no flow drives) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iOS run of the same changes on a TestFlight build (iOS compile done: `build-dinoios` passed in the release-dino run on main, 2026-12-09 15:56 UTC, head b898b6d3; checked 2026-12-09).
- [phone] **Device:** The same fresh-install checks (German then English) on the Windows VM (the VM window has no tag of its own). (live check 2026-12-13: unreachable: no VM check covers a fresh install in German) (live check 2026-12-29: release not live)

### Slice 559: Worker: events and Sonos code, one file per part ([slice](slices/559-worker-events-and-sonos-one-file-per-part.md))

### Slice 522: Dino: raise Play's DEX obfuscation score from 24% to at least 25% ([slice](slices/522-dino-dex-obfuscation-25.md))
- [phone] **Device:** Release build on the S21: the paid purchase flow and billing sheet, the settings tab and the fold layout, not covered by the smoke test. (live check 2026-12-29: release not live)

### Slice 408: Dino Worker: print-the-damn-book's own print products, a print-access check and the print app's Windows ticket ([slice](slices/408-print-app-purchases.md))
- [session] **For the owner (console and account steps, once print-the-damn-book Slice 24 gives the print app id):** Not an owner step yet (2026-12-18): the print app has no id and its plan is parked, so there is nothing to do. Partner Center association of the Worker's Entra app with the print app. (live check 2026-12-29: release not live)

### Slice 523: Dino: keep an Android buy's count when the app is killed inside the test check ([slice](slices/523-dino-keep-buy-count-over-a-kill.md))
- [phone] The Android buy flow with the app killed inside the test check: store purchase flows cannot be scripted, so one `bought` row (beta) on the next run is unchecked; a real sale answered in time shows one production row, and the Worker's KV key `purchase:<id>:<prod|beta>` appears with a 7-day TTL after a real batch. (live check 2026-12-13: unreachable: store purchase flows cannot be scripted) (live check 2026-12-29: release not live)
- [phone] The `BookPurchases.cs` wiring has no unit harness (Windows build only), so it is untested. (live check 2026-12-13: unreachable: no harness exists and no scripted buy, Slice 523) (live check 2026-12-29: release not live)
- [session] The `Failed` replace path (`UsageReplace.Failed`, requeue) is untested. (live check 2026-12-13: unreachable: no hook makes a replace fail, Slice 523) (live check 2026-12-29: release not live)
- [phone] iOS was not run. (live check 2026-12-13: unreachable: the iOS simulator cannot buy) (live check 2026-12-29: release not live)

### Slice 481: Dino: Next while recording stops, keeps the take and turns the page; Skip hides while recording ([slice](slices/481-dino-next-while-recording-keeps-take.md))
- [session] Windows VM: while recording only the Stop key works and Skip, Next, Back and Done are hidden (`tools/desktop-vm/checks/dino-record.ps1`); not run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] iOS: `RecordSwipeBack` restores the iOS edge-swipe gesture after recording (`Platforms/iOS/RecordSwipeBack.ios.cs`, not compiled here); iOS code never built or run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] iOS, work item 5: the PlayAndRecord to Playback switch (`Platforms/iOS/RecordingAudio.ios.cs`) is done before the next page plays anything, and the new edge-swipe block (`RecordSwipeBack`) really stops the swipe-back while recording. No tool here can run an iPhone. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 474: Dino: quick-package follow-ups (review findings and slow-link list timeout) ([slice](slices/474-dino-quick-package-follow-ups.md))
- [phone] Emulator, tablet `umts` slow-link check: the first-books list should now load (ListTimeout 45 s, retry attempts 20 s, total budget 120 s); the reproduction was not run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] A held pack file on a Windows device: pack Remove with a clip file held open (rename fails, `MoveToTrash` returns false) was not tried on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 509: Dino: `ad-builder` skill: flyers, social posts and short videos for one audience, each with a tracked link ([slice](slices/509-ad-builder-skill.md))
- [session] QR decode check, Playwright render of the flyer PDF (page box A5/A4) and a `test-` link scan in campaigns_test (qrcode, Playwright and a QR decoder are not installed) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] channel facts for Facebook, Instagram and TikTok are UNVERIFIED in channels.md (official pages unreachable) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] first nursery pack and Persian pack not generated (needs qrcode, Playwright and a QR decoder installed with a recorded decision) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] the CLI `qr`/`link` happy path of the campaign link tool is untested (the QR test itself passed: 12 of 12, none skipped, with `qrcode` installed). (live check 2026-12-13: unreachable: `link` writes a live campaign link, not run unattended) (live check 2026-12-29: release not live)
- [owner] native fa/en read of the Persian ad copy once a pack exists (extra step after `farsi-review`)

### Slice 524: Dino: flow `farsi-speaker-first-join` fails on the S21 ([slice](slices/524-dino-flow-farsi-speaker-first-join-fails.md))
- [phone] No separate rendered-text check was run for an RLM or NBSP between the colon and « on the Farsi page (the flow's assertion passed with the guillemet, so the regex matched as written; no hierarchy dump was read for hidden characters). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 529: Dino: `silent-piece-beat`, `silent-piece-beat-lock`, `read-while-locked` miss their audio-window log markers ([slice](slices/529-dino-flow-audio-window-stop-markers-missing.md))
- [phone] On an unplugged S21 or a hand run without a lease take, the display stays on during setup of a screen-cycle flow while keep-awake is paused (medium review #1, low, unconfirmed). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 532: Dino: `first-book-slow-link`, `first-books-cancel-real-store`, `high-res-limited-then-wifi` have no passing device run ([slice](slices/532-dino-emulator-slow-link-flows-not-green.md))
- [phone] A failed or killed download hold leaves no traffic policing on the emulator (only the clean path was seen). (live check 2026-12-18: unreachable: no emulator was running (only the S21 attached), and the policing hold is emulator-only) (live check 2026-12-29: release not live)
- [phone] The 20 s default hold length is measured on the first book only. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 531: Dino: Windows VM check `dino-keyboard` fails at "Esc on the shelf asks to close" ([slice](slices/531-dino-vm-keyboard-esc-on-shelf-fails.md))
- [session] The UIA retry path never fired in the passing VM runs, so the intermittent "Unrecognized error." failure in "Esc on the shelf asks to close" stays unproven as fixed; watch later full VM runs for a `UIA search for ... failed (attempt` log line and a pass after it. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 530: Dino: `high-res-choice-phone`, `high-res-swap-on-wifi`, `lock`, `shelf-audio-on-start` fail on the S21 ([slice](slices/530-dino-flow-high-res-and-lock-and-shelf-audio-fail.md))
- [phone] `high-res-swap-on-wifi` (`# needs: tablet`) FAILS on the tablet emulator after #1623: its expect-log names the wrong book (slice device run 4). (live check 2026-12-12: unreachable: the tablet emulator runner has no cached x86_64 Debug build (`cache missed for dino, key 1cc5011934dc`)) (live check 2026-12-29: release not live)

### Slice 512: Dino: small follow-ups skipped in the review passes of Slices 466, 473, 500 and 506 ([slice](slices/512-dino-review-skipped-follow-ups-466-473-500-506.md))
- [phone] Sonos claim renew before the callback: with a link still finishing, the app keeps its claim and the later link succeeds (Slice 512 item 3, high #2). Not live until the driver's batched release. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Trial-seen day across InGrace: a trial account that shows InGrace and then Trial again keeps its first-seen day in the usage counts (Slice 512 item 4). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 508: Dino: campaign short links, counted in Ninjalog, plus a Campaigns dashboard ([slice](slices/508-campaign-short-links.md))
- [session] Ninjalog dashboard live: upload `docs/analytics/ninjalog-dashboards/campaigns.json` through the Ninjalog connector's `execute` (`NINJALOG_MCP_TOKEN` from `D:\secrets\dinoreader\secrets.env`), run every widget query on `campaigns` once, read the dashboard back (slice item 5; none of it could be run in the build session). (live check 2026-12-25: unreachable: auto mode blocked Ninjalog access with the repo token, so no upload or query was tried) (live check 2026-12-29: release not live)
- [session] After the batched release deploys the Worker: `curl -sI https://go.elinsoft.co.uk/dino/test-check-en-2612` answers 302 with the utm `Location`; the same for `play`, `ios`, `windows`, `books`, `cv`; a `facebookexternalhit/1.1` user agent also 302; the `test-` hits show in Ninjalog index `campaigns_test` with the split fields and none in `campaigns`; the robot hit in neither. (live check 2026-12-25: unreachable: all six test links and the facebookexternalhit request answer 302 (HEAD), but auto mode blocked the read of `campaigns_test`) (live check 2026-12-29: release not live)

### Slice 494: Dino: a book's back cover can thank someone, in the reading language ([slice](slices/494-dino-back-cover-thanks-line.md))
- [phone] The back cover draws the thanks line wrapped, and right to left for fa and ar, on Android, iOS and Windows (Android on the S21 after the batched release). (live check 2026-12-18: unreachable: no flow opens `gol-baghali-cat`, the only book with `thanksByLanguage` (not a starter, not in `TestStore.cs`), so the thanks line was never drawn; back-cover-fa on three-little-pigs passes but has no thanks line) (live check 2026-12-29: release not live)

### Slice 514: Dino subscription: 14 other languages for the Microsoft add-ons and the Windows card check ([slice](slices/514-dino-subscription-microsoft-addon-languages.md))
- [session] Windows card check (Watch on Slice 567 item 3 in plan.md; no owner step): on a Store build with the Slice 567 trace file, read `product details:` got=2 (de or ja reading language). Read 2026-12-10: the add-on listings are live in 14 languages and submission 1152921505702585470 does not exist (API 404). (live check 2026-12-29: release not live)
- [phone] Item 2: the Windows subscription card shows the add-on text in the reading language (item 1 done 2026-12-06: both add-ons live in the Store with 17 listings). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 516: Dino: picture tooling nits left over from Slice 499 reviews ([slice](slices/516-dino-picture-tooling-nits-from-499.md))
- [session] **Check (Claude on the next Gemini draw run; not the owner's):** The next real Gemini draw run confirms gemini-draw's loader hash `0bea07ad` and the resume on a `/u/1/app` tab. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 517: Dino: Slice 504 review nits ([slice](slices/517-dino-slice-504-review-nits.md))
- [phone] The Dino store page shows the age chip "6–9", and after a refused grown-up gate on the Sonos link page, Connect again keeps the Sonos callback (S21 not leased on 2026-12-06: no pre-flight). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 515: Feedback loop 2026-11-27-0154: ClaudeSkills and board chores ([slice](slices/515-feedback-loop-2026-11-27-0154-claudeskills-and-board-chores.md))
- [owner] ~~**You:** create a new key for the Play service account and delete the old one (item 1) | open https://console.cloud.google.com/iam-admin/serviceaccounts/details/107194344088170991237/keys?project=read-the-stupid-text , Add key, Create new key, JSON, save it over `D:\secrets\readthestupidtext\readthestupidtext-play-service-account.json`, then delete the key whose id starts `f4e160` on the same page; then tell me, and I update the GitHub secrets `PLAY_SERVICE_ACCOUNT_JSON` and `DINOREADER_PLAY_SERVICE_ACCOUNT_JSON` and the secrets store (no `gcloud` here, so this one console step is the owner's). Tried by the session 2026-12-09: Chrome could not load `console.cloud.google.com`; granting the Claude in Chrome extension access to that host lets the session do the whole rotation.~~ Done 2026-12-16: the public key list of auto-deploy-to-google-play@read-the-stupid-text holds 63c8fa, 12dffa, 9acff5 and f4e160 is gone; the secrets-store JSON has private_key_id 9acff5 and gets a Google token; GitHub secrets PLAY_SERVICE_ACCOUNT_JSON and DINOREADER_PLAY_SERVICE_ACCOUNT_JSON updated 2026-12-16T09:31Z (`gh secret list`). The IAM key list is denied to the service account, so 63c8fa and 12dffa are unidentified; not part of this step.

### Slice 511: Dino: the Microsoft Store submit job hides the real error ([slice](slices/511-dino-microsoft-store-submit-hides-error.md))
- [owner] ~~Only if that log shows an in-progress UI-made submission: delete it or let certification finish in [Dino in Partner Center](https://partner.microsoft.com/dashboard/products/9N9VHRLCZXN5/overview) (owner only, never a store write by an agent).~~ Done 2026-12-16: the read-only partner-center-read workflow (run 49863221020, GET only) shows lastPublished id=1152921505702724472 status=Published and no pending submission; the old 1152921505702585470 is not listed (the API may not list portal-made ones, so the check says INCONCLUSIVE for that id). The step was conditional on an in-progress submission and none shows.

### Slice 506: Dino: Japanese and Chinese pre-made clips ([slice](slices/506-dino-ja-zh-clip-misses.md))
- [phone] A ja and a zh read plays from the pack (`read_voice` `premade`, no `text_mismatch` row). (live check 2026-12-18: unreachable: no existing flow or hook reads a ja or zh book and checks `read_voice` premade; the `premade-audio-*` flows use the Farsi fixture pack, and a new flow needs its own slice (as Slice 506's line says)) (live check 2026-12-29: release not live)
- [phone] The Farsi probe cases were not rerun in Slice 506 (needs `git lfs pull` of the `audio/fa` manifests): run the mid-book probe with them pulled. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 505: Dino: Freddy's Farsi pack line break ([slice](slices/505-dino-freddy-fa-line-break-clip-mismatch.md))
- [phone] A Freddy fa read of the "مرغ و نخوده" line plays from the pack with `read_voice` premade. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 476: Dino: fix the Farsi (fa) premade-audio pack alignment, Cause A ([slice](slices/476-dino-farsi-pack-text-mismatch.md))
- [phone] A Farsi read that starts on a dialogue tag piece (e.g. billy-goats-gruff from "ترول گفت.") plays that piece from the pack: `read_voice` `premade`, no fa `text_mismatch` row (runtime change in `StoryVoicing`; only fast tests and a probe over the real manifests were run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 475: Dino: name dino.elinsoft.co.uk on the Sonos link page and in the privacy text ([slice](slices/475-dino-name-dino-elinsoft-on-sonos-link-page-and-privacy.md))

### Slice 500: Dino: see how long children stay, how often they listen, and what trial users do ([slice](slices/500-dino-retention-buckets.md))
- [phone] S21 Release build with telemetry on: open the app, listen past 30 s; `/api/events/beta` shows install age, launch range, listen range and plan state filled. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** iOS (TestFlight or simulator, Release): the same check as the S21 for the new events.~~ Done 2026-12-18 from real users' events (owner: "clean whatever can be trusted based on teh events"): iOS production rows in `dino_usage`, 2026-11-18 to 2026-12-18, hold `app_opened` 376, `book_finished` 128, `read_stopped` and `book_listened`.

### Slice 466: Dino: Sonos subscription follow-ups from Slice 439's review ([slice](slices/466-dino-sonos-subscription-follow-ups.md))
- [phone] **Device:** the whole Sonos link flow on the S21: link with and without a subscription, subscribe later, token refresh while a track is queued (run by a device-test run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** The same flow on an iPhone (iOS device check; no tool reaches it).
- [phone] Item 6 (the `SonosLink_FreeOnly` alert before Sonos opens, 15 languages) on a device: link with a proof the Worker answers 403 for and see the alert (log `linked free-only, subscription not confirmed`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Items 3 and 1 on the S21 and an iPhone: link, subscribe later and see the proof attached; kill and restart the app and see the old Preferences proof moved (log `[SonosLink] proof loaded migrated=...`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Write-result design W1-W4 on a device: on the S21 and an iPhone, the tombstone write (`SecureStorage.SetAsync(key, "")`) must not throw on the iOS Keychain (if it does, removal rests on Remove alone, which is still correct); no log line `sonos pending claim kept` after a normal link. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 499: Dino: the illustrator hands Gemini driving to a Haiku agent ([slice](slices/499-illustrator-haiku-drawer.md))
- [session] One live page group through `gemini-draw` in the owner's Chrome: `__resumeDraw` after a 45 s cut, the refusal and limit lines, and the `SAVED` line feeding `picture-files.ps1`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] After numbers (Sonnet and Haiku tokens per picture, turns, peak context) next to the baseline, using `illustrator-usage.mjs` on the illustrator transcript plus every `gemini-draw` transcript (briefs open `GEMINI-DRAW BRIEF`); the illustrator's first-turn context under 35k (from 63k). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] A started `dino-story-illustrator` can call `Agent` with `subagent_type: gemini-draw` (its file has no `tools:` line; not verified live). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 491: Farsi text written speaker first in the book itself ([slice](slices/491-farsi-text-written-speaker-first.md))
- [phone] The two Maestro flows (`spkfirst-pages.yaml`, `spkfirst-play.yaml`) were not shown to fail once when broken (both pass on the S21 2026-12-10; the fail-when-broken half is still open). (live check 2026-12-18: unreachable: S21 run hit the 10-minute cap: the broken pages copy failed at the ReadingSurface open-book step, not at the broken assert, the broken play copy timed out, the unbroken flows were not reached) (live check 2026-12-29: release not live)
- [phone] The store books other than the 4 test books are seen on the device only after the merge's upload. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Text order and audio order of a Farsi page with an action after the quote (the action-clause and event-order shapes) | open a converted Farsi book in the Dino app on the S21 and play a page with an action after the quote. (S21 2026-12-18: Tortoise and the Hare page 3 text PASS, saying part first: «لاک‌پشت لبخند زد و گفت: «پس بیا با هم مسابقه بدیم، باشه؟» «تا درخت بلوط پیر، اون بالای تپه؟»». Audio order and highlight NOT REACHED: the Farsi sound would not download on the dev app (`[AudioPack] silent piece shown pack_failed`, fetch-audio-pack "book not in the listing"). Happy Birthday Seagull page 18 NOT REACHED: store-only book, not on the dev shelf. The flows spkfirst-pages, spkfirst-action-after and spkfirst-play stop at open-book because the tortoise book is locked on the dev shelf and the flows have no unlock step (`HOOK open-book failed no reading screen`); it opens after `fake-purchases on` and `fake-subscription active`.) (live check 2026-12-29: release not live)
- [phone] The highlight never moving back within a page is not seen on the device (frames too sparse); it rests on the unit tests `SpeakerFirst.HighlightSentences` non-decreasing and `TortoiseOwlLineTests`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Where the stale v16 tortoise text on the device came from (store download or testbook import) is not known; look at it in the next device-test run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] The closing » of the Arabic tortoise-and-hare page 3 is cut off by the two-line text box; not checked whether it shows on a taller box. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 498: Dino: the new app icon everywhere ([slice](slices/498-dino-new-app-icon-everywhere.md))
- [owner] ~~**You:** after installing Dino 1.138.x or later on your iPhone, does the home-screen icon show the new picture?~~ Done 2026-12-16: owner, "504 yes". Old line: after installing Dino 1.138.x or later on your iPhone, does the home-screen icon show the new picture? You reported on 2026-12-11 it was still the old one; the IPA holds the new icon, so it may be the phone's icon cache (a restart usually clears it). If it is still old, Slice 621 item 34 looks further.
- [phone] B3: whether the `dino_wait` picture rendering about 270x229 is only the hop animation (not confirmed). (live check 2026-12-29: release not live)
- [session] B1: the Windows splash picture of the packaged Dino app has not been seen on the VM: Slice 719's `dino-icon-capture` run caught the Start tile and the taskbar icon (new dino, viewed) but its splash frames `dino-icon-splash-01.png` to `-09.png` are a blank window, then the app's first page; the splash asset files are checked only by `DinoIconFilesTests`. Catch the splash (faster capture, or a slower start) on the VM and view it. (live check 2026-12-29: release not live)

### Slice 496: Dino: a live preview page while a book is drawn, with Accept and Reject ([slice](slices/496-dino-live-picture-preview-page.md))
- [session] One Accept and one Reject clicked by a test run, read, acted on and cleared, and a real publish of the page with the Artifact tool, including that the open page picks up a republished `data.json` within 30 s and that a click lands in the `db` store. Run by the coordinator on the next book drawn. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 495: Dino: one log line for every picture try ([slice](slices/495-dino-picture-try-log.md))

### Slice 492: Dino: a new book's sale product reaches Apple and Microsoft again ([slice](slices/492-dino-book-sale-product-apple-screenshot-and-microsoft-addons.md))
- [session] That a fresh create's answer carries the Store id in `id` (no new add-on was created since the change). The next book's step 7b run reads it. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] `--check-prices` for Happy Birthday Seagull after certification, from 2026-12-03: `MICROSOFT_ADDON_IDS='{"uk.sirous.dinoreader.book.happy_birthday_seagull":"9P5GD121FLXG"}' node .github/scripts/store-products-local.mjs --check-prices`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 466: Dino: Sonos subscription follow-ups from Slice 439's review ([slice](slices/466-dino-sonos-subscription-follow-ups.md))
- [phone] **Device:** item 1, on the S21 and the iPhone: a home linked without a proof gets one when the grown-up subscribes later, and the renew finds the home with no relink (nothing built yet; the check runs after the build). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 3, on the S21 and the iPhone: the stored proof moves from Preferences to SecureStorage (Keystore, Keychain) and the old value is migrated, not lost. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 6, on the S21 and the iPhone: a 403 `subscription_inactive` on the first confirm tells the grown-up the home was linked free-only. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 10, on the iPhone: `owned.Subscription(now)` returns a non-null `None` when nothing is owned. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 465: Dino: the store flows pass on a real phone ([slice](slices/465-dino-store-flows-pass-on-a-real-phone.md))
- [session] The three changed flows (`store-restore`, `paid-books`, `subscription`) still pass on emulator-5554; only the S21 was run in the wave. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 425: Dino: the "story unreadable" fallback says where ([slice](slices/425-dino-story-unreadable-says-where.md))
- [session] Dino Windows launch on the VM with a planted bad book logs `[Usage] fallback library:story_invalid` (not run: 3.6 GB free, the VM needs 8 GB). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 458: Dino: store server notifications ([slice](slices/458-dino-store-server-notifications.md))
- [session] [done 2026-12-14] Namespace `STORE_DEDUP` (id `3834f1ec9e454fc69996736b90bd2f77`) is live: a Cloudflare API read of the deployed Worker `readthestupidtext` settings on 2026-12-14 shows a `kv_namespace` binding `STORE_DEDUP` with that id (Slice 635 item 71). (live check 2026-12-29: release not live)
- [done 2026-12-09] App Store Connect server-notification URLs set by the session on the owner's go ("do whatever the fuck you can in chrome ... Go ! fucking go!", 2026-12-09): production and sandbox both `https://dinoreader.sirous.uk/api/store/apple`, V2. `test --apply` (production) returned SUCCESS and the Worker answered 200. The sandbox `test --sandbox --apply` first got Apple error 4040008; its retry was denied by the store-publish guard, so the sandbox test is still open for a turn where the owner asks for it.
- [done 2026-12-12] Play RTDN wired: the session set the Play Console topic `projects/read-the-stupid-text/topics/dino-play-rtdn` in the owner's Chrome (owner: "do it yourself"); Play's test notification reached the Worker at 2026-12-12T00:06:16Z with 204. Test notifications write no row by design.
- [cloud] Apple trial-to-paid detection (`isTrialConversion`: previous period at most 8 days) and the Google trial/conversion heuristic were built on synthetic fixtures; confirm on the first real notifications after item 4 (console wiring). (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)

### Slice 424: Dino: the Android 1.136.0 unclean exit ([slice](slices/424-dino-android-1136-unclean-exit.md))
- [phone] Item 1: the walk on the S21 with the Play release build (first-run pack downloads, then Settings); the flow `first-run-to-settings` itself was written and run on the emulator, but the real pack downloads are not scripted. (live check 2026-12-08: unreachable: tools/phone/run-flows.ps1 has no release-build route (its flows need the Debug hooks)) (live check 2026-12-29: release not live)
- [cloud] Item 3 iOS: the MetricKit exit-count path and the iOS simulator kill check on the CI Mac (`dinoreader-ios-sim.yml`); both heads compile, nothing ran on iOS. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [phone] Item 6: a second distinct death on the same tail gets its own report. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] [done 2026-12-14] Real `unclean_exit` reports read: `node tools/crashes/report.mjs -App dino -Since 2026-12-08 -Out <absolute dir>` printed "our reports: 16 (unclean_exit 11, hang 1, native 2, managed 2)". The one opened (1.139.1 android store, 2026-12-12T23:12Z, GB) says "last page NavigationPage; exit reason UserRequested ... [FORCE STOP] stop uk.sirous.dinoreader" (Slice 635 item 71). (live check 2026-12-29: release not live)

### Slice 460: Dino Windows: the store works at first run, or recovers on its own ([slice](slices/460-dino-windows-first-run-store-recovery.md))
- [session] Item 1, the Windows VM `AppTrace` read at first run: not run, the VM needs 8 GB free and this wave had 6.8, 4.5 and 7.9 GB. Compare the cached origin/main package `8bbbca166301` with the new one `9fc20fa691d1`, and write down which call fails, its error and whether the window or Store-context ordering is the trigger. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] Windows VM fresh-install first run with the network cut for 5 s and restored: first run finishes with no manual Try again. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [cloud] iOS simulator run of the same first-run and offline checks in `dinoreader-ios-sim.yml`. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [phone] On the S21 a first run shows no `store_failed` row from the purchase read (`BookPurchases.ReportReadProblems`); the emulator's rows came from having no Play Billing, which is likely but not proven. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] Windows VM run: `OpenContext` is now reached from a `Task.Run` pool thread (`WaitForWindowAsync` -> `ContextWithRetryAsync`) and touches `Application.Current.Windows`, `Handler.PlatformView`, `InitializeWithWindow` and writes `_context` unlocked; a wrong-thread COMException would be caught as Failure=null, end the poll early and report `store_failed` with no recovery (`src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs:149`; `reviews/s460/pr-1428-check5.md` #3, unconfirmed, not run on a device). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 439: Dino: a linked Sonos home with an active Dino subscription plays the paid books ([slice](slices/439-dino-sonos-owned-books.md))
- [phone] **Device:** Sonos sandbox, run on the S21's Sonos app by an agent (retagged 2026-12-18 from `[owner]`): that Sonos sends the `Authorization: Bearer <token>` from `getMediaURI`'s `httpHeaders` to the media route and plays the story (the S21 with a test subscription; a refreshed token is picked up by the next `getMediaURI`, a track already queued with the old token gets 401), that the message clip plays for a lapsed home, and that a renewal on the S21 reaches the Worker (Debug log `[SonosLink] proof renew Renewed`). (live check 2026-12-29: release not live)
- [cloud] iOS: the shared `BookPurchases` code compiled for Windows and Android only; an iOS compile and a TestFlight run are owed (no Mac here). (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [owner] **For the owner (native read):** the 15 subscribe texts (`SUBSCRIBE_MESSAGES` in `worker/sonos-labels.ts`).

### Slice 454: Dino subscription: Microsoft Store add-ons, 14 other App Store languages, script gaps ([slice](slices/454-dino-subscription-microsoft-addons-and-app-store-languages.md))
- [session] The Windows app's subscription card reads the two add-ons. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** native read of the machine-written subscription texts (already in unverified.md under Slice 384).

### Slice 447: Dino story skill: true-size line-up script and accepted-page save guard ([slice](slices/447-dino-story-skill-lineup-script-and-save-guard.md))
- [session] One real Gemini save of an accepted page is refused, and a `-UserAskedRedo` save backs up to the working folder's `previous/`, in the next illustrator run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 502: Dino: mark store test purchases so they never count as sales ([slice](slices/502-dino-test-purchase-flag.md))
- [phone] S21 (Play license tester, production-track build): one test buy of `sub_yearly`; then `analytics-query` finds a new `purchase` `sub_yearly.bought.paid` row in `dino_usage_beta` and none in `dino_usage` for that time. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real store purchases):** TestFlight sandbox buy on your iPhone of a Dino plan; then `analytics-query` finds the `bought` row in `dino_usage_beta` and none in `dino_usage` for that time.
- [session] Item 6 (open agent item, no owner action): write the `analytics-query` note on the 3 Dec 1-3 `purchase` rows (owner test buys), for the next index pass or a session. (live check 2026-12-29: release not live)

### Slice 455: Dino: buy, restore and subscription outcome events ([slice](slices/455-dino-purchase-outcome-events.md))
- [phone] S21: the Store card shows `sub_monthly.shown.trial`, and a cancelled buy sends `book.started` then `book.cancelled` with the book GUID (read in `dino_usage_beta` via `analytics-query`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real store purchases):** A real buy, restore and code redemption on iOS TestFlight.
- [owner] **For the owner (real store purchases):** Windows sandbox buy (needs the sandbox test account sign-in): trial versus paid is recorded correctly.

### Slice 452: Dino: sound pill device check hook and Part B leftovers ([slice](slices/452-dino-sound-pill-device-check-hook.md))
- [session] Compare the four shots (`reading-sound-pill-states`) with mock frames 197-199 when `docs/design/dino-reader/frames` exists (only the HTML mock is in the repo today). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] iOS simulator run of the same flow (iOS is not compiled on this PC). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 431: Dino: the story skill reports its steps to the agent board ([slice](slices/431-dino-story-board-steps.md))
- [session] **Check (Claude by `get_item`; not the owner's):** Item C: when the owner next makes a new book, read the book card back with `get_item` on the board (steps, process keys, the owner-read wait). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 441: Dino: iPad reading page hides Back and the view switch from VoiceOver ([slice](slices/441-dino-ipad-reading-header-voiceover.md))
- [session] The iPad and iPhone simulator hierarchy (the CI iOS simulator, Maestro) shows `ReadingBack` and `ReadingModes` on the reading page (item 1 and item 3 for iOS). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** VoiceOver on an iPad reads Back, the view switch and the book title as a heading, and does not read the title twice on the sideways tablet layout (`SideTitle` plus heading).
- [phone] Android TalkBack on a tablet reads Back, the view switch and the title as a heading. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device (the Windows VM; not the owner's):** Windows Narrator reads Back, the view switch and the title as a heading. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 464: Dino: an older part-take file never plays after a new take is saved ([slice](slices/464-dino-reused-part-take-file-orphan.md))
- [phone] The Verification walk-through by hand on the S21 or emulator (record a part, re-record an overlapping part, delete the new take, and the older recording does not play). The emulator flows `record-only-the-words`, `record-per-character` and `record-per-language` pass but log `replacedFiles=0`, and a scripted flow cannot make a stale orphan, so the orphan path is covered by unit tests only. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 462: Dino: drop the test and review traffic that still reaches dino_usage and Ninjalog ([slice](slices/462-dino-drop-leaking-test-traffic.md))
- [session] iOS parity decision (blocks nothing, no owner answer exists; retagged from the owner decisions group 2026-12-10, Slice 519): Android now drops Test Harness Mode devices, iOS has no such signal, so iOS keeps today's behaviour (TestFlight and App Review already go to `dino_usage_beta`; the iOS Groups A and C stay in `dino_usage`). Exempt iOS or name a signal and the iOS usage gate would change to match; otherwise nothing changes. [Slice file](https://github.com/ashkansirous/ReadTheStupidText/blob/main/docs/plan/slices/462-dino-drop-leaking-test-traffic.md). (live check 2026-12-29: release not live)
- [cloud] After the release that ships this slice, the next analytics window (7 days of Ninjalog): the share of test-looking first sessions (third query in `docs/analytics/ninjalog-queries.md`, "Test-looking sessions") is under 5%, and Group B (10 or more cancels) is gone. Unproven that Play's pre-launch devices set Test Harness Mode. No device run is planned for the Test Harness read (a Debug build skips usage before the harness check, and `adb shell cmd testharness enable` wipes the device); the 7-day query is the proof. (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)

### Slice 459: Dino first books: the first book is playable within seconds of Continue ([slice](slices/459-dino-first-book-playable-in-seconds.md))
- [phone] The S21 first run with the network throttled to 1 Mbit/s: the first book opens before the rest finish (`tools/emulator` has no throttle flag). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [cloud] iOS simulator first run. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [session] Windows VM first run (VM not started: 7.8 GB free memory, under the 8 GB the VM needs). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] The Ninjalog `wait_shown` query after release (the Verification line of the slice). (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)

### Slice 443: Dino: a parent's part take plays in place of only its words ([slice](slices/443-dino-parent-part-take-plays-its-words-only.md))
- [phone] Hear "said Mummy" in the book's voice between two part takes on the S21 (the parent's ear). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [cloud] iOS simulator: record a part take and read it back. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [session] Windows VM: record a part take and read it back (the VM was not started, for memory). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 437: Dino: Sonos opens in the parent's language with shelves (Bedtime, New, ages, Free, A–Z) ([slice](slices/437-dino-sonos-browse-shelves.md))
- [phone] **Device:** Sonos sandbox run in the S21's Sonos app (retagged 2026-12-18 from `[owner]`): the root opens in the phone's language, the shelf order, the paid row ("In the Dino app"), where the subtitle shows, and the element order. (live check 2026-12-29: release not live)
- [phone] **Device:** A1 on the sandbox (S21 Sonos app; retagged 2026-12-18 from `[owner]`): what a tap on a paid book, adding it to the queue and pressing Play on a shelf that holds one do with `canPlay` false and `Client.ItemNotFound`; whether the app's wording for it reads well. (live check 2026-12-29: release not live)
- [session] **Device:** the Sonos app accepts the new element order: a folder row `id, itemType, title, artist, albumArtURI, canPlay, canEnumerate` and a book's subtitle in `album`, and shows each where the mock shows its subtitle. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Session (not the owner's; found 2026-12-06: neither `wrangler.jsonc` nor `wrangler.workers-dev.jsonc` has the `IMAGES` binding yet, so covers are still uncropped):** the square cover crop needs `"images": { "binding": "IMAGES" }` in `wrangler.jsonc` and `wrangler.workers-dev.jsonc` and the Cloudflare Images binding on the account (until then covers are served uncropped). Failed on 2026-12-26, follow-up in Slice 437. (live check 2026-12-29: release not live)
- [session] **Device:** the seven folder PNGs and the 15 language tiles on a real Sonos screen (`site/dino/sonos-art/`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** the 13 translated label sets (`worker/sonos-labels.ts`; English and Farsi are the mock's words).
- [session] **Device:** Sonos sends `Accept-Language` on SOAP calls (no live call read). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Device:** does the Sonos app lay out Farsi right to left? (S21 Sonos app, phone in Farsi.) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Device:** does Sonos cache the root per household? If so, two phones with different languages could see the same first screen. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Device:** can a service's folder (not just a track) be saved to My Sonos? (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 417: Dino: both web pages point at the live stores, show the new name and current screenshots; testing closed ([slice](slices/417-dino-sites-after-launch.md))

### Slice 410: Dino: the public name is "Dino Book Reader" everywhere a person sees it ([slice](slices/410-dino-public-name-guard.md))
- [chrome] **For the owner (Sonos):** Rerun the Sonos Self Test (SOAP Compliance, Browse, Sonos Cloud) from the portal after the deploy (a session does it in Chrome; the owner is signed in to developer.sonos.com, 2026-12-18). (live check 2026-12-23: unreachable: developer.sonos.com is not an allowed Chrome domain for this run) (read 2026-12-31, https://developer.sonos.com/s/new-content-integration?applicationId=a6BPs000000qWNBMA2&page=testResults: the newest runs are the two Full Test Suites of 2026-11-19, both Failed; none since the switch to OAuth on 2026-12-18)

### Slice 395: Dino: recording a character shows and replaces only that character's quoted words ([slice](slices/395-dino-record-only-the-characters-words.md))
- [session] Windows head: record a page on the Dino Windows head with the switch off (`PartTakes.Enabled = false`) behaves as before (not run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 436: Dino: Sonos counts only real plays and shows new books within 5 minutes ([slice](slices/436-dino-sonos-real-plays-and-browse.md))
- [phone] **Device:** (retagged 2026-12-18 from `[owner]`; play on the S21's Sonos app, then read analytics) Whether Sonos sends `/timePlayed` reports to an anonymous (no-login) service: the docs are silent. After A4, a real play should show a `reported` row (`analytics-query`); if none arrive, Sonos plays show 0 rather than invented hours, and that result goes back to the owner as one question. (live check 2026-12-29: release not live)
- [cloud] After the release, a new store book shows in the Sonos browse within 5 minutes. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [session] Whether the 5-then-8 count came from the hour-long cache (not reproduced 2026-11-24). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 432: Dino: drop the unused PDF and Word libraries (PdfPig, OpenXml) from the Android and iOS apps ([slice](slices/432-dino-drop-pdf-word-libraries.md))
- [phone] The Dino TestFlight build launches and opens a book. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 453: Dino first-books picker: a cancelled or failed list load must not say "Connect to the internet" ([slice](slices/453-dino-first-books-cancelled-load-copy.md))
- [phone] With the network back after a failed load (offline or a server error), the first-books list reloads by itself. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] The same two checks on the iPhone (shared page, no iOS-only code). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 431: Dino: the story skill reports its steps to the agent board, with process keys ([slice](slices/431-dino-story-board-steps.md))
- [session] Item C: one real book run, read back with `get_item` on the board (steps, process keys, the owner-read wait). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 463: Dino: a small "quick" first-book package for slow internet, replaced by the full one in the background ([slice](slices/463-dino-quick-first-book-package-for-slow-internet.md))
- [phone] The slow-link switch judged after about 3 s on a real slow link, and the 404 fallback to standard (try `emu network speed edge`; the 2026-11-27 `umts` run never got past the store list). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] The real quick-then-standard swap, once quick packages are published. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [cloud] The iOS simulator first-books step on a slow link. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [session] The Windows VM first-books step throttled to 256 kbit/s. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] Ninjalog after release: `wait_shown` detail `getting_quick_file:*` appears. (live check 2026-12-25: unreachable: auto mode blocked the Ninjalog read with the repo token) (live check 2026-12-29: release not live)
- [session] `.maestro/dino/first-book-slow-link.yaml` no longer expects `[FirstBooks] landed-quick` (Slice 532, #1627: the live store lists no quick package; the flow passed twice on the tablet emulator proving only that the book lands after a stalled download): put the line back and rerun once quick packages are published (item 2). (live check 2026-12-26: unreachable: the flow no longer exists, removed with the first-book picker in 0da5b65e2) (live check 2026-12-29: release not live)
- [session] `high-res-swap-on-wifi` asserted nothing in the 2026-11-27 run: run `high-res-limited-then-wifi` first, with a live high-res pack. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 457: Dino Alexa: finds a book by any part of its name, lists every book, plays only what it can, and keeps favourites ([slice](slices/457-dino-alexa-find-list-favourites.md))
- [owner] **For the owner (Echo):** on your Echo: "Alexa, open Dino Books", then "yes", "no", "search", "goldylock", "the lion", "add this to my favourites", "play my favourites" | no link (a real Echo)
- [owner] **For the owner (Echo):** on your Echo: the end-of-story clip pacing by ear | no link (a real Echo)
- [owner] **For the owner (Echo):** on your Echo: saving a favourite mid-story ("Alexa, ask Dino Books to save this story") and the story carries on | no link (a real Echo)
- [owner] **For the owner (Echo):** on your Echo: "Alexa, repeat" and "Alexa, next" (a random other story, decision 17) during and after the clip; whether "Alexa, next story" without the skill name reaches the skill while audio plays (Amazon routes it, not the model) | no link (a real Echo)

### Slice 440: Dino: search on Sonos, "Stories" and "All languages" ([slice](slices/440-dino-sonos-search.md))
- [chrome] **For the owner (Sonos):** (a session does it in Chrome; the owner is signed in to developer.sonos.com, 2026-12-18) Portal versus hosted presentation map: the current docs.sonos.com add-search page sets the search categories and their strings in the portal (Search Capabilities, Localization Resources) and does not mention a hosted presentation map, so `site/dino/sonos/presentation-map.xml` may be unused. The owner does the portal steps in D2 and says whether mobile search shows both categories; if it does not, the hosted map is not enough on its own (a session does it in Chrome once the owner is signed in to developer.sonos.com). (live check 2026-12-23: unreachable: developer.sonos.com is not an allowed Chrome domain for this run)
- [chrome] **For the owner (Sonos):** (a session does it in Chrome; the owner is signed in to developer.sonos.com, 2026-12-18) the owner step in D2 (Search Capabilities categories "Stories" `stories` and "All languages" `all-languages`, Localization Resources and, if the portal has the field, the presentation map URL and version) in the Sonos Developer Portal, integration a6BPs000000qWNBMA2 (same case link as 436: https://developer.sonos.com/s/case/500Ps00001uDPr5IAG/sandbox-content-integration-463879-dino-book-reader-wasnt-added-on-add-to-sonos) (a session does it in Chrome once the owner is signed in to developer.sonos.com). (live check 2026-12-23: unreachable: developer.sonos.com is not an allowed Chrome domain for this run)
- [phone] **Device:** The sandbox check ("goat" in the S21 Sonos app: two English rows under Stories, the own-language matches under All languages; retagged 2026-12-18 from `[owner]`). (live check 2026-12-29: release not live)

### Slice 438: Dino: every Sonos home links once through the Dino app and saves its story language ([slice](slices/438-dino-sonos-link-story-language.md))
- [session] iOS simulator: the link opens `SonosLinkPage` and the Debug test-hook plist merge keeps the `dinoreader` scheme (review high #8). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] The S21 opens the link from the Sonos page and hands back. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (Sonos):** switch the Sonos integration's auth to AppLink once 438 merges | Sonos Developer Portal, integration a6BPs000000qWNBMA2 (same case link as 436: https://developer.sonos.com/s/case/500Ps00001uDPr5IAG/sandbox-content-integration-463879-dino-book-reader-wasnt-added-on-add-to-sonos) (a session does it in Chrome once the owner is signed in to developer.sonos.com; Slice 479 item C1 does it)~~ Done 2026-12-18 by a session (the portal calls it OAuth, with the link page as Redirect; Slice 479 item C1).

### Slice 436: Dino: Sonos counts only real plays and shows new books quickly ([slice](slices/436-dino-sonos-real-plays-and-browse.md))

### Slice 453: Dino first-books picker: a cancelled or failed list load must not say "Connect to the internet" ([slice](slices/453-dino-first-books-cancelled-load-copy.md))

### Slice 445: Dino: Microsoft Store trailer, Partner Center push and Play video link ([slice](slices/445-dino-microsoft-store-trailer-and-play-video-link.md))
- [cloud] After certification, the live Microsoft Store page for 9N9VHRLCZXN5 shows the 8 screenshots and the trailer (submission 1152921505702529774, in Certification 2026-11-28). Failed on 2026-12-23, follow-up in Slice 445. (live check 2026-12-29: release not live)

### Slice 433: Dino: new-look store screenshots, App Store previews, Play feature graphic ([slice](slices/433-dino-store-screenshots-video-play-appstore.md))
- [owner] **For the owner (native read):** a native read of the machine-drafted screenshot captions (14 languages other than English, `docs/store-listings/screenshots/captions.json`), live on Play since 2026-11-25.
- [session] **For the owner (native read):** Not an owner step yet (2026-12-18): the lines to check are in 13 languages the owner does not read, and Farsi has no App Store captions; only a native reader of each language can do it. A native read of the machine-drafted App Store preview video captions (13 languages other than English, `tools/dino/promo/store/preview-captions.json`; the new lines are cap3 "Record Grandma as the wolf", cap6 "Some books need a subscription" and endSub, taken from each listing title; zh cap1 is its own line). Uploaded 2026-11-25 to the unsubmitted App Store draft 1.136.5 (item 10), not live on the store until that version ships. (live check 2026-12-29: release not live)
- [chrome] The public Play page (https://play.google.com/store/apps/details?id=uk.sirous.dinoreader) shows the new phone set and feature graphic (pushed and read back through the API 2026-11-25; the public page can lag by hours). (live check 2026-12-23: unreachable: the public page shows a captioned phone set (captions say 15 languages), but its header shows a video, so the feature graphic cannot be seen there)
- [chrome] The live App Store page shows the new sets and previews once Apple approves 1.136.5 (WAITING_FOR_REVIEW, ASC API 2026-11-25). (live check 2026-12-23: unreachable: the public lookup API shows 1.149.1 live with 7 iPhone and 7 iPad screenshots; it does not list previews and apps.apple.com is not an allowed Chrome domain)

### Slice 444: Dino: iPhone Duo store screenshot set and Duo preview ([slice](slices/444-dino-iphone-duo-store-screenshots-and-preview.md))
- [session] **Emulator:** `store-screenshots.ps1 -App dino -Form phone` passed 2026-12-15 (151.0 s, 7 PNGs; Slice 595 item 9); the 7 pictures have not been viewed. (live check 2026-12-29: release not live)
- [phone] The record intro's row names now carry the line count: what TalkBack says on a speaker row is not heard on a device. (Slice 750 item 3, copied from the slice file; not run) (live check 2026-12-29: release not live)
- [owner] The record intro's row names now carry the line count: what VoiceOver says on a speaker row is not heard on an iPhone. (Slice 750 item 3, copied from the slice file; not run)
- [phone] The Android record flows were not re-run on a device after the row-name change. (Slice 750 item 3; not run) (live check 2026-12-29: release not live)
- [session] The restart after a dropped simulator service (PR #2500) and the restart after hanging screenshots in `ios-sim-duo-unfold.sh` are not proven on a Mac: local tests with stubs only. (Slice 750 item 3; not run) (live check 2026-12-29: release not live)
- [session] The open book's word colours (B8) were seen only by day on the iPhone Duo inner display: not at bedtime, not on an unfolded Android phone, not while a family recording plays. (Slice 750 item 3; not run) (live check 2026-12-29: release not live)

### Slice 434: Dino: Microsoft Store 1920 x 1080 shots and the landscape video ([slice](slices/434-dino-windows-store-shots-and-landscape-video.md))
- [session] The dino-onboarding mic step failed once on the VM 2026-11-24 (run2.log: "FAIL R on the voice step started no recording and showed no microphone-off state (waited 15 s)"); recheck on main. The store-shots check follows `dino-onboarding-skip` and no longer runs that step. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 420: Dino Windows checks after one shelf ([slice](slices/420-dino-windows-checks-after-one-shelf.md))
- [session] `needs-file/store-shot-phone` and `needs-file/store-shot-tablet` Maestro flows (tap on a book's dots by title) were not run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [cloud] iOS: a cover tap reads the book on the unlocked shelf. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)

### Slice 418: Dino one shelf with a lock ([slice](slices/418-dino-one-shelf-with-a-lock.md))
- [cloud] iOS on a simulator or device: the lock, the buying sheet and recording hold the clock. (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)
- [owner] **For the owner (native read):** native reads of the new and changed strings in 14 languages: `Lock_*`, `Onboarding_SkipStep`, `Onboarding_VoiceBody`, `Onboarding_ThatsYouBody`, `FirstRun_HelloBody`, `Gallery_ReorderHint`.

### Slice 413: Dino store name, subtitle and keywords in 14 languages ([slice](slices/413-dino-store-name-13-languages.md))
- [owner] **For the owner (native read):** native read of the new Dino name, subtitle, keyword field, Play short description and Microsoft search terms in `docs/store-listings/dino/<lang>.md`, one language at a time: ar, da, de, es, fa, fi, fr, ja, nb, nl, pt, ru, sv, zh (all machine drafts; Farsi has no App Store entry). The same texts are on the editable App Store version 1.133.1 (not submitted); Microsoft and Play are repo-only.

### Slice 403: Dino: foldable layouts ([slice](slices/403-dino-foldable-layouts.md))
- [session] **For the owner (real hardware):** Not an owner step yet (2026-12-18): the iPhone Duo part waits on something that does not exist yet (no simulator, no published sizes) and the Fold part needs a phone that may not be the owner's. The iPhone Duo on a simulator or device (no Duo in Xcode yet; Apple has published no pixel sizes, points or safe areas, 2026-11-16). The Fold8 and Ultra on a real device. (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** the 14 non-English translations of `Reading_TheEnd` and `Onboarding_LanguagesBodyShort` are machine-written, not checked by a native reader.

### Slice 398: Dino: the parents' Books tab after a lapse ([slice](slices/398-dino-locked-books-banner-and-offline-notice.md))
- [phone] **Device:** iOS simulator and Windows: the banner, the locked tile look and the offline notice (no Mac; the VM run was skipped at 3.2 GB free memory). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the 3-day offline rule on a real device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** true greyscale on the locked cover: the build is a grey veil (follow-up, needs per-platform image handling). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the reorder layer still lets locked books be dragged (drawn at 55% without veil or badge). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** the 14 non-English strings of this slice have had no native read.

### Slice 399: Dino: a "Books and buying" group in Settings ([slice](slices/399-dino-settings-books-and-buying.md))
- [phone] **Device:** iOS and Windows (rail Settings tab): the Books and buying group and its rows were not run (no Mac; the Windows VM was skipped at 3.2 GB free memory). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Restore from Settings on a store account that owns books (the emulator account owned none: `NothingFound`), and the request reaching a Store tab that was never opened or is already loaded on a real account. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** iOS and Windows: a subscription-only read with no listing (`BookPurchases.RefreshLastListedAsync`) cannot overwrite a stored subscription; read only on Android. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** the 14 non-English strings of this slice have had no native read.

### Slice 394: Dino: the store age chips ([slice](slices/394-dino-store-age-filter-crash-and-bands.md))
- [phone] **Device:** item 1, the crash fix with old-range data: tap the oldest chip on a build whose store still has a "9-12" chip, or check the crash store after the release (`Java.Lang.IllegalStateException` "already has a parent", Dino Android 1.129.2); the emulator run did not exercise that path. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** iOS and Windows store chip taps. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the Love from Seagull Island book (draft PR #1244) needs its band when it lands. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 400: Dino: the crashes first reported 2026-11-14/15 ([slice](slices/400-dino-crashes-2026-11-14.md))
- [phone] **Device:** iOS compile of the shared `StallGuardedRead.cs` change, and a Cancel during a first-book download on an iOS device or TestFlight build (same flow as `.maestro/dino/first-books-cancel-real-store.yaml`; only an Android flow exists): no Mac here. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (2026-12-14: the compile half is done, simulator run 48980839326 of 2026-12-12 built the iOS head at `74dff86` with #1240's `StallGuardedRead.cs` and passed; the Cancel check on iOS is still open, that run walked layouts only.) (live check 2026-12-29: release not live)

### Slice 397: Dino: the Store's subscription card in every state ([slice](slices/397-dino-subscription-card-states.md))
- [phone] **Device:** Windows head build of the Slice 397 changes (wide layout, Ctrl+R hint). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** layout of the card states on the emulator: no Maestro flow carries a `# layout-check` header, so only titles and log lines were checked. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Play on the S21 with Play's test cards: a second trial purchase on one account, the Grace and Fix payment paths. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real store purchases):** App Store (TestFlight) and Microsoft Store sandbox: a second trial purchase on one account, the Grace and Fix payment paths.
- [owner] **For the owner (native read):** the 14 non-English trial strings read by a native speaker.

### Slice 405: Dino back cover names per language ([slice](slices/405-dino-back-cover-names-per-language.md))
- [owner] **For the owner (TestFlight):** iOS simulator back cover in Farsi and Japanese (no Mac here; `.github/workflows/dinoreader-ios-sim.yml` is workflow_dispatch only and has no back-cover flow).
- [owner] **For the owner (native read):** native read of the spellings chosen without a store-card source: ar «الأخوان غريم»; Perrault, Southey and Andersen in ar, fa, ja, ru, zh; ru «Эзоп».

### Slice 396: Dino Restore and Redeem out of the Store foot ([slice](slices/396-dino-restore-and-redeem-out-of-the-store-foot.md))
- [owner] ~~**For the owner (TestFlight):** iOS compile and iOS run of the Store's first-line Restore link and the result message.~~ Done 2026-12-09: ran in production on iOS (`tap corner_store:restore`, 1 iOS session on 1.136.5 on 2026-12-06 plus 1 more tap on 2026-11-29; that session then ran audio_pack_download started and done), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.
- [phone] **Device:** Windows head run on the VM: Ctrl+R and the first-line layout. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Restore and Redeem on Play, on the S21 with a licence-tester account. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real store purchases):** Restore and Redeem on the App Store (TestFlight) and the Microsoft Store sandbox.
- [owner] **For the owner (native read):** native read of the 14 machine-translated strings.
- [phone] **Device:** screen reader announcement of the restore result (TalkBack, VoiceOver, Narrator). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 405: Dino back cover names per language ([slice](slices/405-dino-back-cover-names-per-language.md))
- [owner] **For the owner (TestFlight):** iOS simulator back cover in Farsi and Japanese (no Mac here; `dinoreader-ios-sim.yml` is workflow_dispatch only and has no back-cover flow).
- [owner] ~~**For the owner (native read):** native read of the spellings chosen without a store-card source: ar «الأخوان غريم»; Perrault, Southey and Andersen in ar, fa, ja, ru, zh; ru «Эзоп».~~ Struck 2026-12-18: the same line is listed twice (line 777 of this slice holds the identical native read); it is done once there.

### Slice 402: Dino App Store header and search-results pictures ([slice](slices/402-dino-app-store-creative-assets.md))
- [owner] **For the owner (TestFlight):** how the pictures look in App Store search on an iOS 27 device.
- [owner] **For the owner (TestFlight):** the German microphone prompt on a real iPhone.

### Slice 390: Dino iOS purchases on StoreKit 2 ([slice](slices/390-dino-ios-purchases-storekit-2.md))
- [owner] **For the owner (real store purchases; not a to-do for the sandbox Buy itself, the sandbox Buy was done by the user, 2026-11-15: "I tried the sandbox buy!"; never ask again):** not stated by the user and so still unverified: a subscription plan showing its real end date, and Restore purchases (also on a second install), on an iPhone with a TestFlight build.
- [session] **Device:** the macOS jobs prove the Swift XCFramework builds and the signed Release build links it (`dinoreader-ios.yml`, `dinoreader-ios-sim.yml`); the Worker's check of a real Apple JWS (the pinned Apple Root CA - G3 chain) has only run against a test chain. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 384: Dino subscription ([slice](slices/384-dino-subscription.md))
- [session] **Device:** iOS simulator subscription flow (`.maestro/dino/subscription.yaml`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] **Device:** Windows Hyper-V VM subscription flow. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Play licence-tester purchase on the S21 after the store setup. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (real store purchases):** Apple sandbox purchase on your iPhone after the store setup.~~ Struck 2026-12-18: already done; the notes say the owner subscribed on TestFlight on 2026-11-15 ("it worked") and cancelled through Manage subscription.
- [phone] **Device:** `store-products.mjs` request shapes: the Apple and Play runs went through live on 2026-11-15; the Microsoft shapes are still unverified. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** offline 3-day lock on a real device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (real store purchases):** restore on iOS.~~ Done 2026-12-09: ran in production on iOS (restore tapped in 2 iOS sessions on 1.136.5, 2026-11-29 and 2026-12-06), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.
- [phone] **Device:** the app's subscription card shows each plan's name, length and price before buying (Apple requires it in the app; not checked on a screen). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** the plans showing in the iOS app (sandbox/TestFlight) now that the products exist.~~ Ran in production 2026-12-09 and faulted: `fallback store:prices_missing` 86 rows in 81 iOS sessions (14 countries, 1.130.0 to 1.137.2, 2026-11-15..2026-12-06) and `fallback store:billing_error` 5 rows in 3 sessions (1.136.5, 2026-12-02..12-05); the fix is Slice 590.

### Slice 383: Dino: a book keeps reading when the phone is locked ([slice](slices/383-dino-reading-keeps-going-when-locked.md))
- [phone] **Device:** A long locked read (1 minute or more, three-little-pigs with its real Farsi pack on the S21 dev install; `KEYCODE_WAKEUP` before `open-book`): a silent beat's delay is not stalled by Doze. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** iOS TestFlight: a book plays to the end with the iPhone locked, the silent beat's delay runs, and `OnDisappearing` does not pause it on lock.~~ Merged 2026-12-18 into Slice 477's iPhone locked-read line (the same act on the phone; one check on the owner's page). The events do not prove it: no event says the phone was locked.
- [phone] **Device:** Another app in front with the screen on: the read goes on (no device run covers it). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 381: Dino: first-run tour placement under a tall status bar ([slice](slices/381-dino-tour-shifted-under-tall-status-bar.md))
- [phone] **Device:** The tall-cutout overlay was enabled for the Pixel-size run but not read back, so the 149 px status bar of the repro may not have been active. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The flow was not shown failing on the old build (without the fix). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Farsi (RTL) placement: whether the layer mirrors `Margin.Left` under RTL. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** iOS notch / Dynamic Island: the copies on their targets (simulator workflow or TestFlight).~~ Struck 2026-12-18: about the first-run corner tour, which the notes say was removed from the app; the top-of-screen check is covered by the first-run line for iPhones.
- [phone] **Device:** Small screenshots of the Child's shelf and Grown-ups stops with the copy over the real control. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 382: Dino reorder: held book wiggles, plain drag ([slice](slices/382-dino-reorder-held-book-wiggles-plain-drag.md))
- [owner] ~~**For the owner (TestFlight):** iOS pan (simulator or TestFlight): the scroll view waits for the cover's pan, no scroll before the drag, a tap on a cover still lifts.~~ Done 2026-12-09: ran in production on iOS (`tap corner_books:reorder`, 1 iOS session on 1.131.1, 2026-11-19), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.
- [phone] **Device:** The drag's drop slot: the Maestro flow only proves that a drag happens, not where the book lands. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Tap-lift a cover, then drag another cover: the new drag takes over the lift; look at it on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 386: Dino: the default-view-per-book flow fails on main ([slice](slices/386-dino-default-view-per-book-flow-fails.md))
- [phone] **Device:** no test-store book has carried `textInPictures` since Slice 350, so the device path of the Picture-only default (story.json `TextInPictures` -> `Story.Mode` -> `PictureTextPages.IsPictureOnly` -> `ModeSwitch`) is covered only by the `Story.Mode` unit tests (`TextInPicturesTests.cs`), not by any flow. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 387: Dino: the shelf title cut by the Grown-ups button ([slice](slices/387-dino-shelf-title-cut-by-grownups-button.md))
- [phone] **Device:** The title's seven taps open the developer switch while the short label sits above the full one at Opacity 0 (InputTransparent), on iOS and Windows; and on Windows the VM checks (`Find-UiaById 'GalleryTitle'`) find only the full label, so they miss a shelf whose title is Short or Hidden. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Farsi strings on the shelf header (title whole or shortened, never cut by the pill). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The iPhone shots (run 43657945195, 2026-11-15): 6.5" FAILS the check (title "My s…" with clear space before the pill; item 3); 6.9" produced no shots (Maestro `IOSDriverTimeoutException`, twice); iPad 13" failed at `ReadingBack` not found, the same step as wave 4 (Slice 291's open iPad frame). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 380: Dino Android: product details through the listener only ([slice](slices/380-dino-android-listener-only-details.md))
- [phone] **Device:** S21 with a Play internal-track build shows a price for every product and one `product details:` line per refresh (needs the next batched release). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 375: Dino: every picture in two sizes ([slice](slices/375-dino-two-picture-sizes.md))

- [session] **Device:** a real illustrator run using the small copy (the Good Enough run): small copy saved beside each candidate and no full-size read in the transcript. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] **Device:** parts B-D (merged #1113 on review and unit tests, no device run): a tablet on Wi-Fi gets a store book at standard size, then the high-res pack swaps in at the next cold start; a phone stays standard; on mobile data no hd download starts and one in flight is cancelled. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 362: Dino onboarding shows what Dino can do ([slice](slices/362-dino-onboarding-shows-what-dino-can-do.md))

- [owner] ~~**For the owner (TestFlight):** iOS is compile only; the microphone prompt needs a TestFlight run.~~ Done 2026-12-09: ran in production on iOS (`tap record_intro:record` 28 rows in 23 sessions, 11 countries, and `recording_made` 53 rows in 27 sessions, 11 countries; 1.128.1 to 1.136.5, 2026-11-14..2026-12-08; iOS refuses mic access without the purchase string, so recording at all shows it works), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.
- [phone] **Device:** WN2 and WN4 wide layouts, and right-to-left (Farsi N4c), on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Lion and X Marks demo pages: no such books in the test store. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** the 55 new strings are machine drafts and need a native read.
- [phone] **Device:** layout on the emulator flows: no `layout-check ok` line was printed. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 358: Dino Android no Buy button ([slice](slices/358-dino-android-no-buy-button.md))

- [phone] **Device:** iOS and Windows strips are only compiled, not run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** the translations of `Store_NotForSaleNow` are machine drafts.

### Slice 360: Dino play waits for Wi-Fi ([slice](slices/360-dino-play-waits-for-wifi.md))

- [phone] **Device:** book pulled mid-launch keeps its card until relaunch (check5 #1); a malformed listing entry gets no card (check5 #2). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** offline launch with a saved listing older than a newly published pack: no card until the next online launch refreshes the listing (check3 #1). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** no jank opening a book on a slow phone (the pack-folder listing on the UI thread in `ReadingPage.OnAppearing`, review #9). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iOS compile after the last fixes, and a TestFlight run of the cellular pack download and the reading-page states.
- [phone] **Device:** real airplane mode on a phone (the flows force offline by a Debug hook). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** add a language on mobile data only: every shelf book's pack for it downloads with no question. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 364: Slice 357 design pass ([slice](slices/364-server-errors-design-pass.md))

- [phone] **Device:** Windows head store page (Dino) on the VM (5.8 GB free, VM not started). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iOS compile and TestFlight.
- [owner] **For the owner (native read):** native reads of the 14 non-English languages (machine-drafted).
- [phone] **Device:** a list-load 402/404 shows a book-specific text (`ShowOffline` reuses `StoreText.ErrorMessage`): check whether the list endpoint can answer those. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 363: Dino grown-ups' gate card ([slice](slices/363-dino-windows-grownups-gate-card.md))

- [phone] **Device:** Windows head on the VM: `dino-gate`, G1/G2 screenshots against the mock, Esc, and the four changed VM checks (5.8 GB free, no VM run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the hold ring's touch area on the short card (check #9). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** landscape phones under 393 dp high. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Windows under about 470 wide and under 540 high. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the UIA AutomationId `GateCard` on WinUI. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 359: Dino: a drawn back-cover picture for every book ([slice](slices/359-dino-back-cover-picture.md))

- [owner] **For the owner (TestFlight):** iOS on a device (compile only).
- [phone] **Device:** Windows head run (compiled only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** tablet layout and the Batch 45 22/17 sp credit sizes (wait for the tablet slice, 234). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** long-language credits in the grown band on a narrow phone beyond fa/ar. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** older installed apps showing the picture page. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Good Enough's back cover (after its text-free redraw, Slice 350 part E, and its text rewrite). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 6: `layout-check` (the four back-cover flows carry no layout-check header). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 6: the Read again glyph on the back cover (screens show the play triangle; no flow asserts it). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 6: the tablet and Windows 360 card. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 6: Windows head build. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** item 6: iOS on a device.
- [phone] **Device:** item 6: the text-only view screenshot was not reviewed. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 6: the Farsi/Arabic author line wraps "Ashkan / Sirous" in the 300 card (check against BC3). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 355: Dino: a public web page listing every store book, free or paid, and the price ([slice](slices/355-dino-web-catalogue.md))
- [chrome] **Device:** Live `/books` and the workers.dev `/dino/books` after the batched release deploys: covers load, no third-party request, loading/Cancel/Retry work, and with the switch on the price shows only on paid books. (live check 2026-12-16, corrected by the feedback loop: curl GET of dino.elinsoft.co.uk/books answered 200 with no third-party host beyond the store links; the 404 from readthestupidtext.sirous.uk/dino/books is the expected answer, `/dino/books` is a workers.dev route only (`worker/CLAUDE.md` line 64), so the workers.dev URL was never tried; loading/Cancel/Retry and the price switch need a browser session, not run) (live check 2026-12-26: unreachable: the Claude in Chrome extension has no site access to dino.elinsoft.co.uk; the owner must allow that host in the extension's site access, then reload https://dino.elinsoft.co.uk/books)
- [owner] **For the owner (native read):** Native read of the 14 non-English translations of the page text.
- [cloud] **Check (Claude, by the live catalogue; not the owner's):** Switched-on check after the paid books store setup (Slice 346 Part D). (live check 2026-12-08: unreachable: no Claude Code cloud session in this headless run)

### Slice 356: Dino illustrator: faster and cheaper ([slice](slices/356-illustrator-faster-and-cheaper.md))
- [session] **Device:** after-numbers on a real page group of a book (seconds per picture, peak context, cache reads per picture against the Baseline table), taken on the next real illustrator run with `illustrator-usage.mjs`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Device:** a real send after the check-pass edit to `__setupPicture` (pictures validation, mark only after all checks, mark restored on REFUSED/MISSING); only the earlier version was live-sent on 2026-11-13. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 352: Dino: every screen, wizard step and button press is counted ([slice](slices/352-dino-screen-and-tap-events.md))
- [phone] **Device:** corner screen row and a speed `setting_changed` on a device (the flows do not open them). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the Windows VM: window-close flush and `app_backgrounded` (the `Destroying` path); the package builds since Slice 353. Harness gap (2026-11-13 VM run): no VM check closes the window and reads the usage events. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** the iOS simulator (none on this machine) and the `DidEnterBackground` flush.~~ Done 2026-12-09: ran in production on iOS (`app_backgrounded` 455 rows in 240 sessions, 23 countries, and `app_resumed` 194 rows in 110 sessions; 1.125.0 to 1.137.2, 2026-11-13..2026-12-09; the sessions received the flushed event), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.
- [session] **Device:** `tools/usage-sessions` against live data after release. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 351: Dino: every usage row says who and when, and audio failures say why ([slice](slices/351-dino-usage-context-and-audio-causes.md))
- [phone] **Device:** `premade_audio:no_pack` with a book id, on a book whose pack is not downloaded. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** the iOS run of the context fields and the new fallback reasons (iPhone or TestFlight).~~ Done 2026-12-09: ran in production on iOS (context fields filled on 11,615 of 11,636 iOS rows; 270 app_opened rows from 1.124.1 in 23 countries; the new premade_audio fallback reasons 45 rows in 23 sessions, 5 countries, 1.128.1 to 1.136.5, 2026-11-14..2026-12-08), no crash on that path; accepted under the owner's rule that code which ran in production is tested.
- [phone] **Device:** Windows head on the VM, including the animal clip copy failure reason. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** `.maestro/dino/usage-context.yaml` should set English first (the flow assumes an English UI). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 350: Dino: high-resolution pictures for a printed Amazon book ([slice](slices/350-dino-high-res-pictures.md))
- [session] **For the owner (console and account steps; Not an owner step yet (2026-12-18): waits on the high-resolution pictures that do not exist yet, afterwards a tool reads the run list; waits on your part D, so no runner takes it before then; afterwards read the CI run list):** the first real high-res push on `main` starts no `dino-store` run (needs part D, which needs your Chrome and Gemini account). (live check 2026-12-29: release not live)

### Slice 349: Dino: grown-ups corner status bar and clipped tab labels ([slice](slices/349-dino-corner-status-bar-and-tab-labels.md))
- [phone] **Device:** the `[StatusBar] ... darkIcons=False` log line was not seen in logcat (the flow passed without it). Failed on 2026-12-08, follow-up in Slice 349. (live check 2026-12-29: release not live)
- [phone] **Device:** Farsi screenshots were not inspected (the flow passed). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** tab labels at system font scale 1.3. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** iOS simulator or TestFlight corner screens (status bar and tabs).~~ Done 2026-12-09: ran in production on iOS (`tap *:tab_*` 185 rows in 62 sessions, 18 countries; 1.131.1, 1.136.0 and 1.136.5; 2026-11-19..2026-12-08), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.
- [phone] **Device:** Windows head title bar (VM not run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight; the warning arrives by email or in the upload's CI log, not the ASC read API):** item 4: the next TestFlight upload of Dino is accepted by App Store Connect with no missing purpose-string warning (ITMS-90683); if flagged, restore the three keys.~~ Done 2026-12-09: ran in production on iOS (release-dino run 48413222726 on main, 2026-12-09 21:48 UTC: `testflight-submit-dino` succeeded and its log has no `ITMS-` line; the microphone works on iOS per `recording_made` 53 rows in 27 sessions), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.

### Slice 346: Dino: four free books, the rest $0.99 each ([slice](slices/346-dino-paid-books.md))
- [phone] A Play test-account purchase and restore on the S21. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real store purchases):** an iOS StoreKit sandbox or TestFlight purchase and restore.
- [phone] **Device:** the Windows Store add-on on the VM. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** the switch-on store page against the real Worker. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real store purchases):** the Microsoft Store ID flow against a live store.
- [phone] **Device:** Part E on a device (merged #1120 on review and unit tests): on a Windows, Android and iOS paid row, the store row's wait and Cancel hold until the run ends, and a 403 `purchase-not-valid` after a real purchase is retried on the 3-30 s schedule (about 84 s) instead of showing "Try again" at once; a refused paid download reaches analytics as `download_refused` / `purchase_not_valid`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 340: Listening page: Mid-book speed change on a phone ([slice](slices/340-mid-book-speed-change-on-a-phone.md))
- [phone] **Device:** Fix 1 on a device: Settings > Reading speed slider runs 0.8x-1.2x with the left label "0.8x", on Android, iOS and the Windows head, and a book reads at 0.8x at the low end. Android phone emulator, 2026-11-09: `settings-reading-speed-row.yaml` passed and shows "0.8x · slow"; iOS (**You**, no Mac), Windows and the 0.8x reading are still open. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 322: Dino's silent beats pause when the screen locks ([slice](slices/322-dino-beat-pauses-on-screen-lock.md))
- [owner] ~~**For the owner (TestFlight):** iOS (no Mac): the same `Window.Stopped`/`Resumed` handlers, not run.~~ Done 2026-12-09: ran in production on iOS (`app_backgrounded` and `app_resumed` 649 rows in 242 sessions, 23 countries, from 1.125.0), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.
- [phone] **Device:** Edge cases reverted after the second strike: a window re-subscribe while an event fact is newer than the platform read, and a null `Platform.CurrentActivity`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Harness flake risk (`reviews/s322-check-final3.md` #1-#3): the screen cycle could sleep the display during the flow's final launch/assert or setup waits. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 321: Reorder layer back to the mock on Windows ([slice](slices/321-reorder-layer-per-mock.md))
- [phone] **Device:** The tablet AVD (`dino-tablet-upright-shelf`): the layer uses the shelf's grid, hint aligned with its left edge, also beside the grown-ups' rail. (live check 2026-12-08: unreachable: no flow asserts the reorder layer's grid or hint alignment (`dino-tablet-upright-shelf` and `shelf-reorder` do not); the flow need is recorded in Slice 321) (live check 2026-12-29: release not live)
- [phone] **Device:** Phone portrait: 3 across, 14 dp sides, 27 dp row gap (no flow asserts the measurements). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Windows VM with 6 or more books (only 2 books were used; 2026-11-13 VM run: still 2 books, `dino-reorder` passed, no 6-book + resize check exists), and a window resize while the layer is open (columns change, no layout cycle). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** A narrow Windows window after recheck fix 1. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The 30 px versus 40 px inset on Windows (an assertion that agrees with the screenshot). 2026-11-13 VM run: `dino-reorder` logged 30 px against the mock's 40, with 0 layout-cycle lines, but no assertion. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** iOS phone/tablet: the same shared MAUI code; no Mac, not run.~~ Done 2026-12-09: ran in production on iOS (`tap corner_books:reorder`, 1 iOS session on 1.131.1, 2026-11-19, after Slice 321 shipped), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.

### Slice 325: Dino every page in the 2026-11-08 design, parts A-F ([slice](slices/325-dino-2026-11-08-redesign.md))
- [phone] **Device:** No `layout-check ok` line was printed for any onboarding or intro flow. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iOS on a device (34 pt home bar, 59 pt island inset) for the first run and intro.
- [phone] **Device:** Windows intro Left from the languages step may drop unsaved ticks (check6 #4, unconfirmed). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** 14 machine-drafted translations of the new first-run strings need native review (parts A-C add `Store_OnShelf` and `Settings_GroupComputer`).
- [owner] **For the owner (TestFlight):** iOS on a real iPhone 8 and an iPhone 17 Pro Max (Dynamic Island, home bar, landscape flip) for the corner tabs and kids' shelf (parts A-C).
- [phone] **Device (the S21 by script and the tablet AVD; not the owner's):** The Samsung three-button bar on the S21 (frame P5 is an assumed size). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (real hardware):** a real tablet in both orientations (the S21 and the tablet AVD cannot cover it).
- [phone] **Device:** Arabic and Persian first-run and corner layouts on a device (parts A-C). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Contact sheet for the new shots: the onboarding flow names shot-OL1-language and shot-OTL1-language but takes neither (no manifest row); O1 / O1-8 and O6 / O6-8 may be the same image if the 375 x 667 resize does not take effect between captures; the intro flow header says O9 where the frame is OT9 (comment only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 323: Dino shelf titles follow the story language picked on the shelf ([slice](slices/323-dino-shelf-titles-follow-story-language.md))
- [owner] **For the owner (TestFlight):** iOS has no scripted run: the shelf title font for a Farsi title (Vazirmatn) on a tile and in the book sheet.
- [owner] ~~**For the owner (TestFlight):** On the iPhone (TestFlight): picking فارسی on the shelf retitles "Good Enough" and "The Three Little Pigs".~~ Done 2026-12-09: ran in production on iOS (`story_language_switched` 52 rows in 24 sessions, 7 countries, 2026-11-14..2026-12-08, of which fa 15 rows on 1.133.1 and 1.136.5), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.

### Slice 324: Dino reads at 1x by default ([slice](slices/324-dino-default-speed-1x.md))
- [owner] **For the owner (TestFlight):** iOS: a fresh Dino install shows 1x on the Reading speed page and a pre-made clip plays at normal speed.

### Slice 318: Dino: the /stats page on phones and tablets ([slice](slices/318-dino-stats-phone-tablet.md))
- [phone] **Device:** Both orientations on the live /stats page on the S21 and the tablet AVD (touch, notch spacing, Filters sheet focus, the side panel in landscape). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [chrome] **Check (Claude in Chrome on the live page; not the owner's):** The live page against real D1 data (the Worker deployed 2026-11-08 and serves the new layouts; the real-data look is not checked). (live check 2026-12-26: unreachable: the Claude in Chrome extension has no site access to dino.elinsoft.co.uk; the owner must allow that host in the extension's site access, then reload https://dino.elinsoft.co.uk/stats)
- [phone] **Device:** Screenshots of the page side by side with the mock frames 200-204 (not compared; `tools/stats-page-check/check.mjs` checks the values only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 313: Dino: a shelf book's text and its sound always match ([slice](slices/313-dino-book-text-and-sound-in-step.md))
- [phone] **Device (the S21 by script; not the owner's):** The user's phone: Freddy in English and Farsi after updating to the release with this slice (Dino 1.116.0 or later): new text, and sound plays. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** iPhone: the same path.~~ Ran in production 2026-12-09 and faulted: `book_update` 115 rows in 29 sessions, 11 countries (1.136.0 and 1.136.5, 2026-11-22..2026-12-09): staged 55, updated 59, failed 1 (`failed:17:18`, French UI, shelf, 1.136.5), no crash; the fix is Slice 591.
- [phone] **Device:** Windows head: the same path. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 287: Dino: a public usage dashboard at dinoreader.sirous.uk/stats ([slice](slices/287-dino-usage-dashboard.md))
- [chrome] **Check (Claude in Chrome against the mock; not the owner's):** The page side by side with mock frame 200 at 1280 (the mock's `support.js` is not in the repo, so it could not be rendered). (live check 2026-12-26: unreachable: the Claude in Chrome extension has no site access to dino.elinsoft.co.uk)

### Slice 282: Dino: an Alexa kid skill that reads the store books ([slice](slices/282-dino-alexa-kid-skill.md))
- [owner] **For the owner (Echo):** Everything on a real Echo: open, list, read, pause, resume after a minute, next, stop.
- [owner] ~~**For the owner (Echo):** A real signed Alexa request passing verification live.~~ Struck 2026-12-18: covered by the line "Everything on a real Echo" (line 984); the owner's Echo test of 2026-11-26 opened the skill and listed books, which needs the check to pass.

### Slice 289: Dino: count Sonos plays on the server ([slice](slices/289-dino-count-sonos-plays.md))
- [phone] **Device:** A live Sonos play on the S21's Sonos app counts exactly one row, once the Sonos sandbox (Slice 283) works (retagged 2026-12-18 from `[owner]`). (live check 2026-12-29: release not live)

### Slice 305: Dino package cleanup ([slice](slices/305-dino-package-cleanup-ml-kit-and-sherpa.md))
- [owner] ~~**For the owner (TestFlight):** TestFlight look of Dino.~~ Done 2026-12-09: ran in production on iOS (app_opened, book_opened and read_started 1,398 rows in 278 sessions, 23 countries, 1.118.0 to 1.137.2, 2026-11-08..2026-12-09; read_voice premade 276 rows in 111 sessions), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.

### Slice 299: Slice 261 leftovers ([slice](slices/299-slice-261-leftovers.md))
- [phone] **Device:** First-run picker and Cancel during the list load on emulator and iOS (item 2 follow-up: a cancelled load shows the "Connect to the internet" copy; a distinct copy needs new strings in every language). (live check 2026-12-08: unreachable: no hook or flow stalls the first-books list call, so Cancel during the list load cannot be scripted (Slice 453 follow-up 4)) (live check 2026-12-29: release not live)

### Slice 298: Slice 264 gallery reorder follow-ups ([slice](slices/298-slice-264-gallery-reorder-follow-ups.md))
- [phone] **Device:** Real drag in both drop event orders (Drop then DropCompleted, and the reverse) on Android, iOS and the Windows head. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** A 1 s hold, and a scroll that cancels the hold, on Android, iOS and the Windows head. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Hold release after a relayout (rotation) on Android, iOS and the Windows head. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 288: Dino: the app counts listens (30 s or more) and real listening time ([slice](slices/288-dino-listens-and-listening-time.md))
- [phone] **Device:** The same flow on the Windows head. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 286: Dino: record your voice in each story language, and hear it when reading in that language ([slice](slices/286-dino-recordings-per-story-language.md))
- [owner] **For the owner (TestFlight):** iPhone: the record-per-language flow.
- [phone] **Device:** Windows head on a real screen: centring of the record intro on a wide window. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (Farsi; the English half is Claude's read of a device screenshot):** The Farsi and English language-name strings and the Record_LanguageUnavailable / Record_LanguageRetry translations, read by the user.
- [phone] **Device:** Emulator store audio had to be seeded because the store was unreachable in the test setup, so the real download path was not covered. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 290: the reading page's sound line as a pill ([slice](slices/290-dino-reading-sound-pill.md))
- [phone] **Device:** Every pill state on a device against frames 197-199 (lilac Getting pill with the language name, Wi-Fi, Preparing, no sound) and the medium weight. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The pill's accessibility text: no `ReadingAudioStatus` node appeared in uiautomator dumps during the language flow (part B). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** A Farsi pill whose text wraps (label right-aligned, icon still left). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The pill's UIA name on the Windows head (VM). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 285: Dino: changing the app language fetches the books' sound in that language ([slice](slices/285-dino-language-change-fetches-book-audio.md))
- [owner] ~~**For the owner (TestFlight):** iPhone: switch the app language, open a store book, press Play. Sound should play in the new language with no relaunch.~~ Done 2026-12-09: ran in production on iOS (`setting_changed app_language` in 1 iOS session on 1.136.5, 2026-12-02; `read_stopped:language_changed` 13 times in 10 sessions, 4 countries, each followed by a premade read), no crash or fallback on that path apart from 1 `premade_audio:text_mismatch`; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.
- [phone] **Device:** Windows head: the same. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 283: Dino: a Sonos music service for the store books ([slice](slices/283-dino-sonos-music-service.md))
- [chrome] **Device:** Live `POST /sonos` after the Worker deploy: getMetadata root lists the languages, getMediaURI returns the track URL. (live check 2026-12-12: unreachable: without a linked Sonos home the live `getMetadata root` answers fault `Client.AuthTokenExpired` "Link this Sonos home through the Dino app"; no link token is held by the session)
- [chrome] **Device:** A cold `/sonos` call from a far colo under 1.5 s (EWR first calls 1.6-2.1 s on 2026-11-19). (live check 2026-12-12: unreachable: needs a linked Sonos home token (unlinked calls stop at the link fault in 0.07 s) and a far-colo client)

### Slice 279: Dino: recording your own voice, one intro page, then per character or whole page ([slice](slices/279-dino-recording-flow.md))
- [owner] ~~**For the owner (TestFlight):** iPhone: layout and recording.~~ Done 2026-12-09: ran in production on iOS (`tap record:record or stop` and `recording_made` 53 rows in 27 sessions, 11 countries, 1.131.1 to 1.136.5, 2026-11-15..2026-12-08), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested. The look itself has no event.
- [owner] **For the owner (Windows PC):** A real microphone recording on Windows (the VM has none; R opens Windows' microphone consent prompt). (2026-12-06 VM run: the Record flow, S skip, Esc back and the R key path pass in `dino-record`; the app shows its own "Microphone is off" alert there.)
- [phone] **Device:** Backup merge with a whole-page clip and a piece clip on the same page, and orphan files after a same-key restore. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Intro freeze on a long book: not measured. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 280: Dino: Farsi speaker first, joined at translation time ([slice](slices/280-dino-farsi-speaker-first-at-translation.md))
- [phone] **Device (the S21 by script; not the owner's):** On a real phone: the live fa pack after the upload. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 278: Dino: store books only, parts A and B ([slice](slices/278-dino-store-books-only.md))
- [owner] **For the owner (real hardware):** Part B: the mobile-data prompt (`ShelfAudioAsk`) on a real cellular-only phone.
- [phone] **Device:** Part B: the beat pausing on screen lock (no scripted flow). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: a Release build downloads no voice pack. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** No flow asserts the "Get more books" text or that the Add pill is gone. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The A3 cleanup has no device check: no Debug hook seeds an own book, so deleting an own book on a real install is untried. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 274: Dino iPhone crash after leaving the grown-ups pages ([slice](slices/274-dino-ios-crash-after-leaving-parent-page.md))
- [phone] **Device:** Android emulator: drag and release the reading-speed slider, and open the Language page; both behave as before (the builder moved the slider's Unloaded handler onto a wrapper and made `LanguagePage.WhenLoadedAsync` wait on RootPage; added by the feedback loop of 2026-11-06). (live check 2026-12-08: unreachable: no flow drags the reading-speed slider; the flow need is recorded in Slice 274) (live check 2026-12-29: release not live)

### Slice 270: Dino iPhone crash, player disposed in its finished callback ([slice](slices/270-dino-ios-player-disposed-in-finished-callback.md))
- [phone] **Device:** Windows clip hand-off: no VM check plays audio clips (a harness gap). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** A parent's recording that ends while paused waits for Resume (`_recordingEndedWhilePaused` in `ReadingSession.cs`): the logic is unit-tested now (Slice 271, `ReadingPauseStateTests`); the device flow is still owed. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 235: Dino on Windows, part C ([slice](slices/235-dino-windows-window.md))
- [phone] **Device:** Reorder mode on Windows keeps phone padding (review high 6). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (Windows PC):** Real mouse hover on a real PC. (2026-12-06 VM run: a hovered book lifts, `dino-desktop-polish` passed; tooltip text is not checked by any script.)

### Slice 268: Dino: remove "Show original text" from grown-up mode ([slice](slices/268-dino-remove-show-original-text.md))
- [phone] **Device:** A book saved with the old flag on, read on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 267: Dino bugs: books on the shelf keep the old voice; the first-run buttons overlap ([slice](slices/267-dino-old-voice-and-wizard-buttons.md))
- [phone] **Device (the S21 by adb; not the owner's):** The S21's own state (a state check, not the owner's phone): the installed app version, `dino.books.lastupdatecheck`, whether `audio-packs/<book>/` exists; the cause is from code and the emulator reproduction, not from a phone. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The upgrade-from-previous-release path (previous build, then install over it) is not scripted. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The layout check at font 1.0 and in landscape on every wizard and first-run screen: only the Record step at font 1.3 has a flow. On an emulator without a microphone the Record step may hide Try it. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 264: Dino: grown-ups reorder the shelf ([slice](slices/264-dino-gallery-reorder-mode.md))
- [phone] **Device:** The 6-book 1,2,5,3,4,6 example on a device (unit-tested only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 262: Dino: adding a second language downloads the shelf books' audio in it ([slice](slices/262-dino-side-language-downloads-book-audio.md))
- [owner] ~~**For the owner (TestFlight):** iOS run of the shelf-audio card and runner (compiles in CI only).~~ Done 2026-12-09: ran in production on iOS (`audio_pack_download` started and done 394 rows in 115 sessions, 23 countries, from 1.104.0, 2026-11-05..2026-12-09, 1 `failed:network` in total), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.
- [phone] **Device:** Kill-and-resume and offline mid-download on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (real hardware):** The mobile-data rule ("Download now" only) on a real phone.~~ Struck 2026-12-18: the same check as the mobile-data prompt line (`ShelfAudioAsk`, line 1034), and the notes say the "Download now" question was removed later; done once there.
- [phone] **Device:** The intro languages step path on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 261: Dino: no starter books in the app; a first-run book picker ([slice](slices/261-dino-no-starters-first-run-book-picker.md))
- [phone] **Device:** Upgrade from the current release APK keeps the four books (the release signature differs from Debug). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The roughly 45 older flows were not all rerun (open-book, back-cover, premade-audio-plays, store-tags and grown-ups-button passed). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The covers row on the download wait and the intro caption were not checked by eye. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 260: Dino: tags on store books (Hot, Popular, Recommended, New) ([slice](slices/260-dino-store-tags.md))
- [phone] **Device:** Badge look at 130-200% system font size and the slim (sideways) store card with a tagged book (extra badge row vs title and cover centre). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (Farsi; the English half is Claude's read of a device screenshot):** The Store_Tag_* labels in English and Farsi read by the user.
- [phone] **Device:** Badge text after an app-language switch with the store page open (review high 3, not confirmed). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 250: Dino usage: playback events and a session id new on every cold start ([slice](slices/250-dino-playback-events-and-session-id.md))
- [phone] **Device:** `seq` on a device (the Debug line has no `seq`; unit-tested only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 249: Dino: "Report a problem" in the grown-ups' corner ([slice](slices/249-dino-report-a-problem.md))
- [phone] **Device:** The rolling file on a device (the device run read the lines from logcat). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 256: Dino: `dump-sentences` works for picture books (Good Enough) ([slice](slices/256-good-enough-sentence-dump.md))
- [phone] **Device:** The dump index matches the app's sentence index on a device during premade-audio playback (Slice 246 C). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 255: Dino: real animal recordings instead of voiced animal sound words ([slice](slices/255-dino-real-animal-sounds.md))
- [phone] **Device:** Farsi clip on a device (the device run's `lang=fa` launch may not have been applied to the running app). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 257: Dino: a quote after "said Mouse." is the Mouse's, not the Lion's ([slice](slices/257-lion-and-mouse-speaker.md))
- [phone] **Device:** On a device, Lion and the Mouse reads the Mouse's line ("I didn't mean to wake you up. ...") in the Mouse's voice (no device run: pure Core logic, covered by the unit tests). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 248: Dino iOS: leaving a book stops its read, and a new book never drives the old one's voice ([slice](slices/248-dino-stop-read-on-leave-ios.md))
- [owner] ~~**For the owner (TestFlight):** iOS (TestFlight build after the merge): play a book, tap Back: the voice stops. Open another book: its button shows Play; Play reads that book. Swipe back from a playing book: the voice stops.~~ Done 2026-12-09: ran in production on iOS (`book_left` 285 rows in 99 sessions, 18 countries, and `read_stopped:left_book` 149 rows in 68 sessions; 1.112.0 to 1.136.13, 2026-11-07..2026-12-09; 112 of 122 book_left events during a read were followed by read_stopped, none shows reading going on), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.

### Slice 235: Dino on Windows, parts A and B ([slice](slices/235-dino-windows-window.md))
- [owner] **For the owner (Windows PC):** Part B on a real PC: title bar height and tooltips on a hovering mouse. (2026-12-06 VM run, `Invoke-DesktopTest.ps1 -App dino`, 12/12 checks passed: PreviewKeyDown with nothing focused, the Space hold with key repeats and the title bar colour pass on the VM.)
- [phone] **Device:** Why Right takes about 2 s after a read starts on the VM (speech start busy on the UI thread?), and whether a real PC has the same delay. 2026-11-13 VM run: did not reproduce (Right 446 ms, Space 460 ms); a real PC is still unchecked. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Esc on the language page / cast picker through the new back path; held Esc on Settings/Language/Cast/Record pops exactly one page; the gate hold ending on Alt-Tab; title bar colour after the intro and the gate close. 2026-11-13 VM run: Record Esc popped exactly one page; the language page, cast picker and Settings are not covered; title bar ink in the corner and back to cream confirmed, tone after the intro and after the gate close unchecked. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Tab then Enter on "Back to story". (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] **VM:** Opening at 1100 x 760 on a screen larger than 1024 x 768: the VM screen is 1024 x 768 (2026-12-06 run reopened at 944 x 650), but `Set-ScreenResolution` in `tools/desktop-vm/checks/_lib.ps1` can raise it; a check that sets 1280 x 1024, starts fresh and asserts 1100 x 760 runs it there. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] **Device:** 150% scaling and the unit of `PreferredMinimumWidth/Height`. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Title bar height and colour by eye (the VM run `Invoke-DesktopTest.ps1 -App dino` covers the title bar colour; retagged from the Windows PC owner group 2026-12-10, Slice 519). (live check 2026-12-29: release not live)

### Slice 234: Dino tablet held upright, parts A-C ([slice](slices/234-dino-tablet-portrait.md))
- [phone] **Device:** Part C: Record, Cast with the picker, the editor (keyboard down and up), Store and Backup against frames 142-146 by eye (no screenshots; no script reaches those screens with a screenshot step). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** RecordFixedRows / EditorFixedRows on the tablet AVD. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part C: Cast picker on a short window or with the keyboard. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: cards, corner and Settings against frames 136-141 by eye (the flows take no screenshots). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] ~~Part B: a drifting finger on the gate hold.~~ Done on the S21 2026-12-18: a 3.5 s hold drifting 14 px shows the sum question; a hold lifted after 1 s shows none. Observed: a hold drifting about 700 px outside the ring still shows the question. (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: a short tablet window (cards cap and scroll). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part A: stacked reading page against frames 134, 135 and 150 by eye (no screenshot taken). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part A: shelf spacing and header against frame 133. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part A: picture only, upright. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** TalkBack order, parts A-C. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 246: Dino store books read with pre-made audio ([slice](slices/246-dino-store-books-premade-audio.md))
- [session] **Device:** The piper-fa baseline render, on a PC that has the `piper-fa` pack and `sherpa_onnx` installed. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Device:** `build-audio` was run on real folders only by the pack run; the zips were not opened. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [x] ~~[owner] **For the owner (TestFlight):** iPhone: pre-made audio rate and playback, and a real store download fetching live packs.~~ Done: tested in production 2026-12-09, real iPhone users on 1.136.5 read store books with pre-made audio (owner, 2026-12-09: "if the code ran in production, it is already tested"). The fallbacks production showed are planned as Slice 572 ([slice](slices/572-dino-premade-audio-fallbacks-in-production.md)).

### Slice 244: Dino iOS crashes ([slice](slices/244-dino-ios-crashes-2026-11-01.md))
- [phone] **Device:** The audio-backed flow `ios-read-audio.yaml` passes reliably on main: two runs on main failed for harness reasons, no app crash (43649148563 StoryTile 60 s wait timed out after skip-first-run; 43650858536 Maestro `XCUITestServerError` Unreachable); the branch run 43646782384 passed. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [x] ~~[owner] **For the owner (TestFlight):** The iPhone 8 run (the user's): read Farsi Three Little Pigs, Back mid-sentence, re-read, background, 3 times.~~ Done: tested in production 2026-12-09, real iPhone users on 1.136.5 read, left and re-read books (owner, 2026-12-09: "if the code ran in production, it is already tested"). The 2 unclean exits production showed are planned as Slice 571 ([slice](slices/571-dino-ios-foreground-deaths-no-stack.md)).
- [phone] **Device:** The window size on a real phone. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The first `dinoreader-ios-sim` run: MAUI `AutomationId` to `accessibilityIdentifier`, the "Open in" prompt for dino-test:// links is tapped (prompt text, timing, locale), the `.ips` file naming, the Jetsam `largestProcess` field. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 239: Dino store book without an app build ([slice](slices/239-dino-store-book-without-app-build.md))
- [phone] **Device:** A translated title for a newly added store book on an installed app, with no app update. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 232 parts A-E: Dino landscape reading screen, shelf, Record, Cast, page text editor, intro, gate and first run ([slice](slices/232-dino-landscape-every-screen.md))
- [phone] **Device:** Part E: screenshots against frames 121, 122, 123, 130 (the flows take none), including check 3 (gate keys uneven in tall rows) and check 4 (long language names in 3 columns). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Part E: the gate sum step sideways. S21 2026-12-18: all six answer keys fully on screen and the same size, right answer opens the grown-ups corner: PASS. FAIL: the Cancel button is clipped at the bottom of the card (50 px tall, 131 px in the hold step). Not seen: any 'wrong' text within 2 s after a wrong answer (a new sum did appear). (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iPhone: Part E layouts.
- [phone] **Device:** Part E: TalkBack order. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part D: screenshots against frames 117, 118, 124, 128 by eye. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part D: TalkBack order in two panes. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part D: the hosted pane's right edge inset on a notch phone. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: the same book stays in view after rotating a shelf with more than 4 books (the emulator shelf has 4, all on screen). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: tablet landscape and portrait on the tablet AVD. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: notch inset doubling with `SafeAreaEdges` (high 10). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: a 360 dp-tall phone, the card and Remove fit. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: rotating with the sheet open during a Remove confirmation. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Part B: TalkBack order in the rail. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Part C: screenshots of each landscape state against frames 116, 119, 120, 129. S21 2026-12-18 with The Three Little Pigs: Record page in landscape FAIL: it shows the portrait stack (Done top right, wide words card, Skip / Record below), the picture only as a blurred border, words cut off; not picture left / words middle / buttons right. Recording kept running through a rotation (0:11 then 0:15): PASS. The book options sheet's last row is cut off in landscape. Cast page and page text editor with keyboard: NOT REACHED. (live check 2026-12-29: release not live)
- [phone] **Device:** Part C: a tablet with the keyboard up counts as a phone (short side under 600) and shows the thumbnail. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iPhone: Part C landscape.
- [phone] **Device:** Part C: skipped lows: Cast rotation stops a playing sample, layout jump on focus, 3:4 picture column. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Tablet landscape (no tablet AVD): the controls row under the card and its left edge. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** VoiceOver / TalkBack order in landscape. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device (Claude compares a device screenshot with the mock; not the owner's):** Picture-only chip placement against frame 114 (the user's eye). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** A window 600-700 dp on the short side choosing rail versus row. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Portrait reading unchanged on iOS, Windows and tablets after `TransportRow`'s base class changed to `StackLayout` (shown only by two Android emulator flows). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device (Claude compares a device screenshot with the mock; not the owner's):** Phone side margins (about 14 dp, mock 34/26) and tablet frame 127's title against the mock (the user's eye). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 230: Dino: say plainly that recordings stay on the phone, and restore brings them back ([slice](slices/230-dino-recordings-copy-and-restore-merge.md))
- [owner] **For the owner (Farsi):** Read the new Record/Backup strings in Farsi (right to left).

### Slice 229: Dino Done/Continue button on every grown-up page ([slice](slices/229-dino-subpage-done-button.md))
- [phone] **Device:** Page editor header over the crop stage (44 dp pill vs 38). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 237: Dino back cover (credits page) ([slice](slices/237-dino-back-cover-credits.md))
- [phone] **Device:** Landscape layout of the back cover. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Farsi right-to-left back cover and Persian digits. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Old installed app reading the page aloud without breaking. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iPhone: the back cover page.
- [phone] **Device:** Credit-line wrapping in long languages on a narrow phone (estimated, not measured). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 228: Dino grown-ups' corner clarity ([slice](slices/228-dino-grownups-corner-clarity.md))
- [phone] **Device:** Corner tiles and title truncation on a small phone and on a tablet. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (Farsi):** The Farsi strings of the grown-ups' corner, read by the user.
- [phone] **Device:** The intro read's return being cancelled by Play/pause, skip or a page turn (the emulator recheck tapped the page surface, which is not one of those). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The 48 dp close button on a device (changed after the last emulator run; check pass only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 231: Dino Record page shows the page's words ([slice](slices/231-dino-record-page-shows-words.md))
- [phone] **Device:** An RTL/Farsi book on the Record page. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 226: Dino Settings rows and page text ([slice](slices/226-dino-settings-rows-review-leftovers.md))
- [phone] **Device:** TalkBack / VoiceOver hearing each reading page once. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** iOS: a settings row with the button text left null keeps its height and look, and `settings-reading-speed-row.yaml` on iOS needs an in-app back step instead of `- back` ([slice](slices/226-dino-settings-rows-review-leftovers.md)).

### Slice 203: Dino on the Microsoft Store: turn on automatic submissions and link it ([slice](slices/203-dino-microsoft-store-live.md))

### Slice 197: dino download now tap dropped ([slice](slices/197-dino-download-now-tap-dropped.md))
- [phone] **Device:** Slice 197 (PR #583): no stale "Downloading" status after the download ends; notification Cancel mid-download then nothing restarts; iOS TestFlight ... [full text](notes/2026-10-30-outstanding-detail.md#o016) ([slice](slices/197-dino-download-now-tap-dropped.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 196: dino default view per book ([slice](slices/196-dino-default-view-per-book.md))
- [phone] **Device:** Slice 196 (PR #575): Good Enough pages 8 and 10 by eye; landscape layout; ... [full text](notes/2026-10-30-outstanding-detail.md#o008) ([slice](slices/196-dino-default-view-per-book.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 192: dino store credits in every language ([slice](slices/192-dino-store-credits-in-every-language.md))
- [session] **Device:** Slice 192 (PR #582): live `meta.json` refreshed (all 15 books in `/api/stories` carry `creditsByLanguage`, checked 2026-10-30); ... [full text](notes/2026-10-30-outstanding-detail.md#o012) ([slice](slices/192-dino-store-credits-in-every-language.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 181: dino books update from store ([slice](slices/181-dino-books-update-from-store.md))
- [phone] **Device:** Slice 181 (PR #543): a recording carried over a swap; a store-downloaded book with edited text getting an update; a crash during the apply itself ... [full text](notes/2026-10-30-outstanding-detail.md#o005) ([slice](slices/181-dino-books-update-from-store.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 173: dino kid story languages ([slice](slices/173-dino-kid-story-languages.md))
- [owner] **For the owner (real hardware):** Slice 173 (PR #525): mobile-data "Wait for Wi-Fi / Download now" prompt not seen (emulator has Wi-Fi); a persisted no-pack language ... [full text](notes/2026-10-30-outstanding-detail.md#o021) ([slice](slices/173-dino-kid-story-languages.md))

### Slice 171: dino text card shows whole page ([slice](slices/171-dino-text-card-shows-whole-page.md))
- [owner] **For the owner (TestFlight):** iPhone: the line reader and the card's scroll for English and Farsi text.

### Slice 159: dino everything in my language ([slice](slices/159-dino-everything-in-my-language.md))
- [owner] **For the owner (Farsi; the English half is Claude's read of a device screenshot):** Read the ShippedTitles and the 7 new resx keys in English and Farsi.

### Slice 157: Dino: book content and the book builder out of the test project ([slice](slices/157-dino-book-content-out-of-tests.md))
- [session] **Device:** Slice 157 (book content out of the tests, PR #475): first main run of `publish-store` with the new builder; `ShippedTitles` edits do not reach live ... [full text](notes/2026-10-30-outstanding-detail.md#o046) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 155: dino first run intro wizard ([slice](slices/155-dino-first-run-intro-wizard.md))
- [phone] **Device:** Slice 155: offline store step; microphone prompt on the Record step; Windows variant (title, Picture badge); iOS modal presentation; large-font ... [full text](notes/2026-10-30-outstanding-detail.md#o073) ([slice](slices/155-dino-first-run-intro-wizard.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 151: dino three view modes ([slice](slices/151-dino-three-view-modes.md))
- [phone] **Device:** Night-theme segment colours unchanged on the Windows head and iPhone (photo import and native read dropped). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 133: dino anonymous usage counts ([slice](slices/133-dino-anonymous-usage-counts.md))
- [session] **Device:** Slice 133: telemetry on and rows arrive in `dino_usage` since 2026-10-27; settings off sends nothing still to check on a device; no rate limit or ... [full text](notes/2026-10-30-outstanding-detail.md#o066) ([slice](slices/133-dino-anonymous-usage-counts.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 126: dino keep screen awake ([slice](slices/126-dino-keep-screen-awake.md))
- [phone] **Device:** Slice 126: emulator PASS (screen stays on while playing, sleeps after pause and at the end); screen awake on a real phone PASS while playing (end ... [full text](notes/2026-10-30-outstanding-detail.md#o063) ([slice](slices/126-dino-keep-screen-awake.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 122: dino text panel 30 and switch ([slice](slices/122-dino-text-panel-30-and-switch.md))
- [phone] **Device (the S21 by script; not the owner's):** On the user's phone: pigs upright and sideways (panel at most 30%); PDF import defaults the switch off; a wide picture sideways. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 121: dino illustrate store stories ([slice](slices/121-dino-illustrate-store-stories.md))
- [phone] **Device (the S21 by script; not the owner's):** Slice 121: check the illustrated books on a phone (pictures, text panel, voices) ([slice](slices/121-dino-illustrate-store-stories.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 112: dino store age author filters ([slice](slices/112-dino-store-age-author-filters.md))
- [phone] **Device (Claude reads the English strings on a device screenshot; not the owner's):** Read the new store age/author filter strings in English. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (Farsi):** Read the new store age/author filter strings in Farsi.

### Slice 111: dino parent recordings ([slice](slices/111-dino-parent-recordings.md))
- [phone] **Device:** Record/replay on the S21, iPhone and Windows head; mic permission denial; backup round trip. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 96: dino layout never mirrors ([slice](slices/96-dino-layout-never-mirrors.md))
- [phone] **Device:** Emulator in Farsi (gallery, gate, wizard, store, backup, reader, swipe direction, highlight on RTL lines); Windows head gallery and reader. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

## Shared

### Slice 761: A changed device script runs only the GitHub tool tests that read it ([slice](slices/761-github-runs-only-the-picked-tool-tests.md))
- [session] The Maestro-flow check in the slice's *Verification*: read the logs of the next pull request that changes one Maestro flow. (live check 2026-12-29: release not live)
- [session] The "after" minutes under *Minutes* in the slice are added up from step times, not measured. (live check 2026-12-29: release not live)

### Slice 743: A changed Dino file runs only its own tests (part B) ([slice](slices/743-dino-file-runs-only-its-own-tests.md))
- [session] Read the GitHub `test` and `shared` jobs (their log lines and the time of the test step) on the first pull request that changes a `src/Shared` file; the GitHub time of the test step for a shared file is not measured yet. (live check 2026-12-29: release not live)

### Slice 743: A changed Dino file runs only its own tests (part A) ([slice](slices/743-dino-file-runs-only-its-own-tests.md))
- [session] `shared-own` picking a test class has not run on GitHub: the next pull request that changes a Dino file a `Shared.Tests` class reads by name shows it. (live check 2026-12-29: release not live)
- [session] `dino-own` counted from an earlier pass when its job is skipped on the head: not seen on GitHub (the same rule was seen working for `scripts-node` and the two pwsh self-test groups on fced7c075). (live check 2026-12-29: release not live)

### Slice 713: The VM, emulator, phone and recording locks ask the PC lock first ([slice](slices/713-vm-emulator-phone-locks-ask-the-pc-lock.md))
- [session] The VM run waits for the PC lock and goes on when it is freed; needs 8 GB free memory. (live check 2026-12-29: release not live)
- [session] The emulator lease and `test-map.mjs run` wait while the lock is `locked`; needs no long test run ahead of it. (live check 2026-12-29: release not live)

### Slice 733: Mac jobs: publish Dino without the iPhone build, and retry every step (part F) ([slice](slices/733-mac-jobs-retry-every-step.md))
- [cloud] A failed Duo flow gets its second try. (live check 2026-12-29: release not live)
- [cloud] A second try that does not fit is refused with the reason line. (live check 2026-12-29: release not live)
- [cloud] Flow 1 failing twice stops the set. (live check 2026-12-29: release not live)
- [cloud] Try 1's `failed-<flow>-try1.png` is kept. (live check 2026-12-29: release not live)
- [cloud] `store-screenshots` carries on after a unit fails twice. (live check 2026-12-29: release not live)

### Slice 742: GitHub's job picker counts an earlier pass by the same rule as the merge check ([slice](slices/742-github-job-picker-same-rule-as-the-merge-check.md))
- [cloud] What GitHub runs on the next two pull requests that push after the merge. (live check 2026-12-29: release not live)

### Slice 734: GitHub checks run only when the change can affect what they check ([slice](slices/734-checks-run-only-when-affected.md))
- [session] Part C: a push that changes one job's own file and runs only that job, and a shared code edit, are not shown live. (live check 2026-12-29: release not live)
- [session] Part A: the first release after the merge builds only the apps with a change since their last release. (live check 2026-12-29: release not live)
- [session] Part A: no live push of only release files yet; "nothing due, no draft" is shown by unit tests and by past run 51623264214. (live check 2026-12-29: release not live)
- [session] Part B: "a failed build, then a notes-only push, must build" is shown by unit test only, not by a live run. (live check 2026-12-29: release not live)

### Slice 733: Mac jobs: publish Dino without the iPhone build, and retry every step ([slice](slices/733-mac-jobs-retry-every-step.md))
- [session] Part A, watch: the first real release that gets no Mac twice publishes Android and Windows with no `.ipa` and skips TestFlight, and the next release builds iOS (run ids go in the slice). (live check 2026-12-29: release not live)
- [cloud] Part A: the `release-shared.yml` draft step skipping a published release (`proceed=false`) was read in the code but not re-checked by the review. (live check 2026-12-29: release not live)
- [cloud] Part B: a retry, a time limit, the outside-cause marker, the Maestro release-zip fallback and the simulator re-boot clean-up on a real Mac.- [cloud] Part D: the first real preflight run on GitHub (all services up, and a forced down service ending with the `Outside cause` step in the jobs API, the Mac job skipped). (live check 2026-12-26: unreachable: the latest release's preflight passed with all services up; no forced-down service is available) (live check 2026-12-29: release not live)
- [cloud] Part D: the probe URLs (the Java `aka.ms` redirect, Homebrew's formula JSON) answer HEAD from a GitHub Linux runner (they answered 200 from the owner's PC on 2026-12-25, not yet from a runner). (live check 2026-12-29: release not live)
- [cloud] Part E: a rerun of a failed `preflight` job bringing the Mac job with it, on a real run. (live check 2026-12-26: unreachable: no unsuccessful release-dino run among the newest 20 has a failed preflight job) (live check 2026-12-29: release not live)
- [cloud] Part C: a setup step hitting its time limit on a real Mac. (live check 2026-12-29: release not live)
- [cloud] Part C: the outside-cause failure after 3 failed tries of checkout or .NET. (live check 2026-12-29: release not live)
- [cloud] Part C: the Node fallback (the image has Node 24, the job asks 26, so it cannot succeed today). (live check 2026-12-29: release not live)
### Slice 633: Small tooling and cleanup follow-ups ([slice](slices/633-small-tooling-and-cleanup-followups.md))
- [session] Items 10, 11, 12: the desktop VM runs (`Invoke-DesktopTest.ps1 -Check dino-launch`, `dino-keyboard`, `dino-open-book`) were not done; item 12 has no self-test. (live check 2026-12-29: release not live)
- [session] Item 8: no real workflow run has refused a pair of run-alone flows (the refusal was seen only with the script run locally). (live check 2026-12-29: release not live)
- [session] Item 13: 23 old screenshot drafts were left when the delete step reached its 3-minute limit; later runs should clear them. (live check 2026-12-29: release not live)
- [session] Item 14: the `BookPurchases` catch blocks (a Buy or price read that throws) are covered by unit tests only. (live check 2026-12-29: release not live)
- [phone] Item 20: the gate card's heading was not reached on the emulator. (live check 2026-12-29: release not live)
- [session] The Store price and heading changes were not looked at on iOS. (live check 2026-12-29: release not live)

### Slice 707: The test picker here follows ClaudeSkills Slices 567, 560 and 564 ([slice](slices/707-test-picker-copy-after-claudeskills-564.md))
- [session] Part B: seen, not fixed: the two Farsi glossary `.md` files under `.claude/skills/` that `FarsiGlossaryTests.cs` reads pick no test group (was so before this change). (live check 2026-12-29: release not live)

### Slice 703: Test fixes from the audit ([slice](slices/703-test-fixes-from-the-2026-12-21-audit.md))
- [session] Part C, iOS: run `ios-onboarding-phone` and `ios-store-settings-restore` in one `dinoreader-ios-sim` run. (live check 2026-12-29: release not live)

### Slice 699: The tests to run are chosen from one list of folders and files ([slice](slices/699-tests-chosen-by-file-paths.md))
- [session] After merge: open a scratch pull request that changes only one Dino store file, read in its checks that the store group and `dino-scanners` ran and nothing else from `DinoReader.Tests`, close it. (live check 2026-12-29: release not live)

### Slice 668: Night 2026-12-16-1650 follow-ups ([slice](slices/668-feedback-loop-2026-12-16-1650.md))
- [session] After the board deploy, Slice 480 shows in Planned (it was planned in plan.md but listed as done by the board on 2026-12-17; Slice 138 D1/D2); read the live card (Slice 674 item 8). (live check 2026-12-23: unreachable: the live card is not done any more but reads `stale`; whether the board lists a stale card under Planned cannot be read through its tools) (live check 2026-12-29: release not live)
- [phone] `tools/phone/run-flows.ps1` per-flow logcat (saved in a `finally` block) has not run on a phone. (live check 2026-12-29: release not live)
- [session] The new `run-all-waves.ps1` driver code (session exit file, live-successor guard) has not run in a real night. (live check 2026-12-29: release not live)

### Slice 673: Desktop test VM: refresh fails on KB5143579 and the desktop does not return ([slice](slices/673-desktop-vm-refresh-kb5143579-desktop-does-not-return.md))
- [session] The next monthly refresh shows item 7's two corrected lines (the shrink's "before" size and the end-of-run update list); not yet seen in a real refresh log. (live check 2026-12-29: release not live)
- [session] The shrink's room check with the true chain size has not run for real (on 2026-12-18 it passed only because it was fed a wrong, tiny size). (live check 2026-12-29: release not live)
- [session] The disk-space refusal and the paused-VM line have run only in the self-test (stubs), not on a real short drive or a really paused VM; the memory check's refusal path likewise. (live check 2026-12-29: release not live)
- [session] The `-Force` full build's delete path has never run against Hyper-V (`Remove-VM` and the `(Get-VM).Path` layout of a freshly built VM are read from docs and the old folder, not from a live build). (live check 2026-12-29: release not live)
- [session] Item 6d's other-drive safety copy and cross-drive rollback have only run in the self-test (stubs, temp folders), never against a real second drive or Hyper-V. (live check 2026-12-29: release not live)

### Slice 550: Night-driver tooling leftovers, part 2 ([slice](slices/550-night-driver-tooling-leftovers-part-2.md))
- [session] The driver's limit hold (`Wait-LimitHold`) and the untagged-park refusal have not run on a real night. (live check 2026-12-29: release not live)
- [session] The full `run-all-waves.test.mjs` (about 730 s) was run only inside the suite, not alone. (live check 2026-12-29: release not live)
- [session] `install.test.mjs` failed once in the full `--changed` run (1 of 177 files) and passed alone: flaky, not diagnosed. (live check 2026-12-29: release not live)
- [session] No CI ran on ClaudeSkills; `cloud/setup.test.mjs` is Linux-only and was not run. (live check 2026-12-26: unreachable: this PC has no Linux, only the docker-desktop WSL distro) (live check 2026-12-29: release not live)

### Slice 661: Desktop test VM: -UpdateOnly refresh stalls in Windows Update round 1 ([slice](slices/661-desktop-vm-refresh-update-round-stall.md))
- [owner] ~~**You:** run the elevated VM runner registration~~ Done 2026-12-17: owner ran `Register-ElevatedRunner.ps1` elevated, "OK: task 'Rtst-DesktopVm-Refresh' registered (state Ready, run level Highest)"; the session started `Start-ElevatedRefresh.ps1` the same day.
- [session] The cause of the stall is inferred (the guest rebooted by itself after the .NET update, or the host's poll failed and was read as "no status"); no guest update log was captured, so item 1 is only partly done. (live check 2026-12-29: release not live)

### Slice 595: Feedback loop 2026-12-09-0923: repo tooling and test leftovers ([slice](slices/595-feedback-loop-2026-12-09-0923-leftovers.md))
- [session] Item 14 was closed as "dropped, premise wrong" (Dino has no Supertonic read path), but Slice 562's shared reader change never ran on a device and the slice text still describes a force-Supertonic hook: the readers are RTST-only, so nothing in Dino proves it. (Slice 654 item 29) (live check 2026-12-29: release not live)
- [session] The `expect-no-log` assertion of `close-question-no-crash.yaml` has not been shown to fail. (live check 2026-12-29: release not live)
- [session] **Emulator:** `.maestro/dino/lock.yaml` passes three runs in a row (item 3); the steadied waits have not run on a device. (live check 2026-12-29: release not live)
- [session] **Emulator:** `.maestro/dino/crash-report-reaches-stub.yaml` passes with its `# expect-crash:` line (item 7), and `.maestro/dino/close-question-no-crash.yaml` passes with its `# expect-no-log:` line (item 21). (live check 2026-12-29: release not live)
- [phone] **Device:** item 10: `adb shell settings get global stay_on_while_plugged_in` reads its old value after a `tools/phone` lease ends. (live check 2026-12-29: release not live)

### Slice 645: Feedback loop 2026-12-14-1531: night-start, resume and guard tooling leftovers ([slice](slices/645-feedback-loop-2026-12-14-1531-tooling-leftovers.md))
- [cloud] unverified, no CI: `cloud/setup.test.mjs` (ClaudeSkills; POSIX legs and the Linux subset not run on a Windows host). (live check 2026-12-26: unreachable: this PC has no Linux, only the docker-desktop WSL distro) (live check 2026-12-29: release not live)

### Slice 640: ClaudeSkills tooling leftovers split from Slice 635 ([slice](slices/640-claudeskills-tooling-leftovers-split-from-635.md))
- [owner] ~~update the ClaudeSkills install~~ Done 2026-12-16: an agent ran install.ps1, output "done. no agent, hook or settings file changed". Old line: update the ClaudeSkills install (item 19, also Slice 635 item 19) | run `! powershell -NoProfile -Command "D:/ClaudeSkills/install.ps1"`
- [owner] ~~**You:** remove the old raw-fetch-retry worktree (item 18) | run `! git -C D:/ClaudeSkills worktree remove D:/ClaudeSkills-worktrees/raw-fetch-retry`~~ Done 2026-12-16: `git -C D:/ClaudeSkills worktree list` shows no raw-fetch-retry worktree; already removed.
- [session] No CI run of ClaudeSkills `tests` or `tests-windows` since they were re-enabled. (live check 2026-12-29: release not live)
- [session] The full ClaudeSkills suite was not rerun after the two test-only timing and date fixes (both files pass alone). (live check 2026-12-29: release not live)
- [session] The Linux-only tests were not run. (live check 2026-12-29: release not live)
- [session] Item 74's Verify (the suite runs under budget twice in a row) was not run. (live check 2026-12-29: release not live)
- [owner] `asc-resubmit.mjs` has never been run against App Store Connect (no store write without the owner's ask), so item 64's "no 409/404 retry" is open until the next resubmit.
- [session] `tools/desktop-vm/checks/dino-reorder.ps1` passed in the VM with two books only; the one-book case was not exercised. (live check 2026-12-29: release not live)
- [session] Item 5's Verify (plan cleanup rerun on the old Slice 550 text) has no recorded run. (live check 2026-12-29: release not live)
- [session] Item 46's Verify (a night where helper steps show on the board card) needs a night run. (live check 2026-12-29: release not live)
- [session] Item 80's Verify (the `report-step.md` chain runs as written) has no recorded run. (live check 2026-12-29: release not live)

### Slice 635: Feedback loop 2026-12-12-0955 leftovers ([slice](slices/635-feedback-loop-2026-12-12-0955-leftovers.md))
- [session] Item 15's Verify: the next report of a folder that cannot be removed names the process holding it. (live check 2026-12-29: release not live)
- [session] Item 31's Verify: one night with no `tail` denial. (live check 2026-12-29: release not live)
- [session] Item 57's Verify: a wave waits on a CI run with one background `wave-step.mjs run-wait` command. (live check 2026-12-29: release not live)
- [x] Done 2026-12-16 (owner: "Submit the store-products job to the App Store now."): `store-products-local.mjs --apply --store apple` ran live in about 25 s (23:54:56 to 23:55:21 UTC), no timeout; both subscriptions handled in 175 of 175 territories, 0 failed, new listing versions APPROVED; one warning: the group rename to "Dino: Kids Books & Stories" got HTTP 409 and the old name stayed. Old text: time one live Apple product apply (item 39; it writes to App Store Connect) | run `! powershell -NoProfile -Command "Measure-Command { node .github/scripts/store-products-local.mjs --apply --store apple | Out-Default }"`; it must finish without a timeout. Products: https://appstoreconnect.apple.com/apps/6825053435/distribution/subscriptions
- [owner] ~~**You:** App Privacy check (item 10): "Device ID" is still listed at https://appstoreconnect.apple.com/apps/6825053435/distribution/privacy; keep it listed (not linked to identity, not used for tracking, app functionality; this answers the Slice 549 Device ID line). Apple has no API for that page and Chrome is not signed in to App Store Connect.~~ Done 2026-12-18, read by a session in the owner's Chrome (signed in to App Store Connect; owner, 2026-12-18: "why the hell did you not do that"): version 1.140.4 is Ready for Distribution, privacy answers "Published 8 days ago", 5 data types (Crash Data, Product Interaction, Device ID, Other Diagnostic Data, Coarse Location); Device ID sits under Identifiers as "Used for App Functionality"; the preview shows only "Data Not Linked to You" and no "Data Used to Track You" card. The check passes; nothing was changed on the page. The review-notes half is no longer an owner step (2026-12-18, owner: "why is it on me? you should do it!"): version 1.140.4 (build 20261215.105552) is READY_FOR_SALE and was approved with the old notes (2,887 characters, no mention of Firebase Cloud Messaging; the file's text is 3,663), no version is open for editing, and `.github/scripts/ios-review-cadence.mjs` never writes the notes. That is [Slice 676](slices/676-ios-version-carries-review-notes.md).

### Slice 627: Feedback loop 2026-12-12-0031: night tooling and product leftovers ([slice](slices/627-feedback-loop-2026-12-12-0031-leftovers.md))
- [chrome] A hung iOS simulator flow fails at the step cap (item 23b; `dinoreader-ios-sim.yml`). (live check 2026-12-13: unreachable: no flow hung in the runs read)
- [session] A killed live-checks session's status entry carries `noPrReason` (item 11). (live check 2026-12-13: unreachable: no live-checks session has been killed since; no status file carries the field) (live check 2026-12-29: release not live)
- [session] The install check fails on a settings file missing a hook (item 21; tested in the ClaudeSkills suite, not seen on a real failed install). (live check 2026-12-13: unreachable: no failed install to read) (live check 2026-12-29: release not live)

### Slice 613: Cloud agent sessions get the .NET 11 SDK from a startup hook ([slice](slices/613-cloud-sessions-build-with-dotnet-sdk.md))
- [cloud] The `SessionStart` hook itself firing at session start (not an owner step): the proof run switched to the branch after it started, so the hook from `.claude/settings.json` was not read. Check the first cloud session started after this merges: its start output must show the `ensure-dotnet` line. (live check 2026-12-11: unreachable: this headless run has no cloud session to start)

### Slice 597: ChatGPT account switch uses whatever accounts the switcher shows ([slice](slices/597-chatgpt-any-account.md))
- [chrome] DONE 2026-12-17, no change needed: the live `__chatgptAccounts()` call answered `MISSING: account submenu` twice on 2026-12-16 (chatver b6a78691), and the owner says the failure was a ChatGPT glitch: "dino picture does not need changing. it was a glitch on chatgpt" (2026-12-17). Old text: reload the Dino picture helper extension | press Reload on the "Dino picture helper" extension at chrome://extensions, then a session runs one live `__chatgptAccounts()` call in Chrome and checks it lists the accounts (item 4)

### Slice 575: Pick and leftover-worktree tooling ([slice](slices/575-pick-and-leftover-worktree-tooling.md))
- [owner] ~~**You:** register the 6-agent plan-cleanup cap hook~~ Done 2026-12-17: owner, "5- do it" (2026-12-16); ClaudeSkills PR #767 (https://github.com/ashkansirous/ClaudeSkills/pull/767) merged, installed hook proven by a scripted run (7th denied, allowed after one finished) | add a hook in ClaudeSkills `home/settings.json` `hooks` that refuses a 7th concurrent plan-cleanup Agent call, then tick item 12

### Slice 600: Elevated runner for session-run admin steps (desktop test VM refresh and similar) ([slice](slices/600-elevated-runner-for-desktop-vm-refresh.md))
- [owner] ~~**You:** register the desktop VM refresh task~~ Done 2026-12-16: `schtasks /query /tn Rtst-DesktopVm-Refresh` reads the task as Ready. Old line: | open an elevated PowerShell 7 shell and run pwsh -NoProfile -File D:\ReadTheStupidText\tools\desktop-vm\Register-ElevatedRunner.ps1; it prints OK: task 'Rtst-DesktopVm-Refresh' registered
- [session] Item 3 (the real refresh run via `Start-ElevatedRefresh.ps1`) follows once the task is registered. Unproven: the task launches the Store-installed `pwsh.exe` (a WindowsApps path) under Task Scheduler; if the task ends without `result.txt`, that path is the first suspect. Also untested (no elevation): the task runs as the registering user with an interactive logon, so only while the owner is logged on. (live check 2026-12-13: unreachable: the task Rtst-DesktopVm-Refresh is not registered on this PC) (live check 2026-12-29: release not live)

### Slice 469: Feedback loop 2026-11-27-0154 leftovers ([slice](slices/469-feedback-loop-2026-11-27-0154-leftovers.md))
- [session] **Note (retagged 2026-12-14, Slice 595 item 16):** Item 16: the key is set and the Worker deployed (2026-12-09 22:50Z). A plain row is re-sealed only when it is next read (a browse or a media request), so a home nobody uses stays plain until then. (live check 2026-12-29: release not live)
- [session] **Item 14:** the `security-review` of Slices 439, 466 and 424 has not been run. (live check 2026-12-29: release not live)
- [session] **Note (no owner action, retagged 2026-12-09):** Item 13 residuals: `Span.BackgroundColor` is only compile-verified (not in the context7 snippets); Apple's "no offerType after a trial" premise is not in Apple's docs and is read from live payloads only. (live check 2026-12-29: release not live)

### Slice 562: Supertonic readers: find what Android, iOS and Windows repeat, and keep one copy ([slice](slices/562-supertonic-readers-shared-read-logic.md))
- [phone] **Device:** the Supertonic neural read flows (read, pause, skip forward and back, change voice mid-read, lock screen) on the S21; the S21 book run used premade clips only and wrote no Supertonic log lines, and Dino has no check that forces the neural path. (live check 2026-12-13: unreachable: no flow forces Supertonic, flow need added to Slice 562) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** the iOS read flows on a TestFlight build (iOS compile done: `build-dinoios` passed in the release-dino run on main, 2026-12-09 15:56 UTC, head b898b6d3, which includes #1740; checked 2026-12-09).
- [session] Windows VM read flows (`tools/desktop-vm`), not run; a session or device-test run, not the owner (retagged 2026-12-09; the Windows heads built in the same release run). (live check 2026-12-29: release not live)

### Slice 554: One tracked runner for background work, and a guard that only goes down ([slice](slices/554-background-work-runner-and-guard.md))
- [phone] **Device:** Android emulator `crash-report-reaches-stub` failed twice on 2026-12-09: Maestro's crash watch (`run-flows.ps1`, `Find-AppCrashLines` in `tools/emulator/speed.ps1`) kills the run at the flow's deliberate `crash-test kind=managed` crash; the diff does not touch `CrashTestHook` and the harness has no allowance for a deliberate crash; whether `main` passes this flow is unproven. `dino-redesign-shelf` passed. Failed on 2026-12-13, follow-up in Slice 554. (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** Dino start-up on a TestFlight build (iOS compile done in the release-dino run on main, 2026-12-09 15:56 UTC, head b898b6d3, which includes #1739; checked 2026-12-09).~~ Done 2026-12-18 from real users' events (owner: "clean whatever can be trusted based on teh events"): iOS production `app_opened` 376 in at least 371 sessions, 2026-11-18 to 2026-12-18, versions 1.136.0 to 1.137.3; 4 store-build crashes in that time (unclean exit 3, native 1). The 10-second start time is not in the events.

### Slice 493: Desktop test VM: the monthly refresh cleans update leftovers and shrinks the disk file ([slice](slices/493-desktop-vm-refresh-cleanup.md))
- [owner] **You (one command):** in an elevated PowerShell on this PC run `pwsh -NoProfile -File D:\ReadTheStupidText\tools\desktop-vm\New-TestVm.ps1 -UpdateOnly` (Slice 493). It cleans the guest, compacts `disk.vhdx` (26,881,294,336 bytes now) and prints the size before and after. A session then reads the numbers, runs `Invoke-DesktopTest.ps1` (no elevation) and records both in the slice file. Check: `ls -l /d/ReadTheStupidText-worktrees/_desktop-vm/vm/disk.vhdx` shrinks.
- [session] After the refresh: run `Invoke-DesktopTest.ps1` against the new clean (no elevation needed) and record the before/after numbers in the slice file. (live check 2026-12-13: unreachable: the elevated refresh has not run) (live check 2026-12-29: release not live)
- [session] Optional interrupt test, needs the same elevated shell. (live check 2026-12-13: unreachable: no elevated shell in this run) (live check 2026-12-29: release not live)

### Slice 450: Faster slow emulator flows ([slice](slices/450-faster-slow-emulator-flows.md))
- [session] The next full emulator run of the four changed flows (premade-audio-past-roar, -starter, -plays, book-text-and-sound-in-step) on a build with the pack installed. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 513: Emulator runner tidy-ups (follow-ups of Slice 301) ([slice](slices/513-emulator-runner-tidy-ups.md))
- [phone] **Device:** the next real emulator run shows the new runner stuck text and the per-flow time limits including sub-flow waits and loop scaling (`repeat:` / `retry:`), and the `LIMIT <flow>: ...` line printed at flow start for a flow that has a loop. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 472: Dino and shared: route the two unrouted response-body reads through OpenBodyAsync ([slice](slices/472-dino-route-response-body-reads-through-openbodyasync.md))
- [phone] RemoteConfigClient: the config fetch through `CappedBodyReader` was not run on a device or the WinUI app. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] SubscriptionEndClient: the subscription-end read through `CappedBodyReader` was not run on a device or the WinUI app. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 451: A Debug hook that makes the user-report endpoint refuse ([slice](slices/451-debug-hook-user-report-endpoint-refuses.md))
- [session] The flow `.maestro/dino/user-report-not-kept-usage-off.yaml` has not been run against the old behaviour (without the not-kept text) to show it fails there; that needs a second build and D: was under 2 GB. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] No unit tests exist for `UserReportRefusePlan` (they need a `Compile` link in `DinoReader.Tests.csproj`, which parked draft PR #1437's worktree edits); add them once that PR is settled. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 442: Phone, emulator and iOS harness follow-ups ([slice](slices/442-phone-emulator-ios-harness-followups.md))
- [session] `reset-dino-language.ps1` exit 2 path (Dino dev app not installed) has not been run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] `store-screenshots.ps1` demo-mode early stop and exit 8 on an emulator that will not start have not been run. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 343: Listening page: four Farsi voices ([slice](slices/343-four-farsi-voices.md))
- [session] **For the owner (Farsi):** Not an owner step yet (2026-12-18): the fix is built, but the listening page has not been published, so there is nothing to listen to until a session publishes it. Ear check of the built comma fix (ganji-2, gyro-2, gyro-3) on a listening page after it ships. (live check 2026-12-29: release not live)

### Slice 393: Feedback loop 2026-11-14-1547 leftovers ([slice](slices/393-feedback-loop-2026-11-14-1547-leftovers.md))
- [phone] **Device:** item 13: the VM run of `-Check dino-reorder` through its `# after:` chain (the VM needs 8 GB free; 3.2 GB was free). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 14: the first shot's status bar (10:00, no icons) after `install-debug.ps1 -BuildOnly` for Dino (the 2026-11-18 run stopped at a run-flows cache miss), then the retake of the Dino phone and tablet shots. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] **Device:** item 23: a macOS run of `store-screenshots.yml` and `dinoreader-ios-sim.yml` (whether the warm-up leaves the driver warm for `maestro test`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 379: Everything to the latest stable, .NET 11 ([slice](slices/379-everything-to-latest-stable.md))
- [owner] **For the owner (TestFlight):** background audio continuing with the screen locked (Slice 49 / Dino story) on an iPhone; the pack-download paused notification and the downloader's active/inactive stall clock under scenes; a Dino StoreKit purchase sheet presenting.
- [session] **Device:** `store-screenshots.yml` and the iPad 13" / iPhone 6.5" types on the `xcode-27` image: the 2026-11-16 simulator run booted an iOS 27.2 iPhone only. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] **Device:** capture a CoreCLR native crash on the emulator and write its signature into `tools/emulator/speed.ps1`'s launch-crash retry, which still matches only Mono (`TODO(379B device run)`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** phone `-Variant aot` (`tools/phone`): `PublishReadyToRun` and `PublishTrimmed` on a Debug `dotnet build` may not ReadyToRun-compile, and trimming may strip the Debug test hooks; one `-Build -Variant aot` phone run settles it. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] **Device:** `src/Shared/AndroidRelease.props` R8 guard still accepts the Android SDK pack floor 36.1.118: raise it to the 37.x pack once a release build shows the exact version. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] **Device:** start-time and speed under CoreCLR against the Mono numbers (`tools/emulator/speed.ps1`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (TestFlight):** Dino's per-page iOS status-bar icon colour (`StatusBarPageViewController`, Slice 325 A4) on the handler-based NavigationPage: the icons still follow each page.
- [owner] ~~**For the owner (TestFlight):** iOS NavigationPage/TabbedPage handlers (Dino); Windows CollectionView2 (opted out for Dino, so unchanged).~~ Done 2026-12-09: ran in production on iOS (`screen` 1,708 rows in 260 sessions, 23 countries, and `tap *:tab_*` 185 rows in 62 sessions, 18 countries; from 1.130.0, 2026-11-15..2026-12-09), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.

### Slice 389: Tooling: the emulator preflight picks an installed JDK ([slice](slices/389-tooling-emulator-preflight-picks-an-installed-jdk.md))
- [phone] **Device:** `run-flows.ps1` end to end with a removed `JAVA_HOME` (cached build, then `-NoBuild`): the `Confirm-EmulatorPreflight` wiring prints the chosen JDK, and with no JDK at all it exits 7. The pick and the Maestro preflight themselves passed on emulator-5554. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 388: Shared tests: `PackDownloadLogTests` capture leaks another test's line ([slice](slices/388-shared-pack-download-log-capture-per-test.md))

### Slice 378: Build warnings gate ([slice](slices/378-build-warnings-gate.md))
- [phone] **Device:** The scan-crop fix on an API 28-30 emulator image: no Android 9-11 system image is installed, and no flow scans a real page, so a scan flow is needed as well. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] **Device:** The first release run after merge: no Node 20 warnings, `tracks:` accepted by upload-google-play v1.1.5, GitTools v4.7.0 `configFilePath` (including `windows.yml`'s restored config), setup-node v7 caching. (live check 2026-12-26: unreachable: run 51922539144 shows no Node 20 warning and the configFilePath, but it does not call upload-google-play, so `tracks:` cannot be read) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (TestFlight):** A TestFlight build with the gate on.~~ Done 2026-12-09: ran in production on iOS (app_opened 264 rows in 263 sessions, 23 countries, 1.130.0 to 1.137.2, 2026-11-15..2026-12-09; release-dino `build-dinoios` and `testflight-submit-dino` green on 2026-12-09 21:48), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.
- [phone] **Device:** Android 36 `ToggleSwitch` `CheckedState` (`ToggleSwitchAccessibility.cs`). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 317: Feedback loop 2026-11-08-0106 leftovers ([slice](slices/317-feedback-loop-2026-11-08-0106-leftovers.md))
- [phone] Item 3: `pack-failure-network` passes twice in a row on emulator-5554 (the Kotlin error is undiagnosed; the 60 s timeout is untested). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [session] The commit retry in `store-submit.yml` (a failed `msstore submission publish` is run once more after 60 s) has not run on a runner; what `submission publish` does when the draft is already committed or missing is undocumented and unverified. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 376: Feedback loop 2026-11-13-1149 leftovers ([slice](slices/376-feedback-loop-2026-11-13-1149-leftovers.md))
- [phone] Item 2: a run with a real stale onboarding flag (the run saw `pending=none`, so the cause stays likely). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Item 3: that `farsi-ezafe-reads` fails on a build before #1098. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] Item 5: one emulator download row showing the pack version. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] `premade-audio-past-roar` fixture clash (a real fa pack replaces `fixture-13.m4a` after `pm clear`): untouched, still open as item 2's second half. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 354: Feedback loop 2026-11-12-1337 leftovers ([slice](slices/354-feedback-loop-2026-11-12-1337-leftovers.md))
- [session] `rerun-no-runner.yml` on a real release run with a no-runner cancel. (live check 2026-12-26: unreachable: no no-runner cancel to rerun; run 51928370871 answered "No job was cancelled without running a step") (live check 2026-12-29: release not live)
- [session] The TestFlight verdict on a real 500-then-success upload. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **Check (Claude on the next Gemini draw run; not the owner's):** `gemini-grab.js` on a non-English Gemini page. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] Item 9: the Mono SIGSEGV at cold start; no crash-store match, needs a device run (10 cold starts). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 377: Feedback loop 2026-11-14-0726 leftovers ([slice](slices/377-feedback-loop-2026-11-14-0726-leftovers.md))
- [session] **Device:** item 2: a live read-back of one non-English Microsoft Store listing after certification (the store name in the text; the `pt-br` listing created beside any `pt-pt`; the `submission update` payload shape). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [phone] **Device:** item 16: first install on an unmetered link, turn the link metered mid-download: the standard pack arrives and the log line shows; a brief offline gap must not stop the high-res fetch. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 243: Crash reports: everything missing to explain a crash ([slice](slices/243-crash-report-gaps.md))
- [session] **Device:** a Release iOS build in CI attaches the dSYM zip to its GitHub Release; `tools/crashes/symbolicate` resolves a frame of a test crash (`crash-test`, Slice 227) of that build to a C# method (items 1-2, merged #1122 on unit tests and review only). (live check 2026-12-26: unreachable: dino-v1.150.5 carries the dSYM zips, but no crash-test frame of that build exists to symbolicate) (live check 2026-12-29: release not live)
- [phone] **Device:** the rolling log of a test crash on the Android emulator and an iPhone shows the page, Back and lifecycle lines, and the report carries the new build, UUID, memory and foreground fields (items 5-7). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 371: Folders grouped by product ([slice](slices/371-folders-by-product.md))
- [phone] **Device:** Windows VM run (`tools/desktop-vm`) from the new paths. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 370: Give the shared code a neutral name ([slice](slices/370-rename-shared-code.md))

- [session] **For the owner (TestFlight):** Not an owner step yet (2026-12-18): the rename shipped weeks ago, so an old build is probably no longer available, and the planned test used an iPhone simulator, which needs a Mac that does not exist. iOS simulator upgrade test (old build, setting, pack, install the renamed build over it): no Mac available. (live check 2026-12-29: release not live)

### Slice 374: Store listings in 13 more languages ([slice](slices/374-store-listings-13-languages.md))

Machine drafts; none of these holds a push. Each line covers the Dino file (`docs/store-listings/dino/<lang>.md`).

- [session] **Release:** Microsoft Store listings in 13 languages reach both apps' Store pages after the next release (read back with `msstore submission get <id>` after the first release run that calls `store-submit.yml`; check the keys, `pt-br`, no duplicate `fr`/`fr-fr`, and that the run's log shows no `::warning::` from the listing step). Built, not yet run live. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)
- [session] **For the owner (native read):** Not an owner step yet (2026-12-18): this needs someone who reads Chinese; the owner reads English and Farsi only. Native read of the Chinese (Simplified) store listings (`zh`). (live check 2026-12-29: release not live)
- [owner] **For the owner (Farsi; rewritten for Dino 2026-12-18):** native read of the Dino Farsi store listing in `docs/store-listings/dino/fa.md` (Dino name, subtitle, keywords, Play short and long description, Microsoft search terms; Google Play and Microsoft Store only, the App Store has no Persian).

### Slice 369: One release workflow per product ([slice](slices/369-release-workflow-per-product.md))


### Slice 366: Plan split by product ([slice](slices/366-plan-split-by-product.md))


### Slice 372: S21 check fixes ([slice](slices/372-s21-check-fixes-2026-11-13.md))

- [phone] **Device:** why the heal survived TERM is unknown (now harmless: the pid-file guard). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** voiced book-end timing measured once (159 s; timeout 240 s). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 368: Shared tests in their own project ([slice](slices/368-shared-tests-project.md))


### Slice 365: `worker/catalogue.test.mjs` LF test on a Windows checkout ([slice](slices/365-catalogue-lf-test-windows.md))


### Slice 357: Server errors the user can see: standard messages per status ([slice](slices/357-server-error-messages.md))
- [phone] **Device:** Dino shop list-failure panel text on a device: no list-error hook. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Windows VM: a refused Get on the Dino Windows head. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (native read):** Native read of the new strings in the 14 non-English languages.
- [phone] **Device:** Dino shop: a failed Get while a background book update downloads the same book at the same moment (`StoreClient._downloadErrors` is keyed by book id; check3 #2). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] ~~**For the owner (decisions):** Part D: the `minVersion` change to `1.124.0` is open until paid books are switched on for everyone.~~ Struck 2026-12-18: already done; the owner said it was set higher, and the live settings read on 2026-12-16 show a higher minimum than 1.124.0 with paid books on.

### Slice 295: Bump MauiVersion for dotnet/maui PR 38662 ([slice](slices/295-bump-maui-version-for-pr-38662.md))
- [owner] **For the owner (TestFlight):** TestFlight iPhone check of the earlier Slice 274 crash path on a release build: open a parent page, leave it (language page), background, return; no crash. Needs a TestFlight build after merge; Slice 295 work item 5 (remove the Slice 274 workaround) waits on it.

### Slice 353: CI: keep the .NET 10 SDK on runners with .NET 11, fix the Dino Windows VM test package ([slice](slices/353-ci-sdk-pin-and-vm-test-package.md))
- [phone] **Device:** Dino VM checks of Slice 352 (desktop), now that `Build-TestPackage.ps1 -App dino` builds. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 320: Device-check fixes and missing test hooks from the 2026-11-08 run ([slice](slices/320-device-check-tooling-from-2026-11-08-run.md))
- [session] **For the owner (TestFlight):** Not an owner step yet (2026-12-18): these are tools for automatic tests that exist only in test builds, so they cannot be tried in the installed app, and building them for iPhone needs a Mac that does not exist. iOS: the new hooks are untried (no Mac, no iOS compile was possible). (live check 2026-12-29: release not live)

### Slice 147: iOS review cadence: one review at a time, the newest build, never cancel ([slice](slices/147-ios-review-cadence.md))
- [owner] ~~Dropped 2026-12-16 (owner: no App Store review runs; testers get builds daily)~~ Old text: **For the owner (console and account steps; the workflow submits for App Review, so only on your ask that turn, never a Claude run):** the first successful `appstore-submit.yml` run (manual; its only two runs, 2026-10-30, concluded failure): it should report the listing items Apple still needs (screenshots, privacy, age rating). The first scheduled `testflight-external.yml` run already succeeded.

### Slice 319: Fixes from the 2026-11-08 device run ([slice](slices/319-device-run-2026-11-08-fixes.md))
- [phone] **Device:** Tablet emulator look of the Reorder layer after the geometry redesign (shared code; not run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 316: Gaps found by the unverified-checks triage ([slice](slices/316-unverified-triage-gaps.md))
- [phone] **Device:** That a later edit clears the Review pick on the reader page: no flow step yet. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 291: Store listings and screenshots for both apps ([slice](slices/291-store-listings-and-screenshots.md))
- [chrome] **Device:** Whether App Store localizations without screenshots show the en-US set (Apple's docs do not say); read it on the App Store page once Dino is live. (live check 2026-12-08: unreachable: no .claude/live-checks.local.json names a domain)
- [owner] **For the owner (native read):** A native read of the 15 machine-translated App Store subscription texts (Dino; also Slice 384).

### Slice 297: Slice 267 follow-ups ([slice](slices/297-slice-267-follow-ups.md))
- [owner] **For the owner (TestFlight):** iOS wizard layout (no Mac or iPhone tonight).

### Slice 300: Kept problem report with the crash switch off ([slice](slices/300-user-report-kept-while-crash-switch-off.md))
- [owner] **For the owner (TestFlight):** iOS device: the same shared code, not run on a device.

### Slice 308: Slice 225 run-checks -Serial and failed-build cause ([slice](slices/308-slice-225-run-checks-serial-and-build-cause.md))
- [phone] **Device:** Phone `paused-notification` before the `Get-PackageUid` fix: the shadowing left the dev app's uid unread, so earlier phone PASS results may never have blocked the network; re-run it on the phone once (feedback loop 2026-11-07-1412, [Slice 315](slices/315-feedback-loop-2026-11-07-1412-leftovers.md) item 11). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 284: Final loop leftovers, night 2026-11-06-1250 ([slice](slices/284-final-loop-leftovers-night-2026-11-06-1250.md))

### Slice 302: Slice 239 leftovers ([slice](slices/302-slice-239-leftovers.md))
- [phone] **Device:** Item 1 was closed from a code read only: the "renamed store package downloaded twice" report was not reproduced on a device run, so a double download on a fresh install is not ruled out. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 275: Leftovers from night 2026-11-06-0042, parts 1 to 3 ([slice](slices/275-night-2026-11-06-0042-leftovers.md))
- [phone] **Device:** Item 7: no emulator flow cancels an audio pack download and checks that `cancelled` is sent (there is no test hook to stall a pack fetch); only unit and Worker tests cover it. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 271: Leftovers from night 2026-11-05-1823 ([slice](slices/271-night-2026-11-05-1823-leftovers.md))
- [phone] **Device:** A Windows VM check that plays a pre-made-audio book past two clip hand-offs (item 2, VM half): the VM package is a Release build with no Debug test hooks, so no fixture audio pack can be installed there; it needs Debug test hooks (or an install path) in the VM package first. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 269: Leftovers from night 2026-11-04-1441 ([slice](slices/269-feedback-loop-2026-11-04-1441-leftovers.md))
- [phone] **Device:** Emulator cold-boot retry path of the preflight (not triggered in the run; kill the Maestro driver after a snapshot boot). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 259: Leftovers from night 2026-11-03-2349 ([slice](slices/259-night-2026-11-03-2349-leftovers.md))
- [phone] **Device:** Item 1: the mid-book wait on a slow real phone (overlay when above 500 ms); the emulator measured 540 ms to first sound with no overlay. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 253: Final-loop leftovers, night 2026-11-01-2355 ([slice](slices/253-final-loop-leftovers-night-2026-11-01-2355.md))
- [phone] **Device:** Item 1: a forced "System UI isn't responding" dialog on the tablet AVD with the dialog guard, a flow passing with no brief text (not run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Item 1: the dialog guard's restore after a lease loss (a killed run leaves `hide_error_dialogs=1`, cleared by the next `run-flows.ps1`; not exercised on a device). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Item 6: before/after seconds per slow flow (command in the slice file's Built block, item 6; not run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 242: Round 4 leftovers, night 2026-11-01-0859 ([slice](slices/242-round-4-leftovers-night-2026-11-01-0859.md))
- [phone] **Device:** Item 6: the 34/26 dp phone insets (no log or tree value; screenshots only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Item 6: the tablet screenshot against frame 127, by eye only. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 238: packs.yml defaults match the catalog ([slice](slices/238-packs-workflow-defaults-match-catalog.md))
- [phone] **Device:** What a lower version does on phones: Slice 220's record says a re-download is decided by `PackVersions.IsNewer` only, so a phone holding piper-nb 2 would most likely keep it and a fresh install would get 1; not checked on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 236: phone runner gaps, night 2026-11-01-0859 ([slice](slices/236-phone-runner-gaps-night-2026-11-01-0859.md))
- [phone] **Device:** A mid-run `CHANGED:` stop with no record. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The `dumpsys platform_compat` override-line wording (`Get-CompatOverrideLines` matching). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The 30 s device-side restore cancel timeout warning ("did not finish in 30 s"). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 245: sherpa-onnx one version ([slice](slices/245-sherpa-onnx-one-version.md))
- [phone] **Device:** Translation with managed onnxruntime 1.28.0 against native 1.28.2 on Android and Windows (scan and OCR dropped). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 241: Faster, quieter device tests ([slice](slices/241-device-test-speed.md))
- [phone] **Device:** Item 1, crash fail-fast: a flow list with a launch crash prints one FAIL with the crash lines and NOTRUN (naming the crash) for the rest in under one flow's time. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Item 3, timing: a cache-miss run's total is build time, not build plus boot (the `Cache miss` line itself passed on 2026-11-01; the time was not recorded). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The `-Split` two-emulator path. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 225: Device-test tooling leftovers, night 2026-10-31-1301 ([slice](slices/225-device-tooling-leftovers-night-2026-10-31-1301.md))
- [phone] **Device:** Item 16 in the Debug app: the `[BookUpdate] ... forced entry dropped, recorded version put back` and `forced-apply mark expired` lines. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Item 21: a flow reading a TalkBack focus event (TalkBack on and off passed; the focus event was not read). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 221: Device-test tooling leftovers from the 2026-10-30-2100 night, round 1 ([slice](slices/221-device-test-tooling-leftovers-night-1.md))
- [phone] **Device:** Item 6 on the real phone: two timed runs with the same owner, the second exits 4. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Item 3 seen in a device-test run log. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** `adb uninstall` stderr under Windows PowerShell 5.1 with `ErrorActionPreference` Stop (`Remove-StaleDevPackages`, `tools/emulator/common.ps1:151`) could abort the install instead of warning. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 224: Phone runner build-cache gaps ([slice](slices/224-phone-runner-build-cache-gaps.md))
- [phone] **Device:** A real phone run of the runner with a dead-builder status file, and with `-NoBuild` on a warm cache (no device run this wave; host tooling only). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 233: paused notice same on Android and iOS ([slice](slices/233-paused-notice-same-on-android-and-ios.md))
- [phone] **Device:** A real network loss: the device run used the Debug-only `drop-pack-network` hook, not a real loss. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 220: Kokoro silent short lines on arm64 ([slice](slices/220-kokoro-silent-short-lines-arm64.md))
- [phone] **Device:** ~~The 68-read Slice 210 set.~~ Dropped 2026-12-17 (Slice 663): it read Kokoro voices; Dino has no voice pack. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** A fresh install's rebuilt non-kokoro packs (rebuilt in packs-11 at the same versions, no device run). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 216: phone tooling leftovers ([slice](slices/216-phone-tooling-leftovers.md))
- [phone] **Device:** Slice 216 (PR #637): item 11 cold-start rerun and the numbers in Slices 185 and 214; path-length estimates unmeasured; `Get-PhoneStamp` not device-run ([slice](slices/216-phone-tooling-leftovers.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 215: device guard gaps ([slice](slices/215-device-guard-gaps.md))
- [phone] **Device:** Slice 215 (PR #639): site image retake (VM sample read never leaves GeneratingAudio with the copied pack; `site/img/control-panel.webp` not replaced; watermark crop); `sentence-highlight` first-run failure after a fresh install; `test-activity.ps1 -DeviceKillCheck` script path not run ([slice](slices/215-device-guard-gaps.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 213: phone check runner ([slice](slices/213-phone-check-runner.md))
- [phone] **Device:** Slice 213 (PR #610): a cold-cache run where the AOT build fails or stalls (the FAIL path); a run while another session holds the lease; the ... [full text](notes/2026-10-30-outstanding-detail.md#o017) ([slice](slices/213-phone-check-runner.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 208: paused pack downloads tell you and finish ([slice](slices/208-paused-pack-downloads-tell-you-and-finish.md))
- [phone] **Device:** Slice 208 (PR #646) partly verified on the S21 on 2026-11-13 (`paused-notification-network` passed in 57 s: title "Download paused. Tap to finish.", text "English voice (124 MB) · 0% done", tap resumed `PACKDL start pack=supertonic-3 offset=990290`, notice cleared). Still open: the other notification text variants, the stale partial resume/delete, the cold-run marker, Dino first download, iOS and the `device_config` time-limit variant (never passed on an emulator, not run). Earlier list: the S21 Verification list (paused notice within ~35 s and tap resumes; notification text; stale partial resumes or is deleted); Dino storyteller first download shows no ask sheet and grown-up Settings shows it once (emulator); iOS TestFlight hand check; stale-partial-launch first cold run marker not seen within 40 s (not diagnosed); the `paused-notification` check itself was reworked by Slice 233 (Debug hook `drop-pack-network`, no netpolicy) and passed on the S21 on 2026-11-01, so its earlier netpolicy and detached-restore doubts no longer apply. [208-paused-pack-downloads-tell-you-and-finish.md](slices/208-paused-pack-downloads-tell-you-and-finish.md) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 206: phone run scripts ([slice](slices/206-phone-run-scripts.md))
- [phone] **Device:** Slice 206 (PR #594): `preflight.ps1` reading a PIN or pattern lock as NO-GO; `reset-dev-app.ps1 -Level reinstall`; Dino resets (`-App dino`); ... [full text](notes/2026-10-30-outstanding-detail.md#o001) ([slice](slices/206-phone-run-scripts.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 204: cancelled voice pack stays cancelled ([slice](slices/204-cancelled-voice-pack-stays-cancelled.md))
- [owner] ~~**For the owner (TestFlight; the Farsi strings are also in the Farsi group):** iPhone: Dino cancelled voice pack stays cancelled; read the Stopped strings in English and Farsi.~~ Done 2026-12-09: ran in production on iOS (`audio_pack_download:cancelled` 5 rows in 5 sessions on 1.133.1, 1.133.3, 1.136.0 and 1.136.3, 2026-11-18..2026-11-22; in all 5 the next pack start came only after the person tapped again), no crash or fallback on that path; accepted under the owner's rule that code which ran in production is tested.

### Slice 200: Check the live usage data after the store rollouts ([slice](slices/200-live-usage-data-checks.md))
- [session] **Device:** Slice 200 (live data checks): re-run the report after more real traffic (under 10 events per group everywhere on 2026-10-30); no rows yet for voice ... [full text](notes/2026-10-30-outstanding-detail.md#o013) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time)) (live check 2026-12-29: release not live)

### Slice 183: pack downloads keep going when locked ([slice](slices/183-pack-downloads-keep-going-when-locked.md))
- [owner] **For the owner (TestFlight):** Slice 183 (PR #549): iOS background session on a device (TestFlight); Dino storyteller first-download ask deferral; the dataSync timeout's silent ... [full text](notes/2026-10-30-outstanding-detail.md#o018) ([slice](slices/183-pack-downloads-keep-going-when-locked.md))
- [owner] **For the owner (native read; rewritten for Dino 2026-12-18):** Slice 183: native review of the Dino download strings, in the languages you read: the question sheet that Dino asks on first run and in the Story languages sheet ("The {Language} voice is {size} MB. Allow notifications so it keeps downloading while the phone is locked. You'll see the progress there.", with "Not now" and "Continue") and the lock-screen notification "Getting the {Language} voice ready · {n}%". Open Dino, Settings, Story languages, start a language download, and read the sheet in the app language you are checking.

### Slice 182: pack download resumes by itself ([slice](slices/182-pack-download-resumes-by-itself.md))
- [owner] **For the owner (real hardware):** "Waiting for Wi-Fi" on a real cellular-only phone (OCR resume dropped).

### Slice 180: faster device tests ([slice](slices/180-faster-device-tests.md))
- [phone] **Device:** Slice 180 (PR #536, #538): the System UI "isn't responding" dismissal in `run-flows.ps1` never triggered (read only); one first-run flow flake with ... [full text](notes/2026-10-30-outstanding-detail.md#o022) ([slice](slices/180-faster-device-tests.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 179: no robot or own machine counts ([slice](slices/179-no-robot-or-own-machine-counts.md))
- [phone] **Device:** Slice 179 (PR #542): Windows VM run with a CI MSIX; iOS `sandboxReceipt` on TestFlight; Windows Store-signature check on a Store build; Release ... [full text](notes/2026-10-30-outstanding-detail.md#o019) ([slice](slices/179-no-robot-or-own-machine-counts.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 167: no test device counts ([slice](slices/167-no-test-device-counts.md))
- [phone] **Device:** Slice 167 (PR #497): Release build on an emulator (crashed at startup in MAUI before any usage code, x64 only); emulator and Test Lab rules on a ... [full text](notes/2026-10-30-outstanding-detail.md#o029) ([slice](slices/167-no-test-device-counts.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 166: usage device context ([slice](slices/166-usage-device-context.md))
- [phone] **Device:** Slice 166 (PR #492): Windows heads only compiled (no desktop run of the Dino Windows head); iOS compiled only (no simulator); first ... [full text](notes/2026-10-30-outstanding-detail.md#o028) ([slice](slices/166-usage-device-context.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 161: warm headless x64 emulator ([slice](slices/161-warm-headless-x64-emulator.md))
- [phone] **Device:** Slice 161 (PR #485): arm64-vs-x64 launch-and-read timing not compared; version-mismatch guard, bump guard and concurrent-build paths reviewed only, ... [full text](notes/2026-10-30-outstanding-detail.md#o025) ([slice](slices/161-warm-headless-x64-emulator.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slice 148: phone wait followups ([slice](slices/148-phone-wait-followups.md))
- [phone] **Device:** Windows stall overlay on a packaged run (native read dropped). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)

### Slices 43-95 ([moved from notes/2026-10-25-outstanding-older.md](notes/2026-10-25-outstanding-older.md))
- [phone] **Device:** Slice 46: the Windows tray panel's progress ring in the running app (auto-read, copy, hotkey; clears on supersede/failure/completion); follow-up: a reader-level generating signal on `ISpeechReader` for Android ([slice](docs/plan/slices/46-play-loading-state.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 47: a voice switch (miss, then hit on switching back), head-start benefit and the 100 MB cap on a real phone; Slice 56 wires the cache on Windows. ([slice](docs/plan/slices/47-head-start-sentence-cache.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Offline translation with a cached model, offline first use (alert, original read), a 5,000-word text, the translate card in RTL. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The TalkBack path of the gate; edit, page reorder and delete on the emulator. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 62: the wander pill and Play halo during a read, the gate pass to Manage, the bedtime theme and RTL (waits on Slice 66), long-story pagination on a phone, the tablet layout and "Page n of m". ([slice](docs/plan/slices/62-reading-screen-modes.md)) (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 56: system voice then neural handover on a real first run (download too fast to see; no log line names the engine); offline first launch; kill and resume mid-download; MSIX size and no `VoiceModel\`; the `internetClient` Store certification dry run; first-audio comparison for prepared text; follow-ups: pack/engine log lines, deduplicate with `Mobile.Shared` ([slice](docs/plan/slices/56-windows-packs-language-headstart.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Farsi UI mirroring on a device. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [owner] **For the owner (console and account steps; read 2026-12-06: `https://dino.elinsoft.co.uk/privacy` and `https://dinoreader.sirous.uk/privacy` both answer 200 with the security headers, so only the Play Console and email part is left; 2026-12-16: the Play Console privacy field already reads https://dinoreader.sirous.uk/privacy, read in Chrome, so only the email contact part is left):** Slice 74: `/download/android` serves the Dino APK once a Dino release publishes; paste the privacy URL into Play Console's Dino Reader field; Play Families may want an email contact instead of the GitHub issues link ([slice](docs/plan/slices/74-dino-reader-site.md)).
- [phone] **Device:** Slice 75: desktop acceptance of toggle, pack download and streamed translated read (session was locked); `packs-3` contents after the workflow run; Android/iOS still find their packs in `packs-3` ([slice](docs/plan/slices/75-windows-translation-engine.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 73: Android 14 (API 34) inset path; landscape; Dino `PageTextPage` with the keyboard up; Play's deprecated-API warning after the next release; follow-up: Dino gallery/Manage tiles re-lay out oddly after toggling night mode ([slice](docs/plan/slices/73-edge-to-edge-safe-areas.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 77: page-2 cover pick on a multi-page story; a photo cover surviving an app restart; the Windows live theme switch (`UISettings.ColorValuesChanged`) ([slice](docs/plan/slices/77-dino-covers-and-light-theme.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 80: Windows Dino nested taps and window recreate; TalkBack reading "Edit <title>" and "Delete <title>"; the 10-min `AwayTracker.ExternalActivityCap` timer (no test; lives in `DinoApp`) ([slice](docs/plan/slices/80-grownup-gallery-overlay.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 81: header "tap to retry" label (state flashes Resolving then Offline, no code defect found); a reinstalled pack restoring the chosen voice; all of it on a real phone ([slice](docs/plan/slices/81-language-change-starts-voice-download.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 92: "Try again" after going offline and the gallery refresh on `StoreClient.LibraryChanged`, on a device; the production `/api/stories*` routes after deploy; the store is empty until curated stories are put in `dinoreader/stories/` in the bucket ([slice](docs/plan/slices/92-dino-story-store.md)). (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** The language rebuild after first run (DinoApp.RebuildRoot) on a device; Windows backup save and restore; iPhone. (live check 2026-12-08: unreachable: not reached in tonight's 60-minute final run (one agent at a time; 5 device batches, 12 checks run)) (live check 2026-12-29: release not live)
- [phone] **Device:** Slice 664a: rerun checks 2 and 3 (Italian read with sound, `premade_audio:no_pack`); the Italian audio pack is published (read 2026-12-23; Slice 686 item 6) ([slice](docs/plan/slices/664-dino-seven-new-languages.md)) (live check 2026-12-29: release not live)
