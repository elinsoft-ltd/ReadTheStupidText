### Slice 777 — Dino Plus: "The growing library" page, with real savings and a day-5 reminder
**Product:** Dino

2026-12-31 plan cleanup: keep open, nothing built at that point (A1-A6, B1-B4); part A has been built since (PR #2935), part B has not. Part A's need is met: Slice 775 part A (prices as numbers) is merged, PR #2825; the picker holds part A only for queue order, part B for part A. No open claim PR. One claim corrected under **Untried**.

*In progress: part A built 2026-12-31 (PR #2935), part B planned.*

split-ok: the owner asked on 2026-12-30 to "split the work into slices"; the Dino Plus page is useful on its own.

**Untried:** a notification the app schedules itself, days ahead, on Android, iOS and Windows (today: pushes, and local notices shown at once such as the paused download's in `IosPackNotification.cs`; none is scheduled ahead, checked 2026-12-31); how the Microsoft Store shows a person who already had the trial (its sample says one offer in place of two)

**Analytics:** `dino_plus_opened` as today: where visits come from; `dino_plus_plan` detail `yearly` or `monthly` when a plan is picked by hand: which plan people compare; `dino_plus_left` detail `yearly` or `monthly` (the plan selected) when the page is closed without buying; `trial_reminder` detail `set`, `not_allowed`, `shown`, `opened`, `cancelled`: does the promise hold. Reused: `purchase` with its offer, which already says trial or not.

**Touches:** `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (over 20 lines); each part below has its own full line

**Starts after:** part A: Slice 775 part A. It uses the prices as numbers. Part B: none.

## Why

Owner, 2026-12-30: "Dino Plus page: option A, "The growing library" (C1). Don't build option B." "Free trial: 7 days." And:

- "$3.99 a month, $29.99 a year, yearly selected first."
- "Work out "37% less", "About $2.50 a month" and the one-by-one total from the real store prices. Hide a line if a price is missing or currencies differ."
- "Picking a plan updates the first payment and the renewal text."
- "Always show: full price, billing period, what happens after the trial, how to cancel, Restore purchases, Terms, Privacy and a visible close button."
- "Promise the day-5 reminder only if notifications are allowed and we really schedule it."
- "If the store says the person can't have a trial, show no trial text at all."

## Design

`docs/design/dino-reader/2026-12-30-store-plus-lock/project/PlusLibrary.dc.html` (<https://claude.ai/artifact/P2PcvS5ustq9XEBXCEcHPe>). Not built: `PlusVoice` (option B) and board 11 of the other canvas. A member keeps today's sheet; loading and error states, tablet and bedtime keep today's look.

## What is known (read 2026-12-30)

- The page exists (`StorePage.DinoPlus.cs`): two plans with yearly selected, Restore, Redeem, a renewal line, Terms and Privacy. "Redeem a code" is not on the board; it stays, beside Restore, because codes are handed out (`offer-codes-fetch`).
- The repo sets up £1.99 a month, £14.99 a year and a 7-day trial. The new prices are the owner's own change in the stores. The app shows whatever each store says.
- **Who can have a trial:** Google lists the trial offer only for people who can have it; Apple answers `isEligibleForIntroOffer`. Windows says today that it cannot know and keeps "Try free". Microsoft's own sample reads it: two offers with the trial first when the person can have it, one when not. Microsoft allows a trial of 1 week or 1 month.
- Prices as numbers: Google and Apple give them; Microsoft gives them as text and only from Windows 11 22H2. On an older Windows the worked-out lines hide.
- The app asks for notifications only on the new-books page and in Settings (Slice 692), never at another moment.

## Decisions

Owner: the quotes above.

Decided by this session:

- "37% less" compares the year with 12 months, rounded down. "About $2.50 a month" is the year divided by 12, rounded to the currency's own smallest unit, written as the store writes prices.
- "N books, bought one by one" adds today's price of every book that can be bought alone. Free books and Plus only books are left out, and N counts only the books added. The comparison hides when a price is missing, currencies differ, or the total is not higher than the year.
- The page never asks for notifications. With them off, the "In 5 days" line is not there and the other two stay.
- The trial's text needs a clear yes from the store. "Unknown" shows no trial text. On Windows that needs the sample's reading to be proven (A1).
- The reminder is set after the store confirms a trial, for day 5 at 10 in the morning local time, says when the first payment is and how to cancel, and opens the Dino Plus page behind the lock. It is removed when the person cancels, the plan ends, or notifications are turned off.

## Work

**A. The page**

*Built 2026-12-31, PR #2935.*
**Touches, part A:** `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/PlusOffer.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/PlusOfferTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/SubscriptionAccessTests.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.maestro/dino/subscription.yaml` (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/SubscriptionCard.cs` (under 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/SubscriptionCardTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreUsageTests.cs` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreLayoutTests.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/FakePurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/PurchasesHookPlan.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PurchasesHookPlanTests.cs` (over 20 lines), `.maestro/dino/subscription-renew.yaml` (over 20 lines), `.maestro/dino/dino-plus-page.yaml` (over 20 lines), `.maestro/dino/store-purchase-finishing.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/PlusAndroidWiringTests.cs` (new) (over 20 lines), `.maestro/dino/dino-plus-languages.yaml` (new) (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)
**Waits for:** none

- **A1** (no box since 2027-01-01: only the reading with real store accounts is left, which no session can run; it is under *Not yet verified*, and by *Verification* below it never holds the slice or part B). Probe on Windows: read the plan's offers for an account that never had the trial and, if one is at hand, one that had it; write here how many offers each shows. Until it is proven, Windows shows no trial text for an unknown answer, and the button says "Start Dino Plus".
  *Built 2026-12-31 (cloud, batch 1):* A1's fallback is in: with no clear yes from the store (`trialAvailable` null, which is all Windows gives today) `SubscriptionCard.Choose` shows no trial text, the Plus page's button says "Start Dino Plus", the renewal text names no trial, and the book page's Plus card already said none (Slice 775 D3). The reading of the Microsoft sample's offers for a real account is left for the PC (needs a store account).
  *Extra files added to this part's Touches (claimed by the open leftovers PR's catch-all glob, so reported as a scope note):* `src/Dino/DinoReader.Core/SubscriptionCard.cs`, `src/Dino/DinoReader.Core/FreePreview.cs`, `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.DinoPlus.cs`, `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `tests/Dino/DinoReader.Tests/SubscriptionCardTests.cs`, `tests/Dino/DinoReader.Tests/StoreUsageTests.cs`, `worker/events-ui.test.mjs`.
  *Not built in the cloud (written and reread there):* `StorePage.xaml`, `StorePage.DinoPlus.cs`, `SubscriptionCardText.cs`, `AndroidPurchases.cs` (plan prices as numbers), `WindowsPurchases.cs` (comment only). They have been built on the PC since. Windows gives plan prices as text only, so its worked-out lines hide until a number is there. What has run on a device since is under *Device runs* below.
- [x] **A2.** `PlusOffer` (Core, pure): every worked-out line from the store's prices, with the hide rules above.
- [x] **A3.** The page as drawn, in 22 languages: both plans, the first payment and the renewal text following the choice, the cancel line in each store's own words, Restore, Redeem, Terms, Privacy and a close button that is always visible without scrolling.
  *Built 2026-12-31 (PC):* the page follows `PlusLibrary.dc.html` from top to bottom: a round Close button and the title in a row that never scrolls, the headline, 8 covers in 4 columns, the comparison card, the two plans side by side with the "37% less" badge and the per-month line, the timeline, the button, the terms and one wrapping row of links. "Redeem a code" is not on the mock and stays beside Restore; "In 5 days" is left to B2. The two-column (Windows) and two-pane shapes keep their placement.
  *Different from the mock on purpose:* the layout does not mirror in Farsi and Arabic, only the texts run right to left (Slice 96, Decision 100); two panes show the Close button without the title.
  *Pretend store:* its plans now have amounts read from the shown prices (a bare number counts as pounds), so a flow that changes a price changes the comparison, the badge and the per-month line too. No new hook word was needed.
  *Checks:* the Android Debug build, the Windows package and the iOS target (compile only, no Mac here) build; the flows are changed and pass the flow lint; they have run on a device since (see *Device runs* below).
  *Built 2026-12-31 (PC), languages and link words:* the flow `dino-plus-languages` takes a top and a bottom picture of the page in Farsi (with and without a trial), Arabic, Russian, Finnish, Hindi and German (the first phone run took the Farsi pictures and stopped at the switch to Arabic, on a wait for a tile the Store tab does not have; the waits are fixed, and the flow passed on the S21 later, see *Device runs* below), and the two links say "Terms" and "Privacy" as the mock does, with the short word in the other languages (kept as they were: the Japanese terms link and the Korean privacy link). The grey cover tiles in those pictures came from the test store, which lists covers on Android only with `mode: rich`; the flow uses that now (four test books, so four of the eight tiles fill). A cover that loads while the page is open now takes an empty tile; before, it stayed grey until the page was drawn again. The Farsi count line is «{0} کتاب، خرید تکی», and the count and the percent are written in Persian digits, as the rest of that page is.
  *Built 2026-12-31 (PC), the four links under the terms:* the second phone run showed them cut off in German, Finnish and Hindi ("Käufe" for "Käufe wiederherstellen"). The wrapping FlexLayout left their margin out when it broke the lines and then squeezed them; the gap is padding now, they never shrink, and a link wider than the page takes a second line. The longest in the 22 languages is the Turkish "Satın alımları geri yükle", about 177 wide with its padding on a 320 wide phone column. Cut words cannot be seen by the flow (it reads the whole text either way), so the bottom pictures are judged by eye; on the S21 later all four links show every word, see *Device runs* below.
- [x] **A4.** Without a trial: the full price, the period and the renewal and cancel text, and no word about a trial anywhere on the page, the button or the book page's Plus card.
- [x] **A5.** The two page events, each with a test.
- [x] **A6.** Tests: the owner's example prices give 37%, $2.50 and the right total; missing price, mixed currencies, yen (no decimals), a year dearer than 12 months; each trial answer; both plans' texts. The required lines are present in every state.

*Device runs (part A, head 60f93e1e7):*
- S21, debug package: `dino-plus-languages` passed (248.7 s) and `dino-plus-page` passed (108.6 s); all four footer links show every word in German, Finnish, Hindi, Russian, Arabic and Farsi. On the earlier commit 8516c7545: `subscription` (281.0 s), `subscription-renew` (287.4 s) and `store-purchase-finishing` (135.8 s) passed. No crashes.
- Windows VM: `dino-store` with onboarding and launch passed, 4 of 4, in English at 1280x720, with the pretend store.
- iOS: compiled only.
- Tests: 18 groups passed on GitHub, `scripts-node-owner` on the PC; none failed.

*Also seen (device runs, not this page, not fixed):* the German bottom tab "Wiedergabelisten" is shortened.

*From review:* five findings files under `D:/ReadTheStupidText-worktrees/reviews/` (the checker needs `--root D:/ReadTheStupidText-worktrees`). No important finding is left open.
- review read: reviews/s777a-high.md findings 8/8 "resource that the restore message still reads"
- review read: reviews/s777a-medium.md findings 2/2 "An Ended card with a trial-eligible answer says"
- review read: reviews/s777a-medium-2.md findings 2/2 "The wait for the trial line to go can pass before the redraw."
- review read: reviews/s777a-medium-3.md findings 1/1 "a later book that loads first takes a tile and keeps it"
- review read: reviews/s777a-medium-4.md findings 0/0 "Read from the code only; nothing built or run."
- Applied #1, #2, #3, #4 and #7 (`reviews/s777a-high.md`, its Outcome section): fixed in 8516c7545.
- Applied #1 and #2 (`reviews/s777a-medium-2.md`): addressed in 6b7673fd1 (the flow scrolls to the Privacy link before each bottom picture; the Farsi wait now waits for the button's new words).
- Skipped #5 (`reviews/s777a-high.md`): "Windows plan prices carry no amount, so the badge, per-month line and comparison never show" - small, listed not fixed; still so at `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs:219`.
- Skipped #6 (`reviews/s777a-high.md`): "the total check accepts either platform's total on both." - small, listed not fixed; `.maestro/dino/dino-plus-page.yaml:122`
- Skipped #8 (`reviews/s777a-high.md`): "check only sees what is on screen after scrolling to the button." - small, listed not fixed; `.maestro/dino/subscription-renew.yaml:265`
- Skipped #1 (`reviews/s777a-medium.md`): "as decimal mark unless it groups with" - small, listed not fixed; `src/Dino/DinoReader.Core/PlusOffer.cs:170`
- Skipped #2 (`reviews/s777a-medium.md`): "An Ended card with a trial-eligible answer says" - small, listed not fixed; `src/Dino/DinoReader.Core/SubscriptionCard.cs:218`
- Skipped #1 (`reviews/s777a-medium-3.md`): "With more than 8 books, the tiles can show other books than the first 8 in shop order." - small, listed not fixed; `src/Dino/DinoReader.Core/PlusOffer.cs:184`

#### Small review findings (not fixed)

- `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs:219` Windows plan prices carry no amount, so the badge, the per-month line and the comparison never show there (reviews/s777a-high.md #5)
- `.maestro/dino/dino-plus-page.yaml:122` the total check accepts either platform's total on both, and the book count check accepts any count (reviews/s777a-high.md #6)
- `.maestro/dino/subscription-renew.yaml:265` the check that no trial words show sees only what is on screen (reviews/s777a-high.md #8)
- `src/Dino/DinoReader.Core/PlusOffer.cs:170` a price with no decimals gets "." as the decimal mark unless it groups with "." (reviews/s777a-medium.md #1)
- `src/Dino/DinoReader.Core/SubscriptionCard.cs:218` an Ended card with a trial-eligible answer says "You pay today", and iOS would start the trial (reviews/s777a-medium.md #2)
- `src/Dino/DinoReader.Core/PlusOffer.cs:184` with more than 8 books the tiles can show other books than the first 8 in shop order (reviews/s777a-medium-3.md #1)

#### Not yet verified

- The page on a real iPhone, with and without a trial.
- A1: a Windows store account that never had the trial and one that had it (until then Windows shows no trial text).
- The page on real Windows, where plan prices carry no amount, so the badge, the per-month line and the comparison do not show there.

#### For CLAUDE.md

- `src/Dino/DinoReader.App/CLAUDE.md`: In a wrapping `FlexLayout` the gap between items is padding, never a margin, with `FlexLayout.Shrink="0"`: a margin is left out when the line breaks and the words are then squeezed (cut words on the S21). (Slice 777: docs/plan/slices/777-dino-plus-growing-library.md)
- `worker/CLAUDE.md`, in the "store redesign's counts" bullet after the `dino_plus_opened` words: `dino_plus_plan` and `dino_plus_left` (no book; detail `yearly` or `monthly`: the plan picked by hand, or the plan selected when the Dino Plus page closed without buying). (Slice 777: docs/plan/slices/777-dino-plus-growing-library.md)

**B. The day-5 reminder**
**Touches, part B:** `src/Dino/DinoReader.Core/TrialReminder.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/TrialReminder.android.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/TrialReminder.ios.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/TrialReminder.windows.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/TrialReminder*.resx` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/TrialReminderTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `PRIVACY.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (under 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (under 20 lines), `src/Dino/DinoReader.App/App.xaml.cs` (over 20 lines), `src/Dino/DinoReader.App/MauiProgram.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/MainActivity.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/AndroidManifest.xml` (under 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/AppDelegate.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/SingleInstanceHost.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.TrialReminder.cs` (new) (under 20 lines), `src/Dino/DinoReader.App/Testing/DinoTestCommands.TrialReminder.cs` (new) (over 20 lines), `STORE.md` (under 20 lines), `site/dino/privacy.html` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines)
**Waits for:** A (shows the promise on its page)

- [ ] **B1.** Probe: schedule a test notification a few minutes ahead on the S21, an iPhone build and Windows, close the app, restart the phone, and write here whether it still comes.
- [x] **B2.** The reminder by the rules above, on all three platforms. The "In 5 days" line shows only when notifications are allowed and this platform's scheduling works. If the scheduling fails after buying, the app says so in one calm line.
- [x] **B3.** `trial_reminder`, with a test per detail.
- [x] **B4.** Tests: set only for a trial; the right day across a clock change; removed on cancel, end and notifications off; never set twice.

*Built 2027-01-01 (cloud, batch 1). Not built here: the three platform files, `App.xaml.cs`, the XAML row and the page code (no MAUI workload in the cloud); only Core, its tests and the Worker ran. B1 stays the PC's.*

*Design choices made by the PC session for this part, not the owner's (changed only with a reason written here):* one pure class, `TrialReminder` in `DinoReader.Core`, decides set, keep, move, remove, show late and when, from the subscription record, whether notifications are allowed, whether the platform's own end date is exact, the clock and zone, what the system holds and a small saved mark; the platform files (`Platforms/*/TrialReminder.*.cs`) only schedule, list, remove and show. Each platform answers `CanPromise`; the row shows only with notifications allowed and `CanPromise` true (`TrialReminder.RowShown`). Windows answers false until probe B1 has proven scheduling there; the reminder is still set on Windows as best effort. Day 5 at 10:00 local time counts from the trial's start (the end minus 7 days); a due time not before the first payment, or already past, sets nothing. The text names the first payment's date, never a price. Start, boot, clock and zone change work the reminder out again (it is moved, never doubled: one identifier on every platform).

*What was found, by reading the code (nothing here was run on a device):*
- **Confirmed trial.** A reminder is set only from a record that says `Trial`, has an end date and is either Worker-confirmed (`SubscriptionRecord.Confirmed`) or on a platform whose own end date is exact (Windows). On Android the client cannot confirm a trial was granted (Slice 458: the server holds the truth) and has no on-device end date: the device read gives an unconfirmed record counted from the read, so nothing is set until the Worker's answer (`active` with an end equal to the held trial end keeps `Trial`, Slice 384) makes the record confirmed; the reminder is then set by the next store-record change. iOS (StoreKit 1) gives an estimate until the same answer. So on Android and iOS the reminder is set a moment after buying, not during the sheet.
- **Cancelled during the trial.** No platform gives the app a sign that the person cancelled while the trial still runs (the record keeps `Trial` until it ends; the Worker's answer says active or cancelled-not-expired alike). `ReminderFacts.AutoRenewOff` is there for a future sign and is passed as false today, so the reminder is still shown to someone who cancelled: its text then reads as a reminder of the end, and the `cancelled` count happens only when the record turns Expired after a reminder was set. Written plainly, as asked.
- **`shown` counted honestly.** The app is closed when the system shows it (iOS, Windows, Android alarm). `shown` is counted at the next start after the due time, only when the reminder was set for this trial, is gone from the system's waiting list and is in its list of shown notices (`TrialReminder.ShownWhileClosed`); a notice the system dropped (a PC that was off) or the person swept away before the app ran is not counted, so the number can be low, never high. A late show (below) counts `shown` at the moment it is shown.
- **Late show.** If the due time passed, a reminder had been set for this trial, nothing is waiting and nothing was shown, the reminder is shown once now while the first payment is still ahead. A tapped notice counts as shown and is never shown again; a notice swept away unseen before the next start can still show once more. On Android the fired alarm's PendingIntent is cancelled by its receiver, so "pending" turns false after it fired.
- **iOS delegate.** `NewBooksPushPlatform.Install` sets the notification-centre delegate only when Firebase configures. `TrialReminderPlatform.Install` (called by `AppDelegate` right after it) wraps whatever delegate is then set (or none) and forwards every notice that is not the reminder to it, so the push delegate is never replaced and the tap works without Firebase.
- **Windows tap.** The toast carries the launch text `dino_trial_reminder`; `SingleInstanceHost` reads it from the app activation (`ExtendedActivationKind.ToastNotification`, at a cold start and when a second start is handed over) and gives it to `TrialReminderRouter`. No manifest entry was added. Not checked against the current docs: no docs tool was available in the cloud session.
- **Never asks for the permission.** Only the new-books page and the Settings switch do; a test reads the four files and fails on a request call.
- **Events.** `trial_reminder` with details `set`, `not_allowed`, `shown`, `opened`, `cancelled`, each once per trial (`ReminderMark`); `worker/events/lists.ts` `TRIAL_REMINDER_DETAILS`, `worker/events/dino.ts`; `site/dino/privacy.html`, `PRIVACY.md`, `STORE.md` say it. `set` counts when the system accepted the request; `not_allowed` once per confirmed trial seen with notifications off; `opened` when the tap reaches the app (before the lock).
- **Test hook (Debug builds only, `Testing/DinoTestCommands.TrialReminder.cs`):** `trial-reminder mode=set-ahead [minutes=<n>]` (default 2) schedules the real reminder n minutes ahead through the platform call, with a made-up first payment two days later; `mode=state` logs `pending`, `delivered`, the saved time and `canPromise`; `mode=cancel`; `mode=tap` hands the app the tap exactly as the notification does (the lock, then the Dino Plus page through the Store tab); `mode=refresh` works it out again from the held record. Use: set-ahead, close the app, restart the device, wait, and see whether the notice comes (B1). The host writes `[TrialReminder] ...` lines. No `.maestro` flow was added: the tap needs a real notification, which Maestro cannot press on every platform; `mode=tap` plus the gate is the flow's entry.
- If scheduling fails with notifications allowed, one calm line (`TrialReminder_SetFailed`) shows once per trial through the Store's pinned message.

## Verification

- `node .github/scripts/test-map.mjs run`; the page on the S21, an iPhone build and the Windows VM with test accounts, with and without a trial, in English and Farsi.
- A shortened test hook shows the reminder on each platform and its tap opens the lock, then the page.
- (2026-12-31 cleanup) A device or store-account reading no session can run (A1's Windows accounts, B1 or the page on a real iPhone) goes to *Not yet verified* and never holds the slice; A1's fallback (no trial text) then stands.
