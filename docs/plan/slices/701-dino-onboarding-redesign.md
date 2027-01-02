### Slice 701 — Dino: onboarding redesign (5 setup steps, then a 5-step tour in the real app)
**Product:** Dino

*Plan cleanup 2027-01-02 (Watch for part C): seen, the Watch is over. Run 53279738475 (Saturday 09:40 UTC) logged "10 new book(s) since 2026-12-31T15:07:04.645Z; 594 topic(s) due; "New this week: Hans in Luck and 9 more"" and "sent 594, failed 0". `/api/stories` has exactly 10 books added after that time, so no older book was counted again. Zones that reach 17:00 later today are sent by later runs. The alert arriving on a phone was not read and stays in unverified.md.*

*Plan cleanup 2026-12-31 (Watch for part C): not due. The newest `dino-new-books-push` run (52817249570, Wednesday 2026-12-30) says "no new books this week (2026-12-30): nothing sent"; the Saturday send is 2027-01-02, two days away.*

*Plan cleanup 2026-12-27 (Watch for part C): not due. The newest `dino-new-books-push` runs (to 52101657611, 11:28 UTC) say "no new books this week (2026-12-26): nothing sent"; the next Saturday is 2027-01-02.*

*In progress (planned 2026-12-21): part A merged as PR #2495 (d5094379c, 2026-12-25); part B merged as PR #2523 (d48f0256a, 2026-12-25); part C merged as PR #2527 (bfd8b3362, 2026-12-25); part D merged as PR #2564 (d2d71e00c, 2026-12-25); part F merged as PR #2619 (49204cd2b, 2026-12-26), its Windows check not run; part E merged as PR #2617 (4f015fd8d, 2026-12-26), its two iOS flows not yet passed (see the note below); E and F released by the pipeline 2026-12-26 (batched release at 4db4d79f0), in release dino-v1.150.9. Built; only unverified checks are left (F2's check and those two flows). No outside waits.*

*Plan cleanup 2026-12-26: close. All work items are built; F2's missing Windows VM run is a check (in `unverified.md`), not work. `git tag --contains` puts 4f015fd8d and 49204cd2b in `dino-v1.150.9` (GitHub release 2026-12-26 20:06Z). iOS queue #62 (`ios-onboarding-tour`, run 52007285686 on d52a66a38) ran: the flow passed T1 to T5, the 35 s hold and the lock tap, then failed in the unlock that follows because the simulator died ("CoreSimulatorService: Connection interrupted"), so it is not a full pass. #65 (`ios-onboarding-phone`, iPad) was still running. The purple pane stopping above the iOS bottom edge, the cropped Pip and the T1 ring over a title (part E differences) are moved to Slice 757.*

