### Slice 777 — Dino Plus: "The growing library" page, with real savings and a day-5 reminder
**Product:** Dino

2026-12-31 plan cleanup: keep open, nothing built (A1-A6, B1-B4). Part A's need is met: Slice 775 part A (prices as numbers) is merged, PR #2825; the picker holds part A only for queue order, part B for part A. No open claim PR. One claim corrected under **Untried**.

*Planned.*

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

*In progress (claimed).*
**Touches, part A:** `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml` (over 20 lines), `src/Dino/DinoReader.App/StorePage.xaml.cs` (over 20 lines), `src/Dino/DinoReader.Core/PlusOffer.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/SubscriptionAccess.cs` (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/Purchases/WindowsPurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/DinoPlus*.resx` (over 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources*.resx` (under 20 lines), `tests/Dino/DinoReader.Tests/PlusOfferTests.cs` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/SubscriptionAccessTests.cs` (under 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `.maestro/dino/subscription.yaml` (over 20 lines), `.claude/test-map.json` (generated) (under 20 lines), `src/Dino/DinoReader.Core/SubscriptionCard.cs` (under 20 lines), `src/Dino/DinoReader.Core/FreePreview.cs` (under 20 lines), `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/AppResources.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/SubscriptionCardTests.cs` (under 20 lines), `tests/Dino/DinoReader.Tests/StoreUsageTests.cs` (under 20 lines), `worker/events-ui.test.mjs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Shape.cs` (under 20 lines), `src/Dino/DinoReader.App/Store/StorePage.Panes.cs` (under 20 lines), `src/Dino/DinoReader.Core/StoreLayout.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/StoreLayoutTests.cs` (under 20 lines), `src/Dino/DinoReader.App/Testing/FakePurchases.cs` (over 20 lines), `src/Dino/DinoReader.App/Testing/PurchasesHookPlan.cs` (over 20 lines), `tests/Dino/DinoReader.Tests/PurchasesHookPlanTests.cs` (over 20 lines), `.maestro/dino/subscription-renew.yaml` (over 20 lines), `.maestro/dino/dino-plus-page.yaml` (over 20 lines), `.maestro/dino/store-purchase-finishing.yaml` (under 20 lines), `tests/Dino/DinoReader.Tests/PlusAndroidWiringTests.cs` (new) (over 20 lines), `.maestro/dino/dino-plus-languages.yaml` (new) (over 20 lines), `tools/emulator/screenshot-frames.json` (under 20 lines)
**Waits for:** none

- [ ] **A1.** Probe on Windows: read the plan's offers for an account that never had the trial and, if one is at hand, one that had it; write here how many offers each shows. Until it is proven, Windows shows no trial text for an unknown answer, and the button says "Start Dino Plus".
  *Built 2026-12-31 (cloud, batch 1):* A1's fallback is in: with no clear yes from the store (`trialAvailable` null, which is all Windows gives today) `SubscriptionCard.Choose` shows no trial text, the Plus page's button says "Start Dino Plus", the renewal text names no trial, and the book page's Plus card already said none (Slice 775 D3). The reading of the Microsoft sample's offers for a real account is left for the PC (needs a store account); A1 stays unticked.
  *Extra files added to this part's Touches (claimed by the open leftovers PR's catch-all glob, so reported as a scope note):* `src/Dino/DinoReader.Core/SubscriptionCard.cs`, `src/Dino/DinoReader.Core/FreePreview.cs`, `src/Dino/DinoReader.App/Purchases/SubscriptionCardText.cs`, `src/Dino/DinoReader.App/Resources/Strings/AppResources.DinoPlus.cs`, `src/Dino/DinoReader.App/Platforms/Android/Purchases/AndroidPurchases.cs`, `tests/Dino/DinoReader.Tests/SubscriptionCardTests.cs`, `tests/Dino/DinoReader.Tests/StoreUsageTests.cs`, `worker/events-ui.test.mjs`.
  *Not built here (written, reread, never compiled):* `StorePage.xaml`, `StorePage.DinoPlus.cs`, `SubscriptionCardText.cs`, `AndroidPurchases.cs` (plan prices as numbers), `WindowsPurchases.cs` (comment only). Windows gives plan prices as text only, so its worked-out lines hide until a number is there. Checks on a phone, an iPhone and Windows are left for the PC.
- [x] **A2.** `PlusOffer` (Core, pure): every worked-out line from the store's prices, with the hide rules above.
- [x] **A3.** The page as drawn, in 22 languages: both plans, the first payment and the renewal text following the choice, the cancel line in each store's own words, Restore, Redeem, Terms, Privacy and a close button that is always visible without scrolling.
  *Built 2026-12-31 (PC):* the page follows `PlusLibrary.dc.html` from top to bottom: a round Close button and the title in a row that never scrolls, the headline, 8 covers in 4 columns, the comparison card, the two plans side by side with the "37% less" badge and the per-month line, the timeline, the button, the terms and one wrapping row of links. "Redeem a code" is not on the mock and stays beside Restore; "In 5 days" is left to B2. The two-column (Windows) and two-pane shapes keep their placement.
  *Different from the mock on purpose:* the layout does not mirror in Farsi and Arabic, only the texts run right to left (Slice 96, Decision 100); two panes show the Close button without the title.
  *Pretend store:* its plans now have amounts read from the shown prices (a bare number counts as pounds), so a flow that changes a price changes the comparison, the badge and the per-month line too. No new hook word was needed.
  *Checks:* the Android Debug build, the Windows package and the iOS target (compile only, no Mac here) build; the flows are changed and pass the flow lint, but have not run on a device yet.
  *Built 2026-12-31 (PC), languages and link words:* the flow `dino-plus-languages` takes a top and a bottom picture of the page in Farsi (with and without a trial), Arabic, Russian, Finnish, Hindi and German (the first phone run took the Farsi pictures and stopped at the switch to Arabic, on a wait for a tile the Store tab does not have; the waits are fixed, not run on a device again yet), and the two links say "Terms" and "Privacy" as the mock does, with the short word in the other languages (kept as they were: the Japanese terms link and the Korean privacy link). The grey cover tiles in those pictures came from the test store, which lists covers on Android only with `mode: rich`; the flow uses that now (four test books, so four of the eight tiles fill). A cover that loads while the page is open now takes an empty tile; before, it stayed grey until the page was drawn again. The Farsi count line is «{0} کتاب، خرید تکی», and the count and the percent are written in Persian digits, as the rest of that page is.
  *Built 2026-12-31 (PC), the four links under the terms:* the second phone run showed them cut off in German, Finnish and Hindi ("Käufe" for "Käufe wiederherstellen"). The wrapping FlexLayout left their margin out when it broke the lines and then squeezed them; the gap is padding now, they never shrink, and a link wider than the page takes a second line. The longest in the 22 languages is the Turkish "Satın alımları geri yükle", about 177 wide with its padding on a 320 wide phone column. Cut words cannot be seen by the flow (it reads the whole text either way), so the bottom pictures are judged by eye; not run on a device again yet.
- [x] **A4.** Without a trial: the full price, the period and the renewal and cancel text, and no word about a trial anywhere on the page, the button or the book page's Plus card.
- [x] **A5.** The two page events, each with a test.
- [x] **A6.** Tests: the owner's example prices give 37%, $2.50 and the right total; missing price, mixed currencies, yen (no decimals), a year dearer than 12 months; each trial answer; both plans' texts. The required lines are present in every state.

**B. The day-5 reminder**
**Touches, part B:** `src/Dino/DinoReader.Core/TrialReminder.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Purchases/TrialReminderHost.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Purchases/BookPurchases.cs` (under 20 lines), `src/Dino/DinoReader.App/Platforms/Android/TrialReminder.android.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/iOS/TrialReminder.ios.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Platforms/Windows/TrialReminder.windows.cs` (new) (over 20 lines), `src/Dino/DinoReader.App/Store/StorePage.DinoPlus.cs` (under 20 lines), `src/Dino/DinoReader.App/Resources/Strings/Features/TrialReminder*.resx` (new) (over 20 lines), `tests/Dino/DinoReader.Tests/TrialReminderTests.cs` (new) (over 20 lines), `src/Dino/DinoReader.Core/UsageEvent.cs` (under 20 lines), `worker/events/dino.ts` (under 20 lines), `worker/events/lists.ts` (under 20 lines), `PRIVACY.md` (under 20 lines), `.claude/test-map.json` (generated) (under 20 lines)
**Waits for:** A (shows the promise on its page)

- [ ] **B1.** Probe: schedule a test notification a few minutes ahead on the S21, an iPhone build and Windows, close the app, restart the phone, and write here whether it still comes.
- [ ] **B2.** The reminder by the rules above, on all three platforms. The "In 5 days" line shows only when notifications are allowed and this platform's scheduling works. If the scheduling fails after buying, the app says so in one calm line.
- [ ] **B3.** `trial_reminder`, with a test per detail.
- [ ] **B4.** Tests: set only for a trial; the right day across a clock change; removed on cancel, end and notifications off; never set twice.

## Verification

- `node .github/scripts/test-map.mjs run`; the page on the S21, an iPhone build and the Windows VM with test accounts, with and without a trial, in English and Farsi.
- A shortened test hook shows the reminder on each platform and its tap opens the lock, then the page.
- (2026-12-31 cleanup) A device or store-account reading no session can run (A1's Windows accounts, B1 or the page on a real iPhone) goes to *Not yet verified* and never holds the slice; A1's fallback (no trial text) then stands.
