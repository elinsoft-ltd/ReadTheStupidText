### Slice 829: Dino: Dino Plus, the trial reminder and "Rate Dino" say and do the right thing
**Product:** Dino

*In progress: parts A, B and C built 2027-01-02, merged as PR #3091 (ab66edff0); part D built 2027-01-02 (PR #3110, not yet merged). Planned the same day from bugs the helpers of the 2027-01-02 run found and no slice held. On a device, A1, A2, B1, B2 and B3 passed on the Android emulator and C1 on the S21; the `dino-plus-page` flow failed then and passes with part D (see part D); other iOS checks are open (see Not yet verified).*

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

**D. The iPhone run of `dino-plus-page` shows a trial although the pretend store gives no answer**
**Touches, part D:** `.maestro/dino/dino-plus-page.yaml` (under 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/` (whole folder: its test) (under 20 lines)
**Waits for:** none

Run 53314509400 (2027-01-02): the simulator's real store had already answered "a trial is open" at app start; a later read with no answer keeps the last one (on purpose), so `trial=unknown` could not be shown. Real users are not affected: the kept answer is the store's own yes from the same app run. This part changes the Debug test hook only.

- [x] **D1.** Switching the pretend store on or off forgets the trial answer the earlier store gave, so `trial=unknown` means unknown on iPhone too.

*Part D, built in the cloud (s829d-batch1, PR #3110):*

- `BookPurchases.ForgetTrialAnswerForTest` (Debug only), called by the fake-purchases hook; a source test, `PurchasesHookPlanTrialAnswerTests`; a comment in `dino-plus-page.yaml`.
- Checks (2027-01-02): `dino-plus-page` passed in the iPhone simulator (queue #189, run 53320401485, 350 s) and on the Android emulator (97.4 s); the page said no trial word and "Start Dino Plus". GitHub checks on f86dcbef2: 24 passed, 10 skipped.
- The queued iOS run #174 of the flow ran before this fix and failed with the trial shown; #189 passes on the fix.
- Released 1.150.6 and 1.152.13 are unchanged by this part.
- On 1.150.6 (released), with no trial answer and a saved price, the page's terms still say "7 days free for new subscribers" (old rule, fixed since by Slice 777 part A). Read from code at tag `dino-v1.150.6`, not seen on a phone.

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
- review read: reviews/s829d-medium.md findings 3/3 "the test checks source text (IndexOf and a regex), not the behaviour"
- Skipped #1 (`reviews/s829d-medium.md`): "the test checks source text (IndexOf and a regex), not the behaviour" - small, and part D's review had no important finding.
- Skipped #2 (`reviews/s829d-medium.md`): "writes _snapshot outside the read gate" - small, and part D's review had no important finding.
- Skipped #3 (`reviews/s829d-medium.md`): "so the real store's answer is gone until its next read" - small, and part D's review had no important finding.

#### Small review findings (not fixed)

- 6 lines, moved to docs/plan/small-findings.md
- tests/Dino/DinoReader.Tests/PurchasesHookPlanTrialAnswerTests.cs:13 The test checks source text, not behaviour: it would pass if the method set `TrialAvailable` to true (reviews/s829d-medium.md #1)
- src/Dino/DinoReader.App/Purchases/BookPurchases.cs:78 `ForgetTrialAnswerForTest` writes `_snapshot` outside the read gate, so a read still running from the earlier store could re-apply the old answer; Debug test hook only (reviews/s829d-medium.md #2)
- src/Dino/DinoReader.App/Testing/DinoTestCommands.Purchases.cs:92 The trial answer is also cleared when the hook switches the pretend store off, so the real store's answer is gone until its next read; Debug flows only (reviews/s829d-medium.md #3)

#### Not yet verified

- [phone] A2: the "ends on" state line on the Settings/plan card on Android.
- [phone] The exact count of `dino_plus_opened` after one reminder tap.
- [session] The Dino Plus page with an ended and a cancelled plan on the iOS simulator.
- [session] B4 on iOS: only a source-level unit test covers it.