*Plan cleanup 2026-12-25: keep open. A, B and C are merged (#2495, #2523, #2527); D was in draft PR #2564 at that check and merged later that day (d2d71e00c); E and F are not started. Part C's merge-timing window was met (merged 2026-12-25 15:42 UTC). The animal-sounds finding below is not this slice's work: moved to Slice 745.*

The design copy is on `main`. Slice 709 (planned 2026-12-22, merged first, PR #2518) changes the same notifications page and controller: whichever of it and part C is built second keeps 709's rule, that after a yes the grown-up waits only for the phone's permission pop-up.

**Touches:** `src/Dino/DinoReader.Core/OnboardingDemo.cs` (over 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourGeometry.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourSteps.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/LockClock.cs` (under 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/CornerLayout.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingShell.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (over 20 lines), `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstBooksPage*.cs`, `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (over 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfMenuTip.cs` (over 20 lines), `src/Dino/DinoReader.App/ViewPlace.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/LockTimer.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Home.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushController.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/` (new), `src/Dino/DinoReader.App/Resources/Raw/onboarding-sample/` (new), `src/Dino/DinoReader.App/Resources/Strings/**`, `src/Dino/DinoReader.App/CLAUDE.md` (over 20 lines), `tools/dino/onboarding-sample/` (new), `tools/dino/new-books-push/**`, `worker/events.ts` (under 20 lines), `.maestro/dino/**`, `tools/desktop-vm/checks/**`, `tests/Dino/DinoReader.Tests/**`

**Replaces:**
- *"Choose your first books" step* (`FirstBooksPage`, Three Little Pigs pre-ticked, at least 2 books, its wait screen, offline and failed states, `FirstBooksGate.Pending`): dropped on purpose. The shelf gets its first book in tour step T1. A saved step that pointed at it resumes at Listen.
- *"Step n of m · name" label* (`OnboardingStepBar`, `Onboarding_StepOf`, `Onboarding_Step_*`): dropped on purpose; the thin bar stays, and a screen reader still hears "Step 3 of 5" from the bar's label.
- *Back during setup* (`OnboardingLanguagesPage.OnBackButtonPressed`, Esc, `FirstBooksPage.BackRequested`): dropped on purpose (rule 1 below).
- *Listen page source* (`OnboardingDemo.Pages`, page 13 of a downloaded book, step skipped when none is on the shelf): replaced by the bundled straw-house page for everyone; the step is never skipped. This was Slice 596 items 1 and 3, moved here.
- *Voice step* (`OnboardingVoicePage` intro, "Skip this step" at the bottom, "That's you!" replay, the try deleted when the step ends): one screen with Record and Skip side by side. The try is still deleted when setup ends (owner, 2026-12-21).
- *One-time ⋮ tip with "Got it"* (Slice 618; `ShelfMenuTip`, `ShelfMenuTip.AlreadyShown`, `ShelfMenuTipRule`, lock held while open): replaced by tour step T2. An install that already saw the tip still gets the whole tour once.
- *Big Play button on the first book after setup* (Slice 461; `OnboardingShelfHighlight`): dropped on purpose; setup now ends in the Store.
- *Notifications question at first unlock* (Slice 629): kept, with the new page; the tour follows it (part F).
- *Alert text* ("New books in Dino!" / "New stories are waiting for you. Tap to see them."): replaced by "New this week: <title>" (decision 4).

## Why

A new parent has six setup steps today, one of which makes them choose two books and can make them wait, and nothing shows them the Store, the ⋮ menu, Playlists, Settings or the lock. The new flow is five short steps that never block, then five taps in the real app that end with the tablet locked and ready for the child.

Source of truth for layout and wording: the canvas "Dino Reader onboarding redesign", <https://claude.ai/artifact/E4Rexseh9EEBtYwbDJgzak>, copied to `docs/design/dino-reader/2026-12-21-onboarding-redesign/project/`. Older slices' canvases are not changed.

## Decisions

### Owner, 2026-12-21 (the request)

Rules for the whole flow:
1. No going back. No back button, and system Back, swipe and Esc do nothing during setup.
2. Nothing blocks Continue. It is always enabled; every step can be passed without doing anything.
3. The lock does nothing during setup and the tour: no auto-lock, no gate.
4. Only text that matters: one heading, at most one short line under it. No "Step 3 of 6" label; a thin 5-segment progress bar only.
5. Every screen fits an iPhone 8 (375×667) with nothing cut off.

Setup:
- O1 Choose your language: the app's languages (`LanguageNames.All`), each with its round flag, in 2 columns, the phone's language pre-selected. Tapping a language saves it and moves on. No Continue button.
- O2 Stories in: the same list. The app language is ticked and can't be unticked; up to 2 more (`StoryLanguageSet` rules). Continue.
- O3 Hear Dino read: the bundled Three Little Pigs straw-house page, the sentence highlighted, a voice tag (Wolf). With 2 or more story languages, a language switch with flags on the picture replays the page in the other language. Continue.
- O4 Read Pip's line: the same page, Pip's line, a big record button with "Skip" beside it. Recording then moves on; Skip moves on.
- O5 Notifications: "Yes, tell me" asks the OS; "Not now" doesn't. Save the answer and never ask again. The line about timing matches `tools/dino/new-books-push/send.mjs`; if the schedule changes, change this text.
- Removed: the music step. Music only plays in playlists (Slice 598). Slice 620 is dropped.

Tour (spotlight and pop-up, no buttons): the highlighted thing is the button; the parent taps it to go on. No Next, Got it or Done.
- T1 Store, "Free books" row. Tapping a free book adds it and moves on.
- T2 ⋮ on the first book. T3 Playlists tab. T4 Settings tab.
- T5 Lock, with a 0:30 timer chip at the top. Tapping the lock ends the tour and locks.
- Every spotlight and arrow is placed from the target's measured on-screen bounds in the same coordinate space as the overlay, including status bar and safe-area insets. Verify on an iPhone 8 and a Pixel.

Sizes: phones as drawn; iPad a centred 600 px column for setup and the bottom tab bar in the tour; Windows setup with picture or logo on the left and the step on the right, tour on the left rail; Duo unfolded setup with picture or list on one screen and the step on the other, tour across both screens with a narrow left rail, nothing on the fold, shelf books 2 + 2, Store two rows per screen, and the explanation card on the screen opposite the spotlight.

Old-app users (who skip setup): on the first grown-up unlock after the update, the notifications question, then the tour. Record that both happened and never show them again.

### Owner, 2026-12-21 ("approved. merge it", to the plan's four questions and its "decided without asking" list)

1. The sample page ships inside the app and is built here; Slice 596 keeps only its background downloads.
2. The step-4 recording is deleted when setup ends, as today.
3. The real alert changes to "New this week: <title>", with "and 2 more" when there are several.
4. Windows has no push (`NewBooksPushPlatform`), so it skips O5 and its bar has 4 segments.
5. A tour stopped half way (app closed) carries on at the same step next time.

### Correction by this planning session, 2026-12-21

The plan asked whether to rename "Pip" to "Pim" and the owner approved "Pim". That question was wrong: I had read only the code's page-13 entry (`OnboardingDemo.cs:27`, Pim) and not Slice 596, where the owner names the straw-house page's speakers as the storyteller, Wolf and **Pip** (2026-12-10, "Use the published book's exact sentences"). The canvas is right. The heading is "Read Pip's line", and the name always comes from the bundled page's own speaker tag, so it cannot drift from the book.

### Decided by this planning session, 2026-12-21 (where the canvas and the owner are silent)

- The canvas draws 18 languages; the app has 21 (`LanguageNames.All`, Korean included; checked 2026-12-23). The list shows every app language and scrolls.
- The canvas wins on words where it differs from the request: T5 on phones and iPad adds "The timer at the top shows the time left."; Windows and Duo O3 add "Dino reads the story aloud while your child follows along in the pictures." above the three rows; Windows and Duo O5 show the timing text as rows ("When we tell you", "Your choice").
- "Your voice stays only on this phone / iPad / computer" follows the device kind; a Duo counts as a phone.
- O3 starts reading by itself and Continue works while it reads. Slice 596's "Skip, then Continue" label is superseded by rule 2 and the canvas.
- Usage counts: the setup steps keep `intro_step` with the new step names (no `books`), and the tour sends one `tour_step` per step reached, on production builds only, as the other events are.
- Pixel 10 Pro and Duo sizes on the canvas are estimates. Layouts follow width and fold state, never a device name; part E reads the real sizes from the vendors' published specs and `tools/emulator/fold-profiles.json` and corrects the test profiles.

## Design

Boards (file under `docs/design/dino-reader/2026-12-21-onboarding-redesign/project/`, link `https://claude.ai/artifact/E4Rexseh9EEBtYwbDJgzak#artboard-<name>`):

- iPhone 8: `Main` (O1), `i8_O2`, `i8_O3`, `i8_O5` (O4 Your voice), `i8_O6` (O5 Notifications), `i8_T1` to `i8_T5`.
- Pixel: `px_O1` to `px_T5`. iPad: `pad_O1` to `pad_T5`. Windows: `win_O1` to `win_T5`. Duo: `duo_O1` to `duo_T5`.
- File names skip `O4` and call the voice step `O5` and notifications `O6`; the board titles are right.

Words (English; every other app language is translated):
- O1 "Choose your language". O2 "Stories in" / "English is always on. Pick up to 2 more if you are bilingual and want to read the stories in different languages." (the language name is the app language) / "Continue".
- O3 "Hear Dino read", tag "Wolf", "Continue". Wide layouts add "Follow along / The line being read lights up in yellow.", "Who is talking / A tag shows which character is speaking.", "Switch language / Tap a flag to hear the same page in your other language."
- O4 "Read Pip's line", "Skip", "Your voice stays only on this phone."
- O5 "Tell you about new books?", example "New this week: <title>", "At most one alert a week, on Saturday evening, and only when there are new books. Turn it off any time in Settings.", "Yes, tell me", "Not now".
- T1 "Start with a free book" / "Tap one to put it on your shelf." T2 "More on every book" / "Tap ⋮ to record voices, move or remove a book." T3 "For bedtime and car rides. Dino reads your picks one after another." / "Tap Playlists to try it." T4 "Voices, languages and your plan." / "Tap Settings to look around." T5 "Lock before you hand it over" / "Then your child can only read. It locks itself after 30 seconds. The timer at the top shows the time left." / "Tap to make it ready for your child."
- Duo tour cards carry a 5-step bar and rows: T2 Record voices, Move, Remove; T3 Bedtime, Car rides, One after another; T4 Voices, Languages, Your plan (each row's line as drawn in `duo_T2` to `duo_T4`).

## Work

**A. Setup rules and steps 1-2**
**Touches, part A:** `src/Dino/DinoReader.Core/OnboardingDemo.cs` (over 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingShell.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstRunPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/FirstBooksPage*.cs`, `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**`, `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `worker/events.ts` (under 20 lines), `.maestro/dino/**`, `tools/desktop-vm/checks/**`, `tests/Dino/DinoReader.Tests/**`, `src/Dino/DinoReader.App/FirstBooksLoadCopy.cs`, `src/Dino/DinoReader.App/FirstBookPrefetch.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands*.cs` (under 20 lines), `src/Dino/DinoReader.App/Registration/*.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (under 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/FirstBooks.cs` (over 20 lines), `src/Dino/DinoReader.Core/DinoKeyMap.cs` (under 20 lines), `src/Dino/DinoReader.Core/UiUsage.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.github/workflows/dinoreader-ios-sim.yml` (under 20 lines), `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `tools/emulator/common.ps1` (under 20 lines), `tools/emulator/run-flows.ps1` (under 20 lines), `src/Dino/DinoReader.App/StoryLanguagesPage.cs` (under 20 lines), `src/Dino/DinoReader.App/StoreClient.cs` (under 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (under 20 lines), `.claude/test-map.json` (under 20 lines), `tools/desktop-vm/CLAUDE.md` (under 20 lines), `tools/desktop-vm/README.md` (under 20 lines), `docs/analytics/dino-session-queries.md` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/RecordSwipeBack.ios.cs` (over 20 lines), `tools/dino/ios-queue/queue.test.mjs` (under 20 lines)
**Waits for:** none

*Settled at the start of the build, 2026-12-24 (what A1 and A7 leave open):*
- With the books step gone, the shelf is empty when setup ends, until part D ends setup in the Store. So setup must not end on a locked empty shelf with no way to get a book: if the shelf holds no book, part A ends in the Store (unlocked, as a grown-up). With a book on the shelf it ends on the locked shelf, as today.
- Nothing downloads a book the grown-up did not choose: the first-book prefetch that starts after the story languages step goes with the picker.
- `books` leaves the app's step names. The Worker keeps accepting it as a retired name, as it does `corner`, because installed older versions still send it.

**Analytics, part A:** `intro_step` (existing; `language`, `story_languages`, `listen`, `voice`, `notifications`) and `story_languages_set` (existing) keep firing; the `first_books` screen name and its taps stop on purpose with the page.

- [x] **A1.** Smallest end-to-end piece: the step list becomes language, story languages, listen, voice, notifications (`OnboardingStep`, `Count`, `NumberOf`, `After`, `Saved`); the books step and `FirstBooksPage*.cs` go; a saved `books` step resumes at Listen. Until part B lands, Listen is skipped when no book is on the shelf, as today, so `main` keeps working.
- [x] **A2.** The bar: 5 thin segments, no label, the screen-reader text "Step n of 5" on the bar (4 where there is no push).
- [x] **A3.** No going back on any setup page: no back button, Android Back, the iOS edge swipe and Windows Esc do nothing (rule 1), on Android, iOS and Windows.
- [x] **A4.** O1 as `Main`: every app language with its flag in 2 columns, the phone's language pre-selected, a tap saves and moves on, no Continue.
- [x] **A5.** O2 as `i8_O2`: the app language ticked and fixed, up to 2 more, the line with the app language's name, Continue always live.
- [x] **A6.** Phone and iPad layouts as `i8_*`, `px_*`, `pad_*` (iPad: centred 600 px column); O1 and O2 fit 375×667 with the list scrolling inside the page.
- [x] **A7.** Strings in every app language, dead keys removed; `intro_step` names without `books` in `OnboardingDemo.cs` and `worker/events.ts`; the scripted flows and VM checks that wait on the books step updated; the onboarding lines of `src/Dino/DinoReader.App/CLAUDE.md` rewritten.

*Built (part A, 2026-12-25, PR #2495):*
- Setup steps are language, story languages, listen, voice, notifications. The first-books page is gone, with its 8 flows and strings.
- The bar is 5 thin segments (4 where there is no push: Windows, test and debug installs), with "Step n of 5" as screen-reader text.
- No setup page goes back on Android, iOS (both pop gestures off, and restored) or Windows.
- With an empty shelf the end of setup opens the Store unlocked; nothing is downloaded unasked; the Worker keeps accepting `books` as a retired step name.
- Language names shrink to fit. A tile that is off is disabled and dimmed to 0.45; a picked tile is spoken as "{0}, selected".

*Changed from the plan (part A):*
- Continue on the story-languages page has the 4 px edge of the mock; the other pages keep `CoralButton`'s default of 5.
- "Stories in" is worded "story languages" in hi, ja, ko, pl, ru, tr, uk and zh.
- The mock's spoken "English, always on" is "English: App language, selected" in the app.
- `FirstRunPage.xaml.cs` and `OnboardingSteps.Route.cs` are longer than the "under 20 lines" note in Touches.
- A7 names `worker/events.ts`; the list of step names is in `worker/events/lists.ts`.
- The Windows VM checks read the lock state from the lock's spoken name, press off-screen buttons through UI Automation, and wait 90 s for the first window (cold starts of 21 to 36 s were measured; cause not found).
- Left unused, to clean up later: the `allowQuick` path and `RemoveFromShelfAsync` in `StoreClient.cs`; `BookAccess.FirstRunOffer`; `FirstRunFailureOnce`, parts of `StoreRetry` and `StoreListingRules.ShouldRetry`, `FirstRunFailure`, `OutcomeWord` (tests only); `Answer-MicConsentPrompt` in `tools/desktop-vm/checks/_lib.ps1`.

*Checked (part A):*
- Emulator, all pass: onboarding phone, tablet (78.0 s, centred column), landscape, skip, one-language, two-languages, mic-refused, empty-shelf-store, notify-ask-onboarding.
- iOS simulator, pass: `ios-onboarding-phone` (run 51698563819) and `ios-onboarding-skip` (run 51702127803).
- Windows VM, pass: `dino-onboarding`, `dino-onboarding-keys`, `dino-onboarding-skip`, `dino-launch`.
- two-languages ran on `6eaa21cfd` and tablet on `50bd97fa4`. The others ran on `8a61711e7`, or on its app with the later check scripts for Windows; after that came only the removal of two unused strings, those scripts and merges of `main`.

*From review (part A):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/701a-high.md` findings 5/5 "a screen reader is not told which tiles are picked"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701a-check.md` findings 0/0 "Small findings 4 and 5 of the first review were not re-raised."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701a-check2.md` findings 4/4 "The VM check no longer proves those two buttons are reachable."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701a-check3-2.md` findings 0/0 "every line added by either parent is in the merge."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701a-check4.md` findings 0/0 "every non-blank line added by either parent is in the merge."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701a-check5.md` findings 2/2 "The catalogue table is broken by a stray `>` left from the hand resolution in 5130da260 (neither parent has it)."
- Applied: #1 and #2 (small, both in `docs/analytics/events.md`) of `701a-check5.md`.
- Applied: #1 and #2 (important) and #3 (small) of `701a-high.md`. The other small findings are listed below, not fixed.

#### Not yet verified

- [phone] The bar shows 5 segments on a push-capable build (a store-track install on the S21); test and debug installs have no push.
- [session] iPad look of the two language pages: `dinoreader-ios-sim` with an iPad device.
- [phone] The iOS 26 swipe on the setup's Record page on a real iPhone; an iOS 26 simulator could try the gesture first.
- [phone] TalkBack speech on the setup pages (S21) and VoiceOver speech (a real iPhone).
- [phone] Language names at 360 dp width (S21).
- [phone] Tiles dimmed once 2 more languages are picked (S21 or emulator screenshot).
- [session] Windows: a story language stays picked after Space (the VM check only presses it), read from the tile's state by a Windows VM check.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/StoreClient.cs:871 code left dead by the picker removal (`RemoveFromShelfAsync`, `allowQuick`, `BookAccess.FirstRunOffer`); left for a later cleanup, small (reviews/701a-high.md #4)
- src/Dino/DinoReader.App/OnboardingSteps.Route.cs:244 comments and docs still describe the old setup (also `Testing/CLAUDE.md`, `DinoTestCommands.FirstBooks.cs`, `StoreClient.cs`); wording only, small (reviews/701a-high.md #5)
- tools/desktop-vm/checks/dino-onboarding.ps1:33 `Press-Present` presses a button with empty bounds, so the check no longer proves "All books" and "Get" can be reached; check script only, small (reviews/701a-check2.md #1)
- tools/desktop-vm/checks/dino-keyboard.ps1:345 the Ctrl+L failure text and the comment at line 327 still name the `LockChip`; failure wording only, small (reviews/701a-check2.md #2)
- .maestro/dino/ios-onboarding-phone.yaml:5 the LIMIT comment still speaks of the removed "always on" chip text; comment only, small (reviews/701a-check2.md #3)
- tools/desktop-vm/checks/dino-onboarding-keys.ps1:1 the header says the check "returns at once" after a done first run, but it throws; comment only and older than this change, small (reviews/701a-check2.md #4)
- tools/desktop-vm/checks/dino-keyboard.ps1:267 will likely fail on the Store tab because `main`'s Windows Store hides the lock chip (not caused by this part; `Test-UnlockedCornerShown` can replace the check; found on the way, not run)
- tools/phone/check-flow-ids.mjs reports `FilterSheetKidsFavourite` as missing (`store-home.yaml`:104, `store-tablet.yaml`:148) because it cannot follow the id chosen by a condition at `src/Dino/DinoReader.App/Store/StorePage.Filter.cs`:226; the same on `main`, not caused by this part
- tools/desktop-vm/checks/dino-store.ps1:166 would tap the lock and lock an already unlocked Store, same cause (`Test-UnlockedCornerShown` can replace the check; found on the way, not run)

**B. Steps 3-4: the bundled page, listen and record**
**Touches, part B:** `tools/dino/onboarding-sample/` (new), `src/Dino/DinoReader.App/Resources/Raw/onboarding-sample/` (new), `src/Dino/DinoReader.Core/OnboardingDemo.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (over 20 lines), `src/Dino/DinoReader.App/DinoReader.App.csproj` (under 20 lines), `src/Dino/DinoReader.App/RecordPage.cs` (over 20 lines), `src/Dino/DinoReader.App/ReadingPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**`, `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `.maestro/dino/**`, `tools/desktop-vm/checks/**`, `tests/Dino/DinoReader.Tests/**`, `tests/Shared/Shared.Tests/AsyncGuardBaseline.txt` (under 20 lines), `src/Dino/DinoReader.Core/SentenceMarker.cs` (over 20 lines), `src/Dino/DinoReader.App/SentenceMarkerView.cs` (over 20 lines), `src/Dino/DinoReader.App/SentenceBoxes.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/IosTextLineSource.cs` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.claude/test-map.json` (under 20 lines)
**Waits for:** A

**Analytics, part B:** no new event name. A flag on the listen step also records `story_language_switched` with the picked language (tap or keyboard, no book, only when the language changes), so the counts show which language was chosen. The listen step counts the existing taps `language` (a flag), `stop` and `play` (Space on a keyboard) and `continue`; the voice step `record`, `stop` and `skip`; `intro_step` says how each step ended (`listen:tried`, `voice:tried` or `voice:skipped`). A refused microphone reads as `record` followed by `voice:skipped` with no `skip` tap. The page is never counted as a read or a book.

- [x] **B1.** A tool in `tools/dino/onboarding-sample/` copies the straw-house page's picture, text and clips for every story language out of `content/dino/three-little-pigs/` into `Resources/Raw/onboarding-sample/` with flat names (as Slice 596 item 1 planned; installed size under 2.5 MB). `OnboardingDemo` describes this one page; the step is never skipped and needs no internet.
- [x] **B2.** O3 as `i8_O3`: the page reads by itself, the sentence being read is highlighted, the tag shows the speaker, Continue is live from the start.
- [x] **B3.** With 2 or more story languages, the flag switch on the picture replays the page in the tapped language; with one, no switch.
- [x] **B4.** O4 as `i8_O5`: the same picture, Pip's line from the bundled text, the heading's name from the page's speaker tag, a 72 px record button with Skip beside it, the "stays only on this …" line by device kind. Stop after recording moves on; Skip moves on; a refused microphone moves on. The try is deleted when setup ends.
- [x] **B5.** Android, iOS and Windows tasks; strings in every app language; flows that expect `listen enter kind=Listen page=13` updated; the bundled-sample lines of `src/Dino/DinoReader.App/CLAUDE.md` (the one exception to "no book ships in the app", Slice 596 decision 1).

*Built (part B, 2026-12-25, PR #2523):*
- The bundled page is page 5 of The Three Little Pigs: 134 files, 2,490,158 bytes, 22 languages. `build-sample.mjs` writes it; `OnboardingSampleTests` hold the 2.5 MB limit and that every language is complete.
- Listen and voice are two own pages on one shared layout; neither uses the reading or the record page, and their onboarding modes are gone from both.
- The try is one file in the cache. It is deleted when the step ends, and again at the next setup step or gallery if that failed. Leaving the app while recording drops the take.
- The Windows keys check now covers the listen and voice pages, which part A left open.
- `OnboardingListenPage` reads the bundled page by itself; `SentenceMarkerView` draws a rounded marker behind the sentence being read, from the line boxes `SentenceBoxes` reads on each platform.
- The listen page's text panel is sized from a measure of its words (`FitPanel`, `OnboardingLayout.ListenPanelHeight`), not from layout.
- `OnboardingVoicePage` is one screen: Record, then Stop, with Skip as a plain text link beside it.

*Changed from the plan (part B):*
- The sample's files are named `onboarding-<name>` on disk, because the Windows package did not honour the csproj `LogicalName` rename; `sample.json` names its clips without the prefix.
- The Record button is added before Skip (the columns place them), so that Enter records on Windows.
- The voice line sets no `LineHeight`: the font's own spacing already matches the mock.

*Settled while building (part B; the mock does not show these):*
- While recording, the button is a white square on red.
- The storyteller's lines show no speaker tag.
- With 3 story languages the flags stack in a column at the picture's right edge.
- A page text that is too long scrolls inside its panel.
- The speaker keeps the book's own name ("Pip") in every language.
- The iPad has its own wording for "stays only on this iPad".
- The new texts were translated in the build; Farsi is not read by a person yet.

*Known and left (part B):*
- Unused now, outside Touches: `FirstBooksDemo.PageFor` in `FirstBooks.cs`, the onboarding case of `RecordStepRules.ShownFor`, `ReadOrigins.Wizard`; `ReadingPage` keeps two small stubs that `OpenBookLayout.cs`, `ReadAloudService.cs` and `StoryLanguageChoice.cs` still call.

*Checked (part B):*
- Android emulator: `onboarding-two-languages` PASS (121.5 s) and `onboarding-phone` PASS (262.3 s) on 0c64998d7; `onboarding-skip` PASS (137.0 s), `onboarding-mic-refused` PASS (121.4 s), `onboarding-one-language` PASS (78.9 s) and `onboarding-empty-shelf-store` PASS (199.9 s) on fededd136 (evidence: `D:/ReadTheStupidText-worktrees/reviews/s701b-device/run4`).
- iOS simulator, run 51795126523 on fededd136: `ios-onboarding-phone` PASS (328 s) and `ios-onboarding-skip` PASS (102 s); the voice step screenshot was looked at and matches the mock. The run before it (51783543577, on 0c64998d7) failed `ios-onboarding-skip` with a lost Maestro driver; the cause is not proven.
- Windows VM on 0c64998d7: `dino-onboarding` PASS and `dino-launch` PASS; `dino-onboarding-keys` FAIL (Enter on the voice step went to Skip; fixed in fededd136) and `dino-record` FAIL at key R.
- Windows VM rerun on fededd136, all pass: `dino-onboarding-keys`, `dino-onboarding-skip`, `dino-onboarding`, `dino-launch` and `dino-record` (evidence: `D:/ReadTheStupidText-worktrees/reviews/701b-vm/run6`). Record has the focus ring on the voice page. An earlier rerun (run5) failed while the PC was at 100% CPU; Windows' microphone prompt was not on screen 118 s after Enter and was there at 240 s, and the check script waits 6 s for it.
- `dino-record` passed key R by the "Microphone is off" alert: the VM has no microphone.
- Analytics: each event on part B's Analytics line has its row in `docs/analytics/events.md`.

*From review (part B):*
- review read: `D:/ReadTheStupidText-worktrees/reviews/701b-high.md` findings 8/8 "A flag tap does not record which language was chosen."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701b-check.md` findings 2/2 "exceed the 30-line method rule."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701b-device-check.md` findings 2/2 "The panel keeps a fixed height"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701b-device-check2.md` findings 1/1 "a held Enter that left the listen step can press Record on the voice page."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701b-merge-check.md` findings 0/0 "comparing each group's filters and other values as sets gives 0 mismatches"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701b-merge-check-2.md` findings 0/0 "all 403 filtered class names exist"
- Applied: #1 to #4 (important) of `701b-high.md`, in 82cf741bb; #8 of it (small, the old note in `tools/desktop-vm/CLAUDE.md`), with these docs.
- Applied: #1 (important) of `701b-check.md`, in e41fa63f0. The other small findings are listed below, not fixed.

#### Not yet verified

- [session] iOS: the look of the listen page and its language flags. Run 51795126523 took no screenshot of it: the flow's two listen shots run only when `OnboardingLanguage-zh` is visible, and that block was skipped; why is not checked.
- [session] iOS and Windows: the sentence marker's timing against the voice, by eye.
- [phone] The listen page in Farsi or Arabic and in Chinese, Japanese or Korean (S21 or emulator screenshots).
- [phone] Rotation and a text size change in place on the listen page.
- [session] Windows: a real recording on the voice step and the Record screen (the VM has no microphone).
- [session] Windows: the listen page's read is not heard (the VM has no sound).

The four-segment progress bar in these runs is by design (no push there), not a check.

#### Small review findings (not fixed)

- 7 lines, moved to docs/plan/small-findings.md.

#### For CLAUDE.md (lifted 2026-12-25)

- `src/Dino/DinoReader.App/CLAUDE.md`: The Windows package does not honour a `MauiAsset` `LogicalName` that renames a file: name the file on disk what the app opens (`DinoReader.App.csproj`, `OnboardingDemo.AssetPrefix`). (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)
- `src/Dino/DinoReader.App/Platforms/Windows/CLAUDE.md`: The first button added to a page gets the first focus: add the one Enter should press first and place it with the grid's columns (`OnboardingVoicePage.BuildButtons`). (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)

#### Outside this slice: animal sounds on Windows (planned as Slice 745)

The csproj item for the animal sounds (`LogicalName="animal-%(Filename)%(Extension)"`) has the same Windows naming fault: Windows packages hold `pig.m4a` while the app opens `animal-<kind>.m4a` (`AnimalSoundClips.AssetNameOf`, `ReadingClips.cs:67`), so animal sounds are likely silent on Windows. Read from the package and the code, not heard on a device.

Recorded in `plan.md` *Outstanding work* (index pass, 2026-12-25); no slice yet.
Moved (plan cleanup, 2026-12-25) to its own slice, Slice 745, "Dino: animal sounds play on Windows".

**C. Step 5: notifications and the alert text**
**Touches, part C:** `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (over 20 lines), `src/Dino/DinoReader.App/NewBooks/NewBooksPushController.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**`, `tools/dino/new-books-push/**`, `.maestro/dino/**`, `tests/Dino/DinoReader.Tests/**`
**Waits for:** A

- [x] **C1.** O5 as `i8_O6`: heading, the example alert with a real book title, the timing line, "Yes, tell me" (asks the OS) and "Not now" (does not). The answer is saved in the existing push choice and the page never shows again. Android and iOS; Windows has no step.
- [x] **C2.** `send.mjs` and `strings.mjs` send "New this week: <title>", and "<title> and N more" for several, in every app language; the 12-hour life, Saturday 17:00 local and "nothing when there are no new books" stay.
- [x] **C3.** A comment in `send.mjs` and one beside the O5 string name each other, so a schedule change changes the text; a test fails when the string's day differs from `SATURDAY`.

*Built (part C, 2026-12-25, PR #2527):*
- The page is redrawn from the `i8_O6`, `px_O6` and `pad_O6` boards, for the last setup step and for the first unlock (no step bar there).
- The example card names the newest book in the Store, with its cover; with no Store it keeps the sample title over a tinted placeholder.
- After "Yes" the page waits only for the phone's permission pop-up; the topic is joined in the background (Slice 709's rule, kept).
- The alert's title is "Dino" (its own spelling in Persian and Arabic); the body names the newest book and, for several, how many more, in 22 languages.
- No analytics event is added or changed.

*Changed from the plan (part C):*
- `tools/emulator/screenshot-frames.json` changed too (not in Touches); `NewBooksPushController.cs` is not changed by this part.
- A week begun by the old sender, with no headline saved, takes it from the store list; a test send with no batch names the newest book in the store.
- The comment at `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs`:11 still names the old mock `NotifyAskUnlock`; wording only, left.

*Checked (part C):*
- Android emulator, debug build of `6e5135c1a`, pass: `notify-ask-onboarding` (220 s), `notify-ask-blocked-onboarding` (105 s), `notify-ask-stalled` (237 s), `notify-ask-unlock` (305 s, second run).
- The first run of `notify-ask-unlock` failed before the notification page: the shelf took about 78 s against a 60 s wait on a PC at full load.
- iPhone simulator, `ios-notify-ask-unlock`, same commit: pass on the second run (233 s, run 51798799851); the first (run 51793325749) stopped at the shelf before this page.
- The page was looked at in English on one phone size, on Android only, from the onboarding and the unlock flow: nothing cut off apart from the card's shadow.

*Merge timing (part C):* merge before 26 December 2026 03:00 UTC or after 27 December 05:45 UTC, or already announced books are counted once more (review finding 2, `send.mjs`).

*Watch:* the first Saturday send after the merge carries the new alert text.

#### From review (part C)

- review read: `D:/ReadTheStupidText-worktrees/reviews/701c-high.md` findings 3/3 "it waits on the sync gate (behind a start-up call), then enables push and subscribes to the topic"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701c-check.md` findings 0/0 "A failed join keeps the saved yes and no saved topic"
- Applied: #1 (important) of `701c-high.md`, the page waiting for the topic join with nothing on screen; the check pass on the fix found nothing.
- Small, seen in the emulator shot (not from a review file), not fixed: on Android the example alert card's shadow (`CardShadow`, `OnboardingNotifyPage.cs`) is cut off at the card's own rectangle, so faint square corners show left, right and below and there is no shadow under the card. Cosmetic.
- Skipped #2 (`reviews/701c-high.md`): "an old-shape week state can be recounted to include books already announced." - small, listed and not fixed in the PR that found it; it is a one-time transition that a merge before 26 December 2026 03:00 UTC or after 27 December 05:45 UTC avoids
- Skipped #3 (`reviews/701c-high.md`): "the blocked state can leave an empty tinted panel." - small, listed and not fixed in the PR that found it

#### Not yet verified

- [phone] `notify-ask-blocked-unlock` on Android: never started (three runs had no time left, the fourth could not install on a freshly booted emulator). `notify-ask-blocked-onboarding` and `notify-ask-unlock` passed separately.
- [session] The page on a 375x667 phone in the longest language.
- [phone] The page with large text.
- [session] The page's column on an iPad.
- [phone] The page in a right-to-left language.
- [phone] How the blocked state looks: the flow checks it, no picture was taken.
- [phone] A real weekly alert arriving with the new text (the first Saturday send after the merge).

#### Small review findings (not fixed)

- tools/dino/new-books-push/send.mjs:88 an old-shape week state can be recounted to include books already announced; a one-time transition, see the merge timing above, small (reviews/701c-high.md #2)
- src/Dino/DinoReader.App/OnboardingNotifyPage.cs:203 the blocked state can leave an empty tinted panel with very large text or a short window, small (reviews/701c-high.md #3)

#### For CLAUDE.md (lifted 2026-12-25)

- (`src/Dino/DinoReader.App/CLAUDE.md`) The notifications page's example card is the real alert: `NewBooksPush_AskApp` and `NewBooksPush_AskCard` in each `NewBooksPush*.resx` equal `title` and `one` of that language in `tools/dino/new-books-push/strings.mjs`, and `NewBooksPush_OfferBody` names the day of `SATURDAY` in `send.mjs`. Change them together (`NewBooksPushTextTests`). (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)
- (`.claude/skills/add-dino-language/SKILL.md`, step 2, the new-books notification lines) A new language's `strings.mjs` entry is `title`, `one`, `several`; `title` and `one` are word for word the app's `AskApp` and `AskCard`, and `OfferBody` names Saturday as `NewBooksPushTextTests` can find it (the culture's day name, or add the code to `InflectedLastLetter`). The "language counts" and "no test fails" wording there is out of date: `send.test.mjs` reads the codes from `AppLanguage.cs` and fails without the entry. (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)

**D. The tour on phones and iPad**
**Touches, part D:** `src/Dino/DinoReader.Core/TourGeometry.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourSteps.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/LockClock.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/` (new), `src/Dino/DinoReader.App/ViewPlace.cs` (under 20 lines), `src/Dino/DinoReader.App/ShelfMenuTip.cs` (over 20 lines), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/LockTimer.cs` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Home.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Route.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**`, `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `worker/events.ts` (under 20 lines), `.maestro/dino/**`, `tests/Dino/DinoReader.Tests/**`
**Waits for:** A
*Widened at the claim, 2026-12-25 (what D5 removes and the analytics need):* `src/Dino/DinoReader.Core/ShelfMenuTipRule.cs`, `src/Dino/DinoReader.Core/UsageEvent.cs`, `src/Dino/DinoReader.Core/UiUsage.cs`, `src/Dino/DinoReader.App/StoryActions.cs`, `src/Dino/DinoReader.App/Testing/**`, `src/Dino/DinoReader.App/OnboardingSteps.cs`, `src/Dino/DinoReader.App/LockBar.cs`, `src/Dino/DinoReader.App/UiUsage.cs`, `src/Dino/DinoReader.App/App.xaml.cs`, `src/Dino/DinoReader.App/Platforms/**`, `worker/events/**`, `worker/events.test.mjs`, `docs/analytics/events.md`, `tools/emulator/**`, `tools/phone/**`, `.github/workflows/dinoreader-ios-sim.yml`, `.claude/test-map.json`, `tests/Shared/Shared.Tests/*Baseline.txt`
*Added while building, 2026-12-25 (essential, said in the PR comment):* `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (its two `ArmMenuTip` calls went with the tip), `tools/desktop-vm/checks/dino-onboarding-keys.ps1` (the first-run check sets the tour done at its start).
*Added with the device look fixes, 2026-12-25:* `src/Dino/DinoReader.App/TileOverlay.xaml`, `src/Dino/DinoReader.App/TileOverlay.xaml.cs` (T2's ring is measured on the ⋮'s white circle).

- [x] **D1.** Smallest end-to-end piece: one overlay that dims the screen, cuts a hole at a target and lets only a tap on the target through. The hole and arrow come from the target's measured bounds converted into the overlay's own coordinate space on Android, iOS and Windows (`ViewPlace` gains the overlay's screen origin on iOS and Windows; no fixed 48/8/34 sizes). Setup ends in the Store with T1 on the "Free books" row.
- [x] **D2.** The step list in Core (`TourSteps`): T1 to T5, the saved step (a closed app resumes at the same step), and "done" stored once. `tour_step` usage on production builds.
- [x] **D3.** T1: a tap on a free book in the row puts it on the shelf with no detail page and opens the shelf. T2: the ring on the first book's ⋮; the tap opens the menu and moves on. T3 and T4: the ring on the Playlists and Settings tabs; the tap opens the tab and moves on. T5: the ring on the lock with the 0:30 chip; the tap ends the tour and locks.
- [x] **D4.** The lock is held from the first setup page until T5's tap: no auto-lock, no gate, the 30-second clock starts only after the tour (`LockClock`, `LockTimer`).
- [x] **D5.** `ShelfMenuTip` and `OnboardingShelfHighlight` are removed with their strings and rules; the Slice 618 flow is replaced by the tour flow.
- [x] **D6.** Phone and iPad pop-ups as `i8_T*`, `px_T*`, `pad_T*` (iPad: bottom tab bar); pop-up never covers its target; strings in every app language; Farsi and Arabic keep the layout unmirrored where `src/Dino/DinoReader.App/CLAUDE.md` says so.

*Built (part D, 2026-12-25, PR #2564):*
- The five-step tour on Android and iOS, with the step saved and the tour resuming after the app is killed.
- The lock is held from setup until the T5 tap.
- `ShelfMenuTip` and `OnboardingShelfHighlight` are removed.

*Changed from the plan (part D):*
- The 0:30 chip is drawn over the real lock chip next to the title, not at the top right as `px_T5` draws it, because that is where the real chip is.

*Found on devices and fixed (part D):*
- The tour card never appeared, on Android and iOS: the hidden layer was never laid out, so it had no size to measure a target into. The layer now stays on the page with its parts hidden.
- T1's ring touched the screen edges and crossed the "Free" badges.
- T2's ring sat 4 px right of the menu circle.
- T5's chip covered the "Settings" title.

*Checked (part D):*
- Android emulator, tour flow PASS on ebe9dd6: steps 1 to 5, the app killed at T3 and resumed, the lock held, done.
- Android emulator, an extra temporary run on 1e9a6e4 (not a kept flow): a book opened mid-tour and the app killed inside it, then the tour resumed at step 3 and the lock worked again.
- iOS simulator, run 51852483402: T1, T2, T3, kill and resume, T4 and the T5 layer seen in screenshots. Its rerun after a flow-only assert fix is run 51855474405.
- iOS simulator, run 51855474405 (bdc992e14): PASS, the whole tour flow: steps 1 to 5, the app killed at T3 and resumed, the 35 s hold at T5, the lock tap, then an unlock that locks again by itself.
- Windows VM: `dino-onboarding-keys` and `dino-onboarding` PASS (both skip the tour).
- Tour unit tests: 101 of 101.

*Settled while building (part D):*
- **The lock is never left open, by construction.** `TourLockHold` (Core) is a set of the surfaces really on screen (setup, the layer, a step's own surface); the hold is a function of that set, and `TourLock` is the one place that takes a `LockHolds` token (when the set turns non-empty while unlocked) and the one place that lets go of it (when it turns empty). Every way out ends in the same few calls: the page disappears (`Detach`), the shelf locks (`OnLocked`, also from `GrownUpMode.PropertyChanged`), an exception in the layer (reported as a `TapFailed` fallback, layer down, surfaces left, three in a row rest the tour until the page appears again), a target that cannot be measured (`Remove`). `LockClock` ends every hold on every lock and unlock too, so a stale token cannot keep the shelf open; after an unlock the hold is taken again (`TourLock.Renew`).
- **The layer is never up without a tappable target.** `TourOverlay` is built down (every part hidden, no input of its own, never hidden as a whole) and shows only after `Place` measured the target this pass (`TourGeometry.Visible` and `Layout`, null for NaN, zero, off-layer or a sliver under 8 dp). A missing target (Store offline or loading, no free books, an empty shelf at T2) leaves nothing on screen, the normal clock (30 s, 120 s in the Store) and the saved step; the tour looks again while a gallery page carries it (every 400 ms, backing off to 5 s), and at each tab, size and unlock change. T2 with an empty shelf therefore waits without wedging anything.
- **Resume is at the first grown-up unlock, not at the start.** A kill keeps the saved step; the next start is locked as always, and the first unlock through the real gate shows the layer at the saved step (T1 and T2 bring their tab to the front once). Opening the tour without the gate on a restart would hand an open shelf to whoever starts the app. Part F's old-app users use the same path.
- **T5 order:** the layer and the hold go, then `TourProgress.Complete` stores done (done first, then the saved step cleared: a kill between the two writes still reads done), then `tour_step done` is counted, then the lock locks. A kill before the done write resumes at T5; after it, the shelf is locked and the tour is over.
- **T1:** a tap on a free book in the row counts one `book` press, puts it on the shelf through the store's own `GetAsync` (no detail page), shows a loading state over the page after 500 ms (the shared wait overlay, never over another wait), ignores a second tap while it downloads, and opens the shelf. A failed or cancelled download leaves the tour at T1 and the row offers Try again. A free book already on the shelf moves on at once.
- **T2:** the tap opens the book's menu and the tour moves on at once; the layer waits while the menu is open (it is the step's own surface, which holds the lock) and T3 shows when it closes.
- **Back and Esc** do nothing while the layer is up (they never escape into an unlocked app); the ringed control is the way on, and a tap on the dimmed area or the pop-up is swallowed without counting and without restarting the lock time. Ctrl+L at T5 is the lock tap.
- **No new control name:** the taps on the targets are the usual `book`, `book_more`, `tab_playlists`, `tab_settings` and `open_corner` presses; `tour_step` (detail `free_book`, `book_menu`, `playlists`, `settings`, `lock`, `done`) is counted when a step is reached in a run of the app and when the tour ends.
- **Hole and ring from measure only:** the hole is the target's measured bounds grown by 3 dp (the ring's width) and kept 8 dp from the screen's sides; the Free books row keeps 8 dp under its cards so T1's ring passes below the badges; a round control (the ⋮) gets a round ring, centred on its white circle and inside its tap area, others a 20 dp corner at most; the four dimming rectangles leave the corners of the hole's rectangle undimmed, so a drawn corner patch (`HoleCorners`) dims them. The T5 chip is drawn over the real lock chip's measured bounds, as wide as it and 36 dp high, with `0:30` from `LockClock.DefaultSeconds`.
- **Flows:** every flow that walks the first run for another reason sets the tour done at its start (`helpers/tour-done.yaml`, hook `tour mode=done`, Windows `tour.request`); the tour has `onboarding-tour.yaml` and `ios-onboarding-tour.yaml`. The Slice 461 flow lost its highlight half.
- **Left for later parts:** nothing for installs that did not just finish the new setup (part F), and no Windows or Duo look (part E): the Windows build gets the same card over a rail whose items are measured the same way.

#### From review (part D)

- review read: `D:/ReadTheStupidText-worktrees/reviews/701d-high.md` findings 7/7 "SyncStepSurface holds the lock clock for as long as the book sheet (BookInfo) is open"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701d-medium.md` findings 4/4 "T1 can therefore be marked done on an install that never chose a book."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701d-check.md` findings 3/3 "the hold is let go for one poll after setup and between steps, against the comment."
- review read: `D:/ReadTheStupidText-worktrees/reviews/701d-check2.md` findings 2/2 "at T2 the hole still reaches past the 48 dp tap area of the dots button"
- Applied: #1 (important) of `701d-high.md`: only the book sheet that the T2 tap opened holds the lock, and only until it closes. With it #7: T2 moves on only when the sheet opened.
- Applied: #4 (small) of `701d-high.md`: a free book that reaches the shelf by any route completes T1, the Store is pulled to the front at most once per run, and looking for a missing target backs off.
- Applied: #1 (important) of `701d-medium.md`: a free row that is missing only because the Store tab is hidden no longer completes T1.
- Applied: #1 (important) of `701d-check2.md`: T2's hole stays inside the ⋮'s tap area.
- Skipped #2 (`reviews/701d-high.md`): "Ctrl+Tab keys still switch tab under the layer" - small, not fixed
- Skipped #3 (`reviews/701d-high.md`): "A lock press with no layer up (T5 target not measured) also ends the tour without T5 ever showing." - small, not fixed
- Skipped #5 (`reviews/701d-high.md`): "BeginAfterSetup counts tour_step free_book when setup ends, before the layer is ever shown" - small, not fixed
- Skipped #6 (`reviews/701d-high.md`): "Tests cover only the Core pieces (TourLockHold, TourSteps, TourGeometry)." - small, not fixed
- Skipped #2 (`reviews/701d-medium.md`): "That is the intended trade-off, but no hint is shown." - small, not fixed
- Skipped #3 (`reviews/701d-medium.md`): "so the ring can show up to 5 s late." - small, not fixed
- Skipped #4 (`reviews/701d-medium.md`): "`_baseline` is never reset except by the test rewind." - small, not fixed
- Skipped #1 (`reviews/701d-check.md`): "the hold is let go for one poll after setup and between steps" - small, listed and not fixed: that pass had no important finding
- Skipped #2 (`reviews/701d-check.md`): "a screen reader can read the pop-up while nothing is shown, then stay silent when it appears." - small, listed and not fixed: that pass had no important finding
- Skipped #3 (`reviews/701d-check.md`): "the class comment still says an unmeasurable target removes the layer." - small, listed and not fixed: that pass had no important finding
- Skipped #2 (`reviews/701d-check2.md`): "with a large system text size the "0:30" digits can be clipped top and bottom." - small, listed and not fixed in the PR that found it

#### Not yet verified

- [session] iPad: the tour's look against the `pad_T*` boards (iOS simulator with an iPad device).
- [session] The ring within 2 px of its button on an iPhone 8 size screen.
- [phone] A Farsi run of O2 and T5.
- [phone] TalkBack on the tour (S21) and VoiceOver (a real iPhone).
- [phone] The other Android flows this branch edited were not run.
- [session] Not checked against vendor docs (context7 quota used up): `UIView.ConvertPointToCoordinateSpace` and `UIScreen.CoordinateSpace`, `UIElement.TransformToVisual`, `PathF.AppendRoundedRectangle` with an EvenOdd fill, `AbsoluteLayout.SetLayoutBounds` and `SafeAreaEdges`.

#### Small review findings (not fixed)

- 11 lines, moved to docs/plan/small-findings.md

#### For CLAUDE.md (lifted 2026-12-26)

- (`src/Dino/DinoReader.App/CLAUDE.md`, the tour bullet) Never hide the tour layer as a whole: a hidden view is not laid out and has no size to measure a target into, so no card appears. Hide its parts and keep the layer itself input-transparent without cascade (`Tour/TourOverlay.cs`). This replaces that bullet's "built hidden" and "leaves no layer" wording. (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)

**E. Windows and Duo**
**Touches, part E:** `src/Dino/DinoReader.Core/WindowShape.cs` (under 20 lines), `src/Dino/DinoReader.Core/OnboardingLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/FoldLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/CornerLayout.cs` (over 20 lines), `src/Dino/DinoReader.Core/TourGeometry.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingShell.cs` (over 20 lines), `src/Dino/DinoReader.App/Tour/` (new), `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingListenPage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingVoicePage.cs` (over 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingSteps.Languages.cs` (over 20 lines), `src/Dino/DinoReader.App/CornerTabs.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/**`, `tools/emulator/fold-profiles.json` (under 20 lines), `tools/desktop-vm/checks/**`, `.maestro/dino/**`, `tests/Dino/DinoReader.Tests/**`, `.claude/test-map.json` (under 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)
**Waits for:** B, C, D
**Analytics, part E:** none: the same steps in another layout; `intro_step` and `tour_step` (existing) keep firing on Windows and the Duo.

- [x] **E1.** Windows setup as `win_O1` to `win_O6`: picture or logo on the left, the step on the right, the three rows on O3, 4 segments.
- [x] **E2.** Windows tour as `win_T1` to `win_T5`: the pop-ups point at the left rail items and the first book's ⋮.
- [x] **E3.** Duo setup as `duo_O1` to `duo_O6`: the picture or language list on one screen, the step on the other, nothing on the fold.
- [x] **E4.** Duo tour as `duo_T1` to `duo_T5`: a narrow left rail and no bottom bar, shelf books 2 + 2, the Store with two rows per screen, the card with its 5-step bar and rows on the screen opposite the spotlight.
- [x] **E5.** The real Pixel 10 Pro and fold sizes read from the published specs, written into the slice, and the emulator profiles corrected.
  *Device sizes (E5, vendor pages opened 2026-12-26):*

  | Device | Screen | Pixels | Diagonal | ppi | Page |
  |---|---|---|---|---|---|
  | Pixel 10 Pro | only | 1280 x 2856 | 6.3 in | 495 | support.google.com/pixelphone/answer/7158570 |
  | Pixel 10 Pro Fold | outer | 1080 x 2364 | 6.4 in | 408 | same |
  | Pixel 10 Pro Fold | inner | 2076 x 2152 | 8.0 in | 373 | same |
  | iPhone Duo | outer | 1398 x 2034 | 5.4 in | 460 | apple.com/iphone-duo/specs |
  | iPhone Duo | inner | 1878 x 2670 | 7.6 in | 430 | same |
  | Galaxy Z Fold8 | outer, inner | not published | 5.5 and 7.6 in | not published | samsung.com/uk/smartphones/galaxy-z-fold8/specs |
  | Galaxy Z Fold8 Ultra | outer, inner | not published | 6.5 and 8.0 in | not published | samsung.com/uk/smartphones/galaxy-z-fold8-ultra/specs |

  No vendor gives a dp or pt size. `tools/emulator/fold-profiles.json` gets a new `RTST_Pixel10ProFold` profile with the published pixels (dp at the file's 420 dpi, not a published density) and the iPhone Duo's published pixels in its note. The two Galaxy profiles keep the sizes the mocks draw, since Samsung publishes no pixels to correct them with.

*Built (part E, 2026-12-26, PR #2617, cloud batch):* E1 and E3 setup (`OnboardingShell.Paired.cs`, `OnboardingPairedParts.cs`, `OnboardingLayout.Paired`), E2 and E4 tour (`TourWideLayout.cs`, `Tour/*Wide*`, `TourRail.cs`, `CornerTabs.Stacked.cs`); strings in `Features/OnboardingWide*.resx` and `Features/TourWide*.resx` (translations not read by a speaker); VM checks extended to the Windows setup and tour; flows `dino-fold-onboarding-setup`, `dino-fold-onboarding-tour` and their iOS twins, also the flows `dino-fold-onboarding-relayout` and `dino-fold-onboarding-skip`; ten new rows in `tools/emulator/screenshot-frames.json`. It compiles for Android (Debug), iOS (managed) and Windows (Release test package) with 0 errors. The onboarding, tour and layout classes of `DinoReader.Tests` pass, 389 of 389. GitHub checks are green on 9e087ed70.

*Checked (Android emulator, 2026-12-26, Debug build of 9e087ed70):*
- 7 of 7 flows pass. At 2250x1688: `dino-fold-onboarding-setup`, `dino-fold-onboarding-tour`, `dino-fold-onboarding-relayout`, `dino-fold-onboarding-skip`. At 1080x2400: `onboarding-skip`, `onboarding-phone`, `onboarding-tour`.
- In the measured frames the ring's centre is within 2 px of the logged `TourRing` rectangle (3 px in one frame taken mid-relayout). This was measured against the logged rectangle, not the drawn button.
- Closing the app at T3 resumes at T3 (`onboarding-tour`, phone size).
- After the fix to the old-install tour (9b15aea30 plus that fix, at 2250x1688): the new flow `dino-fold-old-install-tour` passes (`chrome=rail railWidth=84 columns=4`, then T1 placed as a pair) and `dino-fold-onboarding-tour` passes again. The new flow was not seen failing on a build without the fix; the unit test was.

*Checked (Windows VM, 2026-12-26, Release package of 9e087ed70):*
- `dino-onboarding` (with its keys) and `dino-onboarding-skip` pass. Setup and tour were walked to the end; Esc did nothing on any step.
- `win_O1`, `O2`, `O3`, `O5` and `win_T1` to `T5` match their boards in layout, order and words, apart from the list below. There is no O6 on Windows (no push).

*Checked (iPad Pro 13-inch simulator held in the Duo shape, 2026-12-26, 9e087ed70):*
- `ios-fold-onboarding-setup` passes (run 51973469108). O1, O2, O3, O5 and O6 match the `duo_*` boards in layout, order and words, apart from the list below. This run does not show the iPad's own `pad_*` column.
- `ios-fold-onboarding-tour` passes (run 51975754407, second attempt). T1 to T5 match the `duo_*` boards on the rail, the card's side, its rows and words; every ring centre is within 1 px of the logged rectangle and sits on the drawn button. The shelf had one book, so the 2 + 2 layout was not on screen.

#### Differences from the boards (part E)

- There is no 1 px fold line.
- The purple pane stops at the status bar and, on iOS, about 24 pt above the bottom edge (O1, O2, O6).
- The tall picture pane on O3 and O5 crops Pip half off the left edge.
- "Switch language" is hidden with one story language.
- Duo story languages are in 3 columns only when the step's side is 430 to 479 wide, else 2.
- Reorder keeps the even grid during the Duo tour.
- The T1 ring edge cuts the title of the 4th free book.
- The app keeps its own labels: "Books" with the "Unlocked" chip where the board says "My stories", and "Unlocked" at the rail's foot where the board says "Lock".
- T4 and T5 sit over Playlists and Settings, because the taps really open them.
- The "0:30" chip is beside the title, not at the top right of the right screen.
- The language list scrolls: it has 22 languages and the board draws 18.
- The O3 card shows the whole page text.
- The O1 bar has 4 segments on test installs with no push (by design).
- The "Locked." toast crosses the fold.
- Behind the dimmed layer, the app's own pages still cross the fold: "All books" and the theme tiles in the Store (T1), the Playlists cards (T4), a Settings column (T5).
- The Store at T1 shows the rows its data has: three on the iOS test store, with blank covers on the free books at that moment.
- Windows shows the focus outline on the language list (O2), the text card (O3) and the microphone button (O5), and on the dimmed language picker at T1.
- Windows keeps its grey title bar with the caption buttons; the boards draw one tone.

#### Not yet verified (part E)

- [session] Windows: the tour's ring was not compared with its logged rectangle (that line is written only in Debug builds, the VM package is Release); the rings sit on their buttons by eye.
- [session] Windows: whether Enter opens the dimmed story-language picker during the tour's first step; its focus outline and tooltip were on screen.
- [session] iOS: `ios-onboarding-phone` on an iPad Pro 13 (the `pad_*` setup boards) and `ios-onboarding-tour` on an iPhone have not run. Their runs stopped before any flow started: 51968354618 (the simulator lost its runtime before the app launched) and 51980909802 (the cold-start step reached its 6 minute limit after the launch command returned; whether the app was alive was not read). Run both through `tools/dino/ios-queue/queue.mjs`: they wait in the queue as #62 (`ios-onboarding-tour`) and #65 (`ios-onboarding-phone`); `queue.mjs run 62 65` from a checkout of `main` carries them.
  - Updated 2026-12-26 (plan cleanup): #62 ran (run 52007285686): T1 to T5 and the lock tap passed, then the simulator died during the following unlock, so only that last part is unseen. #65 was running.
- [session] A fresh install with the network off walks all five setup steps and the page reads aloud (*Verification*): no flow or VM check in this record cuts the network.
- [session] The fold boards were looked at on contact sheets only, not one by one.
- [session] No flow or VM check takes a language, so Farsi O2 and T5 are not seen on the wide layout.
- [session] No flow asserts that the shelf tiles' fold padding is gone after the tour.
- [session] Vendor docs: `DisplayCutout.SafeInsetRight` is confirmed as used. `Element.ChildAdded` is confirmed as used, but its timing against the handler and `CollectionView` items is not.
- [session] The 213 px logo on the Windows and Duo setup may look soft (`dino_logo.png`, csproj).

#### Small review findings (part E, not fixed)

- 7 lines, moved to docs/plan/small-findings.md

#### From review (part E)

- review read: `D:/ReadTheStupidText-worktrees/reviews/701e-high.md` findings 5/5 "does not put the covers where boards duo_T2 to duo_T5 draw them"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701e-medium.md` findings 2/2 "the layer's cells sit about 23 px off the real covers"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701e-medium-2.md` findings 2/2 "only a test flow and its comments are affected"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701e-merge.md` findings 2/2 "begins from the gallery without a new chrome pass"
- review read: `D:/ReadTheStupidText-worktrees/reviews/701e-merge-2.md` findings 0/0 "PASS, no findings."
- Applied: #1 and #2 (important) of `701e-high.md`: the Duo tour shelf draws two pairs with the wide gap over the fold, and the T1 hint refreshes on fold and unfold.
- Applied: #2 (small) of `701e-medium-2.md`, with these docs: the line saying `screenshot-frames.json` had no entries is gone.
- Applied: #1 (important) of `701e-merge.md`: the old-install tour (part F) asks for the shelf's chrome when it begins (`GalleryPage.NotifyAsk.cs`), so an open foldable gets the narrow rail; test `TheOldInstallTourAsksForTheShelfsChromeWhenItBegins` and flow `dino-fold-old-install-tour`.
- Skipped #3 (`reviews/701e-high.md`): "Skip is a Start-aligned overlay in the same row as the full-width record block" - small, listed and not fixed in the PR that found it
- Skipped #4 (`reviews/701e-high.md`): "so no row here exercises a real Windows window size" - small, listed and not fixed in the PR that found it
- Skipped #5 (`reviews/701e-high.md`): "an allocation on the layout path for nothing" - small, listed and not fixed in the PR that found it
- Skipped #1 (`reviews/701e-medium.md`): "the layer's cells sit about 23 px off the real covers" - small, listed and not fixed: that pass had no important finding
- Skipped #2 (`reviews/701e-medium.md`): "keeps its fold padding after the tour until it is rebound" - small, listed and not fixed: that pass had no important finding
- Skipped #1 (`reviews/701e-medium-2.md`): "only a test flow and its comments are affected" - not a fault: `dino-fold-onboarding-setup` passed on the emulator on 9e087ed70, and the runner requires each `expect-log` line, `shape=split` among them
- Skipped #2 (`reviews/701e-merge.md`): "part E's `dino-onboarding-keys` now leaves it at T1" - small, listed and not fixed in the PR that found it

#### For CLAUDE.md (lifted 2026-12-26)

- (`tools/desktop-vm/CLAUDE.md`, the `dino-onboarding*` bullet) `dino-onboarding-keys` also checks on each of the four setup steps that the logo or picture is left and the step is on the right half, that the listen step says its sentence and three rows, and that no notifications step comes. It no longer sets the tour done: setup ends on the tour's first step in the Store (Esc does nothing, the corner stays unlocked) and it leaves it there. `dino-onboarding` walks the five-step tour: a tap on a free book (T1), the tour set done (`tour.request`) while the second book comes from All books, then from `step2` the dots button, Ctrl+2, Ctrl+4 and Ctrl+L, which locks. `dino-onboarding-skip` sets the tour done before it locks. (Slice 701: docs/plan/slices/701-dino-onboarding-redesign.md)

**F. Old-app users**
**Touches, part F:** `src/Dino/DinoReader.App/GalleryPage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Tour/` (new), `src/Dino/DinoReader.App/NewBooks/NewBooksPushController.cs` (under 20 lines), `src/Dino/DinoReader.App/OnboardingNotifyPage.cs` (under 20 lines), `src/Dino/DinoReader.App/NewBooks/GalleryPage.NotifyAsk.cs` (over 20 lines), `src/Dino/DinoReader.Core/NewBooksPush.cs` (under 20 lines), `src/Dino/DinoReader.Core/TourSteps.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/**` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/CLAUDE.md` (under 20 lines), `tools/desktop-vm/checks/**` (under 20 lines), `docs/analytics/events.md` (under 20 lines), `.maestro/dino/**`, `tests/Dino/DinoReader.Tests/**`
**Waits for:** C, D
*Widened at the claim, 2026-12-26:* `GalleryPage.NotifyAsk.cs` and `NewBooksPush.cs` decide what the first unlock shows, and `Testing/**` and the VM checks keep every other test flow, which skips the first run, out of the tour.

- [x] **F1.** (built; on 2026-12-26 the Android emulator and iPhone simulator flows reached the tour from the first unlock; the Windows check has not run) An install that never ran the new setup: at the first grown-up unlock, the notifications page (only if never answered, and not on Windows), then the tour from the Store. Both are recorded and never shown again, also when the app is closed half way (the tour resumes, the question does not repeat once answered).
- [x] **F2.** Android, iOS and Windows tasks; the `notify-ask-unlock` flow extended to the tour.
  - Android and iOS are built and their flows passed. The Windows check `tools/desktop-vm/checks/dino-old-user-tour.ps1` is written and has NOT RUN; it is listed under *Not yet verified* and does not hold the slice (plan cleanup, 2026-12-26).

*Built (part F, 2026-12-26):*
- An install with no tour state gets, at its first grown-up unlock, the notifications page (only if never answered, not on Windows) and then the tour from T1. A lock that closes the question starts no tour.
- An install that ran the new setup, or whose tour is saved or done, gets no second tour.
- For tests, `skip-first-run` now marks a never-begun tour as done; the tour and old-app flows opt in with `tour mode=reset`.
- Flows: `notify-ask-unlock.yaml` and `ios-notify-ask-unlock.yaml` go on to the tour; the new Windows check is opt-in.
- No new event: the old-app tour counts the existing `tour_step`.

*Checked (part F, on f0540616f):*
- The full `test-map` run passed (17 groups as GitHub jobs, 2 local); the Android, Windows x64 and iOS compile builds exit 0.
- Android emulator, 2026-12-26, 3 of 3 pass: `notify-ask-unlock` (the question is answered, then the tour's step 1 is reached; in the updater case there is no question and the tour is reached), `close-after-gate-no-crash` and `notify-ask-blocked-unlock` (no tour line in either).
- iPhone simulator, 2026-12-26: `ios-notify-ask-unlock` PASS in 264 s, queue #48, run https://github.com/elinsoft-ltd/ReadTheStupidText/actions/runs/51959937657. An earlier run, 51952076114, stopped at the first `StoryTile` wait, before any part F step; its cause is not known.
- Windows VM, `dino-old-user-tour`: NOT RUN. Four tries on 2026-12-26: the harness needs 8 GB of free memory and had 4.2 to 7.3 GB (another session was using the emulator), and once another slice held the PC lock.

#### From review (part F)

- review read: `D:/ReadTheStupidText-worktrees/reviews/701f-high.md` findings 4/4 "the tour begins after the question with no second check that the shelf is still unlocked"
- Skipped #1 (`reviews/701f-high.md`): "no second check that the shelf is still unlocked" - small, listed and not fixed: that pass had no important finding
- Skipped #2 (`reviews/701f-high.md`): "a tour that never began is not offered again until a lock and a new unlock" - small, listed and not fixed: that pass had no important finding
- Skipped #3 (`reviews/701f-high.md`): "RunUnlockStepsAsync is about 32 lines" - small, listed and not fixed: that pass had no important finding
- Skipped #4 (`reviews/701f-high.md`): "is covered only by source-text tests" - small, listed and not fixed: that pass had no important finding

#### Not yet verified

- [session] Windows VM: the old-app user's tour at the first unlock, never run: `tools/desktop-vm/Invoke-DesktopTest.ps1 -App dino -Package <Release test MSIX> -Check dino-old-user-tour`.

#### Small review findings (not fixed)

- 4 lines, moved to docs/plan/small-findings.md

## Verification

- Unit tests (`tests/Dino/DinoReader.Tests`): the step list and resume from every old saved step; the bar's count with and without push; `StoryLanguageSet` with the fixed app language; the bundled sample matches the published page's text and clips in every language; `TourSteps` order, resume and done-once; `TourGeometry` hole and pop-up placement for a target at each edge at 375×667, 412×915, 834×1194, 1280×800 and a folded pair; the lock held through setup and tour; the old-user rule; the alert text for 1 and 3 books; `LocalizedUiTests`, `NoHardCodedUiTextTests`, `UsageEventTests` green. `tools/dino/new-books-push` and `worker` tests green.
- Fresh install, network off, on an iPhone 8-size screen and a Pixel: all five setup steps pass with no input but Continue, Back does nothing, nothing is cut off, and the page reads aloud.
- The ⋮ ring: a screenshot on an iPhone 8-size screen and a Pixel shows the ring centred on the real button within 2 px, and the same for the tab and lock rings.
- The tour end to end on Android and iOS (free book lands on the shelf, each tap moves on, the lock tap locks, no auto-lock before it); closing the app at T3 resumes at T3.
- iPad simulator, the Windows VM and a fold emulator: each board compared with its screenshot.
- An install upgraded from the current store build: first unlock shows the question, then the tour, once.
- One run in Farsi for O2 and T5.

## Not in this slice

- Background downloads, the clock covers and the slow-internet pop-up: Slice 596.
- Any music in setup (Slice 620, dropped).
- A way to replay the tour from Settings.

## Review

- `D:/ReadTheStupidText-worktrees/reviews/701a-high.md` (part A, level high): 2 important, both fixed; 3 small, 1 fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701a-check.md` (level medium): 0 important, no findings.
- `D:/ReadTheStupidText-worktrees/reviews/701a-check2.md` (level medium): 0 important, 4 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701a-check3-2.md` (level medium, a merge commit only): 0 important, no findings. A copy of `701a-check3.md` with its last two sections in the order the merge check reads.
- `D:/ReadTheStupidText-worktrees/reviews/701a-check4.md` (level medium, the next merge commit only): 0 important, no findings.
- `D:/ReadTheStupidText-worktrees/reviews/701a-check5.md` (level medium, the last two merge commits): 0 important, 2 small, both fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701b-high.md` (part B, level high): 4 important, all fixed in 82cf741bb; 4 small, 1 fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701b-check.md` (level medium): 1 important, fixed in e41fa63f0; 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701b-device-check.md` (level medium, for 0c64998d7): pass, 0 important, 2 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701b-device-check2.md` (level medium, for fededd136): pass, 0 important, 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701d-high.md` (part D, level high): 1 important, fixed; 6 small, 2 fixed (#4, #7).
- `D:/ReadTheStupidText-worktrees/reviews/701d-medium.md` (level medium): 1 important, fixed; 3 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701d-check.md` (level medium, on the tour layer device fix): 0 important, 3 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701d-check2.md` (level medium, on the device look fixes): 1 important, fixed; 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701e-high.md` (part E, level high): 2 important, both fixed; 3 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701e-medium.md` (level medium, on the fixes): 0 important, 2 small, none fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701e-medium-2.md` (level medium, on the fixes up to 9e087ed70): 0 important, 2 small; #2 fixed in these docs, #1 not a fault.
- `D:/ReadTheStupidText-worktrees/reviews/701e-merge.md` (level medium, on the merge of main 9b15aea30): 1 important, fixed; 1 small, not fixed.
- `D:/ReadTheStupidText-worktrees/reviews/701e-merge-2.md` (level medium, on that fix): 0 findings.
- `D:/ReadTheStupidText-worktrees/reviews/701f-high.md` (part F, level high, on f0540616f): 0 important, 4 small, none fixed.
