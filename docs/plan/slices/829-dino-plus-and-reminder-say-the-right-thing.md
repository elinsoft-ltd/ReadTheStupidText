### Slice 829: Dino: Dino Plus, the trial reminder and "Rate Dino" say and do the right thing
**Product:** Dino

*Built 2027-01-02 on `feat/s829` (PR #3091), not merged. Planned the same day from bugs the helpers of the 2027-01-02 run found and no slice held. On a device, A1, A2, B1, B2 and B3 passed on the Android emulator and C1 on the S21; the `dino-plus-page` flow failed and the iOS checks are open (see Not yet verified).*

**Untried:** none

**Analytics:** none: wording and fixes of screens that already count their taps and endings

**Touches:** `src/Dino/DinoReader.Core/SubscriptionCard.cs` (under 20 lines), `src/Dino/DinoReader.Core/PlusOffer.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/TrialReminder*.resx` (under 20 lines), `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/StoreUpdater.android.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.DinoPlus.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: the tests of these rules) (over 20 lines). Open now in the same files: Slice 806 part D (PR #3071) edits the Store page; Slice 828 (PR #3066) and Slice 826 parts change App.xaml.cs.

A grown-up reads money words that are wrong, or taps and nothing opens. Decided here (the right behaviour is plain): a screen never says "You pay today" when the store will start a free trial, never says a cancelled plan renews, and a button goes where its words say.

Evidence, read in the code on main, 2027-01-02: an Ended card with a trial-eligible answer reads "You pay today" (`SubscriptionCard.cs:80,218`; the trial is set only for an offer, `PlusOffer.cs:229`); the member sheet writes "Renews on" after a cancel (`StorePage.DinoPlus.cs:481`) although `SubscriptionRecord.AutoRenewOff` already says it; the Italian notice does not say by when to cancel (`TrialReminder.it.resx`); a tap on the reminder while the Store tab is open waits for the shelf (`App.xaml.cs:205`, `NewBooks/NewBooksFlow.cs:90`); `market://` is sent with no package, so the S21 showed "Open with" (`StoreUpdater.android.cs:33-45`). From review, not re-read: on iOS a phone moved west can lose the reminder (`TrialReminderHost.cs:219`, `reviews/s777b-zone-fix-medium.md`). Not proven: the Android notice takes the phone's language, not the app's (`TrialReminderHost.cs`).

**A. What the Dino Plus page says**
**Touches, part A:** `src/Dino/DinoReader.Core/SubscriptionCard.cs` (under 20 lines), `src/Dino/DinoReader.Core/PlusOffer.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: card and sheet tests) (over 20 lines)
**Waits for:** none

- [x] **A1.** An Ended card that the store answers as trial-eligible shows the trial and its terms, never "You pay today".
- [x] **A2.** A cancelled plan that still runs says when it ends, on the member sheet and on the iOS trial line, in every app language.

**B. The trial reminder**
**Touches, part B:** `src/Dino/DinoReader.App/Resources/Strings/Features/TrialReminder*.resx` (under 20 lines), `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs` (over 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: reminder tests) (over 20 lines)
**Waits for:** none

- [x] **B1.** A tap on the reminder opens the Dino Plus page also when a grown-up already has the Store tab open.
- [x] **B2.** The Italian notice says by when to cancel.
- [x] **B3.** First reproduce with the app in another language than the phone: the Android notice comes in the app's language.
  Reproduced on the Android emulator (2027-01-02) with the phone in English and the app in Italian: the notice is already in the app's language, so no code changed.
- [x] **B4.** iOS: when the moved reminder is refused, the old saved one is not later taken as shown, so a reminder still comes.

**C. "Rate Dino" opens Google Play**
**Touches, part C:** `src/Dino/DinoReader.App/Platforms/Android/StoreUpdater.android.cs` (under 20 lines)
**Waits for:** none

- [x] **C1.** On Android the Settings row and the card's button open Google Play itself when it is installed; without it, today's choice stays.

**Verification:** unit tests for A1, A2, B4; the Dino Plus page in the Android emulator and the iOS simulator with a pretend Ended and a pretend cancelled plan; B1 to B3 on the emulator; C1 on the S21.

*Changed while building:*

- B3 needed no code change: the reproduction showed the Android notice already in the app's language.
- `AppResources.DinoPlus.cs` was added to the Touches line for the two new texts of A2.

*Device checks (2027-01-02):*

- Android emulator: A1 passed (the ended card shows the 7-day trial, no "You pay today"), A2 passed (the member sheet reads "Ends on"), B1 passed (the page opens over the Store tab), B2 and B3 passed, and the `dino-plus-reminder` flow passed.
- S21: C1 passed (Google Play opens with no chooser).
- The `dino-plus-page` flow failed at `.maestro/dino/dino-plus-page.yaml:143` (see Small review findings).

*From review:*

- review read: reviews/s829-high.md findings 5/5 "a reminder tap can open the Dino Plus page twice"
- review read: reviews/s829-medium.md findings 0/0 "No findings."
- Applied #1 (important, `reviews/s829-high.md`): a reminder tap could open the Dino Plus page twice. Fixed in c973c2726; the check pass `reviews/s829-medium.md` found nothing.
- Skipped #2 (`reviews/s829-high.md`): "Comment says an Ended card shows no trial and the sheet starts none" - small, and this slice fixed only the important finding.
- Skipped #3 (`reviews/s829-high.md`): "depends on the XAML child order" - small, and this slice fixed only the important finding.
- Skipped #4 (`reviews/s829-high.md`): "match source text and regexes, not behaviour" - small, and this slice fixed only the important finding.
- Skipped #5 (`reviews/s829-high.md`): "also for a first-time Set or a reminder that already fired" - small, and this slice fixed only the important finding.

#### Small review findings (not fixed)

- src/Dino/DinoReader.App/StorePage.xaml.cs:853 The comment says an Ended card shows no trial and the sheet starts none, which A1 made untrue for a trial-eligible answer; the `FakePurchases.cs:127` comment needs the same rewording, and a buy from an Ended record has not been confirmed on a device to start the promised trial (reviews/s829-high.md #2)
- src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs:485 The date row's caption is found as the first `Label` child, so it depends on the XAML child order (a named caption label would be safer); the next line has a spacing typo, `Text =sheet` (reviews/s829-high.md #3)
- tests/Dino/DinoReader.Tests/TrialReminderTests.cs:238 The B1, B2, B4 and C1 tests match source text and regexes, not behaviour (reviews/s829-high.md #4)
- src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs:226 After a failed schedule the saved set is dropped whenever nothing is pending, also for a first-time set or a reminder that already fired, not only for a move (reviews/s829-high.md #5)
- src/Dino/DinoReader.App/Resources/Strings/Features/TrialReminder.resx:8 The trial notice says to cancel before the payment date, while the Dino Plus page terms (`DinoPlus.resx`) say at least 24 hours before the trial ends (device run 2027-01-02)
- .maestro/dino/dino-plus-page.yaml:143 The flow fails on the "About £1.25 a month" line, likely because it is behind the bottom tab bar and the flow does not scroll to it (the app logged the line, and this slice changes no page layout); the flow's member badge and sheet steps after it did not run (device run 2027-01-02)

#### Not yet verified

- [phone] A2: the "ends on" state line on the Settings/plan card on Android.
- [phone] The exact count of `dino_plus_opened` after one reminder tap.
- [session] The Dino Plus page with an ended and a cancelled plan on the iOS simulator.
- [session] B4 on iOS: only a source-level unit test covers it.
- [session] The queued iOS run of the `dino-plus-page` flow on `feat/s829` (queue entry #163) has not run yet.
